using System;
using VenusMod;
public static class VenusSuiviInteractionsTests
{
    private static void V(bool ok, string s) { if (!ok) throw new Exception(s); }
    public static void Main()
    {
        var suivi = new SuiviInteractions(); var a = new object(); var b = new object();
        V(suivi.Terminer(a) == Protection.Inconnue, "début non observé");
        suivi.Debut(a); suivi.Debut(b); suivi.FournirProtection(a); suivi.Debut(a);
        V(suivi.Terminer(a) == Protection.Utilisee, "protection conservée au double début");
        V(suivi.Terminer(a) == Protection.Inconnue, "pas de double résultat");
        V(suivi.Terminer(b) == Protection.Absente, "aucune fourniture observée");
        suivi.Oublier(a); suivi.Debut(a); V(suivi.Terminer(a) == Protection.Absente, "nouvelle interaction distincte");
        suivi.Effacer(); V(suivi.Terminer(b) == Protection.Inconnue, "nettoyage");
        suivi.FournirProtection(b); V(suivi.Terminer(b) == Protection.Inconnue, "début requis");
        suivi.Debut(b); V(suivi.Terminer(b) == Protection.Utilisee, "protection avant début conservée");
        Console.WriteLine("Tests de suivi des interactions réussis.");
    }
}
