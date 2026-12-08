// Simulation des signatures du jeu ; ne valide pas Harmony ni Unity réels.
using System;
using System.Collections.Generic;
using System.Reflection;
using VenusMod;
namespace UnityEngine
{
    public class Component
    {
        public Dictionary<Type, Component> composants = new Dictionary<Type, Component>();
        public Component GetComponent(Type t) { Component c; return composants.TryGetValue(t, out c) ? c : null; }
    }
}
namespace HarmonyLib
{
    public static class AccessTools
    {
        public static Type TypeByName(string n) { return Type.GetType(n); }
        public static MethodInfo Method(Type t, string n, Type[] a) { return t.GetMethod(n, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, a, null); }
    }
    public class HarmonyMethod : Attribute { public HarmonyMethod(Type t, string n) { } }
    public class Harmony { public Harmony(string n) { } public void Patch(MethodBase m, HarmonyMethod prefix = null, HarmonyMethod postfix = null) { } public void UnpatchSelf() { } }
}
public class GirlClass { }
public class BoothGamePortraitData : UnityEngine.Component { public GirlClass girl; }
public class BoothGameDragHandler : UnityEngine.Component { private void AssignGirlToBoothAndCheckForError(int n, GirlClass p) { } }
public static class VenusPontReposTests
{
    static void V(bool ok, string m) { if (!ok) throw new Exception(m); }
    static bool Prefix(object instance, object[] args) { return (bool)typeof(PontRepos).GetMethod("AvantAffectation", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { instance, args }); }
    public static void Main()
    {
        var fille = new GirlClass(); var autre = new GirlClass(); int alertes = 0;
        var drag = new BoothGameDragHandler();
        drag.composants[typeof(BoothGamePortraitData)] = new BoothGamePortraitData { girl = fille };
        using (var pont = new PontRepos(p => Object.ReferenceEquals(p, fille), () => alertes++, s => { }))
        {
            V(!Prefix(drag, new object[] { 0, fille }) && alertes == 1, "raccourci bloque la fille concernée");
            V(!Prefix(drag, new object[] { 0, null }) && alertes == 2, "glisser-déposer retrouve le personnage");
            V(Prefix(drag, new object[] { 0, autre }), "autre fille autorisée");
            V(Prefix(new BoothGameDragHandler(), new object[] { 0, null }), "composant absent laisse le jeu intact");
            V(Prefix(drag, new object[] { 0 }), "signature inattendue laisse le jeu intact");
        }
        using (var pont = new PontRepos(p => true, () => { throw new Exception("notification"); }, s => { throw new Exception("journal"); }))
            V(!Prefix(drag, new object[] { 0, fille }), "échec de notification conserve le blocage");
        using (var pont = new PontRepos(p => { throw new Exception("erreur simulée"); }, () => { }, s => { }))
            V(Prefix(drag, new object[] { 0, fille }), "échec du pont ne bloque pas le jeu");
        Console.WriteLine("Tests simulés du pont de repos réussis.");
    }
}
