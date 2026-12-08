using System;
using System.Collections.Generic;
using System.Reflection;
using VenusMod;

public enum HelpType { CIGARETTE, DRINK, DRUG, CONDOM }
public enum SpecialiteTest { DANCING, SEX }
public sealed class Booth { public object client, girl; public SpecialiteTest currentSexAct; }
public sealed class BoothGameClientEnd
{
    public Booth booth;
    public bool isFinishing;
    public void StartClientTimer() { }
    public void OnEndInsideButtonPress() { }
    public void Update() { }
}
public sealed class BoothGameClientHelp
{
    public Booth booth;
    public void CorrectHelp(HelpType type) { }
}

public static class VenusEvenementsJeuTests
{
    private static void V(bool ok, string message) { if (!ok) throw new Exception(message); }
    private static void Appeler(string nom, params object[] args)
    {
        typeof(EvenementsJeu).GetMethod(nom, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
    }
    public static void Main()
    {
        var resultats = new List<Protection>();
        using (var controle = new EvenementsJeu((personne, protection) => resultats.Add(protection), message => { throw new Exception(message); }))
        {
            var fin = new BoothGameClientEnd { booth = new Booth { client = new object(), girl = new object(), currentSexAct = SpecialiteTest.SEX } };
            var aide = new BoothGameClientHelp { booth = fin.booth };
            Appeler("Debut", fin);
            Appeler("AideCorrecte", aide, new object[] { HelpType.CONDOM });
            fin.isFinishing = true; Appeler("ChoixFin", fin); Appeler("FinMiseAJour", fin);
            V(resultats.Count == 0, "pas d'événement avant la fin");
            fin.isFinishing = false; fin.booth.client = null; Appeler("FinMiseAJour", fin);
            V(resultats.Count == 1 && resultats[0] == Protection.Utilisee, "protection transmise");
            Appeler("FinMiseAJour", fin); V(resultats.Count == 1, "pas de doublon");
            fin.booth.client = new object(); Appeler("Debut", fin);
            fin.isFinishing = true; Appeler("ChoixFin", fin); fin.isFinishing = false; fin.booth.client = null; Appeler("FinMiseAJour", fin);
            V(resultats.Count == 2 && resultats[1] == Protection.Absente, "absence de fourniture");
            fin.booth.client = new object(); fin.booth.currentSexAct = SpecialiteTest.DANCING; Appeler("Debut", fin);
            fin.isFinishing = true; Appeler("ChoixFin", fin); fin.isFinishing = false; fin.booth.client = null; Appeler("FinMiseAJour", fin);
            V(resultats.Count == 2, "activité non compatible");
            fin.booth.client = new object(); fin.booth.currentSexAct = SpecialiteTest.SEX;
            fin.isFinishing = true; Appeler("ChoixFin", fin); fin.isFinishing = false; fin.booth.client = null; Appeler("FinMiseAJour", fin);
            V(resultats.Count == 2, "début non observé");
            fin.booth.client = new object(); Appeler("Debut", fin); fin.isFinishing = true; Appeler("ChoixFin", fin);
            fin.isFinishing = false; fin.booth.client = new object(); Appeler("FinMiseAJour", fin);
            V(resultats.Count == 2, "client remplacé = annulation");
        }
        Console.WriteLine("Tests du pont d'interactions réussis.");
    }
}
