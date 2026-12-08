using System;
using System.Collections.Generic;
using VenusMod;
public static class VenusReposTests
{
    static void V(bool ok, string m) { if (!ok) throw new Exception(m); }
    public static void Main()
    {
        object source = new object();
        var profils = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 24, Source = source } };
        var p = new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true, DernierAccouchement = 10 };
        var etat = new EtatPartie { Actif = true }; etat.Personnages.Add(p);
        V(!ReposApresNaissance.DoitBloquer(etat, profils, source, 9), "avant naissance");
        V(ReposApresNaissance.DoitBloquer(etat, profils, source, 10) && ReposApresNaissance.DoitBloquer(etat, profils, source, 11), "deux jours de repos");
        V(!ReposApresNaissance.DoitBloquer(etat, profils, source, 12), "fin du repos");
        V(!ReposApresNaissance.DoitBloquer(etat, profils, new object(), 10), "source différente");
        profils.Add(new ProfilJeu { Dossier = "A", Age = 24, Source = new object() });
        V(!ReposApresNaissance.DoitBloquer(etat, profils, source, 10), "doublon refusé"); profils.RemoveAt(1);
        profils[0].Age = 17; V(!ReposApresNaissance.DoitBloquer(etat, profils, source, 10), "âge non confirmé"); profils[0].Age = 24;
        p.GrossesseTest = true; V(!ReposApresNaissance.DoitBloquer(etat, profils, source, 10), "démo sans blocage"); p.GrossesseTest = false;
        etat.DernierJour = 11; V(!ReposApresNaissance.DoitBloquer(etat, profils, source, 10), "jour incohérent");
        etat.DernierJour = -1; etat.Actif = false; V(!ReposApresNaissance.DoitBloquer(etat, profils, source, 10), "suivi désactivé");
        Console.WriteLine("Tests de repos postnatal réussis.");
    }
}
