using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace VenusMod
{
    // Liste limitée aux dossiers dont la majorité a été confirmée par l'utilisateur.
    public static class PacksConfirmes
    {
        public static HashSet<string> Creer()
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
                "Alaina Dawson", "Alecia Fox", "Alex Tanner", "Alice Pink", "Anastasia Knight",
                "Anjelica", "Baby Bamby", "Becky Summers", "Bonnie Rotten", "Chloe Cherry",
                "Coco Koma", "Coco Lovelock", "Dolly Little", "Elsa Jean", "Gina Valentina",
                "Hannah Hawthorne", "Hannah Hays", "Ivy Aura", "Jia Lissa", "Juniper Ren",
                "Kimmy Granger", "Kylee Reese", "Lexi Lore", "Lilith Lee", "Lily Larimar",
                "Lily Rader", "Little Caprice", "Maria Kazi", "Piper Perri"
            };
        }
    }

    // Adaptateur en lecture seule : ne modifie ni objet du jeu ni sauvegarde.
    public sealed class ProfilJeu
    {
        public string Nom;
        public string Dossier;
        public int Age;
        public object Portrait;
        public object Source;
        // Énergie du jeu en lecture seule ; null si le champ ou son échelle est inconnu.
        public float? Energie;
        // Valeurs brutes facultatives : leur échelle et leur sens ne sont pas validés.
        public float? Affection, Ouverture;
        public int? BratFactor;
    }

    public static class DialogueGrossesse
    {
        public static bool PeutDiscuter(ProfilJeu profil, PersonnageEtat personne, int jour)
        {
            if (profil == null || personne == null || profil.Age < 18 || !personne.Eligible ||
                !String.Equals(profil.Dossier, personne.Identifiant, StringComparison.OrdinalIgnoreCase) || personne.GrossesseTest || jour < 0) return false;
            return personne.Enceinte ? jour >= personne.DateDebutGrossesse : personne.EnLactation(jour);
        }
        // Les seuils sont provisoires et n'évaluent pas la santé mentale.
        public static string Message(ProfilJeu profil, PersonnageEtat personne, int jour)
        {
            if (profil == null || personne == null || profil.Age < 18 || !personne.Eligible || !String.Equals(profil.Dossier, personne.Identifiant, StringComparison.OrdinalIgnoreCase) || !personne.Enceinte || personne.GrossesseTest || jour < personne.DateDebutGrossesse)
                return null;
            string situation;
            if (!profil.Energie.HasValue || Single.IsNaN(profil.Energie.Value) || Single.IsInfinity(profil.Energie.Value) || profil.Energie.Value < 0 || profil.Energie.Value > 100) situation = "Je ne sais pas encore comment je me sens aujourd'hui. ";
            else if (profil.Energie.Value < 30) situation = "Je suis crevée, et cette grossesse me fout les jetons. ";
            else if (profil.Energie.Value < 70) situation = "J'ai besoin qu'on parle franchement de cette grossesse. ";
            else situation = "Je tiens le coup, mais il faut qu'on parle de ce bébé. ";
            situation += personne.Temperament == TemperamentMod.Reservee ? "J'hésite à le dire, mais je ne vais pas faire semblant que tout va bien. " :
                personne.Temperament == TemperamentMod.Directe ? "Je préfère en parler franchement : c'est mon corps qui encaisse. " : "Essayons de trouver une bonne suite, même si c'est un sacré bordel. ";
            if (personne.BienEtre < 30) situation += "J'aurais besoin de réconfort. ";
            else if (personne.BienEtre >= 70) situation += "Je me sens soutenue. ";
            string preference = EtatPartie.PreferenceNaissance(personne.Identifiant) == ChoixNaissance.Creche
                ? "Je préférerais que l'enfant aille à la crèche. " : "Je préférerais un placement. ";
            return situation + preference + "Je sais que la décision finale vous revient ; je souhaite être écoutée.";
        }
        public static string ReactionSoutien(PersonnageEtat personne)
        {
            if (personne == null) return "Merci.";
            if (personne.Temperament == TemperamentMod.Reservee) return "Merci... Ça me soulage de ne pas être seule avec tout ça.";
            if (personne.Temperament == TemperamentMod.Directe) return "D'accord. Alors ne me laisse pas tomber quand ça deviendra compliqué.";
            return "Merci. On va traverser ce bordel ensemble.";
        }

    }

    public sealed class LectureJeu
    {
        private readonly FieldInfo jour;
        private readonly FieldInfo employes;

        public LectureJeu(Type typeClub, Type typeDonnees)
        {
            if (typeClub == null || typeDonnees == null) throw new ArgumentNullException();
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            jour = typeClub.GetField("day", flags);
            employes = typeDonnees.GetField("recruitedGirlsList", flags);
            if (jour == null || jour.FieldType != typeof(int) || employes == null)
                throw new InvalidOperationException("Version du jeu incompatible : champs attendus absents.");
        }

        public int Jour()
        {
            return (int)jour.GetValue(null);
        }

        private static object Valeur(object objet, string nom)
        {
            FieldInfo champ = objet.GetType().GetField(nom, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (champ == null) throw new InvalidOperationException("Champ de personnage absent : " + nom);
            return champ.GetValue(objet);
        }

        // L'échelle 0–100 est provisoire. En dehors de cette plage, on n'interprète pas la valeur.
        public static float? EnergieDe(object personne)
        {
            if (personne == null) return null;
            FieldInfo champ = personne.GetType().GetField("energy", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (champ == null || champ.FieldType != typeof(float)) return null;
            float valeur = (float)champ.GetValue(personne);
            if (Single.IsNaN(valeur) || Single.IsInfinity(valeur) || valeur < 0 || valeur > 100) return null;
            return valeur;
        }

        private static float? NombreReel(object personne, string nom)
        {
            FieldInfo f = personne.GetType().GetField(nom, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f == null || f.FieldType != typeof(float)) return null;
            float n = (float)f.GetValue(personne);
            return Single.IsNaN(n) || Single.IsInfinity(n) ? (float?)null : n;
        }
        private static int? NombreEntier(object personne, string nom)
        {
            FieldInfo f = personne.GetType().GetField(nom, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return f == null || f.FieldType != typeof(int) ? (int?)null : (int)f.GetValue(personne);
        }

        // Le dictionnaire de confirmations vient d'une source distincte du champ age.
        // Il n'existe aucune confirmation automatique : sans liste explicite, aucun
        // personnage n'est eligible. Un seul dossier duplique invalide les doublons.
        public List<ProfilJeu> AdultesConfirmes(ISet<string> dossiersConfirmes)
        {
            var resultat = new List<ProfilJeu>();
            if (dossiersConfirmes == null || dossiersConfirmes.Count == 0) return resultat;
            IEnumerable liste = employes.GetValue(null) as IEnumerable;
            if (liste == null) return resultat;
            var provisoire = new List<ProfilJeu>();
            var comptes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (object personne in liste)
            {
                if (personne == null) continue;
                string nom = Valeur(personne, "name") as string;
                string dossier = Valeur(personne, "folderName") as string;
                object ageBrut = Valeur(personne, "age");
                if (String.IsNullOrWhiteSpace(dossier)) continue;
                int nombre;
                comptes.TryGetValue(dossier, out nombre);
                comptes[dossier] = nombre + 1;
                if (!(ageBrut is int) || (int)ageBrut < 18 || !dossiersConfirmes.Contains(dossier)) continue;
                provisoire.Add(new ProfilJeu { Nom = nom, Dossier = dossier, Age = (int)ageBrut, Portrait = Valeur(personne, "portrait"), Source = personne, Energie = EnergieDe(personne), Affection = NombreReel(personne, "affection"), Ouverture = NombreReel(personne, "openness"), BratFactor = NombreEntier(personne, "bratFactor") });
            }
            foreach (ProfilJeu personne in provisoire)
                if (comptes[personne.Dossier] == 1) resultat.Add(personne);
            return resultat;
        }
    }
}
