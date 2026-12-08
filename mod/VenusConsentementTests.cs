using System;
using VenusMod;
public static class VenusConsentementTests
{
    static void V(bool ok, string message) { if (!ok) throw new Exception(message); }
    public static void Main()
    {
        var c = new ConsentementEconomie(); var a = new EtatPartie(); var b = new EtatPartie { Actif = true };
        V(!a.BonusRevenusActif, "ventes désactivées par défaut");
        V(!c.Demander(a, EconomieAutorisation.VentesEtBonus, true), "suivi désactivé");
        a.Actif = true;
        V(!c.Demander(a, EconomieAutorisation.FraisCreche, true) && !c.Confirmer(a, EconomieAutorisation.FraisCreche, true, null), "crèche automatique sans interrupteur");
        V(!c.Confirmer(a, EconomieAutorisation.VentesEtBonus, true, null), "confirmation sans demande refusée");
        V(!c.Demander(a, EconomieAutorisation.VentesEtBonus, false), "économie indisponible");
        V(c.Demander(a, EconomieAutorisation.VentesEtBonus, true) && !a.BonusRevenusActif, "premier clic sans mutation");
        V(!c.Confirmer(b, EconomieAutorisation.VentesEtBonus, true, null) && !a.BonusRevenusActif && !b.BonusRevenusActif, "autre session refusée");
        V(c.Demander(a, EconomieAutorisation.VentesEtBonus, true), "demande renouvelée");
        V(!c.Confirmer(a, EconomieAutorisation.VentesEtBonus, false, null) && !a.BonusRevenusActif, "indisponibilité à la confirmation");
        V(c.Demander(a, EconomieAutorisation.VentesEtBonus, true), "demande avant suspension");
        a.Actif = false;
        V(!c.Confirmer(a, EconomieAutorisation.VentesEtBonus, true, null) && !a.BonusRevenusActif, "suivi arrêté entre demande et confirmation");
        a.Actif = true;
        V(c.Demander(a, EconomieAutorisation.VentesEtBonus, true), "seconde demande"); c.Annuler();
        V(!c.Confirmer(a, EconomieAutorisation.VentesEtBonus, true, null) && !a.BonusRevenusActif, "annulation");
        a.ReglerMontantBonus(250); int nettoyages = 0;
        V(c.Demander(a, EconomieAutorisation.VentesEtBonus, true), "demande ventes");
        V(!c.Confirmer(a, EconomieAutorisation.FraisCreche, true, null) && !a.BonusRevenusActif, "mauvais type refusé");
        V(c.Demander(a, EconomieAutorisation.VentesEtBonus, true), "nouvelle demande");
        bool exception = false; try { c.Confirmer(a, EconomieAutorisation.VentesEtBonus, true, () => { throw new Exception(); }); } catch (Exception) { exception = true; }
        V(exception && !a.BonusRevenusActif && a.AncienBonusDifferent, "échec nettoyage ne modifie rien");
        V(c.Demander(a, EconomieAutorisation.VentesEtBonus, true) && c.Confirmer(a, EconomieAutorisation.VentesEtBonus, true, () => nettoyages++) && nettoyages == 1 && a.BonusRevenusActif && !a.AncienBonusDifferent, "consentement ventes et nettoyage");
        V(!c.Confirmer(a, EconomieAutorisation.VentesEtBonus, true, null), "confirmation non rejouable");
        Console.WriteLine("Tests de consentement ventes réussis.");
    }
}
