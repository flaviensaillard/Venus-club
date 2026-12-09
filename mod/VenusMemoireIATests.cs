using System;
using System.Collections.Generic;
using System.Threading;
using VenusMod;
public static class VenusMemoireIATests
{
    static void V(bool ok, string message) { if (!ok) throw new Exception(message); }
    public static void Main()
    {
        var etat = new EtatPartie { Actif = true };
        var a = new ProfilJeu { Dossier = "a", Nom = "Alice", Age = 25, Source = new object() };
        var fiche = new PersonnageEtat { Identifiant = "a", Age = 25, MajoriteConfirmee = true };
        etat.Personnages.Add(fiche); var profils = new List<ProfilJeu> { a };
        string dossier = Intrigues.OuvrirDossier(etat, profils, 1, "Marc", "insistant", "a", null, NaturePlainte.Menaces);
        var incident = etat.DossiersIntrigues[0].IncidentInitial;
        fiche.AjouterSouvenirScene(1, "joueur", "QUESTION PRECEDENTE", dossier);
        fiche.AjouterSouvenirScene(1, "fille", "REPONSE PRECEDENTE", dossier);
        fiche.AjouterSouvenirScene(1, "joueur", "AUTRE SCENE PRIVEE", "autre-dossier");
        var ia = new OllamaDialogues(); var fini = new ManualResetEvent(false); string reponse = null; int eval = 9;
        ia.GenererIncidentAvecEvaluation(etat, profils, a, fiche, 1, incident, "Tu as mal ?", null, dossier, (t, v) => { reponse = t; eval = v; fini.Set(); });
        V(fini.WaitOne(22000), "réponse dans le délai");
        V(reponse == "Je ne sais pas si j'ai une blessure." && eval == 0, "rejet puis nouvelle réponse et classement neutre");
        V(etat.DossiersIntrigues[0].Etape == EtapeIntrigue.Plainte && etat.IncidentsIntrigues[0].Decision == DecisionPlainte.Aucune, "la parole ne change pas les faits");
        Console.WriteLine("Tests IA et mémoire de scène réussis.");
    }
}
