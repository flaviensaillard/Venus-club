using System;
using System.Collections.Generic;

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
    }

    // Ne modifie que l'état du mod : aucun achat, dialogue forcé ou sauvegarde du jeu.
    public static class Notifications
    {
        public static void MettreAJour(EtatPartie etat, int jour)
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
                if (personne == null || !personne.Eligible || !personne.Enceinte || (!personne.GrossesseTest && !etat.Actif)) continue;
                int date = personne.DateDebutGrossesse;
                if (jour < date) continue;
                string prefixe = personne.GrossesseTest ? "test-" : "suivi-";
                string cleDebut = prefixe + "debut:" + personne.Identifiant + ":" + date;
                string debut = personne.GrossesseTest ? "Démo : suivi commencé. Aucun événement du jeu n'a été déclenché." : "J'ai une nouvelle à vous annoncer : je suis enceinte. Je voudrais vous en parler.";
                AjouterUneFois(etat, cleDebut, personne.Identifiant, date, debut);
                if (jour - date >= 10)
                {
                    string cleFin = prefixe + "echeance:" + personne.Identifiant + ":" + date;
                    string fin = personne.GrossesseTest ? "Démo : le délai de dix jours est écoulé. Aucun accouchement automatique n'est encore disponible." : "Le terme est arrivé. Les options de naissance ne sont pas encore disponibles.";
                    AjouterUneFois(etat, cleFin, personne.Identifiant, date + 10, fin);
                }
            }
            etat.DernierJour = jour;
        }

        private static void AjouterUneFois(EtatPartie etat, string cle, string personne, int jour, string texte)
        {
            foreach (var alerte in etat.Alertes)
                if (alerte != null && String.Equals(alerte.Cle, cle, StringComparison.Ordinal)) return;
            etat.Alertes.Add(new Notification { Cle = cle, Personnage = personne, Jour = jour, Texte = texte, Lue = false });
        }
    }
}
