using System;
using System.Reflection;
using BepInEx;
using UnityEngine;

[BepInPlugin("fr.venusclub.triche", "Venus Club - Triche", "1.0.0")]
public class VenusClubTriche : BaseUnityPlugin
{
    private bool ouvert;
    private Rect fenetre = new Rect(30, 30, 280, 260);
    private string message = "Chargez une partie avant utilisation.";
    private Type club;

    private void Awake()
    {
        club = Type.GetType("GMClubData, Assembly-CSharp");
        if (club == null) Logger.LogError("GMClubData introuvable.");
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F8)) ouvert = !ouvert;
    }

    private void OnGUI()
    {
        if (ouvert) fenetre = GUI.Window(84621, fenetre, DessinerFenetre, "Venus Club - Triche (F8)");
    }

    private void DessinerFenetre(int id)
    {
        GUILayout.BeginVertical();
        if (GUILayout.Button("Argent +1 000")) Ajouter("money", 1000);
        if (GUILayout.Button("Argent +10 000")) Ajouter("money", 10000);
        if (GUILayout.Button("Influence +10")) Ajouter("influence", 10);
        if (GUILayout.Button("Relations +10")) Ajouter("connection", 10);
        GUILayout.Label(message);
        if (GUILayout.Button("Fermer")) ouvert = false;
        GUILayout.EndVertical();
        GUI.DragWindow(new Rect(0, 0, 10000, 20));
    }

    private void Ajouter(string nom, int montant)
    {
        try
        {
            if (club == null) throw new Exception("Donnees du club introuvables.");
            FieldInfo champ = club.GetField(nom, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (champ == null) throw new Exception("Valeur introuvable : " + nom);
            object ancienne = champ.GetValue(null);
            if (champ.FieldType == typeof(int))
                champ.SetValue(null, (int)Math.Min(int.MaxValue, (long)(int)ancienne + montant));
            else if (champ.FieldType == typeof(float))
                champ.SetValue(null, (float)ancienne + montant);
            else
                throw new Exception("Type non pris en charge : " + champ.FieldType.Name);
            message = nom + " : " + champ.GetValue(null);
            Logger.LogInfo("Valeur modifiee : " + message);
        }
        catch (Exception ex)
        {
            message = "Erreur : " + ex.Message;
            Logger.LogError(ex);
        }
    }
}
