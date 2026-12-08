using System;
using System.Collections.Generic;
using VenusMod;
public static class VenusMatinTests
{
    sealed class Toujours : Random { public override int Next(int max) { return 0; } }
    sealed class Jamais : Random { public override int Next(int max) { return max - 1; } }
    static void V(bool b, string m) { if (!b) throw new Exception(m); }
    public static void Main()
    {
        var profils = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 24, Source = new object() }, new ProfilJeu { Dossier = "b", Age = 24, Source = new object() } };
        var etat = new EtatPartie { Actif = true };
        etat.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        etat.Personnages.Add(new PersonnageEtat { Identifiant = "b", Age = 24, MajoriteConfirmee = true });
        string id = PreparationMatin.FermerSoiree(etat, profils, 3, new Toujours());
        V(id != null && etat.DossiersIntrigues.Count == 1 && etat.DossiersIntrigues[0].JourProchain == 4, "dossier au lendemain de la soirée");
        V(!PreparationMatin.EstMatinApresSoiree(etat, 0) && !PreparationMatin.EstMatinApresSoiree(etat, 3) && PreparationMatin.EstMatinApresSoiree(etat, 4) && !PreparationMatin.EstMatinApresSoiree(etat, 5), "uniquement le matin suivant une fermeture observée");
        V(etat.IncidentsIntrigues[0].Personne != etat.IncidentsIntrigues[0].Temoin, "témoin différente");
        var avertissement = etat.DossiersIntrigues[0];
        V(avertissement.Etape == EtapeIntrigue.Avertissement, "témoin avertit avant la plainte");
        V(Intrigues.LirePour(etat, profils, 4, avertissement.IncidentInitial, etat.IncidentsIntrigues[0].Personne) == null && Intrigues.LirePour(etat, profils, 4, avertissement.IncidentAvertissement, etat.IncidentsIntrigues[0].Temoin) != null, "le premier incident n'est pas encore survenu");
        V(!Intrigues.Choisir(etat, profils, 4, id, ChoixIntrigue.Ignorer, etat.IncidentsIntrigues[0].Personne), "seule la témoin est la locutrice");
        V(Intrigues.Choisir(etat, profils, 4, id, ChoixIntrigue.Ignorer, etat.IncidentsIntrigues[0].Temoin) && avertissement.ChoixAvertissement == ChoixIntrigue.Ignorer && avertissement.Etape == EtapeIntrigue.Plainte, "avertissement ignoré enregistré");
        V(Intrigues.ProchainDossier(etat, 4) == null && Intrigues.ProchainDossier(etat, 5) != null, "plainte reportée au lendemain");
        V(PreparationMatin.FermerSoiree(etat, profils, 3, new Toujours()) == null && etat.DossiersIntrigues.Count == 1, "fermeture doublée ignorée");
        V(PreparationMatin.FermerSoiree(etat, profils, 4, new Toujours()) == null && etat.DossiersIntrigues.Count == 1 && PreparationMatin.EstMatinApresSoiree(etat, 5), "aucun autre dossier mais fermeture suivante marquée");
        V(Intrigues.ProchainDossier(etat, 3) == null, "pas de présentation avant le lendemain");
        var premier = new EtatPartie { Actif = true }; premier.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        V(PreparationMatin.FermerSoiree(premier, profils, 1, new Jamais()) != null, "première intrigue garantie avec fiche admissible");
        var prevention = new EtatPartie { Actif = true }; prevention.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true }); prevention.Personnages.Add(new PersonnageEtat { Identifiant = "b", Age = 24, MajoriteConfirmee = true });
        string prevenu = PreparationMatin.FermerSoiree(prevention, profils, 2, new Toujours());
        var premierIncident = prevention.IncidentsIntrigues[0];
        V(Intrigues.Choisir(prevention, profils, 3, prevenu, ChoixIntrigue.Ecouter, premierIncident.Temoin), "avertissement écouté");
        V(prevention.DossiersIntrigues[0].Etape == EtapeIntrigue.Terminee && !prevention.IncidentsIntrigues.Contains(premierIncident), "prévention empêche la première agression fictive");
        var prioritaire = new EtatPartie { Actif = true }; prioritaire.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true, DateDebutGrossesse = 1, NumeroGrossesse = 1 });
        V(DilemmesGrossesse.PreparerMatin(prioritaire, profils, 4) != null && DilemmesGrossesse.AUneSuite(prioritaire, profils, 4), "dilemme prioritaire préparé");
        V(PreparationMatin.FermerSoiree(prioritaire, profils, 3, new Toujours(), false) == null && PreparationMatin.EstMatinApresSoiree(prioritaire, 4) && prioritaire.DossiersIntrigues == null, "fermeture observée sans seconde scène");
        var sans = new EtatPartie { Actif = true }; sans.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        sans.DossiersIntrigues = new List<DossierIntrigue> { new DossierIntrigue { Etape = EtapeIntrigue.Terminee } };
        V(PreparationMatin.FermerSoiree(sans, profils, 1, new Jamais()) == null, "tirage sans événement après un premier dossier");
        V(PreparationMatin.FermerSoiree(sans, profils, 1, new Toujours()) == null && sans.DossiersIntrigues.Count == 1, "pas de nouveau tirage le même soir");
        sans.Actif = false;
        V(PreparationMatin.FermerSoiree(sans, profils, 2, new Toujours()) == null && sans.DerniereSoireeIntrigueCode == 2, "suivi désactivé");
        sans.Actif = true; profils[0].Age = 17;
        V(PreparationMatin.FermerSoiree(sans, profils, 2, new Toujours()) == null, "personnage mineur exclu");
        Console.WriteLine("Tests de préparation du matin réussis.");
    }
}
