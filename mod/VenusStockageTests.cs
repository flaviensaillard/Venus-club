using System;
using System.IO;
using VenusMod;

public static class VenusStockageTests
{
    private static void Verifier(bool ok, string message)
    {
        if (!ok) throw new Exception("ECHEC : " + message);
    }
    public static void Main()
    {
        string baseDir = Path.Combine(Path.GetTempPath(), "venus-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(baseDir);
        try
        {
            string original = Path.Combine(baseDir, "save.sav_1");
            File.WriteAllText(original, "partie originale");
            var depot = new Stockage(Path.Combine(baseDir, "mod"));
            Verifier(depot.Charger("save.sav_1", original) == null, "slot absent");
            var etat = new EtatPartie { Actif = true, BonusRevenusActif = true, DernierJour = 4, JourVentesCocktailsCode = 4, NombreCocktailsSoir = 2, RecettesCocktailsSoir = 300, JourBudgetCrecheCode = 4, CoutCumuleCrecheSimule = 500, JoursComptabilisesCreche = 2, JourBudgetComptabiliseCode = 4, DernierCoutCrecheSimule = 250, CoutEvenementsCrecheSimule = 35, FraisReelsCrecheActifs = true, VersionTarifReelCreche = 1, JourFraisReelsCrecheCode = 4, FraisCrechePreleves = 250, FraisCrecheNonPreleves = 100 };
            etat.ReglerProbabilites(3500, 10);
            etat.ReglerTarifCreche(225);
            etat.ReglerMontantBonus(250);
            etat.Personnages.Add(new PersonnageEtat { Identifiant = "Kimmy Granger", Age = 18, MajoriteConfirmee = true, Contraception = false, DateDebutGrossesse = 3, GrossesseTest = true, LaitCollecte = 2, CocktailsPrepares = 1, DerniereCollecteCodee = 5, NaissancesFilles = 1, NaissancesGarcons = 2, GrossessesJumelles = 1, BienEtreInitialise = true, BienEtreMod = 65, DernierSoutienCode = 4, DernierImpactAffectionCode = 5, TempsSoutienMod = 3, AmbianceCrecheInitialisee = true, AmbianceCrecheMod = 62, TransfertsEnfants = 3, NumeroGrossesse = 7, TemperamentModCode = 2, HistoriqueNaissances = new System.Collections.Generic.List<NaissanceArchive> { new NaissanceArchive { Jour = 4, Enfants = 2, Filles = 1, Garcons = 1, SexeDetaille = true, ChoixInitial = ChoixNaissance.Creche } } });
            etat.Personnages[0].AjouterSouvenir(4, "joueur", "Je suis là pour toi.");
            etat.Personnages[0].AjouterSouvenir(4, "decision", "Soutien confirmé.");
            etat.Alertes.Add(new Notification { Cle = "exemple", Personnage = "Kimmy Granger", Texte = "Message de test", Jour = 4, Lue = true, TypeCreche = 2, ChoixCreche = 1, CoutSimuleCreche = 35, VariationAmbianceCreche = 2 });
            depot.Enregistrer("save.sav_1", original, etat);
            var restaure = depot.Charger("save.sav_1", original);
            Verifier(restaure.Actif && restaure.BonusRevenusActif && restaure.FraisReelsCrecheActifs && restaure.JourFraisReelsCrecheCode == 4 && restaure.FraisCrechePreleves == 250 && restaure.FraisCrecheNonPreleves == 100 && restaure.JourBudgetCrecheCode == 4 && restaure.CoutCumuleCrecheSimule == 500 && restaure.JoursComptabilisesCreche == 2 && restaure.JourBudgetComptabiliseCode == 4 && restaure.DernierCoutCrecheSimule == 250 && restaure.CoutEvenementsCrecheSimule == 35 && restaure.JourVentesCocktailsCode == 4 && restaure.NombreCocktailsSoir == 2 && restaure.RecettesCocktailsSoir == 300 && restaure.MontantBonus == 100 && restaure.PointsSansPilule == 2000 && restaure.PointsAvecPilule == 50 && restaure.TarifCreche == 50 && restaure.Personnages.Count == 1 && restaure.Personnages[0].Identifiant == "Kimmy Granger" && !restaure.Personnages[0].Contraception && restaure.Personnages[0].DateDebutGrossesse == 3 && restaure.Personnages[0].GrossesseTest && restaure.Personnages[0].LaitCollecte == 2 && restaure.Personnages[0].CocktailsPrepares == 1 && restaure.Personnages[0].DerniereCollecteCodee == 5 && restaure.Personnages[0].NaissancesFilles == 1 && restaure.Personnages[0].NaissancesGarcons == 2 && restaure.Personnages[0].GrossessesJumelles == 1 && restaure.Personnages[0].BienEtre == 65 && restaure.Personnages[0].DernierSoutienCode == 4 && restaure.Personnages[0].TempsSoutienMod == 3 && restaure.Personnages[0].AmbianceCreche == 62 && restaure.Personnages[0].TransfertsEnfants == 3 && restaure.Personnages[0].NumeroGrossesse == 7 && restaure.Personnages[0].Temperament == TemperamentMod.Directe && restaure.Personnages[0].HistoriqueNaissances.Count == 1 && restaure.Personnages[0].HistoriqueNaissances[0].Jour == 4 && restaure.Personnages[0].HistoriqueNaissances[0].Filles == 1 && restaure.Personnages[0].HistoriqueNaissances[0].ChoixInitial == ChoixNaissance.Creche, "restauration des réglages et de la démo");
            Verifier(restaure.VersionTarifReelCreche == 1, "version du consentement réel sauvegardée");
            Verifier(restaure.Personnages[0].DernierImpactAffectionCode == 5, "compteur d'impact conservé par personnage");
            Verifier(restaure.Alertes.Count == 1 && restaure.Alertes[0].Texte == "Message de test" && restaure.Alertes[0].Lue && restaure.Alertes[0].TypeCreche == 2 && restaure.Alertes[0].ChoixCreche == 1 && restaure.Alertes[0].CoutSimuleCreche == 35 && restaure.Alertes[0].VariationAmbianceCreche == 2, "restauration des notifications");
            Verifier(File.ReadAllText(original) == "partie originale", "sauvegarde du jeu intacte");
            Verifier(depot.Charger("save.sav_1", original).DernierJour == 4, "restauration");
            Verifier(File.ReadAllText(Directory.GetFiles(Path.Combine(baseDir, "mod"), "*.json")[0]).Contains("\"Etat\""), "état réellement sérialisé");
            // Ancien fichier : les champs d'inventaire n'existaient pas encore.
            Verifier(restaure.Personnages[0].SouvenirsDialogues != null && restaure.Personnages[0].SouvenirsDialogues.Count == 2 && restaure.Personnages[0].SouvenirsDialogues[0].Texte == "Je suis là pour toi.", "mémoire par personnage sauvegardée");
            string slot = Directory.GetFiles(Path.Combine(baseDir, "mod"), "*.json")[0];
            string json = File.ReadAllText(slot);
            string ancien = json.Replace("\"SouvenirsDialogues\":", "\"AncienneMemoire\":").Replace("\"TemperamentModCode\":2", "\"AncienTemperament\":2")
                .Replace("\"HistoriqueNaissances\":", "\"AncienHistoriqueNaissances\":")
                .Replace("\"NumeroGrossesse\":7", "\"AncienNumeroGrossesse\":7")
                .Replace("\"JourBudgetComptabiliseCode\":4", "\"AncienJourComptabilise\":4")
                .Replace("\"VersionTarifReelCreche\":1", "\"AncienneVersionTarif\":1")
                .Replace("\"FraisReelsCrecheActifs\":true", "\"AnciensFraisActifs\":true")
                .Replace("\"JourFraisReelsCrecheCode\":4", "\"AncienJourFrais\":4")
                .Replace("\"FraisCrechePreleves\":250", "\"AnciensFraisPayes\":250")
                .Replace("\"FraisCrecheNonPreleves\":100", "\"AnciensFraisNonPayes\":100")
                .Replace("\"TransfertsEnfants\":3", "\"AnciensTransferts\":3")
                .Replace("\"JourBudgetCrecheCode\":4", "\"AncienJourBudget\":4")
                .Replace("\"CoutCumuleCrecheSimule\":500", "\"AncienCumul\":500")
                .Replace("\"JoursComptabilisesCreche\":2", "\"AnciensJoursComptabilises\":2")
                .Replace("\"DernierCoutCrecheSimule\":250", "\"AncienDernierCout\":250")
                .Replace("\"CoutEvenementsCrecheSimule\":35", "\"AncienCoutEvenements\":35")
                .Replace("\"JourVentesCocktailsCode\":4", "\"AncienJourVentes\":4")
                .Replace("\"NombreCocktailsSoir\":2", "\"AncienNombreCocktails\":2")
                .Replace("\"RecettesCocktailsSoir\":300", "\"AnciennesRecettesCocktails\":300")
                .Replace("\"AmbianceCrecheInitialisee\":true", "\"AncienneAmbianceInitialisee\":true")
                .Replace("\"AmbianceCrecheMod\":62", "\"AncienneAmbiance\":62")
                .Replace("\"VariationAmbianceCreche\":2", "\"AncienneVariation\":2")
                .Replace("\"MontantBonusConfigure\":true", "\"AncienMontantBonusConfigure\":true")
                .Replace("\"MontantBonusEnregistre\":250", "\"AncienMontantBonusEnregistre\":250")
                .Replace("\"BonusRevenusActif\":true", "\"AncienBonusRevenus\":true")
                .Replace("\"BienEtreInitialise\":true", "\"AncienBienEtreInitialise\":true")
                .Replace("\"BienEtreMod\":65", "\"AncienBienEtreMod\":65")
                .Replace("\"DernierImpactAffectionCode\":5", "\"AncienImpact\":5")
                .Replace("\"DernierSoutienCode\":4", "\"AncienDernierSoutien\":4")
                .Replace("\"TempsSoutienMod\":3", "\"AncienTempsSoutien\":3")
                .Replace("\"TypeCreche\":2", "\"AncienTypeCreche\":2")
                .Replace("\"ChoixCreche\":1", "\"AncienChoixCreche\":1")
                .Replace("\"CoutSimuleCreche\":35", "\"AncienCoutSimuleCreche\":35")
                .Replace("\"TarifCrecheConfigure\":true", "\"AncienTarifConfigure\":true")
                .Replace("\"TarifCrecheMontant\":225", "\"AncienTarifMontant\":225")
                .Replace("\"ProbabilitesConfigurees\":true", "\"AncienneConfiguration\":true")
                .Replace("\"ProbabiliteSansPilulePoints\":3500", "\"AncienSans\":3500")
                .Replace("\"ProbabiliteAvecPilulePoints\":10", "\"AncienAvec\":10")
                .Replace("\"LaitCollecte\":2", "\"AncienLait\":2")
                .Replace("\"CocktailsPrepares\":1", "\"AnciensCocktails\":1")
                .Replace("\"DerniereCollecteCodee\":5", "\"AncienneCollecte\":5")
                .Replace("\"NaissancesFilles\":1", "\"AnciennesFilles\":1")
                .Replace("\"NaissancesGarcons\":2", "\"AnciensGarcons\":2")
                .Replace("\"GrossessesJumelles\":1", "\"AnciensJumeaux\":1");
            Verifier(ancien != json && !ancien.Contains("\"LaitCollecte\"") && !ancien.Contains("\"CocktailsPrepares\"") && !ancien.Contains("\"DerniereCollecteCodee\"") && !ancien.Contains("\"NaissancesFilles\"") && !ancien.Contains("\"NaissancesGarcons\"") && !ancien.Contains("\"GrossessesJumelles\""), "simulation ancienne version");
            File.WriteAllText(slot, ancien);
            var ancienEtat = depot.Charger("save.sav_1", original);
            Verifier(ancienEtat.VersionTarifReelCreche == 0 && !ancienEtat.FraisCrecheAutorises, "ancien état ne renouvelle pas une autorisation de prélèvement");
            Verifier(ancienEtat.Personnages[0].DernierImpactAffectionCode == 0, "ancien état sans compteur d'impact compatible");
            Verifier(ancienEtat.Personnages[0].SouvenirsDialogues == null, "ancienne sauvegarde sans mémoire compatible");
            Verifier(!ancienEtat.BonusRevenusActif && !ancienEtat.FraisReelsCrecheActifs && ancienEtat.JourFraisReelsCrecheCode == 0 && ancienEtat.FraisCrechePreleves == 0 && ancienEtat.FraisCrecheNonPreleves == 0 && ancienEtat.JourBudgetCrecheCode == 0 && ancienEtat.CoutCumuleCrecheSimule == 0 && ancienEtat.JoursComptabilisesCreche == 0 && ancienEtat.JourBudgetComptabiliseCode == 0 && ancienEtat.DernierCoutCrecheSimule == 0 && ancienEtat.CoutEvenementsCrecheSimule == 0 && ancienEtat.JourVentesCocktailsCode == 0 && ancienEtat.NombreCocktailsSoir == 0 && ancienEtat.RecettesCocktailsSoir == 0 && ancienEtat.MontantBonus == 100 && ancienEtat.Personnages[0].AmbianceCreche == 50 && ancienEtat.Personnages[0].TransfertsEnfants == 0 && ancienEtat.Personnages[0].NumeroGrossesse == 0 && ancienEtat.Personnages[0].TemperamentModCode == 0 && ancienEtat.Personnages[0].HistoriqueNaissances == null && ancienEtat.Alertes[0].VariationAmbianceCreche == 0 && ancienEtat.Personnages[0].BienEtre == 50 && ancienEtat.Personnages[0].TempsSoutienMod == 0 && ancienEtat.Personnages[0].DernierSoutienCode == 0 && ancienEtat.Alertes[0].TypeCreche == 0 && ancienEtat.Alertes[0].ChoixCreche == 0 && ancienEtat.Alertes[0].CoutSimuleCreche == 0 && ancienEtat.TarifCreche == 50 && ancienEtat.PointsSansPilule == 2000 && ancienEtat.PointsAvecPilule == 50 && ancienEtat.Personnages[0].LaitCollecte == 0 && ancienEtat.Personnages[0].CocktailsPrepares == 0 && ancienEtat.Personnages[0].DerniereCollecteCodee == 0 && ancienEtat.Personnages[0].NaissancesFilles == 0 && ancienEtat.Personnages[0].NaissancesGarcons == 0 && ancienEtat.Personnages[0].GrossessesJumelles == 0 && ancienEtat.Personnages[0].GrossesseTest, "ancien état conservé, inventaire initialisé");
            File.WriteAllText(slot, json);
            etat.DernierJour = 5;
            depot.Enregistrer("save.sav_1", original, etat);
            Verifier(depot.Charger("save.sav_1", original).DernierJour == 5, "remplacement annexe");
            Verifier(depot.Charger("autre", original) == null, "isolation entre slots");
            var autrePartie = new EtatPartie();
            autrePartie.Personnages.Add(new PersonnageEtat { Identifiant = "Kimmy Granger", Age = 18, MajoriteConfirmee = true });
            autrePartie.Personnages[0].AjouterSouvenir(5, "joueur", "Autre partie.");
            depot.Enregistrer("autre", original, autrePartie);
            Verifier(depot.Charger("autre", original).Personnages[0].SouvenirsDialogues[0].Texte == "Autre partie." && depot.Charger("save.sav_1", original).Personnages[0].SouvenirsDialogues[0].Texte == "Je suis là pour toi.", "mémoires isolées entre slots");
            File.WriteAllText(original, "nouvelle partie");
            bool refuse = false;
            try { depot.Charger("save.sav_1", original); }
            catch (InvalidDataException) { refuse = true; }
            Verifier(refuse, "sauvegarde remplacee detectee");
            bool nomRefuse = false;
            try { depot.Charger("../autre", original); }
            catch (ArgumentException) { nomRefuse = true; }
            Verifier(nomRefuse, "traversee de chemin refusee");
            Console.WriteLine("Tous les tests de stockage sont passes.");
        }
        finally { Directory.Delete(baseDir, true); }
    }
}
