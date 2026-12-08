using System;
using System.Collections.Generic;
using VenusMod;

public static class VenusNotificationsTests
{
    private static void Verifier(bool ok, string message) { if (!ok) throw new Exception(message); }
    public static void Main()
    {
        var etat = new EtatPartie();
        var adulte = new PersonnageEtat { Identifiant = "a", Age = 23, MajoriteConfirmee = true };
        var mineur = new PersonnageEtat { Identifiant = "b", Age = 12, MajoriteConfirmee = true, GrossesseTest = true, DateDebutGrossesse = 1 };
        etat.Personnages.Add(adulte); etat.Personnages.Add(mineur);
        Verifier(etat.CommencerTest(adulte, 2), "démarrage");
        Notifications.MettreAJour(etat, 2);
        Notifications.MettreAJour(etat, 2);
        Verifier(etat.Alertes.Count == 1 && etat.Alertes[0].Personnage == "a", "début unique et mineur exclu");
        Notifications.MettreAJour(etat, 11);
        Verifier(etat.Alertes.Count == 1, "avant terme");
        Notifications.MettreAJour(etat, 12);
        Notifications.MettreAJour(etat, 12);
        Verifier(etat.Alertes.Count == 2, "échéance unique");
        bool refuse = false;
        try { Notifications.MettreAJour(etat, 11); } catch (InvalidOperationException) { refuse = true; }
        Verifier(refuse, "retour arrière refusé");
        Verifier(etat.EffacerTest(adulte) && etat.Alertes.Count == 0, "effacement des messages de démo");
        Verifier(etat.CommencerTest(adulte, 12), "redémarrer une démo");
        Notifications.MettreAJour(etat, 12);
        Verifier(etat.Alertes.Count == 1, "nouveau message après effacement");
        var etapes = new EtatPartie { Actif = true };
        var suiviEtape = new PersonnageEtat { Identifiant = "s", Age = 23, MajoriteConfirmee = true, DateDebutGrossesse = 1 };
        var profilEtape = new List<ProfilJeu> { new ProfilJeu { Dossier = "s", Age = 23 } };
        etapes.Personnages.Add(suiviEtape);
        Notifications.MettreAJour(etapes, 1, profilEtape);
        Notifications.MettreAJour(etapes, 4, profilEtape);
        Notifications.MettreAJour(etapes, 4, profilEtape);
        Verifier(etapes.Alertes.Count == 2 && etapes.Alertes[1].Texte.Contains("Troisième jour"), "étape trois unique");
        Notifications.MettreAJour(etapes, 8, profilEtape);
        Verifier(etapes.Alertes.Count == 3 && etapes.Alertes[2].Texte.Contains("Septième jour"), "étape sept unique");
        Notifications.MettreAJour(etapes, 11, profilEtape);
        Verifier(etapes.Alertes.Count == 4 && Notifications.NombreNonLusVisibles(etapes, profilEtape) == 1, "terme et messages visibles sans multiplication de badges");
        var etapesSautees = new EtatPartie { Actif = true };
        etapesSautees.Personnages.Add(new PersonnageEtat { Identifiant = "s", Age = 23, MajoriteConfirmee = true, DateDebutGrossesse = 1 });
        Notifications.MettreAJour(etapesSautees, 6, profilEtape);
        Verifier(etapesSautees.Alertes.Count == 1, "pas de rejeu des jours intermédiaires non observés");
        var postnatal = new EtatPartie { Actif = true };
        postnatal.Personnages.Add(new PersonnageEtat { Identifiant = "s", Age = 23, MajoriteConfirmee = true, DernierAccouchement = 10, LaitCollecte = 2 });
        Notifications.MettreAJour(postnatal, 11, profilEtape);
        Verifier(postnatal.Alertes.Count == 0, "aucune fin de repos prématurée");
        Notifications.MettreAJour(postnatal, 12, profilEtape);
        Notifications.MettreAJour(postnatal, 12, profilEtape);
        Verifier(postnatal.Alertes.Count == 1 && postnatal.Alertes[0].Cle.StartsWith("post-repos:") && postnatal.Alertes[0].Texte.Contains("pas encore appliquée"), "fin de repos unique et limite annoncée");
        Notifications.MettreAJour(postnatal, 15, profilEtape);
        Notifications.MettreAJour(postnatal, 15, profilEtape);
        Verifier(postnatal.Alertes.Count == 2 && postnatal.Alertes[1].Cle.StartsWith("post-lactation:") && postnatal.Personnages[0].LaitCollecte == 2, "fin de lactation sans perte du stock");
        var sautee = new EtatPartie { Actif = true };
        sautee.Personnages.Add(new PersonnageEtat { Identifiant = "s", Age = 23, MajoriteConfirmee = true, DernierAccouchement = 10 });
        Notifications.MettreAJour(sautee, 16, profilEtape);
        Verifier(sautee.Alertes.Count == 0, "pas de rattrapage des étapes postnatales sautées");
        var repetitions = new EtatPartie { Actif = true };
        var rep = new PersonnageEtat { Identifiant = "r", Age = 24, MajoriteConfirmee = true, Contraception = false };
        repetitions.Personnages.Add(rep);
        Verifier(repetitions.EnregistrerEvenement(rep, 1, true, Protection.Absente, 1, 1, 0) == EtatResultat.Grossesse && rep.NumeroGrossesse == 1, "premier numéro");
        Notifications.MettreAJour(repetitions, 1);
        Verifier(repetitions.Interrompre(rep, 1), "interruption de la première grossesse");
        Verifier(repetitions.EnregistrerEvenement(rep, 1, true, Protection.Absente, 1, 1, 0) == EtatResultat.Grossesse && rep.NumeroGrossesse == 2, "nouvelle grossesse le même jour");
        Notifications.MettreAJour(repetitions, 1);
        Verifier(repetitions.Alertes.Count == 3 && repetitions.Alertes[0].Cle.EndsWith("#1") && repetitions.Alertes[2].Cle.EndsWith("#2"), "messages distincts le même jour");
        Verifier(repetitions.Interrompre(rep, 1) && repetitions.Alertes[1].Cle != repetitions.Alertes[3].Cle, "interruptions distinctes");
        var maxNumero = new PersonnageEtat { Identifiant = "max", Age = 25, MajoriteConfirmee = true, NumeroGrossesse = Int32.MaxValue };
        Verifier(!repetitions.CommencerTest(maxNumero, 1) && repetitions.EnregistrerEvenement(maxNumero, 1, true, Protection.Absente, 1, 1, 0) == EtatResultat.Ineligible && !maxNumero.Enceinte, "numéro saturé refusé sans mutation");
        var creche = new EtatPartie { Actif = true };
        var mere = new PersonnageEtat { Identifiant = "p", Age = 21, MajoriteConfirmee = true, BebeCreche = 1 };
        var autre = new PersonnageEtat { Identifiant = "q", Age = 21, MajoriteConfirmee = true, BebeCreche = 1 };
        creche.Personnages.Add(mere); creche.Personnages.Add(autre);
        var profils = new List<ProfilJeu> { new ProfilJeu { Dossier = "p", Age = 21 } };
        for (int jour = 0; jour < 6; jour++) { Notifications.MettreAJourCreche(creche, jour, profils); Notifications.MettreAJourCreche(creche, jour, profils); }
        Verifier(creche.Alertes.Count == 1, "aucun nouveau bulletin tant qu'une décision attend");
        var bulletin = creche.Alertes[0];
        string option; int cout;
        Verifier(Notifications.OptionCreche(bulletin, 1, out option, out cout), "option disponible");
        for (int type = 1; type <= 4; type++)
            for (int choix = 1; choix <= 2; choix++)
            {
                var evenement = new Notification { TypeCreche = type };
                string nomOption; int fraisSupplementaires;
                Verifier(Notifications.OptionCreche(evenement, choix, out nomOption, out fraisSupplementaires) && fraisSupplementaires == 0, "aucun double coût par événement");
            }
        bulletin.Lue = true;
        Verifier(Notifications.NombreNonLusVisibles(creche, profils) == 1, "décision non résolue reste signalée");
        Verifier(!Notifications.ResoudreCreche(creche, profils, new Notification { TypeCreche = 1 }, 1), "bulletin étranger exclu");
        Verifier(!Notifications.ResoudreCreche(creche, profils, bulletin, 3) && bulletin.ChoixCreche == 0, "choix invalide exclu");
        creche.Actif = false;
        Verifier(!Notifications.ResoudreCreche(creche, profils, bulletin, 1), "décision refusée si mod désactivé");
        creche.Actif = true;
        profils[0].Age = 17;
        Verifier(!Notifications.ResoudreCreche(creche, profils, bulletin, 1), "décision refusée si profil non éligible");
        profils[0].Age = 21;
        mere.BebeCreche = 0;
        Verifier(!Notifications.ResoudreCreche(creche, profils, bulletin, 1), "décision refusée sans enfant en crèche");
        mere.BebeCreche = 1;
        int variation = Notifications.VariationAmbiance(bulletin, 1);
        Verifier(mere.AmbianceCreche == 50 && !mere.AmbianceCrecheInitialisee, "ambiance neutre des anciennes données");
        Verifier(Notifications.ResoudreCreche(creche, profils, bulletin, 1) && bulletin.ChoixCreche == 1 && bulletin.CoutSimuleCreche == cout, "décision enregistrée une fois");
        Verifier(mere.AmbianceCreche == 50 + variation && bulletin.VariationAmbianceCreche == variation && creche.CoutEvenementsCrecheSimule == cout, "conséquence visible et coût simulé");
        Verifier(!Notifications.ResoudreCreche(creche, profils, bulletin, 2) && mere.AmbianceCreche == 50 + variation && creche.CoutEvenementsCrecheSimule == cout, "décision non répétable");
        Verifier(Notifications.NombreNonLusVisibles(creche, profils) == 0, "badge effacé après décision");
        for (int jour = 6; jour < 9; jour++) Notifications.MettreAJourCreche(creche, jour, profils);
        Verifier(creche.Alertes.Count == 2, "nouveau bulletin possible après décision");
        foreach (var alerte in creche.Alertes) Verifier(alerte.Personnage == "p" && alerte.Cle.StartsWith("creche:"), "réservé aux profils confirmés présents");
        var limite = creche.Alertes[1];
        mere.AmbianceCrecheInitialisee = true; mere.AmbianceCrecheMod = 99;
        Verifier(Notifications.ResoudreCreche(creche, profils, limite, 1) && mere.AmbianceCreche == 100 && limite.VariationAmbianceCreche == 1, "plafond et variation réelle");
        creche.Actif = false;
        for (int jour = 9; jour < 12; jour++) Notifications.MettreAJourCreche(creche, jour, profils);
        Verifier(creche.Alertes.Count == 2, "aucun bulletin si mod désactivé");
        creche.Actif = true;
        creche.Personnages.Add(new PersonnageEtat { Identifiant = "P", Age = 21, MajoriteConfirmee = true, BebeCreche = 1 });
        for (int jour = 12; jour < 15; jour++) Notifications.MettreAJourCreche(creche, jour, profils);
        Verifier(creche.Alertes.Count == 2, "doublon ambigu exclu");
        creche.DernierJour = 12;
        bool retourRefuse = false;
        try { Notifications.MettreAJourCreche(creche, 11, profils); } catch (InvalidOperationException) { retourRefuse = true; }
        Verifier(retourRefuse, "retour arrière refusé");
        var badgeEtat = new EtatPartie { Actif = true };
        var badgeProfil = new List<ProfilJeu> { new ProfilJeu { Dossier = "p", Age = 21 } };
        var badgePers = new PersonnageEtat { Identifiant = "p", Age = 21, MajoriteConfirmee = true, DateDebutGrossesse = 1 };
        var nonRevalidee = new PersonnageEtat { Identifiant = "z", Age = 21, MajoriteConfirmee = true, DateDebutGrossesse = 1 };
        badgeEtat.Personnages.Add(badgePers); badgeEtat.Personnages.Add(nonRevalidee);
        Notifications.MettreAJour(badgeEtat, 1, badgeProfil);
        Verifier(badgeEtat.Alertes.Count == 1 && Notifications.NombreNonLusVisibles(badgeEtat, badgeProfil) == 1, "badge et revalidation");
        Notifications.MettreAJour(badgeEtat, 11, badgeProfil);
        Verifier(badgeEtat.Alertes.Count == 2 && Notifications.NombreNonLusVisibles(badgeEtat, badgeProfil) == 1, "badge compte le dernier message visible");
        badgeEtat.Alertes[1].Lue = true;
        Verifier(Notifications.NombreNonLusVisibles(badgeEtat, badgeProfil) == 1, "ancien message non lu reste signalé");
        Verifier(Object.ReferenceEquals(Notifications.ProchainMessageSuivi(badgeEtat, "P"), badgeEtat.Alertes[0]), "message le plus ancien non lu proposé");
        badgeEtat.Alertes[0].Lue = true;
        Verifier(Notifications.NombreNonLusVisibles(badgeEtat, badgeProfil) == 0 && Object.ReferenceEquals(Notifications.ProchainMessageSuivi(badgeEtat, "p"), badgeEtat.Alertes[1]), "dernier message lisible après lecture");
        badgeEtat.Alertes.Add(new Notification { Cle = "creche:p:11", Personnage = "p" });
        Verifier(Notifications.NombreNonLusVisibles(badgeEtat, badgeProfil) == 1, "catégories distinctes");
        badgeProfil[0].Age = 17;
        Verifier(Notifications.NombreNonLusVisibles(badgeEtat, badgeProfil) == 0, "badge masque un profil devenu inéligible");
        badgeProfil[0].Age = 21;
        badgeEtat.Personnages.Add(new PersonnageEtat { Identifiant = "P", Age = 21, MajoriteConfirmee = true, DateDebutGrossesse = 1 });
        Notifications.MettreAJour(badgeEtat, 12, badgeProfil);
        Verifier(badgeEtat.Alertes.Count == 3, "doublon exclu des nouvelles notifications");
        Verifier(Notifications.NombreNonLusVisibles(badgeEtat, badgeProfil) == 0, "doublon exclu du badge");
        Console.WriteLine("Tous les tests de notifications sont passes.");
    }
}
