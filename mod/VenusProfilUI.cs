using System;
using System.Collections.Generic;
using UnityEngine;

namespace VenusMod
{
    // Vue de test ; l'appelant doit gerer les clics, la session et la sauvegarde.
    // Ne modifie que l'etat du mod, jamais les champs du jeu.
    public sealed class ProfilUI
    {
        private Vector2 defilement;
        private string messageOuvert;
        private GUIStyle titre, normal, bouton;

        private void Styles()
        {
            if (titre != null) return;
            titre = new GUIStyle(GUI.skin.label);
            titre.fontSize = 20;
            titre.fontStyle = FontStyle.Bold;
            titre.normal.textColor = Color.white;
            normal = new GUIStyle(GUI.skin.label);
            normal.fontSize = 16;
            normal.wordWrap = true;
            normal.normal.textColor = Color.white;
            bouton = new GUIStyle(GUI.skin.button);
            bouton.fontSize = 16;
            bouton.wordWrap = true;
        }

        public void Dessiner(Rect zone, IList<ProfilJeu> adultes, EtatPartie etat, int jour)
        {
            if (adultes == null || etat == null) throw new ArgumentNullException();
            Styles();
            GUI.BeginGroup(zone);
            try
            {
                GUI.Label(new Rect(0, 0, zone.width, 30), "Personnages confirmés adultes", titre);
                GUI.Label(new Rect(0, 30, zone.width, 45), etat.Actif ? "Suivi expérimental activé. Sauvegardez après modification." : "Suivi désactivé. La démo reste disponible.", normal);
                if (adultes.Count == 0)
                {
                    GUI.Label(new Rect(0, 85, zone.width, 100), "Aucun personnage confirmé. Les âges absents, non confirmés ou ambigus sont exclus.", normal);
                    return;
                }
                Rect vue = new Rect(0, 85, zone.width, zone.height - 85);
                Rect contenu = new Rect(0, 0, Math.Max(1, zone.width - 24), Math.Max(vue.height, adultes.Count * 175));
                defilement = GUI.BeginScrollView(vue, defilement, contenu);
                try
                {
                    for (int i = 0; i < adultes.Count; i++)
                    {
                        ProfilJeu profil = adultes[i];
                        if (profil == null) continue;
                        float y = i * 175;
                        Sprite portrait = profil.Portrait as Sprite;
                        if (portrait != null && portrait.texture != null)
                        {
                            Rect source = portrait.textureRect;
                            Texture texture = portrait.texture;
                            Rect uv = new Rect(source.x / texture.width, source.y / texture.height, source.width / texture.width, source.height / texture.height);
                            GUI.DrawTextureWithTexCoords(new Rect(0, y, 75, 100), texture, uv);
                        }
                        else GUI.Box(new Rect(0, y, 75, 100), "Portrait\nabsent");
                        GUI.Label(new Rect(88, y, 300, 30), profil.Nom ?? profil.Dossier, titre);
                        PersonnageEtat p = TrouverOuCreer(etat, profil);
                        string statut = p.Enceinte ? (p.GrossesseTest ? "DÉMO grossesse : " : "Suivi : ") + p.JoursRestants(jour) + " jours restants" :
                            p.EnConvalescence(jour) ? "Convalescence" : p.EnLactation(jour) ? "Lactation" : "Aucun suivi en cours";
                        GUI.Label(new Rect(88, y + 32, 410, 25), statut, normal);
                        if (GUI.Button(new Rect(88, y + 62, 200, 35), "Pilule : " + (p.Contraception ? "oui" : "non"), bouton))
                            p.Contraception = !p.Contraception;
                        if (!p.Enceinte && GUI.Button(new Rect(300, y + 62, 270, 35), "Démarrer une démo", bouton))
                            etat.CommencerTest(p, jour);
                        else if (p.GrossesseTest && GUI.Button(new Rect(300, y + 62, 270, 35), "Effacer la démo", bouton))
                            etat.EffacerTest(p);
                        Notification dernierMessage = DerniereAlerte(etat, p.Identifiant);
                        if (dernierMessage != null && GUI.Button(new Rect(88, y + 105, 205, 34), dernierMessage.Lue ? "Voir le message" : "Message de suivi !", bouton))
                        {
                            dernierMessage.Lue = true;
                            messageOuvert = messageOuvert == p.Identifiant ? null : p.Identifiant;
                        }
                        if (dernierMessage != null && messageOuvert == p.Identifiant)
                            GUI.Label(new Rect(305, y + 105, Math.Max(1, zone.width - 345), 64), dernierMessage.Texte, normal);
                    }
                }
                finally { GUI.EndScrollView(); }
            }
            finally { GUI.EndGroup(); }
        }

        private static Notification DerniereAlerte(EtatPartie etat, string identifiant)
        {
            if (etat.Alertes == null) return null;
            for (int i = etat.Alertes.Count - 1; i >= 0; i--)
            {
                Notification alerte = etat.Alertes[i];
                if (alerte != null && String.Equals(alerte.Personnage, identifiant, StringComparison.OrdinalIgnoreCase)) return alerte;
            }
            return null;
        }

        private static PersonnageEtat TrouverOuCreer(EtatPartie etat, ProfilJeu profil)
        {
            if (etat.Personnages == null) etat.Personnages = new List<PersonnageEtat>();
            foreach (PersonnageEtat personne in etat.Personnages)
            {
                if (personne != null && String.Equals(personne.Identifiant, profil.Dossier, StringComparison.OrdinalIgnoreCase))
                {
                    // L'adaptateur doit revalider l'eligibilite avant chaque evenement ;
                    // cet etat d'interface ne constitue pas une preuve durable.
                    personne.Age = profil.Age;
                    personne.MajoriteConfirmee = true;
                    return personne;
                }
            }
            var nouveau = new PersonnageEtat { Identifiant = profil.Dossier, Age = profil.Age, MajoriteConfirmee = true };
            etat.Personnages.Add(nouveau);
            return nouveau;
        }
    }
}
