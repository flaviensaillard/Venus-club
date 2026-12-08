// À exécuter uniquement avec une API Ollama simulée sur la boucle locale.
using System;
using System.Threading;
using VenusMod;
public static class VenusOllamaEvaluationTests
{
    static void V(bool ok, string message) { if (!ok) throw new Exception(message); }
    static void Demande(OllamaDialogues ia, ProfilJeu profil, PersonnageEtat personne, string message, int attente)
    {
        string reponse = null; int valeur = 999; var signal = new ManualResetEvent(false);
        ia.GenererAvecEvaluation(ScenariosGrossesse.Tous[0], profil, personne, 4, message, (texte, evaluation) => { reponse = texte; valeur = evaluation; signal.Set(); });
        V(signal.WaitOne(20000), "délai de la réponse");
        V(reponse == "Réponse simulée." && valeur == attente, "réponse et classification : " + valeur);
    }
    public static void Main()
    {
        var ia = new OllamaDialogues(); ia.Configurer(Environment.GetEnvironmentVariable("VENUS_TEST_IA"));
        var profil = new ProfilJeu { Dossier = "f", Age = 24 };
        var personne = new PersonnageEtat { Identifiant = "f", Age = 24, MajoriteConfirmee = true, DateDebutGrossesse = 1 };
        Demande(ia, profil, personne, null, 0);
        Demande(ia, profil, personne, "soutien", 1);
        Demande(ia, profil, personne, "hostilite", -1);
        Demande(ia, profil, personne, "ambigu", 0);
        Demande(ia, profil, personne, "commande", 0);
        Console.WriteLine("Tests de classification avec API simulée réussis.");
    }
}
