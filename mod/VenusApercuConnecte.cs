using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

[BepInPlugin("fr.venusclub.apercu", "Venus Club - Apercu", "0.3.0")]
public sealed class VenusApercuConnecte : BaseUnityPlugin
{
    private Type clubType;
    private VenusMod.LectureJeu lecture;
    private VenusMod.IntegrationSauvegardes sauvegardes;
    private VenusMod.EvenementsJeu evenements;
    private VenusMod.PontRepos pontRepos;
    private VenusMod.PontDocuments pontDocuments;
    private float messageReposJusqua;
    private VenusMod.BonusRevenusJeu bonusRevenus;
    private PontVentesSoiree ventes;
    private PontFermetureIntrigues fermetureIntrigues;
    private readonly VenusMod.IntriguesUI intriguesVue = new VenusMod.IntriguesUI();
    private readonly VenusMod.DilemmesUI dilemmesVue = new VenusMod.DilemmesUI();
    private readonly VenusMod.OllamaDialogues iaIntrigues = new VenusMod.OllamaDialogues();
    private readonly object verrouProposition = new object();
    private int generationProposition;
    private bool propositionDisponible, propositionEnCours;
    private VenusMod.PropositionClient propositionRecue;
    private VenusMod.EtatPartie sessionProposition;
    private string dossierProposition;
    private System.Reflection.FieldInfo rapportTermine;
    private readonly System.Random tirages = new System.Random();
    private readonly VenusMod.ProfilUI vue = new VenusMod.ProfilUI();
    private readonly HashSet<string> confirms = VenusMod.PacksConfirmes.Creer();
    private bool visible, ouvert, eventActif;
    private EventSystem events;
    private int onglet;
    private int messagesNonLus;
    private string erreurNotifications;
    private float prochainTest;
    private Texture2D fond, voile, rose, roseActif, cabinet, creche;
    private Texture2D logoFille, logoGarcon, logoJumeaux, logoGrossesse, logoLait;
    private GUIStyle panneau, panneauInterieur, titre, texte, bouton, boutonActif;

