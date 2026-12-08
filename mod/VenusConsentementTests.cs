using System;
using VenusMod;
public static class VenusConsentementTests
{
    static void V(bool ok, string message) { if (!ok) throw new Exception(message); }
    public static void Main()
    {
        var c = new ConsentementEconomie(); var a = new EtatPartie(); var b = new EtatPartie { Actif = true };
        V(!a.FraisReelsCrecheActifs && !a.BonusRevenusActif, "désactivés par défaut");
        V(!c.Demander(a, EconomieAutorisation.FraisCreche, true), "suivi désactivé");
        a.Actif = true;
        V(!c.Confirmer(a, EconomieAutorisation.FraisCreche, true, null), "confirmation sans demande refusée");
        V(!c.Demander(a, EconomieAutorisation.FraisCreche, false), "économie indisponible");
        a.ReglerTarifCreche(225);
        V(c.Demander(a, EconomieAutorisation.FraisCreche, true) && !a.FraisReelsCrecheActifs && a.AncienTarifDifferent, "premier clic sans mutation");
        V(!c.Confirmer(b, EconomieAutorisation.FraisCreche, true, null) && !a.FraisReelsCrecheActifs && !b.FraisReelsCrecheActifs, "autre session refusée");
        V(c.Demander(a, EconomieAutorisation.FraisCreche, true), "demande renouvelée");
        V(!c.Confirmer(a, EconomieAutorisation.FraisCreche, false, null) && !a.FraisReelsCrecheActifs && a.AncienTarifDifferent, "indisponibilité à la confirmation");
        V(c.Demander(a, EconomieAutorisation.FraisCreche, true), "demande avant suspension");
        a.Actif = false;
        V(!c.Confirmer(a, EconomieAutorisation.FraisCreche, true, null) && !a.FraisReelsCrecheActifs, "suivi arrêté entre demande et confirmation");
        a.Actif = true;
        V(c.Demander(a, EconomieAutorisation.FraisCreche, true), "seconde demande"); c.Annuler();
        V(!c.Confirmer(a, EconomieAutorisation.FraisCreche, true, null) && !a.FraisReelsCrecheActifs, "annulation");
        V(c.Demander(a, EconomieAutorisation.FraisCreche, true) && c.Confirmer(a, EconomieAutorisation.FraisCreche, true, null) && a.FraisCrecheAutorises && !a.AncienTarifDifferent, "accord explicite sur règle fixe");
        var ancienne = new EtatPartie { Actif = true, FraisReelsCrecheActifs = true, JourBudgetCrecheCode = 5 };
        V(!ancienne.FraisCrecheAutorises && c.Demander(ancienne, EconomieAutorisation.FraisCreche, true), "ancien accord suspendu et reconfirmation possible");
        V(c.Confirmer(ancienne, EconomieAutorisation.FraisCreche, true, null) && ancienne.FraisCrecheAutorises && ancienne.JourFraisReelsCrecheCode == 5, "nouvel accord sans rattrapage");
        a.ReglerMontantBonus(250); int nettoyages = 0;
        V(c.Demander(a, EconomieAutorisation.VentesEtBonus, true), "demande ventes");
        V(!c.Confirmer(a, EconomieAutorisation.FraisCreche, true, null) && !a.BonusRevenusActif, "mauvais type refusé");
        V(c.Demander(a, EconomieAutorisation.VentesEtBonus, true), "nouvelle demande");
        bool exception = false; try { c.Confirmer(a, EconomieAutorisation.VentesEtBonus, true, () => { throw new Exception(); }); } catch (Exception) { exception = true; }
        V(exception && !a.BonusRevenusActif && a.AncienBonusDifferent, "échec nettoyage ne modifie rien");
        V(c.Demander(a, EconomieAutorisation.VentesEtBonus, true) && c.Confirmer(a, EconomieAutorisation.VentesEtBonus, true, () => nettoyages++) && nettoyages == 1 && a.BonusRevenusActif && !a.AncienBonusDifferent, "consentement ventes et nettoyage");
        V(!c.Confirmer(a, EconomieAutorisation.VentesEtBonus, true, null), "confirmation non rejouable");
        Console.WriteLine("Tests de consentement économique réussis.");
    }
}
