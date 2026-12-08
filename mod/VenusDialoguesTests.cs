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
        if (args.Length > 0) {
            string resultat = null; var signal = new ManualResetEvent(false);
            new OllamaDialogues().Generer(ScenariosGrossesse.Tous[0], p, e, x => { resultat = x; signal.Set(); });
            V(signal.WaitOne(10000), "réponse asynchrone dans le délai");
            V(args[0] == "offline" ? resultat == null : resultat == "Réponse simulée.", "réponse locale ou secours lu");
            bool refuse = false; p.Age = 17;
            try { new OllamaDialogues().Generer(ScenariosGrossesse.Tous[0], p, e, x => {}); } catch (ArgumentException) { refuse = true; }
            V(refuse, "mineure refusée");
        }
        Console.WriteLine("Tests dialogues réussis.");
    }
}
