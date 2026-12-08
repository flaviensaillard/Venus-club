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
public static class VenusDilemmesUITests
{
    static void V(bool ok, string m) { if (!ok) throw new Exception(m); }
    public static void Main()
    {
        var p = new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true, DateDebutGrossesse = 1, NumeroGrossesse = 1 };
        var e = new EtatPartie { Actif = true }; e.Personnages.Add(p);
        var profils = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 24, Source = new object() } };
        var ui = new DilemmesUI(); var economie = new FausseAideUI(); ui.ConfigurerEconomie(economie); var panneau = new UnityEngine.GUIStyle();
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
        var sombreEtat = new EtatPartie { Actif = true }; var sa = new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true }; var sb = new PersonnageEtat { Identifiant = "b", Age = 25, MajoriteConfirmee = true }; sombreEtat.Personnages.Add(sa); sombreEtat.Personnages.Add(sb);
        profils.Add(new ProfilJeu { Dossier = "b", Age = 25, Source = new object() });
        var sombre = DilemmesGrossesse.ProposerSombre(sombreEtat, profils, 20, "a", "b", SujetDilemme.Diviser);
        V(ui.Ouvrir(sombreEtat, profils, 20, sombre), "scène sombre"); UnityEngine.GUI.Clic = "Exiger une accusation";
        V(ui.Dessiner(sombreEtat, profils, 20, true, panneau) && sombre.Phase == PhaseDilemme.Suite, "division jouable");
        V(ui.Ouvrir(sombreEtat, profils, 21, sombre), "confrontation ouverte"); UnityEngine.GUI.Clic = "Reconnaître et promettre";
        V(ui.Dessiner(sombreEtat, profils, 21, true, panneau) && sombre.ChoixFinal == ChoixDilemme.Reparer && sb.SouvenirsDialogues.Count == 1, "réparation et transmission");
        var silenceEtat = new EtatPartie { Actif = true }; silenceEtat.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        var silence = DilemmesGrossesse.ProposerSombre(silenceEtat, profils, 22, "a", null, SujetDilemme.Silence);
        V(ui.Ouvrir(silenceEtat, profils, 22, silence), "scène silence");
        UnityEngine.GUI.Clic = "Payer pour demander"; V(!ui.Dessiner(silenceEtat, profils, 22, true, panneau) && economie.Appels == 1, "paiement attend confirmation");
        UnityEngine.GUI.Clic = "Annuler"; V(!ui.Dessiner(silenceEtat, profils, 22, true, panneau) && economie.Appels == 1, "paiement annulé");
        UnityEngine.GUI.Clic = "Payer pour demander"; ui.Dessiner(silenceEtat, profils, 22, true, panneau);
        UnityEngine.GUI.Clic = "Confirmer le versement"; V(ui.Dessiner(silenceEtat, profils, 22, true, panneau) && economie.Appels == 2 && silence.PaiementSilence == 200, "paiement confirmé");
        var detteEtat = new EtatPartie { Actif = true }; detteEtat.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        var dette = DilemmesGrossesse.ProposerSombre(detteEtat, profils, 23, "a", null, SujetDilemme.Dette);
        V(ui.Ouvrir(detteEtat, profils, 23, dette), "scène dette"); UnityEngine.GUI.Clic = "Prélever 200";
        V(!ui.Dessiner(detteEtat, profils, 23, true, panneau) && economie.Appels == 2, "prélèvement attend confirmation");
        UnityEngine.GUI.Clic = "Confirmer le prélèvement"; V(ui.Dessiner(detteEtat, profils, 23, true, panneau) && economie.Appels == 3 && dette.DettePrelevee == 200, "prélèvement confirmé");
        V(ui.Ouvrir(detteEtat, profils, 24, dette), "suite de dette"); UnityEngine.GUI.Clic = "Rembourser les frais";
        V(!ui.Dessiner(detteEtat, profils, 24, true, panneau) && economie.Appels == 3, "remboursement attend confirmation");
        UnityEngine.GUI.Clic = "Confirmer le versement"; V(ui.Dessiner(detteEtat, profils, 24, true, panneau) && economie.Appels == 4 && dette.DettePrelevee == 0, "remboursement confirmé");
        Console.WriteLine("Tests simulés des scènes de dilemmes réussis.");
    }
}
