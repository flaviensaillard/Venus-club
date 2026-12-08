using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace VenusMod
{
    public enum SujetDilemme { Repos = 1, Aide = 2, Naissance = 3, Lait = 4, Promesse = 5 }
    public enum ChoixDilemme { Repos = 1, PressionTravail = 2, RefuserAide = 3, AideAccordee = 4, AideSansCondition = 5, ExigerFaveur = 6, EcouterNaissance = 7, IgnorerNaissance = 8, RespecterLait = 9, ExigerLait = 10, PromettreRepos = 11, TenirPromesse = 12, RomprePromesse = 13, RefuserPromesse = 14 }
    public enum PhaseDilemme { Initial = 1, Suite = 2, Termine = 3 }
    [Serializable]
    public sealed class DilemmeGrossesse
    {
        public string Id, Personne;
        public SujetDilemme Sujet;
        public PhaseDilemme Phase;
        public int DebutGrossesse, NumeroGrossesse, Accouchement, JourProchain, DernierChoixJour;
        public ChoixDilemme PremierChoix, ChoixFinal;
        [OptionalField] public int AideVersee;
    }
    public static class DilemmesGrossesse
    {
        private static bool Contexte(EtatPartie e, IList<ProfilJeu> profils, int jour, string identite, out PersonnageEtat fiche, out ProfilJeu profil)
        {
            fiche = null; profil = null;
            if (e == null || !e.Actif || profils == null || e.Personnages == null || jour < 0 || jour >= Int32.MaxValue - 1 ||
                (e.DernierJour >= 0 && jour < e.DernierJour) || String.IsNullOrWhiteSpace(identite)) return false;
            foreach (var p in profils) if (p != null && String.Equals(p.Dossier, identite, StringComparison.OrdinalIgnoreCase)) { if (profil != null) return false; profil = p; }
            foreach (var f in e.Personnages) if (f != null && String.Equals(f.Identifiant, identite, StringComparison.OrdinalIgnoreCase)) { if (fiche != null) return false; fiche = f; }
            return profil != null && profil.Source != null && profil.Age >= 18 && fiche != null && fiche.Eligible && !fiche.GrossesseTest;
        }
        private static DilemmeGrossesse Trouver(EtatPartie e, string id)
        {
            if (e == null || e.Dilemmes == null || String.IsNullOrWhiteSpace(id)) return null;
            DilemmeGrossesse trouve = null;
            foreach (var d in e.Dilemmes) if (d != null && d.Id == id) { if (trouve != null) return null; trouve = d; }
            return trouve;
        }
        private static bool MemeCycle(DilemmeGrossesse d, PersonnageEtat p)
        {
            if (d.Sujet == SujetDilemme.Naissance || d.Sujet == SujetDilemme.Lait) return d.Accouchement == p.DernierAccouchement && d.Accouchement >= 0;
            return p.Enceinte && d.DebutGrossesse == p.DateDebutGrossesse && d.NumeroGrossesse == p.NumeroGrossesse;
        }
        public static bool Disponible(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d)
        {
            PersonnageEtat p; ProfilJeu profil;
            return d != null && Trouver(e, d.Id) == d && d.Phase != PhaseDilemme.Termine && Enum.IsDefined(typeof(PhaseDilemme), d.Phase) &&
                jour >= d.JourProchain && jour > d.DernierChoixJour && Contexte(e, profils, jour, d.Personne, out p, out profil) && MemeCycle(d, p) &&
                DialogueGrossesse.PeutDiscuter(profil, p, jour);
        }
        // Évite de proposer deux fois le même sujet à la même personne pour le même cycle.
        public static DilemmeGrossesse Proposer(EtatPartie e, IList<ProfilJeu> profils, int jour, string identite, SujetDilemme sujet)
        {
            PersonnageEtat p; ProfilJeu profil;
            if (!Contexte(e, profils, jour, identite, out p, out profil) || !Enum.IsDefined(typeof(SujetDilemme), sujet) || !DialogueGrossesse.PeutDiscuter(profil, p, jour)) return null;
            bool postnatal = sujet == SujetDilemme.Naissance || sujet == SujetDilemme.Lait;
            if (postnatal != !p.Enceinte || (postnatal && !p.EnLactation(jour))) return null;
            if (sujet == SujetDilemme.Naissance)
            {
                NaissanceArchive archive = null;
                if (p.HistoriqueNaissances != null) foreach (var n in p.HistoriqueNaissances) if (n != null && n.Jour == p.DernierAccouchement) { if (archive != null) return null; archive = n; }
                if (archive == null || archive.ChoixInitial == EtatPartie.PreferenceNaissance(p.Identifiant)) return null;
            }
            if (e.Dilemmes == null) e.Dilemmes = new List<DilemmeGrossesse>();
            foreach (var existant in e.Dilemmes)
                if (existant != null && String.Equals(existant.Personne, identite, StringComparison.OrdinalIgnoreCase) && existant.Sujet == sujet && MemeCycle(existant, p)) return null;
            var d = new DilemmeGrossesse { Id = Guid.NewGuid().ToString("N"), Personne = p.Identifiant, Sujet = sujet, Phase = PhaseDilemme.Initial,
                DebutGrossesse = p.DateDebutGrossesse, NumeroGrossesse = p.NumeroGrossesse, Accouchement = p.DernierAccouchement, JourProchain = jour, DernierChoixJour = -1 };
            e.Dilemmes.Add(d); return d;
        }
        // Les dossiers périmés ne sont clos que si la fiche de la même personne est encore vérifiable.
        public static bool AUneSuite(EtatPartie e, IList<ProfilJeu> profils, int jour)
        {
            if (e == null || e.Dilemmes == null) return false;
            bool actif = false;
            foreach (var d in e.Dilemmes)
            {
                if (d == null || d.Phase == PhaseDilemme.Termine) continue;
                PersonnageEtat p; ProfilJeu profil;
                if (!Contexte(e, profils, jour, d.Personne, out p, out profil)) { actif = true; continue; }
                if (!MemeCycle(d, p) || !DialogueGrossesse.PeutDiscuter(profil, p, jour))
                {
                    d.Phase = PhaseDilemme.Termine;
                    p.AjouterSouvenir(jour, "decision", "La période du sujet s'est achevée avant sa conclusion.");
                }
                else actif = true;
            }
            return actif;
        }
        public static DilemmeGrossesse Prochain(EtatPartie e, IList<ProfilJeu> profils, int jour)
        {
            if (e == null || e.Dilemmes == null) return null;
            foreach (var d in e.Dilemmes) if (Disponible(e, profils, jour, d)) return d;
            return null;
        }
        public static DilemmeGrossesse PreparerMatin(EtatPartie e, IList<ProfilJeu> profils, int jour)
        {
            if (e == null || !e.Actif || profils == null || jour < 0 || jour >= Int32.MaxValue - 1 || AUneSuite(e, profils, jour)) return null;
            SujetDilemme[] ordre = { SujetDilemme.Repos, SujetDilemme.Aide, SujetDilemme.Promesse, SujetDilemme.Naissance, SujetDilemme.Lait };
            foreach (var profil in profils)
            {
                if (profil == null) continue;
                foreach (SujetDilemme sujet in ordre)
                {
                    var d = Proposer(e, profils, jour, profil.Dossier, sujet);
                    if (d != null) return d;
                }
            }
            return null;
        }
        private static void BienEtre(PersonnageEtat p, int variation)
        {
            p.BienEtreMod = Math.Max(0, Math.Min(100, p.BienEtre + variation)); p.BienEtreInitialise = true;
        }
        // Aucun effet économique dans cette méthode ; le versement passe par une transaction séparée.
        public static bool Choisir(EtatPartie e, IList<ProfilJeu> profils, int jour, string id, ChoixDilemme choix)
        {
            DilemmeGrossesse d = Trouver(e, id); PersonnageEtat p; ProfilJeu profil;
            if (!Disponible(e, profils, jour, d) || !Contexte(e, profils, jour, d.Personne, out p, out profil) || choix == ChoixDilemme.AideAccordee) return false;
            string souvenir = null; int variation = 0; bool suite = false;
            if (d.Sujet == SujetDilemme.Repos && d.Phase == PhaseDilemme.Initial)
            {
                if (choix == ChoixDilemme.Repos) { p.ReposVolontaireCode = jour + 1; p.ReposVolontaireNumero = p.NumeroGrossesse; p.ReposVolontaireDebut = p.DateDebutGrossesse; souvenir = "Le patron a accordé une journée de repos."; variation = 5; }
                else if (choix == ChoixDilemme.PressionTravail) { souvenir = "Le patron a fait pression pour qu'elle travaille malgré sa demande de repos."; variation = -5; }
            }
            else if (d.Sujet == SujetDilemme.Aide && d.Phase == PhaseDilemme.Initial && choix == ChoixDilemme.RefuserAide)
            { souvenir = "Le patron a refusé l'aide financière demandée."; variation = -5; }
            else if (d.Sujet == SujetDilemme.Aide && d.Phase == PhaseDilemme.Suite)
            {
                if (choix == ChoixDilemme.AideSansCondition) { souvenir = "Le patron a maintenu l'aide sans condition professionnelle."; variation = 5; }
                else if (choix == ChoixDilemme.ExigerFaveur) { souvenir = "Le patron a utilisé l'aide accordée pour exiger une faveur professionnelle."; variation = -5; }
            }
            else if (d.Sujet == SujetDilemme.Naissance && d.Phase == PhaseDilemme.Initial)
            {
                if (choix == ChoixDilemme.EcouterNaissance) souvenir = "Le patron a écouté ses regrets concernant la décision après la naissance.";
                else if (choix == ChoixDilemme.IgnorerNaissance) souvenir = "Le patron a refusé de discuter de sa préférence ignorée après la naissance.";
                // L'effet de la décision de naissance a déjà été comptabilisé.
            }
            else if (d.Sujet == SujetDilemme.Lait && d.Phase == PhaseDilemme.Initial)
            {
                if (choix == ChoixDilemme.RespecterLait) { souvenir = "Le patron a respecté son refus de collecte de lait."; variation = 5; }
                else if (choix == ChoixDilemme.ExigerLait && e.PeutCollecterLait(p, jour))
                { if (!e.CollecterLait(p, jour)) return false; souvenir = "Le patron a exercé une pression et demandé une collecte de lait pour le club."; variation = -5; }
            }
            else if (d.Sujet == SujetDilemme.Promesse && d.Phase == PhaseDilemme.Initial && choix == ChoixDilemme.PromettreRepos)
            { souvenir = "Le patron a promis une journée de repos le lendemain."; suite = true; }
            else if (d.Sujet == SujetDilemme.Promesse && d.Phase == PhaseDilemme.Initial && choix == ChoixDilemme.RefuserPromesse)
            { souvenir = "Le patron a refusé de promettre du repos."; variation = -5; }
            else if (d.Sujet == SujetDilemme.Promesse && d.Phase == PhaseDilemme.Suite)
            {
                if (choix == ChoixDilemme.TenirPromesse && jour == d.JourProchain) { p.ReposVolontaireCode = jour + 1; p.ReposVolontaireNumero = p.NumeroGrossesse; p.ReposVolontaireDebut = p.DateDebutGrossesse; souvenir = "Le patron a tenu sa promesse de repos."; variation = 5; }
                else if (choix == ChoixDilemme.RomprePromesse) { souvenir = "Le patron est revenu sur sa promesse de repos."; variation = -5; }
            }
            if (souvenir == null) return false;
            if (variation != 0) BienEtre(p, variation);
            p.AjouterSouvenir(jour, "decision", souvenir);
            if (d.Phase == PhaseDilemme.Initial) d.PremierChoix = choix; else d.ChoixFinal = choix;
            d.Phase = suite ? PhaseDilemme.Suite : PhaseDilemme.Termine; d.DernierChoixJour = jour; d.JourProchain = jour + 1;
            return true;
        }
        internal static bool PeutVerserAide(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d)
        { return Disponible(e, profils, jour, d) && d.Sujet == SujetDilemme.Aide && d.Phase == PhaseDilemme.Initial && d.PremierChoix == 0 && d.AideVersee == 0; }
        internal static bool EnregistrerAide(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d)
        {
            PersonnageEtat p; ProfilJeu profil;
            if (!PeutVerserAide(e, profils, jour, d) || !Contexte(e, profils, jour, d.Personne, out p, out profil)) return false;
            d.PremierChoix = ChoixDilemme.AideAccordee; d.AideVersee = TransactionAide.Montant; d.Phase = PhaseDilemme.Suite;
            d.DernierChoixJour = jour; d.JourProchain = jour + 1;
            p.AjouterSouvenir(jour, "decision", "Le patron a versé une aide de " + TransactionAide.Montant + " $.");
            return true;
        }
    }
    public interface IDepenseAide { bool DisponibleAide { get; } bool VerserAide(); }
    public enum ResultatAide { Refuse, Effectue, Incertain }
    public static class TransactionAide
    {
        public const int Montant = 200;
        public static ResultatAide Confirmer(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d, IDepenseAide economie)
        {
            if (economie == null || !economie.DisponibleAide || !DilemmesGrossesse.PeutVerserAide(e, profils, jour, d)) return ResultatAide.Refuse;
            try
            {
                if (!economie.VerserAide()) return ResultatAide.Refuse;
                return DilemmesGrossesse.EnregistrerAide(e, profils, jour, d) ? ResultatAide.Effectue : ResultatAide.Incertain;
            }
            catch (Exception) { return ResultatAide.Incertain; }
        }
    }
}
