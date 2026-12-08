using System;
using VenusMod;
public class EnergieFilleTest
{
    public float energy = 50;
    public bool erreur;
    public float GetEnergy() { return energy; }
    public void AddToEnergy(float delta) { energy = Math.Max(0, energy + delta); if (erreur) throw new Exception("après mutation"); }
}
public class BornesEnergieTest { public int MIN_ENERGY = 0, MAX_ENERGY = 100; }
public class GlobalEnergieTest { public static BornesEnergieTest gnv = new BornesEnergieTest(); }
public static class VenusEnergieIntrigueTests
{
    static void V(bool ok, string message) { if (!ok) throw new Exception(message); }
    public static void Main()
    {
        var p = new EnergieIntrigueJeu(typeof(EnergieFilleTest), typeof(GlobalEnergieTest)); var f = new EnergieFilleTest();
        V(p.Appliquer(f) == ResultatEnergie.Effectue && f.energy == 45, "énergie native diminuée");
        f.energy = 3; V(p.Appliquer(f) == ResultatEnergie.Effectue && f.energy == 0, "borne minimale");
        V(p.Appliquer(f) == ResultatEnergie.Effectue && f.energy == 0, "pas de dépassement");
        f.energy = Single.NaN; V(p.Appliquer(f) == ResultatEnergie.Refuse, "valeur non finie");
        f.energy = 30; f.erreur = true; V(p.Appliquer(f) == ResultatEnergie.Incertain && f.energy == 25, "erreur après mutation");
        V(p.Appliquer(new object()) == ResultatEnergie.Refuse, "identité incompatible");
        Console.WriteLine("Tests simulés de l'énergie d'intrigue réussis.");
    }
}
