using System;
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
        Verifier(etat.EnregistrerNaissance(adulte, 11, ChoixNaissance.Creche, 2), "naissance jour 10");
        Verifier(adulte.BebeCreche == 2 && adulte.EnConvalescence(12) && !adulte.EnConvalescence(13), "convalescence");
        Verifier(adulte.EnLactation(15) && !adulte.EnLactation(16), "lactation cinq jours");
        Verifier(etat.EnregistrerEvenement(adulte, 15, true, Protection.Absente, 1, 0, 0) == EtatResultat.PeriodeDeRepos, "pause fertilite");
        Verifier(etat.EnregistrerEvenement(adulte, 16, true, Protection.Absente, 1, 0, 0) == EtatResultat.Grossesse, "fin pause fertilite");
        etat.AvancerAuJour(20);
        bool retourRefuse = false;
        try { etat.AvancerAuJour(19); } catch (InvalidOperationException) { retourRefuse = true; }
        Verifier(retourRefuse, "retour arriere refuse");
        Console.WriteLine("Tous les tests sont passes.");
    }
}