    private void Awake()
    {
        clubType = Type.GetType("ClubBehaviors, Assembly-CSharp");
        string dossierIA = Path.Combine(Path.GetDirectoryName(Application.dataPath), "BepInEx", "config", "VenusClubIA");
        vue.ConfigurerIA(dossierIA);
        intriguesVue.ConfigurerIA(dossierIA);
        dilemmesVue.ConfigurerIA(dossierIA);
        iaIntrigues.Configurer(dossierIA);
        Type booleens = Type.GetType("StaticBooleans, Assembly-CSharp");
        if (booleens != null) rapportTermine = booleens.GetField("dayRecapOver", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        if (rapportTermine != null && rapportTermine.FieldType != typeof(bool)) rapportTermine = null;
        try
        {
            lecture = new VenusMod.LectureJeu(Type.GetType("GMClubData, Assembly-CSharp"), Type.GetType("GMRecruitmentData, Assembly-CSharp"));
        }
        catch (Exception e) { Logger.LogWarning("Lecture jeu indisponible : " + e.Message); }
        try
        {
            var pontAffection = new VenusMod.PontAffection(Type.GetType("GirlClass, Assembly-CSharp"), Type.GetType("GMGlobalNumericVariables, Assembly-CSharp"));
            vue.ConfigurerImpact(pontAffection, raison => { if (sauvegardes != null) sauvegardes.SuspendreSuivi(raison); Logger.LogWarning(raison); });
            intriguesVue.ConfigurerImpact(pontAffection, raison => { if (sauvegardes != null) sauvegardes.SuspendreSuivi(raison); Logger.LogWarning(raison); });
            dilemmesVue.ConfigurerImpact(pontAffection, raison => { if (sauvegardes != null) sauvegardes.SuspendreSuivi(raison); Logger.LogWarning(raison); });
        }
        catch (Exception e) { Logger.LogWarning("Effet des réponses sur l'affection indisponible : " + e.Message); }
        try { intriguesVue.ConfigurerEnergie(new VenusMod.EnergieIntrigueJeu(Type.GetType("GirlClass, Assembly-CSharp"), Type.GetType("GMGlobalNumericVariables, Assembly-CSharp"))); }
        catch (Exception e) { Logger.LogWarning("Énergie des intrigues indisponible : " + e.Message); }
        try { dilemmesVue.ConfigurerPlanning(new VenusMod.PlanningDilemmesJeu(Type.GetType("GirlClass, Assembly-CSharp"), Type.GetType("GMRecruitmentData, Assembly-CSharp"), Type.GetType("GMGlobalNumericVariables, Assembly-CSharp"))); }
        catch (Exception e) { Logger.LogWarning("Planning des dilemmes indisponible : " + e.Message); }
        try { dilemmesVue.ConfigurerReputation(new VenusMod.ReputationIntrigueJeu(Type.GetType("GMClubData, Assembly-CSharp"), Type.GetType("GMGlobalNumericVariables, Assembly-CSharp"))); }
        catch (Exception e) { Logger.LogWarning("Réputation des intrigues indisponible : " + e.Message); }
        try { bonusRevenus = new VenusMod.BonusRevenusJeu(Type.GetType("GMClubData, Assembly-CSharp")); intriguesVue.ConfigurerEconomie(bonusRevenus); intriguesVue.ConfigurerAide(bonusRevenus); dilemmesVue.ConfigurerEconomie(bonusRevenus); }
        catch (Exception e) { Logger.LogWarning("Bonus de revenus indisponible : " + e.Message); }
        try { sauvegardes = new VenusMod.IntegrationSauvegardes(Path.Combine(Application.persistentDataPath, "VenusClubMod")); }
        catch (Exception e) { Logger.LogWarning("Persistance indisponible : " + e.Message); }
        try { evenements = new VenusMod.EvenementsJeu(InteractionTerminee, message => Logger.LogWarning(message)); }
        catch (Exception e) { Logger.LogWarning("Suivi des interactions indisponible : " + e.Message); }
        try { pontRepos = new VenusMod.PontRepos(ReposNecessaire, () => messageReposJusqua = Time.unscaledTime + 4f, message => Logger.LogWarning(message)); }
        catch (Exception e) { Logger.LogWarning("Repos postnatal non bloqué : " + e.Message); }
        try { pontDocuments = new VenusMod.PontDocuments(DocumentsRetenus, message => Logger.LogWarning(message)); dilemmesVue.ConfigurerDocuments(true); }
        catch (Exception e) { Logger.LogWarning("Blocage des départs indisponible : " + e.Message); }
        try { ventes = new PontVentesSoiree(VenteAutomatique, RapportSoiree, message => Logger.LogWarning(message)); }
        catch (Exception e) { Logger.LogWarning("Ventes automatiques indisponibles : " + e.Message); }
        try { fermetureIntrigues = new PontFermetureIntrigues(PreparerIntrigueMatin, message => Logger.LogWarning(message)); }
        catch (Exception e) { Logger.LogWarning("Fermeture des intrigues indisponible : " + e.Message); }
        if (sauvegardes != null) sauvegardes.SessionChangee = delegate { AnnulerProposition(); EffacerInteractions(); };
        SceneManager.sceneLoaded += SceneChargee;
        string repertoire = Path.Combine(Path.GetDirectoryName(Application.dataPath), "BepInEx", "plugins", "VenusClubAssets");
        cabinet = ChargerImage(Path.Combine(repertoire, "cabinet-medical.jpg"));
        creche = ChargerImage(Path.Combine(repertoire, "creche.jpg"));
        string logos = Path.Combine(repertoire, "logos");
        logoFille = ChargerLogo(logos, "bebe-fille.png");
        logoGarcon = ChargerLogo(logos, "bebe-garcon.png");
        logoJumeaux = ChargerLogo(logos, "bebes-jumeaux.png");
        logoGrossesse = ChargerLogo(logos, "femme-enceinte.png");
        logoLait = ChargerLogo(logos, "tire-lait.png");
        vue.ConfigurerLogos(logoFille, logoGarcon, logoJumeaux, logoGrossesse, logoLait);
    }

    private void EffacerInteractions()
    {
        vue.AnnulerAutorisations();
        vue.FermerDiscussion();
        intriguesVue.Fermer();
        dilemmesVue.Fermer();
        if (evenements != null) evenements.EffacerEnAttente();
        if (ventes != null) ventes.Effacer();
    }

    private void SceneChargee(Scene scene, LoadSceneMode mode)
    {
        if (ouvert) Fermer();
        EffacerInteractions();
    }

    // Une partie antérieure ne doit jamais recevoir des actions d'un état de suivi plus récent.
    private bool VerifierJour(int jour)
    {
        if (sauvegardes == null || sauvegardes.Etat == null || !sauvegardes.SuiviSain) return false;
        if (jour < 0 || (sauvegardes.Etat.DernierJour >= 0 && jour < sauvegardes.Etat.DernierJour))
        {
            sauvegardes.SuspendreSuivi("jour de jeu incompatible avec les données du mod.");
            Logger.LogWarning("Jour antérieur au suivi : aucune opération du mod ne sera appliquée avant rechargement.");
            return false;
        }
        return true;
    }

    private bool ReposNecessaire(object personne)
    {
        if (lecture == null || sauvegardes == null || sauvegardes.Etat == null || !sauvegardes.SuiviSain || !sauvegardes.Etat.Actif) return false;
        int jour = lecture.Jour();
        if (!VerifierJour(jour)) return false;
        return VenusMod.ReposApresNaissance.DoitBloquer(sauvegardes.Etat, lecture.AdultesConfirmes(confirms), personne, jour);
    }

    private bool DocumentsRetenus(object personne)
    {
        if (lecture == null || sauvegardes == null || sauvegardes.Etat == null || !sauvegardes.SuiviSain || !sauvegardes.Etat.Actif) return false;
        int jour = lecture.Jour();
        return VerifierJour(jour) && VenusMod.DilemmesGrossesse.DocumentsRetenus(sauvegardes.Etat, lecture.AdultesConfirmes(confirms), jour, personne);
    }

    private void PreparerIntrigueMatin()
    {
        if (lecture == null || sauvegardes == null || sauvegardes.Etat == null || !sauvegardes.SuiviSain || !sauvegardes.Etat.Actif) return;
        int jour = lecture.Jour();
        if (!VerifierJour(jour)) return;
        var etat = sauvegardes.Etat;
        if (jour >= Int32.MaxValue - 1 || etat.DerniereSoireeIntrigueCode == jour + 1) return;
        var profils = lecture.AdultesConfirmes(confirms);
        bool intrigueEnCours = false;
        if (etat.DossiersIntrigues != null) foreach (var d in etat.DossiersIntrigues)
            if (d != null && d.Etape != VenusMod.EtapeIntrigue.Terminee) { intrigueEnCours = true; break; }
        if (!intrigueEnCours) VenusMod.DilemmesGrossesse.PreparerMatin(etat, profils, jour + 1);
        bool dilemmeEnCours = VenusMod.DilemmesGrossesse.AUneSuite(etat, profils, jour + 1);
        // Tirage séparé : les dossiers sombres ne monopolisent pas toutes les soirées.
        if (!intrigueEnCours && !dilemmeEnCours && tirages.Next(4) == 0)
        {
            VenusMod.DilemmesGrossesse.PreparerSombre(etat, profils, jour + 1, tirages);
            dilemmeEnCours = VenusMod.DilemmesGrossesse.AUneSuite(etat, profils, jour + 1);
        }
        string id = VenusMod.PreparationMatin.FermerSoiree(etat, profils, jour, tirages, !dilemmeEnCours);
        if (id != null)
        {
            Logger.LogInfo("Un dossier fictif est préparé pour le matin. Sauvegardez la partie sur le slot chargé.");
            LancerProposition(sauvegardes.Etat, id);
        }
    }
    private void AnnulerProposition()
    {
        lock (verrouProposition) { generationProposition++; propositionDisponible = false; propositionEnCours = false; propositionRecue = null; sessionProposition = null; dossierProposition = null; }
    }
    private void LancerProposition(VenusMod.EtatPartie etat, string dossier)
    {
        int generation;
        lock (verrouProposition)
        {
            generation = ++generationProposition; propositionDisponible = false; propositionEnCours = true; propositionRecue = null;
            sessionProposition = etat; dossierProposition = dossier;
        }
        iaIntrigues.ProposerClient(proposition => {
            lock (verrouProposition)
                if (generation == generationProposition) { propositionRecue = proposition; propositionDisponible = true; propositionEnCours = false; }
        });
    }
    // Seul le fil Unity applique la proposition, jamais le rappel réseau.
    private void ConsommerProposition()
    {
        VenusMod.PropositionClient proposition; VenusMod.EtatPartie etat; string dossier;
        lock (verrouProposition)
        {
            if (!propositionDisponible) return;
            proposition = propositionRecue; etat = sessionProposition; dossier = dossierProposition;
            propositionDisponible = false; propositionRecue = null; sessionProposition = null; dossierProposition = null;
        }
        if (proposition == null || sauvegardes == null || lecture == null || !sauvegardes.SuiviSain ||
            !object.ReferenceEquals(sauvegardes.Etat, etat)) return;
        int jour = lecture.Jour();
        if (VerifierJour(jour) && VenusMod.Intrigues.AppliquerProposition(etat, jour, dossier, proposition))
            Logger.LogInfo("Client fictif et nature de plainte proposés par Ollama ; aucune action de jeu exécutée.");
    }

    private bool RapportTermine()
    {
        try { return rapportTermine != null && (bool)rapportTermine.GetValue(null); }
        catch { return false; }
    }

    private void InteractionTerminee(object personne, VenusMod.Protection protection)
    {
        if (sauvegardes == null || sauvegardes.Etat == null || !sauvegardes.Etat.Actif || !sauvegardes.SuiviSain || lecture == null) return;
        try
        {
            int jour = lecture.Jour();
            if (!VerifierJour(jour)) return;
            var profils = lecture.AdultesConfirmes(confirms);
            VenusMod.DilemmesGrossesse.EnregistrerSurveillance(sauvegardes.Etat, profils, jour, personne);
            // Le bonus ne s'applique qu'à un suivi déjà présent avant ce service.
            // Un éventuel échec financier ne doit pas bloquer le suivi de grossesse.
            if (bonusRevenus != null && !sauvegardes.Etat.AncienBonusDifferent)
            {
                try
                {
                    if (bonusRevenus.VerserPourService(sauvegardes.Etat, profils, personne, jour, protection, sauvegardes.Etat.MontantBonus))
                        Logger.LogInfo("Bonus de service expérimental : +" + sauvegardes.Etat.MontantBonus + " dans l'économie du jeu.");
                }
                catch (Exception e) { sauvegardes.SuspendreSuivi("bonus de service non confirmé."); Logger.LogWarning("Bonus de service non confirmé : " + e.Message); }
            }
            if (!sauvegardes.SuiviSain) return;
            VenusMod.EtatResultat resultat = VenusMod.GestionEvenements.Traiter(sauvegardes.Etat, profils, personne, jour, protection, sauvegardes.Etat.PointsSansPilule / 10000.0, sauvegardes.Etat.PointsAvecPilule / 10000.0, tirages.NextDouble());
            if (resultat == VenusMod.EtatResultat.Grossesse) Logger.LogInfo("Suivi de grossesse ajouté au mod ; sauvegardez la partie pour le conserver.");
        }
        catch (Exception e) { Logger.LogWarning("Interaction ignorée par le mod : " + e.Message); }
    }

    private void VenteAutomatique()
    {
        if (sauvegardes == null || !sauvegardes.SuiviSain || sauvegardes.Etat == null || lecture == null || bonusRevenus == null || !bonusRevenus.Disponible) return;
        try
        {
            int jour = lecture.Jour();
            if (!VerifierJour(jour)) return;
            if (VenusMod.VentesAutomatiques.VendreUneFois(sauvegardes.Etat, lecture.AdultesConfirmes(confirms), bonusRevenus, jour))
                Logger.LogInfo("Cocktail vendu automatiquement : +150. Sauvegardez sur le slot chargé.");
        }
        catch
        {
            if (!bonusRevenus.Disponible) sauvegardes.SuspendreSuivi("vente de cocktail non confirmée.");
            throw;
        }
    }

    private string RapportSoiree(string rapport)
    {
        if (sauvegardes == null || !sauvegardes.SuiviSain || lecture == null) return rapport;
        int jour = lecture.Jour();
        if (!VerifierJour(jour)) return rapport;
        return VenusMod.VentesAutomatiques.CompleterRapport(rapport, sauvegardes.Etat, jour);
    }

    private Texture2D ChargerImage(string chemin)
    {
        if (!File.Exists(chemin)) return null;
        var image = new Texture2D(2, 2, TextureFormat.RGB24, false);
        if (!ImageConversion.LoadImage(image, File.ReadAllBytes(chemin))) { Destroy(image); return null; }
        return image;
    }

    private Texture2D ChargerLogo(string dossier, string nom)
    {
        try
        {
            string chemin = Path.Combine(dossier, nom);
            if (!File.Exists(chemin)) { Logger.LogWarning("Logo absent : " + nom + "; texte de remplacement utilisé."); return null; }
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (ImageConversion.LoadImage(image, File.ReadAllBytes(chemin))) return image;
            }
            catch { Destroy(image); throw; }
            Destroy(image);
            Logger.LogWarning("Logo illisible : " + nom + "; texte de remplacement utilisé.");
        }
        catch (Exception e) { Logger.LogWarning("Logo indisponible : " + nom + " : " + e.Message); }
        return null;
    }

