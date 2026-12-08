using System;
using BepInEx;
using UnityEngine;

// Apercu graphique uniquement : ne modifie ni sauvegarde, ni personnage, ni gameplay.
[BepInPlugin("fr.venusclub.menuapercu", "Venus Club - Apercu du menu", "0.1.0")]
public sealed class VenusClubMenuPrototype : BaseUnityPlugin
{
    private Type clubType;
    private bool clubVisible;
    private bool ouvert;
    private int onglet;
    private float prochaineDetection;
    private Texture2D fondBouton;
    private GUIStyle bouton;
    private GUIStyle titre;
    private GUIStyle texte;

    private void Awake()
    {
        clubType = Type.GetType("ClubBehaviors, Assembly-CSharp");
        if (clubType == null) Logger.LogWarning("ClubBehaviors introuvable : bouton indisponible.");
    }

    private void Update()
    {
        if (Time.unscaledTime < prochaineDetection) return;
        prochaineDetection = Time.unscaledTime + 1f;
        clubVisible = clubType != null && UnityEngine.Object.FindObjectOfType(clubType) != null;
        if (!clubVisible) ouvert = false;
    }

    private void InitialiserStyles()
    {
        if (bouton != null) return;
        fondBouton = new Texture2D(1, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
        {
            float t = y / 63f;
            fondBouton.SetPixel(0, y, Color.Lerp(new Color(0.75f, 0.01f, 0.17f), new Color(0.63f, 0.06f, 0.67f), t));
        }
        fondBouton.Apply();
        bouton = new GUIStyle(GUI.skin.button);
        bouton.normal.background = fondBouton;
        bouton.hover.background = fondBouton;
        bouton.active.background = fondBouton;
        bouton.normal.textColor = bouton.hover.textColor = bouton.active.textColor = Color.white;
        bouton.fontStyle = FontStyle.Bold;
        bouton.fontSize = 19;
        bouton.wordWrap = true;
        titre = new GUIStyle(GUI.skin.label);
        titre.fontSize = 22;
        titre.fontStyle = FontStyle.Bold;
        titre.normal.textColor = Color.white;
        texte = new GUIStyle(GUI.skin.label);
        texte.fontSize = 16;
        texte.wordWrap = true;
        texte.normal.textColor = Color.white;
    }

    private void OnGUI()
    {
        if (!clubVisible) return;
        InitialiserStyles();
        Matrix4x4 ancien = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1568f, Screen.height / 882f, 1f));
        try
        {
            if (!ouvert)
            {
                if (GUI.Button(new Rect(139, 545, 212, 76), "Suivi du club\n(Apercu)", bouton)) ouvert = true;
                return;
            }
            GUI.Box(new Rect(380, 115, 808, 650), "");
            GUI.Label(new Rect(410, 130, 620, 35), "Suivi du club - apercu graphique", titre);
            if (GUI.Button(new Rect(1095, 125, 65, 40), "X", bouton)) ouvert = false;
            if (GUI.Button(new Rect(410, 190, 225, 65), "Grossesses", bouton)) onglet = 0;
            if (GUI.Button(new Rect(670, 190, 225, 65), "Lactation", bouton)) onglet = 1;
            if (GUI.Button(new Rect(930, 190, 225, 65), "Creche", bouton)) onglet = 2;
            string[] noms = { "Suivi des grossesses", "Suivi de la lactation", "Gestion de la creche" };
            GUI.Label(new Rect(415, 290, 710, 35), noms[onglet], titre);
            GUI.Label(new Rect(415, 350, 700, 150), "APERCU UNIQUEMENT : aucune mecanique n'est active. Les portraits, le suivi, les dialogues et les sauvegardes ne sont pas encore implementes.", texte);
        }
        finally { GUI.matrix = ancien; }
    }

    private void OnDestroy()
    {
        if (fondBouton != null) Destroy(fondBouton);
    }
}
