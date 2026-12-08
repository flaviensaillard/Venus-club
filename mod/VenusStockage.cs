using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Runtime.Serialization.Json;

namespace VenusMod
{
    [Serializable]
    public sealed class EnveloppePartie
    {
        public int Version = 1;
        public string EmpreinteSauvegarde;
        public EtatPartie Etat;
    }

    // Stockage annexe : ne modifie jamais le fichier de sauvegarde du jeu.
    // En cas de doute (sauvegarde modifiee, copie d'un autre emplacement,
    // lecture impossible), echoue explicitement au lieu de remettre a zero.
    public sealed class Stockage
    {
        private readonly string dossier;
        public Stockage(string dossierMod)
        {
            if (String.IsNullOrEmpty(dossierMod)) throw new ArgumentException("Dossier requis.");
            dossier = Path.GetFullPath(dossierMod);
        }

        public static string EmpreinteFichier(string cheminSauvegarde)
        {
            using (var stream = File.OpenRead(cheminSauvegarde))
            using (var sha = SHA256.Create())
                return Hex(sha.ComputeHash(stream));
        }

        private static string Hex(byte[] octets)
        {
            return BitConverter.ToString(octets).Replace("-", "").ToLowerInvariant();
        }

        private string CheminSlot(string nomSlot)
        {
            if (String.IsNullOrWhiteSpace(nomSlot) || Path.GetFileName(nomSlot) != nomSlot || nomSlot == "." || nomSlot == "..")
                throw new ArgumentException("Nom de sauvegarde invalide.");
            using (var sha = SHA256.Create())
                return Path.Combine(dossier, "slot-" + Hex(sha.ComputeHash(Encoding.UTF8.GetBytes(nomSlot))) + ".json");
        }

        public EtatPartie Charger(string nomSlot, string cheminSauvegarde)
        {
            string chemin = CheminSlot(nomSlot);
            if (!File.Exists(chemin)) return null;
            string empreinte = EmpreinteFichier(cheminSauvegarde);
            EnveloppePartie contenu;
            using (var fichier = File.OpenRead(chemin))
                contenu = (EnveloppePartie)new DataContractJsonSerializer(typeof(EnveloppePartie)).ReadObject(fichier);
            if (contenu == null || contenu.Version != 1 || contenu.Etat == null ||
                !String.Equals(contenu.EmpreinteSauvegarde, empreinte, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Données du mod incompatibles ou sauvegarde du jeu modifiée ; aucune donnée n'a été appliquée.");
            return contenu.Etat;
        }

        // L'appelant doit appeler ceci seulement après avoir vérifié que la sauvegarde
        // du jeu est terminée et correspond à la partie actuellement chargée.
        public void Enregistrer(string nomSlot, string cheminSauvegarde, EtatPartie etat)
        {
            if (etat == null) throw new ArgumentNullException("etat");
            string chemin = CheminSlot(nomSlot);
            var enveloppe = new EnveloppePartie { EmpreinteSauvegarde = EmpreinteFichier(cheminSauvegarde), Etat = etat };
            string json;
            var serializer = new DataContractJsonSerializer(typeof(EnveloppePartie));
            using (var flux = new MemoryStream())
            {
                serializer.WriteObject(flux, enveloppe);
                flux.Position = 0;
                var verification = (EnveloppePartie)serializer.ReadObject(flux);
                if (verification == null || verification.Etat == null || verification.Etat.Personnages == null || verification.Etat.Alertes == null)
                    throw new InvalidDataException("La vérification des données du mod a échoué ; fichier précédent conservé.");
                json = Encoding.UTF8.GetString(flux.ToArray());
            }
            Directory.CreateDirectory(dossier);
            string temporaire = Path.Combine(dossier, ".tmp-" + Guid.NewGuid().ToString("N"));
            try
            {
                using (var fichier = new FileStream(temporaire, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(fichier, new UTF8Encoding(false)))
                {
                    writer.Write(json);
                    writer.Flush();
                    fichier.Flush(true);
                }
                if (File.Exists(chemin))
                    File.Replace(temporaire, chemin, chemin + ".bak");
                else
                    File.Move(temporaire, chemin);
            }
            finally
            {
                if (File.Exists(temporaire)) File.Delete(temporaire);
            }
        }
    }
}
