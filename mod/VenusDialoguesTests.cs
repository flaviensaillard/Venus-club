using System;
using System.Threading;
using VenusMod;
public static class VenusDialoguesTests
{
    static void V(bool b, string m) { if (!b) throw new Exception(m); }
    public static void Main(string[] args)
    {
        V(ScenariosGrossesse.Tous.Length > 4, "plus de quatre sujets");
        foreach (var s in ScenariosGrossesse.Tous) V(!String.IsNullOrEmpty(s.Titre) && !String.IsNullOrEmpty(s.Consigne) && !String.IsNullOrEmpty(s.Texte), "scénario complet");
        var p = new ProfilJeu { Nom = "NEPASENVOYER", Dossier = "f", Age = 24, Energie = 20, Affection = 40, Ouverture = 30, BratFactor = 2 };
        var e = new PersonnageEtat { Identifiant = "f", Age = 24, MajoriteConfirmee = true };
        p.Nom = "NEPASENVOYER";
        e.AjouterSouvenir(3, "joueur", "Je souhaite que tu te reposes.");
        e.AjouterSouvenir(3, "decision", "Soutien confirmé.");
        var autre = new PersonnageEtat { Identifiant = "g", Age = 25, MajoriteConfirmee = true };
        V(autre.SouvenirsDialogues == null, "mémoires séparées par personnage");
        V(OllamaDialogues.ContexteMemoire(e).Contains("Soutien confirmé") && OllamaDialogues.ContexteMemoire(e).Contains("reposes"), "mémoire transmise");
        V(OllamaDialogues.LirePersonnalite("[f]\nCalme\n[g]\nPétillante", "f") == "Calme", "personnalité par dossier");
        V(OllamaDialogues.LirePersonnalite("[f]\nCalme", "g") == null, "pas de personnalité d'une autre fille");
        if (args.Length > 0) {
            string resultat = null; var signal = new ManualResetEvent(false);
            var ia = new OllamaDialogues();
            ia.Configurer(Environment.GetEnvironmentVariable("VENUS_TEST_IA"));
            ia.Generer(ScenariosGrossesse.Tous[0], p, e, 4, "Ma réponse au clavier", x => { resultat = x; signal.Set(); });
            V(signal.WaitOne(10000), "réponse asynchrone dans le délai");
            V(args[0] == "offline" ? resultat == null : resultat == "Réponse simulée.", "réponse locale ou secours lu");
            bool refuse = false; p.Age = 17;
            try { new OllamaDialogues().Generer(ScenariosGrossesse.Tous[0], p, e, x => {}); } catch (ArgumentException) { refuse = true; }
            V(refuse, "mineure refusée");
        }
        Console.WriteLine("Tests dialogues réussis.");
    }
}
