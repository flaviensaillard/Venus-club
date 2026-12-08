using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;

namespace VenusMod
{
    // Intercepte uniquement le départ manuel natif, avant la mutation de la liste.
    public sealed class PontDocuments : IDisposable
    {
        private static PontDocuments courant;
        private readonly Harmony harmony;
        private readonly FieldInfo liste, index;
        private readonly Func<object, bool> retenu;
        private readonly Action<string> journal;
        public PontDocuments(Func<object, bool> controle, Action<string> log)
        {
            if (courant != null) throw new InvalidOperationException("Pont documents déjà actif.");
            retenu = controle ?? throw new ArgumentNullException("controle"); journal = log ?? delegate { };
            var data = AccessTools.TypeByName("StaffDisplayData");
            var affichage = AccessTools.TypeByName("StaffDisplayBehaviors");
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            liste = data == null ? null : data.GetField("staffList", flags);
            index = data == null ? null : data.GetField("currentStaffGirlIndex", flags);
            var depart = affichage == null ? null : AccessTools.Method(affichage, "OnFireGirlButtonPress", Type.EmptyTypes);
            if (liste == null || !typeof(IList).IsAssignableFrom(liste.FieldType) || index == null || index.FieldType != typeof(int) || depart == null || depart.ReturnType != typeof(void))
                throw new InvalidOperationException("Signatures du départ non reconnues.");
            harmony = new Harmony("fr.venusclub.documents"); courant = this;
            try { harmony.Patch(depart, prefix: new HarmonyMethod(typeof(PontDocuments), "AvantDepart")); }
            catch { harmony.UnpatchSelf(); courant = null; throw; }
        }
        private static bool AvantDepart()
        {
            if (courant == null) return true;
            try
            {
                var liste = courant.liste.GetValue(null) as IList; int index = (int)courant.index.GetValue(null);
                if (liste == null || index < 0 || index >= liste.Count || liste[index] == null || !courant.retenu(liste[index])) return true;
                try { courant.journal("Départ bloqué : documents retenus. Rendez-les dans le suivi ou lors de la confrontation."); } catch { }
                return false;
            }
            catch (Exception e) { try { courant.journal("Contrôle des documents indisponible : " + e.Message); } catch { } return true; }
        }
        public void Dispose() { if (courant != this) return; harmony.UnpatchSelf(); courant = null; }
    }
}
