// Test autonome du pont : Harmony et Application Unity sont simules.
using System;
using System.IO;
using System.Reflection;
using VenusMod;

public static class StaticFunctions
{
    public static void Save(string slot) { }
    public static bool Load(string slot) { return true; }
}
public class MainMenuNavigation { public void OnToNewGameButtonPress(int slot) { } }
namespace UnityEngine
{
    public static class Application { public static string persistentDataPath; }
    public static class Debug { public static void LogWarning(object o) { } }
}
namespace HarmonyLib
{
    public static class AccessTools
    {
        public static Type TypeByName(string name) { return Type.GetType(name); }
        public static MethodInfo Method(Type type, string name, Type[] args) { return type.GetMethod(name, args); }
    }
    public sealed class HarmonyMethod : Attribute { public HarmonyMethod(Type type, string method) { } }
    public sealed class Harmony
    {
        public Harmony(string id) { }
        public void Patch(MethodBase method, HarmonyMethod prefix = null, HarmonyMethod postfix = null) { }
        public void UnpatchSelf() { }
    }
}
public static class VenusIntegrationTests
{
    private static void Verifier(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static void Appeler(string methode, params object[] arguments)
    {
        MethodInfo method = typeof(IntegrationSauvegardes).GetMethod(methode, BindingFlags.NonPublic | BindingFlags.Static);
        method.Invoke(null, arguments);
    }
    public static void Main()
    {
        string dir = Path.Combine(Path.GetTempPath(), "venus-pont-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            UnityEngine.Application.persistentDataPath = dir;
            string jeu = Path.Combine(dir, "save.sav_1");
            File.WriteAllText(jeu, "original");
            using (var pont = new IntegrationSauvegardes(Path.Combine(dir, "mod")))
            {
                Appeler("AvantChargement");
                Appeler("ApresChargement", new object[] { "save.sav_1" }, true);
                Verifier(pont.Etat != null && !pont.Etat.Actif, "nouvelle session inactive");
                pont.Etat.DernierJour = 5;
                File.WriteAllText(jeu, "sauvegarde valide");
                Appeler("ApresSauvegarde", (object)new object[] { "save.sav_1" });
                Verifier(pont.Statut.Contains("enregistrés"), "sauvegarde du mod");
                Appeler("AvantChargement");
                Appeler("ApresChargement", new object[] { "save.sav_1" }, true);
                Verifier(pont.Etat != null && pont.Etat.DernierJour == 5, "rechargement");
                Appeler("ApresSauvegarde", (object)new object[] { "autosave1.sav" });
                Verifier(pont.SlotActif == "save.sav_1" && pont.Statut.Contains("Autre emplacement"), "autosave isolé");
                Appeler("AvantNouvellePartie");
                Verifier(pont.Etat == null, "nouvelle partie vide la session");
                Appeler("AvantChargement");
                Appeler("ApresChargement", new object[] { "save.sav_1" }, false);
                Verifier(pont.Etat == null, "chargement échoué");
                File.WriteAllText(jeu, "partie ecrasee");
                Appeler("AvantChargement");
                Appeler("ApresChargement", new object[] { "save.sav_1" }, true);
                Verifier(pont.Etat == null && pont.Statut.Contains("non chargés"), "emplacement ecrase refuse");
            }
            Console.WriteLine("Tous les tests du pont de sauvegarde sont passes.");
        }
        finally { Directory.Delete(dir, true); }
    }
}
