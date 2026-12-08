using System;
using System.IO;

namespace VenusMod
{
    public enum EtatChargement { NouveauSansDonnees, Charge }

    // Liaison explicite a un seul emplacement. Les hooks Unity ne sont pas encore relies.
    // Un changement de partie invalide l'ancienne session avant toute lecture.
    public sealed class Session
    {
        private readonly Stockage stockage;
        private string slotActif;
        private string empreinteActive;
        public EtatPartie Etat { get; private set; }
        public string SlotActif { get { return slotActif; } }

        public Session(Stockage stockageMod)
        {
            if (stockageMod == null) throw new ArgumentNullException("stockageMod");
            stockage = stockageMod;
        }

        public void Fermer()
        {
            slotActif = null;
            empreinteActive = null;
            Etat = null;
        }

        public EtatChargement Charger(string slot, string cheminSauvegarde)
        {
            Fermer();
            // Calcul avant et apres lecture pour refuser une sauvegarde changee pendant le chargement.
            string avant = Stockage.EmpreinteFichier(cheminSauvegarde);
            EtatPartie etat = stockage.Charger(slot, cheminSauvegarde);
            string apres = Stockage.EmpreinteFichier(cheminSauvegarde);
            if (!String.Equals(avant, apres, StringComparison.Ordinal))
                throw new IOException("La sauvegarde du jeu a changé pendant le chargement.");
            slotActif = slot;
            empreinteActive = apres;
            Etat = etat ?? new EtatPartie(); // Nouvelle partie toujours inactive.
            return etat == null ? EtatChargement.NouveauSansDonnees : EtatChargement.Charge;
        }

        // Test explicite hors jeu. Le raccordement doit confirmer le succes de la sauvegarde
        // et distinguer creation/ecrasement et autosaves avant d'appeler cette methode.
        public void EnregistrerMemeSlot(string slot, string cheminSauvegarde, bool sauvegardeJeuConfirmee)
        {
            if (!sauvegardeJeuConfirmee || Etat == null || slotActif == null || slot != slotActif)
                throw new InvalidOperationException("Sauvegarde du mod refusée : session non confirmée ou emplacement différent.");
            string nouvelleEmpreinte = Stockage.EmpreinteFichier(cheminSauvegarde);
            stockage.Enregistrer(slot, cheminSauvegarde, Etat);
            string apres = Stockage.EmpreinteFichier(cheminSauvegarde);
            if (!String.Equals(nouvelleEmpreinte, apres, StringComparison.Ordinal))
            {
                Fermer();
                throw new IOException("Sauvegarde du jeu modifiée pendant l'écriture du mod. Session fermée.");
            }
            empreinteActive = apres;
        }

        public bool EstFichierCharge(string cheminSauvegarde)
        {
            if (Etat == null || empreinteActive == null) return false;
            return String.Equals(Stockage.EmpreinteFichier(cheminSauvegarde), empreinteActive, StringComparison.Ordinal);
        }
    }
}
