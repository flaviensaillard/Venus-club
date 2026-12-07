using System;
using System.IO;
using VenusMod;

public static class VenusSessionTests
{
    private static void Verifier(bool condition, string message)
    {
        if (!condition) throw new Exception("ECHEC : " + message);
    }
    public static void Main()
    {
        string dir = Path.Combine(Path.GetTempPath(), "venus-session-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string f = Path.Combine(dir, "save.sav_1");
            File.WriteAllText(f, "etat-jeu-1");
            var s = new Session(new Stockage(Path.Combine(dir, "mod")));
            Verifier(s.Charger("save.sav_1", f) == EtatChargement.NouveauSansDonnees, "slot neuf");
            Verifier(!s.Etat.Actif && s.EstFichierCharge(f), "desactive par defaut");
            bool refuse = false;
            try { s.EnregistrerMemeSlot("save.sav_1", f, false); } catch (InvalidOperationException) { refuse = true; }
            Verifier(refuse, "sauvegarde non confirmee refusee");
            refuse = false;
            try { s.EnregistrerMemeSlot("save.sav_2", f, true); } catch (InvalidOperationException) { refuse = true; }
            Verifier(refuse, "autre emplacement refuse");
            s.Etat.Actif = true;
            s.Etat.DernierJour = 5;
            File.WriteAllText(f, "etat-jeu-2");
            Verifier(!s.EstFichierCharge(f), "modification externe detectee");
            s.EnregistrerMemeSlot("save.sav_1", f, true);
            Verifier(s.EstFichierCharge(f), "empreinte mise a jour");
            var charge = new Session(new Stockage(Path.Combine(dir, "mod")));
            Verifier(charge.Charger("save.sav_1", f) == EtatChargement.Charge && charge.Etat.DernierJour == 5, "rechargement");
            File.WriteAllText(f, "nouvelle-partie");
            refuse = false;
            try { charge.Charger("save.sav_1", f); } catch (InvalidDataException) { refuse = true; }
            Verifier(refuse && charge.Etat == null && charge.SlotActif == null, "echec ferme la session");
            Console.WriteLine("Tous les tests de session sont passes.");
        }
        finally { Directory.Delete(dir, true); }
    }
}
