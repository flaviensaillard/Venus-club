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
public sealed class FilleArgentFictive
{
    public int money;
    public bool erreur;
    public int GetMoney() { return money; }
    public void AddToMoney(int n) { money += n; if (erreur) throw new Exception("erreur après crédit"); }
    public void Spend(int n) { money = Math.Max(0, money - n); if (erreur) throw new Exception("erreur après débit"); }
}
public static class VenusDilemmesTests
{
    static void V(bool ok, string message) { if (!ok) throw new Exception(message); }
    public static void Main()
    {
        var source = new FilleArgentFictive(); var profil = new ProfilJeu { Dossier = "a", Age = 24, Source = source };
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
        EconomieAideFictive.money = 1000; V(TransactionAide.Confirmer(e, profils, 3, aide, economie) == ResultatAide.Effectue && EconomieAideFictive.money == 800 && EconomieAideFictive.moneySpent == 200 && source.money == 200 && aide.AideVersee == 200, "aide versée et enregistrée");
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
        TesterHistoiresSombres();
        Console.WriteLine("Tests simulés des dilemmes de grossesse et histoires sombres réussis.");
    }
    static void TesterHistoiresSombres()
    {
        for (int numero = 6; numero <= 17; numero++)
        {
            var a = new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true, TemperamentModCode = 2, InteractionsSurveillees = 1 };
            var b = new PersonnageEtat { Identifiant = "b", Age = 25, MajoriteConfirmee = true };
            var etat = new EtatPartie { Actif = true }; etat.Personnages.Add(a); etat.Personnages.Add(b);
            var profils = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 24, Source = new FilleArgentFictive() }, new ProfilJeu { Dossier = "b", Age = 25, Source = new FilleArgentFictive() } };
            var sujet = (SujetDilemme)numero;
            V(DilemmesGrossesse.Proposer(etat, profils, 2, "a", sujet) == null, "voie grossesse ne crée pas histoire sombre");
            if (sujet == SujetDilemme.Diviser || sujet == SujetDilemme.Complicite || sujet == SujetDilemme.Rapport)
                V(DilemmesGrossesse.ProposerSombre(etat, profils, 2, "a", "a", sujet) == null, "collègue distincte obligatoire");
            profils[0].Age = 17; V(DilemmesGrossesse.ProposerSombre(etat, profils, 2, "a", "b", sujet) == null, "mineure exclue"); profils[0].Age = 24;
            var d = DilemmesGrossesse.ProposerSombre(etat, profils, 2, "a", "b", sujet);
            V(d != null && DilemmesGrossesse.Disponible(etat, profils, 2, d) && !String.IsNullOrEmpty(HistoiresSombres.Texte(d)), "histoire disponible sans grossesse");
            V(DilemmesGrossesse.ProposerSombre(etat, profils, 2, "b", "a", sujet) == null, "une histoire par sujet et partie");
            if (sujet == SujetDilemme.Silence)
            {
                var economie = new BonusRevenusJeu(typeof(EconomieAideFictive)); EconomieAideFictive.money = 1000; EconomieAideFictive.moneySpent = 0; EconomieAideFictive.appels = 0;
                V(!DilemmesGrossesse.Choisir(etat, profils, 2, d.Id, ChoixDilemme.Abuser), "paiement sans confirmation interdit");
                EconomieAideFictive.money = 100; V(TransactionAide.ConfirmerSilence(etat, profils, 2, d, economie) == ResultatAide.Refuse && EconomieAideFictive.appels == 0, "solde insuffisant");
                EconomieAideFictive.money = 1000; V(TransactionAide.ConfirmerSilence(etat, profils, 2, d, economie) == ResultatAide.Effectue && EconomieAideFictive.money == 800 && ((FilleArgentFictive)profils[0].Source).money == 200 && d.PaiementSilence == 200, "débit réel confirmé");
                V(TransactionAide.ConfirmerSilence(etat, profils, 2, d, economie) == ResultatAide.Refuse && EconomieAideFictive.appels == 1, "paiement unique");
            }
            else if (sujet == SujetDilemme.Diviser || sujet == SujetDilemme.Complicite)
            {
                EconomieAideFictive.money = 1000; EconomieAideFictive.moneySpent = 0;
                V(!DilemmesGrossesse.Choisir(etat, profils, 2, d.Id, ChoixDilemme.Abuser), "marché sans confirmation interdit");
                V(TransactionAide.ConfirmerFaveur(etat, profils, 2, d, new BonusRevenusJeu(typeof(EconomieAideFictive))) == ResultatAide.Effectue && d.FaveurVersee == 200 && ((FilleArgentFictive)profils[0].Source).money == 200, "faveur acceptée transférée");
            }
            else if (sujet == SujetDilemme.Dette || sujet == SujetDilemme.Registres)
            {
                var detteEco = new BonusRevenusJeu(typeof(EconomieAideFictive)); var f = (FilleArgentFictive)profils[0].Source; f.money = 199; EconomieAideFictive.money = 1000; EconomieAideFictive.moneyEarned = 0;
                V(!DilemmesGrossesse.Choisir(etat, profils, 2, d.Id, ChoixDilemme.Abuser) && TransactionAide.ConfirmerDette(etat, profils, 2, d, detteEco, false) == ResultatAide.Refuse && f.money == 199, "frais sans solde ou confirmation refusés");
                f.money = 200; V(TransactionAide.ConfirmerDette(etat, profils, 2, d, detteEco, false) == ResultatAide.Effectue && f.money == 0 && EconomieAideFictive.money == 1200 && d.DettePrelevee == 200, "frais transférés réellement au club");
                V(TransactionAide.ConfirmerDette(etat, profils, 2, d, detteEco, false) == ResultatAide.Refuse, "frais uniques");
            }
            else V(DilemmesGrossesse.Choisir(etat, profils, 2, d.Id, ChoixDilemme.Abuser), "abus");
            V(a.BienEtre == 43 && d.Phase == PhaseDilemme.Suite, "abus mémorisé");
            if (sujet == SujetDilemme.Documents) V(a.PapiersRetenus && DilemmesGrossesse.DocumentsRetenus(etat, profils, 2, profils[0].Source) && !DilemmesGrossesse.DocumentsRetenus(etat, profils, 2, profils[1].Source), "blocage limité à la bonne personne");
            V(!DilemmesGrossesse.Choisir(etat, profils, 2, d.Id, ChoixDilemme.Reparer) && DilemmesGrossesse.Prochain(etat, profils, 3) == d, "suite différée");
            string dir = Path.Combine(Path.GetTempPath(), "venus-sombre-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
            try
            {
                string jeu = Path.Combine(dir, "save"); File.WriteAllText(jeu, "sauvegarde"); var stock = new Stockage(Path.Combine(dir, "mod")); stock.Enregistrer("save", jeu, etat);
                etat = stock.Charger("save", jeu); d = etat.Dilemmes[0]; a = etat.Personnages[0]; b = etat.Personnages[1];
                V((d.Sujet != SujetDilemme.Rapport && d.Sujet != SujetDilemme.Registres && d.Sujet != SujetDilemme.Dossier || d.DocumentFalsifie) && d.Phase == PhaseDilemme.Suite && a.SouvenirsDialogues.Count >= 1 && (d.Sujet != SujetDilemme.Silence || d.PaiementSilence == 200), "suite, paiement et souvenir persistés");
                if (d.Collegue != null)
                {
                    profils[1].Age = 17; V(!DilemmesGrossesse.Choisir(etat, profils, 3, d.Id, ChoixDilemme.Persister), "pas de transmission sans collègue admissible"); profils[1].Age = 25;
                }
                V(DilemmesGrossesse.Choisir(etat, profils, 3, d.Id, ChoixDilemme.Persister) && a.BienEtre == 38 && d.Phase == PhaseDilemme.Termine, "confrontation persistante");
                V(d.Collegue == null || (b.SouvenirsDialogues.Count == 1 && b.BienEtre == 46), "transmission explicite limitée à la collègue");
                V(!DilemmesGrossesse.Choisir(etat, profils, 3, d.Id, ChoixDilemme.Persister), "pas de rejeu");
                stock.Enregistrer("save", jeu, etat); var lu = stock.Charger("save", jeu);
                V(lu.Dilemmes[0].ChoixFinal == ChoixDilemme.Persister && lu.Personnages[0].BienEtre == 38, "conclusion persistée");
                if (sujet == SujetDilemme.Documents) V(lu.Personnages[0].PapiersRetenus && DilemmesGrossesse.RendreDocuments(lu, profils, 4, "a") && !DilemmesGrossesse.DocumentsRetenus(lu, profils, 4, profils[0].Source), "restitution après persistance");
            }
            finally { Directory.Delete(dir, true); }
            var autreEtat = new EtatPartie { Actif = true }; autreEtat.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true, InteractionsSurveillees = 1 }); autreEtat.Personnages.Add(new PersonnageEtat { Identifiant = "b", Age = 25, MajoriteConfirmee = true });
            var bon = DilemmesGrossesse.ProposerSombre(autreEtat, profils, 2, "a", "b", sujet);
            bool respect = sujet == SujetDilemme.AideConditionnelle ? TransactionAide.ConfirmerAideConditionnelle(autreEtat, profils, 2, bon, new BonusRevenusJeu(typeof(EconomieAideFictive))) == ResultatAide.Effectue : DilemmesGrossesse.Choisir(autreEtat, profils, 2, bon.Id, ChoixDilemme.Respecter);
            V(respect && bon.Phase == PhaseDilemme.Termine && autreEtat.Personnages[0].BienEtre == 53, "branche respectueuse");
            var reparationEtat = new EtatPartie { Actif = true }; reparationEtat.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true, TemperamentModCode = 2, InteractionsSurveillees = 1 }); reparationEtat.Personnages.Add(new PersonnageEtat { Identifiant = "b", Age = 25, MajoriteConfirmee = true });
            var rep = DilemmesGrossesse.ProposerSombre(reparationEtat, profils, 2, "a", "b", sujet);
            if (sujet == SujetDilemme.Dette || sujet == SujetDilemme.Registres) ((FilleArgentFictive)profils[0].Source).money = 200;
            var economieRep = new BonusRevenusJeu(typeof(EconomieAideFictive));
            bool abusRep = (sujet == SujetDilemme.Diviser || sujet == SujetDilemme.Complicite) ? TransactionAide.ConfirmerFaveur(reparationEtat, profils, 2, rep, economieRep) == ResultatAide.Effectue : sujet == SujetDilemme.Silence ? TransactionAide.ConfirmerSilence(reparationEtat, profils, 2, rep, economieRep) == ResultatAide.Effectue : (sujet == SujetDilemme.Dette || sujet == SujetDilemme.Registres) ? TransactionAide.ConfirmerDette(reparationEtat, profils, 2, rep, economieRep, false) == ResultatAide.Effectue : DilemmesGrossesse.Choisir(reparationEtat, profils, 2, rep.Id, ChoixDilemme.Abuser);
            bool repare = sujet == SujetDilemme.AideConditionnelle ? TransactionAide.ConfirmerAideConditionnelle(reparationEtat, profils, 3, rep, economieRep) == ResultatAide.Effectue && rep.AideConditionnellePromise == 0 && rep.AideVersee == 200 : (sujet == SujetDilemme.Dette || sujet == SujetDilemme.Registres) ? TransactionAide.ConfirmerDette(reparationEtat, profils, 3, rep, economieRep, true) == ResultatAide.Effectue && ((FilleArgentFictive)profils[0].Source).money == 200 && rep.DettePrelevee == 0 : DilemmesGrossesse.Choisir(reparationEtat, profils, 3, rep.Id, ChoixDilemme.Reparer);
            V(abusRep && repare && reparationEtat.Personnages[0].BienEtre == 46 && (sujet != SujetDilemme.Documents || !reparationEtat.Personnages[0].PapiersRetenus) && ((sujet != SujetDilemme.Rapport && sujet != SujetDilemme.Registres && sujet != SujetDilemme.Dossier) || !rep.DocumentFalsifie), "réparation partielle et correction des documents");
        }
        var incertain = new EtatPartie { Actif = true }; incertain.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        var pf = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 24, Source = new FilleArgentFictive() } };
        var si = DilemmesGrossesse.ProposerSombre(incertain, pf, 2, "a", null, SujetDilemme.Silence);
        var ec = new BonusRevenusJeu(typeof(EconomieAideFictive)); EconomieAideFictive.money = 1000; EconomieAideFictive.erreur = true;
        V(TransactionAide.ConfirmerSilence(incertain, pf, 2, si, ec) == ResultatAide.Incertain && !ec.Disponible && si.Phase == PhaseDilemme.Initial, "échec après débit suspend l'économie");
        V(TransactionAide.ConfirmerSilence(incertain, pf, 2, si, ec) == ResultatAide.Refuse, "pas de rejeu en session"); EconomieAideFictive.erreur = false;
        // Échec après crédit du personnage : les deux soldes ont pu changer, aucune relance.
        var etatCredit = new EtatPartie { Actif = true }; etatCredit.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true });
        var destinataire = new FilleArgentFictive { erreur = true }; var profilsCredit = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 24, Source = destinataire } };
        var ds = DilemmesGrossesse.ProposerSombre(etatCredit, profilsCredit, 2, "a", null, SujetDilemme.Silence); var ecoCredit = new BonusRevenusJeu(typeof(EconomieAideFictive));
        EconomieAideFictive.money = 1000; EconomieAideFictive.moneySpent = 0;
        V(TransactionAide.ConfirmerSilence(etatCredit, profilsCredit, 2, ds, ecoCredit) == ResultatAide.Incertain && !ecoCredit.Disponible && destinataire.money == 200 && EconomieAideFictive.money == 800, "transfert partiellement confirmé suspendu");
        V(TransactionAide.ConfirmerSilence(etatCredit, profilsCredit, 2, ds, ecoCredit) == ResultatAide.Refuse, "transfert incertain non rejoué");
        var surveillance = new EtatPartie { Actif = true }; var sf = new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true }; surveillance.Personnages.Add(sf);
        var sourceSurveillee = new FilleArgentFictive(); var ps = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 24, Source = sourceSurveillee } };
        V(DilemmesGrossesse.ProposerSombre(surveillance, ps, 1, "a", null, SujetDilemme.Secret) == null && !DilemmesGrossesse.EnregistrerSurveillance(surveillance, ps, 1, sourceSurveillee), "secret non inventé et surveillance inactive");
        var suivi = DilemmesGrossesse.ProposerSombre(surveillance, ps, 1, "a", null, SujetDilemme.Surveillance);
        V(DilemmesGrossesse.Choisir(surveillance, ps, 1, suivi.Id, ChoixDilemme.Abuser) && sf.SurveillanceActive, "surveillance activée");
        V(!DilemmesGrossesse.EnregistrerSurveillance(surveillance, ps, 1, new object()) && DilemmesGrossesse.EnregistrerSurveillance(surveillance, ps, 1, sourceSurveillee) && sf.InteractionsSurveillees == 1, "interaction effectivement observée liée à la bonne fille");
        V(DilemmesGrossesse.ProposerSombre(surveillance, ps, 2, "a", null, SujetDilemme.Secret) != null && DilemmesGrossesse.ArreterSurveillance(surveillance, ps, 2, "a") && !DilemmesGrossesse.EnregistrerSurveillance(surveillance, ps, 2, sourceSurveillee), "chantage admissible et arrêt réel");
        var attente = new EtatPartie { Actif = true }; attente.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true }); attente.Personnages.Add(new PersonnageEtat { Identifiant = "b", Age = 24, MajoriteConfirmee = true });
        var adultes = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 24, Source = new object() }, new ProfilJeu { Dossier = "b", Age = 24, Source = new object() } };
        var absente = DilemmesGrossesse.ProposerSombre(attente, adultes, 1, "a", null, SujetDilemme.Dossier); adultes.RemoveAt(0);
        V(!DilemmesGrossesse.AUneSuite(attente, adultes, 2) && DilemmesGrossesse.PreparerSombre(attente, adultes, 2, new Random(2)) != null && absente.Phase == PhaseDilemme.Initial, "personne absente attend sans bloquer les autres");
        var file = new EtatPartie { Actif = true }; file.Personnages.Add(new PersonnageEtat { Identifiant = "a", Age = 24, MajoriteConfirmee = true, InteractionsSurveillees = 1 }); file.Personnages.Add(new PersonnageEtat { Identifiant = "b", Age = 24, MajoriteConfirmee = true, InteractionsSurveillees = 1 });
        var fiches = new List<ProfilJeu> { new ProfilJeu { Dossier = "a", Age = 24, Source = new FilleArgentFictive() }, new ProfilJeu { Dossier = "b", Age = 24, Source = new FilleArgentFictive() } };
        var rng = new Random(17);
        for (int jour = 1; jour <= 12; jour++)
        {
            var d = DilemmesGrossesse.PreparerSombre(file, fiches, jour, rng);
            V(d != null && DilemmesGrossesse.PreparerSombre(file, fiches, jour, rng) == null, "file unique");
            if (d.Sujet == SujetDilemme.AideConditionnelle) { EconomieAideFictive.money = 1000; V(TransactionAide.ConfirmerAideConditionnelle(file, fiches, jour, d, new BonusRevenusJeu(typeof(EconomieAideFictive))) == ResultatAide.Effectue, "aide de la file"); }
            else V(DilemmesGrossesse.Choisir(file, fiches, jour, d.Id, ChoixDilemme.Respecter), "épuisement des sujets");
        }
        V(DilemmesGrossesse.PreparerSombre(file, fiches, 13, rng) == null && file.Dilemmes.Count == 12, "douze sujets uniques");
    }

}
