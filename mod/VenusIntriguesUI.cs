using System;
using System.Collections.Generic;
using UnityEngine;

namespace VenusMod
{
    // Vue autonome : l'appelant contrôle le bureau, le rapport natif et la session.
    // Les incidents inventés ont des effets expérimentaux sur l'énergie et l'économie du jeu.
    public sealed class IntriguesUI
    {
        private readonly OllamaDialogues ollama = new OllamaDialogues();
        private readonly object verrou = new object();
        private EtatPartie session;
        private string dossierId, texteGenere;
        private int generation;
        private bool attente, reponseAEnregistrer, echecGeneration;
        private string messageJoueur = "";
        private int evaluationEnAttente, jourEvaluation;
        private object sourceEvaluation;
        private string incidentEvaluation;
        private PontAffection affection;
        private IEnergieIntrigue energie;
        public void ConfigurerEnergie(IEnergieIntrigue pont) { energie = pont; }
        private IEncaissementProtection economie;
        private IDepenseAide economieAide;
        private bool confirmationAlliee;
        public void ConfigurerAide(IDepenseAide source) { economieAide = source; }
        private bool confirmationProtection;
        private string messageProtection;
        public void ConfigurerEconomie(IEncaissementProtection source) { economie = source; }
        private Action<string> suspendre;
        public void ConfigurerImpact(PontAffection pont, Action<string> suspendreSuivi) { affection = pont; suspendre = suspendreSuivi; }
        private GUIStyle titre, texte, bouton;
        public bool Ouverte { get { return session != null; } }
        public void ConfigurerIA(string chemin) { ollama.Configurer(chemin); }
        public void Fermer()
        {
            session = null; dossierId = null; messageJoueur = ""; confirmationProtection = false; confirmationAlliee = false; messageProtection = null;
            lock (verrou) { generation++; texteGenere = null; attente = false; echecGeneration = false; reponseAEnregistrer = false; evaluationEnAttente = 0; sourceEvaluation = null; incidentEvaluation = null; }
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
            if (initial == null || (d.Etape != EtapeIntrigue.Avertissement && Intrigues.LirePour(etat, profils, jour, initial.Id, initial.Personne) == null)) return false;
            if (d.Etape == EtapeIntrigue.SecondePlainte && String.IsNullOrEmpty(d.IncidentSecond))
            {
                // Privilégier une autre personne que la témoin pour rendre possible l'intrigue de l'alliée.
                for (int passage = 0; passage < 2 && String.IsNullOrEmpty(d.IncidentSecond); passage++)
                    foreach (ProfilJeu p in profils)
                    {
                        if (p == null || String.Equals(p.Dossier, initial.Personne, StringComparison.OrdinalIgnoreCase) ||
                            (passage == 0 && String.Equals(p.Dossier, initial.Temoin, StringComparison.OrdinalIgnoreCase))) continue;
                        if (Intrigues.PreparerSecondePlainte(etat, profils, jour, d.Id, p.Dossier)) break;
                    }
                if (String.IsNullOrEmpty(d.IncidentSecond))
                {
                    // Laisser le joueur patienter ou clore, sans conclure silencieusement.
                    Fermer(); session = etat; dossierId = d.Id; return true;
                }
            }
            if (d.Etape == EtapeIntrigue.Revelation && !Intrigues.PreparerRevelation(etat, profils, jour, d.Id)) return false;
            if (d.Etape == EtapeIntrigue.Alliee && !Intrigues.PreparerAlliee(etat, profils, jour, d.Id) && !Intrigues.PasserAllieeAbsente(etat, profils, jour, d.Id)) return false;
            if (d.Etape == EtapeIntrigue.Confrontation && !Intrigues.PreparerConfrontation(etat, profils, jour, d.Id)) return false;
            IncidentIntrigue parle = d.Etape == EtapeIntrigue.SecondePlainte ? Incident(etat, d.IncidentSecond) :
                d.Etape == EtapeIntrigue.Avertissement && !String.IsNullOrEmpty(d.IncidentAvertissement) ? Incident(etat, d.IncidentAvertissement) : initial;
            if (parle == null) return false;
            IncidentIntrigue second = Incident(etat, d.IncidentSecond);
            string locutrice = (d.Etape == EtapeIntrigue.Avertissement || d.Etape == EtapeIntrigue.Alliee) ? initial.Temoin :
                d.Etape == EtapeIntrigue.Revelation && second != null ? second.Personne : parle.Personne;
            ProfilJeu profil = Profil(profils, locutrice); PersonnageEtat fiche = Fiche(etat, locutrice);
            if (profil == null || fiche == null || Intrigues.LirePour(etat, profils, jour, parle.Id, locutrice) == null) return false;
            bool plainteInitiale = d.Etape == EtapeIntrigue.Plainte && !d.EnergiePlainteInitiale;
            bool plainteSeconde = d.Etape == EtapeIntrigue.SecondePlainte && !d.EnergiePlainteSeconde;
            if (plainteInitiale || plainteSeconde)
            {
                if (energie == null) return false;
                ResultatEnergie resultat = energie.Appliquer(profil.Source);
                if (resultat == ResultatEnergie.Refuse) return false;
                if (resultat == ResultatEnergie.Incertain) { if (suspendre != null) suspendre("énergie après incident non confirmée."); return false; }
                if (plainteInitiale) d.EnergiePlainteInitiale = true; else d.EnergiePlainteSeconde = true;
            }
            Fermer(); session = etat; dossierId = d.Id; d.SceneDejaOuverte = true;
            if (d.Etape == EtapeIntrigue.Plainte || d.Etape == EtapeIntrigue.SecondePlainte || d.Etape == EtapeIntrigue.Avertissement)
            {
                Lancer(etat, profils, profil, fiche, jour, parle.Id, null, d);
            }
            return true;
        }
        private void Lancer(EtatPartie etat, IList<ProfilJeu> profils, ProfilJeu profil, PersonnageEtat fiche, int jour, string incidentId, string message, DossierIntrigue dossier)
        {
            int demande; lock (verrou) { demande = ++generation; texteGenere = null; attente = true; echecGeneration = false; reponseAEnregistrer = false; evaluationEnAttente = 0; }
            object source = profil.Source;
            try { ollama.GenererIncidentAvecEvaluation(etat, profils, profil, fiche, jour, incidentId, message, Intrigues.ContexteScene(etat, profils, jour, dossier, profil.Dossier), dossier.Id, (reponse, evaluation) => {
                lock (verrou) { if (generation == demande) { texteGenere = reponse; attente = false; echecGeneration = String.IsNullOrWhiteSpace(reponse); reponseAEnregistrer = !echecGeneration; evaluationEnAttente = evaluation; sourceEvaluation = source; jourEvaluation = jour; incidentEvaluation = incidentId; } }
            }); }
            catch { lock (verrou) { if (generation == demande) { attente = false; echecGeneration = true; } } }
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
            if (initial != null && d.Etape == EtapeIntrigue.SecondePlainte && String.IsNullOrEmpty(d.IncidentSecond))
            {
                Styles(); GUI.Box(new Rect(75, 535, 1418, 310), GUIContent.none, panneau);
                GUI.Label(new Rect(105, 570, 1290, 100), "Aucune autre fille adulte suivie n'est disponible pour cette suite. Vous pouvez attendre ou clore l'affaire sans inventer de seconde victime.", texte);
                if (GUI.Button(new Rect(105, 720, 410, 60), "Attendre", bouton)) { Fermer(); return true; }
                if (GUI.Button(new Rect(550, 720, 410, 60), "Clore sans seconde plainte", bouton) && Intrigues.CloreSansSecondePersonne(etat, profils, jour, d.Id)) { Fermer(); return true; }
                return false;
            }
            IncidentIntrigue parle = d.Etape == EtapeIntrigue.SecondePlainte ? Incident(etat, d.IncidentSecond) :
                d.Etape == EtapeIntrigue.Avertissement && !String.IsNullOrEmpty(d.IncidentAvertissement) ? Incident(etat, d.IncidentAvertissement) : initial;
            if (initial == null || parle == null) { Fermer(); return true; }
            IncidentIntrigue second = Incident(etat, d.IncidentSecond);
            string locutrice = (d.Etape == EtapeIntrigue.Avertissement || d.Etape == EtapeIntrigue.Alliee) ? initial.Temoin :
                d.Etape == EtapeIntrigue.Revelation && second != null ? second.Personne : parle.Personne;
            ProfilJeu profil = Profil(profils, locutrice);
            ContexteIncident contexte = Intrigues.LirePour(etat, profils, jour, parle.Id, locutrice);
            if (profil == null || contexte == null) { Fermer(); return true; }
            Styles();
            PersonnageEtat fiche = Fiche(etat, locutrice);
            if (fiche == null || !fiche.Eligible) { Fermer(); return true; }
            string reponseMemorisee = null; int evaluation = 0, jourLu = -1; object sourceLu = null; string incidentLu = null;
            lock (verrou)
            {
                if (reponseAEnregistrer) { reponseMemorisee = texteGenere; reponseAEnregistrer = false; }
                evaluation = evaluationEnAttente; evaluationEnAttente = 0; jourLu = jourEvaluation; sourceLu = sourceEvaluation; incidentLu = incidentEvaluation;
            }
            if (!String.IsNullOrWhiteSpace(reponseMemorisee)) fiche.AjouterSouvenirScene(jour, "fille", reponseMemorisee, d.Id);
            if (affection != null && jourLu == jour && object.ReferenceEquals(sourceLu, profil.Source) && incidentLu == parle.Id && evaluation != 0)
            {
                ResultatAffection resultat = affection.AppliquerIntrigue(etat, profils, profil, fiche, jour, parle.Id, evaluation);
                if (resultat == ResultatAffection.Incertain) { if (suspendre != null) suspendre("affection d'intrigue non confirmée."); Fermer(); return true; }
            }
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
            string replique; bool enCours, echec;
            lock (verrou) { replique = texteGenere; enCours = attente; echec = echecGeneration; }
            if (String.IsNullOrWhiteSpace(replique))
            {
                if (enCours) replique = "Elle cherche ses mots…";
                else if (d.Etape == EtapeIntrigue.RetourClient)
                    replique = "Patron, " + contexte.ClientNom + " veut revenir au club. Après ce que je t'ai dit, qu'est-ce que tu comptes faire ?";
                else if (d.Etape == EtapeIntrigue.Revelation)
                    replique = "Elle m'a parlé de sa plainte contre " + contexte.ClientNom + ". Tu étais au courant et tu l'as laissé revenir ?" + (contexte.ConnaitPaiement ? " Elle m'a aussi parlé de l'argent qu'il t'a donné." : "");
                else if (d.Etape == EtapeIntrigue.Alliee)
                    replique = "J'ai écouté les deux filles. Elles ont besoin de soutien, pas qu'on les réduise au silence. Tu comptes encore m'aider si je reste à leurs côtés ?";
                else if (d.Etape == EtapeIntrigue.Confrontation)
                    replique = d.ChoixAlliee == ChoixIntrigue.Diviser ? (d.AllieeResiste ? "Notre collègue m'a dit que tu la menaçais. Elle nous soutient quand même. Qu'est-ce que tu comptes faire ?" : "On a comparé nos histoires. Ma collègue refuse maintenant de nous soutenir : qu'est-ce que tu lui as dit ?") :
                        "On a comparé nos histoires à propos de " + contexte.ClientNom + ". Tu savais déjà ce que je t'avais raconté : explique-nous tes choix.";
                else replique = Intrigues.TexteSecours(contexte, locutrice);
            }
            GUI.Label(new Rect(105, 605, 1330, echec ? 50 : 80), replique ?? "Conversation indisponible.", texte);
            if (echec) GUI.Label(new Rect(105, 658, 1330, 28), "Réponse IA indisponible : texte de secours. Vérifiez Ollama ou réessayez.", texte);
            if (confirmationAlliee)
            {
                GUI.Label(new Rect(105, 690, 1280, 65), "Verser l’aide promise de 200 $ à cette employée depuis le club ?", texte);
                bool avant = GUI.enabled;
                try
                {
                    GUI.enabled = avant && economieAide != null && economieAide.DisponibleAide;
                    if (GUI.Button(new Rect(105, 760, 350, 50), "Confirmer l’aide", bouton))
                    {
                        var resultat = TransactionAlliee.Confirmer(etat, profils, jour, d, locutrice, economieAide);
                        if (resultat == ResultatAide.Incertain) { if (suspendre != null) suspendre("aide de l’alliée non confirmée."); Fermer(); return true; }
                        if (resultat == ResultatAide.Effectue) { fiche.AjouterSouvenirScene(jour, "decision", "Le patron a versé l’aide promise de 200 $.", d.Id); Fermer(); return true; }
                        confirmationAlliee = false; messageProtection = "Versement refusé : vérifiez le solde et l’économie.";
                    }
                }
                finally { GUI.enabled = avant; }
                if (GUI.Button(new Rect(490, 760, 350, 50), "Annuler", bouton)) confirmationAlliee = false;
                return false;
            }
            if (confirmationProtection)
            {
                GUI.Label(new Rect(105, 690, 1280, 65), "Accepter " + TransactionProtection.Montant + " $ du client pour le protéger ? Cette décision ajoute cette somme à l'argent du jeu.", texte);
                bool avant = GUI.enabled;
                try
                {
                    GUI.enabled = avant && economie != null && economie.Disponible;
                    if (GUI.Button(new Rect(105, 760, 350, 50), "Confirmer le paiement", bouton))
                    {
                        ResultatProtection resultat = TransactionProtection.Confirmer(etat, profils, jour, d, economie);
                        if (resultat == ResultatProtection.Incertain)
                        {
                            if (suspendre != null) suspendre("paiement du client non confirmé.");
                            Fermer(); return true;
                        }
                        if (resultat == ResultatProtection.Effectue)
                        {
                            fiche.AjouterSouvenirScene(jour, "decision", "Le patron a accepté " + TransactionProtection.Montant + " $ pour protéger le client.", d.Id);
                            if (affection != null && affection.AppliquerIntrigue(etat, profils, profil, fiche, jour, parle.Id, -1) == ResultatAffection.Incertain && suspendre != null)
                                suspendre("affection d'intrigue non confirmée.");
                            Fermer(); return true;
                        }
                        confirmationProtection = false; messageProtection = "Paiement refusé : aucune transaction confirmée.";
                    }
                }
                finally { GUI.enabled = avant; }
                if (GUI.Button(new Rect(490, 760, 350, 50), "Annuler", bouton)) confirmationProtection = false;
                if (economie == null || !economie.Disponible) GUI.Label(new Rect(860, 760, 500, 50), "Économie indisponible : paiement impossible.", texte);
                return false;
            }
            if (!String.IsNullOrEmpty(messageProtection)) GUI.Label(new Rect(800, 800, 570, 30), messageProtection, texte);
            bool enAttente; lock (verrou) { enAttente = attente; }
            messageJoueur = GUI.TextField(new Rect(105, 688, 1030, 34), messageJoueur, 500);
            bool ancienActif = GUI.enabled;
            try
            {
                GUI.enabled = ancienActif && !enAttente && !String.IsNullOrWhiteSpace(messageJoueur);
                if (GUI.Button(new Rect(1150, 684, 220, 43), "Répondre", bouton))
                {
                    string message = messageJoueur.Trim(); messageJoueur = "";
                    // Préparer le contexte avant l'ajout : le message actuel n'est envoyé qu'une fois.
                    Lancer(etat, profils, profil, fiche, jour, parle.Id, message, d);
                    fiche.AjouterSouvenirScene(jour, "joueur", message, d.Id);
                }
            }
            finally { GUI.enabled = ancienActif; }
            ChoixIntrigue[] choix; string[] libelles;
            if (d.Etape == EtapeIntrigue.Avertissement)
            {
                choix = new[] { ChoixIntrigue.Ecouter, ChoixIntrigue.Ignorer };
                libelles = new[] { "Prendre son avertissement au sérieux", "Ignorer son avertissement" };
            }
            else if (d.Etape == EtapeIntrigue.RetourClient)
            {
                choix = new[] { ChoixIntrigue.InterdireRetour, ChoixIntrigue.AccepterRetour, ChoixIntrigue.ProtegerContrePaiement };
                libelles = new[] { "Lui interdire le club", "Le laisser revenir", "Le protéger contre paiement" };
            }
            else if (d.Etape == EtapeIntrigue.Revelation)
            {
                choix = new[] { ChoixIntrigue.Ecouter, ChoixIntrigue.Diviser };
                libelles = new[] { "Reconnaître que je savais", "L'accuser de mentir" };
            }
            else if (d.Etape == EtapeIntrigue.Alliee)
            {
                choix = new[] { ChoixIntrigue.Ecouter, ChoixIntrigue.Diviser };
                libelles = new[] { "Verser son aide promise", "Suspendre son aide pour la menacer" };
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
                    if (d.Etape == EtapeIntrigue.Alliee && choix[i] == ChoixIntrigue.Ecouter) { confirmationAlliee = true; return false; }
                    if (choix[i] == ChoixIntrigue.ProtegerContrePaiement) { confirmationProtection = true; messageProtection = null; return false; }
                    if (!Intrigues.Choisir(etat, profils, jour, d.Id, choix[i], locutrice)) return false;
                    fiche.AjouterSouvenirScene(jour, "decision", libelles[i].Replace("\n", " "), d.Id);
                    int impact = (choix[i] == ChoixIntrigue.Soutenir || choix[i] == ChoixIntrigue.InterdireRetour || choix[i] == ChoixIntrigue.Ecouter) ? 1 : -1;
                    if (affection != null && affection.AppliquerIntrigue(etat, profils, profil, fiche, jour, parle.Id, impact) == ResultatAffection.Incertain)
                    { if (suspendre != null) suspendre("affection d'intrigue non confirmée."); }
                    Fermer(); return true;
                }
            GUI.Label(new Rect(105, 800, 1250, 30), "Sauvegardez sur le slot chargé pour conserver ce choix.", texte);
            return false;
        }
    }
}
