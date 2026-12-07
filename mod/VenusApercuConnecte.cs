using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

[BepInPlugin("fr.venusclub.apercu", "Venus Club - Apercu", "0.3.0")]
public sealed class VenusApercuConnecte : BaseUnityPlugin
{
    private Type clubType;
    private VenusMod.LectureJeu lecture;
    private VenusMod.IntegrationSauvegardes sauvegardes;
    private VenusMod.EvenementsJeu evenements;
    private readonly System.Random tirages = new System.Random();
    private readonly VenusMod.ProfilUI vue = new VenusMod.ProfilUI();
    private readonly HashSet<string> confirms = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Lily Rader" };
    private bool visible, ouvert, eventActif;
    private EventSystem events;
    private int onglet;
    private float prochainTest;
    private Texture2D fond, voile, rose, roseActif, cabinet, creche;
    private GUIStyle panneau, panneauInterieur, titre, texte, bouton, boutonActif;

    private void Awake()
    {
        clubType = Type.GetType("ClubBehaviors, Assembly-CSharp");
        try
        {
            lecture = new VenusMod.LectureJeu(Type.GetType("GMClubData, Assembly-CSharp"), Type.GetType("GMRecruitmentData, Assembly-CSharp"));
        }
        catch (Exception e) { Logger.LogWarning("Lecture jeu indisponible : " + e.Message); }
        try { sauvegardes = new VenusMod.IntegrationSauvegardes(Path.Combine(Application.persistentDataPath, "VenusClubMod")); }
        catch (Exception e) { Logger.LogWarning("Persistance indisponible : " + e.Message); }
        try { evenements = new VenusMod.EvenementsJeu(InteractionTerminee, message => Logger.LogWarning(message)); }
        catch (Exception e) { Logger.LogWarning("Suivi des interactions indisponible : " + e.Message); }
        SceneManager.sceneLoaded += SceneChargee;
        string repertoire = Path.Combine(Path.GetDirectoryName(Application.dataPath), "BepInEx", "plugins", "VenusClubAssets");
        cabinet = ChargerImage(Path.Combine(repertoire, "cabinet-medical.jpg"));
        creche = ChargerImage(Path.Combine(repertoire, "creche.jpg"));
    }

    private void SceneChargee(Scene scene, LoadSceneMode mode)
    {
        if (evenements != null) evenements.EffacerEnAttente();
    }

    private void InteractionTerminee(object personne, VenusMod.Protection protection)
    {
        if (sauvegardes == null || sauvegardes.Etat == null || !sauvegardes.Etat.Actif || lecture == null) return;
        try
        {
            var profils = lecture.AdultesConfirmes(confirms);
            VenusMod.EtatResultat resultat = VenusMod.GestionEvenements.Traiter(sauvegardes.Etat, profils, personne, lecture.Jour(), protection, 0.20, 0.005, tirages.NextDouble());
            if (resultat == VenusMod.EtatResultat.Grossesse) Logger.LogInfo("Suivi de grossesse ajouté au mod ; sauvegardez la partie pour le conserver.");
        }
        catch (Exception e) { Logger.LogWarning("Interaction ignorée par le mod : " + e.Message); }
    }

    private Texture2D ChargerImage(string chemin)
    {
        if (!File.Exists(chemin)) return null;
        var image = new Texture2D(2, 2, TextureFormat.RGB24, false);
        if (!ImageConversion.LoadImage(image, File.ReadAllBytes(chemin))) { Destroy(image); return null; }
        return image;
    }

    private void Update()
    {
        if (Time.unscaledTime < prochainTest) return;
        prochainTest = Time.unscaledTime + 1f;
        visible = clubType != null && UnityEngine.Object.FindObjectOfType(clubType) != null;
        if (!visible && ouvert) Fermer();
    }

