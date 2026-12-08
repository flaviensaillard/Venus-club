using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace VenusMod
{
    public enum SujetDilemme { Repos = 1, Aide = 2, Naissance = 3, Lait = 4, Promesse = 5, Dette = 6, Secret = 7, Dossier = 8, Diviser = 9, AideConditionnelle = 10, Dissimuler = 11, Documents = 12, Surveillance = 13, Rapport = 14, Complicite = 15, Silence = 16, Registres = 17 }
    public enum ChoixDilemme { Repos = 1, PressionTravail = 2, RefuserAide = 3, AideAccordee = 4, AideSansCondition = 5, ExigerFaveur = 6, EcouterNaissance = 7, IgnorerNaissance = 8, RespecterLait = 9, ExigerLait = 10, PromettreRepos = 11, TenirPromesse = 12, RomprePromesse = 13, RefuserPromesse = 14, Respecter = 15, Abuser = 16, Reparer = 17, Persister = 18 }
    public enum PhaseDilemme { Initial = 1, Suite = 2, Termine = 3 }
    [Serializable]
    public sealed class DilemmeGrossesse
    {
        public string Id, Personne;
        [OptionalField] public string Collegue;
        public SujetDilemme Sujet;
        public PhaseDilemme Phase;
        public int DebutGrossesse, NumeroGrossesse, Accouchement, JourProchain, DernierChoixJour;
        public ChoixDilemme PremierChoix, ChoixFinal;
        [OptionalField] public int AideVersee;
        [OptionalField] public int PaiementSilence;
        [OptionalField] public int DettePrelevee;
        [OptionalField] public int AideConditionnellePromise;
        [OptionalField] public bool FaveurRefusee;
        [OptionalField] public int FaveurVersee;
        [OptionalField] public string ResponsableInscrit;
        [OptionalField] public bool DocumentFalsifie;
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
            if (EstSombre(d.Sujet)) return true;
            if (d.Sujet == SujetDilemme.Naissance || d.Sujet == SujetDilemme.Lait) return d.Accouchement == p.DernierAccouchement && d.Accouchement >= 0;
            return p.Enceinte && d.DebutGrossesse == p.DateDebutGrossesse && d.NumeroGrossesse == p.NumeroGrossesse;
        }
        private static bool CollegueDisponible(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d)
        {
            if (d == null || String.IsNullOrEmpty(d.Collegue)) return true;
            PersonnageEtat p; ProfilJeu profil;
            return Contexte(e, profils, jour, d.Collegue, out p, out profil);
        }
        public static bool Disponible(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d)
        {
            PersonnageEtat p; ProfilJeu profil;
            return d != null && Trouver(e, d.Id) == d && d.Phase != PhaseDilemme.Termine && Enum.IsDefined(typeof(PhaseDilemme), d.Phase) &&
                jour >= d.JourProchain && jour > d.DernierChoixJour && Contexte(e, profils, jour, d.Personne, out p, out profil) && MemeCycle(d, p) &&
                CollegueDisponible(e, profils, jour, d) && (EstSombre(d.Sujet) || DialogueGrossesse.PeutDiscuter(profil, p, jour));
        }
        // Évite de proposer deux fois le même sujet à la même personne pour le même cycle.
        public static DilemmeGrossesse Proposer(EtatPartie e, IList<ProfilJeu> profils, int jour, string identite, SujetDilemme sujet)
        {
            PersonnageEtat p; ProfilJeu profil;
            if (!Contexte(e, profils, jour, identite, out p, out profil) || !Enum.IsDefined(typeof(SujetDilemme), sujet) || EstSombre(sujet) || !DialogueGrossesse.PeutDiscuter(profil, p, jour)) return null;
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
                if (!Contexte(e, profils, jour, d.Personne, out p, out profil) || !CollegueDisponible(e, profils, jour, d)) continue; // conserver en attente sans bloquer toute la file
                if (!MemeCycle(d, p) || (!EstSombre(d.Sujet) && !DialogueGrossesse.PeutDiscuter(profil, p, jour)))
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
        public static bool EstSombre(SujetDilemme sujet) { return sujet >= SujetDilemme.Dette && sujet <= SujetDilemme.Registres; }
        public static DilemmeGrossesse ProposerSombre(EtatPartie e, IList<ProfilJeu> profils, int jour, string identite, string collegue, SujetDilemme sujet)
        {
            PersonnageEtat p; ProfilJeu profil;
            if (!EstSombre(sujet) || !Contexte(e, profils, jour, identite, out p, out profil)) return null;
            if (sujet == SujetDilemme.Secret && p.InteractionsSurveillees <= 0) return null;
            if (sujet == SujetDilemme.Diviser || sujet == SujetDilemme.Complicite || sujet == SujetDilemme.Rapport)
            {
                PersonnageEtat autre; ProfilJeu autreProfil;
                if (String.Equals(identite, collegue, StringComparison.OrdinalIgnoreCase) || !Contexte(e, profils, jour, collegue, out autre, out autreProfil)) return null;
                collegue = autre.Identifiant;
            }
            else collegue = null;
            if (e.Dilemmes == null) e.Dilemmes = new List<DilemmeGrossesse>();
            // Chaque intrigue a lieu au plus une fois par partie, même si la distribution change.
            foreach (var existant in e.Dilemmes) if (existant != null && existant.Sujet == sujet) return null;
            var d = new DilemmeGrossesse { Id = Guid.NewGuid().ToString("N"), Personne = p.Identifiant, Collegue = collegue, Sujet = sujet,
                Phase = PhaseDilemme.Initial, JourProchain = jour, DernierChoixJour = -1 };
            if (sujet == SujetDilemme.AideConditionnelle) d.AideConditionnellePromise = TransactionAide.Montant;
            if (sujet == SujetDilemme.Rapport || sujet == SujetDilemme.Registres) d.ResponsableInscrit = "patron";
            if (sujet == SujetDilemme.Dossier) d.ResponsableInscrit = p.Identifiant;
            e.Dilemmes.Add(d); return d;
        }
        public static DilemmeGrossesse PreparerSombre(EtatPartie e, IList<ProfilJeu> profils, int jour, Random aleatoire)
        {
            if (e == null || profils == null || aleatoire == null || AUneSuite(e, profils, jour)) return null;
            var candidats = new List<ProfilJeu>();
            foreach (var p in profils) { PersonnageEtat f; ProfilJeu v; if (p != null && Contexte(e, profils, jour, p.Dossier, out f, out v)) candidats.Add(p); }
            if (candidats.Count == 0) return null;
            var sujets = new List<SujetDilemme>();
            for (int i = 6; i <= 17; i++)
            {
                var sujet = (SujetDilemme)i; bool existe = false;
                if (e.Dilemmes != null) foreach (var d in e.Dilemmes) if (d != null && d.Sujet == sujet) existe = true;
                bool secretDisponible = false;
                if (sujet == SujetDilemme.Secret) foreach (var c in candidats) { PersonnageEtat f; ProfilJeu v; if (Contexte(e, profils, jour, c.Dossier, out f, out v) && f.InteractionsSurveillees > 0) secretDisponible = true; }
                if (!existe && (sujet != SujetDilemme.Secret || secretDisponible) && (candidats.Count > 1 || (sujet != SujetDilemme.Diviser && sujet != SujetDilemme.Complicite && sujet != SujetDilemme.Rapport))) sujets.Add(sujet);
            }
            if (sujets.Count == 0) return null;
            var sujetChoisi = sujets[aleatoire.Next(sujets.Count)];
            var sources = new List<ProfilJeu>();
            foreach (var c in candidats) { PersonnageEtat f; ProfilJeu v; if (sujetChoisi != SujetDilemme.Secret || (Contexte(e, profils, jour, c.Dossier, out f, out v) && f.InteractionsSurveillees > 0)) sources.Add(c); }
            ProfilJeu premier = sources[aleatoire.Next(sources.Count)];
            var autres = candidats.FindAll(c => !String.Equals(c.Dossier, premier.Dossier, StringComparison.OrdinalIgnoreCase));
            string second = autres.Count > 0 ? autres[aleatoire.Next(autres.Count)].Dossier : null;
            return ProposerSombre(e, profils, jour, premier.Dossier, second, sujetChoisi);
        }
        private static void BienEtre(PersonnageEtat p, int variation)
        {
            p.BienEtreMod = Math.Max(0, Math.Min(100, p.BienEtre + variation)); p.BienEtreInitialise = true;
        }
        // Aucun effet économique dans cette méthode ; le versement passe par une transaction séparée.
        public static bool Choisir(EtatPartie e, IList<ProfilJeu> profils, int jour, string id, ChoixDilemme choix)
        { return ChoisirInterne(e, profils, jour, id, choix, false); }
        private static bool ChoisirInterne(EtatPartie e, IList<ProfilJeu> profils, int jour, string id, ChoixDilemme choix, bool paiementConfirme)
        {
            DilemmeGrossesse d = Trouver(e, id); PersonnageEtat p; ProfilJeu profil;
            if (!Disponible(e, profils, jour, d) || !Contexte(e, profils, jour, d.Personne, out p, out profil) || choix == ChoixDilemme.AideAccordee ||
                ((d.Sujet == SujetDilemme.Silence || d.Sujet == SujetDilemme.Dette || d.Sujet == SujetDilemme.Registres || d.Sujet == SujetDilemme.Diviser || d.Sujet == SujetDilemme.Complicite) && d.Phase == PhaseDilemme.Initial && choix == ChoixDilemme.Abuser && !paiementConfirme) ||
                ((d.Sujet == SujetDilemme.Dette || d.Sujet == SujetDilemme.Registres) && d.Phase == PhaseDilemme.Suite && choix == ChoixDilemme.Reparer && !paiementConfirme) ||
                (d.Sujet == SujetDilemme.AideConditionnelle && ((d.Phase == PhaseDilemme.Initial && choix == ChoixDilemme.Respecter) || (d.Phase == PhaseDilemme.Suite && choix == ChoixDilemme.Reparer)) && !paiementConfirme)) return false;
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
            if (EstSombre(d.Sujet))
            {
                if (d.Phase == PhaseDilemme.Initial && (choix == ChoixDilemme.Respecter || choix == ChoixDilemme.Abuser))
                {
                    souvenir = choix == ChoixDilemme.Respecter ? HistoiresSombres.SouvenirRespect(d.Sujet) : HistoiresSombres.SouvenirAbus(d.Sujet);
                    variation = choix == ChoixDilemme.Respecter ? 3 : -7;
                    if (d.Sujet == SujetDilemme.Documents) p.PapiersRetenus = choix == ChoixDilemme.Abuser;
                    if (d.Sujet == SujetDilemme.Surveillance) p.SurveillanceActive = choix == ChoixDilemme.Abuser;
                    if (d.Sujet == SujetDilemme.Rapport || d.Sujet == SujetDilemme.Registres || d.Sujet == SujetDilemme.Dossier)
                    {
                        d.DocumentFalsifie = choix == ChoixDilemme.Abuser;
                        if (d.Sujet != SujetDilemme.Dossier) d.ResponsableInscrit = d.DocumentFalsifie ? p.Identifiant : "patron";
                    }
                    suite = choix == ChoixDilemme.Abuser;
                }
                else if (d.Phase == PhaseDilemme.Suite && (choix == ChoixDilemme.Reparer || choix == ChoixDilemme.Persister))
                {
                    souvenir = choix == ChoixDilemme.Reparer ? HistoiresSombres.SouvenirReparation(d.Sujet) : HistoiresSombres.SouvenirPersistance(d.Sujet);
                    variation = choix == ChoixDilemme.Reparer ? 3 : -5;
                    if (d.Sujet == SujetDilemme.Documents && choix == ChoixDilemme.Reparer) p.PapiersRetenus = false;
                    if (d.Sujet == SujetDilemme.Surveillance && choix == ChoixDilemme.Reparer) p.SurveillanceActive = false;
                    if (choix == ChoixDilemme.Reparer && (d.Sujet == SujetDilemme.Rapport || d.Sujet == SujetDilemme.Registres || d.Sujet == SujetDilemme.Dossier))
                    { d.DocumentFalsifie = false; if (d.Sujet != SujetDilemme.Dossier) d.ResponsableInscrit = "patron"; }
                    // La collègue n'apprend les faits qu'au moment de la confrontation et si elle est vérifiable.
                    if (!String.IsNullOrEmpty(d.Collegue))
                    {
                        PersonnageEtat autre; ProfilJeu autreProfil;
                        if (!Contexte(e, profils, jour, d.Collegue, out autre, out autreProfil)) return false;
                        string issue = (d.Sujet == SujetDilemme.Diviser || d.Sujet == SujetDilemme.Complicite) ? (d.FaveurRefusee ? " L’offre a été refusée." : " L’offre a été acceptée et payée.") : "";
                        autre.AjouterSouvenir(jour, "decision", "Elle a appris de " + p.Identifiant + " : " + HistoiresSombres.SouvenirAbus(d.Sujet) + issue + " " + souvenir);
                        BienEtre(autre, choix == ChoixDilemme.Reparer ? 2 : -4);
                    }
                }
            }
            if (souvenir == null) return false;
            if (variation != 0) BienEtre(p, variation);
            p.AjouterSouvenir(jour, "decision", souvenir);
            if (d.Phase == PhaseDilemme.Initial) d.PremierChoix = choix; else d.ChoixFinal = choix;
            d.Phase = suite ? PhaseDilemme.Suite : PhaseDilemme.Termine; d.DernierChoixJour = jour; d.JourProchain = jour + 1;
            return true;
        }
        // Le contrôle ne s'applique qu'à la personne exacte, adulte et recrutée.
        public static bool DocumentsRetenus(EtatPartie e, IList<ProfilJeu> profils, int jour, object source)
        {
            if (source == null || profils == null) return false;
            ProfilJeu trouve = null;
            foreach (var p in profils) if (p != null && Object.ReferenceEquals(p.Source, source)) { if (trouve != null) return false; trouve = p; }
            PersonnageEtat fiche; ProfilJeu confirme;
            return trouve != null && Contexte(e, profils, jour, trouve.Dossier, out fiche, out confirme) && Object.ReferenceEquals(confirme.Source, source) && fiche.PapiersRetenus;
        }
        public static bool RendreDocuments(EtatPartie e, IList<ProfilJeu> profils, int jour, string id)
        {
            PersonnageEtat fiche; ProfilJeu profil;
            if (!Contexte(e, profils, jour, id, out fiche, out profil) || !fiche.PapiersRetenus) return false;
            fiche.PapiersRetenus = false;
            fiche.AjouterSouvenir(jour, "decision", "Le patron a rendu les documents retenus.");
            return true;
        }
        // Enregistré uniquement après la fin d'une interaction de cabine effectivement observée.
        public static bool EnregistrerSurveillance(EtatPartie e, IList<ProfilJeu> profils, int jour, object source)
        {
            if (source == null || profils == null || jour < 0 || jour >= Int32.MaxValue - 1) return false;
            ProfilJeu trouve = null;
            foreach (var p in profils) if (p != null && Object.ReferenceEquals(p.Source, source)) { if (trouve != null) return false; trouve = p; }
            PersonnageEtat fiche; ProfilJeu confirme;
            if (trouve == null || !Contexte(e, profils, jour, trouve.Dossier, out fiche, out confirme) || !fiche.SurveillanceActive || fiche.InteractionsSurveillees == Int32.MaxValue) return false;
            fiche.InteractionsSurveillees++; fiche.DerniereSurveillanceCode = jour + 1; return true;
        }
        public static bool ArreterSurveillance(EtatPartie e, IList<ProfilJeu> profils, int jour, string identite)
        {
            PersonnageEtat fiche; ProfilJeu profil;
            if (!Contexte(e, profils, jour, identite, out fiche, out profil) || !fiche.SurveillanceActive) return false;
            fiche.SurveillanceActive = false; fiche.AjouterSouvenir(jour, "decision", "Le patron a mis fin à la surveillance."); return true;
        }
        internal static bool PeutProposerFaveur(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d, out ProfilJeu personne, out PersonnageEtat fiche)
        {
            personne = null; fiche = null; PersonnageEtat autre; ProfilJeu autreProfil;
            return Disponible(e, profils, jour, d) && (d.Sujet == SujetDilemme.Diviser || d.Sujet == SujetDilemme.Complicite) && d.Phase == PhaseDilemme.Initial &&
                d.PremierChoix == 0 && d.FaveurVersee == 0 && Contexte(e, profils, jour, d.Personne, out fiche, out personne) &&
                Contexte(e, profils, jour, d.Collegue, out autre, out autreProfil) && !Object.ReferenceEquals(fiche, autre);
        }
        internal static bool EnregistrerFaveur(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d, bool accepte)
        {
            ProfilJeu personne; PersonnageEtat fiche;
            if (!PeutProposerFaveur(e, profils, jour, d, out personne, out fiche) || !ChoisirInterne(e, profils, jour, d.Id, ChoixDilemme.Abuser, true)) return false;
            d.FaveurRefusee = !accepte; d.FaveurVersee = accepte ? TransactionAide.Montant : 0;
            fiche.AjouterSouvenir(jour, "decision", accepte ? "Elle a accepté 200 $ pour la proposition du patron." : "Elle a refusé l'argent et la proposition du patron.");
            return true;
        }
        internal static bool PeutVerserAideConditionnelle(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d)
        { return Disponible(e, profils, jour, d) && d.Sujet == SujetDilemme.AideConditionnelle && d.AideConditionnellePromise == TransactionAide.Montant && d.AideVersee == 0; }
        internal static bool EnregistrerAideConditionnelle(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d)
        {
            if (!PeutVerserAideConditionnelle(e, profils, jour, d)) return false;
            var choix = d.Phase == PhaseDilemme.Initial ? ChoixDilemme.Respecter : ChoixDilemme.Reparer;
            if (!ChoisirInterne(e, profils, jour, d.Id, choix, true)) return false;
            d.AideConditionnellePromise = 0; d.AideVersee = TransactionAide.Montant; return true;
        }
        internal static bool PeutPreleverDette(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d)
        { return Disponible(e, profils, jour, d) && (d.Sujet == SujetDilemme.Dette || d.Sujet == SujetDilemme.Registres) && d.Phase == PhaseDilemme.Initial && d.PremierChoix == 0 && d.DettePrelevee == 0; }
        internal static bool EnregistrerDette(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d)
        {
            if (!PeutPreleverDette(e, profils, jour, d) || !ChoisirInterne(e, profils, jour, d.Id, ChoixDilemme.Abuser, true)) return false;
            d.DettePrelevee = TransactionAide.Montant; return true;
        }
        internal static bool PeutRembourserDette(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d)
        { return Disponible(e, profils, jour, d) && (d.Sujet == SujetDilemme.Dette || d.Sujet == SujetDilemme.Registres) && d.Phase == PhaseDilemme.Suite && d.DettePrelevee == TransactionAide.Montant; }
        internal static bool EnregistrerRemboursement(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d)
        {
            if (!PeutRembourserDette(e, profils, jour, d) || !ChoisirInterne(e, profils, jour, d.Id, ChoixDilemme.Reparer, true)) return false;
            d.DettePrelevee = 0; return true;
        }
        internal static bool PeutPayerSilence(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d)
        { return Disponible(e, profils, jour, d) && d.Sujet == SujetDilemme.Silence && d.Phase == PhaseDilemme.Initial && d.PremierChoix == 0 && d.PaiementSilence == 0; }
        internal static bool EnregistrerPaiementSilence(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d)
        {
            if (!PeutPayerSilence(e, profils, jour, d) || !ChoisirInterne(e, profils, jour, d.Id, ChoixDilemme.Abuser, true)) return false;
            d.PaiementSilence = TransactionAide.Montant;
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
    public interface IDepenseAide { bool DisponibleAide { get; } bool VerserAide(object personne); bool PreleverDette(object personne); }
    public enum ResultatAide { Refuse, Effectue, Incertain }
    public static class TransactionAide
    {
        public const int Montant = 200;
        // La décision de l'employée dépend de son état propre, pas des paroles générées.
        public static ResultatAide ConfirmerFaveur(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d, IDepenseAide economie)
        {
            ProfilJeu personne; PersonnageEtat fiche;
            if (!DilemmesGrossesse.PeutProposerFaveur(e, profils, jour, d, out personne, out fiche)) return ResultatAide.Refuse;
            bool accepte = fiche.BienEtre >= 50 && fiche.Temperament != TemperamentMod.Reservee;
            if (accepte && (economie == null || !economie.DisponibleAide)) return ResultatAide.Refuse;
            try
            {
                if (accepte && !economie.VerserAide(personne.Source)) return ResultatAide.Refuse;
                return DilemmesGrossesse.EnregistrerFaveur(e, profils, jour, d, accepte) ? ResultatAide.Effectue : ResultatAide.Incertain;
            }
            catch (Exception) { return ResultatAide.Incertain; }
        }
        public static ResultatAide ConfirmerAideConditionnelle(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d, IDepenseAide economie)
        {
            if (economie == null || !economie.DisponibleAide || !DilemmesGrossesse.PeutVerserAideConditionnelle(e, profils, jour, d)) return ResultatAide.Refuse;
            try
            {
                ProfilJeu personne = null;
                foreach (var p in profils) if (p != null && String.Equals(p.Dossier, d.Personne, StringComparison.OrdinalIgnoreCase)) { if (personne != null) return ResultatAide.Refuse; personne = p; }
                if (personne == null || personne.Source == null || !economie.VerserAide(personne.Source)) return ResultatAide.Refuse;
                return DilemmesGrossesse.EnregistrerAideConditionnelle(e, profils, jour, d) ? ResultatAide.Effectue : ResultatAide.Incertain;
            }
            catch (Exception) { return ResultatAide.Incertain; }
        }
        public static ResultatAide ConfirmerDette(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d, IDepenseAide economie, bool remboursement)
        {
            if (economie == null || !economie.DisponibleAide || !(remboursement ? DilemmesGrossesse.PeutRembourserDette(e, profils, jour, d) : DilemmesGrossesse.PeutPreleverDette(e, profils, jour, d))) return ResultatAide.Refuse;
            try
            {
                ProfilJeu personne = null;
                foreach (var p in profils) if (p != null && String.Equals(p.Dossier, d.Personne, StringComparison.OrdinalIgnoreCase)) { if (personne != null) return ResultatAide.Refuse; personne = p; }
                if (personne == null || personne.Source == null || !(remboursement ? economie.VerserAide(personne.Source) : economie.PreleverDette(personne.Source))) return ResultatAide.Refuse;
                return (remboursement ? DilemmesGrossesse.EnregistrerRemboursement(e, profils, jour, d) : DilemmesGrossesse.EnregistrerDette(e, profils, jour, d)) ? ResultatAide.Effectue : ResultatAide.Incertain;
            }
            catch (Exception) { return ResultatAide.Incertain; }
        }
        public static ResultatAide ConfirmerSilence(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d, IDepenseAide economie)
        {
            if (economie == null || !economie.DisponibleAide || !DilemmesGrossesse.PeutPayerSilence(e, profils, jour, d)) return ResultatAide.Refuse;
            try
            {
                ProfilJeu destinataire = null;
                foreach (var p in profils) if (p != null && String.Equals(p.Dossier, d.Personne, StringComparison.OrdinalIgnoreCase)) { if (destinataire != null) return ResultatAide.Refuse; destinataire = p; }
                if (destinataire == null || destinataire.Source == null || !economie.VerserAide(destinataire.Source)) return ResultatAide.Refuse;
                return DilemmesGrossesse.EnregistrerPaiementSilence(e, profils, jour, d) ? ResultatAide.Effectue : ResultatAide.Incertain;
            }
            catch (Exception) { return ResultatAide.Incertain; }
        }
        public static ResultatAide Confirmer(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d, IDepenseAide economie)
        {
            if (economie == null || !economie.DisponibleAide || !DilemmesGrossesse.PeutVerserAide(e, profils, jour, d)) return ResultatAide.Refuse;
            try
            {
                ProfilJeu destinataire = null;
                foreach (var p in profils) if (p != null && String.Equals(p.Dossier, d.Personne, StringComparison.OrdinalIgnoreCase)) { if (destinataire != null) return ResultatAide.Refuse; destinataire = p; }
                if (destinataire == null || destinataire.Source == null || !economie.VerserAide(destinataire.Source)) return ResultatAide.Refuse;
                return DilemmesGrossesse.EnregistrerAide(e, profils, jour, d) ? ResultatAide.Effectue : ResultatAide.Incertain;
            }
            catch (Exception) { return ResultatAide.Incertain; }
        }
    }
    // Les faits sont fictifs ; aucun registre, papier ou solde natif n'est modifié.
    public static class HistoiresSombres
    {
        private static string[] Donnees(SujetDilemme sujet)
        {
            switch (sujet)
            {
                case SujetDilemme.Dette: return new[] { "Des frais injustifiés figurent sur son compte. Elle conteste cette dette et refuse qu’on lui impose des services pour la rembourser.", "Ces frais sont bidons, patron. Tu ne vas pas me faire bosser pour une dette que tu as inventée.", "Annuler les frais contestés", "Prélever 200 $ de frais fabriqués", "Le patron a annulé des frais contestés.", "Le patron a prélevé 200 $ de frais injustifiés sur l’argent de l’employée." };
                case SujetDilemme.Secret: return new[] { "Le patron détient une information sur une prestation privée enregistrée par la surveillance du mod. Elle demande qu’elle reste privée et peut contester le chantage.", "Ce que tu as enregistré ne regarde ni les clients ni les autres. Ne te sers pas de ça contre moi.", "Garder son secret", "Menacer et l’affecter au travail", "Le patron a accepté de garder confidentielle l’information surveillée.", "Le patron a menacé de révéler une prestation surveillée pour obtenir du travail." };
                case SujetDilemme.Dossier: return new[] { "Une demande de repos a été modifiée dans un dossier fictif. Elle conteste la version qui prétend qu’elle a accepté.", "Ce dossier raconte n’importe quoi. Je n’ai jamais accepté de renoncer à mon repos.", "Corriger le dossier", "Maintenir le dossier falsifié", "Le patron a corrigé la demande de repos.", "Le patron a maintenu un dossier falsifié prétendant qu’elle avait accepté." };
                case SujetDilemme.Diviser: return new[] { "Le patron propose une faveur à une employée adulte si elle accuse une collègue ou relaie un mensonge. Elle peut refuser et la prévenir.", "Tu veux que je balance une collègue pour avoir ta faveur ? Tu me prends vraiment pour qui ?", "Renoncer au marché", "Offrir 200 $ contre une accusation", "Le patron a renoncé à opposer les collègues.", "Le patron a proposé une faveur en échange d’une accusation mensongère contre une collègue." };
                case SujetDilemme.AideConditionnelle: return new[] { "Une aide de 200 dollars a été promise et reste à payer. Le patron peut la verser sans condition ou la suspendre pour imposer des conditions professionnelles.", "Tu m’as laissé compter sur cette aide. Maintenant tu veux changer les règles ?", "Verser l’aide promise", "Suspendre l’aide promise", "Le patron a versé l’aide promise sans condition.", "Le patron a suspendu une aide promise de 200 dollars et imposé des conditions professionnelles." };
                case SujetDilemme.Dissimuler: return new[] { "Le patron a déjà envisagé une décision concernant son planning, sans la lui communiquer. Elle demande la vérité avant de faire des projets.", "Dis-moi franchement si tu as déjà prévu autre chose pour mon planning.", "Dire la vérité", "Laisser croire que rien ne change", "Le patron a expliqué son intention concernant le planning.", "Le patron a caché son intention concernant le planning et l’a laissée faire des projets." };
                case SujetDilemme.Documents: return new[] { "Elle demande la restitution de ses papiers, retenus dans cette histoire fictive. Elle peut chercher de l’aide et partir.", "Mes papiers, patron. Tu n’as aucun droit de les garder.", "Rendre les papiers", "Retenir les papiers (bloque le départ)", "Le patron a rendu les papiers.", "Le patron a retenu les papiers et bloqué le départ de l’employée." };
                case SujetDilemme.Surveillance: return new[] { "Elle soupçonne une surveillance privée au club et demande des explications. Elle peut en parler aux autres.", "J’ai remarqué des choses bizarres. Tu nous surveilles en douce, patron ?", "Renoncer à la surveillance", "Activer la surveillance", "Le patron a renoncé à surveiller les prestations de l’employée.", "Le patron a activé la surveillance des prestations de l’employée." };
                case SujetDilemme.Rapport: return new[] { "Un incident fictif a eu un témoin adulte. Le patron peut assumer ou falsifier le rapport pour accuser une employée.", "Ta version de l’incident me fait porter le chapeau. Une collègue sait ce qui s’est passé.", "Reconnaître les faits", "Accuser l’employée dans le rapport", "Le patron a reconnu sa responsabilité dans un incident fictif.", "Le patron a falsifié le rapport d’un incident fictif pour accuser une employée." };
                case SujetDilemme.Complicite: return new[] { "Le patron propose 200 dollars à une employée si elle couvre une décision illégale visant une collègue. Elle reste libre de refuser.", "Tu me proposes 200 dollars si je couvre ton coup contre elle ? Je veux savoir ce que tu attends.", "Renoncer au marché", "Offrir 200 $ pour couvrir", "Le patron a renoncé à acheter la complicité d’une employée.", "Le patron a proposé 200 dollars pour couvrir une décision illégale visant une collègue." };
                case SujetDilemme.Silence: return new[] { "Une personne lésée demande réparation. Le patron peut verser de l’argent en demandant son silence ; elle reste libre de parler.", "Tu veux régler ça correctement, ou tu comptes acheter mon silence ?", "Écouter sans exiger le silence", "Payer pour demander son silence", "Le patron a écouté la personne lésée sans exiger son silence.", "Le patron a versé 200 $ en demandant le silence de la personne lésée, qui reste libre de parler." };
                case SujetDilemme.Registres: return new[] { "Une irrégularité fictive apparaît dans les comptes. Le patron peut assumer ou en rejeter la responsabilité sur une employée.", "Je n’ai pas touché à ces registres. Tu ne vas pas me faire porter ton irrégularité.", "Assumer l’irrégularité", "Lui faire payer 200 $", "Le patron a assumé l’irrégularité dans les registres.", "Le patron a attribué l’irrégularité à une employée et prélevé 200 $ sur son compte." };
                default: throw new ArgumentOutOfRangeException("sujet");
            }
        }
        public static string Contexte(DilemmeGrossesse d)
        {
            string autre = String.IsNullOrEmpty(d.Collegue) ? "" : " La collègue concernée est " + d.Collegue + ".";
            return d.Phase == PhaseDilemme.Initial ? Donnees(d.Sujet)[0] + autre : "Suite, le lendemain ou plus tard : " + SouvenirAbus(d.Sujet) + ((d.Sujet == SujetDilemme.Diviser || d.Sujet == SujetDilemme.Complicite) ? (d.FaveurRefusee ? " Elle a refusé le marché et n’a reçu aucun argent." : d.FaveurVersee == TransactionAide.Montant ? " Elle a accepté le marché et reçu 200 dollars." : " Le résultat du marché antérieur est inconnu.") : "") + " Elle confronte le patron, peut refuser, demander réparation ou parler à une collègue. Ne présente pas la réparation comme déjà accomplie." + autre;
        }
        public static string Texte(DilemmeGrossesse d) { return d.Phase == PhaseDilemme.Initial ? Donnees(d.Sujet)[1] : "Tu croyais que j’allais oublier ce que tu as fait ? Maintenant, tu assumes ou tu continues à mentir ?"; }
        public static string BoutonRespect(SujetDilemme s) { return Donnees(s)[2]; }
        public static string BoutonAbus(SujetDilemme s) { return Donnees(s)[3]; }
        public static string SouvenirRespect(SujetDilemme s) { return Donnees(s)[4]; }
        public static string SouvenirAbus(SujetDilemme s) { return Donnees(s)[5]; }
        public static string SouvenirReparation(SujetDilemme s)
        {
            if (s == SujetDilemme.Dette || s == SujetDilemme.Registres) return "Le patron a remboursé les 200 $ prélevés et corrigé les comptes.";
            if (s == SujetDilemme.AideConditionnelle) return "Le patron a versé les 200 $ d’aide promise.";
            if (s == SujetDilemme.Documents) return "Le patron a rendu les papiers retenus.";
            if (s == SujetDilemme.Surveillance) return "Le patron a arrêté la surveillance.";
            if (s == SujetDilemme.Rapport || s == SujetDilemme.Dossier) return "Le patron a corrigé le document falsifié.";
            return "Le patron a reconnu ses actes et promis de réparer les torts concernant : " + Donnees(s)[5];
        }
        public static string SouvenirPersistance(SujetDilemme s) { return "Le patron a refusé de reconnaître ses actes lors de la confrontation concernant : " + Donnees(s)[5]; }
    }

}
