using System;
using System.Collections.Generic;
using VenusMod;
public sealed class FausseAideUI : IDepenseAide
{
    public int Appels;
    public bool DisponibleAide { get { return true; } }
    public bool VerserAide(object personne) { Appels++; return true; }
    public bool PreleverDette(object personne) { Appels++; return true; }
}
public class FausseReputation : IReputationIntrigue
{
    public int Appels;
    public bool Disponible { get { return true; } }
    public ResultatReputation Perdre() { Appels++; return ResultatReputation.Effectue; }
}
public class FauxPlanning : IPlanningDilemmes
{
    public int Appels;
    public ResultatPlanning Resultat = ResultatPlanning.Effectue;
    public ResultatPlanning Affecter(object personne, bool travail) { Appels++; return Resultat; }
}
public static class VenusDilemmesUITests
{
    static void V(bool ok, string m) { if (!ok) throw new Exception(m); }
    public static void Main()
    {
        var p = new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true, DateDebutGrossesse = 1, NumeroGrossesse = 1 };
        var e = new EtatPartie { Actif = true }; e.Personnages.Add(p);
        var profils = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 24, Source = new object() } };
        var ui = new DilemmesUI(); var economie = new FausseAideUI(); ui.ConfigurerEconomie(economie); var planning = new FauxPlanning(); ui.ConfigurerPlanning(planning); var reputation = new FausseReputation(); ui.ConfigurerReputation(reputation); var panneau = new UnityEngine.GUIStyle();
        var d = DilemmesGrossesse.PreparerMatin(e, profils, 2);
        V(d != null && d.Sujet == SujetDilemme.Repos && DilemmesGrossesse.PreparerMatin(e, profils, 2) == null, "priorité et pas de doublon");
        V(ui.Ouvrir(e, profils, 2, d), "scène repos"); UnityEngine.GUI.Clic = "Plus tard";
        V(ui.Dessiner(e, profils, 2, true, panneau) && d.Phase == PhaseDilemme.Initial, "report sans choix");
        V(ui.Ouvrir(e, profils, 2, d), "réouverture repos"); UnityEngine.GUI.Clic = "Faire pression";
        V(ui.Dessiner(e, profils, 2, true, panneau) && d.PremierChoix == ChoixDilemme.PressionTravail && p.BienEtre == 45, "pression enregistrée");
        d = DilemmesGrossesse.PreparerMatin(e, profils, 3);
        V(d.Sujet == SujetDilemme.Aide && ui.Ouvrir(e, profils, 3, d), "aide suivante");
        UnityEngine.GUI.Clic = "Proposer une aide"; V(!ui.Dessiner(e, profils, 3, true, panneau) && economie.Appels == 0, "pas de versement au premier clic");
        UnityEngine.GUI.Clic = "Annuler"; V(!ui.Dessiner(e, profils, 3, true, panneau) && economie.Appels == 0, "annulation");
        UnityEngine.GUI.Clic = "Proposer une aide"; ui.Dessiner(e, profils, 3, true, panneau);
        UnityEngine.GUI.Clic = "Confirmer le versement"; V(ui.Dessiner(e, profils, 3, true, panneau) && economie.Appels == 1 && d.Phase == PhaseDilemme.Suite, "versement confirmé");
        V(DilemmesGrossesse.PreparerMatin(e, profils, 4) == null && DilemmesGrossesse.Prochain(e, profils, 4) == d && ui.Ouvrir(e, profils, 4, d), "suite prioritaire");
        UnityEngine.GUI.Clic = "Exiger une faveur"; V(ui.Dessiner(e, profils, 4, true, panneau) && d.ChoixFinal == ChoixDilemme.ExigerFaveur, "chantage retenu");
        d = DilemmesGrossesse.PreparerMatin(e, profils, 5); V(d.Sujet == SujetDilemme.Promesse && ui.Ouvrir(e, profils, 5, d), "promesse");
        UnityEngine.GUI.Clic = "Promettre"; V(ui.Dessiner(e, profils, 5, true, panneau), "promesse enregistrée");
        V(ui.Ouvrir(e, profils, 6, d), "suite de promesse"); UnityEngine.GUI.Clic = "Revenir sur";
        V(ui.Dessiner(e, profils, 6, true, panneau) && d.ChoixFinal == ChoixDilemme.RomprePromesse, "promesse rompue");
        var choix = EtatPartie.PreferenceNaissance("a") == ChoixNaissance.Creche ? ChoixNaissance.Placement : ChoixNaissance.Creche;
        V(e.EnregistrerNaissance(p, 11, choix, 1), "naissance pour l'essai");
        d = DilemmesGrossesse.PreparerMatin(e, profils, 11); V(d.Sujet == SujetDilemme.Naissance && ui.Ouvrir(e, profils, 11, d), "préférence ignorée");
        UnityEngine.GUI.Clic = "Écouter"; V(ui.Dessiner(e, profils, 11, true, panneau), "discussion sur la naissance");
        d = DilemmesGrossesse.PreparerMatin(e, profils, 12); V(d.Sujet == SujetDilemme.Lait && ui.Ouvrir(e, profils, 12, d), "discussion sur le lait");
        UnityEngine.GUI.Clic = "Faire pression"; V(ui.Dessiner(e, profils, 12, true, panneau) && p.LaitCollecte == 1, "lait dans le stock du mod");
        V(!ui.Ouvrir(new EtatPartie { Actif = true }, profils, 12, d), "isolation de session");
        var sombreEtat = new EtatPartie { Actif = true }; var sa = new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true, TemperamentModCode = 2 }; var sb = new PersonnageEtat { Identifiant = "b", Age = 25, MajoriteConfirmee = true }; sombreEtat.Personnages.Add(sa); sombreEtat.Personnages.Add(sb);
        profils.Add(new ProfilJeu { Dossier = "b", Age = 25, Source = new object() });
        var sombre = DilemmesGrossesse.ProposerSombre(sombreEtat, profils, 20, "a", "b", SujetDilemme.Diviser);
        V(ui.Ouvrir(sombreEtat, profils, 20, sombre), "scène sombre"); UnityEngine.GUI.Clic = "Offrir 200";
        V(!ui.Dessiner(sombreEtat, profils, 20, true, panneau) && economie.Appels == 1, "faveur à confirmer");
        UnityEngine.GUI.Clic = "Confirmer la proposition";
        V(ui.Dessiner(sombreEtat, profils, 20, true, panneau) && sombre.Phase == PhaseDilemme.Suite && sombre.FaveurVersee == 200 && economie.Appels == 2, "division jouable");
        V(ui.Ouvrir(sombreEtat, profils, 21, sombre), "confrontation ouverte"); UnityEngine.GUI.Clic = "Reconnaître et promettre";
        V(ui.Dessiner(sombreEtat, profils, 21, true, panneau) && sombre.ChoixFinal == ChoixDilemme.Reparer && sb.SouvenirsDialogues.Count == 1, "réparation et transmission");
        var silenceEtat = new EtatPartie { Actif = true }; silenceEtat.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        var silence = DilemmesGrossesse.ProposerSombre(silenceEtat, profils, 22, "a", null, SujetDilemme.Silence);
        V(ui.Ouvrir(silenceEtat, profils, 22, silence), "scène silence");
        UnityEngine.GUI.Clic = "Payer pour demander"; V(!ui.Dessiner(silenceEtat, profils, 22, true, panneau) && economie.Appels == 2, "paiement attend confirmation");
        UnityEngine.GUI.Clic = "Annuler"; V(!ui.Dessiner(silenceEtat, profils, 22, true, panneau) && economie.Appels == 2, "paiement annulé");
        UnityEngine.GUI.Clic = "Payer pour demander"; ui.Dessiner(silenceEtat, profils, 22, true, panneau);
        UnityEngine.GUI.Clic = "Confirmer le versement"; V(ui.Dessiner(silenceEtat, profils, 22, true, panneau) && economie.Appels == 3 && silence.PaiementSilence == 200, "paiement confirmé");
        var detteEtat = new EtatPartie { Actif = true }; detteEtat.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        var dette = DilemmesGrossesse.ProposerSombre(detteEtat, profils, 23, "a", null, SujetDilemme.Dette);
        V(ui.Ouvrir(detteEtat, profils, 23, dette), "scène dette"); UnityEngine.GUI.Clic = "Prélever 200";
        V(!ui.Dessiner(detteEtat, profils, 23, true, panneau) && economie.Appels == 3, "prélèvement attend confirmation");
        UnityEngine.GUI.Clic = "Confirmer le prélèvement"; V(ui.Dessiner(detteEtat, profils, 23, true, panneau) && economie.Appels == 4 && dette.DettePrelevee == 200, "prélèvement confirmé");
        V(ui.Ouvrir(detteEtat, profils, 24, dette), "suite de dette"); UnityEngine.GUI.Clic = "Rembourser les frais";
        V(!ui.Dessiner(detteEtat, profils, 24, true, panneau) && economie.Appels == 4, "remboursement attend confirmation");
        UnityEngine.GUI.Clic = "Confirmer le versement"; V(ui.Dessiner(detteEtat, profils, 24, true, panneau) && economie.Appels == 5 && dette.DettePrelevee == 0, "remboursement confirmé");
        var conditionEtat = new EtatPartie { Actif = true }; conditionEtat.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        var condition = DilemmesGrossesse.ProposerSombre(conditionEtat, profils, 25, "a", null, SujetDilemme.AideConditionnelle);
        V(ui.Ouvrir(conditionEtat, profils, 25, condition), "aide conditionnelle"); UnityEngine.GUI.Clic = "Suspendre l’aide";
        V(ui.Dessiner(conditionEtat, profils, 25, true, panneau) && condition.AideConditionnellePromise == 200, "aide suspendue et promesse conservée");
        V(ui.Ouvrir(conditionEtat, profils, 26, condition), "suite de l’aide"); UnityEngine.GUI.Clic = "Verser l’aide promise";
        V(!ui.Dessiner(conditionEtat, profils, 26, true, panneau) && economie.Appels == 5, "versement attend confirmation");
        UnityEngine.GUI.Clic = "Confirmer le versement";
        V(ui.Dessiner(conditionEtat, profils, 26, true, panneau) && economie.Appels == 6 && condition.AideVersee == 200 && condition.AideConditionnellePromise == 0, "aide effectivement versée");
        var rapportEtat = new EtatPartie { Actif = true }; rapportEtat.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true }); rapportEtat.Personnages.Add(new PersonnageEtat { Identifiant = "b", Age = 25, MajoriteConfirmee = true });
        var rapport = DilemmesGrossesse.ProposerSombre(rapportEtat, profils, 27, "a", "b", SujetDilemme.Rapport);
        V(ui.Ouvrir(rapportEtat, profils, 27, rapport), "rapport"); UnityEngine.GUI.Clic = "Accuser l’employée";
        V(ui.Dessiner(rapportEtat, profils, 27, true, panneau) && rapport.DocumentFalsifie && rapport.ResponsableInscrit == "a", "rapport falsifié en mémoire");
        V(ui.Ouvrir(rapportEtat, profils, 28, rapport), "confrontation du rapport"); UnityEngine.GUI.Clic = "Refuser de reconnaître";
        V(ui.Dessiner(rapportEtat, profils, 28, true, panneau) && reputation.Appels == 1 && rapport.DocumentFalsifie, "réputation du club et faux rapport maintenu");
        var planEtat = new EtatPartie { Actif = true }; planEtat.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        var planD = DilemmesGrossesse.ProposerSombre(planEtat, profils, 29, "a", null, SujetDilemme.Dossier); V(ui.Ouvrir(planEtat, profils, 29, planD), "dossier planning");
        planning.Resultat = ResultatPlanning.Refuse; UnityEngine.GUI.Clic = "Maintenir le dossier";
        V(!ui.Dessiner(planEtat, profils, 29, true, panneau) && !planD.DocumentFalsifie && planD.Phase == PhaseDilemme.Initial, "refus du planning ne falsifie pas le dossier");
        planning.Resultat = ResultatPlanning.Effectue; UnityEngine.GUI.Clic = "Maintenir le dossier";
        V(ui.Dessiner(planEtat, profils, 29, true, panneau) && planD.DocumentFalsifie, "planning et dossier modifiés ensemble");
        Console.WriteLine("Tests simulés des scènes de dilemmes réussis.");
    }
}
