using System;
using HarmonyLib;

// Ne se branche pas sur PassADay, également utilisé sans soirée de cabine.
internal sealed class PontFermetureIntrigues : IDisposable
{
    private static PontFermetureIntrigues courant;
    private readonly Harmony harmony;
    private readonly Action fermer;
    private readonly Action<string> journal;
    internal PontFermetureIntrigues(Action fermeture, Action<string> log)
    {
        if (courant != null) throw new InvalidOperationException("Pont de fermeture déjà actif.");
        var type = AccessTools.TypeByName("BoothGameBehavior");
        var fin = type == null ? null : AccessTools.Method(type, "EndBoothGame", Type.EmptyTypes);
        if (fin == null || fin.IsStatic || fin.ReturnType != typeof(void)) throw new InvalidOperationException("Fermeture de cabine incompatible.");
        if (fermeture == null || log == null) throw new ArgumentNullException();
        fermer = fermeture; journal = log; harmony = new Harmony("fr.venusclub.intrigues.fermeture"); courant = this;
        try { harmony.Patch(fin, prefix: new HarmonyMethod(typeof(PontFermetureIntrigues), "AvantFermeture")); }
        catch { harmony.UnpatchSelf(); courant = null; throw; }
    }
    private static void AvantFermeture()
    {
        if (courant == null) return;
        try { courant.fermer(); }
        catch (Exception e) { courant.journal("Préparation d'intrigue interrompue : " + e.Message); }
    }
    public void Dispose() { if (courant != this) return; harmony.UnpatchSelf(); courant = null; }
}
