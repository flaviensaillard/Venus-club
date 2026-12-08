using System;
using System.Collections.Generic;
using System.Reflection;

namespace VenusMod
{
    // Bonus limité aux services terminés confirmés par le pont d'interactions.
    // Ne modifie pas l'afflux de clients ni les données de personnages.
    public sealed class BonusRevenusJeu : IEncaissementProtection, IDepenseAide
    {
        private readonly FieldInfo argent, revenus, depenses;
        private readonly MethodInfo gagner, depenser;
        public bool Disponible { get; private set; }
        public bool DepenseDisponible { get { return Disponible && depenses != null && depenses.FieldType == typeof(int) && depenser != null && depenser.ReturnType == typeof(void); } }
        public BonusRevenusJeu(Type club)
        {
            if (club == null) throw new ArgumentNullException("club");
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            argent = club.GetField("money", flags);
            revenus = club.GetField("moneyEarned", flags);
            gagner = club.GetMethod("EarnMoney", flags, null, new[] { typeof(int) }, null);
            depenses = club.GetField("moneySpent", flags);
            depenser = club.GetMethod("SpendMoney", flags, null, new[] { typeof(int) }, null);
            if (argent == null || argent.FieldType != typeof(int) || revenus == null || revenus.FieldType != typeof(int) ||
                gagner == null || gagner.ReturnType != typeof(void)) throw new InvalidOperationException("Économie du jeu incompatible.");
            Disponible = true;
        }

        private bool Encaisser(int montant)
        {
            if (!Disponible || montant <= 0) return false;
            try
            {
                int solde = (int)argent.GetValue(null), total = (int)revenus.GetValue(null);
                if (solde > Int32.MaxValue - montant || total > Int32.MaxValue - montant) return false;
                gagner.Invoke(null, new object[] { montant });
                if ((int)argent.GetValue(null) != solde + montant || (int)revenus.GetValue(null) != total + montant)
                    throw new InvalidOperationException("Résultat économique inattendu.");
                return true;
            }
            catch
            {
                // Une exception peut survenir après une mutation partielle : ne jamais réessayer automatiquement.
                Disponible = false;
                throw;
            }
        }

        // Réservé au pont transactionnel après confirmation explicite dans la scène.
        public bool EncaisserProtection() { return Encaisser(TransactionProtection.Montant); }

        public bool DisponibleAide { get { return DepenseDisponible; } }
        // Transfert entre les deux économies natives : compte du club et compte de la fille.
        // Un échec après la première mutation est incertain et suspend le pont.
        public bool VerserAide(object personne)
        {
            if (!DepenseDisponible || personne == null) return false;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type type = personne.GetType();
            var lire = type.GetMethod("GetMoney", flags, null, Type.EmptyTypes, null);
            var ajouter = type.GetMethod("AddToMoney", flags, null, new[] { typeof(int) }, null);
            if (lire == null || lire.ReturnType != typeof(int) || ajouter == null || ajouter.ReturnType != typeof(void)) return false;
            int avant;
            try { avant = (int)lire.Invoke(personne, null); }
            catch { return false; }
            if (avant < 0 || avant > Int32.MaxValue - TransactionAide.Montant) return false;
            if (!Debiter(TransactionAide.Montant)) return false;
            try
            {
                ajouter.Invoke(personne, new object[] { TransactionAide.Montant });
                if ((int)lire.Invoke(personne, null) != avant + TransactionAide.Montant) throw new InvalidOperationException("Crédit du personnage non confirmé.");
                return true;
            }
            catch { Disponible = false; throw; }
        }

