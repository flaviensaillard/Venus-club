using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace VenusMod
{
    [Serializable]
    public sealed class Notification
    {
        public string Cle;
        public string Personnage;
        public string Texte;
        public int Jour;
        public bool Lue;
        // 0 représente un ancien bulletin informatif sans décision.
        [OptionalField] public int TypeCreche;
        [OptionalField] public int ChoixCreche;
        [OptionalField] public int CoutSimuleCreche;
        [OptionalField] public int VariationAmbianceCreche;
    }

    // Ne modifie que l'état du mod : aucun achat, dialogue forcé ou sauvegarde du jeu.
    public static class Notifications
    {
        public static void MettreAJour(EtatPartie etat, int jour)
        {
            MettreAJour(etat, jour, null);
        }

        // En jeu, fournir la liste fraîchement revalidée : null réservé aux tests autonomes.
        public static void MettreAJour(EtatPartie etat, int jour, IList<ProfilJeu> profils)
        {
            if (etat == null) throw new ArgumentNullException("etat");
            if (jour < 0) throw new ArgumentOutOfRangeException("jour");
            if (etat.DernierJour >= 0 && jour < etat.DernierJour)
                throw new InvalidOperationException("Jour antérieur : rechargez la sauvegarde associée.");
            if (etat.Alertes == null) etat.Alertes = new List<Notification>();
            if (etat.Personnages == null) etat.Personnages = new List<PersonnageEtat>();
            foreach (var personne in etat.Personnages)
            {
                // Une preuve de majorité est nécessaire, y compris pour une démo.
                if (personne == null || !personne.Eligible ||
                    (profils != null && !ProfilAutorise(profils, personne.Identifiant))) continue;
                int occurrences = 0;
                foreach (PersonnageEtat autre in etat.Personnages)
                    if (autre != null && String.Equals(autre.Identifiant, personne.Identifiant, StringComparison.OrdinalIgnoreCase)) occurrences++;
                if (occurrences != 1) continue;
                if (etat.Actif && personne.DernierAccouchement >= 0 && jour >= personne.DernierAccouchement)
                {
                    int ageNaissance = jour - personne.DernierAccouchement;
                    string cle = personne.Identifiant + ":" + personne.DernierAccouchement;
                    if (ageNaissance == 2)
                        AjouterUneFois(etat, "post-repos:" + cle, personne.Identifiant, jour,
                            "La période de récupération du suivi est terminée. La restriction de travail n'est pas encore appliquée dans le jeu.");
                    if (ageNaissance == 5)
                        AjouterUneFois(etat, "post-lactation:" + cle, personne.Identifiant, jour,
                            "La période de lactation et de repos de fertilité du mod est terminée. Le lait déjà collecté reste en réserve.");
                }
                if (!personne.Enceinte || (!personne.GrossesseTest && !etat.Actif)) continue;
                int date = personne.DateDebutGrossesse;
                if (jour < date) continue;
                string prefixe = personne.GrossesseTest ? "test-" : "suivi-";
                string suffixe = EtatPartie.CleGrossesse(personne, date);
                string cleDebut = prefixe + "debut:" + suffixe;
                string debut = personne.GrossesseTest ? "Démo : suivi commencé. Aucun événement du jeu n'a été déclenché." : "J'ai une nouvelle à vous annoncer : je suis enceinte. Je voudrais vous en parler.";
                AjouterUneFois(etat, cleDebut, personne.Identifiant, date, debut);
                if (!personne.GrossesseTest && (jour - date == 3 || jour - date == 7))
                {
                    int etape = jour - date;
                    string texte = etape == 3
                        ? "Troisième jour de suivi : j'aimerais faire un point au bureau et discuter de la suite."
                        : "Septième jour de suivi : le terme approche, prenons le temps de préparer les choix.";
                    AjouterUneFois(etat, "suivi-etape" + etape + ":" + suffixe, personne.Identifiant, jour, texte);
                }
                if (jour - date >= 10)
                {
                    string cleFin = prefixe + "echeance:" + suffixe;
                    string fin = personne.GrossesseTest ? "Démo : le délai de dix jours est écoulé. Aucun accouchement automatique n'est encore disponible." : "Le terme est arrivé. Un choix expérimental est disponible dans le suivi ; aucun effet sur le budget.";
                    AjouterUneFois(etat, cleFin, personne.Identifiant, date + 10, fin);
                }
            }
            etat.DernierJour = jour;
        }

        private static bool ProfilAutorise(IList<ProfilJeu> profils, string identifiant)
        {
            int matches = 0;
            foreach (ProfilJeu profil in profils)
                if (profil != null && profil.Age >= 18 && !String.IsNullOrWhiteSpace(profil.Dossier) &&
                    String.Equals(profil.Dossier, identifiant, StringComparison.OrdinalIgnoreCase)) matches++;
            return matches == 1;
        }

        // Les messages de suivi non lus sont proposés du plus ancien au plus récent.
        // Une fois tout lu, le dernier message reste consultable.
        public static Notification ProchainMessageSuivi(EtatPartie etat, string identifiant)
        {
            if (etat == null || etat.Alertes == null || String.IsNullOrWhiteSpace(identifiant)) return null;
            Notification dernier = null;
            foreach (Notification alerte in etat.Alertes)
            {
                if (alerte == null || (alerte.Cle != null && alerte.Cle.StartsWith("creche:", StringComparison.Ordinal)) ||
                    !String.Equals(alerte.Personnage, identifiant, StringComparison.OrdinalIgnoreCase)) continue;
                if (!alerte.Lue) return alerte;
                dernier = alerte;
            }
            return dernier;
        }

        // Un badge par catégorie et personnage : les messages de suivi non lus
        // restent signalés même lorsqu'un message plus récent a déjà été lu.
        public static int NombreNonLusVisibles(EtatPartie etat, IList<ProfilJeu> profils)
        {
            if (etat == null || profils == null || etat.Alertes == null) return 0;
            var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int nombre = 0;
            for (int i = etat.Alertes.Count - 1; i >= 0; i--)
            {
                Notification a = etat.Alertes[i];
                if (a == null || String.IsNullOrWhiteSpace(a.Personnage) || !ProfilAutorise(profils, a.Personnage) || etat.Personnages == null) continue;
                PersonnageEtat personne = null;
                bool ambigu = false;
                foreach (PersonnageEtat candidat in etat.Personnages)
                {
                    if (candidat == null || !String.Equals(candidat.Identifiant, a.Personnage, StringComparison.OrdinalIgnoreCase)) continue;
                    if (personne != null) { ambigu = true; break; }
                    personne = candidat;
                }
                if (ambigu || personne == null || !personne.Eligible) continue;
                bool creche = a.Cle != null && a.Cle.StartsWith("creche:", StringComparison.Ordinal);
                if (!creche && a.Lue) continue;
                if (!vus.Add((creche ? "c:" : "g:") + a.Personnage)) continue;
                if (!a.Lue || (creche && a.TypeCreche >= 1 && a.TypeCreche <= 4 && a.ChoixCreche == 0)) nombre++;
            }
            return nombre;
        }

        // Bulletins narratifs non financiers, produits uniquement pour les adultes
        // effectivement revalidés et pour le jour observé. Les jours sautés ne sont pas rejoués.
        public static void MettreAJourCreche(EtatPartie etat, int jour, IList<ProfilJeu> profils)
        {
            if (etat == null || profils == null) throw new ArgumentNullException();
            if (jour < 0 || (etat.DernierJour >= 0 && jour < etat.DernierJour))
                throw new InvalidOperationException("Jour antérieur : rechargez la sauvegarde associée.");
            if (!etat.Actif || etat.Personnages == null) return;
            if (etat.Alertes == null) etat.Alertes = new List<Notification>();
            foreach (ProfilJeu profil in profils)
            {
                if (profil == null || profil.Age < 18 || String.IsNullOrWhiteSpace(profil.Dossier) || !ProfilAutorise(profils, profil.Dossier)) continue;
                PersonnageEtat personne = null;
                bool ambigu = false;
                foreach (PersonnageEtat candidat in etat.Personnages)
                {
                    if (candidat == null || !String.Equals(candidat.Identifiant, profil.Dossier, StringComparison.OrdinalIgnoreCase)) continue;
                    if (personne != null) { ambigu = true; break; }
                    personne = candidat;
                }
                if (ambigu || personne == null || !personne.Eligible || personne.BebeCreche <= 0) continue;
                bool decisionEnAttente = false;
                foreach (Notification alerte in etat.Alertes)
                    if (alerte != null && alerte.TypeCreche >= 1 && alerte.TypeCreche <= 4 && alerte.ChoixCreche == 0 &&
                        String.Equals(alerte.Personnage, profil.Dossier, StringComparison.OrdinalIgnoreCase)) { decisionEnAttente = true; break; }
                if (decisionEnAttente) continue;
                // Calcul stable entre sessions et plates-formes, sans modifier l'aléatoire du jeu.
                int code = 0;
                foreach (char lettre in profil.Dossier.ToUpperInvariant()) code = (code * 31 + lettre) % 997;
                if ((jour % 3 + code % 3) % 3 != 0) continue;
                int variante = (jour % 4 + code % 4) % 4;
                string message = variante == 0 ? "L'équipe propose un atelier de dessin. Que décidez-vous ?"
                    : variante == 1 ? "Un jouet s'est cassé. Faut-il le réparer ou le remplacer ?"
                    : variante == 2 ? "La crèche propose une séance de lecture et de nouveaux livres."
                    : "L'équipe signale une petite fatigue. Quelle suite souhaitez-vous ?";
                AjouterUneFois(etat, "creche:" + profil.Dossier + ":" + jour, profil.Dossier, jour,
                    message + " Les coûts sont simulés : aucun débit du jeu.", variante + 1);
            }
        }

        public static bool OptionCreche(Notification alerte, int choix, out string libelle, out int cout)
        {
            libelle = null; cout = 0;
            if (alerte == null || choix < 1 || choix > 2) return false;
            switch (alerte.TypeCreche)
            {
                case 1: libelle = choix == 1 ? "Accepter l'atelier" : "Reporter l'atelier"; cout = choix == 1 ? 25 : 0; break;
                case 2: libelle = choix == 1 ? "Réparer le jouet" : "Remplacer le jouet"; cout = choix == 1 ? 35 : 80; break;
                case 3: libelle = choix == 1 ? "Acheter des livres" : "Lecture sans achat"; cout = choix == 1 ? 50 : 0; break;
                case 4: libelle = choix == 1 ? "Repos au calme" : "Demander une visite"; cout = choix == 1 ? 0 : 120; break;
                default: return false;
            }
            return true;
        }

        // Effets narratifs provisoires ; ils ne représentent ni un diagnostic ni les statistiques du jeu.
        public static int VariationAmbiance(Notification alerte, int choix)
        {
            string libelle; int cout;
            if (!OptionCreche(alerte, choix, out libelle, out cout)) throw new ArgumentException("Choix de crèche invalide.");
            switch (alerte.TypeCreche)
            {
                case 1: return choix == 1 ? 4 : -1;
                case 2: return choix == 1 ? 2 : 4;
                case 3: return choix == 1 ? 4 : 1;
                case 4: return choix == 1 ? 2 : 3;
                default: throw new ArgumentException("Bulletin invalide.");
            }
        }

        // Une décision ne modifie que l'état narratif du mod, jamais les fonds du jeu.
        public static bool ResoudreCreche(EtatPartie etat, IList<ProfilJeu> profils, Notification alerte, int choix)
        {
            if (etat == null || !etat.Actif || profils == null || alerte == null || etat.Alertes == null || etat.Personnages == null ||
                alerte.ChoixCreche != 0 || alerte.Cle == null || !alerte.Cle.StartsWith("creche:", StringComparison.Ordinal) || !ProfilAutorise(profils, alerte.Personnage)) return false;
            bool appartient = false;
            foreach (Notification n in etat.Alertes) if (Object.ReferenceEquals(n, alerte)) { appartient = true; break; }
            if (!appartient) return false;
            PersonnageEtat personne = null;
            foreach (PersonnageEtat p in etat.Personnages)
            {
                if (p == null || !String.Equals(p.Identifiant, alerte.Personnage, StringComparison.OrdinalIgnoreCase)) continue;
                if (personne != null) return false;
                personne = p;
            }
            if (personne == null || !personne.Eligible || personne.BebeCreche <= 0) return false;
            string libelle; int cout;
            if (!OptionCreche(alerte, choix, out libelle, out cout)) return false;
            if (etat.CoutEvenementsCrecheSimule < 0) throw new InvalidOperationException("Budget des événements invalide.");
            long totalEvenements = checked(etat.CoutEvenementsCrecheSimule + cout);
            int avant = personne.AmbianceCreche;
            int apres = Math.Max(0, Math.Min(100, avant + VariationAmbiance(alerte, choix)));
            personne.AmbianceCrecheMod = apres;
            personne.AmbianceCrecheInitialisee = true;
            alerte.VariationAmbianceCreche = apres - avant;
            alerte.ChoixCreche = choix;
            alerte.CoutSimuleCreche = cout;
            etat.CoutEvenementsCrecheSimule = totalEvenements;
            alerte.Lue = true;
            return true;
        }

        private static void AjouterUneFois(EtatPartie etat, string cle, string personne, int jour, string texte, int typeCreche = 0)
        {
            foreach (var alerte in etat.Alertes)
                if (alerte != null && String.Equals(alerte.Cle, cle, StringComparison.Ordinal)) return;
            etat.Alertes.Add(new Notification { Cle = cle, Personnage = personne, Jour = jour, Texte = texte, Lue = false, TypeCreche = typeCreche });
        }
    }
}
