using System;
using System.Collections.Generic;
using VenusMod;

public static class VenusEtatTests
{
    private static void Verifier(bool ok, string texte)
    {
        if (!ok) throw new Exception("ECHEC : " + texte);
    }

    public static void Main()
    {
        var etat = new EtatPartie();
        Verifier(etat.PointsSansPilule == 2000 && etat.PointsAvecPilule == 50, "probabilités par défaut");
        etat.ReglerProbabilites(3500, 10);
        Verifier(etat.PointsSansPilule == 2000 && etat.PointsAvecPilule == 50, "probabilités configurées");
        bool reglageRefuse = false;
        try { etat.ReglerProbabilites(10001, 0); } catch (ArgumentOutOfRangeException) { reglageRefuse = true; }
        Verifier(reglageRefuse && etat.PointsSansPilule == 2000, "réglage hors limites refusé sans modification");
        Verifier(etat.MontantBonus == 100, "bonus par défaut");
        etat.ReglerMontantBonus(250);
        Verifier(etat.MontantBonus == 100 && etat.AncienBonusDifferent, "ancien montant ignoré, bonus réel suspendu");
        bool bonusRefuse = false;
        try { etat.ReglerMontantBonus(10001); } catch (ArgumentOutOfRangeException) { bonusRefuse = true; }
        Verifier(bonusRefuse && etat.MontantBonus == 100, "bonus invalide refusé");
        Verifier(etat.TarifCreche == 100, "tarif crèche par défaut");
        etat.ReglerTarifCreche(125);
        Verifier(etat.TarifCreche == 100 && etat.AncienTarifDifferent, "ancien tarif ignoré, débit réel suspendu");
        bool tarifRefuse = false;
        try { etat.ReglerTarifCreche(-1); } catch (ArgumentOutOfRangeException) { tarifRefuse = true; }
        Verifier(tarifRefuse && etat.TarifCreche == 100, "tarif invalide refusé");
        var profilCout = new ProfilJeu { Dossier = "cout", Age = 20 };
        etat.Personnages.Add(new PersonnageEtat { Identifiant = "cout", Age = 20, MajoriteConfirmee = true, BebeCreche = 2, BebePlaces = 3 });
        Verifier(etat.EstimerCoutCreche(new List<ProfilJeu> { profilCout }) == 200, "coût uniquement des enfants gardés");
        bool doublonRefuse = false;
        try { etat.EstimerCoutCreche(new List<ProfilJeu> { profilCout, profilCout }); } catch (InvalidOperationException) { doublonRefuse = true; }
        Verifier(doublonRefuse, "profil en double refusé");
        bool mineurAmbigu = false;
        try { etat.EstimerCoutCreche(new List<ProfilJeu> { profilCout, new ProfilJeu { Dossier = "COUT", Age = 12 } }); } catch (InvalidOperationException) { mineurAmbigu = true; }
        Verifier(mineurAmbigu, "le calcul de coût refuse les doublons même si l'un est mineur");
        var budget = new EtatPartie { Actif = true };
        var budgetProfil = new List<ProfilJeu> { new ProfilJeu { Dossier = "b", Age = 22 } };
        budget.Personnages.Add(new PersonnageEtat { Identifiant = "b", Age = 22, MajoriteConfirmee = true, BebeCreche = 2 });
        Verifier(!budget.ComptabiliserCreche(0, budgetProfil) && budget.CoutCumuleCrecheSimule == 0, "première observation sans facturation rétroactive");
        Verifier(budget.ComptabiliserCreche(1, budgetProfil) && budget.CoutCumuleCrecheSimule == 200 && budget.JoursComptabilisesCreche == 1 && budget.DernierCoutCrecheSimule == 200, "un jour simulé");
        Verifier(!budget.ComptabiliserCreche(1, budgetProfil) && budget.CoutCumuleCrecheSimule == 200, "aucun double comptage");
        Verifier(!budget.ComptabiliserCreche(4, budgetProfil) && budget.CoutCumuleCrecheSimule == 200, "jours manqués non inventés");
        budget.Actif = false;
        Verifier(!budget.ComptabiliserCreche(5, budgetProfil) && budget.CoutCumuleCrecheSimule == 200, "désactivation sans frais");
        budget.Actif = true;
        budget.DernierJour = 7;
        bool incoherenceJour = false;
        try { budget.ComptabiliserCreche(6, budgetProfil); } catch (InvalidOperationException) { incoherenceJour = true; }
        Verifier(incoherenceJour && budget.CoutCumuleCrecheSimule == 200 && budget.JourBudgetCrecheCode == 6, "jour du jeu plus ancien refusé avant comptabilisation");
        budget.DernierJour = -1;
        bool ancienJour = false;
        try { budget.ComptabiliserCreche(4, budgetProfil); } catch (InvalidOperationException) { ancienJour = true; }
        Verifier(ancienJour && budget.CoutCumuleCrecheSimule == 200, "retour arrière refusé");
        budget.CoutCumuleCrecheSimule = Int64.MaxValue;
        bool deborde = false;
        try { budget.ComptabiliserCreche(6, budgetProfil); } catch (OverflowException) { deborde = true; }
        Verifier(deborde && budget.JourBudgetCrecheCode == 6 && budget.CoutCumuleCrecheSimule == Int64.MaxValue, "débordement sans modification");
        var transfert = new EtatPartie { Actif = true };
        var parent = new PersonnageEtat { Identifiant = "parent", Age = 25, MajoriteConfirmee = true, Naissances = 2, BebeCreche = 1, BebePlaces = 1 };
        var profilsTransfert = new List<ProfilJeu> { new ProfilJeu { Dossier = "parent", Age = 25 } };
        transfert.Personnages.Add(parent);
        var enAttente = new Notification { Cle = "creche:parent:1", Personnage = "parent", TypeCreche = 1 };
        transfert.Alertes.Add(enAttente);
        Verifier(!transfert.DeplacerEnfant(profilsTransfert, "parent", ChoixNaissance.Placement) && parent.BebeCreche == 1, "dernière place conservée si une décision attend");
        Verifier(transfert.DeplacerEnfant(profilsTransfert, "parent", ChoixNaissance.Creche) && parent.BebeCreche == 2 && parent.BebePlaces == 0 && parent.Naissances == 2 && parent.TransfertsEnfants == 1, "accueil individuel sans nouvelle naissance");
        Verifier(transfert.DeplacerEnfant(profilsTransfert, "parent", ChoixNaissance.Placement) && parent.BebeCreche == 1 && parent.BebePlaces == 1, "un enfant peut partir si un autre reste");
        enAttente.ChoixCreche = 1;
        Verifier(transfert.DeplacerEnfant(profilsTransfert, "parent", ChoixNaissance.Placement) && parent.BebeCreche == 0 && parent.BebePlaces == 2, "départ après décision");
        Verifier(!transfert.DeplacerEnfant(profilsTransfert, "parent", ChoixNaissance.Placement) && parent.TransfertsEnfants == 3, "pas de transfert sans enfant");
        profilsTransfert.Add(new ProfilJeu { Dossier = "PARENT", Age = 25 });
        Verifier(!transfert.DeplacerEnfant(profilsTransfert, "parent", ChoixNaissance.Creche), "dossier dupliqué refusé");
        profilsTransfert.RemoveAt(1); transfert.Actif = false;
        Verifier(!transfert.DeplacerEnfant(profilsTransfert, "parent", ChoixNaissance.Creche), "transfert désactivé avec le mod");
        transfert.Actif = true; parent.TransfertsEnfants = Int32.MaxValue;
        Verifier(!transfert.DeplacerEnfant(profilsTransfert, "parent", ChoixNaissance.Creche) && parent.BebeCreche == 0 && parent.BebePlaces == 2, "débordement sans mutation");
        var tableau = new EtatPartie();
        var tableauProfils = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 25 }, new ProfilJeu { Dossier = "b", Age = 19 }, new ProfilJeu { Dossier = "c", Age = 25 } };
        tableau.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 25, MajoriteConfirmee = true, DateDebutGrossesse = 1, BebeCreche = 2, CocktailsPrepares = 3 });
        tableau.Personnages.Add(new PersonnageEtat { Identifiant = "b", Age = 19, MajoriteConfirmee = true, DateDebutGrossesse = 2, GrossesseTest = true, DernierAccouchement = 3, BebePlaces = 1 });
        tableau.Personnages.Add(new PersonnageEtat { Identifiant = "non-present", Age = 24, MajoriteConfirmee = true, DateDebutGrossesse = 1, BebeCreche = 50 });
        var resume = tableau.Resumer(tableauProfils, 3);
        Verifier(resume.Personnages == 3 && resume.Grossesses == 1 && resume.Demos == 1 && resume.Convalescences == 1 && resume.Lactations == 1 && resume.EnfantsCreche == 2 && resume.EnfantsPlaces == 1 && resume.Cocktails == 3, "synthèse limitée aux adultes présents");
        tableauProfils.Add(new ProfilJeu { Dossier = "A", Age = 17 });
        bool profilAmbigu = false;
        try { tableau.Resumer(tableauProfils, 3); } catch (InvalidOperationException) { profilAmbigu = true; }
        Verifier(profilAmbigu, "synthèse refuse les profils ambigus même mineurs");
        var datesLimites = new PersonnageEtat { Identifiant = "dates", Age = 22, MajoriteConfirmee = true, DateDebutGrossesse = Int32.MaxValue - 3, DernierAccouchement = Int32.MaxValue - 1 };
        Verifier(datesLimites.JoursRestants(0) == 10 && datesLimites.JoursRestants(Int32.MaxValue) == 7, "compteur de grossesse borné sans débordement");
        Verifier(datesLimites.EnConvalescence(Int32.MaxValue) && datesLimites.EnLactation(Int32.MaxValue) && datesLimites.EnPauseFertilite(Int32.MaxValue), "périodes sans débordement");
        budget.Actif = true;
        Verifier(!budget.EnregistrerNaissance(datesLimites, Int32.MaxValue, ChoixNaissance.Creche, 1), "pas de naissance prématurée près de la limite de date");
        var adulte = new PersonnageEtat { Identifiant = "test", Age = 23, MajoriteConfirmee = true };
        var mineur = new PersonnageEtat { Identifiant = "test2", Age = 12, MajoriteConfirmee = true };
        var inconnu = new PersonnageEtat { Identifiant = "test3", Age = 23 };
        Verifier(etat.EnregistrerEvenement(adulte, 1, true, Protection.Absente, 1, 1, 0) == EtatResultat.Desactive, "desactive par defaut");
        etat.Actif = true;
        Verifier(etat.EnregistrerEvenement(mineur, 1, true, Protection.Absente, 1, 1, 0) == EtatResultat.Ineligible, "mineur exclu");
        Verifier(etat.EnregistrerEvenement(inconnu, 1, true, Protection.Absente, 1, 1, 0) == EtatResultat.Ineligible, "majorite non confirmee exclue");
        Verifier(!etat.CommencerTest(mineur, 1) && !etat.CommencerTest(inconnu, 1), "demo reservee aux adultes confirmes");
        Verifier(etat.CommencerTest(adulte, 1) && adulte.GrossesseTest && adulte.JoursRestants(1) == 10, "demarrage demo");
        Verifier(!etat.EnregistrerNaissance(adulte, 11, ChoixNaissance.Creche, 1), "demo sans naissance de gameplay");
        Verifier(etat.EffacerTest(adulte) && !adulte.Enceinte, "effacement demo");
        Verifier(etat.EnregistrerEvenement(adulte, 1, false, Protection.Absente, 1, 1, 0) == EtatResultat.PasEvenement, "activite non compatible");
        Verifier(etat.EnregistrerEvenement(adulte, 1, true, Protection.Utilisee, 1, 1, 0) == EtatResultat.PasEvenement, "protection");
        Verifier(etat.EnregistrerEvenement(adulte, 1, true, Protection.Inconnue, 1, 1, 0) == EtatResultat.ProtectionInconnue, "protection inconnue");
        Verifier(etat.EnregistrerEvenement(adulte, 1, true, Protection.Absente, 1, 0, 0.5) == EtatResultat.AucunEffet, "probabilite pilule");
        adulte.Contraception = false;
        Verifier(etat.EnregistrerEvenement(adulte, 1, true, Protection.Absente, 1, 0, 0.5) == EtatResultat.Grossesse, "declenchement");
        Verifier(!etat.EnregistrerNaissance(adulte, 10, ChoixNaissance.Creche, 1), "pas de naissance prematuree");
        ChoixNaissance prefere = EtatPartie.PreferenceNaissance(adulte.Identifiant);
        Verifier(EtatPartie.PreferenceNaissance("TEST") == prefere, "préférence stable quelle que soit la casse");
        int effetNaissance = EtatPartie.VariationBienEtreNaissance(adulte, ChoixNaissance.Creche);
        Verifier(effetNaissance == 5 || effetNaissance == -5, "effet selon préférence");
        Verifier(etat.EnregistrerNaissance(adulte, 11, ChoixNaissance.Creche, 2), "naissance jour 10");
        Verifier(adulte.BienEtre == 50 + effetNaissance, "conséquence unique au terme");
        Verifier(!etat.EnregistrerNaissance(adulte, 11, ChoixNaissance.Creche, 1) && adulte.BienEtre == 50 + effetNaissance, "naissance non répétée");
        Verifier(adulte.BebeCreche == 2 && adulte.EnConvalescence(12) && !adulte.EnConvalescence(13), "convalescence");
        Verifier(adulte.HistoriqueNaissances.Count == 1 && adulte.HistoriqueNaissances[0].Jour == 11 && adulte.HistoriqueNaissances[0].Enfants == 2 && !adulte.HistoriqueNaissances[0].SexeDetaille && adulte.HistoriqueNaissances[0].ChoixInitial == ChoixNaissance.Creche, "archive sans détail inventé");
        Verifier(etat.Alertes.Count == 1 && etat.Alertes[0].Personnage == "test" && etat.Alertes[0].Cle == "naissance:test:11", "notification unique après naissance");
        Verifier(adulte.EnLactation(15) && !adulte.EnLactation(16), "lactation cinq jours");
        Verifier(etat.CollecterLait(adulte, 11), "collecte le jour de la naissance");
        Verifier(!etat.CollecterLait(adulte, 11), "une seule collecte par jour");
        Verifier(!etat.CollecterLait(adulte, 10), "collecte interdite avant naissance");
        Verifier(etat.CollecterLait(adulte, 12) && etat.CollecterLait(adulte, 13) && etat.CollecterLait(adulte, 14) && etat.CollecterLait(adulte, 15), "cinq jours de collecte");
        Verifier(adulte.LaitCollecte == 5 && !etat.CollecterLait(adulte, 16), "fin de lactation");
        Verifier(etat.PreparerCocktail(adulte) && adulte.LaitCollecte == 4 && adulte.CocktailsPrepares == 1, "préparation sans argent du jeu");
        Verifier(!etat.CollecterLait(adulte, 15), "pas de seconde collecte après préparation");
        etat.Actif = false;
        Verifier(!etat.PreparerCocktail(adulte) && !etat.CollecterLait(adulte, 15), "mod désactivé");
        etat.Actif = true;
        Verifier(etat.EnregistrerEvenement(adulte, 15, true, Protection.Absente, 1, 0, 0) == EtatResultat.PeriodeDeRepos, "pause fertilite");
        Verifier(etat.EnregistrerEvenement(adulte, 16, true, Protection.Absente, 1, 0, 0) == EtatResultat.Grossesse, "fin pause fertilite");
        var seconde = new PersonnageEtat { Identifiant = "autre", Age = 21, MajoriteConfirmee = true, DateDebutGrossesse = 2 };
        Verifier(etat.EnregistrerNaissanceDetaillee(seconde, 12, ChoixNaissance.Placement, 1, 1), "naissance de jumeaux en placement");
        Verifier(seconde.Naissances == 2 && seconde.BebePlaces == 2 && seconde.NaissancesFilles == 1 && seconde.NaissancesGarcons == 1 && seconde.GrossessesJumelles == 1, "statistiques détaillées");
        Verifier(seconde.HistoriqueNaissances.Count == 1 && seconde.HistoriqueNaissances[0].SexeDetaille && seconde.HistoriqueNaissances[0].Filles == 1 && seconde.HistoriqueNaissances[0].Garcons == 1 && seconde.HistoriqueNaissances[0].ChoixInitial == ChoixNaissance.Placement, "archive jumelle détaillée");
        Verifier(!etat.EnregistrerNaissanceDetaillee(seconde, 12, ChoixNaissance.Placement, 1, 1) && seconde.Naissances == 2, "pas de deuxième naissance");
        Verifier(etat.CollecterLait(seconde, 12) && !etat.CollecterLait(seconde, 12) && seconde.LaitCollecte == 1 && adulte.LaitCollecte == 4, "traite manuelle indépendante par personnage");
        var preferenceTest = new PersonnageEtat { Identifiant = "preference", Age = 25, MajoriteConfirmee = true, DateDebutGrossesse = 1, BienEtreInitialise = true, BienEtreMod = 2 };
        var preference = EtatPartie.PreferenceNaissance(preferenceTest.Identifiant);
        var contraire = preference == ChoixNaissance.Creche ? ChoixNaissance.Placement : ChoixNaissance.Creche;
        Verifier(etat.EnregistrerNaissance(preferenceTest, 11, contraire, 1) && preferenceTest.BienEtre == 0, "dernier mot du joueur, limite basse");
        Verifier(etat.Alertes[etat.Alertes.Count - 1].Texte.Contains("Bien-être du mod : -2"), "variation réelle limitée visible");
        var soutien = new PersonnageEtat { Identifiant = "soutien", Age = 20, MajoriteConfirmee = true, DateDebutGrossesse = 5 };
        Verifier(soutien.BienEtre == 50 && !etat.Soutenir(soutien, 4), "bien-être par défaut et date invalide");
        Verifier(etat.Soutenir(soutien, 5) && soutien.BienEtre == 55 && soutien.TempsSoutienMod == 1, "soutien manuel et coût en temps du mod");
        Verifier(!etat.Soutenir(soutien, 5) && soutien.BienEtre == 55, "un soutien par jour");
        Verifier(etat.Soutenir(soutien, 6) && soutien.BienEtre == 60 && soutien.TempsSoutienMod == 2, "soutien un autre jour");
        soutien.BienEtreMod = 99;
        Verifier(etat.Soutenir(soutien, 7) && soutien.BienEtre == 100 && !etat.Soutenir(soutien, 8), "plafond du bien-être");
        etat.Actif = false;
        Verifier(!etat.Soutenir(soutien, 8), "soutien désactivé si mod inactif");
        etat.Actif = true;
        var demo = new PersonnageEtat { Identifiant = "demo", Age = 20, MajoriteConfirmee = true, GrossesseTest = true, DateDebutGrossesse = 1 };
        Verifier(!etat.EnregistrerNaissanceDetaillee(demo, 11, ChoixNaissance.Creche, 1, 0), "démo exclue des naissances détaillées");
        Verifier(!etat.Soutenir(demo, 11), "soutien réel exclu pour une démo");
        Verifier(!etat.Interrompre(demo, 11), "démo ne peut pas être interrompue comme un suivi réel");
        var numeroInvalide = new PersonnageEtat { Identifiant = "numero", Age = 20, MajoriteConfirmee = true, DateDebutGrossesse = 1, NumeroGrossesse = -1 };
        Verifier(!etat.Interrompre(numeroInvalide, 1) && numeroInvalide.Enceinte && numeroInvalide.Interruptions == 0, "interruption refuse numéro invalide sans mutation");
        var suivi = new PersonnageEtat { Identifiant = "interruption", Age = 20, MajoriteConfirmee = true, DateDebutGrossesse = 5 };
        Verifier(!etat.Interrompre(suivi, 4) && suivi.Enceinte, "interruption avant début refusée");
        Verifier(etat.Interrompre(suivi, 6) && !suivi.Enceinte && suivi.Interruptions == 1, "interruption confirmée");
        Verifier(!etat.Interrompre(suivi, 6) && suivi.Interruptions == 1, "double interruption refusée");
        Verifier(etat.Alertes[etat.Alertes.Count - 1].Cle == "interruption:interruption:5", "notification interruption");
        etat.AvancerAuJour(20);
        bool retourRefuse = false;
        try { etat.AvancerAuJour(19); } catch (InvalidOperationException) { retourRefuse = true; }
        Verifier(retourRefuse, "retour arriere refuse");
        Console.WriteLine("Tous les tests sont passes.");
    }
}
