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
        private Vector2 defilementCreche, defilementLactation;
        private string messageOuvert;
        private Notification messageSelectionne;
        private string bulletinOuvert;
        private string decisionBulletin;
        private int choixBulletin;
        private string transfertPersonnage, retourTransfertPersonnage, retourTransfert;
        private ChoixNaissance? transfertDestination;
        private string discussionPersonnage;
        private int discussionDebut = -1, discussionNumero, discussionAccouchement = -1;
        private string repliqueDiscussion;
        private int scenarioDiscussion = -1, generationDiscussion;
        private readonly object verrouDialogue = new object();
        private string texteOllama;
        private bool attenteOllama, reponseAEnregistrer;
        private int evaluationEnAttente, jourEvaluation;
        private object sourceEvaluation;
        private PontAffection pontAffection;
        private Action<string> suspendreImpact;
        private string messageImpact;
        public void ConfigurerImpact(PontAffection pont, Action<string> suspendre) { pontAffection = pont; suspendreImpact = suspendre; }

        private string texteJoueur = "";
        public void ConfigurerIA(string dossier) { ollama.Configurer(dossier); }
        private static string SceneGrossesse(PersonnageEtat p) { return "grossesse:" + p.NumeroGrossesse + ":" + p.DateDebutGrossesse + ":" + p.DernierAccouchement; }
        private void LancerDialogue(ProfilJeu profil, PersonnageEtat personne, int jour, string texte)
        {
            int demande;
            lock (verrouDialogue) { demande = ++generationDiscussion; texteOllama = null; attenteOllama = true; reponseAEnregistrer = false; evaluationEnAttente = 0; }
            messageImpact = null;
            object source = profil.Source;
            ollama.GenererAvecEvaluation(ScenariosGrossesse.Tous[scenarioDiscussion], profil, personne, jour, texte, SceneGrossesse(personne), delegate(string reponse, int evaluation) {
                lock (verrouDialogue) { if (generationDiscussion == demande) { texteOllama = reponse; attenteOllama = false; reponseAEnregistrer = reponse != null; evaluationEnAttente = evaluation; jourEvaluation = jour; sourceEvaluation = source; } }
            });
        }
        private readonly OllamaDialogues ollama = new OllamaDialogues();
        private readonly ConsentementEconomie consentement = new ConsentementEconomie();
        public void AnnulerAutorisations() { consentement.Annuler(); }
        public bool DiscussionOuverte { get { return discussionPersonnage != null; } }
        public void FermerDiscussion() { discussionPersonnage = null; repliqueDiscussion = null; scenarioDiscussion = -1; texteJoueur = ""; lock (verrouDialogue) { generationDiscussion++; texteOllama = null; attenteOllama = false; evaluationEnAttente = 0; sourceEvaluation = null; } }
        private string naissancePersonnage;
        private int naissanceDebut = -1, naissanceNumero;
        private string interruptionPersonnage;
        private int interruptionDebut = -1, interruptionNumero;
        private ChoixNaissance? naissanceChoix;
        private EtatPartie sessionDecision;
        private readonly System.Random aleatoireNaissances = new System.Random();
        private GUIStyle titre, normal, bouton;
        private Texture2D logoFille, logoGarcon, logoJumeaux, logoGrossesse, logoLait;
        public void ConfigurerLogos(Texture2D fille, Texture2D garcon, Texture2D jumeaux, Texture2D grossesse, Texture2D lait)
        {
            logoFille = fille; logoGarcon = garcon; logoJumeaux = jumeaux; logoGrossesse = grossesse; logoLait = lait;
        }
        // Le texte de remplacement conserve la signification si une image est manquante.
        private void CompteVisuel(float x, float y, Texture2D image, string secours, int nombre, string precision)
        {
            if (image != null)
            {
                GUI.DrawTexture(new Rect(x, y, 42, 42), image, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(x + 45, y + 9, 175, 30), "× " + nombre + precision, normal);
            }
            else GUI.Label(new Rect(x, y + 9, 205, 30), secours + " : " + nombre + precision, normal);
        }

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
            if (!object.ReferenceEquals(sessionDecision, etat))
            {
                messageOuvert = null; messageSelectionne = null;
                naissancePersonnage = null;
                naissanceChoix = null;
                interruptionPersonnage = null;
                discussionPersonnage = null;
                decisionBulletin = null;
                choixBulletin = 0;
                transfertPersonnage = null; transfertDestination = null; retourTransfertPersonnage = null; retourTransfert = null;
                consentement.Annuler();
                sessionDecision = etat;
            }
            Styles();
            GUI.BeginGroup(zone);
            try
            {
                ResumeSuivi resume = etat.Resumer(adultes, jour);
                GUI.Label(new Rect(0, 0, zone.width, 30), "Personnages confirmés adultes : " + resume.Personnages, titre);
                GUI.Label(new Rect(0, 30, zone.width, 30), etat.Actif ? "Suivi expérimental activé. Sauvegardez après modification." : "Suivi désactivé.", normal);
                CompteVisuel(0, 56, logoGrossesse, "Grossesses", resume.Grossesses, "");
                GUI.Label(new Rect(225, 65, 150, 30), "Repos : " + resume.Convalescences, normal);
                CompteVisuel(390, 56, logoLait, "Lactations", resume.Lactations, "");
                if (adultes.Count == 0)
                {
                    GUI.Label(new Rect(0, 85, zone.width, 100), "Aucun personnage confirmé. Les âges absents, non confirmés ou ambigus sont exclus.", normal);
                    return;
                }
                Rect vue = new Rect(0, 100, zone.width, zone.height - 100);
                Rect contenu = new Rect(0, 0, Math.Max(1, zone.width - 24), Math.Max(vue.height, adultes.Count * 500));
                defilement = GUI.BeginScrollView(vue, defilement, contenu);
                try
                {
                    for (int i = 0; i < adultes.Count; i++)
                    {
                        ProfilJeu profil = adultes[i];
                        if (profil == null) continue;
                        float y = i * 500;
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
                            p.EnConvalescence(jour) ? "Convalescence : repos après naissance" : p.EnLactation(jour) ? "Lactation" : "Aucun suivi en cours";
                        GUI.Label(new Rect(88, y + 32, 410, 25), statut, normal);
                        if (GUI.Button(new Rect(88, y + 62, 200, 35), "Pilule : " + (p.Contraception ? "oui" : "non"), bouton))
                        {
                            p.Contraception = !p.Contraception;
                            p.AjouterSouvenir(jour, "decision", "Pilule : " + (p.Contraception ? "activée" : "désactivée") + ".");
                        }
                        if (etat.Actif && p.PapiersRetenus && GUI.Button(new Rect(300, y + 62, 260, 35), "Rendre ses papiers", bouton))
                            DilemmesGrossesse.RendreDocuments(etat, adultes, jour, p.Identifiant);
                        if (etat.Actif && p.SurveillanceActive && GUI.Button(new Rect(88, y + 385, 260, 35), "Arrêter la surveillance", bouton))
                            DilemmesGrossesse.ArreterSurveillance(etat, adultes, jour, p.Identifiant);
                        if (p.InteractionsSurveillees > 0) GUI.Label(new Rect(360, y + 385, 260, 30), "Prestations surveillées : " + p.InteractionsSurveillees, normal);
                        Notification prochainMessage = Notifications.ProchainMessageSuivi(etat, p.Identifiant);
                        bool messageActif = messageOuvert == p.Identifiant && messageSelectionne != null && etat.Alertes != null && etat.Alertes.Contains(messageSelectionne);
                        if (prochainMessage != null && GUI.Button(new Rect(88, y + 105, 205, 34), messageActif ? "Fermer le message" : prochainMessage.Lue ? "Voir le message" : "Message de suivi !", bouton))
                        {
                            if (messageActif) { messageOuvert = null; messageSelectionne = null; }
                            else { messageOuvert = p.Identifiant; messageSelectionne = prochainMessage; prochainMessage.Lue = true; }
                        }
                        if (messageOuvert == p.Identifiant && messageSelectionne != null && etat.Alertes != null && etat.Alertes.Contains(messageSelectionne))
                            GUI.Label(new Rect(305, y + 105, Math.Max(1, zone.width - 345), 64), messageSelectionne.Texte, normal);

                        if (etat.Dilemmes != null)
                        {
                            var lignesDossier = new System.Text.StringBuilder();
                            foreach (var dossier in etat.Dilemmes)
                            {
                                if (dossier == null || dossier.ResponsableInscrit == null || !String.Equals(dossier.Personne, p.Identifiant, StringComparison.OrdinalIgnoreCase)) continue;
                                string label = dossier.Sujet == SujetDilemme.Registres ? "Registre" : dossier.Sujet == SujetDilemme.Dossier ? "Demande de repos" : "Rapport";
                                if (lignesDossier.Length > 0) lignesDossier.Append("\n");
                                lignesDossier.Append(label).Append(" : ").Append(dossier.DocumentFalsifie ? "falsifié" : "conforme");
                                if (dossier.Sujet != SujetDilemme.Dossier) lignesDossier.Append(" ; responsabilité : ").Append(dossier.ResponsableInscrit);
                            }
                            if (lignesDossier.Length > 0) GUI.Label(new Rect(88, y + 425, Math.Max(1, zone.width - 115), 70), lignesDossier.ToString(), normal);
                        }
                        bool suiviReel = etat.Actif && p.Eligible && p.Enceinte && !p.GrossesseTest && jour >= p.DateDebutGrossesse;
                        bool dialoguePossible = etat.Actif && DialogueGrossesse.PeutDiscuter(profil, p, jour);
                        if (dialoguePossible && (interruptionPersonnage != p.Identifiant || interruptionDebut != p.DateDebutGrossesse || interruptionNumero != p.NumeroGrossesse) && GUI.Button(new Rect(365, y + 255, 205, 34), "Discuter", bouton))
                        {
                            discussionPersonnage = p.Identifiant;
                            discussionDebut = p.DateDebutGrossesse; discussionNumero = p.NumeroGrossesse; discussionAccouchement = p.DernierAccouchement; repliqueDiscussion = null; scenarioDiscussion = -1;
                            interruptionPersonnage = null;
                            naissancePersonnage = null;
                            naissanceChoix = null;
                        }
                        bool confirmationInterruption = suiviReel && interruptionPersonnage == p.Identifiant && interruptionDebut == p.DateDebutGrossesse && interruptionNumero == p.NumeroGrossesse;
                        if (suiviReel && !confirmationInterruption && GUI.Button(new Rect(88, y + 255, 270, 34), "Envisager une interruption", bouton))
                        {
                            interruptionPersonnage = p.Identifiant;
                            interruptionDebut = p.DateDebutGrossesse; interruptionNumero = p.NumeroGrossesse;
                            naissancePersonnage = null;
                            naissanceChoix = null;
                        }
                        if (confirmationInterruption)
                        {
                            GUI.Label(new Rect(88, y + 253, contenu.width - 100, 36), "Interrompre le suivi ? Aucun coût ni effet sur le bien-être n’est encore appliqué.", normal);
                            if (GUI.Button(new Rect(88, y + 292, 270, 34), "Confirmer l'interruption", bouton))
                            {
                                etat.Interrompre(p, jour);
                                interruptionPersonnage = null;
                            }
                            if (GUI.Button(new Rect(365, y + 292, 140, 34), "Annuler", bouton)) interruptionPersonnage = null;
                        }

                        // Une démo ne doit jamais être convertie en naissance de gameplay.
                        bool terme = etat.Actif && p.Eligible && p.Enceinte && !p.GrossesseTest && jour >= p.DateDebutGrossesse && jour - p.DateDebutGrossesse >= 10;
                        bool decisionOuverte = terme && naissancePersonnage == p.Identifiant && naissanceDebut == p.DateDebutGrossesse && naissanceNumero == p.NumeroGrossesse;
                        if (terme && !decisionOuverte && GUI.Button(new Rect(88, y + 175, 270, 34), "Choisir au terme", bouton))
                        {
                            interruptionPersonnage = null;
                            naissancePersonnage = p.Identifiant;
                            naissanceDebut = p.DateDebutGrossesse; naissanceNumero = p.NumeroGrossesse;
                            naissanceChoix = null;
                        }
                        if (decisionOuverte)
                        {
                            if (GUI.Button(new Rect(88, y + 175, 145, 34), "Crèche", bouton)) naissanceChoix = ChoixNaissance.Creche;
                            if (GUI.Button(new Rect(238, y + 175, 145, 34), "Placement", bouton)) naissanceChoix = ChoixNaissance.Placement;
                            if (GUI.Button(new Rect(388, y + 175, 115, 34), "Annuler", bouton))
                            {
                                naissancePersonnage = null;
                                naissanceChoix = null;
                            }
                            if (naissancePersonnage != null && naissanceChoix.HasValue)
                            {
                                string choix = naissanceChoix.Value == ChoixNaissance.Creche ? "crèche" : "placement";
                                if (GUI.Button(new Rect(88, y + 214, 415, 34), "Confirmer : naissance, " + choix, bouton))
                                {
                                    // Valeurs provisoires : 3 % de jumeaux, sexe à 50 %.
                                    int enfants = aleatoireNaissances.NextDouble() < 0.03 ? 2 : 1;
                                    int filles = 0;
                                    for (int enfant = 0; enfant < enfants; enfant++)
                                        if (aleatoireNaissances.NextDouble() < 0.5) filles++;
                                    etat.EnregistrerNaissanceDetaillee(p, jour, naissanceChoix.Value, filles, enfants - filles);
                                    naissancePersonnage = null;
                                    naissanceChoix = null;
                                }
                                GUI.Label(new Rect(88, y + 330, contenu.width - 96, 52), "La réaction dépend de ses préférences. Sauvegardez après votre choix.", normal);
                            }
                        }
                    }
                }
                finally { GUI.EndScrollView(); }
            }
            finally { GUI.EndGroup(); }
        }

        // Scène distincte du menu : portrait du girlpack, texte et réponses du joueur.
        public void DessinerScene(Rect zone, IList<ProfilJeu> adultes, EtatPartie etat, int jour, bool bureauOuvert, GUIStyle panneau)
        {
            if (!object.ReferenceEquals(sessionDecision, etat) || !etat.Actif) { FermerDiscussion(); return; }
            ProfilJeu choisi = null; int indice = -1;
            for (int i = 0; i < adultes.Count; i++)
                if (adultes[i] != null && String.Equals(adultes[i].Dossier, discussionPersonnage, StringComparison.OrdinalIgnoreCase))
                { if (choisi != null) { FermerDiscussion(); return; } choisi = adultes[i]; indice = i; }
            PersonnageEtat personne = choisi == null ? null : TrouverExistant(etat, choisi.Dossier);
            bool contexteValide = personne != null && personne.DateDebutGrossesse == discussionDebut && personne.NumeroGrossesse == discussionNumero &&
                personne.DernierAccouchement == discussionAccouchement && DialogueGrossesse.PeutDiscuter(choisi, personne, jour);
            if (!contexteValide) { FermerDiscussion(); return; }
            bool apresNaissance = !personne.Enceinte;
            Styles();
            GUI.BeginGroup(zone);
            try
            {
                if (!bureauOuvert)
                {
                    GUI.Box(new Rect(350, 240, 870, 360), GUIContent.none, panneau);
                    GUI.Label(new Rect(390, 280, 790, 110), "Ouvrez le bureau du jeu, puis revenez dans le suivi pour discuter. Le bureau natif n'est pas disponible sur cet écran.", normal);
                    if (GUI.Button(new Rect(600, 460, 360, 50), "Retour", bouton)) FermerDiscussion();
                    return;
                }
                // Reproduit le choix de fond natif du dialogue, sans modifier son système global.
                Type chaines = Type.GetType("StaticStrings, Assembly-CSharp");
                string cheminBureau = RessourcesDialogues.CheminBureau(chaines);
                Sprite fondNatif = String.IsNullOrEmpty(cheminBureau) ? null : Resources.Load<Sprite>(cheminBureau);
                if (fondNatif != null && fondNatif.texture != null)
                {
                    Rect r = fondNatif.textureRect; Texture t = fondNatif.texture;
                    GUI.DrawTextureWithTexCoords(new Rect(0, 0, zone.width, zone.height), t,
                        new Rect(r.x / t.width, r.y / t.height, r.width / t.width, r.height / t.height));
                }
                // Girlpack externe : sprite chargé par le jeu ; fille interne : chemin natif de dialogue.
                Sprite portrait = choisi.Portrait as Sprite;
                string cheminPortrait = RessourcesDialogues.CheminPortrait(choisi, chaines);
                if (!String.IsNullOrEmpty(cheminPortrait))
                {
                    Sprite natif = Resources.Load<Sprite>(cheminPortrait);
                    if (natif != null) portrait = natif;
                }
                if (portrait != null && portrait.texture != null)
                {
                    Rect source = portrait.textureRect; Texture texture = portrait.texture;
                    Rect uv = new Rect(source.x / texture.width, source.y / texture.height, source.width / texture.width, source.height / texture.height);
                    float hauteur = 440f; float largeur = Math.Min(420f, hauteur * source.width / Math.Max(1f, source.height));
                    GUI.DrawTextureWithTexCoords(new Rect(180, 95, largeur, hauteur), texture, uv);
                }
                else GUI.Box(new Rect(180, 95, 300, 440), "Portrait absent");
                GUI.Box(new Rect(75, 545, 1418, 300), GUIContent.none, panneau);
                GUI.Label(new Rect(105, 565, 1200, 36), choisi.Nom ?? choisi.Dossier, titre);
                if (scenarioDiscussion < 0)
                {
                    GUI.Label(new Rect(105, 605, 1300, 35), "De quoi voulez-vous parler ?", normal);
                    int emplacement = 0;
                    for (int i = 0; i < ScenariosGrossesse.Tous.Length; i++)
                    {
                        if (apresNaissance && i != 5 && i != 6 && i != 8 && i != 9) continue;
                        int colonne = emplacement % 5, ligne = emplacement / 5; emplacement++;
                        if (GUI.Button(new Rect(105 + colonne * 270, 650 + ligne * 65, 255, 48), ScenariosGrossesse.Tous[i].Titre, bouton))
                        {
                            scenarioDiscussion = i; repliqueDiscussion = null;
                            texteJoueur = "";
                            LancerDialogue(choisi, personne, jour, null);
                        }
                    }
                    if (GUI.Button(new Rect(1150, 785, 200, 40), "Retour", bouton)) FermerDiscussion();
                    return;
                }
                string reponseIA; bool attend;
                bool enregistrer;
                lock (verrouDialogue) { reponseIA = texteOllama; attend = attenteOllama; enregistrer = reponseAEnregistrer; reponseAEnregistrer = false; }
                if (enregistrer && reponseIA != null) personne.AjouterSouvenirScene(jour, "fille", reponseIA, SceneGrossesse(personne));
                int evaluation, jourClassement; object sourceClassement;
                lock (verrouDialogue) { evaluation = evaluationEnAttente; jourClassement = jourEvaluation; sourceClassement = sourceEvaluation; evaluationEnAttente = 0; sourceEvaluation = null; }
                if (evaluation != 0 && pontAffection != null && jourClassement == jour && object.ReferenceEquals(sourceClassement, choisi.Source))
                {
                    ResultatAffection impact = pontAffection.Appliquer(etat, adultes, choisi, personne, jour, evaluation);
                    if (impact == ResultatAffection.Applique)
                    {
                        messageImpact = "Son affection envers vous a évolué. Sauvegardez la partie.";
                        personne.AjouterSouvenir(jour, "decision", evaluation > 0 ? "Échange : affection du jeu augmentée." : "Échange : affection du jeu diminuée.");
                    }
                    else if (impact == ResultatAffection.Incertain)
                    {
                        messageImpact = "Effet incertain : ne sauvegardez pas, rechargez une copie cohérente.";
                        if (suspendreImpact != null) suspendreImpact("effet sur l'affection incertain.");
                        return;
                    }
                }

                string secours = ScenariosGrossesse.Tous[scenarioDiscussion].Texte;
                if (apresNaissance && scenarioDiscussion == 5) secours = "Après l'accouchement, j'ai besoin qu'on parle de la suite et de l'organisation pour l'enfant.";
                if (apresNaissance && scenarioDiscussion == 8) secours = "Patron, après l'accouchement j'ai besoin de souffler. Parlons du retour au club quand je serai prête.";
                string texteScene = repliqueDiscussion ?? (attend ? "Elle réfléchit…" : reponseIA ?? secours);
                GUI.Label(new Rect(105, 605, 1340, 85), texteScene, normal);
                if (!attend && reponseIA == null && repliqueDiscussion == null)
                    GUI.Label(new Rect(105, 680, 850, 25), "Ollama indisponible : texte de secours. Réessayez en envoyant un message.", normal);
                if (messageImpact != null) GUI.Label(new Rect(105, 685, 1100, 27), messageImpact, normal);
                GUI.SetNextControlName("VenusReponseLibre");
                texteJoueur = GUI.TextField(new Rect(105, 715, 1000, 38), texteJoueur, 500);
                bool avantEnvoi = GUI.enabled;
                try
                {
                    GUI.enabled = avantEnvoi && !attend && !String.IsNullOrWhiteSpace(texteJoueur);
                    if (GUI.Button(new Rect(1120, 715, 210, 38), "Envoyer", bouton))
                    {
                        string message = texteJoueur.Trim(); texteJoueur = "";
                        repliqueDiscussion = null;
                        // Capture du contexte avant l'ajout : le message n'apparaît qu'une fois dans la requête.
                        LancerDialogue(choisi, personne, jour, message);
                        personne.AjouterSouvenirScene(jour, "joueur", message, SceneGrossesse(personne));
                    }
                }
                finally { GUI.enabled = avantEnvoi; }
                if (GUI.Button(new Rect(1135, 790, 220, 40), "Autre sujet", bouton))
                { scenarioDiscussion = -1; repliqueDiscussion = null; lock (verrouDialogue) { generationDiscussion++; texteOllama = null; attenteOllama = false; } }
                bool precedent = GUI.enabled;
                try
                {
                    GUI.enabled = precedent && !attend && etat.PeutSoutenir(personne, jour);
                    if (GUI.Button(new Rect(105, 765, 300, 43), "Soutenir (bien-être du mod)", bouton))
                        if (etat.Soutenir(personne, jour))
                        {
                            personne.AjouterSouvenirScene(jour, "joueur", "Je veux te soutenir.", SceneGrossesse(personne));
                            repliqueDiscussion = DialogueGrossesse.ReactionSoutien(personne);
                            personne.AjouterSouvenirScene(jour, "fille", repliqueDiscussion, SceneGrossesse(personne));
                        }
                }
                finally { GUI.enabled = precedent; }
                if (!apresNaissance && GUI.Button(new Rect(420, 765, 340, 43), "Parlons d'une interruption.", bouton))
                {
                    personne.AjouterSouvenirScene(jour, "joueur", "Parlons d'une interruption.", SceneGrossesse(personne));
                    interruptionPersonnage = personne.Identifiant;
                    interruptionDebut = personne.DateDebutGrossesse; interruptionNumero = personne.NumeroGrossesse;
                    FermerDiscussion(); defilement.y = indice * 500;
                }
                if (GUI.Button(new Rect(775, 765, 300, 43), "On en reparlera.", bouton))
                { personne.AjouterSouvenirScene(jour, "joueur", "On en reparlera.", SceneGrossesse(personne)); FermerDiscussion(); }
            }
            finally { GUI.EndGroup(); }
        }

        // Synthèse du mod ; les frais de crèche restent simulés.
        public void DessinerSynthese(Rect zone, IList<ProfilJeu> adultes, EtatPartie etat, int jour, bool creche, bool bonusDisponible, bool fraisDisponibles, Action avantChangementBonus)
        {
            if (adultes == null || etat == null) throw new ArgumentNullException();
            if (!object.ReferenceEquals(sessionDecision, etat))
            {
                decisionBulletin = null; choixBulletin = 0; bulletinOuvert = null; messageOuvert = null; messageSelectionne = null;
                transfertPersonnage = null; transfertDestination = null; retourTransfertPersonnage = null; retourTransfert = null;
                discussionPersonnage = null; interruptionPersonnage = null; naissancePersonnage = null; naissanceChoix = null;
                consentement.Annuler();
                sessionDecision = etat;
            }
            Styles();
            GUI.BeginGroup(zone);
            try
            {
                GUI.Label(new Rect(0, 0, zone.width, 28), creche ? "Crèche" : "Lactation", titre);
                GUI.Label(new Rect(0, 32, zone.width, 45), creche
                    ? "Enfants accueillis et décisions de la crèche."
                    : "Collectez le lait pour chaque fille, puis préparez les cocktails.", normal);
                bool enAttente = !creche && consentement.EnAttente == EconomieAutorisation.VentesEtBonus;
                float hautListe = enAttente ? 215 : 125;
                bool precedentEconomie = GUI.enabled;
                try
                {
                    if (creche)
                    {
                        string indication = !etat.Actif ? "Suivi désactivé : frais de crèche suspendus." : !fraisDisponibles
                            ? "Prélèvement de crèche indisponible : économie incompatible."
                            : "Frais de crèche automatiques ; aucun débit si la crèche est vide.";
                        GUI.Label(new Rect(0, 78, zone.width, 42), indication, normal);
                    }
                    else if (etat.BonusRevenusActif)
                    {
                        if (GUI.Button(new Rect(0, 78, 340, 36), "Désactiver ventes et bonus réels", bouton))
                        {
                            consentement.Annuler();
                            if (avantChangementBonus != null) avantChangementBonus();
                            etat.BonusRevenusActif = false;
                        }
                        if (etat.AncienBonusDifferent)
                            GUI.Label(new Rect(355, 78, 380, 42), "Ancienne valeur : bonus suspendus, ventes possibles.", normal);
                    }
                    else
                    {
                        GUI.enabled = precedentEconomie && bonusDisponible && etat.Actif;
                        if (!enAttente && GUI.Button(new Rect(0, 78, 340, 36), "Activer ventes et bonus réels", bouton))
                            consentement.Demander(etat, EconomieAutorisation.VentesEtBonus, bonusDisponible);
                        GUI.enabled = precedentEconomie;
                        if (!bonusDisponible || !etat.Actif) GUI.Label(new Rect(355, 78, 380, 42), "Activez le suivi ; économie compatible requise.", normal);
                        if (enAttente)
                        {
                            GUI.Label(new Rect(0, 78, zone.width, 60), "Expérimental : ventes et bonus modifieront l'argent du jeu. Utilisez une copie ; sauvegardes non synchronisées. Sauvegardez ensuite.", normal);
                            GUI.enabled = precedentEconomie && bonusDisponible && etat.Actif;
                            if (GUI.Button(new Rect(0, 145, 330, 38), "Confirmer l'activation", bouton))
                                consentement.Confirmer(etat, EconomieAutorisation.VentesEtBonus, bonusDisponible, avantChangementBonus);
                            GUI.enabled = precedentEconomie;
                            if (GUI.Button(new Rect(345, 145, 150, 38), "Annuler", bouton)) consentement.Annuler();
                        }
                    }
                }
                finally { GUI.enabled = precedentEconomie; }

                if (adultes.Count == 0)
                {
                    GUI.Label(new Rect(0, hautListe, zone.width, 70), "Aucun personnage confirmé disponible.", normal);
                    return;
                }
                Rect vue = new Rect(0, hautListe, zone.width, Math.Max(1, zone.height - hautListe));
                int hauteurLigne = creche ? 495 : 260;
                Rect contenu = new Rect(0, 0, Math.Max(1, zone.width - 24), Math.Max(vue.height, adultes.Count * hauteurLigne));
                Vector2 position = creche ? defilementCreche : defilementLactation;
                position = GUI.BeginScrollView(vue, position, contenu);
                if (creche) defilementCreche = position; else defilementLactation = position;
                try
                {
                    for (int i = 0; i < adultes.Count; i++)
                    {
                        ProfilJeu profil = adultes[i];
                        if (profil == null) continue;
                        float y = i * hauteurLigne;
                        float decalage = creche ? 0 : 88;
                        if (!creche)
                        {
                            Sprite portrait = profil.Portrait as Sprite;
                            if (portrait != null && portrait.texture != null)
                            {
                                Rect source = portrait.textureRect;
                                Texture texture = portrait.texture;
                                Rect uv = new Rect(source.x / texture.width, source.y / texture.height, source.width / texture.width, source.height / texture.height);
                                GUI.DrawTextureWithTexCoords(new Rect(0, y, 70, 95), texture, uv);
                            }
                            else GUI.Box(new Rect(0, y, 70, 95), "Portrait\nabsent");
                        }
                        GUI.Label(new Rect(decalage, y, contenu.width - decalage, 26), profil.Nom ?? profil.Dossier, titre);
                        PersonnageEtat personne = TrouverExistant(etat, profil.Dossier);
                        string info;
                        if (creche)
                            info = personne == null ? "Naissances : 0   |   Crèche : 0   |   Placements : 0   |   Interruptions : 0"
                                : "Naissances : " + personne.Naissances + "   |   Crèche : " + personne.BebeCreche + "   |   Placements : " + personne.BebePlaces + "   |   Interruptions : " + personne.Interruptions;
                        else
                            info = personne != null && personne.EnLactation(jour)
                                ? "Lactation : " + (5 - (jour - personne.DernierAccouchement)) + " jours restants."
                                : "Aucune période de lactation enregistrée.";
                        GUI.Label(new Rect(decalage, y + 30, contenu.width - decalage - 8, 30), info, normal);
                        if (creche)
                        {
                            // Ces totaux concernent les naissances connues, pas la répartition actuelle en crèche.
                            int filles = personne == null ? 0 : personne.NaissancesFilles;
                            int garcons = personne == null ? 0 : personne.NaissancesGarcons;
                            int jumeaux = personne == null ? 0 : personne.GrossessesJumelles;
                            GUI.Label(new Rect(0, y + 70, 155, 30), "Détails connus :", normal);
                            CompteVisuel(155, y + 60, logoFille, "Filles", filles, "");
                            CompteVisuel(305, y + 60, logoGarcon, "Garçons", garcons, "");
                            CompteVisuel(455, y + 60, logoJumeaux, "Jumeaux", jumeaux, " grossesses");
                        }
                        else if (logoLait != null)
                            GUI.DrawTexture(new Rect(Math.Max(decalage, contenu.width - 55), y + 4, 42, 42), logoLait, ScaleMode.ScaleToFit);
                        if (creche && personne != null)
                        {
                            Notification bulletin = DernierBulletinCreche(etat, personne.Identifiant);
                            bool attente = bulletin != null && bulletin.TypeCreche >= 1 && bulletin.TypeCreche <= 4 && bulletin.ChoixCreche == 0;
                            if (bulletin != null && GUI.Button(new Rect(0, y + 112, 205, 34), attente ? "Décision à prendre !" : bulletin.Lue ? "Voir le bulletin" : "Bulletin de crèche !", bouton))
                            {
                                bulletin.Lue = true;
                                bulletinOuvert = bulletinOuvert == personne.Identifiant ? null : personne.Identifiant;
                                decisionBulletin = null; choixBulletin = 0;
                            }
                            if (bulletin != null && bulletinOuvert == personne.Identifiant)
                            {
                                GUI.Label(new Rect(215, y + 112, contenu.width - 225, 65), (bulletin.Texte ?? "").Replace(" Les coûts sont simulés : aucun débit du jeu.", " Aucun frais supplémentaire pour ce bulletin."), normal);
                                string libelle1, libelle2; int cout1, cout2;
                                if (attente && Notifications.OptionCreche(bulletin, 1, out libelle1, out cout1) && Notifications.OptionCreche(bulletin, 2, out libelle2, out cout2))
                                {
                                    if (GUI.Button(new Rect(0, y + 180, 290, 34), libelle1, bouton)) { decisionBulletin = bulletin.Cle; choixBulletin = 1; }
                                    if (GUI.Button(new Rect(300, y + 180, 300, 34), libelle2, bouton)) { decisionBulletin = bulletin.Cle; choixBulletin = 2; }
                                    if (decisionBulletin == bulletin.Cle && choixBulletin != 0)
                                    {
                                        string selection; int montant;
                                        if (Notifications.OptionCreche(bulletin, choixBulletin, out selection, out montant))
                                        {
                                            if (GUI.Button(new Rect(0, y + 220, 400, 38), "Confirmer : " + selection, bouton))
                                            {
                                                if (Notifications.ResoudreCreche(etat, adultes, bulletin, choixBulletin))
                                                    personne.AjouterSouvenir(jour, "decision", "Crèche : " + selection + ".");
                                                decisionBulletin = null; choixBulletin = 0;
                                            }
                                            if (GUI.Button(new Rect(410, y + 220, 125, 38), "Annuler", bouton)) { decisionBulletin = null; choixBulletin = 0; }
                                        }
                                    }
                                }
                                else if (bulletin.ChoixCreche != 0)
                                {
                                    string choisi; int ignore;
                                    if (Notifications.OptionCreche(bulletin, bulletin.ChoixCreche, out choisi, out ignore))
                                        GUI.Label(new Rect(0, y + 180, contenu.width - 8, 70), "Choix : " + choisi + ". Aucun frais supplémentaire pour ce choix ; sauvegardez.", normal);
                                }
                            }
                            bool actifTransfert = GUI.enabled;
                            try
                            {
                                GUI.enabled = actifTransfert && etat.Actif && personne.BebePlaces > 0;
                                if (GUI.Button(new Rect(0, y + 270, 290, 34), "Accueillir un enfant en crèche", bouton))
                                {
                                    transfertPersonnage = personne.Identifiant; transfertDestination = ChoixNaissance.Creche;
                                    retourTransfert = null; retourTransfertPersonnage = null;
                                }
                                GUI.enabled = actifTransfert && etat.Actif && personne.BebeCreche > 0;
                                if (GUI.Button(new Rect(300, y + 270, 300, 34), "Placer un enfant hors crèche", bouton))
                                {
                                    transfertPersonnage = personne.Identifiant; transfertDestination = ChoixNaissance.Placement;
                                    retourTransfert = null; retourTransfertPersonnage = null;
                                }
                            }
                            finally { GUI.enabled = actifTransfert; }
                            if (transfertPersonnage == personne.Identifiant && transfertDestination.HasValue)
                            {
                                string cible = transfertDestination == ChoixNaissance.Creche ? "vers la crèche" : "hors crèche";
                                if (GUI.Button(new Rect(0, y + 310, 390, 34), "Confirmer : un enfant " + cible, bouton))
                                {
                                    bool reussi = etat.DeplacerEnfant(adultes, personne.Identifiant, transfertDestination.Value);
                                    if (reussi) personne.AjouterSouvenir(jour, "decision", "Transfert confirmé : un enfant " + cible + ".");
                                    retourTransfertPersonnage = personne.Identifiant;
                                    retourTransfert = reussi ? "Transfert enregistré dans le mod. Sauvegardez." : "Transfert refusé : vérifiez les effectifs et les décisions de crèche en attente.";
                                    transfertPersonnage = null; transfertDestination = null;
                                }
                                if (GUI.Button(new Rect(400, y + 310, 120, 34), "Annuler", bouton)) { transfertPersonnage = null; transfertDestination = null; }
                            }
                            if (retourTransfertPersonnage == personne.Identifiant && retourTransfert != null)
                                GUI.Label(new Rect(0, y + 350, contenu.width - 8, 52), retourTransfert, normal);
                            GUI.Label(new Rect(0, y + 398, contenu.width - 8, 88), TexteHistoriqueNaissances(personne, jour), normal);
                        }
                        if (!creche && personne != null)
                        {
                            GUI.Label(new Rect(decalage, y + 60, contenu.width - decalage - 8, 26), "Lait : " + personne.LaitCollecte + "/5  |  Cocktails virtuels : " + personne.CocktailsPrepares, normal);
                            bool actif = GUI.enabled;
                            try
                            {
                                GUI.enabled = actif && etat.PeutCollecterLait(personne, jour);
                                if (GUI.Button(new Rect(88, y + 90, 190, 34), "Traite manuelle", bouton)) etat.CollecterLait(personne, jour);
                                GUI.enabled = actif && etat.Actif && personne.LaitCollecte > 0;
                                if (GUI.Button(new Rect(288, y + 90, 230, 34), "Préparer un cocktail", bouton)) etat.PreparerCocktail(personne);
                            }
                            finally { GUI.enabled = actif; }
                            GUI.Label(new Rect(88, y + 132, contenu.width - 96, 48),
                                "Les ventes automatiques nécessitent l’économie réelle expérimentale.", normal);
                        }
                    }
                }
                finally { GUI.EndScrollView(); }
            }
            finally { GUI.EndGroup(); }
        }

        // Ne crée pas de fiches pendant la consultation ; refuse les identifiants ambigus.
        private static PersonnageEtat TrouverExistant(EtatPartie etat, string identifiant)
        {
            if (etat.Personnages == null || String.IsNullOrWhiteSpace(identifiant)) return null;
            PersonnageEtat trouve = null;
            foreach (PersonnageEtat personne in etat.Personnages)
            {
                if (personne == null || !String.Equals(personne.Identifiant, identifiant, StringComparison.OrdinalIgnoreCase)) continue;
                if (trouve != null) throw new InvalidOperationException("Données du mod ambiguës : personnage présent plusieurs fois.");
                trouve = personne;
            }
            return trouve;
        }

        private static string TexteHistoriqueNaissances(PersonnageEtat personne, int jour)
        {
            if (personne.HistoriqueNaissances == null || personne.HistoriqueNaissances.Count == 0)
                return "Historique détaillé indisponible pour les anciennes naissances.";
            var lignes = new List<string>();
            for (int i = personne.HistoriqueNaissances.Count - 1; i >= 0 && lignes.Count < 2; i--)
            {
                NaissanceArchive n = personne.HistoriqueNaissances[i];
                if (n == null || n.Jour < 0 || n.Jour > jour || n.Enfants < 1 || n.Enfants > 2) continue;
                string detail = n.SexeDetaille ? ", " + n.Filles + " fille(s) / " + n.Garcons + " garçon(s)" : "";
                string lieu = n.ChoixInitial == ChoixNaissance.Creche ? "crèche" : n.ChoixInitial == ChoixNaissance.Placement ? "placement" : "inconnu";
                lignes.Add("Jour " + n.Jour + " : " + n.Enfants + " enfant(s)" + detail + ", choix initial : " + lieu + ".");
            }
            return lignes.Count == 0 ? "Aucune naissance détaillée visible à ce jour." : "Dernières naissances du mod :\n" + String.Join("\n", lignes.ToArray());
        }

        private static Notification DernierBulletinCreche(EtatPartie etat, string identifiant)
        {
            if (etat.Alertes == null) return null;
            for (int i = etat.Alertes.Count - 1; i >= 0; i--)
            {
                Notification alerte = etat.Alertes[i];
                if (alerte != null && alerte.Cle != null && alerte.Cle.StartsWith("creche:", StringComparison.Ordinal) &&
                    String.Equals(alerte.Personnage, identifiant, StringComparison.OrdinalIgnoreCase)) return alerte;
            }
            return null;
        }

        private static PersonnageEtat TrouverOuCreer(EtatPartie etat, ProfilJeu profil)
        {
            if (etat.Personnages == null) etat.Personnages = new List<PersonnageEtat>();
            PersonnageEtat personne = TrouverExistant(etat, profil.Dossier);
            if (personne != null)
            {
                // Un profil est revalidé par l'adaptateur à chaque affichage.
                personne.Age = profil.Age;
                personne.MajoriteConfirmee = true;
                return personne;
            }
            var nouveau = new PersonnageEtat { Identifiant = profil.Dossier, Age = profil.Age, MajoriteConfirmee = true };
            etat.Personnages.Add(nouveau);
            return nouveau;
        }
    }
}