        // Les frais sont prélevés sur le compte natif de la fille et versés au club.
        public bool PreleverDette(object personne)
        {
            if (!Disponible || personne == null) return false;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type type = personne.GetType();
            var lire = type.GetMethod("GetMoney", flags, null, Type.EmptyTypes, null);
            var payer = type.GetMethod("Spend", flags, null, new[] { typeof(int) }, null);
            if (lire == null || lire.ReturnType != typeof(int) || payer == null || payer.ReturnType != typeof(void)) return false;
            int avant, solde, total;
            try { avant = (int)lire.Invoke(personne, null); solde = (int)argent.GetValue(null); total = (int)revenus.GetValue(null); }
            catch { return false; }
            int montant = TransactionAide.Montant;
            if (avant < montant || solde < 0 || solde > Int32.MaxValue - montant || total < 0 || total > Int32.MaxValue - montant) return false;
            try
            {
                payer.Invoke(personne, new object[] { montant });
                if ((int)lire.Invoke(personne, null) != avant - montant) throw new InvalidOperationException("Débit du personnage non confirmé.");
                if (!Encaisser(montant)) throw new InvalidOperationException("Crédit du club non confirmé.");
                return true;
            }
            catch { Disponible = false; throw; }
        }

        // Ne permet jamais un solde négatif ; une anomalie bloque toute l'économie du mod.
        internal bool Debiter(int montant)
        {
            if (!DepenseDisponible || montant <= 0) return false;
            try
            {
                int solde = (int)argent.GetValue(null), total = (int)depenses.GetValue(null);
                if (solde < montant || total < 0 || total > Int32.MaxValue - montant) return false;
                depenser.Invoke(null, new object[] { montant });
                if ((int)argent.GetValue(null) != solde - montant || (int)depenses.GetValue(null) != total + montant)
                    throw new InvalidOperationException("Résultat du prélèvement inattendu.");
                return true;
            }
            catch { Disponible = false; throw; }
        }

        private static PersonnageEtat TrouverPersonne(EtatPartie etat, IList<ProfilJeu> profils, object source)
        {
            if (etat == null || !etat.Actif || !etat.BonusRevenusActif || profils == null || source == null || etat.Personnages == null) return null;
            ProfilJeu profil = null;
            foreach (ProfilJeu candidat in profils)
            {
                if (candidat == null || !Object.ReferenceEquals(candidat.Source, source)) continue;
                if (profil != null) return null;
                profil = candidat;
            }
            if (profil == null || profil.Age < 18 || String.IsNullOrWhiteSpace(profil.Dossier)) return null;
            int nombreProfils = 0;
            foreach (ProfilJeu candidat in profils)
                if (candidat != null && String.Equals(candidat.Dossier, profil.Dossier, StringComparison.OrdinalIgnoreCase)) nombreProfils++;
            if (nombreProfils != 1) return null;
            PersonnageEtat personne = null;
            foreach (PersonnageEtat candidat in etat.Personnages)
            {
                if (candidat == null || !String.Equals(candidat.Identifiant, profil.Dossier, StringComparison.OrdinalIgnoreCase)) continue;
                if (personne != null) return null;
                personne = candidat;
            }
            return personne != null && personne.Eligible ? personne : null;
        }

        // Encaisse un cocktail confirmé à la fois ; aucun client n’est simulé.
        public bool VendreCocktail(EtatPartie etat, IList<ProfilJeu> profils, object source, string dossierAttendu, int montant)
        {
            PersonnageEtat personne = TrouverPersonne(etat, profils, source);
            if (personne == null || String.IsNullOrWhiteSpace(dossierAttendu) ||
                !String.Equals(personne.Identifiant, dossierAttendu, StringComparison.OrdinalIgnoreCase) || personne.CocktailsPrepares <= 0) return false;
            if (!Encaisser(montant)) return false;
            personne.CocktailsPrepares--;
            return true;
        }

        public bool VerserPourService(EtatPartie etat, IList<ProfilJeu> profils, object source, int jour, Protection protection, int montant)
        {
            if (etat == null || jour < 0 || (etat.DernierJour >= 0 && jour < etat.DernierJour) ||
                (protection != Protection.Absente && protection != Protection.Utilisee)) return false;
            PersonnageEtat personne = TrouverPersonne(etat, profils, source);
            if (personne == null) return false;
            bool grossesseReelle = personne.Enceinte && !personne.GrossesseTest && jour >= personne.DateDebutGrossesse;
            if (!grossesseReelle && !personne.EnLactation(jour)) return false;
            return Encaisser(montant);
        }
    }