    private Texture2D Couleur(Color couleur)
    {
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, couleur); tex.Apply(); return tex;
    }

    private void Styles()
    {
        if (panneau != null) return;
        fond = Couleur(new Color(0.08f, 0.02f, 0.10f, 1f));
        voile = Couleur(new Color(0.08f, 0.02f, 0.10f, 0.72f));
        rose = Couleur(new Color(0.65f, 0.05f, 0.36f, 1f));
        roseActif = Couleur(new Color(0.94f, 0.26f, 0.58f, 1f));
        panneau = new GUIStyle(GUI.skin.box); panneau.normal.background = fond;
        panneauInterieur = new GUIStyle(GUI.skin.box); panneauInterieur.normal.background = voile;
        bouton = new GUIStyle(GUI.skin.button);
        bouton.normal.background = bouton.hover.background = bouton.active.background = rose;
        bouton.normal.textColor = bouton.hover.textColor = bouton.active.textColor = Color.white;
        bouton.fontSize = 20; bouton.fontStyle = FontStyle.Bold; bouton.wordWrap = true;
        boutonActif = new GUIStyle(bouton);
        boutonActif.normal.background = boutonActif.hover.background = boutonActif.active.background = roseActif;
        titre = new GUIStyle(GUI.skin.label); titre.normal.textColor = Color.white; titre.fontSize = 23; titre.fontStyle = FontStyle.Bold;
        texte = new GUIStyle(titre); texte.fontSize = 16; texte.wordWrap = true;
    }

    private void Ouvrir()
    {
        events = EventSystem.current;
        eventActif = events != null && events.enabled;
        if (eventActif) events.enabled = false;
        ouvert = true;
    }
    private void Fermer()
    {
        ouvert = false;
        if (events != null && eventActif) events.enabled = true;
        events = null; eventActif = false;
    }

    private void EtatActiveGUI()
    {
        bool precedent = GUI.enabled;
        try
        {
            GUI.enabled = precedent && evenements != null;
            if (GUI.Button(new Rect(400, 295, 230, 45), sauvegardes.Etat.Actif ? "Suivi : ACTIVÉ" : "Suivi : DÉSACTIVÉ", bouton))
                sauvegardes.Etat.Actif = !sauvegardes.Etat.Actif;
        }
        finally { GUI.enabled = precedent; }
        GUI.Label(new Rect(645, 293, 510, 55), "20 % sans pilule, 0,5 % avec. Protection si fournie. Sauvegardez.", texte);
    }

    private void OnGUI()
    {
        if (!visible) return;
        Styles(); GUI.depth = -1000;
        Matrix4x4 ancienne = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1568f, Screen.height / 882f, 1));
        try
        {
            if (!ouvert)
            {
                if (GUI.Button(new Rect(139, 545, 212, 76), "Suivi du club\nAPERÇU", bouton)) Ouvrir();
                return;
            }
            GUI.Box(new Rect(340, 90, 890, 720), GUIContent.none, panneau);
            Texture2D image = onglet == 2 ? creche : cabinet;
            if (image != null) GUI.DrawTexture(new Rect(350, 100, 870, 700), image, ScaleMode.ScaleAndCrop);
            // L'image est posée sur un fond opaque : le voile ne révèle pas le jeu derrière.
            GUI.Box(new Rect(375, 130, 820, 630), GUIContent.none, panneauInterieur);
            GUI.Label(new Rect(400, 140, 670, 35), "Suivi du club — version expérimentale", titre);
            if (GUI.Button(new Rect(1110, 140, 60, 40), "X", bouton)) Fermer();
            if (GUI.Button(new Rect(400, 190, 230, 55), "Grossesses", onglet == 0 ? boutonActif : bouton)) onglet = 0;
            if (GUI.Button(new Rect(660, 190, 230, 55), "Lactation", onglet == 1 ? boutonActif : bouton)) onglet = 1;
            if (GUI.Button(new Rect(920, 190, 230, 55), "Crèche", onglet == 2 ? boutonActif : bouton)) onglet = 2;
            string statut = sauvegardes == null ? "Persistance indisponible : aucun réglage ne peut être modifié." : sauvegardes.Statut;
            GUI.Label(new Rect(400, 255, 740, 45), statut, texte);
            if (onglet == 0 && lecture != null && sauvegardes != null && sauvegardes.Etat != null)
            {
                try
                {
                    EtatActiveGUI();
                    int jour = lecture.Jour();
                    VenusMod.Notifications.MettreAJour(sauvegardes.Etat, jour);
                    vue.Dessiner(new Rect(400, 355, 750, 375), lecture.AdultesConfirmes(confirms), sauvegardes.Etat, jour);
                }
                catch (Exception e) { GUI.Label(new Rect(400, 355, 740, 80), "Lecture indisponible : " + e.Message, texte); }
            }
            else GUI.Label(new Rect(400, 315, 740, 80), "Cette partie du menu n'est pas encore fonctionnelle.", texte);
        }
        finally { GUI.matrix = ancienne; }
    }
    private void OnDestroy()
    {
        Fermer();
        SceneManager.sceneLoaded -= SceneChargee;
        if (evenements != null) evenements.Dispose();
        if (sauvegardes != null) sauvegardes.Dispose();
        if (fond != null) Destroy(fond);
        if (voile != null) Destroy(voile);
        if (rose != null) Destroy(rose);
        if (roseActif != null) Destroy(roseActif);
        if (cabinet != null) Destroy(cabinet);
        if (creche != null) Destroy(creche);
    }
}
