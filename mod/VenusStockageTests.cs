using System;
using System.IO;
using VenusMod;

public static class VenusStockageTests
{
    private static void Verifier(bool ok, string message)
    {
        if (!ok) throw new Exception("ECHEC : " + message);
    }
    public static void Main()
    {
        string baseDir = Path.Combine(Path.GetTempPath(), "venus-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(baseDir);
        try
        {
            string original = Path.Combine(baseDir, "save.sav_1");
            File.WriteAllText(original, "partie originale");
            var depot = new Stockage(Path.Combine(baseDir, "mod"));
            Verifier(depot.Charger("save.sav_1", original) == null, "slot absent");
            var etat = new EtatPartie { Actif = true, DernierJour = 4 };
            depot.Enregistrer("save.sav_1", original, etat);
            Verifier(File.ReadAllText(original) == "partie originale", "sauvegarde du jeu intacte");
            Verifier(depot.Charger("save.sav_1", original).DernierJour == 4, "restauration");
            Verifier(File.ReadAllText(Directory.GetFiles(Path.Combine(baseDir, "mod"), "*.json")[0]).Contains("\"Etat\""), "état réellement sérialisé");
            etat.DernierJour = 5;
            depot.Enregistrer("save.sav_1", original, etat);
            Verifier(depot.Charger("save.sav_1", original).DernierJour == 5, "remplacement annexe");
            Verifier(depot.Charger("autre", original) == null, "isolation entre slots");
            File.WriteAllText(original, "nouvelle partie");
            bool refuse = false;
            try { depot.Charger("save.sav_1", original); }
            catch (InvalidDataException) { refuse = true; }
            Verifier(refuse, "sauvegarde remplacee detectee");
            bool nomRefuse = false;
            try { depot.Charger("../autre", original); }
            catch (ArgumentException) { nomRefuse = true; }
            Verifier(nomRefuse, "traversee de chemin refusee");
            Console.WriteLine("Tous les tests de stockage sont passes.");
        }
        finally { Directory.Delete(baseDir, true); }
    }
}
