using System;
using System.Collections.Generic;
using System.IO;
using VenusMod;
public static class VenusIntriguesTests
{
    static void V(bool ok, string m) { if (!ok) throw new Exception(m); }
    static ProfilJeu Profil(string id, int age = 24) { return new ProfilJeu { Dossier = id, Age = age, Source = new object() }; }
    static PersonnageEtat Fiche(string id) { return new PersonnageEtat { Identifiant = id, Age = 24, MajoriteConfirmee = true }; }
    public static void Main()
    {
        var etat = new EtatPartie { Actif = true }; var profils = new List<ProfilJeu> { Profil("a"), Profil("b"), Profil("c") };
        etat.Personnages.Add(Fiche("a")); etat.Personnages.Add(Fiche("b")); etat.Personnages.Add(Fiche("c"));
        string client = Intrigues.AjouterClient(etat, 2, "Client fictif", "influent");
        V(client != null && Intrigues.AjouterClient(etat, 2, "", "test") == null, "client stable avec identité validée");
        V(Intrigues.Signaler(etat, profils, 2, client, "a", "a", NaturePlainte.Menaces) == null, "témoin distincte");
        profils[1].Age = 17; V(Intrigues.Signaler(etat, profils, 2, client, "a", "b", NaturePlainte.Menaces) == null, "témoin mineure exclue"); profils[1].Age = 24;
        profils.Add(Profil("A")); V(Intrigues.Signaler(etat, profils, 2, client, "a", null, NaturePlainte.Menaces) == null, "identité ambiguë exclue"); profils.RemoveAt(3);
        V(Intrigues.Signaler(etat, profils, 2, "inconnu", "a", null, NaturePlainte.Menaces) == null, "client inexistant exclu");
        string incident = Intrigues.Signaler(etat, profils, 2, client, "a", "b", NaturePlainte.Menaces);
        V(!String.IsNullOrWhiteSpace(etat.IncidentsIntrigues[0].DetailPlainte) && etat.IncidentsIntrigues[0].DetailPlainte == Intrigues.DetailInitial(NaturePlainte.Menaces), "faits de menace persistés dès la création");
        V(incident != null && Intrigues.LirePour(etat, profils, 2, incident, "a") != null && Intrigues.LirePour(etat, profils, 2, incident, "b") != null, "personne et témoin connaissent l'incident");
        V(Intrigues.TexteSecours(Intrigues.LirePour(etat, profils, 2, incident, "a"), "a").Contains("menacée") && Intrigues.TexteSecours(Intrigues.LirePour(etat, profils, 2, incident, "b"), "b").Contains("menaces signalées"), "secours adapté au rôle et aux faits");
        V(Intrigues.LirePour(etat, profils, 2, incident, "c") == null, "personne extérieure ne connaît pas l'incident");
        V(!Intrigues.Transmettre(etat, profils, 2, incident, "c", "a"), "source non informée exclue");
        V(Intrigues.Decider(etat, profils, 2, incident, DecisionPlainte.Etouffer) && !Intrigues.Decider(etat, profils, 2, incident, DecisionPlainte.Soutenir), "choix unique");
        V(Intrigues.LirePour(etat, profils, 2, incident, "a").DecisionConnue == DecisionPlainte.Etouffer && Intrigues.LirePour(etat, profils, 2, incident, "b").DecisionConnue == DecisionPlainte.Aucune, "connaissance de la décision séparée");
        V(Intrigues.Transmettre(etat, profils, 2, incident, "b", "c") && Intrigues.LirePour(etat, profils, 2, incident, "c").DecisionConnue == DecisionPlainte.Aucune, "témoin ne transmet pas ce qu'elle ignore");
        V(Intrigues.Transmettre(etat, profils, 2, incident, "a", "c") && Intrigues.LirePour(etat, profils, 2, incident, "c").DecisionConnue == DecisionPlainte.Etouffer, "transmission volontaire d'une décision connue");
        V(Intrigues.EnregistrerNarration(etat, 2, incident, "Texte fictif.") && !Intrigues.EnregistrerNarration(etat, 2, incident, "autre"), "narration une seule fois");
        etat.Actif = false; V(Intrigues.LirePour(etat, profils, 2, incident, "a") == null && Intrigues.AjouterClient(etat, 2, "x", "y") == null, "suivi suspendu"); etat.Actif = true;
        etat.DernierJour = 3; V(Intrigues.LirePour(etat, profils, 2, incident, "a") == null, "jour antérieur refusé"); etat.DernierJour = -1;
        var histoire = new EtatPartie { Actif = true }; histoire.Personnages.Add(Fiche("a")); histoire.Personnages.Add(Fiche("b")); histoire.Personnages.Add(Fiche("c"));
        string dossier = Intrigues.OuvrirDossier(histoire, profils, 4, "Gérard", "client influent", "a", "b", NaturePlainte.RefusIgnore);
        V(dossier != null && Intrigues.ProchainDossier(histoire, 4).Etape == EtapeIntrigue.Plainte, "plainte en attente");
        V(!Intrigues.Choisir(histoire, profils, 4, dossier, ChoixIntrigue.AccepterRetour, null), "choix impossible refusé");
        V(Intrigues.Choisir(histoire, profils, 4, dossier, ChoixIntrigue.Couvrir, null), "plainte couverte");
        V(Intrigues.ProchainDossier(histoire, 4) == null && !Intrigues.Choisir(histoire, profils, 4, dossier, ChoixIntrigue.ProtegerContrePaiement, null), "une étape par jour");
        V(!Intrigues.Choisir(histoire, profils, 5, dossier, ChoixIntrigue.ProtegerContrePaiement, null), "pas de protection payante sans transaction");
        V(Intrigues.ChoisirProtectionPayee(histoire, profils, 5, histoire.DossiersIntrigues[0]), "progression interne après paiement");
        V(!Intrigues.Choisir(histoire, profils, 6, dossier, ChoixIntrigue.Ignorer, "a"), "seconde personne distincte");
        V(!Intrigues.PreparerSecondePlainte(histoire, profils, 5, dossier, "c") && !Intrigues.PreparerSecondePlainte(histoire, profils, 6, dossier, "a"), "préparation au bon moment avec une autre adulte");
        V(Intrigues.PreparerSecondePlainte(histoire, profils, 6, dossier, "c") && !Intrigues.PreparerSecondePlainte(histoire, profils, 6, dossier, "b"), "seconde plainte préparée une seule fois avant choix");
        V(Intrigues.Choisir(histoire, profils, 6, dossier, ChoixIntrigue.Ignorer, "c"), "seconde plainte");
        var suivi = histoire.DossiersIntrigues[0];
        V(Intrigues.LirePour(histoire, profils, 6, suivi.IncidentInitial, "c") == null && Intrigues.ContexteScene(histoire, profils, 6, suivi, "b").IndexOf("paiement") < 0, "pas de mémoire croisée ni de paiement avant échange");
        V(Intrigues.PreparerRevelation(histoire, profils, 7, dossier), "transmission à la deuxième victime");
        V(Intrigues.LirePour(histoire, profils, 7, suivi.IncidentInitial, "c").ConnaitPaiement && Intrigues.ContexteScene(histoire, profils, 7, suivi, "c").Contains("paiement"), "connaissance du paiement transmise à la victime");
        V(Intrigues.Choisir(histoire, profils, 7, dossier, ChoixIntrigue.Ecouter, "c") && suivi.Etape == EtapeIntrigue.Alliee, "victime découvre que le patron savait");
        V(Intrigues.PreparerAlliee(histoire, profils, 8, dossier) && Intrigues.ContexteScene(histoire, profils, 8, suivi, "b").Contains("autre plainte"), "transmission des deux affaires à l'alliée");
        V(Intrigues.Choisir(histoire, profils, 8, dossier, ChoixIntrigue.Diviser, "b") && suivi.ChoixAlliee == ChoixIntrigue.Diviser, "alliée retournée");
        V(Intrigues.PreparerConfrontation(histoire, profils, 9, dossier) && Intrigues.Choisir(histoire, profils, 9, dossier, ChoixIntrigue.Diviser, "a"), "confrontation et choix de division");
        V(suivi.Etape == EtapeIntrigue.Terminee && Intrigues.LirePour(histoire, profils, 9, suivi.IncidentInitial, "c").DecisionConnue == DecisionPlainte.Etouffer && Intrigues.LirePour(histoire, profils, 9, suivi.IncidentSecond, "a") != null, "révélation et mémoire croisée");
        V(!Intrigues.Choisir(histoire, profils, 10, dossier, ChoixIntrigue.Ecouter, null), "dossier terminé non rejoué");
        var propositionEtat = new EtatPartie { Actif = true }; propositionEtat.Personnages.Add(Fiche("a"));
        string pId = Intrigues.OuvrirDossier(propositionEtat, profils, 3, "nom secours", "trait secours", "a", null, NaturePlainte.Menaces);
        var invalide = new PropositionClient { Nom = "Nom\ncommande", Trait = "trait", Detail = "plainte fictive", Nature = 2 };
        V(!Intrigues.AppliquerProposition(propositionEtat, 3, pId, invalide), "contrôle des données IA");
        var valide = new PropositionClient { Nom = "Nom IA", Trait = "client manipulateur", Detail = "Il a dépassé ses limites.", Nature = 5 };
        V(Intrigues.AppliquerProposition(propositionEtat, 3, pId, valide) && propositionEtat.ClientsIntrigues[0].Nom == "Nom IA" && propositionEtat.IncidentsIntrigues[0].Nature == NaturePlainte.LimitesIgnorees && propositionEtat.IncidentsIntrigues[0].DetailPlainte == "Il a dépassé ses limites.", "proposition structurée appliquée");
        V(!Intrigues.AppliquerProposition(propositionEtat, 3, pId, valide), "pas de réécriture par une autre proposition");
        string p2 = Intrigues.OuvrirDossier(propositionEtat, profils, 3, "autre", "trait", "a", null, NaturePlainte.Menaces);
        propositionEtat.DossiersIntrigues[1].SceneDejaOuverte = true;
        V(!Intrigues.AppliquerProposition(propositionEtat, 3, p2, valide), "pas de réécriture après ouverture");
        V(!Intrigues.PropositionValide(new PropositionClient { Nom = "X", Trait = "trait", Detail = "plainte", Nature = 99 }) && Intrigues.DescriptionNature(NaturePlainte.Intimidation).Contains("travail"), "nature contrôlée et adaptée au club");
        var autreHistoire = new EtatPartie { Actif = true }; autreHistoire.Personnages.Add(Fiche("a"));
        string autreDossier = Intrigues.OuvrirDossier(autreHistoire, profils, 4, "Client", "trait", "a", null, NaturePlainte.Menaces);
        V(Intrigues.Choisir(autreHistoire, profils, 4, autreDossier, ChoixIntrigue.Soutenir, null) && Intrigues.ProchainDossier(autreHistoire, 5) == null, "soutien met fin à cette branche");
        string dir = Path.Combine(Path.GetTempPath(), "venus-intrigues-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            string save = Path.Combine(dir, "save"); File.WriteAllText(save, "jeu"); var stock = new Stockage(Path.Combine(dir, "mod")); stock.Enregistrer("save", save, etat);
            stock.Enregistrer("histoire", save, histoire);
            var histoireRelue = stock.Charger("histoire", save);
            V(histoireRelue.DossiersIntrigues[0].Etape == EtapeIntrigue.Terminee && histoireRelue.DossiersIntrigues[0].ChoixRetour == ChoixIntrigue.ProtegerContrePaiement && histoireRelue.DossiersIntrigues[0].PaiementProtection == 500 && Intrigues.LirePour(histoireRelue, profils, 9, suivi.IncidentInitial, "c").DecisionConnue == DecisionPlainte.Etouffer, "étapes et choix conservés après rechargement");
            var lu = stock.Charger("save", save); var contexte = Intrigues.LirePour(lu, profils, 2, incident, "c");
            V(contexte != null && contexte.ClientNom == "Client fictif" && contexte.DecisionConnue == DecisionPlainte.Etouffer && lu.IncidentsIntrigues[0].Narration == "Texte fictif.", "persistance et identité du client");
            var autre = new EtatPartie { Actif = true }; autre.Personnages.Add(Fiche("a")); stock.Enregistrer("autre", save, autre);
            V(Intrigues.LirePour(stock.Charger("autre", save), profils, 2, incident, "a") == null, "isolement entre parties");
            foreach (string chemin in Directory.GetFiles(Path.Combine(dir, "mod"), "*.json"))
            {
                string json = File.ReadAllText(chemin);
                string ancien = json.Replace("\"ClientsIntrigues\":", "\"AncienClientsIntrigues\":")
                    .Replace("\"IncidentsIntrigues\":", "\"AncienIncidentsIntrigues\":")
                    .Replace("\"SavoirsIntrigues\":", "\"AncienSavoirsIntrigues\":");
                File.WriteAllText(chemin, ancien);
            }
            var ancienEtat = stock.Charger("save", save);
            V(ancienEtat.ClientsIntrigues == null && ancienEtat.IncidentsIntrigues == null && ancienEtat.SavoirsIntrigues == null, "ancienne sauvegarde sans champs d'intrigue compatible");
        }
        finally { Directory.Delete(dir, true); }
        Console.WriteLine("Tests des fondations d'intrigues réussis.");
    }
}
