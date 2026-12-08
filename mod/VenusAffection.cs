using System;
using System.Collections.Generic;
using System.Reflection;

namespace VenusMod
{
    public enum ResultatAffection { Aucun, Applique, Incertain }

    // Seule l'affection native est modifiée, via la méthode du jeu et ses bornes natives.
    public sealed class PontAffection
    {
        private readonly Type typeFille;
        private readonly MethodInfo lire, ajouter;
        private readonly FieldInfo global, minimum, maximum;
        public PontAffection(Type fille, Type donnees)
        {
            if (fille == null || donnees == null) throw new InvalidOperationException("Types d'affection absents.");
            const BindingFlags instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            typeFille = fille;
            lire = fille.GetMethod("GetAffection", instance, null, Type.EmptyTypes, null);
            ajouter = fille.GetMethod("AddToAffection", instance, null, new[] { typeof(float) }, null);
            global = donnees.GetField("gnv", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (lire == null || lire.ReturnType != typeof(float) || ajouter == null || ajouter.ReturnType != typeof(void) || global == null)
                throw new InvalidOperationException("Méthodes natives d'affection incompatibles.");
            minimum = global.FieldType.GetField("MIN_AFFECTION", instance);
            maximum = global.FieldType.GetField("MAX_AFFECTION", instance);
            if (minimum == null || maximum == null || minimum.FieldType != typeof(float) || maximum.FieldType != typeof(float))
                throw new InvalidOperationException("Bornes natives d'affection absentes.");
        }
        private static bool Fini(float n) { return !Single.IsNaN(n) && !Single.IsInfinity(n); }
        public ResultatAffection Appliquer(EtatPartie etat, IList<ProfilJeu> profils, ProfilJeu profil, PersonnageEtat personne, int jour, int evaluation)
        {
            if (!DialogueGrossesse.PeutDiscuter(profil, personne, jour)) return ResultatAffection.Aucun;
            return AppliquerValide(etat, profils, profil, personne, jour, evaluation);
        }
        public ResultatAffection AppliquerIntrigue(EtatPartie etat, IList<ProfilJeu> profils, ProfilJeu profil, PersonnageEtat personne, int jour, string incidentId, int evaluation)
        {
            if (profil == null || personne == null || !String.Equals(profil.Dossier, personne.Identifiant, StringComparison.OrdinalIgnoreCase) ||
                Intrigues.LirePour(etat, profils, jour, incidentId, profil.Dossier) == null) return ResultatAffection.Aucun;
            return AppliquerValide(etat, profils, profil, personne, jour, evaluation);
        }
        // Le dilemme peut concerner une adulte non enceinte ; son identité et sa phase
        // sont vérifiées indépendamment des conditions du dialogue de grossesse.
        public ResultatAffection AppliquerDilemme(EtatPartie etat, IList<ProfilJeu> profils, ProfilJeu profil, PersonnageEtat personne, int jour, DilemmeGrossesse dilemme, int evaluation)
        {
            if (etat == null || profil == null || personne == null || dilemme == null || etat.Dilemmes == null ||
                profil.Age < 18 || !personne.Eligible || personne.GrossesseTest ||
                !String.Equals(profil.Dossier, personne.Identifiant, StringComparison.OrdinalIgnoreCase) ||
                !String.Equals(dilemme.Personne, personne.Identifiant, StringComparison.OrdinalIgnoreCase)) return ResultatAffection.Aucun;
            int count = 0;
            foreach (var d in etat.Dilemmes) if (d != null && d.Id == dilemme.Id) { if (!Object.ReferenceEquals(d, dilemme)) return ResultatAffection.Aucun; count++; }
            if (count != 1 || (!DilemmesGrossesse.Disponible(etat, profils, jour, dilemme) && dilemme.DernierChoixJour != jour)) return ResultatAffection.Aucun;
            return AppliquerValide(etat, profils, profil, personne, jour, evaluation);
        }
        // La collègue n'est affectée qu'après la confrontation où les faits lui sont transmis.
        public ResultatAffection AppliquerCollegueDilemme(EtatPartie etat, IList<ProfilJeu> profils, ProfilJeu profil, PersonnageEtat personne, int jour, DilemmeGrossesse d, int evaluation)
        {
            if (etat == null || etat.Dilemmes == null || profil == null || personne == null || d == null || profil.Age < 18 || !personne.Eligible || personne.GrossesseTest ||
                d.Phase != PhaseDilemme.Termine || d.DernierChoixJour != jour || d.ChoixFinal == 0 || String.IsNullOrEmpty(d.Collegue) ||
                !String.Equals(d.Collegue, personne.Identifiant, StringComparison.OrdinalIgnoreCase) ||
                !String.Equals(profil.Dossier, personne.Identifiant, StringComparison.OrdinalIgnoreCase)) return ResultatAffection.Aucun;
            int nombre = 0;
            foreach (var element in etat.Dilemmes) if (element != null && element.Id == d.Id) { if (!Object.ReferenceEquals(element, d)) return ResultatAffection.Aucun; nombre++; }
            if (nombre != 1) return ResultatAffection.Aucun;
            return AppliquerValide(etat, profils, profil, personne, jour, evaluation);
        }
        private ResultatAffection AppliquerValide(EtatPartie etat, IList<ProfilJeu> profils, ProfilJeu profil, PersonnageEtat personne, int jour, int evaluation)
        {
            if (etat == null || !etat.Actif || profils == null || profil == null || personne == null || profil.Source == null ||
                profil.Source.GetType() != typeFille ||
                jour < 0 || jour == Int32.MaxValue || (etat.DernierJour >= 0 && jour < etat.DernierJour) ||
                personne.DernierImpactAffectionCode < 0 || personne.DernierImpactAffectionCode >= jour + 1 || (evaluation != -1 && evaluation != 1))
                return ResultatAffection.Aucun;
            int correspondances = 0;
            foreach (ProfilJeu p in profils)
                if (p != null && String.Equals(p.Dossier, profil.Dossier, StringComparison.OrdinalIgnoreCase))
                { if (!Object.ReferenceEquals(p.Source, profil.Source)) return ResultatAffection.Aucun; correspondances++; }
            if (correspondances != 1 || etat.Personnages == null) return ResultatAffection.Aucun;
            int fiches = 0;
            foreach (PersonnageEtat p in etat.Personnages)
                if (p != null && String.Equals(p.Identifiant, personne.Identifiant, StringComparison.OrdinalIgnoreCase))
                { if (!Object.ReferenceEquals(p, personne)) return ResultatAffection.Aucun; fiches++; }
            if (fiches != 1) return ResultatAffection.Aucun;
            float avant, min, max;
            try
            {
                object bornes = global.GetValue(null);
                if (bornes == null) return ResultatAffection.Aucun;
                min = (float)minimum.GetValue(bornes); max = (float)maximum.GetValue(bornes);
                avant = (float)lire.Invoke(profil.Source, null);
                if (!Fini(min) || !Fini(max) || !Fini(avant) || max <= min || avant < min || avant > max) return ResultatAffection.Aucun;
                if ((evaluation > 0 && avant >= max) || (evaluation < 0 && avant <= min)) return ResultatAffection.Aucun;
            }
            catch { return ResultatAffection.Aucun; }
            // Marquer avant l'appel : un échec partiel ne peut pas être rejoué dans la même session.
            personne.DernierImpactAffectionCode = jour + 1;
            try
            {
                ajouter.Invoke(profil.Source, new object[] { (float)evaluation });
                float apres = (float)lire.Invoke(profil.Source, null);
                float attendu = Math.Max(min, Math.Min(max, avant + evaluation));
                if (!Fini(apres) || Math.Abs(apres - attendu) > 0.001f) return ResultatAffection.Incertain;
                return ResultatAffection.Applique;
            }
            catch { return ResultatAffection.Incertain; }
        }
    }
}
