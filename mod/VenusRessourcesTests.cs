using System;
using VenusMod;
public class FaussesChaines
{
    public static string MAIN_DIALOG_BACKGROUNDS_DIRECTORY = "Dialog backgrounds/", DIALOG_BACKGROUNDS_NAME_OFFICE = "Office";
    public static string GIRLS_FOLDER = "Girls/", IMAGES_FOLDER = "images/", PORTRAIT_FILE_NO_EXTENSION = "portrait";
}
public class FauxPersonnageInterne { public bool external; }
public class VenusRessourcesTests
{
    static void V(bool ok, string message) { if (!ok) throw new Exception(message); }
    public static void Main()
    {
        V(RessourcesDialogues.CheminBureau(typeof(FaussesChaines)) == "Dialog backgrounds/Office", "bureau natif");
        var source = new FauxPersonnageInterne();
        var p = new ProfilJeu { Age = 20, Dossier = "Exemple", Source = source };
        V(RessourcesDialogues.CheminPortrait(p, typeof(FaussesChaines)) == "Girls/Exemple/images/portrait", "portrait interne");
        source.external = true; V(RessourcesDialogues.CheminPortrait(p, typeof(FaussesChaines)) == null, "pack externe utilise son sprite");
        source.external = false; p.Dossier = "../autre"; V(RessourcesDialogues.CheminPortrait(p, typeof(FaussesChaines)) == null, "chemin dangereux refusé");
        p.Dossier = "Exemple"; p.Age = 17; V(RessourcesDialogues.CheminPortrait(p, typeof(FaussesChaines)) == null, "mineure refusée");
        p.Age = 20; V(RessourcesDialogues.CheminPortrait(p, typeof(string)) == null, "constantes manquantes");
        Console.WriteLine("Tests des chemins de ressources réussis.");
    }
}
