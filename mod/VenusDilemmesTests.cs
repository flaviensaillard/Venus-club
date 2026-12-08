using System;
using System.Collections.Generic;
using System.IO;
using VenusMod;
public static class EconomieAideFictive
{
    public static int money = 1000, moneyEarned, moneySpent, appels;
    public static bool erreur;
    public static void EarnMoney(int n) { money += n; moneyEarned += n; }
    public static void SpendMoney(int n) { appels++; money -= n; moneySpent += n; if (erreur) throw new InvalidOperationException("après mutation"); }
}
public static class VenusDilemmesTests
{
    static void V(bool ok, string message) { if (!ok) throw new Exception(message); }
    public static void Main()
    {
        object source = new object(); var profil = new ProfilJeu { Dossier = "a", Age = 24, Source = source };
        var profils = new List<ProfilJeu> { profil }; var p = new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true, DateDebutGrossesse = 1, NumeroGrossesse = 1 };
        var e = new EtatPartie { Actif = true }; e.Personnages.Add(p);
        profil.Age = 17; V(DilemmesGrossesse.Proposer(e, profils, 2, "a", SujetDilemme.Repos) == null, "mineure exclue"); profil.Age = 24;
        profils.Add(new ProfilJeu { Dossier = "A", Age = 24, Source = new object() });
        V(DilemmesGrossesse.Proposer(e, profils, 2, "a", SujetDilemme.Repos) == null, "doublon exclu"); profils.RemoveAt(1);
        var repos = DilemmesGrossesse.Proposer(e, profils, 2, "a", SujetDilemme.Repos);
        V(repos != null && DilemmesGrossesse.Proposer(e, profils, 2, "a", SujetDilemme.Repos) == null, "une scène par sujet et cycle");
        V(DilemmesGrossesse.Choisir(e, profils, 2, repos.Id, ChoixDilemme.Repos) && p.BienEtre == 55 && ReposApresNaissance.DoitBloquer(e, profils, source, 2) && !ReposApresNaissance.DoitBloquer(e, profils, source, 3), "repos accordé et bien-être");
        V(!DilemmesGrossesse.Choisir(e, profils, 2, repos.Id, ChoixDilemme.PressionTravail), "choix unique");
        p.NumeroGrossesse++; V(!ReposApresNaissance.DoitBloquer(e, profils, source, 2), "repos lié à la grossesse d'origine"); p.NumeroGrossesse--;
        var promesse = DilemmesGrossesse.Proposer(e, profils, 2, "a", SujetDilemme.Promesse);
        V(DilemmesGrossesse.Choisir(e, profils, 2, promesse.Id, ChoixDilemme.PromettreRepos) && !DilemmesGrossesse.Choisir(e, profils, 2, promesse.Id, ChoixDilemme.RomprePromesse), "promesse et délai");
        V(DilemmesGrossesse.Choisir(e, profils, 3, promesse.Id, ChoixDilemme.RomprePromesse) && p.BienEtre == 50 && !ReposApresNaissance.DoitBloquer(e, profils, source, 3), "promesse rompue et mémoire");
        V(p.SouvenirsDialogues.Exists(s => s.Texte.Contains("revenu sur sa promesse")), "souvenir de la rupture");
        var retard = new EtatPartie { Actif = true }; var r = new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true, DateDebutGrossesse = 1, NumeroGrossesse = 1 }; retard.Personnages.Add(r);
        var pr = DilemmesGrossesse.Proposer(retard, profils, 2, "a", SujetDilemme.Promesse);
        V(DilemmesGrossesse.Choisir(retard, profils, 2, pr.Id, ChoixDilemme.PromettreRepos) && !DilemmesGrossesse.Choisir(retard, profils, 4, pr.Id, ChoixDilemme.TenirPromesse), "promesse datée ne peut pas être honorée en retard");
        V(DilemmesGrossesse.Choisir(retard, profils, 4, pr.Id, ChoixDilemme.RomprePromesse), "promesse rompue reste enregistrable");
        var aide = DilemmesGrossesse.Proposer(e, profils, 3, "a", SujetDilemme.Aide); var economie = new BonusRevenusJeu(typeof(EconomieAideFictive));
        V(!DilemmesGrossesse.Choisir(e, profils, 3, aide.Id, ChoixDilemme.AideAccordee), "versement sans transaction interdit");
        EconomieAideFictive.money = 100; V(TransactionAide.Confirmer(e, profils, 3, aide, economie) == ResultatAide.Refuse && EconomieAideFictive.appels == 0, "solde insuffisant");
        EconomieAideFictive.money = 1000; V(TransactionAide.Confirmer(e, profils, 3, aide, economie) == ResultatAide.Effectue && EconomieAideFictive.money == 800 && EconomieAideFictive.moneySpent == 200 && aide.AideVersee == 200, "aide versée et enregistrée");
        V(TransactionAide.Confirmer(e, profils, 3, aide, economie) == ResultatAide.Refuse && EconomieAideFictive.appels == 1, "pas de double paiement");
        V(DilemmesGrossesse.Choisir(e, profils, 4, aide.Id, ChoixDilemme.ExigerFaveur) && p.BienEtre == 45, "chantage ultérieur mémorisé");
        var autre = new EtatPartie { Actif = true }; var autreFiche = new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true, DateDebutGrossesse = 1 }; autre.Personnages.Add(autreFiche);
        var aide2 = DilemmesGrossesse.Proposer(autre, profils, 3, "a", SujetDilemme.Aide); EconomieAideFictive.erreur = true;
        V(TransactionAide.Confirmer(autre, profils, 3, aide2, economie) == ResultatAide.Incertain && !economie.Disponible && aide2.Phase == PhaseDilemme.Initial, "échec après débit incertain"); EconomieAideFictive.erreur = false;
        ChoixNaissance prefere = EtatPartie.PreferenceNaissance("a"); ChoixNaissance oppose = prefere == ChoixNaissance.Creche ? ChoixNaissance.Placement : ChoixNaissance.Creche;
        V(e.EnregistrerNaissance(p, 11, oppose, 1), "naissance avec préférence ignorée"); int avant = p.BienEtre;
        var naissance = DilemmesGrossesse.Proposer(e, profils, 11, "a", SujetDilemme.Naissance);
        V(naissance != null && DilemmesGrossesse.Choisir(e, profils, 11, naissance.Id, ChoixDilemme.IgnorerNaissance) && p.BienEtre == avant, "décision déjà comptée une fois");
        var lait = DilemmesGrossesse.Proposer(e, profils, 11, "a", SujetDilemme.Lait);
        V(lait != null && DilemmesGrossesse.Choisir(e, profils, 11, lait.Id, ChoixDilemme.ExigerLait) && p.LaitCollecte == 1 && p.BienEtre == avant - 5, "pression et collecte du stock du mod");
        V(!DilemmesGrossesse.Choisir(e, profils, 11, lait.Id, ChoixDilemme.ExigerLait) && p.LaitCollecte == 1, "collecte non rejouée");
        string dir = Path.Combine(Path.GetTempPath(), "venus-dilemmes-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            string jeu = Path.Combine(dir, "save"); File.WriteAllText(jeu, "sauvegarde"); var stock = new Stockage(Path.Combine(dir, "mod")); stock.Enregistrer("save", jeu, e);
            var lu = stock.Charger("save", jeu); V(lu.Dilemmes.Count == 5 && lu.Dilemmes[2].AideVersee == 200 && lu.Personnages[0].LaitCollecte == 1, "état et décisions persistés");
            V(!DilemmesGrossesse.Choisir(lu, profils, 11, lait.Id, ChoixDilemme.ExigerLait), "aucun rejeu après chargement");
        }
        finally { Directory.Delete(dir, true); }
        Console.WriteLine("Tests simulés des dilemmes de grossesse réussis.");
    }
}
