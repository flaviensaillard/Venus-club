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
        var ui = new IntriguesUI(); var panneau = new UnityEngine.GUIStyle(); var dossier = etat.DossiersIntrigues[0];
        V(!ui.Ouvrir(etat, profils, 0, dossier), "pas d'ouverture anticipée");
        V(ui.Ouvrir(etat, profils, 1, dossier), "ouverture plainte");
        UnityEngine.GUI.Clic = "Plus tard"; V(ui.Dessiner(etat, profils, 1, true, panneau) && dossier.Etape == EtapeIntrigue.Plainte, "report sans choix");
        V(ui.Ouvrir(etat, profils, 1, dossier), "réouverture");
        UnityEngine.GUI.Clic = "Étouffer"; V(ui.Dessiner(etat, profils, 1, true, panneau) && dossier.Etape == EtapeIntrigue.RetourClient, "plainte couverte");
        V(!ui.Ouvrir(etat, profils, 1, dossier) && ui.Ouvrir(etat, profils, 2, dossier), "retour le lendemain");
        UnityEngine.GUI.Saisie = "Je vais t'écouter."; UnityEngine.GUI.Clic = "Répondre";
        V(!ui.Dessiner(etat, profils, 2, true, panneau) && etat.Personnages[0].SouvenirsDialogues.Exists(x => x.Role == "joueur" && x.Texte == "Je vais t'écouter."), "saisie libre mémorisée sur la bonne fille");
        UnityEngine.GUI.Clic = "Le laisser revenir"; V(ui.Dessiner(etat, profils, 2, true, panneau) && dossier.Etape == EtapeIntrigue.SecondePlainte, "retour autorisé");
        V(ui.Ouvrir(etat, profils, 3, dossier) && dossier.IncidentSecond != null, "seconde plainte préparée");
        string second = dossier.IncidentSecond; UnityEngine.GUI.Clic = "Plus tard"; ui.Dessiner(etat, profils, 3, true, panneau);
        V(ui.Ouvrir(etat, profils, 3, dossier) && dossier.IncidentSecond == second && etat.IncidentsIntrigues.Count == 2, "report sans créer une autre plainte");
        UnityEngine.GUI.Clic = "Ignorer"; V(ui.Dessiner(etat, profils, 3, true, panneau) && dossier.Etape == EtapeIntrigue.Confrontation, "seconde plainte");
        V(ui.Ouvrir(etat, profils, 4, dossier), "confrontation ouverte");
        V(ui.Dessiner(etat, profils, 4, false, panneau) && !ui.Ouverte, "sortie du bureau ferme la scène");
        V(ui.Ouvrir(etat, profils, 4, dossier), "réouverture confrontation");
        UnityEngine.GUI.Clic = "Les monter"; V(ui.Dessiner(etat, profils, 4, true, panneau) && dossier.Etape == EtapeIntrigue.Terminee, "confrontation terminée");
        V(!ui.Ouvrir(etat, profils, 5, dossier), "dossier fini non rejoué");
        Console.WriteLine("Tests simulés de l'interface d'intrigue réussis.");
    }
}