    private void Update()
    {
        try { ConsommerProposition(); }
        catch (Exception e) { Logger.LogWarning("Proposition d'intrigue ignorée : " + e.Message); }
        if (Time.unscaledTime < prochainTest) return;
        prochainTest = Time.unscaledTime + 1f;
        Type bureauType = Type.GetType("OfficeBehavior, Assembly-CSharp");
        bool bureauOuvert = bureauType != null && UnityEngine.Object.FindObjectOfType(bureauType) != null;
        visible = (clubType != null && UnityEngine.Object.FindObjectOfType(clubType) != null) || bureauOuvert;
        if (!visible && ouvert) Fermer();
        if (lecture == null || sauvegardes == null || sauvegardes.Etat == null || !sauvegardes.SuiviSain)
        {
            messagesNonLus = 0;
            return;
        }
        try
        {
            int jour = lecture.Jour();
            if (!VerifierJour(jour)) return;
            var profils = lecture.AdultesConfirmes(confirms);
            if (sauvegardes.Etat.ComptabiliserCreche(jour, profils))
            {
                if (sauvegardes.Etat.DernierCoutCrecheSimule > 0 && (bonusRevenus == null || !bonusRevenus.DepenseDisponible))
                    Logger.LogWarning("Frais de crèche non prélevés : économie indisponible ; pas de rattrapage automatique.");
                else if (bonusRevenus != null && bonusRevenus.DepenseDisponible) try
                {
                    var frais = VenusMod.FraisReelsCreche.Prelever(sauvegardes.Etat, bonusRevenus, jour, profils);
                    if (frais == VenusMod.ResultatFraisCreche.NonPreleve) Logger.LogWarning("Frais de crèche non prélevés : solde insuffisant ou économie indisponible ; pas de rattrapage automatique.");
                    else if (frais == VenusMod.ResultatFraisCreche.Preleve && sauvegardes.Etat.DernierCoutCrecheSimule > 0) Logger.LogInfo("Frais de crèche prélevés : " + sauvegardes.Etat.DernierCoutCrecheSimule + ".");
                }
                catch (Exception e)
                {
                    if (!bonusRevenus.Disponible) sauvegardes.SuspendreSuivi("prélèvement de crèche non confirmé.");
                    Logger.LogWarning("Prélèvement de crèche incertain : ne sauvegardez pas, rechargez une copie cohérente. " + e.Message);
                }
            }
            if (!sauvegardes.SuiviSain) return;
            if (!visible) { messagesNonLus = 0; return; }
            VenusMod.Notifications.MettreAJour(sauvegardes.Etat, jour, profils);
            VenusMod.Notifications.MettreAJourCreche(sauvegardes.Etat, jour, profils);
            messagesNonLus = VenusMod.Notifications.NombreNonLusVisibles(sauvegardes.Etat, profils);
            erreurNotifications = null;
        }
        catch (Exception e)
        {
            messagesNonLus = 0;
            if (erreurNotifications != e.Message) Logger.LogWarning("Notifications indisponibles : " + e.Message);
            erreurNotifications = e.Message;
        }
    }

