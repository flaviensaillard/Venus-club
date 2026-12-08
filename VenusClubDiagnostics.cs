using System;
using System.Reflection;
using BepInEx;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Lecture seule : pas de modification de jeu, de sauvegarde ou de personnage.
[BepInPlugin("fr.venusclub.diagnostics", "Venus Club - Diagnostics", "0.1.0")]
public class VenusClubDiagnostics : BaseUnityPlugin
{
    private FieldInfo jour;
    private object dernierJour;
    private float prochaineVerification;

    private void Awake()
    {
        Type club = Type.GetType("GMClubData, Assembly-CSharp");
        if (club != null)
            jour = club.GetField("day", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        Logger.LogInfo("Diagnostics en lecture seule. Champ jour : " + (jour != null ? "trouve" : "introuvable"));
        SceneManager.sceneLoaded += SceneChargee;
        Scene active = SceneManager.GetActiveScene();
        Logger.LogInfo("Scene active : " + active.name + " (index " + active.buildIndex + ")");
    }

    private void SceneChargee(Scene scene, LoadSceneMode mode)
    {
        Logger.LogInfo("Scene chargee : " + scene.name + " (index " + scene.buildIndex + ")");
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F9)) ReleverBoutons();
        if (jour == null || Time.unscaledTime < prochaineVerification) return;
        prochaineVerification = Time.unscaledTime + 2f;
        try
        {
            object valeur = jour.GetValue(null);
            if (!object.Equals(valeur, dernierJour))
            {
                dernierJour = valeur;
                Logger.LogInfo("Jour du club : " + valeur);
            }
        }
        catch (Exception e)
        {
            Logger.LogWarning("Lecture du jour impossible : " + e.Message);
            jour = null;
        }
    }

    private void ReleverBoutons()
    {
        Logger.LogInfo("=== Boutons actifs : ecran " + Screen.width + " x " + Screen.height + " ===");
        foreach (Button bouton in Resources.FindObjectsOfTypeAll<Button>())
        {
            if (!bouton.gameObject.scene.IsValid() || !bouton.gameObject.activeInHierarchy) continue;
            RectTransform rect = bouton.transform as RectTransform;
            if (rect == null) continue;
            Canvas canvas = bouton.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector3[] coins = new Vector3[4];
            rect.GetWorldCorners(coins);
            Vector2 basGauche = RectTransformUtility.WorldToScreenPoint(camera, coins[0]);
            Vector2 hautDroit = RectTransformUtility.WorldToScreenPoint(camera, coins[2]);
            Logger.LogInfo("Bouton " + bouton.gameObject.name + " : " + basGauche + " -> " + hautDroit);
        }
        Logger.LogInfo("=== Fin des boutons ===");
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= SceneChargee;
    }
}
