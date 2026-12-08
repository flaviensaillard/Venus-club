using System;
using System.Collections.Generic;
using VenusMod;
public static class EconomieIntrigueFictive
{
    public static int money = 1000, moneyEarned = 200, appels;
    public static bool erreur;
    public static void EarnMoney(int montant)
    {
        appels++; money += montant; moneyEarned += montant;
        if (erreur) throw new InvalidOperationException("échec après mutation");
    }
}
public static class VenusTransactionIntriguesTests
{
    static void V(bool ok, string message) { if (!ok) throw new Exception(message); }
    static DossierIntrigue Dossier(EtatPartie etat, IList<ProfilJeu> profils, int jour)
    {
        string id = Intrigues.OuvrirDossier(etat, profils, jour, "client fictif", "influent", "a", null, NaturePlainte.Menaces);
        V(id != null && Intrigues.Choisir(etat, profils, jour, id, ChoixIntrigue.Couvrir, null), "préparation");
        return etat.DossiersIntrigues[etat.DossiersIntrigues.Count - 1];
    }
    public static void Main()
    {
        var profils = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 24, Source = new object() } };
        var etat = new EtatPartie { Actif = true }; etat.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        var d = Dossier(etat, profils, 1); var economie = new BonusRevenusJeu(typeof(EconomieIntrigueFictive));
        V(TransactionProtection.Confirmer(etat, profils, 1, d, economie) == ResultatProtection.Refuse && EconomieIntrigueFictive.appels == 0, "trop tôt");
        profils[0].Age = 17; V(TransactionProtection.Confirmer(etat, profils, 2, d, economie) == ResultatProtection.Refuse && EconomieIntrigueFictive.appels == 0, "majeure revalidée"); profils[0].Age = 24;
        EconomieIntrigueFictive.money = Int32.MaxValue - 499;
        V(TransactionProtection.Confirmer(etat, profils, 2, d, economie) == ResultatProtection.Refuse && EconomieIntrigueFictive.appels == 0 && d.Etape == EtapeIntrigue.RetourClient, "débordement refusé avant mutation");
        EconomieIntrigueFictive.money = 1000;
        V(TransactionProtection.Confirmer(etat, profils, 2, d, economie) == ResultatProtection.Effectue && EconomieIntrigueFictive.money == 1500 && EconomieIntrigueFictive.moneyEarned == 700 && d.PaiementProtection == 500 && d.Etape == EtapeIntrigue.SecondePlainte, "paiement vérifié et progression");
        V(TransactionProtection.Confirmer(etat, profils, 2, d, economie) == ResultatProtection.Refuse && EconomieIntrigueFictive.appels == 1, "pas de double paiement");
        var autre = new EtatPartie { Actif = true }; autre.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        var d2 = Dossier(autre, profils, 3); EconomieIntrigueFictive.erreur = true;
        V(TransactionProtection.Confirmer(autre, profils, 4, d2, economie) == ResultatProtection.Incertain && !economie.Disponible && d2.Etape == EtapeIntrigue.RetourClient, "exception après mutation signalée");
        V(TransactionProtection.Confirmer(autre, profils, 4, d2, economie) == ResultatProtection.Refuse && EconomieIntrigueFictive.appels == 2, "pas de nouvelle tentative après résultat incertain");
        Console.WriteLine("Tests simulés du paiement d'intrigue réussis.");
    }
}
