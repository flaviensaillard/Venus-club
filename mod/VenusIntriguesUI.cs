using System;
using System.Collections.Generic;
using UnityEngine;

namespace VenusMod
{
    // Vue autonome : l'appelant contrôle le bureau, le rapport natif et la session.
    // Les choix ne modifient que les données narratives du mod ; aucun paiement n'est simulé.
    public sealed class IntriguesUI
    {
        private readonly OllamaDialogues ollama = new OllamaDialogues();
        private readonly object verrou = new object();
        private EtatPartie session;
        private string dossierId, texteGenere;
        private int generation;
        private bool attente;
        private GUIStyle titre, texte, bouton;
        public bool Ouverte { get { return session != null; } }
        public void ConfigurerIA(string chemin) { ollama.Configurer(chemin); }
        public void Fermer()
        {
            session = null; dossierId = null;
            lock (verrou) { generation++; texteGenere = null; attente = false; }
        }
        private static IncidentIntrigue Incident(EtatPartie etat, string id)
        {
            IncidentIntrigue trouve = null;
            if (etat == null || etat.IncidentsIntrigues == null || String.IsNullOrEmpty(id)) return null;
            foreach (IncidentIntrigue i in etat.IncidentsIntrigues) if (i != null && i.Id == id) { if (trouve != null) return null; trouve = i; }
            return trouve;
        }
        private static ProfilJeu Profil(IList<ProfilJeu> profils, string id)
        {
            ProfilJeu trouve = null;
            if (profils == null || String.IsNullOrWhiteSpace(id)) return null;
            foreach (ProfilJeu p in profils) if (p != null && String.Equals(p.Dossier, id, StringComparison.OrdinalIgnoreCase)) { if (trouve != null) return null; trouve = p; }
            return trouve;
        }
        private static PersonnageEtat Fiche(EtatPartie etat, string id)
        {
            PersonnageEtat trouve = null;
            if (etat == null || etat.Personnages == null) return null;
            foreach (PersonnageEtat p in etat.Personnages) if (p != null && String.Equals(p.Identifiant, id, StringComparison.OrdinalIgnoreCase)) { if (trouve != null) return null; trouve = p; }
            return trouve;
        }
        // Une seconde plainte est préparée avant le dialogue et reste la même après report.
        public bool Ouvrir(EtatPartie etat, IList<ProfilJeu> profils, int jour, DossierIntrigue d)
        {
            if (etat == null || !etat.Actif || d == null || !object.ReferenceEquals(Intrigues.ProchainDossier(etat, jour), d)) return false;
            IncidentIntrigue initial = Incident(etat, d.IncidentInitial);
            if (initial == null || Intrigues.LirePour(etat, profils, jour, initial.Id, initial.Personne) == null) return false;
            if (d.Etape == EtapeIntrigue.SecondePlainte && String.IsNullOrEmpty(d.IncidentSecond))
            {
                foreach (ProfilJeu p in profils)
                {
                    if (p == null || String.Equals(p.Dossier, initial.Personne, StringComparison.OrdinalIgnoreCase)) continue;
                    if (Intrigues.PreparerSecondePlainte(etat, profils, jour, d.Id, p.Dossier)) break;
                }
                if (String.IsNullOrEmpty(d.IncidentSecond)) return false;
            }
            IncidentIntrigue parle = d.Etape == EtapeIntrigue.SecondePlainte ? Incident(etat, d.IncidentSecond) : initial;
            if (parle == null) return false;
            ProfilJeu profil = Profil(profils, parle.Personne); PersonnageEtat fiche = Fiche(etat, parle.Personne);
            if (profil == null || fiche == null || Intrigues.LirePour(etat, profils, jour, parle.Id, parle.Personne) == null) return false;
            Fermer(); session = etat; dossierId = d.Id;
            if (d.Etape == EtapeIntrigue.Plainte || d.Etape == EtapeIntrigue.SecondePlainte)
            {
                int demande; lock (verrou) { demande = ++generation; attente = true; }
                try { ollama.GenererIncident(etat, profils, profil, fiche, jour, parle.Id, reponse => {
                    lock (verrou) { if (generation == demande) { texteGenere = reponse; attente = false; } }
                }); }
                catch { lock (verrou) { if (generation == demande) attente = false; } }
            }
            return true;
        }
        private void Styles()
        {
            if (titre != null) return;
            titre = new GUIStyle(GUI.skin.label); titre.fontSize = 24; titre.fontStyle = FontStyle.Bold; titre.normal.textColor = Color.white;
            texte = new GUIStyle(titre); texte.fontSize = 19; texte.fontStyle = FontStyle.Normal; texte.wordWrap = true;
            bouton = new GUIStyle(GUI.skin.button); bouton.fontSize = 17; bouton.wordWrap = true;
        }
        private static void DessinerSprite(Sprite sprite, Rect zone)
        {
            if (sprite == null || sprite.texture == null) return;
            Rect r = sprite.textureRect; Texture t = sprite.texture;
            GUI.DrawTextureWithTexCoords(zone, t, new Rect(r.x / t.width, r.y / t.height, r.width / t.width, r.height / t.height));
        }
        // true quand l'appelant doit fermer la scène et restaurer les contrôles du jeu.
        public bool Dessiner(EtatPartie etat, IList<ProfilJeu> profils, int jour, bool bureau, GUIStyle panneau)
        {
            if (!Ouverte || !object.ReferenceEquals(session, etat) || !bureau || etat == null || !etat.Actif) { Fermer(); return true; }
            DossierIntrigue d = Intrigues.ProchainDossier(etat, jour);
            if (d == null || d.Id != dossierId) { Fermer(); return true; }
            IncidentIntrigue initial = Incident(etat, d.IncidentInitial);
            IncidentIntrigue parle = d.Etape == EtapeIntrigue.SecondePlainte ? Incident(etat, d.IncidentSecond) : initial;
            if (initial == null || parle == null) { Fermer(); return true; }
            ProfilJeu profil = Profil(profils, parle.Personne);
            ContexteIncident contexte = Intrigues.LirePour(etat, profils, jour, parle.Id, parle.Personne);
            if (profil == null || contexte == null) { Fermer(); return true; }
            Styles();
            Type chaines = Type.GetType("StaticStrings, Assembly-CSharp");
            string cheminBureau = RessourcesDialogues.CheminBureau(chaines);
            Sprite fond = String.IsNullOrEmpty(cheminBureau) ? null : Resources.Load<Sprite>(cheminBureau);
            if (fond != null) DessinerSprite(fond, new Rect(0, 0, 1568, 882));
            Sprite portrait = profil.Portrait as Sprite;
            string cheminPortrait = RessourcesDialogues.CheminPortrait(profil, chaines);
            if (!String.IsNullOrEmpty(cheminPortrait)) { Sprite natif = Resources.Load<Sprite>(cheminPortrait); if (natif != null) portrait = natif; }
            if (portrait != null && portrait.texture != null)
            {
                Rect source = portrait.textureRect; float largeur = Math.Min(420f, 440f * source.width / Math.Max(1f, source.height));
                DessinerSprite(portrait, new Rect(180, 95, largeur, 440));
            }
            GUI.Box(new Rect(75, 535, 1418, 310), GUIContent.none, panneau);
            GUI.Label(new Rect(105, 555, 900, 34), profil.Nom ?? profil.Dossier, titre);
            if (GUI.Button(new Rect(1300, 555, 155, 42), "Plus tard", bouton)) { Fermer(); return true; }
            string replique;
            if (d.Etape == EtapeIntrigue.RetourClient)
                replique = "Patron, " + contexte.ClientNom + " veut revenir au club. Après ce que je t'ai dit, qu'est-ce que tu comptes faire ?";
            else if (d.Etape == EtapeIntrigue.Confrontation)
                replique = "Patron, je veux revenir sur ce que je t'ai raconté au sujet de " + contexte.ClientNom + ". Tu connaissais ma plainte : explique-moi tes choix.";
            else
            {
                bool enCours; lock (verrou) { replique = texteGenere; enCours = attente; }
                if (String.IsNullOrWhiteSpace(replique)) replique = enCours ? "Elle cherche ses mots…" : Intrigues.TexteSecours(contexte, parle.Personne);
            }
            GUI.Label(new Rect(105, 605, 1330, 105), replique ?? "Conversation indisponible.", texte);
            ChoixIntrigue[] choix; string[] libelles;
            if (d.Etape == EtapeIntrigue.RetourClient)
            {
                choix = new[] { ChoixIntrigue.InterdireRetour, ChoixIntrigue.AccepterRetour, ChoixIntrigue.ProtegerContrePaiement };
                libelles = new[] { "Lui interdire le club", "Le laisser revenir", "Le protéger contre paiement\n(paiement non raccordé)" };
            }
            else if (d.Etape == EtapeIntrigue.Confrontation)
            {
                choix = new[] { ChoixIntrigue.Ecouter, ChoixIntrigue.Diviser };
                libelles = new[] { "Les écouter", "Les monter l'une contre l'autre" };
            }
            else
            {
                choix = new[] { ChoixIntrigue.Soutenir, ChoixIntrigue.Ignorer, ChoixIntrigue.Couvrir };
                libelles = new[] { "La soutenir", "Ignorer sa plainte", "Étouffer l'affaire" };
            }
            for (int i = 0; i < choix.Length; i++)
                if (GUI.Button(new Rect(105 + i * 440, 730, 410, 60), libelles[i], bouton))
                {
                    if (!Intrigues.Choisir(etat, profils, jour, d.Id, choix[i], parle.Personne)) return false;
                    Fermer(); return true;
                }
            GUI.Label(new Rect(105, 800, 1250, 30), "Choix narratif : sauvegardez sur le slot chargé pour le conserver.", texte);
            return false;
        }
    }
}
