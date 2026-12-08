using System;
using System.Collections.Generic;

namespace VenusMod
{
    public static class GestionEvenements
    {
        // L'adaptateur Unity doit fournir un événement terminé, lié au même objet
        // de personnage, et une liste d'adultes revalidée à cet instant.
        public static EtatResultat Traiter(EtatPartie etat, IList<ProfilJeu> profils, object source, int jour,
            Protection protection, double probaSans, double probaPilule, double tirage)
        {
            if (etat == null || !etat.Actif) return EtatResultat.Desactive;
            if (profils == null || source == null) return EtatResultat.Ineligible;
            ProfilJeu profil = null;
            foreach (ProfilJeu candidat in profils)
            {
                if (candidat == null || !Object.ReferenceEquals(candidat.Source, source)) continue;
                if (profil != null) return EtatResultat.Ineligible;
                profil = candidat;
            }
            if (profil == null || profil.Age < 18 || String.IsNullOrWhiteSpace(profil.Dossier)) return EtatResultat.Ineligible;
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
