using System;
using System.Collections.Generic;
using System.Reflection;
using VenusMod;
public static class StaffDisplayData
{
    public static List<GirlClass> staffList = new List<GirlClass>();
    public static int currentStaffGirlIndex;
}
public class StaffDisplayBehaviors { public void OnFireGirlButtonPress() { } }
public static class VenusPontDocumentsTests
{
    static void V(bool ok, string m) { if (!ok) throw new Exception(m); }
    static bool Prefix() { return (bool)typeof(PontDocuments).GetMethod("AvantDepart", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null); }
    public static void Main()
    {
        var fille = new GirlClass(); var autre = new GirlClass(); StaffDisplayData.staffList.Add(fille); StaffDisplayData.staffList.Add(autre);
        using (var p = new PontDocuments(x => Object.ReferenceEquals(x, fille), s => { throw new Exception(); }))
        {
            StaffDisplayData.currentStaffGirlIndex = 0; V(!Prefix(), "départ ciblé bloqué même si le journal échoue");
            StaffDisplayData.currentStaffGirlIndex = 1; V(Prefix(), "autre personne non bloquée");
            StaffDisplayData.currentStaffGirlIndex = 9; V(Prefix(), "index invalide ne bloque pas");
        }
        V(Prefix(), "pont arrêté");
        using (var p = new PontDocuments(x => { throw new Exception(); }, s => { })) { StaffDisplayData.currentStaffGirlIndex = 0; V(Prefix(), "erreur de contrôle laisse le jeu fonctionner"); }
        Console.WriteLine("Tests simulés du pont documents réussis.");
    }
}
