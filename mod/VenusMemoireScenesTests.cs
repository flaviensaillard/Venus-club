using System;
using System.IO;
using VenusMod;
public static class VenusMemoireScenesTests
{
    static void V(bool ok, string message) { if (!ok) throw new Exception(message); }
    public static void Main()
    {
        var p = new PersonnageEtat { Identifiant = "a", Age = 25, MajoriteConfirmee = true };
        var q = new PersonnageEtat { Identifiant = "b", Age = 25, MajoriteConfirmee = true };
        p.AjouterSouvenir(1, "joueur", "ancien non attribué");
        p.AjouterSouvenir(1, "decision", "pilule confirmée");
        p.AjouterSouvenirScene(2, "joueur", "Question dossier un", "affaire-1");
        p.AjouterSouvenirScene(2, "fille", "Réponse dossier un", "affaire-1");
        p.AjouterSouvenirScene(2, "joueur", "Autre dossier", "affaire-2");
        q.AjouterSouvenirScene(2, "joueur", "autre fille", "affaire-1");
        string c = OllamaDialogues.ContexteIntrigueScene(p, "affaire-1");
        V(c.Contains("Question dossier un") && c.Contains("Réponse dossier un"), "les deux rôles sont relus");
        V(!c.Contains("Autre dossier") && !c.Contains("autre fille") && !c.Contains("ancien non attribué"), "scène et personne isolées");
        V(!OllamaDialogues.ContexteMemoire(p).Contains("Question dossier un"), "ancienne mémoire générale ne mélange pas les scènes");
        V(OllamaDialogues.ContexteDecisions(p).Contains("pilule confirmée"), "décisions générales conservées");
        V(!OllamaDialogues.ReponseAcceptable("Voici les statistiques du jeu.", null), "sortie technique refusée");
        V(!OllamaDialogues.ReponseAcceptable("  Réponse dossier un  ", "Réponse dossier un"), "réponse identique refusée");
        V(!OllamaDialogues.ReponseAcceptable("{\"reponse\":\"ok\"}", null), "JSON refusé");
        V(OllamaDialogues.ReponseAcceptable("Je ne sais pas ce qu'il a fait ensuite.", null), "parole naturelle acceptée");
        for (int i = 0; i < 12; i++) p.AjouterSouvenirScene(3, "joueur", "message " + i, "affaire-1");
        c = OllamaDialogues.ContexteIntrigueScene(p, "affaire-1");
        V(!c.Contains("message 0\n") && c.Contains("message 11"), "contexte récent borné");
        string dir = Path.Combine(Path.GetTempPath(), "venus-scenes-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            string jeu = Path.Combine(dir, "save"); File.WriteAllText(jeu, "jeu original");
            var stockage = new Stockage(Path.Combine(dir, "mod"));
            var partie = new EtatPartie { Actif = true }; partie.Personnages.Add(p); partie.Personnages.Add(q);
            stockage.Enregistrer("slot1", jeu, partie);
            var lu = stockage.Charger("slot1", jeu);
            V(lu.Personnages[0].SouvenirsDialogues[2].SceneId == "affaire-1" && lu.Personnages[0].SouvenirsDialogues[0].SceneId == null, "nouveau et ancien format relus");
            string cheminAnnexe = Directory.GetFiles(Path.Combine(dir, "mod"), "*.json")[0];
            string json = File.ReadAllText(cheminAnnexe);
            string ancien = System.Text.RegularExpressions.Regex.Replace(json, "\"SceneId\":(?:null|\"[^\"]*\"),", "");
            V(ancien != json, "fixture d'une ancienne mémoire sans SceneId");
            File.WriteAllText(cheminAnnexe, ancien);
            var anciennePartie = stockage.Charger("slot1", jeu);
            V(anciennePartie.Personnages[0].SouvenirsDialogues[2].SceneId == null && anciennePartie.Personnages[0].SouvenirsDialogues[2].Texte == "Question dossier un", "ancien format préservé sans attribution arbitraire");
            var autre = new EtatPartie { Actif = true }; autre.Personnages.Add(new PersonnageEtat { Identifiant="a", Age=25, MajoriteConfirmee=true });
            stockage.Enregistrer("slot2", jeu, autre);
            V(stockage.Charger("slot2", jeu).Personnages[0].SouvenirsDialogues == null, "même fille, partie distincte");
            File.WriteAllText(jeu, "autre état du jeu"); bool refuse = false;
            try { stockage.Charger("slot1", jeu); } catch (InvalidDataException) { refuse = true; }
            V(refuse, "empreinte incohérente refusée");
        }
        finally { Directory.Delete(dir, true); }
        Console.WriteLine("Tests mémoire de scènes réussis.");
    }
}
