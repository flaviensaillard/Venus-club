using System;
using System.Reflection;
namespace HarmonyLib
{
    public static class AccessTools
    {
        public static Type TypeByName(string name) { return Type.GetType(name); }
        public static MethodInfo Method(Type type, string name, Type[] args) { return type.GetMethod(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, args, null); }
    }
    public sealed class HarmonyMethod : Attribute { public HarmonyMethod(Type type, string method) {} }
    public sealed class Harmony
    {
        public Harmony(string id) {}
        public void Patch(MethodBase method, HarmonyMethod prefix = null, HarmonyMethod postfix = null) { if (method.Name != "EndBoothGame" || prefix == null) throw new Exception("Mauvais hook"); }
        public void UnpatchSelf() {}
    }
}
public sealed class BoothGameBehavior { private void EndBoothGame() {} }
public static class VenusPontMatinTests
{
    static void V(bool b, string m) { if (!b) throw new Exception(m); }
    static void Appel() { typeof(PontFermetureIntrigues).GetMethod("AvantFermeture", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null); }
    public static void Main()
    {
        int fermetures = 0, erreurs = 0;
        using (var p = new PontFermetureIntrigues(() => fermetures++, _ => erreurs++))
        {
            Appel(); V(fermetures == 1 && erreurs == 0, "appel de fermeture");
            bool refuse = false; try { new PontFermetureIntrigues(() => {}, _ => {}); } catch (InvalidOperationException) { refuse = true; }
            V(refuse, "pont unique");
        }
        Appel(); V(fermetures == 1, "pont libéré");
        using (var p = new PontFermetureIntrigues(() => { throw new Exception("test"); }, _ => erreurs++)) { Appel(); }
        V(erreurs == 1, "exception isolée");
        Console.WriteLine("Tests simulés du pont de fermeture réussis.");
    }
}
