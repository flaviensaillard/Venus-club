using System;
using BepInEx;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[BepInPlugin("fr.venusclub.apercu", "Venus Club - Apercu", "0.2.0")]
public class VenusClubApercu : BaseUnityPlugin
{
    private Type club;
    private bool visible, ouvert, eventSystemEtaitActif;
    private int onglet;
    private float prochainTest;
    private EventSystem events;
    private Texture2D fond, rose;
    private GUIStyle titre, texte, bouton, panneau;

    private void Awake()
    {
        club = Type.GetType("ClubBehaviors, Assembly-CSharp");
        Logger.LogInfo("Type ClubBehaviors : " + (club != null ? "trouve" : "introuvable"));
    }

    private void Update()
    {
        if (Time.unscaledTime < prochainTest) return;
        prochainTest = Time.unscaledTime + 1f;
        visible = club != null && UnityEngine.Object.FindObjectOfType(club) != null;
        if (!visible && ouvert) Fermer();
    }

    private Texture2D Couleur(Color couleur)
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, couleur);
        texture.Apply();
        return texture;
    }

    private void Styles()
    {
        if (panneau != null) return;
        fond = Couleur(new Color(0.08f, 0.02f, 0.10f, 1f));
        rose = Couleur(new Color(0.65f, 0.05f, 0.36f, 1f));
        Font police = null;
        foreach (Text t in UnityEngine.Object.FindObjectsOfType<Text>())
            if (t.isActiveAndEnabled && t.font != null) { police = t.font; break; }
        panneau = new GUIStyle(GUI.skin.box);
        panneau.normal.background = fond;
        bouton = new GUIStyle(GUI.skin.button);
        bouton.normal.background = bouton.hover.background = bouton.active.background = rose;
        bouton.normal.textColor = bouton.hover.textColor = bouton.active.textColor = Color.white;
        bouton.font = police;
        bouton.fontStyle = FontStyle.Bold;
        bouton.fontSize = 21;
        bouton.wordWrap = true;
        titre = new GUIStyle(GUI.skin.label);
        titre.font = police;
        titre.fontSize = 25;
        titre.fontStyle = FontStyle.Bold;
        titre.normal.textColor = Color.white;
        texte = new GUIStyle(titre);
        texte.fontSize = 19;
        texte.wordWrap = true;
    }

    private void Ouvrir()
    {
        events = EventSystem.current;
        eventSystemEtaitActif = events != null && events.enabled;
        if (eventSystemEtaitActif) events.enabled = false;
        ouvert = true;
    }

    private void Fermer()
    {
        ouvert = false;
        if (events != null && eventSystemEtaitActif) events.enabled = true;
        events = null;
        eventSystemEtaitActif = false;
    }

    private void OnGUI()
    {
        if (!visible) return;
        Styles();
        GUI.depth = -1000;
        Matrix4x4 ancienne = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
            new Vector3(Screen.width / 1568f, Screen.height / 882f, 1f));
        try
        {
            if (!ouvert)
            {
                if (GUI.Button(new Rect(139, 545, 212, 76), "Suivi du club\nAPERÇU", bouton)) Ouvrir();
                return;
            }
            GUI.Box(new Rect(380, 115, 808, 650), GUIContent.none, panneau);
            GUI.Label(new Rect(410, 135, 650, 40), "APERÇU - aucune mécanique active", titre);
            if (GUI.Button(new Rect(1100, 135, 60, 40), "X", bouton)) Fermer();
            if (GUI.Button(new Rect(410, 190, 225, 65), "Grossesses", bouton)) onglet = 0;
            if (GUI.Button(new Rect(670, 190, 225, 65), "Lactation", bouton)) onglet = 1;
            if (GUI.Button(new Rect(930, 190, 225, 65), "Crèche", bouton)) onglet = 2;
            string[] titres = { "Suivi des grossesses", "Suivi de la lactation", "Gestion de la crèche" };
            GUI.Label(new Rect(415, 300, 650, 40), titres[onglet], titre);
            GUI.Label(new Rect(415, 350, 700, 80), "Prototype : fonctionnalités et visuels non intégrés.", texte);
        }
        finally { GUI.matrix = ancienne; }
    }

    private void OnDestroy()
    {
        Fermer();
        if (fond != null) Destroy(fond);
        if (rose != null) Destroy(rose);
    }
}
