using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace VenusMod
{
    // Le point d'entrée vérifié est le contrôle avant affectation, AVANT tout changement du client ou de la cabine.
    public sealed class PontRepos : IDisposable
    {
        private static PontRepos courant;
        private readonly Harmony harmony;
        private readonly Type donneesPortrait;
        private readonly FieldInfo fillePortrait;
        private readonly Func<object, bool> doitBloquer;
        private readonly Action informer;
        private readonly Action<string> journal;

        public PontRepos(Func<object, bool> regle, Action notification, Action<string> log)
        {
            if (courant != null) throw new InvalidOperationException("Pont de repos déjà actif.");
            doitBloquer = regle ?? throw new ArgumentNullException("regle");
            informer = notification ?? delegate { }; journal = log ?? delegate { };
            Type type = AccessTools.TypeByName("BoothGameDragHandler");
            Type fille = AccessTools.TypeByName("GirlClass");
            donneesPortrait = AccessTools.TypeByName("BoothGamePortraitData");
            fillePortrait = donneesPortrait == null ? null : donneesPortrait.GetField("girl", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo assigner = type == null || fille == null ? null : AccessTools.Method(type, "AssignGirlToBoothAndCheckForError", new[] { typeof(int), fille });
            if (type == null || !typeof(Component).IsAssignableFrom(type) || donneesPortrait == null || !typeof(Component).IsAssignableFrom(donneesPortrait) ||
                fillePortrait == null || fillePortrait.FieldType != fille || assigner == null || assigner.ReturnType != typeof(void))
                throw new InvalidOperationException("Affectation de cabine incompatible : repos non bloqué.");
            harmony = new Harmony("fr.venusclub.repos"); courant = this;
            try { harmony.Patch(assigner, prefix: new HarmonyMethod(typeof(PontRepos), "AvantAffectation")); }
            catch { harmony.UnpatchSelf(); courant = null; throw; }
        }

        private static bool AvantAffectation(object __instance, object[] __args)
        {
            if (courant == null) return true;
            try
            {
                if (__args == null || __args.Length != 2) return true;
                object personne = __args[1];
                if (personne == null)
                {
                    // Le chemin glisser-déposer fournit null : le jeu lit lui-même ce composant.
                    Component source = __instance as Component;
                    Component data = source == null ? null : source.GetComponent(courant.donneesPortrait);
                    if (data == null) return true;
                    personne = courant.fillePortrait.GetValue(data);
                }
                if (personne == null || !courant.doitBloquer(personne)) return true;
                try { courant.informer(); }
                catch (Exception e) { try { courant.journal("Notification de repos indisponible : " + e.Message); } catch { } }
                return false;
            }
            catch (Exception e)
            {
                // Ne pas bloquer le jeu en cas d'incompatibilité ; signaler que la protection n'est pas garantie.
                try { courant.journal("Contrôle de repos indisponible : " + e.Message); } catch { }
                return true;
            }
        }
        public void Dispose() { if (courant != this) return; harmony.UnpatchSelf(); courant = null; }
    }
}
