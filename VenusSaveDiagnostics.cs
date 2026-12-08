using System;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using BepInEx;
using HarmonyLib;

// Diagnostic passif : observe uniquement le nom des emplacements, sous forme de hash.
[BepInPlugin("fr.venusclub.savediagnostics", "Venus Club - Diagnostic sauvegardes", "0.1.0")]
public sealed class VenusSaveDiagnostics : BaseUnityPlugin
{
    private Harmony harmony;
    private static BepInEx.Logging.ManualLogSource log;

    private void Awake()
    {
        log = Logger;
        Type type = AccessTools.TypeByName("StaticFunctions");
        MethodInfo save = type == null ? null : AccessTools.Method(type, "Save", new Type[] { typeof(string) });
        MethodInfo load = type == null ? null : AccessTools.Method(type, "Load", new Type[] { typeof(string) });
        if (save == null || save.ReturnType != typeof(void) || load == null || load.ReturnType != typeof(bool))
        {
            Logger.LogError("Diagnostic inactif : signatures Save/Load inattendues.");
            return;
        }
        harmony = new Harmony("fr.venusclub.savediagnostics");
        try
        {
            harmony.Patch(save, postfix: new HarmonyMethod(typeof(VenusSaveDiagnostics), "Sauvegarde"));
            harmony.Patch(load, postfix: new HarmonyMethod(typeof(VenusSaveDiagnostics), "Chargement"));
            Logger.LogInfo("Diagnostic actif : observation des sauvegardes et chargements uniquement.");
        }
        catch (Exception e)
        {
            harmony.UnpatchSelf();
            harmony = null;
            Logger.LogError("Diagnostic inactif : " + e.Message);
        }
    }

    private static string Cle(object[] args)
    {
        string nom = args != null && args.Length > 0 ? args[0] as string : null;
        if (nom == null) return "absent";
        using (SHA256 sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(nom));
            return BitConverter.ToString(hash, 0, 8).Replace("-", "");
        }
    }

    private static void Sauvegarde(object[] __args)
    {
        try { log.LogInfo("Sauvegarde terminee ; identifiant=" + Cle(__args)); }
        catch (Exception e) { log.LogWarning("Diagnostic sauvegarde : " + e.Message); }
    }

    private static void Chargement(object[] __args, bool __result)
    {
        try { log.LogInfo("Chargement termine ; identifiant=" + Cle(__args) + " ; resultat=" + __result); }
        catch (Exception e) { log.LogWarning("Diagnostic chargement : " + e.Message); }
    }

    private void OnDestroy()
    {
        if (harmony != null) harmony.UnpatchSelf();
    }
}
