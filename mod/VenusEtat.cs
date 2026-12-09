using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace VenusMod
{
    // Moteur de regles sans dependance Unity. Non branche au jeu.
    [Serializable]
    public sealed class NaissanceArchive
    {
        public int Jour;
        public int Enfants;
        public int Filles;
        public int Garcons;
        public bool SexeDetaille;
        public ChoixNaissance ChoixInitial;
    }

    [Serializable]
    public sealed class SouvenirDialogue
    {
        public int Jour;
        public string Role;
        public string Texte;
        // Null pour les anciennes mémoires : elles ne sont pas attribuées à une scène au hasard.
        [OptionalField] public string SceneId;
    }

    [Serializable]
    public sealed class PersonnageEtat
    {
        public string Identifiant;
        public bool MajoriteConfirmee;
        public int Age;
        public bool Contraception = true;
        public int DateDebutGrossesse = -1;
        // Distingue un essai manuel d'un evenement de gameplay.
        public bool GrossesseTest;
        // Numéro par personnage ; 0 conserve les clés des anciennes grossesses.
        [OptionalField] public int NumeroGrossesse;
        public int DernierAccouchement = -1;
        public int Naissances;
        public int BebeCreche;
        public int BebePlaces;
        public int Interruptions;
        // Inventaire du mod ; les ventes réelles passent par un pont séparé et facultatif.
        [OptionalField] public int LaitCollecte;
        [OptionalField] public int CocktailsPrepares;
        // Jour + 1 : 0 signifie aucune collecte, y compris pour les anciennes sauvegardes.
        [OptionalField] public int DerniereCollecteCodee;
        // Les anciennes naissances non détaillées ne sont pas rétroactivement attribuées.
        [OptionalField] public int NaissancesFilles;
        [OptionalField] public int NaissancesGarcons;
        [OptionalField] public int GrossessesJumelles;
        // Historique créé uniquement à partir des naissances enregistrées par cette version.
        [OptionalField] public List<NaissanceArchive> HistoriqueNaissances;
        // État du mod distinct des statistiques du jeu (anciennes sauvegardes : 50).
        [OptionalField] public bool BienEtreInitialise;
        [OptionalField] public int BienEtreMod;
        [OptionalField] public int DernierSoutienCode;
        // Jour + 1 : journée de repos explicitement accordée dans un dilemme.
        [OptionalField] public bool PapiersRetenus;
        [OptionalField] public bool SurveillanceActive;
        [OptionalField] public int InteractionsSurveillees;
        [OptionalField] public int DerniereSurveillanceCode;
        [OptionalField] public int ReposVolontaireCode;
        [OptionalField] public int ReposVolontaireNumero, ReposVolontaireDebut;
        // Jour + 1 : une modification d'affection native au plus par jour et personnage.
        [OptionalField] public int DernierImpactAffectionCode;
        [OptionalField] public int TempsSoutienMod;
        // Indicateur narratif de la crèche, propre au mod ; 50 pour les anciennes données.
        [OptionalField] public bool AmbianceCrecheInitialisee;
        [OptionalField] public int AmbianceCrecheMod;
        [OptionalField] public int TransfertsEnfants;
        // 0 : tempérament stable proposé ; 1 à 3 : choix du joueur.
        [OptionalField] public List<SouvenirDialogue> SouvenirsDialogues;
        public void AjouterSouvenir(int jour, string role, string texte) { AjouterSouvenirScene(jour, role, texte, null); }
        public void AjouterSouvenirScene(int jour, string role, string texte, string sceneId)
        {
            if (!Eligible || jour < 0 || (role != "joueur" && role != "fille" && role != "decision") || String.IsNullOrWhiteSpace(texte) || (sceneId != null && (String.IsNullOrWhiteSpace(sceneId) || sceneId.Length > 120))) return;
            if (SouvenirsDialogues == null) SouvenirsDialogues = new List<SouvenirDialogue>();
            string contenu = texte.Trim();
            if (contenu.Length > 500) contenu = contenu.Substring(0, 500);
            SouvenirsDialogues.Add(new SouvenirDialogue { Jour = jour, Role = role, Texte = contenu, SceneId = sceneId });
        }
        [OptionalField] public int TemperamentModCode;
        public TemperamentMod Temperament
        {
            get
            {
                if (TemperamentModCode >= 1 && TemperamentModCode <= 3) return (TemperamentMod)(TemperamentModCode - 1);
                uint h = 2166136261;
                foreach (char c in (Identifiant ?? "").ToUpperInvariant()) h = unchecked((h ^ (uint)c) * 16777619);
                return (TemperamentMod)(h % 3);
            }
        }
        public void ReglerTemperament(TemperamentMod choix)
        {
            if (!Enum.IsDefined(typeof(TemperamentMod), choix)) throw new ArgumentOutOfRangeException("choix");
            TemperamentModCode = (int)choix + 1;
        }
        public int AmbianceCreche { get { return AmbianceCrecheInitialisee ? Math.Max(0, Math.Min(100, AmbianceCrecheMod)) : 50; } }

        public int BienEtre { get { return BienEtreInitialise ? Math.Max(0, Math.Min(100, BienEtreMod)) : 50; } }

        public bool Eligible { get { return MajoriteConfirmee && Age >= 18 && !String.IsNullOrWhiteSpace(Identifiant); } }
        public bool Enceinte { get { return DateDebutGrossesse >= 0; } }
        public int JoursRestants(int jour) { return Enceinte ? (int)Math.Max(0L, Math.Min(10L, 10L - ((long)jour - DateDebutGrossesse))) : 0; }
        public bool EnConvalescence(int jour) { return DernierAccouchement >= 0 && jour >= DernierAccouchement && (long)jour < (long)DernierAccouchement + 2; }
        public bool EnLactation(int jour) { return DernierAccouchement >= 0 && jour >= DernierAccouchement && (long)jour < (long)DernierAccouchement + 5; }
        public bool EnPauseFertilite(int jour) { return DernierAccouchement >= 0 && jour >= DernierAccouchement && (long)jour < (long)DernierAccouchement + 5; }
    }

    public enum TemperamentMod { Reservee, Directe, Optimiste }
    public enum ChoixNaissance { Creche, Placement }
    public enum Protection { Inconnue = 0, Utilisee = 1, Absente = 2 }
    public enum EtatResultat { Desactive, Ineligible, PasEvenement, ProtectionInconnue, DejaEnceinte, PeriodeDeRepos, AucunEffet, Grossesse }

    public sealed class ResumeSuivi
    {
        public int Personnages, Grossesses, Demos, Convalescences, Lactations;
        public long EnfantsCreche, EnfantsPlaces, Cocktails;
    }

    [Serializable]
    public sealed class EtatPartie
    {
        public bool Actif;
        // Intrigues fictives : champs facultatifs pour les anciennes parties.
        [OptionalField] public List<ClientIntrigue> ClientsIntrigues;
        [OptionalField] public List<IncidentIntrigue> IncidentsIntrigues;
        [OptionalField] public List<SavoirIntrigue> SavoirsIntrigues;
        [OptionalField] public List<DossierIntrigue> DossiersIntrigues;
        [OptionalField] public List<DilemmeGrossesse> Dilemmes;
        [OptionalField] public int DerniereSoireeIntrigueCode;
        // Opt-in séparé, désactivé pour les parties existantes.
        [OptionalField] public bool BonusRevenusActif;
        // Bilan de la dernière soirée : code = jour de vente + 1, 0 = aucune vente.
        [OptionalField] public int JourVentesCocktailsCode;
        [OptionalField] public int NombreCocktailsSoir;
        [OptionalField] public int RecettesCocktailsSoir;
        [OptionalField] public bool MontantBonusConfigure;
        [OptionalField] public int MontantBonusEnregistre;
        public int MontantBonus { get { return 100; } }
        // Ne pas appliquer silencieusement un nouveau montant réel aux anciennes parties.
        public bool AncienBonusDifferent { get { return MontantBonusConfigure && MontantBonusEnregistre != MontantBonus; } }
        public void ReglerMontantBonus(int montant)
        {
            if (montant < 0 || montant > 10000) throw new ArgumentOutOfRangeException("montant");
            MontantBonusEnregistre = montant;
            MontantBonusConfigure = true;
        }
        // Pour les anciennes sauvegardes : l'absence du drapeau conserve les valeurs historiques.
        [OptionalField] public bool ProbabilitesConfigurees;
        [OptionalField] public int ProbabiliteSansPilulePoints;
        [OptionalField] public int ProbabiliteAvecPilulePoints;
        public int PointsSansPilule { get { return 2000; } }
        public int PointsAvecPilule { get { return 50; } }
        // Un point vaut 0,01 %. La pilule reste dans une fourchette faible (0 à 5 %).
        public void ReglerProbabilites(int sans, int avec)
        {
            if (sans < 0 || sans > 10000 || avec < 0 || avec > 500) throw new ArgumentOutOfRangeException();
            ProbabilitesConfigurees = true;
            ProbabiliteSansPilulePoints = sans;
            ProbabiliteAvecPilulePoints = avec;
        }
        // Tarif provisoire ; l'éventuel prélèvement réel utilise un opt-in séparé.
        [OptionalField] public bool TarifCrecheConfigure;
        [OptionalField] public int TarifCrecheMontant;
        public int TarifCreche { get { return 50; } }
        public bool AncienTarifDifferent { get { return TarifCrecheConfigure && TarifCrecheMontant != TarifCreche; } }
        public void ReglerTarifCreche(int montant)
        {
            if (montant < 0 || montant > 10000) throw new ArgumentOutOfRangeException("montant");
            TarifCrecheMontant = montant;
            TarifCrecheConfigure = true;
        }
        // Uniquement les profils revalidés : signale les données ambiguës plutôt que compter deux fois.
        public long EstimerCoutCreche(IList<ProfilJeu> profils)
        {
            if (profils == null) throw new ArgumentNullException("profils");
            if (Personnages == null) return 0;
            long enfants = 0;
            var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ProfilJeu profil in profils)
            {
                if (profil == null || String.IsNullOrWhiteSpace(profil.Dossier)) continue;
                if (!vus.Add(profil.Dossier)) throw new InvalidOperationException("Profils de crèche en double.");
                if (profil.Age < 18) continue;
                PersonnageEtat trouve = null;
                foreach (PersonnageEtat p in Personnages)
                {
                    if (p == null || !String.Equals(p.Identifiant, profil.Dossier, StringComparison.OrdinalIgnoreCase)) continue;
                    if (trouve != null) throw new InvalidOperationException("Données de crèche en double.");
                    trouve = p;
                }
                if (trouve != null && trouve.Eligible)
                {
                    if (trouve.BebeCreche < 0) throw new InvalidOperationException("Nombre d'enfants invalide.");
                    enfants = checked(enfants + trouve.BebeCreche);
                }
            }
            return checked(enfants * TarifCreche);
        }
        // Comptabilité simulée : ne touche pas à l'argent natif du jeu.
        [OptionalField] public int JourBudgetCrecheCode;
        [OptionalField] public long CoutCumuleCrecheSimule;
        [OptionalField] public int JoursComptabilisesCreche;
        [OptionalField] public int JourBudgetComptabiliseCode;
        [OptionalField] public long DernierCoutCrecheSimule;
        [OptionalField] public long CoutEvenementsCrecheSimule;
        // Champs conservés pour lire les anciennes sauvegardes, sans effet sur le forfait automatique.
        [OptionalField] public bool FraisReelsCrecheActifs;
        [OptionalField] public int VersionTarifReelCreche;
        [OptionalField] public int JourFraisReelsCrecheCode;
        [OptionalField] public long FraisCrechePreleves;
        [OptionalField] public long FraisCrecheNonPreleves;

        // Une seule journée consécutive observée à la fois. Ne reconstruit jamais les jours manqués.
        public bool ComptabiliserCreche(int jour, IList<ProfilJeu> profils)
        {
            if (jour < 0 || jour == Int32.MaxValue) throw new ArgumentOutOfRangeException("jour");
            if (profils == null) throw new ArgumentNullException("profils");
            if (DernierJour >= 0 && jour < DernierJour) throw new InvalidOperationException("Jour de jeu antérieur au suivi enregistré.");
            int code = jour + 1;
            if (JourBudgetCrecheCode < 0 || CoutCumuleCrecheSimule < 0 || JoursComptabilisesCreche < 0 || DernierCoutCrecheSimule < 0)
                throw new InvalidOperationException("Comptabilité de crèche invalide.");
            if (JourBudgetCrecheCode > code) throw new InvalidOperationException("Jour de comptabilité antérieur : rechargez la partie associée.");
            if (JourBudgetCrecheCode == code) return false;
            if (!Actif || JourBudgetCrecheCode == 0 || code - JourBudgetCrecheCode != 1)
            {
                JourBudgetCrecheCode = code;
                DernierCoutCrecheSimule = 0;
                return false;
            }
            long cout = EstimerCoutCreche(profils);
            long total = checked(CoutCumuleCrecheSimule + cout);
            int jours = checked(JoursComptabilisesCreche + 1);
            CoutCumuleCrecheSimule = total;
            DernierCoutCrecheSimule = cout;
            JoursComptabilisesCreche = jours;
            JourBudgetComptabiliseCode = code;
            JourBudgetCrecheCode = code;
            return true;
        }

        // Transfert individuel entre les deux compteurs du mod, après confirmation du joueur.
        // Les enfants ne sont pas encore des entités individuelles dans le jeu.
        public bool DeplacerEnfant(IList<ProfilJeu> profils, string dossier, ChoixNaissance destination)
        {
            if (!Actif || profils == null || Personnages == null || String.IsNullOrWhiteSpace(dossier) ||
                !Enum.IsDefined(typeof(ChoixNaissance), destination)) return false;
            int profilsTrouves = 0;
            foreach (ProfilJeu profil in profils)
                if (profil != null && String.Equals(profil.Dossier, dossier, StringComparison.OrdinalIgnoreCase))
                {
                    if (profil.Age < 18) return false;
                    profilsTrouves++;
                }
            if (profilsTrouves != 1) return false;
            PersonnageEtat personne = null;
            foreach (PersonnageEtat item in Personnages)
            {
                if (item == null || !String.Equals(item.Identifiant, dossier, StringComparison.OrdinalIgnoreCase)) continue;
                if (personne != null) return false;
                personne = item;
            }
            if (personne == null || !personne.Eligible || personne.TransfertsEnfants < 0 || personne.TransfertsEnfants == Int32.MaxValue ||
                personne.BebeCreche < 0 || personne.BebePlaces < 0) return false;
            if (destination == ChoixNaissance.Creche)
            {
                if (personne.BebePlaces == 0 || personne.BebeCreche == Int32.MaxValue) return false;
                personne.BebePlaces--;
                personne.BebeCreche++;
            }
            else
            {
                if (personne.BebeCreche == 0 || personne.BebePlaces == Int32.MaxValue) return false;
                // Ne pas rendre une décision de crèche en attente impossible à résoudre.
                if (personne.BebeCreche == 1 && Alertes != null)
                    foreach (Notification alerte in Alertes)
                        if (alerte != null && alerte.Cle != null && alerte.Cle.StartsWith("creche:", StringComparison.Ordinal) &&
                            alerte.TypeCreche >= 1 && alerte.TypeCreche <= 4 && alerte.ChoixCreche == 0 &&
                            String.Equals(alerte.Personnage, dossier, StringComparison.OrdinalIgnoreCase)) return false;
                personne.BebeCreche--;
                personne.BebePlaces++;
            }
            personne.TransfertsEnfants++;
            return true;
        }

        public int DernierJour = -1;
        public List<PersonnageEtat> Personnages = new List<PersonnageEtat>();
        public List<Notification> Alertes = new List<Notification>();

        // Synthèse sans modification, limitée aux profils revalidés et uniques.
        public ResumeSuivi Resumer(IList<ProfilJeu> profils, int jour)
        {
            if (profils == null) throw new ArgumentNullException("profils");
            if (jour < 0) throw new ArgumentOutOfRangeException("jour");
            var resume = new ResumeSuivi();
            var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ProfilJeu profil in profils)
            {
                if (profil == null || String.IsNullOrWhiteSpace(profil.Dossier)) continue;
                if (!vus.Add(profil.Dossier)) throw new InvalidOperationException("Profils de suivi en double.");
                if (profil.Age < 18) continue;
                resume.Personnages++;
                PersonnageEtat trouve = null;
                if (Personnages != null)
                    foreach (PersonnageEtat item in Personnages)
                    {
                        if (item == null || !String.Equals(item.Identifiant, profil.Dossier, StringComparison.OrdinalIgnoreCase)) continue;
                        if (trouve != null) throw new InvalidOperationException("Données de suivi en double.");
                        trouve = item;
                    }
                if (trouve == null || !trouve.Eligible) continue;
                if (trouve.BebeCreche < 0 || trouve.BebePlaces < 0 || trouve.CocktailsPrepares < 0) throw new InvalidOperationException("Statistiques de suivi invalides.");
                if (trouve.Enceinte && jour >= trouve.DateDebutGrossesse) { if (trouve.GrossesseTest) resume.Demos++; else resume.Grossesses++; }
                if (trouve.EnConvalescence(jour)) resume.Convalescences++;
                if (trouve.EnLactation(jour)) resume.Lactations++;
                resume.EnfantsCreche = checked(resume.EnfantsCreche + trouve.BebeCreche);
                resume.EnfantsPlaces = checked(resume.EnfantsPlaces + trouve.BebePlaces);
                resume.Cocktails = checked(resume.Cocktails + trouve.CocktailsPrepares);
            }
            return resume;
        }

        // Mode d'essai manuel : aucune interaction du jeu n'est interprétée.
        public bool CommencerTest(PersonnageEtat p, int jour)
        {
            if (p == null || !p.Eligible || p.Enceinte || jour < 0 || p.NumeroGrossesse < 0 || p.NumeroGrossesse == Int32.MaxValue) return false;
            p.NumeroGrossesse++;
            p.DateDebutGrossesse = jour;
            p.GrossesseTest = true;
            return true;
        }

        public bool EffacerTest(PersonnageEtat p)
        {
            if (p == null || !p.Eligible || !p.GrossesseTest) return false;
            string suffixe = CleGrossesse(p, p.DateDebutGrossesse);
            if (Alertes != null)
                Alertes.RemoveAll(a => a != null && (a.Cle == "test-debut:" + suffixe || a.Cle == "test-echeance:" + suffixe));
            p.DateDebutGrossesse = -1;
            p.GrossesseTest = false;
            return true;
        }

        // Le tirage [0,1) est fourni par l'appelant, ce qui rend les tests reproductibles.
        // Aucun evenement ne doit etre envoye sans confirmation par l'adaptateur du jeu.
        public EtatResultat EnregistrerEvenement(PersonnageEtat p, int jour, bool compatibleConfirme,
            Protection protection, double probaSans, double probaPilule, double tirage)
        {
            if (jour < 0 || tirage < 0 || tirage >= 1 || Double.IsNaN(tirage)) throw new ArgumentOutOfRangeException();
            if (probaSans < 0 || probaSans > 1 || Double.IsNaN(probaSans)) throw new ArgumentOutOfRangeException("probaSans");
            if (probaPilule < 0 || probaPilule > 1 || Double.IsNaN(probaPilule)) throw new ArgumentOutOfRangeException("probaPilule");
            if (!Actif) return EtatResultat.Desactive;
            if (DernierJour >= 0 && jour < DernierJour) return EtatResultat.Ineligible;
            if (p == null || !p.Eligible) return EtatResultat.Ineligible;
            if (!compatibleConfirme || protection == Protection.Utilisee) return EtatResultat.PasEvenement;
            if (protection != Protection.Absente) return EtatResultat.ProtectionInconnue;
            if (p.Enceinte) return EtatResultat.DejaEnceinte;
            if (p.EnPauseFertilite(jour)) return EtatResultat.PeriodeDeRepos;
            if (tirage >= (p.Contraception ? probaPilule : probaSans)) return EtatResultat.AucunEffet;
            if (p.NumeroGrossesse < 0 || p.NumeroGrossesse == Int32.MaxValue) return EtatResultat.Ineligible;
            p.NumeroGrossesse++;
            p.DateDebutGrossesse = jour;
            p.GrossesseTest = false;
            return EtatResultat.Grossesse;
        }

        // Aucun cout ni recompense n'est preleve ici. Le resultat du passage des jours doit
        // etre sauvegarde avec la partie avant de relier cette methode au gameplay.
        public void AvancerAuJour(int jour)
        {
            if (jour < 0) throw new ArgumentOutOfRangeException("jour");
            if (DernierJour >= 0 && jour < DernierJour) throw new InvalidOperationException("Chargement plus ancien : restaurer l'etat du meme emplacement.");
            DernierJour = jour;
        }

        // Les anciennes données utilisent la clé historique sans numéro.
        public static string CleGrossesse(PersonnageEtat personne, int debut)
        {
            if (personne == null || String.IsNullOrWhiteSpace(personne.Identifiant) || personne.NumeroGrossesse < 0)
                throw new ArgumentException("Identité de grossesse invalide.");
            return personne.Identifiant + ":" + debut + (personne.NumeroGrossesse == 0 ? "" : "#" + personne.NumeroGrossesse);
        }

        // Préférence fictive stable du mod : ne prétend pas lire la personnalité native.
        public static ChoixNaissance PreferenceNaissance(string identifiant)
        {
            if (String.IsNullOrWhiteSpace(identifiant)) throw new ArgumentException("Identifiant requis.");
            uint hash = 2166136261;
            foreach (char c in identifiant.ToUpperInvariant()) hash = unchecked((hash ^ (uint)c) * 16777619);
            return (hash & 1) == 0 ? ChoixNaissance.Creche : ChoixNaissance.Placement;
        }

        public static int VariationBienEtreNaissance(PersonnageEtat p, ChoixNaissance choix)
        {
            if (p == null || !p.Eligible || !Enum.IsDefined(typeof(ChoixNaissance), choix)) throw new ArgumentException("Choix ou personnage non valide.");
            return choix == PreferenceNaissance(p.Identifiant) ? 5 : -5;
        }

        public bool EnregistrerNaissance(PersonnageEtat p, int jour, ChoixNaissance choix, int nombreEnfants)
        {
            if (!Actif || p == null || !p.Eligible || !p.Enceinte || p.GrossesseTest || (long)jour < (long)p.DateDebutGrossesse + 10) return false;
            if (nombreEnfants < 1 || nombreEnfants > 2) throw new ArgumentOutOfRangeException("nombreEnfants");
            if (!Enum.IsDefined(typeof(ChoixNaissance), choix)) throw new ArgumentOutOfRangeException("choix");
            if (p.Naissances < 0 || p.BebeCreche < 0 || p.BebePlaces < 0 || p.Naissances > Int32.MaxValue - nombreEnfants ||
                (choix == ChoixNaissance.Creche && p.BebeCreche > Int32.MaxValue - nombreEnfants) ||
                (choix == ChoixNaissance.Placement && p.BebePlaces > Int32.MaxValue - nombreEnfants)) return false;
            // Préparer les données avant les mutations ; les anciennes naissances ne sont pas inventées.
            if (p.HistoriqueNaissances == null) p.HistoriqueNaissances = new List<NaissanceArchive>();
            var archive = new NaissanceArchive { Jour = jour, Enfants = nombreEnfants, ChoixInitial = choix };
            int ancienBienEtre = p.BienEtre;
            int nouveauBienEtre = Math.Max(0, Math.Min(100, ancienBienEtre + VariationBienEtreNaissance(p, choix)));
            p.BienEtreMod = nouveauBienEtre;
            p.BienEtreInitialise = true;
            p.DateDebutGrossesse = -1;
            p.DernierAccouchement = jour;
            p.Naissances += nombreEnfants;
            p.HistoriqueNaissances.Add(archive);
            if (choix == ChoixNaissance.Creche) p.BebeCreche += nombreEnfants;
            else p.BebePlaces += nombreEnfants;
            if (Alertes == null) Alertes = new List<Notification>();
            Alertes.Add(new Notification {
                Cle = "naissance:" + p.Identifiant + ":" + jour,
                Personnage = p.Identifiant,
                Jour = jour,
                Texte = "Naissance enregistrée dans le mod : " + nombreEnfants + " enfant(s), " +
                    (choix == ChoixNaissance.Creche ? "crèche" : "placement") + ". Lactation : cinq jours ; récupération : deux jours. Aucun frais appliqué. " +
                    "Bien-être du mod : " + (nouveauBienEtre - ancienBienEtre >= 0 ? "+" : "") + (nouveauBienEtre - ancienBienEtre) + "."
            });
            p.AjouterSouvenir(jour, "decision", "Naissance confirmée ; choix : " + (choix == ChoixNaissance.Creche ? "crèche" : "placement") + ".");
            return true;
        }

        // Soutien volontaire individuel : temps et bien-être du mod uniquement.
        public bool PeutSoutenir(PersonnageEtat p, int jour)
        {
            return Actif && p != null && p.Eligible && p.Enceinte && !p.GrossesseTest && jour >= p.DateDebutGrossesse && jour < Int32.MaxValue &&
                p.DernierSoutienCode >= 0 && p.DernierSoutienCode < jour + 1 && p.TempsSoutienMod >= 0 && p.TempsSoutienMod < Int32.MaxValue && p.BienEtre < 100;
        }
        public bool Soutenir(PersonnageEtat p, int jour)
        {
            if (!PeutSoutenir(p, jour)) return false;
            p.BienEtreMod = Math.Min(100, p.BienEtre + 5);
            p.BienEtreInitialise = true;
            p.DernierSoutienCode = jour + 1;
            p.TempsSoutienMod++;
            p.AjouterSouvenir(jour, "decision", "Le joueur a proposé son soutien.");
            return true;
        }

        // Résultat tiré par l'appelant au moment de la confirmation, pas au rendu de l'interface.
        public bool EnregistrerNaissanceDetaillee(PersonnageEtat p, int jour, ChoixNaissance choix, int filles, int garcons)
        {
            if (filles < 0 || garcons < 0 || filles > 2 || garcons > 2 || filles + garcons < 1 || filles + garcons > 2)
                throw new ArgumentOutOfRangeException("filles");
            int nombre = filles + garcons;
            if (p == null || p.NaissancesFilles < 0 || p.NaissancesGarcons < 0 || p.GrossessesJumelles < 0 ||
                p.NaissancesFilles > Int32.MaxValue - filles || p.NaissancesGarcons > Int32.MaxValue - garcons ||
                (nombre == 2 && p.GrossessesJumelles == Int32.MaxValue)) return false;
            if (!EnregistrerNaissance(p, jour, choix, nombre)) return false;
            NaissanceArchive archive = p.HistoriqueNaissances[p.HistoriqueNaissances.Count - 1];
            archive.Filles = filles;
            archive.Garcons = garcons;
            archive.SexeDetaille = true;
            p.NaissancesFilles += filles;
            p.NaissancesGarcons += garcons;
            if (nombre == 2) p.GrossessesJumelles++;
            Alertes[Alertes.Count - 1].Texte += " Détail : " + filles + " fille(s), " + garcons + " garçon(s)" + (nombre == 2 ? " (jumeaux)." : ".");
            return true;
        }

        public bool PeutCollecterLait(PersonnageEtat p, int jour)
        {
            return Actif && p != null && p.Eligible && jour >= 0 && jour < Int32.MaxValue && p.EnLactation(jour) &&
                p.LaitCollecte >= 0 && p.LaitCollecte < 5 && p.DerniereCollecteCodee >= 0 && p.DerniereCollecteCodee < jour + 1;
        }

        // Une unité par jour actif, au maximum cinq unités en réserve.
        // Aucun inventaire ou argent du jeu n'est modifié.
        public bool CollecterLait(PersonnageEtat p, int jour)
        {
            if (!PeutCollecterLait(p, jour)) return false;
            p.LaitCollecte++;
            p.DerniereCollecteCodee = jour + 1;
            return true;
        }

        // Une unité de lait donne un cocktail stocké dans le mod ; la vente est séparée.
        public bool PreparerCocktail(PersonnageEtat p)
        {
            if (!Actif || p == null || !p.Eligible || p.LaitCollecte <= 0 || p.CocktailsPrepares < 0 || p.CocktailsPrepares == Int32.MaxValue) return false;
            p.LaitCollecte--;
            p.CocktailsPrepares++;
            return true;
        }

        public bool Interrompre(PersonnageEtat p, int jour)
        {
            if (!Actif || p == null || !p.Eligible || !p.Enceinte || p.GrossesseTest ||
                jour < p.DateDebutGrossesse || p.NumeroGrossesse < 0 || p.Interruptions < 0 || p.Interruptions == Int32.MaxValue) return false;
            int debut = p.DateDebutGrossesse;
            p.DateDebutGrossesse = -1;
            p.Interruptions++;
            if (Alertes == null) Alertes = new List<Notification>();
            Alertes.Add(new Notification {
                Cle = "interruption:" + CleGrossesse(p, debut),
                Personnage = p.Identifiant,
                Jour = jour,
                Texte = "Interruption enregistrée dans le mod. Aucun coût ni effet sur le bien-être du jeu n'est encore appliqué. Sauvegardez."
            });
            p.AjouterSouvenir(jour, "decision", "Interruption confirmée dans le mod.");
            return true;
        }
    }
}
