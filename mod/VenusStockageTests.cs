// Harnais autonome : le veritable mod utilisera UnityEngine.JsonUtility.
// Cet adaptateur permet de tester les regles de stockage hors de Unity.
using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using VenusMod;

namespace UnityEngine
{
    public static class JsonUtility
    {
        public static string ToJson(object value, bool prettyPrint)
        {
            var serializer = new DataContractJsonSerializer(value.GetType());
            using (var stream = new MemoryStream())
            {
                serializer.WriteObject(stream, value);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }
        public static T FromJson<T>(string value)
        {
            var serializer = new DataContractJsonSerializer(typeof(T));
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(value)))
                return (T)serializer.ReadObject(stream);
        }
    }
}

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
