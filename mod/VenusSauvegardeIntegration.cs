using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace VenusMod
{
    // Pont Unity/Harmony pour la persistance des reglages. Ne modifie pas les
    // sauvegardes d'origine. Aucun evenement de gameplay n'est declenche ici.
    public sealed class IntegrationSauvegardes : IDisposable
    {
        private static IntegrationSauvegardes courant;
        private readonly Session session;
        private readonly Harmony harmony;
        public string Statut { get; private set; }
        // Réinitialisation du suivi en mémoire avant tout changement de partie.
        public Action SessionChangee { get; set; }
        public bool SuiviSain { get; private set; }
        public EtatPartie Etat { get { return session.Etat; } }
        public string SlotActif { get { return session.SlotActif; } }

        public IntegrationSauvegardes(string dossierMod)
        {
            if (courant != null) throw new InvalidOperationException("Integration déjà active.");
            var type = AccessTools.TypeByName("StaticFunctions");
            var save = type == null ? null : AccessTools.Method(type, "Save", new[] { typeof(string) });
            var load = type == null ? null : AccessTools.Method(type, "Load", new[] { typeof(string) });
            var menu = AccessTools.TypeByName("MainMenuNavigation");
            var nouveau = menu == null ? null : AccessTools.Method(menu, "OnToNewGameButtonPress", new[] { typeof(int) });
            if (save == null || save.ReturnType != typeof(void) || load == null || load.ReturnType != typeof(bool) || nouveau == null || nouveau.ReturnType != typeof(void))
                throw new InvalidOperationException("Signatures du jeu non reconnues : persistance désactivée.");
            session = new Session(new Stockage(dossierMod));
            harmony = new Harmony("fr.venusclub.persistance");
            Statut = "Chargez une sauvegarde pour modifier les réglages du mod.";
            SuiviSain = true;
            courant = this;
            try
            {
                harmony.Patch(load, prefix: new HarmonyMethod(typeof(IntegrationSauvegardes), "AvantChargement"), postfix: new HarmonyMethod(typeof(IntegrationSauvegardes), "ApresChargement"));
                harmony.Patch(save, postfix: new HarmonyMethod(typeof(IntegrationSauvegardes), "ApresSauvegarde"));
                harmony.Patch(nouveau, prefix: new HarmonyMethod(typeof(IntegrationSauvegardes), "AvantNouvellePartie"));
            }
            catch
            {
                harmony.UnpatchSelf(); courant = null; throw;
            }
        }

        private static string Nom(object[] args)
        {
            string nom = args != null && args.Length > 0 ? args[0] as string : null;
            if (String.IsNullOrWhiteSpace(nom) || Path.GetFileName(nom) != nom || nom == "." || nom == "..")
                throw new ArgumentException("Nom d'emplacement non valide.");
            return nom;
        }
        private static string Sauvegarde(string nom) { return Path.Combine(Application.persistentDataPath, nom); }

        // En cas de mutation financière incertaine, ne pas écrire un état annexe possiblement incohérent.
        public void SuspendreSuivi(string raison)
        {
            SuiviSain = false;
            Statut = "Suivi suspendu : " + raison + " Rechargez une copie cohérente.";
        }
        private void NotifierChangement()
        {
            try { if (SessionChangee != null) SessionChangee(); SuiviSain = true; }
            catch (Exception e) { SuiviSain = false; Debug.LogWarning("VenusClub : suivi désactivé après échec du nettoyage : " + e.Message); }
        }
        private static void AvantNouvellePartie()
        {
            if (courant == null) return;
            courant.NotifierChangement();
            courant.session.Fermer();
            courant.Statut = "Nouvelle partie : rechargez une sauvegarde pour configurer le mod.";
        }
        private static void AvantChargement()
        {
            if (courant == null) return;
            courant.NotifierChangement();
            courant.session.Fermer();
            courant.Statut = "Chargement en cours.";
        }
        private static void ApresChargement(object[] __args, bool __result)
        {
            if (courant == null) return;
            if (!__result) { courant.Statut = "Chargement échoué : mod désactivé."; return; }
            try
            {
                string nom = Nom(__args);
                var resultat = courant.session.Charger(nom, Sauvegarde(nom));
                courant.Statut = resultat == EtatChargement.Charge ? "Réglages du mod chargés." : "Nouveaux réglages désactivés : sauvegardez la partie pour les conserver.";
            }
            catch (Exception e)
            {
                courant.session.Fermer();
                courant.Statut = "Réglages non chargés : " + e.Message;
                Debug.LogWarning("VenusClub : " + courant.Statut);
            }
        }
        private static void ApresSauvegarde(object[] __args)
        {
            if (courant == null || courant.session.Etat == null) return;
            if (!courant.SuiviSain)
            {
                courant.Statut = "Suivi bloqué : rechargez la partie avant de sauvegarder le mod.";
                return;
            }
            try
            {
                string nom = Nom(__args);
                if (!String.Equals(courant.session.SlotActif, nom, StringComparison.Ordinal))
                {
                    courant.Statut = "Autre emplacement : les réglages du mod n'y ont pas été copiés.";
                    return;
                }
                courant.session.EnregistrerMemeSlot(nom, Sauvegarde(nom), true);
                courant.Statut = "Données du mod enregistrées ; réussite de la sauvegarde du jeu non vérifiée.";
            }
            catch (Exception e)
            {
                courant.SuiviSain = false;
                courant.Statut = "Données du mod non enregistrées : suivi bloqué. Rechargez une copie cohérente. " + e.Message;
                Debug.LogWarning("VenusClub : " + courant.Statut);
            }
        }
        public void Dispose()
        {
            if (courant != this) return;
            harmony.UnpatchSelf();
            courant = null;
            SessionChangee = null;
            session.Fermer();
        }
    }
}
