using System;

namespace VenusMod
{
    // FraisCreche est conservé comme ancien identifiant, mais ne peut plus être activé ou désactivé ici.
    public enum EconomieAutorisation { Aucune, VentesEtBonus, FraisCreche }
    public sealed class ConsentementEconomie
    {
        private EtatPartie session;
        public EconomieAutorisation EnAttente { get; private set; }
        public void Annuler() { session = null; EnAttente = EconomieAutorisation.Aucune; }
        public bool Demander(EtatPartie etat, EconomieAutorisation type, bool disponible)
        {
            Annuler();
            if (etat == null || !etat.Actif || !disponible || type != EconomieAutorisation.VentesEtBonus || etat.BonusRevenusActif) return false;
            session = etat; EnAttente = type; return true;
        }
        public bool Confirmer(EtatPartie etat, EconomieAutorisation type, bool disponible, Action avantBonus)
        {
            bool valide = etat != null && object.ReferenceEquals(session, etat) && EnAttente == type && type == EconomieAutorisation.VentesEtBonus && etat.Actif && disponible;
            Annuler();
            if (!valide || etat.BonusRevenusActif) return false;
            if (avantBonus != null) avantBonus();
            etat.MontantBonusConfigure = false;
            etat.BonusRevenusActif = true;
            return true;
        }
    }
}
