using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;

namespace VenusMod
{
    public sealed class ScenarioGrossesse
    {
        public string Titre, Consigne, Texte;
        public ScenarioGrossesse(string titre, string consigne, string texte) { Titre = titre; Consigne = consigne; Texte = texte; }
    }
    public static class ScenariosGrossesse
    {
        // Ces répliques sont une solution de secours : les choix et effets restent codés par le mod.
        public static readonly ScenarioGrossesse[] Tous = {
            new ScenarioGrossesse("Annonce", "Elle annonce sa grossesse et demande une discussion franche.", "J'ai quelque chose à te dire : je suis enceinte. Je ne vais pas faire semblant que ça ne change rien. On en parle franchement ?"),
            new ScenarioGrossesse("Inquiétudes", "Elle parle de ses inquiétudes et de ce qu'elle ressent.", "Je fais la dure, mais cette grossesse me fout les jetons. J'ai besoin de savoir que je ne vais pas gérer ce bordel toute seule."),
            new ScenarioGrossesse("Fatigue et travail", "Elle discute de sa fatigue et de son travail au club.", "Je suis crevée. Je veux bien parler du boulot, mais pas comme si mon corps ne prenait rien dans la figure."),
            new ScenarioGrossesse("Continuer la grossesse", "Elle aborde la possibilité de poursuivre la grossesse, sans imposer une décision.", "Si je garde ce bébé, on fait quoi ensuite ? J'ai besoin d'un vrai plan, pas juste d'un sourire et d'un vague on verra."),
            new ScenarioGrossesse("Interruption", "Elle évoque une interruption possible et ses sentiments, sans prendre de décision.", "Il faut aussi qu'on parle d'une interruption. Ce n'est pas une petite décision, alors ne me raconte pas de conneries pour éviter le sujet."),
            new ScenarioGrossesse("Après la naissance", "Elle parle de l'organisation après la naissance, crèche ou placement.", "Et après l'accouchement ? La crèche ou un placement, ce n'est pas pareil. Je veux qu'on discute des deux avant de décider."),
            new ScenarioGrossesse("Relation et confiance", "Elle parle de confiance et de la façon dont elle se sent traitée.", "Je veux savoir si tu m'écoutes vraiment ou si tu cherches juste à régler un problème. Ça me concerne en premier lieu."),
            new ScenarioGrossesse("Approche du terme", "Elle évoque l'approche de l'accouchement et la préparation.", "Le terme approche et ça devient sacrément concret. On ferait mieux de préparer la suite plutôt que d'attendre la dernière minute."),
            new ScenarioGrossesse("Retour au club", "Elle parle du repos et de son retour après l'accouchement, sans promettre d'effet du jeu.", "Après la naissance, j'aurai besoin de souffler. On parlera du retour au club quand je saurai comment je me sens."),
            new ScenarioGrossesse("Lactation", "Elle aborde la lactation après la naissance avec franchise, sans promesse sur la mécanique.", "Et pour le lait, on va aussi devoir en parler franchement. Je veux comprendre ce que tu comptes faire, pas découvrir ça au dernier moment.")
        };
    }

    // Ollama est facultatif au niveau technique : premier modèle installé, API locale uniquement.
    // Jamais d'action de jeu depuis sa réponse ; aucun nom ou chemin envoyé.
    public sealed class OllamaDialogues
    {
        private static int occupe;
        [DataContract] private sealed class Modeles { [DataMember(Name="models")] public Modele[] Elements; }
        [DataContract] private sealed class Modele { [DataMember(Name="name")] public string Nom; }
        [DataContract] private sealed class Demande { [DataMember(Name="model")] public string Modele; [DataMember(Name="prompt")] public string Prompt; [DataMember(Name="stream")] public bool Flux; }
        [DataContract] private sealed class Reponse { [DataMember(Name="response")] public string Texte; }
        private static T Lire<T>(Stream flux) { return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(flux); }
        private static byte[] Ecrire<T>(T objet) { using (var m = new MemoryStream()) { new DataContractJsonSerializer(typeof(T)).WriteObject(m, objet); return m.ToArray(); } }
        private static byte[] LireBorne(Stream flux, int maximum)
        {
            using (var m = new MemoryStream()) { byte[] b = new byte[4096]; int n; while ((n = flux.Read(b, 0, b.Length)) > 0) { if (m.Length + n > maximum) throw new IOException("Réponse trop longue."); m.Write(b, 0, n); } return m.ToArray(); }
        }
        private static T Requete<T>(string chemin, byte[] corps, int delai)
        {
            // Adresse figée pour ne pas exposer des données à un service distant.
            var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:11434" + chemin);
            req.Proxy = null; req.AllowAutoRedirect = false; req.Timeout = delai; req.ReadWriteTimeout = delai;
            if (corps != null) { req.Method = "POST"; req.ContentType = "application/json"; req.ContentLength = corps.Length; using (var s = req.GetRequestStream()) s.Write(corps, 0, corps.Length); }
            using (var rep = req.GetResponse()) using (var flux = rep.GetResponseStream()) using (var m = new MemoryStream(LireBorne(flux, 262144))) return Lire<T>(m);
        }
        public void Generer(ScenarioGrossesse scenario, ProfilJeu profil, PersonnageEtat personne, Action<string> termine)
        {
            if (scenario == null || profil == null || personne == null || termine == null || profil.Age < 18 || !personne.Eligible || !String.Equals(profil.Dossier, personne.Identifiant, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Contexte de dialogue invalide.");
            string energie = profil.Energie.HasValue ? profil.Energie.Value.ToString("0", System.Globalization.CultureInfo.InvariantCulture) : "inconnue";
            string affection = profil.Affection.HasValue ? profil.Affection.Value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : "inconnue";
            string ouverture = profil.Ouverture.HasValue ? profil.Ouverture.Value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : "inconnue";
            string brat = profil.BratFactor.HasValue ? profil.BratFactor.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "inconnu";
            string contexte = "Écris uniquement une réplique courte en français, deux phrases maximum, pour une femme adulte dans un jeu de gestion fictif, sans nom, sans instructions ni choix. Ton direct, naturel. Sujet : " + scenario.Consigne + " Énergie du personnage (échelle non confirmée) : " + energie + ". Valeurs brutes non interprétées : affection " + affection + ", openness " + ouverture + ", bratFactor " + brat + ". Tempérament fictif du mod : " + personne.Temperament + ". Ne décide aucune action et ne mentionne pas ces données techniques.";
            if (Interlocked.CompareExchange(ref occupe, 1, 0) != 0) { termine(null); return; }
            ThreadPool.QueueUserWorkItem(delegate {
                string texte = null;
                try {
                    Modeles modeles = Requete<Modeles>("/api/tags", null, 3000);
                    if (modeles != null && modeles.Elements != null && modeles.Elements.Length > 0 && modeles.Elements[0] != null && !String.IsNullOrWhiteSpace(modeles.Elements[0].Nom)) {
                        Reponse rep = Requete<Reponse>("/api/generate", Ecrire(new Demande { Modele = modeles.Elements[0].Nom, Prompt = contexte, Flux = false }), 45000);
                        if (rep != null && !String.IsNullOrWhiteSpace(rep.Texte)) { texte = rep.Texte.Trim(); if (texte.Length > 320) texte = texte.Substring(0, 320); }
                    }
                } catch (Exception) { /* secours silencieux, pas de données de dialogue dans les journaux */ }
                Interlocked.Exchange(ref occupe, 0);
                termine(texte);
            });
        }
    }
}
