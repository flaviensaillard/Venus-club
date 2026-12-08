using System;
using System.Collections.Generic;
using VenusMod;

public static class FausseEconomieFrais
{
    public static int money, moneyEarned, moneySpent, appels;
    public static bool erreur;
    public static void EarnMoney(int somme) { money += somme; moneyEarned += somme; }
    public static void SpendMoney(int somme) { appels++; money -= somme; moneySpent += somme; if (erreur) throw new Exception("échec après mutation"); }
}
public static class VenusFraisCrecheTests
{
    private static void V(bool condition, string message) { if (!condition) throw new Exception(message); }
    public static void Main()
    {
        FausseEconomieFrais.money = 1000; FausseEconomieFrais.moneySpent = 0;
        var economie = new BonusRevenusJeu(typeof(FausseEconomieFrais));
        var etat = new EtatPartie { Actif = true };
        var profil = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 25 } };
        etat.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 25, MajoriteConfirmee = true, BebeCreche = 2 });
        V(economie.DepenseDisponible && !etat.FraisReelsCrecheActifs, "prélèvement désactivé par défaut");
        V(!etat.ComptabiliserCreche(1, profil) && etat.ComptabiliserCreche(2, profil), "journée consécutive observée");
        V(FraisReelsCreche.Prelever(etat, economie, 2) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 0, "pas de débit sans opt-in");
        var consentement = new ConsentementEconomie();
        V(consentement.Demander(etat, EconomieAutorisation.FraisCreche, economie.DepenseDisponible), "demande de frais");
        V(FraisReelsCreche.Prelever(etat, economie, 2) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 0, "aucun débit au premier clic");
        V(consentement.Confirmer(etat, EconomieAutorisation.FraisCreche, economie.DepenseDisponible, null), "frais confirmés");
        etat.DernierJour = 3;
        V(FraisReelsCreche.Prelever(etat, economie, 2) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 0, "aucun prélèvement si jour antérieur au suivi");
        etat.DernierJour = -1;
        V(FraisReelsCreche.Prelever(etat, economie, 2) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 0, "aucun rattrapage du jour d'activation");
        V(etat.ComptabiliserCreche(3, profil) && FraisReelsCreche.Prelever(etat, economie, 3) == ResultatFraisCreche.Preleve && FausseEconomieFrais.money == 900 && FausseEconomieFrais.moneySpent == 100 && etat.FraisCrechePreleves == 100, "50 par enfant : débit exact");
        V(FraisReelsCreche.Prelever(etat, economie, 3) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 1, "aucun double prélèvement");
        FausseEconomieFrais.money = 99;
        V(etat.ComptabiliserCreche(4, profil) && FraisReelsCreche.Prelever(etat, economie, 4) == ResultatFraisCreche.NonPreleve, "solde insuffisant");
        V(FausseEconomieFrais.money == 99 && FausseEconomieFrais.appels == 1 && etat.FraisCrecheNonPreleves == 100, "impayé historique sans débit ni solde négatif");
        FausseEconomieFrais.money = 1000;
        V(FraisReelsCreche.Prelever(etat, economie, 4) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 1, "pas de rattrapage automatique");
        V(!etat.ComptabiliserCreche(6, profil) && FraisReelsCreche.Prelever(etat, economie, 6) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 1, "aucun débit pour les jours sautés");
        V(etat.ComptabiliserCreche(7, profil), "jour observé suivant");
        FausseEconomieFrais.erreur = true; bool erreur = false;
        try { FraisReelsCreche.Prelever(etat, economie, 7); } catch (Exception) { erreur = true; }
        V(erreur && !economie.Disponible && etat.JourFraisReelsCrecheCode == 8 && FausseEconomieFrais.appels == 2, "mutation incertaine bloque l'économie");
        V(FraisReelsCreche.Prelever(etat, economie, 7) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 2, "aucune nouvelle tentative après erreur");
        Console.WriteLine("Tests des frais de crèche simulés avec fausse économie réussis.");
    }
}
