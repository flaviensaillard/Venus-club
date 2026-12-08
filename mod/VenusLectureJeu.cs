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
                provisoire.Add(new ProfilJeu { Nom = nom, Dossier = dossier, Age = (int)ageBrut, Portrait = Valeur(personne, "portrait"), Source = personne });
            }
            foreach (ProfilJeu personne in provisoire)
                if (comptes[personne.Dossier] == 1) resultat.Add(personne);
            return resultat;
        }
    }
}
