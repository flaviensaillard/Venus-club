using System;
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
        Console.WriteLine("Tous les tests de notifications sont passes.");
    }
}
