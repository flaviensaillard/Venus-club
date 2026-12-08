using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace VenusMod
{
    // Un adaptateur de jeu restreint : un seul type de fin, après retour de la cabine
    // à l'état libre. Aucune donnée n'est enregistrée et aucun personnage n'est modifié ici.
    public sealed class EvenementsJeu : IDisposable
    {
        private sealed class Attente { public object Cabine, Client, Personnage; public bool IdentiteVerifieeAvantUpdate; }
        private static EvenementsJeu courant;
        private readonly Harmony harmony;
        private readonly SuiviInteractions protections = new SuiviInteractions();
        private readonly Dictionary<object, Attente> attentes = new Dictionary<object, Attente>();
        private readonly Dictionary<object, object> clientsParEcran = new Dictionary<object, object>();
        private readonly FieldInfo finCabine, aideCabine, finEnCours, cabineClient, cabinePersonnage, cabineActivite;
        private readonly Action<object, Protection> evenement;
        private readonly Action<string> journal;

        public EvenementsJeu(Action<object, Protection> evenementTermine, Action<string> log)
        {
            if (courant != null) throw new InvalidOperationException("Suivi déjà actif.");
            evenement = evenementTermine ?? throw new ArgumentNullException("evenementTermine");
            journal = log ?? delegate { };
            Type fin = AccessTools.TypeByName("BoothGameClientEnd");
            Type aide = AccessTools.TypeByName("BoothGameClientHelp");
            Type cabine = AccessTools.TypeByName("Booth");
            Type typeAide = AccessTools.TypeByName("HelpType");
            if (fin == null || aide == null || cabine == null || typeAide == null || !typeAide.IsEnum)
                throw new InvalidOperationException("Classes de jeu non reconnues.");
            const BindingFlags champs = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            finCabine = fin.GetField("booth", champs);
            aideCabine = aide.GetField("booth", champs);
            finEnCours = fin.GetField("isFinishing", champs);
            cabineClient = cabine.GetField("client", champs);
            cabinePersonnage = cabine.GetField("girl", champs);
            cabineActivite = cabine.GetField("currentSexAct", champs);
            var debut = AccessTools.Method(fin, "StartClientTimer", Type.EmptyTypes);
            var choix = AccessTools.Method(fin, "OnEndInsideButtonPress", Type.EmptyTypes);
            var maj = AccessTools.Method(fin, "Update", Type.EmptyTypes);
            var aideCorrecte = AccessTools.Method(aide, "CorrectHelp", new[] { typeAide });
            if (finCabine == null || aideCabine == null || finEnCours == null || finEnCours.FieldType != typeof(bool) ||
                cabineClient == null || cabinePersonnage == null || cabineActivite == null || debut == null || choix == null || maj == null || aideCorrecte == null ||
                debut.ReturnType != typeof(void) || choix.ReturnType != typeof(void) || maj.ReturnType != typeof(void) || aideCorrecte.ReturnType != typeof(void))
                throw new InvalidOperationException("Signatures d'interaction non reconnues : suivi désactivé.");
            harmony = new Harmony("fr.venusclub.evenements");
            courant = this;
            try
            {
                harmony.Patch(debut, postfix: new HarmonyMethod(typeof(EvenementsJeu), "Debut"));
                harmony.Patch(aideCorrecte, postfix: new HarmonyMethod(typeof(EvenementsJeu), "AideCorrecte"));
                harmony.Patch(choix, postfix: new HarmonyMethod(typeof(EvenementsJeu), "ChoixFin"));
                harmony.Patch(maj, prefix: new HarmonyMethod(typeof(EvenementsJeu), "AvantMiseAJour"), postfix: new HarmonyMethod(typeof(EvenementsJeu), "FinMiseAJour"));
            }
            catch { harmony.UnpatchSelf(); courant = null; throw; }
        }

        private object ClientDe(object cabine) { return cabine == null ? null : cabineClient.GetValue(cabine); }
        private void Proteger(Action action)
        {
            try { action(); }
            catch (Exception e) { journal("Suivi d'interaction ignoré : " + e.Message); }
        }
        private static void Debut(object __instance)
        {
            if (courant == null) return;
            courant.Proteger(delegate {
                var c = courant.finCabine.GetValue(__instance);
                object client = courant.ClientDe(c);
                object precedent;
                if (courant.clientsParEcran.TryGetValue(__instance, out precedent) && !Object.ReferenceEquals(precedent, client))
                    courant.protections.Oublier(precedent);
                if (client == null) courant.clientsParEcran.Remove(__instance);
                else courant.clientsParEcran[__instance] = client;
                courant.protections.Debut(client);
            });
        }
        private static void AideCorrecte(object __instance, object[] __args)
        {
            if (courant == null) return;
            courant.Proteger(delegate {
                if (__args == null || __args.Length != 1 || __args[0] == null || __args[0].ToString() != "CONDOM") return;
                var c = courant.aideCabine.GetValue(__instance);
                courant.protections.FournirProtection(courant.ClientDe(c));
            });
        }
        private static void ChoixFin(object __instance)
        {
            if (courant == null) return;
            courant.Proteger(delegate {
                var c = courant.finCabine.GetValue(__instance);
                if (c == null || !(bool)courant.finEnCours.GetValue(__instance)) return;
                object activite = courant.cabineActivite.GetValue(c);
                object client = courant.ClientDe(c);
                object personne = courant.cabinePersonnage.GetValue(c);
                if (activite == null || activite.ToString() != "SEX" || client == null || personne == null) return;
                courant.attentes[__instance] = new Attente { Cabine = c, Client = client, Personnage = personne };
            });
        }
        // La cabine est vidée dans Update. Vérifier l'identité AVANT chaque Update,
        // notamment celui qui vide la cabine, et refuser si une personne a changé.
        private static void AvantMiseAJour(object __instance)
        {
            if (courant == null) return;
            courant.Proteger(delegate {
                Attente suivi;
                if (!courant.attentes.TryGetValue(__instance, out suivi)) return;
                suivi.IdentiteVerifieeAvantUpdate = false;
                var cabine = courant.finCabine.GetValue(__instance);
                if (!(bool)courant.finEnCours.GetValue(__instance) || !Object.ReferenceEquals(cabine, suivi.Cabine) ||
                    !Object.ReferenceEquals(courant.ClientDe(cabine), suivi.Client) ||
                    !Object.ReferenceEquals(courant.cabinePersonnage.GetValue(cabine), suivi.Personnage))
                {
                    courant.attentes.Remove(__instance);
                    courant.clientsParEcran.Remove(__instance);
                    courant.protections.Oublier(suivi.Client);
                    return;
                }
                suivi.IdentiteVerifieeAvantUpdate = true;
            });
        }
        private static void FinMiseAJour(object __instance)
        {
            if (courant == null) return;
            courant.Proteger(delegate {
                Attente suivi;
                if (!courant.attentes.TryGetValue(__instance, out suivi))
                {
                    object ancien;
                    var c = courant.finCabine.GetValue(__instance);
                    if (courant.ClientDe(c) == null && courant.clientsParEcran.TryGetValue(__instance, out ancien))
                    {
                        courant.protections.Oublier(ancien);
                        courant.clientsParEcran.Remove(__instance);
                    }
                    return;
                }
                if ((bool)courant.finEnCours.GetValue(__instance)) return;
                courant.attentes.Remove(__instance);
                courant.clientsParEcran.Remove(__instance);
                object actuel = courant.ClientDe(suivi.Cabine);
                if (!suivi.IdentiteVerifieeAvantUpdate || actuel != null) { courant.protections.Oublier(suivi.Client); return; }
                Protection protection = courant.protections.Terminer(suivi.Client);
                courant.protections.Oublier(suivi.Client);
                if (protection != Protection.Inconnue) courant.evenement(suivi.Personnage, protection);
            });
        }
        public void EffacerEnAttente() { attentes.Clear(); clientsParEcran.Clear(); protections.Effacer(); }
        public void Dispose()
        {
            if (courant != this) return;
            harmony.UnpatchSelf();
            EffacerEnAttente(); courant = null;
        }
    }
}