    private Texture2D Couleur(Color couleur)
    {
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, couleur); tex.Apply(); return tex;
    }

    private void Styles()
    {
        if (panneau != null) return;
        fond = Couleur(new Color(0.08f, 0.02f, 0.10f, 1f));
        voile = Couleur(new Color(0.08f, 0.02f, 0.10f, 0.72f));
        rose = Couleur(new Color(0.65f, 0.05f, 0.36f, 1f));
        roseActif = Couleur(new Color(0.94f, 0.26f, 0.58f, 1f));
        panneau = new GUIStyle(GUI.skin.box); panneau.normal.background = fond;
        panneauInterieur = new GUIStyle(GUI.skin.box); panneauInterieur.normal.background = voile;
        bouton = new GUIStyle(GUI.skin.button);
        bouton.normal.background = bouton.hover.background = bouton.active.background = rose;
        bouton.normal.textColor = bouton.hover.textColor = bouton.active.textColor = Color.white;
        bouton.fontSize = 20; bouton.fontStyle = FontStyle.Bold; bouton.wordWrap = true;
        boutonActif = new GUIStyle(bouton);
        boutonActif.normal.background = boutonActif.hover.background = boutonActif.active.background = roseActif;
        titre = new GUIStyle(GUI.skin.label); titre.normal.textColor = Color.white; titre.fontSize = 23; titre.fontStyle = FontStyle.Bold;
        texte = new GUIStyle(titre); texte.fontSize = 16; texte.wordWrap = true;
    }

    private void Ouvrir()
    {
        events = EventSystem.current;
        eventActif = events != null && events.enabled;
        if (eventActif) events.enabled = false;
        ouvert = true;
    }
    private void Fermer()
    {
        ouvert = false;
        vue.FermerDiscussion();
        intriguesVue.Fermer();
        dilemmesVue.Fermer();
        vue.AnnulerAutorisations();
        if (events != null && eventActif) events.enabled = true;
        events = null; eventActif = false;
    }

    private void EtatActiveGUI()
    {
        bool precedent = GUI.enabled;
        try
        {
            GUI.enabled = precedent && evenements != null && sauvegardes.SuiviSain;
            if (GUI.Button(new Rect(400, 295, 230, 45), !sauvegardes.SuiviSain ? "Suivi indisponible" : sauvegardes.Etat.Actif ? "Suivi : ACTIVÉ" : "Suivi : DÉSACTIVÉ", bouton))
            {
                // Les interactions déjà en cours avant le changement ne comptent pas.
                EffacerInteractions();
                sauvegardes.Etat.Actif = !sauvegardes.Etat.Actif;
            }
        }
        finally { GUI.enabled = precedent; }

    }

    private static bool BureauOuvert()
    {
        Type type = Type.GetType("OfficeBehavior, Assembly-CSharp");
        return type != null && UnityEngine.Object.FindObjectOfType(type) != null;
    }

    private void OnGUI()
    {
        if (Time.unscaledTime < messageReposJusqua)
        {
            Styles(); GUI.depth = -1000;
            GUI.Box(new Rect(20, 20, 500, 62), GUIContent.none, panneau);
            GUI.Label(new Rect(35, 30, 470, 45), "Convalescence : cette fille doit encore se reposer.", texte);
        }
        if (!visible) return;
        Styles(); GUI.depth = -1000;
        Matrix4x4 ancienne = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1568f, Screen.height / 882f, 1));
        try
        {
            if (!ouvert)
            {
                if (lecture != null && sauvegardes != null && sauvegardes.Etat != null && sauvegardes.SuiviSain &&
                    sauvegardes.Etat.Actif && BureauOuvert() && RapportTermine() && VenusMod.PreparationMatin.EstMatinApresSoiree(sauvegardes.Etat, lecture.Jour()))
                {
                    try
                    {
                        int jour = lecture.Jour();
                        var profils = lecture.AdultesConfirmes(confirms);
                        var dilemme = VerifierJour(jour) ? VenusMod.DilemmesGrossesse.Prochain(sauvegardes.Etat, profils, jour) : null;
                        var dossier = dilemme == null && VerifierJour(jour) ? VenusMod.Intrigues.ProchainDossier(sauvegardes.Etat, jour) : null;
                        if (dilemme != null && GUI.Button(new Rect(139, 445, 212, 76), "Une fille souhaite\nvous parler", bouton))
                        {
                            if (dilemmesVue.Ouvrir(sauvegardes.Etat, profils, jour, dilemme)) Ouvrir();
                        }
                        bool preparation;
                        lock (verrouProposition) preparation = (propositionEnCours || propositionDisponible) && object.ReferenceEquals(sessionProposition, sauvegardes.Etat) && dossier != null && dossier.Id == dossierProposition;
                        if (dossier != null && preparation)
                        {
                            if (GUI.Button(new Rect(139, 445, 212, 76), "Préparation…\nUtiliser le secours", bouton)) AnnulerProposition();
                        }
                        else if (dossier != null && GUI.Button(new Rect(139, 445, 212, 76), "Une fille souhaite\nvous parler", bouton))
                        {
                            if (intriguesVue.Ouvrir(sauvegardes.Etat, profils, jour, dossier)) Ouvrir();
                            else Logger.LogWarning("Intrigue en attente : les personnes nécessaires ne sont pas disponibles.");
                        }
                    }
                    catch (Exception e) { Logger.LogWarning("Intrigue indisponible : " + e.Message); }
                }
                if (lecture != null && sauvegardes != null && sauvegardes.Etat != null && sauvegardes.SuiviSain &&
                    sauvegardes.Etat.Actif && !BureauOuvert() && RapportTermine() && VenusMod.PreparationMatin.EstMatinApresSoiree(sauvegardes.Etat, lecture.Jour()))
                {
                    try
                    {
                        int jour = lecture.Jour();
                        if (VerifierJour(jour) && (VenusMod.Intrigues.ProchainDossier(sauvegardes.Etat, jour) != null ||
                            VenusMod.DilemmesGrossesse.Prochain(sauvegardes.Etat, lecture.AdultesConfirmes(confirms), jour) != null))
                        {
                            GUI.Box(new Rect(139, 445, 300, 76), GUIContent.none, panneau);
                            GUI.Label(new Rect(154, 455, 270, 60), "Une fille souhaite vous parler. Retrouvez-la au bureau.", texte);
                        }
                    }
                    catch (Exception e) { Logger.LogWarning("Notification d'intrigue indisponible : " + e.Message); }
                }
                if (GUI.Button(new Rect(139, 545, 212, 76), messagesNonLus > 0 ? "Suivi du club\n" + messagesNonLus + " message(s) !" : "Suivi du club\nAPERÇU", bouton)) Ouvrir();
                return;
            }
            if (dilemmesVue.Ouverte)
            {
                try
                {
                    if (lecture == null || sauvegardes == null || sauvegardes.Etat == null || !sauvegardes.SuiviSain || !RapportTermine() ||
                        !VerifierJour(lecture.Jour()) || !VenusMod.PreparationMatin.EstMatinApresSoiree(sauvegardes.Etat, lecture.Jour()) || dilemmesVue.Dessiner(sauvegardes.Etat, lecture.AdultesConfirmes(confirms), lecture.Jour(), BureauOuvert(), panneau)) Fermer();
                }
                catch (Exception e) { Fermer(); Logger.LogWarning("Dilemme indisponible : " + e.Message); }
                return;
            }
            if (intriguesVue.Ouverte)
            {
                try
                {
                    if (lecture == null || sauvegardes == null || sauvegardes.Etat == null || !sauvegardes.SuiviSain || !RapportTermine() ||
                        !VerifierJour(lecture.Jour()) || !VenusMod.PreparationMatin.EstMatinApresSoiree(sauvegardes.Etat, lecture.Jour()) || intriguesVue.Dessiner(sauvegardes.Etat, lecture.AdultesConfirmes(confirms), lecture.Jour(), BureauOuvert(), panneau)) Fermer();
                }
                catch (Exception e) { Fermer(); Logger.LogWarning("Scène d'intrigue indisponible : " + e.Message); }
                return;
            }
            if (vue.DiscussionOuverte && lecture != null && sauvegardes != null && sauvegardes.Etat != null && sauvegardes.SuiviSain)
            {
                try { vue.DessinerScene(new Rect(0, 0, 1568, 882), lecture.AdultesConfirmes(confirms), sauvegardes.Etat, lecture.Jour(), BureauOuvert(), panneau); }
                catch (Exception e) { vue.FermerDiscussion(); Logger.LogWarning("Discussion indisponible : " + e.Message); }
                return;
            }
            GUI.Box(new Rect(340, 90, 890, 720), GUIContent.none, panneau);
            Texture2D image = onglet == 2 ? creche : cabinet;
            if (image != null) GUI.DrawTexture(new Rect(350, 100, 870, 700), image, ScaleMode.ScaleAndCrop);
            // L'image est posée sur un fond opaque : le voile ne révèle pas le jeu derrière.
            GUI.Box(new Rect(375, 130, 820, 630), GUIContent.none, panneauInterieur);
            GUI.Label(new Rect(400, 140, 670, 35), "Suivi du club — version expérimentale", titre);
            if (GUI.Button(new Rect(1110, 140, 60, 40), "X", bouton)) Fermer();
            if (GUI.Button(new Rect(400, 190, 230, 55), "Grossesses", onglet == 0 ? boutonActif : bouton)) { vue.AnnulerAutorisations(); onglet = 0; }
            if (GUI.Button(new Rect(660, 190, 230, 55), "Lactation", onglet == 1 ? boutonActif : bouton)) { vue.AnnulerAutorisations(); onglet = 1; }
            if (GUI.Button(new Rect(920, 190, 230, 55), "Crèche", onglet == 2 ? boutonActif : bouton)) { vue.AnnulerAutorisations(); onglet = 2; }
            if (sauvegardes != null && sauvegardes.Etat != null && lecture != null && sauvegardes.SuiviSain)
            {
                try { VerifierJour(lecture.Jour()); }
                catch (Exception e) { sauvegardes.SuspendreSuivi("lecture du jour impossible."); Logger.LogWarning("Jour indisponible : " + e.Message); }
            }
            string statut = sauvegardes == null ? "Persistance indisponible : aucun réglage ne peut être modifié." : sauvegardes.Statut;
            if (bonusRevenus != null && !bonusRevenus.Disponible)
                statut = "Économie bloquée : résultat incertain. Ne sauvegardez pas ; rechargez une copie et vérifiez le solde.";
            GUI.Label(new Rect(400, 255, 740, 45), statut, texte);
            if (sauvegardes != null && !sauvegardes.SuiviSain)
            {
                GUI.Label(new Rect(400, 315, 740, 100), "Suivi suspendu pour protéger vos données. Rechargez une sauvegarde et ses données du mod cohérentes.", texte);
                return;
            }
            if (onglet == 0 && lecture != null && sauvegardes != null && sauvegardes.Etat != null)
            {
                bool ancienEtatGUI = GUI.enabled;
                try
                {
                    GUI.enabled = ancienEtatGUI && sauvegardes.SuiviSain;
                    EtatActiveGUI();
                    int jour = lecture.Jour();
                    var profils = lecture.AdultesConfirmes(confirms);
                    vue.Dessiner(new Rect(400, 355, 750, 375), profils, sauvegardes.Etat, jour);
                }
                catch (Exception e) { GUI.Label(new Rect(400, 355, 740, 80), "Lecture indisponible : " + e.Message, texte); }
                finally { GUI.enabled = ancienEtatGUI; }
            }
            else if ((onglet == 1 || onglet == 2) && lecture != null && sauvegardes != null && sauvegardes.Etat != null)
            {
                bool ancienEtatGUI = GUI.enabled;
                try
                {
                    GUI.enabled = ancienEtatGUI && sauvegardes.SuiviSain;
                    int jour = lecture.Jour();
                    var profils = lecture.AdultesConfirmes(confirms);
                    vue.DessinerSynthese(new Rect(400, 315, 750, 415), profils, sauvegardes.Etat, jour, onglet == 2, bonusRevenus != null && bonusRevenus.Disponible && evenements != null && sauvegardes.SuiviSain, bonusRevenus != null && bonusRevenus.DepenseDisponible && sauvegardes.SuiviSain, EffacerInteractions);
                }
                catch (Exception e) { GUI.Label(new Rect(400, 315, 740, 80), "Lecture indisponible : " + e.Message, texte); }
                finally { GUI.enabled = ancienEtatGUI; }
            }
            else GUI.Label(new Rect(400, 315, 740, 80), "Chargez une sauvegarde compatible pour consulter le suivi.", texte);
        }
        finally { GUI.matrix = ancienne; }
    }
    private void OnDestroy()
    {
        Fermer();
        AnnulerProposition();
        SceneManager.sceneLoaded -= SceneChargee;
        if (evenements != null) evenements.Dispose();
        if (pontRepos != null) pontRepos.Dispose();
        if (pontDocuments != null) pontDocuments.Dispose();
        if (ventes != null) ventes.Dispose();
        if (fermetureIntrigues != null) fermetureIntrigues.Dispose();
        if (sauvegardes != null) sauvegardes.Dispose();
        if (fond != null) Destroy(fond);
        if (voile != null) Destroy(voile);
        if (rose != null) Destroy(rose);
        if (roseActif != null) Destroy(roseActif);
        if (cabinet != null) Destroy(cabinet);
        if (creche != null) Destroy(creche);
        if (logoFille != null) Destroy(logoFille);
        if (logoGarcon != null) Destroy(logoGarcon);
        if (logoJumeaux != null) Destroy(logoJumeaux);
        if (logoGrossesse != null) Destroy(logoGrossesse);
        if (logoLait != null) Destroy(logoLait);
    }
}

