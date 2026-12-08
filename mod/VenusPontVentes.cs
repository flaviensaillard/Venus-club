using System;
using System.Reflection;
using HarmonyLib;

// Pont limité aux signatures de la version inspectée. Les erreurs ne bloquent jamais le jeu.
internal sealed class PontVentesSoiree : IDisposable
{
    private static PontVentesSoiree courant;
    private readonly Harmony harmony;
    private readonly FieldInfo temps, pause, rapport;
    private readonly Action vendre;
    private readonly Func<string, string> bilan;
    private readonly Action<string> journal;
    private readonly VenusMod.HorlogeVentesSoiree horloge = new VenusMod.HorlogeVentesSoiree();
    internal PontVentesSoiree(Action vente, Func<string, string> rapportSoiree, Action<string> log)
    {
        if (courant != null) throw new InvalidOperationException("Pont de vente déjà actif.");
        Type booth = AccessTools.TypeByName("BoothGameBehavior"), data = AccessTools.TypeByName("BoothGameData"), club = AccessTools.TypeByName("GMClubData"), vue = AccessTools.TypeByName("ClubBehaviors");
        if (booth == null || data == null || club == null || vue == null) throw new InvalidOperationException("Classes de soirée introuvables.");
        temps = booth.GetField("boothGameTime", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        pause = data.GetField("boothGameIsPaused", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        rapport = club.GetField("internetReport", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var update = AccessTools.Method(booth, "Update", Type.EmptyTypes);
        var recap = AccessTools.Method(vue, "DisplayRecap", Type.EmptyTypes);
        if (temps == null || temps.FieldType != typeof(float) || pause == null || pause.FieldType != typeof(bool) || rapport == null || rapport.FieldType != typeof(string) || update == null || update.ReturnType != typeof(void) || recap == null || recap.ReturnType != typeof(void)) throw new InvalidOperationException("Signatures de soirée incompatibles.");
        vendre = vente; bilan = rapportSoiree; journal = log; harmony = new Harmony("fr.venusclub.ventes"); courant = this;
        try { harmony.Patch(update, postfix: new HarmonyMethod(typeof(PontVentesSoiree), "ApresUpdate")); harmony.Patch(recap, prefix: new HarmonyMethod(typeof(PontVentesSoiree), "AvantRapport")); }
        catch { harmony.UnpatchSelf(); courant = null; throw; }
    }
    internal void Effacer() { horloge.Effacer(); }
    private static void ApresUpdate(object __instance)
    {
        if (courant == null) return;
        try
        {
            if ((bool)courant.pause.GetValue(null)) { courant.horloge.Effacer(); return; }
            if (courant.horloge.Avancer(__instance, (float)courant.temps.GetValue(__instance))) courant.vendre();
        }
        catch (Exception e) { courant.horloge.Effacer(); courant.journal("Vente automatique interrompue : " + e.Message); }
    }
    private static void AvantRapport()
    {
        if (courant == null) return;
        try { courant.rapport.SetValue(null, courant.bilan((string)courant.rapport.GetValue(null))); }
        catch (Exception e) { courant.journal("Détail des cocktails indisponible : " + e.Message); }
    }
    public void Dispose() { if (courant != this) return; harmony.UnpatchSelf(); courant = null; }
}
