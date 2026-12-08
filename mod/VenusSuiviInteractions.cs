using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace VenusMod
{
    // Une interaction n'est prise en compte que si son début a été observé.
    // Politique acceptée : fourniture observée = protégée ; aucune fourniture
    // observée pendant l'interaction = non protégée. Ce n'est pas une preuve
    // médicale et cela dépend des événements disponibles dans le jeu.
    public sealed class SuiviInteractions
    {
        private sealed class ComparaisonReference : IEqualityComparer<object>
        {
            public new bool Equals(object a, object b) { return Object.ReferenceEquals(a, b); }
            public int GetHashCode(object obj) { return RuntimeHelpers.GetHashCode(obj); }
        }
        private sealed class Suivi { public bool DebutObserve; public bool ProtectionFournie; public bool DejaTermine; }
        private readonly Dictionary<object, Suivi> suivis = new Dictionary<object, Suivi>(new ComparaisonReference());

        public void Debut(object client)
        {
            if (client == null) return;
            Suivi suivi;
            if (!suivis.TryGetValue(client, out suivi)) suivis[client] = suivi = new Suivi();
            if (!suivi.DejaTermine) suivi.DebutObserve = true;
        }
        public void FournirProtection(object client)
        {
            if (client == null) return;
            Suivi suivi;
            if (!suivis.TryGetValue(client, out suivi)) suivis[client] = suivi = new Suivi();
            if (!suivi.DejaTermine) suivi.ProtectionFournie = true;
        }
        public Protection Terminer(object client)
        {
            Suivi suivi;
            if (client == null || !suivis.TryGetValue(client, out suivi) || !suivi.DebutObserve || suivi.DejaTermine) return Protection.Inconnue;
            suivi.DejaTermine = true;
            return suivi.ProtectionFournie ? Protection.Utilisee : Protection.Absente;
        }
        public void Oublier(object client) { if (client != null) suivis.Remove(client); }
        public void Effacer() { suivis.Clear(); }
    }
}