    // Se base uniquement sur le compte à rebours du jeu : une pause ne déclenche rien.
    public sealed class HorlogeVentesSoiree
    {
        private object scene;
        private float precedent, ecoule;
        private bool initialise;
        public void Effacer() { scene = null; initialise = false; ecoule = 0; }
        public bool Avancer(object instance, float restant)
        {
            if (instance == null || Single.IsNaN(restant) || Single.IsInfinity(restant) || restant <= 0) { Effacer(); return false; }
            if (!Object.ReferenceEquals(scene, instance) || !initialise || restant > precedent)
            {
                scene = instance; precedent = restant; ecoule = 0; initialise = true; return false;
            }
            float delta = precedent - restant;
            precedent = restant;
            if (delta <= 0) return false;
            ecoule += delta;
            if (ecoule < 30f) return false;
            // Ne jamais rattraper en rafale après un saut ou un gel du jeu.
            ecoule = 0;
            return true;
        }
    }

    public static class VentesAutomatiques
    {
        public const int PrixCocktail = 150;
        public static bool VendreUneFois(EtatPartie etat, IList<ProfilJeu> profils, BonusRevenusJeu economie, int jour)
        {
            if (etat == null || profils == null || economie == null || !etat.Actif || !etat.BonusRevenusActif || jour < 0 || jour == Int32.MaxValue ||
                (etat.DernierJour >= 0 && jour < etat.DernierJour)) return false;
            int code = jour + 1;
            if (etat.JourVentesCocktailsCode < 0 || etat.JourVentesCocktailsCode > code) return false;
            int nombre = etat.JourVentesCocktailsCode == code ? etat.NombreCocktailsSoir : 0;
            int recettes = etat.JourVentesCocktailsCode == code ? etat.RecettesCocktailsSoir : 0;
            if (nombre < 0 || nombre == Int32.MaxValue || recettes < 0 || recettes > Int32.MaxValue - PrixCocktail) return false;
            foreach (ProfilJeu profil in profils)
            {
                if (profil == null || profil.Source == null || String.IsNullOrWhiteSpace(profil.Dossier)) continue;
                if (!economie.VendreCocktail(etat, profils, profil.Source, profil.Dossier, PrixCocktail)) continue;
                etat.JourVentesCocktailsCode = code;
                etat.NombreCocktailsSoir = nombre + 1;
                etat.RecettesCocktailsSoir = recettes + PrixCocktail;
                return true;
            }
            return false;
        }

        // Le jeu incrémente le jour avant de présenter le rapport du club.
        public static string CompleterRapport(string rapport, EtatPartie etat, int jourCourant)
        {
            const string marqueur = "[Venus] Cocktails vendus : ";
            if (etat == null || jourCourant <= 0 || etat.JourVentesCocktailsCode != jourCourant ||
                etat.NombreCocktailsSoir <= 0 || etat.RecettesCocktailsSoir < 0) return rapport;
            if (rapport != null && rapport.IndexOf(marqueur, StringComparison.Ordinal) >= 0) return rapport;
            return (rapport ?? "") + "\n" + marqueur + etat.NombreCocktailsSoir +
                " ; recettes : " + etat.RecettesCocktailsSoir + ".\n";
        }
    }

    public enum ResultatFraisCreche { NonApplicable, Preleve, NonPreleve }

