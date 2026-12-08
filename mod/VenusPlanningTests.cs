using System;
using System.Collections.Generic;
using VenusMod;
public enum OccupationTest { Repos = 0, Travail = 1, Autre = 2 }
public class EmployePlanningTest
{
    public OccupationTest morningOccupation;
    public float energy = 40;
    public bool busy;
    public float GetEnergy() { return energy; }
    public bool IsBusy() { return busy; }
}
public class RecrutementPlanningTest { public static List<EmployePlanningTest> recruitedGirlsList = new List<EmployePlanningTest>(); }
public class BornesPlanningTest { public int MAX_WORKING_GIRLS = 2, MIN_ENERGY = 0; }
public class GlobalPlanningTest { public static BornesPlanningTest gnv = new BornesPlanningTest(); }
public static class VenusPlanningTests
{
    static void V(bool ok, string m) { if (!ok) throw new Exception(m); }
    public static void Main()
    {
        var p = new PlanningDilemmesJeu(typeof(EmployePlanningTest), typeof(RecrutementPlanningTest), typeof(GlobalPlanningTest));
        var a = new EmployePlanningTest(); var b = new EmployePlanningTest { morningOccupation = OccupationTest.Travail };
        RecrutementPlanningTest.recruitedGirlsList.Add(a); RecrutementPlanningTest.recruitedGirlsList.Add(b);
        V(p.Affecter(a, true) == ResultatPlanning.Effectue && a.morningOccupation == OccupationTest.Travail, "travail natif");
        V(p.Affecter(a, false) == ResultatPlanning.Effectue && a.morningOccupation == OccupationTest.Repos, "repos natif");
        a.energy = 0; V(p.Affecter(a, true) == ResultatPlanning.Refuse, "fatigue"); a.energy = 40;
        a.busy = true; V(p.Affecter(a, true) == ResultatPlanning.Refuse, "occupée"); a.busy = false;
        GlobalPlanningTest.gnv.MAX_WORKING_GIRLS = 1; V(p.Affecter(a, true) == ResultatPlanning.Refuse, "capacité"); GlobalPlanningTest.gnv.MAX_WORKING_GIRLS = 2;
        a.morningOccupation = OccupationTest.Autre; V(p.Affecter(a, false) == ResultatPlanning.Refuse, "ne remplace pas un autre emploi");
        a.morningOccupation = OccupationTest.Repos; RecrutementPlanningTest.recruitedGirlsList.Add(a); V(p.Affecter(a, true) == ResultatPlanning.Refuse, "identité dupliquée");
        RecrutementPlanningTest.recruitedGirlsList.RemoveAt(2); V(p.Affecter(new EmployePlanningTest(), true) == ResultatPlanning.Refuse, "personne non recrutée");
        V(p.Affecter(b, true) == ResultatPlanning.Effectue, "idempotence");
        Console.WriteLine("Tests simulés du planning natif réussis.");
    }
}
