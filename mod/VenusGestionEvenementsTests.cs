using System;
using System.Collections.Generic;
using VenusMod;
public static class FausseEconomie
{
    public static int money = 500;
    public static int moneyEarned = 50;
    public static int appels;
    public static bool erreurApresMutation;
    public static void EarnMoney(int amount) { appels++; money += amount; moneyEarned += amount; if (erreurApresMutation) throw new InvalidOperationException("erreur simulée"); }
}
public static class FausseEconomieIncompatible { public static float money; }
public static class VenusGestionEvenementsTests
{
    private static void V(bool ok, string m) { if (!ok) throw new Exception(m); }
    public static void Main()
    {
        var source = new object(); var autre = new object();
        var profils = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 23, Source = source } };
        var etat = new EtatPartie();
        V(GestionEvenements.Traiter(etat, profils, source, 1, Protection.Absente, 1, 1, 0) == EtatResultat.Desactive, "defaut inactif");
        etat.Actif = true;
        V(GestionEvenements.Traiter(etat, profils, autre, 1, Protection.Absente, 1, 1, 0) == EtatResultat.Ineligible, "identité distincte");
        profils.Add(new ProfilJeu { Dossier = "A", Age = 23, Source = autre });
        V(GestionEvenements.Traiter(etat, profils, source, 1, Protection.Absente, 1, 1, 0) == EtatResultat.Ineligible && etat.Personnages.Count == 0, "dossier dupliqué même avec sources différentes exclu");
        profils.RemoveAt(1);
        V(GestionEvenements.Traiter(etat, profils, source, 1, Protection.Inconnue, 1, 1, 0) == EtatResultat.ProtectionInconnue, "protection inconnue");
        V(GestionEvenements.Traiter(etat, profils, source, 1, Protection.Utilisee, 1, 1, 0) == EtatResultat.PasEvenement, "protégée");
        V(GestionEvenements.Traiter(etat, profils, source, 1, Protection.Absente, 1, 1, 0) == EtatResultat.Grossesse, "événement adulte confirmé");
        V(GestionEvenements.Traiter(etat, profils, source, 1, Protection.Absente, 1, 1, 0) == EtatResultat.DejaEnceinte, "déjà en cours");
        var bonus = new BonusRevenusJeu(typeof(FausseEconomie));
        V(!etat.BonusRevenusActif && !bonus.VerserPourService(etat, profils, source, 2, Protection.Absente, 100), "bonus désactivé par défaut");
        var consentement = new ConsentementEconomie();
        V(consentement.Demander(etat, EconomieAutorisation.VentesEtBonus, bonus.Disponible), "demande ventes et bonus");
        V(!bonus.VerserPourService(etat, profils, source, 2, Protection.Absente, 100) && FausseEconomie.appels == 0, "aucun bonus au premier clic");
        V(consentement.Confirmer(etat, EconomieAutorisation.VentesEtBonus, bonus.Disponible, null), "bonus confirmé");
        V(!bonus.VerserPourService(etat, profils, source, 2, Protection.Inconnue, 100), "protection inconnue refusée");
        V(!bonus.VerserPourService(etat, profils, autre, 2, Protection.Absente, 100), "identité incorrecte refusée");
        V(bonus.VerserPourService(etat, profils, source, 2, Protection.Utilisee, 100) && FausseEconomie.money == 600 && FausseEconomie.moneyEarned == 150 && FausseEconomie.appels == 1, "bonus réel et compteurs du jeu pour service protégé");
        var fiche = etat.Personnages[0];
        fiche.GrossesseTest = true;
        V(!bonus.VerserPourService(etat, profils, source, 2, Protection.Absente, 100), "démo exclue du bonus");
        fiche.GrossesseTest = false;
        FausseEconomie.money = Int32.MaxValue - 99;
        V(!bonus.VerserPourService(etat, profils, source, 2, Protection.Absente, 100) && FausseEconomie.appels == 1, "débordement refusé");
        FausseEconomie.money = 600;
        fiche.DateDebutGrossesse = -1; fiche.DernierAccouchement = 2;
        V(bonus.VerserPourService(etat, profils, source, 6, Protection.Absente, 100), "lactation éligible");
        V(!bonus.VerserPourService(etat, profils, source, 7, Protection.Absente, 100), "après lactation refusé");
        bool versionRefusee = false;
        try { new BonusRevenusJeu(typeof(FausseEconomieIncompatible)); } catch (InvalidOperationException) { versionRefusee = true; }
        V(versionRefusee, "économie incompatible refusée");
        etat.Actif = false;
        V(!bonus.VerserPourService(etat, profils, source, 6, Protection.Absente, 100), "mod global désactivé");
        etat.Actif = true;
        etat.DernierJour = 20;
        int compteAvantRetour = FausseEconomie.money;
        V(!bonus.VerserPourService(etat, profils, source, 6, Protection.Absente, 100), "bonus refusé si jour antérieur");
        V(!VentesAutomatiques.VendreUneFois(etat, profils, bonus, 6) && FausseEconomie.money == compteAvantRetour, "vente refusée si jour antérieur");
        V(GestionEvenements.Traiter(etat, profils, source, 6, Protection.Absente, 1, 1, 0) == EtatResultat.Ineligible, "interaction refusée si jour antérieur");
        etat.DernierJour = -1;
        var horloge = new HorlogeVentesSoiree(); var scene = new object();
        V(!horloge.Avancer(scene, 120) && !horloge.Avancer(scene, 120), "initialisation et pause sans vente");
        V(!horloge.Avancer(scene, 100) && horloge.Avancer(scene, 90), "trente secondes de soirée");
        horloge.Effacer(); V(!horloge.Avancer(scene, 70), "changement de session sans rattrapage");
        var ficheAuto = etat.Personnages[0]; ficheAuto.CocktailsPrepares = 2;
        int argentAvant = FausseEconomie.money;
        V(VentesAutomatiques.VendreUneFois(etat, profils, bonus, 9), "vente automatique autorisée");
        V(ficheAuto.CocktailsPrepares == 1 && FausseEconomie.money == argentAvant + 150 && etat.NombreCocktailsSoir == 1 && etat.RecettesCocktailsSoir == 150, "stock et bilan");
        string rapport = VentesAutomatiques.CompleterRapport("Rapport", etat, 10);
        V(rapport.Contains("Cocktails vendus : 1") && rapport.Contains("recettes : 150"), "détail du rapport");
        V(VentesAutomatiques.CompleterRapport(rapport, etat, 10) == rapport, "rapport sans doublon");
        V(VentesAutomatiques.CompleterRapport("Rapport", etat, 9) == "Rapport", "pas de rapport avant fin de soirée");
        V(!VentesAutomatiques.VendreUneFois(etat, profils, bonus, 8), "jour antérieur refusé");
        ficheAuto.CocktailsPrepares = 0;
        // La vente manuelle modifie l'argent du jeu et ne consomme qu'un cocktail confirmé.
        fiche.CocktailsPrepares = 2;
        int soldeAvantVente = FausseEconomie.money;
        V(!bonus.VendreCocktail(etat, profils, autre, "a", 150) && fiche.CocktailsPrepares == 2, "vente d'un autre profil refusée");
        V(!bonus.VendreCocktail(etat, profils, source, "mauvais dossier", 150) && fiche.CocktailsPrepares == 2, "dossier modifié refusé");
        V(bonus.VendreCocktail(etat, profils, source, "a", 150) && fiche.CocktailsPrepares == 1 && FausseEconomie.money == soldeAvantVente + 150, "vente confirmée et stock débité");
        V(!bonus.VendreCocktail(etat, profils, source, "a", 0) && fiche.CocktailsPrepares == 1, "prix invalide refusé");
        FausseEconomie.money = Int32.MaxValue - 100;
        V(!bonus.VendreCocktail(etat, profils, source, "a", 150) && fiche.CocktailsPrepares == 1, "vente débordante refusée");
        FausseEconomie.money = 1000; FausseEconomie.erreurApresMutation = true;
        bool exceptionObservee = false;
        try { bonus.VendreCocktail(etat, profils, source, "a", 150); } catch (Exception) { exceptionObservee = true; }
        V(exceptionObservee && !bonus.Disponible && fiche.CocktailsPrepares == 1, "vente incertaine bloque l'économie sans retirer le cocktail");
        FausseEconomie.erreurApresMutation = false;
        V(!bonus.VendreCocktail(etat, profils, source, "a", 150), "pas de nouvelle vente après résultat incertain");
        profils[0].Age = 12;
        V(GestionEvenements.Traiter(etat, profils, source, 1, Protection.Absente, 1, 1, 0) == EtatResultat.Ineligible, "âge non éligible");
        Console.WriteLine("Tests de gestion des événements réussis.");
    }
}
