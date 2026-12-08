using System;
using System.Collections.Generic;
using VenusMod;
public class FausseFille
{
    public float affection = 50;
    public bool erreur;
    public float GetAffection() { return affection; }
    public void AddToAffection(float delta) { affection = Math.Min(FauxGlobal.gnv.MAX_AFFECTION, Math.Max(FauxGlobal.gnv.MIN_AFFECTION, affection + delta)); if (erreur) throw new Exception("erreur après modification"); }
}
public class FauxNombres { public float MIN_AFFECTION = 0, MAX_AFFECTION = 100; }
public class FauxGlobal { public static FauxNombres gnv = new FauxNombres(); }
public static class VenusAffectionTests
{
    static void V(bool ok, string m) { if (!ok) throw new Exception(m); }
    public static void Main()
    {
        var a = new FausseFille(); var profil = new ProfilJeu { Dossier="a", Age=24, Source=a };
        var fille = new PersonnageEtat { Identifiant="a", Age=24, MajoriteConfirmee=true, DateDebutGrossesse=1 };
        var etat = new EtatPartie { Actif=true, Personnages = new List<PersonnageEtat> { fille } };
        var profils = new List<ProfilJeu> { profil };
        var pont = new PontAffection(typeof(FausseFille), typeof(FauxGlobal));
        V(pont.Appliquer(etat, profils, profil, fille, 1, 0)==ResultatAffection.Aucun && a.affection==50, "neutre");
        V(pont.Appliquer(etat, profils, profil, fille, 1, 1)==ResultatAffection.Applique && a.affection==51, "soutien");
        V(pont.Appliquer(etat, profils, profil, fille, 1, -1)==ResultatAffection.Aucun && a.affection==51, "un impact par jour");
        V(pont.Appliquer(etat, profils, profil, fille, 2, -1)==ResultatAffection.Applique && a.affection==50, "hostilité");
        profil.Age=17; V(pont.Appliquer(etat, profils, profil, fille, 3, 1)==ResultatAffection.Aucun, "mineure refusée"); profil.Age=24;
        profils.Add(new ProfilJeu { Dossier="a", Age=24, Source=new FausseFille() });
        V(pont.Appliquer(etat, profils, profil, fille, 3, 1)==ResultatAffection.Aucun, "identité ambiguë"); profils.RemoveAt(1);
        FauxGlobal.gnv.MAX_AFFECTION=50; V(pont.Appliquer(etat, profils, profil, fille, 3, 1)==ResultatAffection.Aucun, "borne maximale");
        FauxGlobal.gnv.MAX_AFFECTION=100; FauxGlobal.gnv.MIN_AFFECTION=Single.NaN; V(pont.Appliquer(etat, profils, profil, fille, 3, -1)==ResultatAffection.Aucun, "bornes invalides"); FauxGlobal.gnv.MIN_AFFECTION=0;
        fille.GrossesseTest=true; V(pont.Appliquer(etat, profils, profil, fille, 3, 1)==ResultatAffection.Aucun, "démo exclue"); fille.GrossesseTest=false;
        etat.Actif=false; V(pont.Appliquer(etat, profils, profil, fille, 3, 1)==ResultatAffection.Aucun, "suivi arrêté"); etat.Actif=true;
        a.affection=99.5f; V(pont.Appliquer(etat, profils, profil, fille, 3, 1)==ResultatAffection.Applique && a.affection==100f, "valeur limitée par la borne du jeu");
        a.affection=50; FauxGlobal.gnv=null; V(pont.Appliquer(etat, profils, profil, fille, 4, -1)==ResultatAffection.Aucun, "données globales absentes"); FauxGlobal.gnv=new FauxNombres();
        a.erreur=true; V(pont.Appliquer(etat, profils, profil, fille, 4, 1)==ResultatAffection.Incertain && a.affection==51, "mutation incertaine");
        V(pont.Appliquer(etat, profils, profil, fille, 4, 1)==ResultatAffection.Aucun, "pas de rejeu après échec partiel");
        a.erreur=false; fille.DateDebutGrossesse=-1;
        string client = Intrigues.AjouterClient(etat, 5, "client", "trait");
        string incident = Intrigues.Signaler(etat, profils, 5, client, "a", null, NaturePlainte.Menaces);
        V(pont.AppliquerIntrigue(etat, profils, profil, fille, 5, "inconnu", 1) == ResultatAffection.Aucun, "incident inconnu sans effet");
        V(pont.AppliquerIntrigue(etat, profils, profil, fille, 5, incident, -1) == ResultatAffection.Applique && a.affection == 50, "affection d'intrigue sans grossesse");
        V(pont.AppliquerIntrigue(etat, profils, profil, fille, 5, incident, 1) == ResultatAffection.Aucun, "même limite quotidienne entre effets");
        fille.InteractionsSurveillees = 1;
        var sombre = DilemmesGrossesse.ProposerSombre(etat, profils, 6, "a", null, SujetDilemme.Secret);
        V(sombre != null && pont.AppliquerDilemme(etat, profils, profil, fille, 6, sombre, -1) == ResultatAffection.Applique && a.affection == 49, "dilemme sombre sans grossesse modifie l'affection native");
        V(pont.AppliquerDilemme(etat, profils, profil, fille, 6, sombre, 1) == ResultatAffection.Aucun, "limite commune quotidienne");
        V(DilemmesGrossesse.Choisir(etat, profils, 7, sombre.Id, ChoixDilemme.Abuser) && pont.AppliquerDilemme(etat, profils, profil, fille, 7, sombre, -1) == ResultatAffection.Applique && a.affection == 48, "impact natif après choix");
        V(pont.AppliquerDilemme(etat, profils, profil, fille, 8, sombre, 1) == ResultatAffection.Applique && a.affection == 49, "impact natif en suite");
        var b = new FausseFille(); var pb = new ProfilJeu { Dossier="b", Age=25, Source=b }; var fb = new PersonnageEtat { Identifiant="b", Age=25, MajoriteConfirmee=true }; profils.Add(pb); etat.Personnages.Add(fb);
        fille.TemperamentModCode = 1;
        var division = DilemmesGrossesse.ProposerSombre(etat, profils, 9, "a", "b", SujetDilemme.Diviser);
        V(pont.AppliquerCollegueDilemme(etat, profils, pb, fb, 9, division, -1) == ResultatAffection.Aucun && b.affection == 50, "aucune connaissance avant la confrontation");
        V(TransactionAide.ConfirmerFaveur(etat, profils, 9, division, null) == ResultatAide.Effectue && division.FaveurRefusee && DilemmesGrossesse.Choisir(etat, profils, 10, division.Id, ChoixDilemme.Persister), "division et confrontation");
        V(pont.AppliquerCollegueDilemme(etat, profils, pb, fb, 10, division, -1) == ResultatAffection.Applique && b.affection == 49, "confrontation impacte la collègue native");
        V(pont.AppliquerCollegueDilemme(etat, profils, pb, fb, 10, division, -1) == ResultatAffection.Aucun, "impact collègue unique");
        V(OllamaDialogues.LireEvaluation("POSITIF") == 1 && OllamaDialogues.LireEvaluation("NEGATIF") == -1 && OllamaDialogues.LireEvaluation("NEUTRE") == 0 && OllamaDialogues.LireEvaluation("POSITIF +100") == 0 && OllamaDialogues.LireEvaluation(null)==0, "classement strict sans valeur arbitraire");
        Console.WriteLine("Tests simulés de l'affection réussis.");
    }
}
