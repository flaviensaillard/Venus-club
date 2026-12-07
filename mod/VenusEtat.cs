using System;
using System.Collections.Generic;

namespace VenusMod
{
    // Moteur de regles sans dependance Unity. Non branche au jeu.
    [Serializable]
    public sealed class PersonnageEtat
    {
        public string Identifiant;
        public bool MajoriteConfirmee;
        public int Age;
        public bool Contraception = true;
        public int DateDebutGrossesse = -1;
        public int DernierAccouchement = -1;
        public int Naissances;
        public int BebeCreche;
        public int BebePlaces;
        public int Interruptions;

        public bool Eligible { get { return MajoriteConfirmee && Age >= 18 && !String.IsNullOrWhiteSpace(Identifiant); } }
        public bool Enceinte { get { return DateDebutGrossesse >= 0; } }
        public int JoursRestants(int jour) { return Enceinte ? Math.Max(0, 10 - (jour - DateDebutGrossesse)) : 0; }
        public bool EnConvalescence(int jour) { return DernierAccouchement >= 0 && jour >= DernierAccouchement && jour < DernierAccouchement + 2; }
        public bool EnLactation(int jour) { return DernierAccouchement >= 0 && jour >= DernierAccouchement && jour < DernierAccouchement + 5; }
        public bool EnPauseFertilite(int jour) { return DernierAccouchement >= 0 && jour >= DernierAccouchement && jour < DernierAccouchement + 5; }
    }

    public enum ChoixNaissance { Creche, Placement }
    public enum EtatResultat { Desactive, Ineligible, PasEvenement, DejaEnceinte, PeriodeDeRepos, AucunEffet, Grossesse }

    [Serializable]
    public sealed class EtatPartie
    {
        public bool Actif;
        public int DernierJour = -1;
        public List<PersonnageEtat> Personnages = new List<PersonnageEtat>();

        // Le tirage [0,1) est fourni par l'appelant, ce qui rend les tests reproductibles.
        // Aucun evenement ne doit etre envoye sans confirmation par l'adaptateur du jeu.
        public EtatResultat EnregistrerEvenement(PersonnageEtat p, int jour, bool compatibleConfirme,
            bool protectionBarriere, double probaSans, double probaPilule, double tirage)
        {
            if (jour < 0 || tirage < 0 || tirage >= 1 || Double.IsNaN(tirage)) throw new ArgumentOutOfRangeException();
            if (probaSans < 0 || probaSans > 1 || Double.IsNaN(probaSans)) throw new ArgumentOutOfRangeException("probaSans");
            if (probaPilule < 0 || probaPilule > 1 || Double.IsNaN(probaPilule)) throw new ArgumentOutOfRangeException("probaPilule");
            if (!Actif) return EtatResultat.Desactive;
            if (p == null || !p.Eligible) return EtatResultat.Ineligible;
            if (!compatibleConfirme || protectionBarriere) return EtatResultat.PasEvenement;
            if (p.Enceinte) return EtatResultat.DejaEnceinte;
            if (p.EnPauseFertilite(jour)) return EtatResultat.PeriodeDeRepos;
            if (tirage >= (p.Contraception ? probaPilule : probaSans)) return EtatResultat.AucunEffet;
            p.DateDebutGrossesse = jour;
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

        public bool EnregistrerNaissance(PersonnageEtat p, int jour, ChoixNaissance choix, int nombreEnfants)
        {
            if (!Actif || p == null || !p.Eligible || !p.Enceinte || jour < p.DateDebutGrossesse + 10) return false;
            if (nombreEnfants < 1 || nombreEnfants > 2) throw new ArgumentOutOfRangeException("nombreEnfants");
            if (!Enum.IsDefined(typeof(ChoixNaissance), choix)) throw new ArgumentOutOfRangeException("choix");
            p.DateDebutGrossesse = -1;
            p.DernierAccouchement = jour;
            p.Naissances += nombreEnfants;
            if (choix == ChoixNaissance.Creche) p.BebeCreche += nombreEnfants;
            else p.BebePlaces += nombreEnfants;
            return true;
        }

        public bool Interrompre(PersonnageEtat p)
        {
            if (!Actif || p == null || !p.Eligible || !p.Enceinte) return false;
            p.DateDebutGrossesse = -1;
            p.Interruptions++;
            return true;
        }
    }
}
