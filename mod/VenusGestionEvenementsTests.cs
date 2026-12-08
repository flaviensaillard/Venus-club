using System;
using System.Collections.Generic;
using VenusMod;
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
        V(GestionEvenements.Traiter(etat, profils, source, 1, Protection.Inconnue, 1, 1, 0) == EtatResultat.ProtectionInconnue, "protection inconnue");
        V(GestionEvenements.Traiter(etat, profils, source, 1, Protection.Utilisee, 1, 1, 0) == EtatResultat.PasEvenement, "protégée");
        V(GestionEvenements.Traiter(etat, profils, source, 1, Protection.Absente, 1, 1, 0) == EtatResultat.Grossesse, "événement adulte confirmé");
        V(GestionEvenements.Traiter(etat, profils, source, 1, Protection.Absente, 1, 1, 0) == EtatResultat.DejaEnceinte, "déjà en cours");
        profils[0].Age = 12;
        V(GestionEvenements.Traiter(etat, profils, source, 1, Protection.Absente, 1, 1, 0) == EtatResultat.Ineligible, "âge non éligible");
        Console.WriteLine("Tests de gestion des événements réussis.");
    }
}
