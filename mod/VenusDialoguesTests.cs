using System;
using System.Threading;
using VenusMod;
public static class VenusDialoguesTests
{
    static void V(bool b, string m) { if (!b) throw new Exception(m); }
    public static void Main(string[] args)
    {
        V(ScenariosGrossesse.Tous.Length > 4, "plus de quatre sujets");
        var installes = new[] { "autre:latest", "choisi:latest" };
        V(OllamaDialogues.ChoisirModele(installes, null) == "autre:latest", "premier modèle par défaut");
        V(OllamaDialogues.ChoisirModele(installes, "choisi:latest") == "choisi:latest", "modèle explicitement choisi");
        V(OllamaDialogues.ChoisirModele(installes, "absent:latest") == null, "aucun remplacement silencieux du modèle choisi");
        V(OllamaDialogues.LireNomModele("# Commentaire\n\nchoisi:latest\n") == "choisi:latest", "lecture du modèle préféré");
        var contexte = new ContexteIncident { ClientNom = "Marc", ClientTrait = "inconnu", Jour = 3, DetailPlainte = null };
        string scene = OllamaDialogues.ConstruireSceneIntrigue("Kimmy", "personne concernée", "franche", contexte, "Elle rapporte des menaces.", "Aucune décision connue.", null, "Un propos ancien.", "Que s'est-il passé ?");
        V(scene.Contains("aucun détail supplémentaire connu") && scene.Contains("Que s'est-il passé ?") && scene.Contains("FIN DES FAITS") && scene.Contains("personne concernée"), "fiche intrigue distingue faits, inconnues et question");
        contexte.DetailPlainte = "Il a insisté après son refus.";
        scene = OllamaDialogues.ConstruireSceneIntrigue("Kimmy", "témoin informée", null, contexte, "Une plainte.", "Aucune décision connue.", null, "", null);
        V(scene.Contains("Il a insisté après son refus.") && scene.Contains("témoin informée") && scene.Contains("Début de la discussion."), "fiche inclut détail stable et rôle témoin");
        foreach (var s in ScenariosGrossesse.Tous) V(!String.IsNullOrEmpty(s.Titre) && !String.IsNullOrEmpty(s.Consigne) && !String.IsNullOrEmpty(s.Texte), "scénario complet");
        var p = new ProfilJeu { Nom = "NEPASENVOYER", Dossier = "f", Age = 24, Energie = 20, Affection = 40, Ouverture = 30, BratFactor = 2 };
        var e = new PersonnageEtat { Identifiant = "f", Age = 24, MajoriteConfirmee = true };
        p.Nom = "NEPASENVOYER";
        e.AjouterSouvenir(3, "joueur", "Je souhaite que tu te reposes.");
        e.AjouterSouvenir(3, "decision", "Soutien confirmé.");
        var autre = new PersonnageEtat { Identifiant = "g", Age = 25, MajoriteConfirmee = true };
        V(autre.SouvenirsDialogues == null, "mémoires séparées par personnage");
        e.AjouterSouvenir(3, "fille", "FAIT INVENTE PAR IA");
        V(!OllamaDialogues.ContexteIntrigue(e).Contains("FAIT INVENTE PAR IA") && OllamaDialogues.ContexteIntrigue(e).Contains("reposes"), "intrigue : échanges joueur conservés sans présenter les inventions IA comme faits");
        V(OllamaDialogues.ContexteMemoire(e).Contains("Soutien confirmé") && OllamaDialogues.ContexteMemoire(e).Contains("reposes"), "mémoire transmise");
        e.AjouterSouvenir(1, "fille", "Le bracelet bleu est important.");
        for (int i = 0; i < 25; i++) e.AjouterSouvenir(4, "joueur", "Un échange récent ordinaire.");
        V(!OllamaDialogues.ContexteMemoire(e).Contains("bracelet bleu"), "ancien échange hors fenêtre récente");
        V(OllamaDialogues.ContexteMemoire(e, "Parlons de ton bracelet").Contains("bracelet bleu"), "rappel pertinent d'un échange ancien");
        V(!OllamaDialogues.ContexteMemoire(autre, "bracelet").Contains("bracelet bleu"), "aucun rappel d'une autre fille");
        V(OllamaDialogues.LirePersonnalite("[f]\nCalme\n[g]\nPétillante", "f") == "Calme", "personnalité par dossier");
        V(OllamaDialogues.LirePersonnalite("[f]\nCalme", "g") == null, "pas de personnalité d'une autre fille");
        if (args.Length > 0) {
            string resultat = null; var signal = new ManualResetEvent(false);
            var ia = new OllamaDialogues();
            ia.Configurer(Environment.GetEnvironmentVariable("VENUS_TEST_IA"));
            ia.Generer(ScenariosGrossesse.Tous[0], p, e, 4, "Ma réponse au clavier", x => { resultat = x; signal.Set(); });
            V(signal.WaitOne(10000), "réponse asynchrone dans le délai");
            V(args[0] == "offline" || args[0] == "missing" ? resultat == null : resultat == "Réponse simulée.", "réponse locale ou secours lu");
            bool refuse = false; p.Age = 17;
            try { new OllamaDialogues().Generer(ScenariosGrossesse.Tous[0], p, e, x => {}); } catch (ArgumentException) { refuse = true; }
            V(refuse, "mineure refusée");
        }
        Console.WriteLine("Tests dialogues réussis.");
    }
}
