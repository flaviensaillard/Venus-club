// Tests du pont par appels directs : Harmony et les classes du jeu sont simulés.
using System;
using System.Reflection;
using VenusMod;
namespace HarmonyLib
{
    public static class AccessTools
    {
        public static Type TypeByName(string name) { return Type.GetType(name); }
        public static MethodInfo Method(Type type, string name, Type[] args) { return type.GetMethod(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, args, null); }
    }
    public sealed class HarmonyMethod : Attribute { public HarmonyMethod(Type type, string method) { } }
    public sealed class Harmony
    {
        public Harmony(string id) { }
        public void Patch(MethodBase method, HarmonyMethod prefix = null, HarmonyMethod postfix = null) { }
        public void UnpatchSelf() { }
    }
}
public sealed class BoothGameBehavior
{
    private float boothGameTime;
    public BoothGameBehavior(float temps) { boothGameTime = temps; }
    public void Regler(float temps) { boothGameTime = temps; }
    private void Update() { }
}
public static class BoothGameData { public static bool boothGameIsPaused; }
public static class GMClubData { public static string internetReport; }
public sealed class ClubBehaviors { private void DisplayRecap() { } }

public static class VenusPontVentesTests
{
    private static void V(bool ok, string message) { if (!ok) throw new Exception(message); }
    private static void Appeler(string method, params object[] args)
    {
        typeof(PontVentesSoiree).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
    }
    public static void Main()
    {
        var etat = new EtatPartie { JourVentesCocktailsCode = 6, NombreCocktailsSoir = 2, RecettesCocktailsSoir = 300 };
        int ventes = 0, alertes = 0;
        using (var pont = new PontVentesSoiree(() => ventes++, rapport => VentesAutomatiques.CompleterRapport(rapport, etat, 6), _ => alertes++))
        {
            var scene = new BoothGameBehavior(100);
            Appeler("ApresUpdate", scene); scene.Regler(80); Appeler("ApresUpdate", scene);
            V(ventes == 0, "pas de vente avant le délai");
            scene.Regler(70); Appeler("ApresUpdate", scene); Appeler("ApresUpdate", scene);
            V(ventes == 1, "une vente après 30 secondes, sans doublon");
            BoothGameData.boothGameIsPaused = true; scene.Regler(20); Appeler("ApresUpdate", scene);
            BoothGameData.boothGameIsPaused = false; Appeler("ApresUpdate", scene);
            V(ventes == 1, "pause sans vente ni rattrapage");
            scene.Regler(60); Appeler("ApresUpdate", scene);
            V(ventes == 1, "remontée du compteur réinitialise");
            scene.Regler(30); Appeler("ApresUpdate", scene); V(ventes == 2, "reprise de soirée");
            pont.Effacer(); scene.Regler(1); Appeler("ApresUpdate", scene); V(ventes == 2, "changement de session sans rattrapage");
            GMClubData.internetReport = "Rapport"; Appeler("AvantRapport"); Appeler("AvantRapport");
            V(GMClubData.internetReport.Contains("Cocktails vendus : 2") && GMClubData.internetReport.Contains("recettes : 300"), "rapport de fin de soirée");
            V(GMClubData.internetReport.IndexOf("[Venus]") == GMClubData.internetReport.LastIndexOf("[Venus]"), "rapport sans doublon");
            V(alertes == 0, "aucune erreur inattendue");
        }
        Appeler("ApresUpdate", new BoothGameBehavior(1));
        Console.WriteLine("Tests simulés du pont de ventes réussis.");
    }
}