    public static class FraisReelsCreche
    {
        // À appeler seulement après comptabilisation d'un nouveau jour consécutif.
        // Les montants non prélevés sont historiques, sans rattrapage automatique.
        public static ResultatFraisCreche Prelever(EtatPartie etat, BonusRevenusJeu economie, int jour, IList<ProfilJeu> profils)
        {
            if (etat == null || economie == null || profils == null || !etat.Actif || jour < 0 || jour == Int32.MaxValue ||
                (etat.DernierJour >= 0 && jour < etat.DernierJour))
                return ResultatFraisCreche.NonApplicable;
            int code = jour + 1;
            if (etat.JourBudgetCrecheCode != code || etat.JourBudgetComptabiliseCode != code || etat.JoursComptabilisesCreche <= 0 || etat.JourFraisReelsCrecheCode >= code ||
                etat.JourFraisReelsCrecheCode < 0 || etat.DernierCoutCrecheSimule < 0 || etat.FraisCrechePreleves < 0 || etat.FraisCrecheNonPreleves < 0)
                return ResultatFraisCreche.NonApplicable;
            // Ne jamais débiter un ancien montant si la crèche est désormais vide.
            long montant = etat.EstimerCoutCreche(profils);
            if (montant != etat.DernierCoutCrecheSimule) return ResultatFraisCreche.NonApplicable;
            long totalPaye = checked(etat.FraisCrechePreleves + montant);
            long totalIgnore = checked(etat.FraisCrecheNonPreleves + montant);
            // Marquer avant l'appel : aucune seconde tentative dans cette session en cas d'exception.
            etat.JourFraisReelsCrecheCode = code;
            if (montant == 0) return ResultatFraisCreche.NonApplicable;
            if (montant <= Int32.MaxValue && economie.Debiter((int)montant))
            {
                etat.FraisCrechePreleves = totalPaye;
                return ResultatFraisCreche.Preleve;
            }
            etat.FraisCrecheNonPreleves = totalIgnore;
            return ResultatFraisCreche.NonPreleve;
        }
    }

    public static class GestionEvenements
    {
        // L'adaptateur Unity doit fournir un événement terminé, lié au même objet
        // de personnage, et une liste d'adultes revalidée à cet instant.
        public static EtatResultat Traiter(EtatPartie etat, IList<ProfilJeu> profils, object source, int jour,
            Protection protection, double probaSans, double probaPilule, double tirage)
        {
            if (etat == null || !etat.Actif) return EtatResultat.Desactive;
            if (jour < 0 || (etat.DernierJour >= 0 && jour < etat.DernierJour)) return EtatResultat.Ineligible;
            if (profils == null || source == null) return EtatResultat.Ineligible;
            ProfilJeu profil = null;
            foreach (ProfilJeu candidat in profils)
            {
                if (candidat == null || !Object.ReferenceEquals(candidat.Source, source)) continue;
                if (profil != null) return EtatResultat.Ineligible;
                profil = candidat;
            }
            if (profil == null || profil.Age < 18 || String.IsNullOrWhiteSpace(profil.Dossier)) return EtatResultat.Ineligible;
            int dossiers = 0;
            foreach (ProfilJeu candidat in profils)
                if (candidat != null && String.Equals(candidat.Dossier, profil.Dossier, StringComparison.OrdinalIgnoreCase)) dossiers++;
            if (dossiers != 1) return EtatResultat.Ineligible;
            if (etat.Personnages == null) etat.Personnages = new List<PersonnageEtat>();
            PersonnageEtat personne = null;
            foreach (PersonnageEtat item in etat.Personnages)
            {
                if (item == null || !String.Equals(item.Identifiant, profil.Dossier, StringComparison.OrdinalIgnoreCase)) continue;
                if (personne != null) return EtatResultat.Ineligible;
                personne = item;
            }
            if (personne == null)
            {
                personne = new PersonnageEtat { Identifiant = profil.Dossier, Age = profil.Age, MajoriteConfirmee = true };
                etat.Personnages.Add(personne);
            }
            else { personne.Age = profil.Age; personne.MajoriteConfirmee = true; }
            return etat.EnregistrerEvenement(personne, jour, true, protection, probaSans, probaPilule, tirage);
        }
    }
}
