using System;
using System.Collections.Generic;
using VenusMod;

public sealed class FaussePersonne
{
    public string name, folderName;
    public int age;
    public float energy;
    public object portrait;
}
public static class FauxClub { public static int day = 7; }
public static class FauxJeu { public static List<FaussePersonne> recruitedGirlsList = new List<FaussePersonne>(); }
public static class VenusLectureJeuTests
{
    private static void Verifier(bool ok, string message) { if (!ok) throw new Exception(message); }
    private static void profilTestIdentite(ProfilJeu profil, PersonnageEtat suivi)
    {
        suivi.Identifiant = "autre";
        Verifier(DialogueGrossesse.Message(profil, suivi, 3) == null, "identité différente refusée");
        suivi.Identifiant = "a";
        profil.Energie = float.NaN;
        Verifier(DialogueGrossesse.Message(profil, suivi, 3).Contains("ne sais pas"), "énergie non finie non interprétée");
    }
    public static void Main()
    {
        var lecture = new LectureJeu(typeof(FauxClub), typeof(FauxJeu));
        FauxJeu.recruitedGirlsList.Add(new FaussePersonne { name = "A", folderName = "a", age = 25, energy = 20, portrait = new object() });
        FauxJeu.recruitedGirlsList.Add(new FaussePersonne { name = "B", folderName = "b", age = 12 });
        FauxJeu.recruitedGirlsList.Add(new FaussePersonne { name = "C", folderName = "c", age = 22 });
        var autorises = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "a", "b" };
        Verifier(lecture.Jour() == 7, "jour");
        Verifier(lecture.AdultesConfirmes(null).Count == 0, "sans liste");
        var liste = lecture.AdultesConfirmes(autorises);
        Verifier(liste.Count == 1 && liste[0].Dossier == "a" && liste[0].Portrait != null && liste[0].Energie == 20, "filtrage, portrait et énergie");
        var suivi = new PersonnageEtat { Identifiant = "a", Age = 25, MajoriteConfirmee = true, DateDebutGrossesse = 1 };
        Verifier(DialogueGrossesse.Message(liste[0], suivi, 3).Contains("crevée"), "texte selon énergie basse");
        Verifier(DialogueGrossesse.Message(liste[0], suivi, 3).Contains("Je préférerais") && DialogueGrossesse.Message(liste[0], suivi, 3).Contains("décision finale"), "préférence et décision du joueur");
        suivi.ReglerTemperament(TemperamentMod.Reservee);
        Verifier(DialogueGrossesse.Message(liste[0], suivi, 3).Contains("J'hésite"), "ton réservé");
        suivi.ReglerTemperament(TemperamentMod.Directe);
        Verifier(DialogueGrossesse.Message(liste[0], suivi, 3).Contains("franchement"), "ton direct");
        suivi.ReglerTemperament(TemperamentMod.Optimiste);
        suivi.BienEtreInitialise = true; suivi.BienEtreMod = 20;
        Verifier(DialogueGrossesse.Message(liste[0], suivi, 3).Contains("bonne suite") && DialogueGrossesse.Message(liste[0], suivi, 3).Contains("réconfort"), "ton optimiste et condition mod basse");
        suivi.BienEtreMod = 80;
        Verifier(DialogueGrossesse.Message(liste[0], suivi, 3).Contains("soutenue"), "réaction à un soutien élevé");
        bool invalide = false;
        try { suivi.ReglerTemperament((TemperamentMod)9); } catch (ArgumentOutOfRangeException) { invalide = true; }
        Verifier(invalide && suivi.Temperament == TemperamentMod.Optimiste, "tempérament invalide refusé sans changement");
        liste[0].Energie = 80;
        Verifier(DialogueGrossesse.Message(liste[0], suivi, 3).Contains("tiens le coup"), "texte selon énergie élevée");
        liste[0].Energie = null;
        Verifier(DialogueGrossesse.Message(liste[0], suivi, 3).Contains("ne sais pas"), "énergie absente non interprétée");
        profilTestIdentite(liste[0], suivi);
        Verifier(DialogueGrossesse.PeutDiscuter(liste[0], suivi, 3), "discussion pendant grossesse");
        suivi.DateDebutGrossesse = -1; suivi.DernierAccouchement = 3;
        Verifier(DialogueGrossesse.PeutDiscuter(liste[0], suivi, 3) && DialogueGrossesse.PeutDiscuter(liste[0], suivi, 7) && !DialogueGrossesse.PeutDiscuter(liste[0], suivi, 8), "discussion postnatale limitée à la lactation");
        Verifier(!DialogueGrossesse.PeutDiscuter(liste[0], suivi, 2), "discussion refusée avant naissance");
        suivi.DateDebutGrossesse = 1; suivi.DernierAccouchement = -1;
        suivi.GrossesseTest = true;
        Verifier(DialogueGrossesse.Message(liste[0], suivi, 3) == null && !DialogueGrossesse.PeutDiscuter(liste[0], suivi, 3), "pas de conversation réelle pour une démo");
        Verifier(LectureJeu.EnergieDe(new object()) == null && LectureJeu.EnergieDe(new FaussePersonne { energy = float.NaN }) == null && LectureJeu.EnergieDe(new FaussePersonne { energy = 101 }) == null, "énergie absente ou invalide");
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
