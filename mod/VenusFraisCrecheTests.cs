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
        var profils = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 25 } };
        var fille = new PersonnageEtat { Identifiant = "a", Age = 25, MajoriteConfirmee = true, BebeCreche = 0, BebePlaces = 2 };
        etat.Personnages.Add(fille);
        V(!etat.ComptabiliserCreche(1, profils) && etat.ComptabiliserCreche(2, profils), "journée consécutive observée");
        V(FraisReelsCreche.Prelever(etat, economie, 2, profils) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 0 && FausseEconomieFrais.money == 1000, "crèche vide : pas de débit, même si deux enfants sont placés ailleurs");
        fille.BebeCreche = 2;
        V(etat.ComptabiliserCreche(3, profils), "deux enfants gardés");
        etat.DernierJour = 4;
        V(FraisReelsCreche.Prelever(etat, economie, 3, profils) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 0, "jour antérieur refusé"); etat.DernierJour = -1;
        V(FraisReelsCreche.Prelever(etat, economie, 3, profils) == ResultatFraisCreche.Preleve && FausseEconomieFrais.money == 900 && FausseEconomieFrais.moneySpent == 100 && etat.FraisCrechePreleves == 100, "prélèvement automatique de 50 par enfant sans activation");
        V(FraisReelsCreche.Prelever(etat, economie, 3, profils) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 1, "aucun double prélèvement");
        V(etat.ComptabiliserCreche(4, profils), "nouvelle journée observée");
        fille.BebeCreche = 0;
        V(FraisReelsCreche.Prelever(etat, economie, 4, profils) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 1, "un ancien montant n'est pas débité si la crèche devient vide");
        fille.BebeCreche = 2; FausseEconomieFrais.money = 99;
        V(FraisReelsCreche.Prelever(etat, economie, 4, profils) == ResultatFraisCreche.NonPreleve, "solde insuffisant");
        V(FausseEconomieFrais.money == 99 && FausseEconomieFrais.appels == 1 && etat.FraisCrecheNonPreleves == 100, "impayé sans solde négatif");
        FausseEconomieFrais.money = 1000;
        V(FraisReelsCreche.Prelever(etat, economie, 4, profils) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 1, "pas de rattrapage automatique");
        V(!etat.ComptabiliserCreche(6, profils) && FraisReelsCreche.Prelever(etat, economie, 6, profils) == ResultatFraisCreche.NonApplicable, "pas de débit pour les jours sautés");
        V(etat.ComptabiliserCreche(7, profils), "jour observé suivant");
        FausseEconomieFrais.erreur = true; bool erreur = false;
        try { FraisReelsCreche.Prelever(etat, economie, 7, profils); } catch (Exception) { erreur = true; }
        V(erreur && !economie.Disponible && etat.JourFraisReelsCrecheCode == 8 && FausseEconomieFrais.appels == 2, "mutation incertaine bloque l'économie");
        V(FraisReelsCreche.Prelever(etat, economie, 7, profils) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 2, "aucune nouvelle tentative après erreur");
        FausseEconomieFrais.erreur = false; FausseEconomieFrais.money = 300; FausseEconomieFrais.moneySpent = 0; FausseEconomieFrais.appels = 0;
        var autreEconomie = new BonusRevenusJeu(typeof(FausseEconomieFrais));
        var ancien = new EtatPartie { Actif = true, FraisReelsCrecheActifs = false, VersionTarifReelCreche = 0 };
        ancien.ReglerTarifCreche(100);
        ancien.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 25, MajoriteConfirmee = true, BebeCreche = 1 });
        V(!ancien.ComptabiliserCreche(0, profils) && ancien.ComptabiliserCreche(1, profils), "ancienne sauvegarde : un enfant comptabilisé au tarif actuel");
        ancien.Actif = false;
        V(FraisReelsCreche.Prelever(ancien, autreEconomie, 1, profils) == ResultatFraisCreche.NonApplicable && FausseEconomieFrais.appels == 0, "suivi désactivé ne débite pas");
        ancien.Actif = true;
        V(FraisReelsCreche.Prelever(ancien, autreEconomie, 1, profils) == ResultatFraisCreche.Preleve && FausseEconomieFrais.money == 250 && FausseEconomieFrais.appels == 1, "un enfant, 50 : anciennes autorisations ignorées");
        Console.WriteLine("Tests automatiques des frais de crèche avec fausse économie réussis.");
    }
}
