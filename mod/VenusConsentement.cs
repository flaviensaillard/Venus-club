using System;

namespace VenusMod
{
    public enum EconomieAutorisation { Aucune, VentesEtBonus, FraisCreche }
    // Ne stocke aucun accord dans le fichier du mod avant confirmation explicite.
    public sealed class ConsentementEconomie
    {
        private EtatPartie session;
        public EconomieAutorisation EnAttente { get; private set; }
        public void Annuler() { session = null; EnAttente = EconomieAutorisation.Aucune; }
        public bool Demander(EtatPartie etat, EconomieAutorisation type, bool disponible)
        {
            Annuler();
            if (etat == null || !etat.Actif || !disponible || (type != EconomieAutorisation.VentesEtBonus && type != EconomieAutorisation.FraisCreche)) return false;
            if ((type == EconomieAutorisation.VentesEtBonus && etat.BonusRevenusActif) || (type == EconomieAutorisation.FraisCreche && etat.FraisReelsCrecheActifs)) return false;
            session = etat; EnAttente = type; return true;
        }
        public bool Confirmer(EtatPartie etat, EconomieAutorisation type, bool disponible, Action avantBonus)
        {
            bool valide = etat != null && object.ReferenceEquals(session, etat) && EnAttente == type && type != EconomieAutorisation.Aucune && etat.Actif && disponible;
            Annuler();
            if (!valide) return false;
            if (type == EconomieAutorisation.VentesEtBonus)
            {
                if (etat.BonusRevenusActif) return false;
                // Le pont doit oublier toutes les interactions déjà en cours.
                if (avantBonus != null) avantBonus();
                // Un ancien montant différent ne s'applique qu'après ce consentement renouvelé.
                etat.MontantBonusConfigure = false;
                etat.BonusRevenusActif = true;
                return true;
            }
            if (type == EconomieAutorisation.FraisCreche)
            {
                if (etat.FraisReelsCrecheActifs) return false;
                etat.TarifCrecheConfigure = false;
                etat.FraisReelsCrecheActifs = true;
                return true;
            }
            return false;
        }
    }
}
