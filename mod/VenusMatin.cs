using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace VenusMod
{
    public static class PreparationMatin
    {
        private static readonly string[] Noms = { "Marc Delcourt", "Victor Renaud", "Pascal Vernet", "Damien Valette", "Laurent Mercier", "Rémi Duvallon" };
        private static readonly string[] Traits = { "habitué arrogant et sûr de son influence", "client discret qui menace quand il perd le contrôle", "généreux en public et brutal dans ses paroles", "client influent persuadé que tout s'achète" };

        // Le code conservé est jour de soirée + 1, égal au jour du matin suivant.
        public static bool EstMatinApresSoiree(EtatPartie etat, int jour)
        {
            return etat != null && etat.Actif && jour > 0 && etat.DerniereSoireeIntrigueCode == jour &&
                (etat.DernierJour < 0 || jour >= etat.DernierJour);
        }

        // Un appel ne représente qu'une fermeture de cabine effectivement observée.
        // Les histoires sont inventées par le mod : elles ne décrivent pas l'interaction native.
        // Un seul dossier inachevé à la fois ; jamais de rattrapage des nuits non observées.
        public static string FermerSoiree(EtatPartie etat, IList<ProfilJeu> profils, int jour, Random aleatoire)
        { return FermerSoiree(etat, profils, jour, aleatoire, true); }
        public static string FermerSoiree(EtatPartie etat, IList<ProfilJeu> profils, int jour, Random aleatoire, bool autoriserNouveau)
        {
            if (etat == null || !etat.Actif || profils == null || aleatoire == null || jour < 0 || jour >= Int32.MaxValue - 1 ||
                (etat.DernierJour >= 0 && jour < etat.DernierJour) || etat.DerniereSoireeIntrigueCode < 0 || etat.DerniereSoireeIntrigueCode > jour + 1) return null;
            int code = jour + 1;
            if (etat.DerniereSoireeIntrigueCode == code) return null;
            // Marquer même les soirées sans tirage : un double appel ne relance pas les dés.
            etat.DerniereSoireeIntrigueCode = code;
            if (etat.DossiersIntrigues != null)
                foreach (DossierIntrigue d in etat.DossiersIntrigues)
                    if (d != null && d.Etape != EtapeIntrigue.Terminee) return null;
            var candidates = new List<ProfilJeu>();
            foreach (ProfilJeu p in profils)
            {
                if (p == null || p.Source == null || p.Age < 18 || String.IsNullOrWhiteSpace(p.Dossier)) continue;
                int np = 0, nf = 0; PersonnageEtat fiche = null;
                foreach (ProfilJeu q in profils) if (q != null && String.Equals(q.Dossier, p.Dossier, StringComparison.OrdinalIgnoreCase)) np++;
                if (etat.Personnages != null) foreach (PersonnageEtat f in etat.Personnages)
                    if (f != null && String.Equals(f.Identifiant, p.Dossier, StringComparison.OrdinalIgnoreCase)) { nf++; fiche = f; }
                if (np == 1 && nf == 1 && fiche.Eligible) candidates.Add(p);
            }
            if (!autoriserNouveau || candidates.Count == 0) return null;
            // Première intrigue garantie une fois une fiche admissible disponible ; ensuite une chance sur quatre.
            bool premier = etat.DossiersIntrigues == null || etat.DossiersIntrigues.Count == 0;
            if (!premier && aleatoire.Next(4) != 0) return null;
            ProfilJeu victime = candidates[aleatoire.Next(candidates.Count)];
            string temoin = null;
            if (candidates.Count > 1)
            {
                var autres = candidates.FindAll(p => !String.Equals(p.Dossier, victime.Dossier, StringComparison.OrdinalIgnoreCase));
                temoin = autres[aleatoire.Next(autres.Count)].Dossier;
            }
            string dossier = Intrigues.OuvrirDossier(etat, profils, jour + 1, Noms[aleatoire.Next(Noms.Length)], Traits[aleatoire.Next(Traits.Length)], victime.Dossier, temoin, (NaturePlainte)(1 + aleatoire.Next(6)));
            if (dossier != null && temoin != null) Intrigues.PreparerAvertissement(etat, profils, jour + 1, dossier);
            return dossier;
        }
    }
}
