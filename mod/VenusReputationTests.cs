using System;
using VenusMod;
public class ClubReputationTest
{
    public static float valeur = 3;
    public static bool erreur;
    public static float GetReputation() { return valeur; }
    public static void AddToReputation(float delta) { valeur = Math.Max(0, valeur + delta); if (erreur) throw new Exception("mutation partielle"); }
}
public class LimitesReputationTest { public int REPUTATION_MIN; }
public class GlobalReputationTest { public static LimitesReputationTest gnv = new LimitesReputationTest(); }
public static class VenusReputationTests
{
    static void V(bool ok, string m) { if (!ok) throw new Exception(m); }
    public static void Main()
    {
        var p = new ReputationIntrigueJeu(typeof(ClubReputationTest), typeof(GlobalReputationTest));
        V(p.Perdre() == ResultatReputation.Effectue && ClubReputationTest.valeur == 2, "baisse de réputation native");
        ClubReputationTest.valeur = 0.5f; V(p.Perdre() == ResultatReputation.Effectue && ClubReputationTest.valeur == 0, "borne minimale");
        V(p.Perdre() == ResultatReputation.Effectue && ClubReputationTest.valeur == 0, "déjà à la borne");
        ClubReputationTest.valeur = 2; ClubReputationTest.erreur = true;
        V(p.Perdre() == ResultatReputation.Incertain && !p.Disponible && ClubReputationTest.valeur == 1, "échec après mutation");
        V(p.Perdre() == ResultatReputation.Refuse && ClubReputationTest.valeur == 1, "pas de réessai après échec");
        Console.WriteLine("Tests simulés de réputation réussis.");
    }
}
