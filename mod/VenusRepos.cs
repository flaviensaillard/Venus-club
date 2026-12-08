using System;
using System.Collections.Generic;

namespace VenusMod
{
    // Règle indépendante du pont Unity : ne bloque que les profils adultes revalidés.
    public static class ReposApresNaissance
    {
        public static bool DoitBloquer(EtatPartie etat, IList<ProfilJeu> profils, object source, int jour)
        {
            if (etat == null || !etat.Actif || profils == null || source == null || jour < 0 ||
                (etat.DernierJour >= 0 && jour < etat.DernierJour) || etat.Personnages == null) return false;
            ProfilJeu choisi = null;
            foreach (ProfilJeu profil in profils)
            {
                if (profil == null || !Object.ReferenceEquals(profil.Source, source)) continue;
                if (choisi != null) return false;
                choisi = profil;
            }
            if (choisi == null || choisi.Age < 18 || String.IsNullOrWhiteSpace(choisi.Dossier)) return false;
            int correspondances = 0;
            foreach (ProfilJeu profil in profils)
                if (profil != null && String.Equals(profil.Dossier, choisi.Dossier, StringComparison.OrdinalIgnoreCase)) correspondances++;
            if (correspondances != 1) return false;
            PersonnageEtat suivi = null;
            foreach (PersonnageEtat p in etat.Personnages)
            {
                if (p == null || !String.Equals(p.Identifiant, choisi.Dossier, StringComparison.OrdinalIgnoreCase)) continue;
                if (suivi != null) return false;
                suivi = p;
            }
            return suivi != null && suivi.Eligible && !suivi.GrossesseTest && (suivi.EnConvalescence(jour) ||
                (jour < Int32.MaxValue && suivi.Enceinte && suivi.ReposVolontaireCode == jour + 1 && suivi.ReposVolontaireNumero == suivi.NumeroGrossesse && suivi.ReposVolontaireDebut == suivi.DateDebutGrossesse));
        }
    }
}
