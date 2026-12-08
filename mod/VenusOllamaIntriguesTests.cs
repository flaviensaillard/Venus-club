// À utiliser avec l'API locale simulée de tests-ollama-intrigues.py, ou hors ligne.
using System;
using System.Collections.Generic;
using System.Threading;
using VenusMod;
public static class VenusOllamaIntriguesTests
{
    static void V(bool ok, string m) { if (!ok) throw new Exception(m); }
    public static void Main(string[] args)
    {
        var e = new EtatPartie { Actif = true };
        var a = new ProfilJeu { Dossier = "a", Nom = "Alice", Age = 24, Source = new object() };
        var b = new ProfilJeu { Dossier = "b", Nom = "Béa", Age = 25, Source = new object() };
        var c = new ProfilJeu { Dossier = "c", Nom = "Chloé", Age = 25, Source = new object() };
        var profils = new List<ProfilJeu> { a, b, c };
        var fa = new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true };
        var fb = new PersonnageEtat { Identifiant = "b", Age = 25, MajoriteConfirmee = true };
        var fc = new PersonnageEtat { Identifiant = "c", Age = 25, MajoriteConfirmee = true };
        e.Personnages.Add(fa); e.Personnages.Add(fb); e.Personnages.Add(fc);
        fa.AjouterSouvenir(1, "joueur", "souvenir privé alice"); fb.AjouterSouvenir(1, "joueur", "souvenir privé béa");
        string client = Intrigues.AjouterClient(e, 2, "Client fictif", "influent");
        string incident = Intrigues.Signaler(e, profils, 2, client, "a", "b", NaturePlainte.Menaces);
        V(Intrigues.Decider(e, profils, 2, incident, DecisionPlainte.Etouffer), "décision initiale");
        var ia = new OllamaDialogues(); ia.Configurer(Environment.GetEnvironmentVariable("VENUS_TEST_IA"));
        foreach (var couple in new[] { new { p = a, f = fa }, new { p = b, f = fb } })
        {
            string texte = "attente"; var signal = new ManualResetEvent(false);
            ia.GenererIncident(e, profils, couple.p, couple.f, 2, incident, t => { texte = t; signal.Set(); });
            V(signal.WaitOne(20000), "réponse dans le délai");
            V(args.Length > 0 && args[0] == "offline" ? texte == null : texte == "Réponse simulée.", "réponse ou secours hors ligne");
        }
        string reponseLibre = "attente"; int evaluation = 9; var fini = new ManualResetEvent(false);
        ia.GenererIncidentAvecEvaluation(e, profils, a, fa, 2, incident, "Je te soutiens.", (texte, eval) => { reponseLibre = texte; evaluation = eval; fini.Set(); });
        V(fini.WaitOne(20000), "délai de la saisie libre");
        V(args.Length > 0 && args[0] == "offline" ? reponseLibre == null && evaluation == 0 : reponseLibre == "Réponse simulée." && evaluation == 1, "classement séparé et secours neutre");
        string reponseContexte = null; var contexteFini = new ManualResetEvent(false);
        ia.GenererIncidentAvecEvaluation(e, profils, a, fa, 2, incident, null, "fait supplémentaire vérifié", (texte, eval) => { reponseContexte = texte; contexteFini.Set(); });
        V(contexteFini.WaitOne(20000) && (args.Length > 0 && args[0] == "offline" ? reponseContexte == null : reponseContexte == "Réponse simulée."), "contexte narratif transmis");
        PropositionClient proposition = null; var clientFini = new ManualResetEvent(false);
        ia.ProposerClient(p => { proposition = p; clientFini.Set(); });
        V(clientFini.WaitOne(20000), "délai de génération du client");
        V(args.Length > 0 && args[0] == "offline" ? proposition == null : proposition != null && proposition.Nom == "Jean Test" && proposition.Nature == 5, "proposition validée ou secours hors ligne");
        PropositionClient invalide = proposition; var secondFini = new ManualResetEvent(false);
        ia.ProposerClient(p => { invalide = p; secondFini.Set(); });
        V(secondFini.WaitOne(20000) && invalide == null, "proposition invalide rejetée");
        int appels = 0; string nonAutorise = "attente";
        ia.GenererIncident(e, profils, c, fc, 2, incident, t => { appels++; nonAutorise = t; });
        V(appels == 1 && nonAutorise == null, "personnage non informé n'obtient pas de contexte");
        V(e.IncidentsIntrigues[0].Narration == null && e.IncidentsIntrigues[0].Decision == DecisionPlainte.Etouffer, "IA ne modifie aucun fait");
        Console.WriteLine("Tests Ollama des intrigues réussis.");
    }
}
