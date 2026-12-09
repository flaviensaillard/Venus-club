using System;
using System.Collections.Generic;
using UnityEngine;

namespace VenusMod
{
    // Scène réservée au bureau. L'appelant vérifie le matin et le rapport natif.
    public sealed class DilemmesUI
    {
        private readonly OllamaDialogues ia = new OllamaDialogues();
        private readonly object verrou = new object();
        private EtatPartie session;
        private string id, message = "", reponse, messageAction;
        private int generation, evaluation, jourEvaluation;
        private object sourceEvaluation;
        private bool attend, enregistrer, confirmerAide, documentsDisponibles;
        private IDepenseAide economie;
        private IPlanningDilemmes planning;
        private IReputationIntrigue reputation;
        private PontAffection affection;
        private Action<string> suspendre;
        private GUIStyle texte, titre, bouton;
        public bool Ouverte { get { return session != null; } }
        public void ConfigurerIA(string dossier) { ia.Configurer(dossier); }
        public void ConfigurerEconomie(IDepenseAide e) { economie = e; }
        public void ConfigurerPlanning(IPlanningDilemmes p) { planning = p; }
        public void ConfigurerReputation(IReputationIntrigue r) { reputation = r; }
        public void ConfigurerDocuments(bool disponible) { documentsDisponibles = disponible; }
        public void ConfigurerImpact(PontAffection a, Action<string> s) { affection = a; suspendre = s; }
        public void Fermer()
        {
            session = null; id = null; message = ""; messageAction = null; confirmerAide = false;
            lock (verrou) { generation++; reponse = null; attend = false; enregistrer = false; evaluation = 0; sourceEvaluation = null; }
        }
        private static ProfilJeu Profil(IList<ProfilJeu> profils, string id)
        {
            ProfilJeu result = null; if (profils == null) return null;
            foreach (var p in profils) if (p != null && String.Equals(p.Dossier, id, StringComparison.OrdinalIgnoreCase)) { if (result != null) return null; result = p; }
            return result;
        }
        private static PersonnageEtat Fiche(EtatPartie etat, string id)
        {
            PersonnageEtat result = null; if (etat == null || etat.Personnages == null) return null;
            foreach (var p in etat.Personnages) if (p != null && String.Equals(p.Identifiant, id, StringComparison.OrdinalIgnoreCase)) { if (result != null) return null; result = p; }
            return result;
        }
        private static ScenarioGrossesse Scenario(DilemmeGrossesse d)
        {
            if (DilemmesGrossesse.EstSombre(d.Sujet)) return new ScenarioGrossesse("Discussion au bureau", HistoiresSombres.Contexte(d), HistoiresSombres.Texte(d));
            string sujet, secours;
            switch (d.Sujet)
            {
                case SujetDilemme.Repos: sujet = "Elle est enceinte et demande une journée de repos. Elle peut contester la pression pour travailler."; secours = "Patron, je suis crevée. J'ai besoin de repos, pas d'une pression de plus pour travailler."; break;
                case SujetDilemme.Aide:
                    sujet = d.Phase == PhaseDilemme.Suite ? "Le patron lui a déjà versé une aide. Elle lui demande si cette aide est assortie d'une faveur professionnelle." : "Elle est enceinte et sollicite une aide financière du patron, sans prétendre l'avoir déjà reçue.";
                    secours = d.Phase == PhaseDilemme.Suite ? "Pour l'aide que tu m'as donnée, patron... tu attends quoi de moi exactement ?" : "J'aurais besoin d'un coup de pouce financier, patron. Est-ce que tu peux m'aider ?"; break;
                case SujetDilemme.Naissance: sujet = "Après la naissance, le choix confirmé pour l'enfant était contraire à sa préférence. Elle exprime sa réaction, sans changer le choix déjà fait."; secours = "Je t'avais dit ce que je préférais pour mon enfant. Tu as choisi autrement ; je veux qu'on en parle."; break;
                case SujetDilemme.Lait: sujet = "Après la naissance, elle ne souhaite pas tirer son lait pour les cocktails. Elle peut refuser, protester ou négocier."; secours = "Pour le lait, patron, je ne veux pas que tu décides à ma place. Écoute-moi avant d'en faire un commerce."; break;
                default:
                    sujet = d.Phase == PhaseDilemme.Suite ? "Le patron a promis une journée de repos. Elle revient demander s'il tient sa parole." : "Elle demande au patron de lui promettre du repos le lendemain.";
                    secours = d.Phase == PhaseDilemme.Suite ? "Tu m'avais promis du repos, patron. Tu vas tenir parole ou me raconter encore des conneries ?" : "Promets-moi que je pourrai souffler demain. J'ai besoin de savoir sur quoi compter."; break;
            }
            return new ScenarioGrossesse("Discussion au bureau", sujet, secours);
        }
        private void Lancer(EtatPartie e, IList<ProfilJeu> profils, ProfilJeu profil, PersonnageEtat fiche, int jour, DilemmeGrossesse d, string saisie)
        {
            int demande; lock (verrou) { demande = ++generation; reponse = null; attend = true; enregistrer = false; evaluation = 0; }
            object source = profil.Source;
            try
            {
                ia.GenererAvecEvaluation(Scenario(d), profil, fiche, jour, saisie, "dilemme:" + d.Id, (texte, eval) => {
                    lock (verrou) if (generation == demande) { reponse = texte; attend = false; enregistrer = !String.IsNullOrWhiteSpace(texte); evaluation = eval; jourEvaluation = jour; sourceEvaluation = source; }
                });
            }
            catch { lock (verrou) if (generation == demande) attend = false; }
        }
        public bool Ouvrir(EtatPartie e, IList<ProfilJeu> profils, int jour, DilemmeGrossesse d)
        {
            if (!DilemmesGrossesse.Disponible(e, profils, jour, d)) return false;
            var profil = Profil(profils, d.Personne); var fiche = Fiche(e, d.Personne);
            if (profil == null || fiche == null) return false;
            Fermer(); session = e; id = d.Id; Lancer(e, profils, profil, fiche, jour, d, null); return true;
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
        public bool Dessiner(EtatPartie e, IList<ProfilJeu> profils, int jour, bool bureau, GUIStyle panneau)
        {
            if (!Ouverte || !object.ReferenceEquals(session, e) || !bureau) { Fermer(); return true; }
            DilemmeGrossesse d = DilemmesGrossesse.Prochain(e, profils, jour);
            if (d == null || d.Id != id || !DilemmesGrossesse.Disponible(e, profils, jour, d)) { Fermer(); return true; }
            ProfilJeu profil = Profil(profils, d.Personne); PersonnageEtat fiche = Fiche(e, d.Personne);
            if (profil == null || fiche == null) { Fermer(); return true; }
            string texteIA = null; bool attente; int eval; int j; object source;
            lock (verrou) { texteIA = reponse; attente = attend; if (enregistrer) { fiche.AjouterSouvenirScene(jour, "fille", reponse, "dilemme:" + d.Id); enregistrer = false; } eval = evaluation; evaluation = 0; j = jourEvaluation; source = sourceEvaluation; }
            if (eval != 0 && j == jour && object.ReferenceEquals(source, profil.Source) && affection != null)
            {
                ResultatAffection resultat = affection.AppliquerDilemme(e, profils, profil, fiche, jour, d, eval);
                if (resultat == ResultatAffection.Incertain) { if (suspendre != null) suspendre("affection de dilemme non confirmée."); Fermer(); return true; }
            }
            Styles(); Type chaines = Type.GetType("StaticStrings, Assembly-CSharp");
            string cheminFond = RessourcesDialogues.CheminBureau(chaines); Sprite fond = String.IsNullOrEmpty(cheminFond) ? null : Resources.Load<Sprite>(cheminFond);
            if (fond != null) DessinerSprite(fond, new Rect(0, 0, 1568, 882));
            Sprite portrait = profil.Portrait as Sprite; string chemin = RessourcesDialogues.CheminPortrait(profil, chaines);
            if (!String.IsNullOrEmpty(chemin)) { Sprite natif = Resources.Load<Sprite>(chemin); if (natif != null) portrait = natif; }
            if (portrait != null && portrait.texture != null) { Rect src = portrait.textureRect; DessinerSprite(portrait, new Rect(180, 95, Math.Min(420f, 440f * src.width / Math.Max(1f, src.height)), 440)); }
            GUI.Box(new Rect(75, 535, 1418, 310), GUIContent.none, panneau);
            GUI.Label(new Rect(105, 555, 900, 34), profil.Nom ?? profil.Dossier, titre);
            if (GUI.Button(new Rect(1300, 555, 155, 42), "Plus tard", bouton)) { Fermer(); return true; }
            GUI.Label(new Rect(105, 605, 1330, !attente && String.IsNullOrWhiteSpace(texteIA) ? 50 : 80), String.IsNullOrWhiteSpace(texteIA) ? (attente ? "Elle cherche ses mots…" : Scenario(d).Texte) : texteIA, texte);
            if (!attente && String.IsNullOrWhiteSpace(texteIA)) GUI.Label(new Rect(105, 658, 1330, 28), "Réponse IA indisponible : texte de secours. Vérifiez Ollama ou réessayez.", texte);
            if (confirmerAide)
            {
                GUI.Label(new Rect(105, 690, 1280, 65), ((d.Sujet == SujetDilemme.Diviser || d.Sujet == SujetDilemme.Complicite) ? "Proposer 200 $ ; elle peut refuser. Paiement si elle accepte ?" : (d.Sujet == SujetDilemme.Dette || d.Sujet == SujetDilemme.Registres) ? (d.Phase == PhaseDilemme.Initial ? "Prélever 200 $ sur son compte pour le club ?" : "Rembourser 200 $ à la fille depuis le club ?") : (d.Sujet == SujetDilemme.Silence ? "Verser pour demander son silence : " : "Verser une aide : ") + TransactionAide.Montant + " $ depuis l’argent du club ?"), texte);
                bool avant = GUI.enabled;
                try
                {
                    GUI.enabled = avant && economie != null && economie.DisponibleAide;
                    if (GUI.Button(new Rect(105, 760, 350, 50), (d.Sujet == SujetDilemme.Dette || d.Sujet == SujetDilemme.Registres) && d.Phase == PhaseDilemme.Initial ? "Confirmer le prélèvement" : (d.Sujet == SujetDilemme.Diviser || d.Sujet == SujetDilemme.Complicite) ? "Confirmer la proposition" : "Confirmer le versement", bouton))
                    {
                        ResultatAide resultat = (d.Sujet == SujetDilemme.Diviser || d.Sujet == SujetDilemme.Complicite) ? TransactionAide.ConfirmerFaveur(e, profils, jour, d, economie) : d.Sujet == SujetDilemme.AideConditionnelle ? TransactionAide.ConfirmerAideConditionnelle(e, profils, jour, d, economie) : (d.Sujet == SujetDilemme.Dette || d.Sujet == SujetDilemme.Registres) ? TransactionAide.ConfirmerDette(e, profils, jour, d, economie, d.Phase == PhaseDilemme.Suite) : d.Sujet == SujetDilemme.Silence ? TransactionAide.ConfirmerSilence(e, profils, jour, d, economie) : TransactionAide.Confirmer(e, profils, jour, d, economie);
                        if (resultat == ResultatAide.Incertain) { if (suspendre != null) suspendre("versement d'aide non confirmé."); Fermer(); return true; }
                        if (resultat == ResultatAide.Effectue)
                        {
                            if ((d.Sujet == SujetDilemme.Silence || d.Sujet == SujetDilemme.Dette || d.Sujet == SujetDilemme.Registres || d.Sujet == SujetDilemme.AideConditionnelle || d.Sujet == SujetDilemme.Diviser || d.Sujet == SujetDilemme.Complicite) && affection != null && affection.AppliquerDilemme(e, profils, profil, fiche, jour, d, ((d.Sujet == SujetDilemme.Dette || d.Sujet == SujetDilemme.Registres) && d.ChoixFinal == ChoixDilemme.Reparer) || d.Sujet == SujetDilemme.AideConditionnelle ? 1 : -1) == ResultatAffection.Incertain && suspendre != null)
                                suspendre("affection de paiement non confirmée.");
                            Fermer(); return true;
                        }
                        confirmerAide = false; messageAction = "Transaction refusée : vérifiez les soldes et l’économie.";
                    }
                }
                finally { GUI.enabled = avant; }
                if (GUI.Button(new Rect(490, 760, 350, 50), "Annuler", bouton)) confirmerAide = false;
                return false;
            }
            if (!String.IsNullOrEmpty(messageAction)) GUI.Label(new Rect(700, 800, 600, 30), messageAction, texte);
            message = GUI.TextField(new Rect(105, 688, 1030, 34), message, 500);
            bool etatGUI = GUI.enabled;
            try
            {
                GUI.enabled = etatGUI && !attente && !String.IsNullOrWhiteSpace(message);
                if (GUI.Button(new Rect(1150, 684, 220, 43), "Répondre", bouton))
                {
                    string saisi = message.Trim(); message = "";
                    Lancer(e, profils, profil, fiche, jour, d, saisi);
                    fiche.AjouterSouvenirScene(jour, "joueur", saisi, "dilemme:" + d.Id);
                }
            }
            finally { GUI.enabled = etatGUI; }
            ChoixDilemme[] choix; string[] noms;
            if (DilemmesGrossesse.EstSombre(d.Sujet))
            {
                choix = d.Phase == PhaseDilemme.Initial ? new[] { ChoixDilemme.Respecter, ChoixDilemme.Abuser } : new[] { ChoixDilemme.Reparer, ChoixDilemme.Persister };
                noms = d.Phase == PhaseDilemme.Initial ? new[] { HistoiresSombres.BoutonRespect(d.Sujet), HistoiresSombres.BoutonAbus(d.Sujet) } : new[] { (d.Sujet == SujetDilemme.Dette || d.Sujet == SujetDilemme.Registres) ? "Rembourser les frais" : d.Sujet == SujetDilemme.Documents ? "Rendre les papiers" : d.Sujet == SujetDilemme.Surveillance ? "Arrêter la surveillance" : d.Sujet == SujetDilemme.AideConditionnelle ? "Verser l’aide promise" : d.Sujet == SujetDilemme.Rapport ? "Corriger le rapport" : d.Sujet == SujetDilemme.Dossier ? "Corriger le dossier" : "Reconnaître et promettre réparation", "Refuser de reconnaître les faits" };
            }
            else if (d.Sujet == SujetDilemme.Repos) { choix = new[] { ChoixDilemme.Repos, ChoixDilemme.PressionTravail }; noms = new[] { "Lui accorder du repos", "Faire pression pour travailler" }; }
            else if (d.Sujet == SujetDilemme.Aide && d.Phase == PhaseDilemme.Initial) { choix = new[] { ChoixDilemme.AideAccordee, ChoixDilemme.RefuserAide }; noms = new[] { "Proposer une aide financière", "Refuser l'aide" }; }
            else if (d.Sujet == SujetDilemme.Aide) { choix = new[] { ChoixDilemme.AideSansCondition, ChoixDilemme.ExigerFaveur }; noms = new[] { "Maintenir l'aide sans condition", "Exiger une faveur professionnelle" }; }
            else if (d.Sujet == SujetDilemme.Naissance) { choix = new[] { ChoixDilemme.EcouterNaissance, ChoixDilemme.IgnorerNaissance }; noms = new[] { "Écouter ses regrets", "Refuser d'en discuter" }; }
            else if (d.Sujet == SujetDilemme.Lait) { choix = new[] { ChoixDilemme.RespecterLait, ChoixDilemme.ExigerLait }; noms = new[] { "Respecter son refus", "Faire pression pour la collecte" }; }
            else if (d.Phase == PhaseDilemme.Initial) { choix = new[] { ChoixDilemme.PromettreRepos, ChoixDilemme.RefuserPromesse }; noms = new[] { "Promettre du repos demain", "Refuser de promettre" }; }
            else { choix = new[] { ChoixDilemme.TenirPromesse, ChoixDilemme.RomprePromesse }; noms = new[] { "Tenir ma promesse", "Revenir sur ma parole" }; }
            for (int i = 0; i < choix.Length; i++)
                if (GUI.Button(new Rect(105 + i * 440, 730, 410, 60), noms[i], bouton))
                {
                    if (d.Sujet == SujetDilemme.Documents && choix[i] == ChoixDilemme.Abuser && !documentsDisponibles)
                    { messageAction = "Blocage du départ indisponible sur cette version."; return false; }
                    if (((d.Sujet == SujetDilemme.Diviser || d.Sujet == SujetDilemme.Complicite) && d.Phase == PhaseDilemme.Initial && choix[i] == ChoixDilemme.Abuser) || (d.Sujet == SujetDilemme.AideConditionnelle && ((d.Phase == PhaseDilemme.Initial && choix[i] == ChoixDilemme.Respecter) || (d.Phase == PhaseDilemme.Suite && choix[i] == ChoixDilemme.Reparer))) || choix[i] == ChoixDilemme.AideAccordee || ((d.Sujet == SujetDilemme.Silence || d.Sujet == SujetDilemme.Dette || d.Sujet == SujetDilemme.Registres) && d.Phase == PhaseDilemme.Initial && choix[i] == ChoixDilemme.Abuser) || ((d.Sujet == SujetDilemme.Dette || d.Sujet == SujetDilemme.Registres) && d.Phase == PhaseDilemme.Suite && choix[i] == ChoixDilemme.Reparer)) { confirmerAide = true; return false; }
                    bool scandale = d.Phase == PhaseDilemme.Suite && choix[i] == ChoixDilemme.Persister &&
                        (d.Sujet == SujetDilemme.Secret || d.Sujet == SujetDilemme.Surveillance || d.Sujet == SujetDilemme.Rapport || d.Sujet == SujetDilemme.Registres || d.Sujet == SujetDilemme.Diviser || d.Sujet == SujetDilemme.Complicite);
                    if (scandale && (reputation == null || !reputation.Disponible)) { messageAction = "Réputation du club indisponible : choix non appliqué."; return false; }
                    bool? emploi = null;
                    if (d.Sujet == SujetDilemme.Repos && d.Phase == PhaseDilemme.Initial) emploi = choix[i] == ChoixDilemme.PressionTravail;
                    else if (d.Sujet == SujetDilemme.Promesse && d.Phase == PhaseDilemme.Suite && choix[i] == ChoixDilemme.TenirPromesse && jour == d.JourProchain) emploi = false;
                    else if (d.Sujet == SujetDilemme.Aide && d.Phase == PhaseDilemme.Suite && choix[i] == ChoixDilemme.ExigerFaveur) emploi = true;
                    else if ((d.Sujet == SujetDilemme.Dossier || d.Sujet == SujetDilemme.Dissimuler || d.Sujet == SujetDilemme.AideConditionnelle || d.Sujet == SujetDilemme.Secret) && d.Phase == PhaseDilemme.Initial && choix[i] == ChoixDilemme.Abuser) emploi = true;
                    if (emploi.HasValue)
                    {
                        if (planning == null) { messageAction = "Planning natif indisponible : choix non appliqué."; return false; }
                        var plan = planning.Affecter(profil.Source, emploi.Value);
                        if (plan == ResultatPlanning.Refuse) { messageAction = "Affectation refusée : planning, capacité ou énergie incompatibles."; return false; }
                        if (plan == ResultatPlanning.Incertain) { if (suspendre != null) suspendre("affectation du planning non confirmée."); Fermer(); return true; }
                    }
                    if (!DilemmesGrossesse.Choisir(e, profils, jour, d.Id, choix[i]))
                    {
                        if (emploi.HasValue) { if (suspendre != null) suspendre("décision après modification du planning non confirmée."); Fermer(); return true; }
                        messageAction = choix[i] == ChoixDilemme.TenirPromesse ? "Le jour promis est passé." : "Choix indisponible : vérifiez le stock et la situation.";
                        return false;
                    }
                    if (scandale)
                    {
                        var resultatReputation = reputation.Perdre();
                        if (resultatReputation != ResultatReputation.Effectue) { if (suspendre != null) suspendre("réputation du club non confirmée."); Fermer(); return true; }
                    }
                    int impact = i == 0 ? 1 : -1;
                    if (affection != null && affection.AppliquerDilemme(e, profils, profil, fiche, jour, d, impact) == ResultatAffection.Incertain)
                    { if (suspendre != null) suspendre("affection de dilemme non confirmée."); Fermer(); return true; }
                    if (affection != null && d.Phase == PhaseDilemme.Termine && d.ChoixFinal != 0 && !String.IsNullOrEmpty(d.Collegue))
                    {
                        var autreProfil = Profil(profils, d.Collegue); var autreFiche = Fiche(e, d.Collegue);
                        if (affection.AppliquerCollegueDilemme(e, profils, autreProfil, autreFiche, jour, d, impact) == ResultatAffection.Incertain)
                        { if (suspendre != null) suspendre("affection de la collègue non confirmée."); Fermer(); return true; }
                    }
                    Fermer(); return true;
                }
            GUI.Label(new Rect(105, 800, 1250, 30), "Sauvegardez sur le slot chargé pour conserver cette discussion.", texte);
            return false;
        }
    }
}
