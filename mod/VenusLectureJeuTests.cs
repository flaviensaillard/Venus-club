using System;
using System.Collections.Generic;
using VenusMod;

public sealed class FaussePersonne
{
    public string name, folderName;
    public int age;
    public object portrait;
}
public static class FauxClub { public static int day = 7; }
public static class FauxJeu { public static List<FaussePersonne> recruitedGirlsList = new List<FaussePersonne>(); }
public static class VenusLectureJeuTests
{
    private static void Verifier(bool ok, string message) { if (!ok) throw new Exception(message); }
    public static void Main()
    {
        var lecture = new LectureJeu(typeof(FauxClub), typeof(FauxJeu));
        FauxJeu.recruitedGirlsList.Add(new FaussePersonne { name = "A", folderName = "a", age = 25, portrait = new object() });
        FauxJeu.recruitedGirlsList.Add(new FaussePersonne { name = "B", folderName = "b", age = 12 });
        FauxJeu.recruitedGirlsList.Add(new FaussePersonne { name = "C", folderName = "c", age = 22 });
        var autorises = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "a", "b" };
        Verifier(lecture.Jour() == 7, "jour");
        Verifier(lecture.AdultesConfirmes(null).Count == 0, "sans liste");
        var liste = lecture.AdultesConfirmes(autorises);
        Verifier(liste.Count == 1 && liste[0].Dossier == "a" && liste[0].Portrait != null, "filtrage et portrait");
        FauxJeu.recruitedGirlsList.Add(new FaussePersonne { name = "Doublon", folderName = "a", age = 12 });
        Verifier(lecture.AdultesConfirmes(autorises).Count == 0, "doublon exclu");
        var confirmes = PacksConfirmes.Creer();
        Verifier(confirmes.Count == 29 && confirmes.Contains("lily rader") && confirmes.Contains("Piper Perri"), "liste des packs confirmés");
        FauxJeu.recruitedGirlsList.Clear();
        FauxJeu.recruitedGirlsList.Add(new FaussePersonne { folderName = "Piper Perri", age = 18 });
        FauxJeu.recruitedGirlsList.Add(new FaussePersonne { folderName = "Alaina Dawson", age = 17 });
        FauxJeu.recruitedGirlsList.Add(new FaussePersonne { folderName = "Pack inconnu", age = 25 });
        liste = lecture.AdultesConfirmes(confirmes);
        Verifier(liste.Count == 1 && liste[0].Dossier == "Piper Perri", "pack confirmé majeur uniquement");
        bool erreur = false;
        try { new LectureJeu(typeof(string), typeof(FauxJeu)); } catch (InvalidOperationException) { erreur = true; }
        Verifier(erreur, "version inconnue");
        Console.WriteLine("Tous les tests de lecture sont passes.");
    }
}
