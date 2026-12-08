// Unity est simulé : teste la navigation, pas le rendu réel.
using System;
using System.Collections.Generic;
using VenusMod;
namespace UnityEngine
{
    public class Texture { public int width = 100, height = 100; }
    public class Sprite { public Texture texture = new Texture(); public Rect textureRect = new Rect(0, 0, 100, 100); }
    public struct Rect { public float x, y, width, height; public Rect(float a,float b,float c,float d) { x=a; y=b; width=c; height=d; } }
    public struct Color { public static Color white { get { return new Color(); } } }
    public enum FontStyle { Normal, Bold }
    public class GUIStyleState { public Color textColor; }
    public class GUIStyle { public int fontSize; public FontStyle fontStyle; public bool wordWrap; public GUIStyleState normal = new GUIStyleState(); public GUIStyle() {} public GUIStyle(GUIStyle s) {} }
    public class GUISkin { public GUIStyle label = new GUIStyle(), button = new GUIStyle(); }
    public sealed class GUIContent { public static GUIContent none = new GUIContent(); }
    public static class GUI
    {
        public static GUISkin skin = new GUISkin(); public static string Clic; public static bool enabled = true; public static string Saisie;
        public static string TextField(Rect r, string text, int max) { if (Saisie == null) return text; var s = Saisie; Saisie = null; return s; }
        public static void DrawTextureWithTexCoords(Rect rect, Texture t, Rect uv) {}
        public static void Box(Rect r, GUIContent c, GUIStyle s) {}
        public static void Label(Rect r, string text, GUIStyle s) {}
        public static bool Button(Rect r, string text, GUIStyle s) { if (enabled && Clic != null && text.StartsWith(Clic)) { Clic = null; return true; } return false; }
    }
    public static class Resources { public static T Load<T>(string s) where T : class { return null; } }
}
public sealed class FausseEconomieUI : IEncaissementProtection
{
    public int Appels;
    public bool Disponible { get { return true; } }
    public bool EncaisserProtection() { Appels++; return true; }
}
public class FausseAideAlliee : IDepenseAide
{
    public int appels;
    public bool DisponibleAide { get { return true; } }
    public bool VerserAide(object personne) { appels++; return true; }
    public bool PreleverDette(object personne) { return false; }
}
public class EnergieFictiveIntrigue : IEnergieIntrigue
{
    public int appels;
    public ResultatEnergie Appliquer(object personne) { appels++; return ResultatEnergie.Effectue; }
}
public static class VenusIntriguesUITests
{
    static void V(bool b, string message) { if (!b) throw new Exception(message); }
    public static void Main()
    {
        var etat = new EtatPartie { Actif = true };
        var profils = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 24, Source = new object() }, new ProfilJeu { Dossier = "b", Age = 25, Source = new object() } };
        etat.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        etat.Personnages.Add(new PersonnageEtat { Identifiant = "b", Age = 25, MajoriteConfirmee = true });
        string id = Intrigues.OuvrirDossier(etat, profils, 1, "client", "arrogant", "a", "b", NaturePlainte.Menaces);
        var ui = new IntriguesUI(); var impactEnergie = new EnergieFictiveIntrigue(); ui.ConfigurerEnergie(impactEnergie); var economie = new FausseEconomieUI(); ui.ConfigurerEconomie(economie); var panneau = new UnityEngine.GUIStyle(); var dossier = etat.DossiersIntrigues[0];
        V(!ui.Ouvrir(etat, profils, 0, dossier), "pas d'ouverture anticipée");
        V(ui.Ouvrir(etat, profils, 1, dossier) && impactEnergie.appels == 1 && dossier.EnergiePlainteInitiale, "ouverture plainte et impact réel simulé");
        UnityEngine.GUI.Clic = "Plus tard"; V(ui.Dessiner(etat, profils, 1, true, panneau) && dossier.Etape == EtapeIntrigue.Plainte, "report sans choix");
        V(ui.Ouvrir(etat, profils, 1, dossier) && impactEnergie.appels == 1, "réouverture sans double impact");
        UnityEngine.GUI.Clic = "Étouffer"; V(ui.Dessiner(etat, profils, 1, true, panneau) && dossier.Etape == EtapeIntrigue.RetourClient, "plainte couverte");
        V(!ui.Ouvrir(etat, profils, 1, dossier) && ui.Ouvrir(etat, profils, 2, dossier), "retour le lendemain");
        UnityEngine.GUI.Saisie = "Je vais t'écouter."; UnityEngine.GUI.Clic = "Répondre";
        V(!ui.Dessiner(etat, profils, 2, true, panneau) && etat.Personnages[0].SouvenirsDialogues.Exists(x => x.Role == "joueur" && x.Texte == "Je vais t'écouter."), "saisie libre mémorisée sur la bonne fille");
        UnityEngine.GUI.Clic = "Le protéger"; V(!ui.Dessiner(etat, profils, 2, true, panneau) && economie.Appels == 0 && dossier.Etape == EtapeIntrigue.RetourClient, "demande sans paiement");
        UnityEngine.GUI.Clic = "Annuler"; V(!ui.Dessiner(etat, profils, 2, true, panneau) && economie.Appels == 0 && dossier.Etape == EtapeIntrigue.RetourClient, "annulation sans paiement");
        UnityEngine.GUI.Clic = "Le protéger"; V(!ui.Dessiner(etat, profils, 2, true, panneau), "nouvelle demande");
        UnityEngine.GUI.Clic = "Confirmer le paiement"; V(ui.Dessiner(etat, profils, 2, true, panneau) && economie.Appels == 1 && dossier.Etape == EtapeIntrigue.SecondePlainte && dossier.PaiementProtection == 500, "confirmation paie et autorise le retour");
        V(ui.Ouvrir(etat, profils, 3, dossier) && dossier.IncidentSecond != null && impactEnergie.appels == 2 && dossier.EnergiePlainteSeconde, "seconde plainte et impact");
        string second = dossier.IncidentSecond; UnityEngine.GUI.Clic = "Plus tard"; ui.Dessiner(etat, profils, 3, true, panneau);
        V(ui.Ouvrir(etat, profils, 3, dossier) && dossier.IncidentSecond == second && etat.IncidentsIntrigues.Count == 2 && impactEnergie.appels == 2, "report sans créer une autre plainte ni double impact");
        UnityEngine.GUI.Clic = "Ignorer"; V(ui.Dessiner(etat, profils, 3, true, panneau) && dossier.Etape == EtapeIntrigue.Revelation, "seconde plainte");
        V(ui.Ouvrir(etat, profils, 4, dossier), "révélation ouverte");
        V(Intrigues.LirePour(etat, profils, 4, dossier.IncidentInitial, "b").ConnaitPaiement, "révélation du paiement");
        UnityEngine.GUI.Clic = "Reconnaître"; V(ui.Dessiner(etat, profils, 4, true, panneau) && dossier.Etape == EtapeIntrigue.Confrontation, "vérité reconnue");
        V(ui.Ouvrir(etat, profils, 5, dossier), "confrontation ouverte");
        V(ui.Dessiner(etat, profils, 5, false, panneau) && !ui.Ouverte, "sortie du bureau ferme la scène");
        V(ui.Ouvrir(etat, profils, 5, dossier), "réouverture confrontation");
        UnityEngine.GUI.Clic = "Les monter"; V(ui.Dessiner(etat, profils, 5, true, panneau) && dossier.Etape == EtapeIntrigue.Terminee, "confrontation terminée");
        V(!ui.Ouvrir(etat, profils, 6, dossier), "dossier fini non rejoué");
        var avertis = new EtatPartie { Actif = true };
        avertis.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        avertis.Personnages.Add(new PersonnageEtat { Identifiant = "b", Age = 25, MajoriteConfirmee = true });
        string avis = Intrigues.OuvrirDossier(avertis, profils, 1, "client", "trait", "a", "b", NaturePlainte.Menaces);
        V(Intrigues.PreparerAvertissement(avertis, profils, 1, avis) && ui.Ouvrir(avertis, profils, 1, avertis.DossiersIntrigues[0]), "ouverture de la témoin");
        UnityEngine.GUI.Clic = "Ignorer son avertissement";
        V(ui.Dessiner(avertis, profils, 1, true, panneau) && avertis.DossiersIntrigues[0].ChoixAvertissement == ChoixIntrigue.Ignorer && avertis.Personnages[1].SouvenirsDialogues.Exists(x => x.Role == "decision"), "choix mémorisé chez la témoin");
        V(avertis.Personnages[0].SouvenirsDialogues == null, "décision non ajoutée à la mémoire de la victime");
        var trois = new EtatPartie { Actif = true };
        foreach (string cle in new[] { "a", "b", "c" }) trois.Personnages.Add(new PersonnageEtat { Identifiant = cle, Age = 24, MajoriteConfirmee = true });
        var troisProfils = new List<ProfilJeu>(profils) { new ProfilJeu { Dossier = "c", Age = 24, Source = new object() } };
        string trilogie = Intrigues.OuvrirDossier(trois, troisProfils, 1, "client", "trait", "a", "b", NaturePlainte.Menaces);
        var chaine = trois.DossiersIntrigues[0];
        V(Intrigues.Choisir(trois, troisProfils, 1, trilogie, ChoixIntrigue.Couvrir, null) && Intrigues.Choisir(trois, troisProfils, 2, trilogie, ChoixIntrigue.AccepterRetour, null), "préparation à trois");
        V(ui.Ouvrir(trois, troisProfils, 3, chaine) && trois.IncidentsIntrigues.Find(x => x.Id == chaine.IncidentSecond).Personne == "c", "deuxième victime distincte de l'alliée");
        UnityEngine.GUI.Clic = "Ignorer"; V(ui.Dessiner(trois, troisProfils, 3, true, panneau) && chaine.Etape == EtapeIntrigue.Revelation, "seconde plainte à trois");
        V(ui.Ouvrir(trois, troisProfils, 4, chaine), "révélation à la seconde victime");
        V(Intrigues.LirePour(trois, troisProfils, 4, chaine.IncidentInitial, "c").ConnaitRetour && !Intrigues.LirePour(trois, troisProfils, 4, chaine.IncidentInitial, "c").ConnaitPaiement, "retour connu sans paiement inventé");
        UnityEngine.GUI.Clic = "L'accuser"; V(ui.Dessiner(trois, troisProfils, 4, true, panneau) && chaine.Etape == EtapeIntrigue.Alliee, "accusation puis alliée");
        V(ui.Ouvrir(trois, troisProfils, 5, chaine), "dialogue de l'alliée");
        UnityEngine.GUI.Clic = "Suspendre son aide"; V(ui.Dessiner(trois, troisProfils, 5, true, panneau) && chaine.ChoixAlliee == ChoixIntrigue.Diviser && chaine.Etape == EtapeIntrigue.Confrontation, "alliée retournée par menace");
        V(ui.Ouvrir(trois, troisProfils, 6, chaine), "confrontation finale à trois");
        UnityEngine.GUI.Clic = "Les écouter"; V(ui.Dessiner(trois, troisProfils, 6, true, panneau) && chaine.Etape == EtapeIntrigue.Terminee, "fin du parcours à trois");
        var soutien = new EtatPartie { Actif = true };
        foreach (string cle in new[] { "a", "b", "c" }) soutien.Personnages.Add(new PersonnageEtat { Identifiant = cle, Age = 24, MajoriteConfirmee = true });
        var aideAlliee = new FausseAideAlliee(); ui.ConfigurerAide(aideAlliee);
        string soutienId = Intrigues.OuvrirDossier(soutien, troisProfils, 1, "client", "trait", "a", "b", NaturePlainte.Menaces); var soutienD = soutien.DossiersIntrigues[0];
        V(Intrigues.Choisir(soutien, troisProfils, 1, soutienId, ChoixIntrigue.Couvrir, null) && Intrigues.Choisir(soutien, troisProfils, 2, soutienId, ChoixIntrigue.AccepterRetour, null), "préparer aide alliée");
        V(Intrigues.PreparerSecondePlainte(soutien, troisProfils, 3, soutienId, "c") && Intrigues.Choisir(soutien, troisProfils, 3, soutienId, ChoixIntrigue.Ignorer, "c") && Intrigues.PreparerRevelation(soutien, troisProfils, 4, soutienId) && Intrigues.Choisir(soutien, troisProfils, 4, soutienId, ChoixIntrigue.Ecouter, "c"), "aide promise créée");
        V(soutienD.AideAllieePromise == 200 && ui.Ouvrir(soutien, troisProfils, 5, soutienD), "ouvrir aide de l’alliée");
        UnityEngine.GUI.Clic = "Verser son aide"; V(!ui.Dessiner(soutien, troisProfils, 5, true, panneau) && aideAlliee.appels == 0, "confirmation exigée");
        UnityEngine.GUI.Clic = "Confirmer l’aide"; V(ui.Dessiner(soutien, troisProfils, 5, true, panneau) && aideAlliee.appels == 1 && soutienD.AideAllieeVersee == 200 && soutienD.AideAllieePromise == 0 && soutienD.Etape == EtapeIntrigue.Confrontation, "aide payée et enregistrée");
        V(TransactionAlliee.Confirmer(soutien, troisProfils, 5, soutienD, "b", aideAlliee) == ResultatAide.Refuse && aideAlliee.appels == 1, "pas de double versement");
        var seule = new EtatPartie { Actif = true }; seule.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        var unProfil = new List<ProfilJeu> { profils[0] };
        string iso = Intrigues.OuvrirDossier(seule, unProfil, 1, "client", "trait", "a", null, NaturePlainte.Menaces);
        var isol = seule.DossiersIntrigues[0];
        V(Intrigues.Choisir(seule, unProfil, 1, iso, ChoixIntrigue.Couvrir, null) && Intrigues.Choisir(seule, unProfil, 2, iso, ChoixIntrigue.AccepterRetour, null), "dossier à une seule adulte");
        V(ui.Ouvrir(seule, unProfil, 3, isol), "proposer de patienter sans seconde fille");
        UnityEngine.GUI.Clic = "Attendre"; V(ui.Dessiner(seule, unProfil, 3, true, panneau) && isol.Etape == EtapeIntrigue.SecondePlainte, "attente sans clôture silencieuse");
        V(ui.Ouvrir(seule, unProfil, 4, isol), "réouverture sans seconde fille");
        UnityEngine.GUI.Clic = "Clore sans"; V(ui.Dessiner(seule, unProfil, 4, true, panneau) && isol.Etape == EtapeIntrigue.Terminee && seule.IncidentsIntrigues.Count == 1, "clôture volontaire sans inventer de victime");
        Console.WriteLine("Tests simulés de l'interface d'intrigue réussis.");
    }
}
