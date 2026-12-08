using System;
using System.Reflection;

namespace VenusMod
{
    // Reconstruction des chemins utilisés par StaticDialogElements : aucune écriture dans le jeu.
    public static class RessourcesDialogues
    {
        private static string TexteStatique(Type type, string nom)
        {
            if (type == null) return null;
            FieldInfo f = type.GetField(nom, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            return f != null && f.FieldType == typeof(string) ? f.GetValue(null) as string : null;
        }
        public static string CheminBureau(Type type)
        {
            string dossier = TexteStatique(type, "MAIN_DIALOG_BACKGROUNDS_DIRECTORY");
            string image = TexteStatique(type, "DIALOG_BACKGROUNDS_NAME_OFFICE");
            return String.IsNullOrEmpty(dossier) || String.IsNullOrEmpty(image) ? null : dossier + image;
        }
        public static string CheminPortrait(ProfilJeu profil, Type type)
        {
            if (profil == null || profil.Age < 18 || profil.Source == null || String.IsNullOrWhiteSpace(profil.Dossier) ||
                profil.Dossier.IndexOfAny(new [] { '/', '\\', ':', '\0' }) >= 0 || profil.Dossier == "." || profil.Dossier == "..") return null;
            FieldInfo ext = profil.Source.GetType().GetField("external", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            // Comme le jeu : un pack externe emploie le sprite déjà chargé, pas Resources.
            if (ext == null || ext.FieldType != typeof(bool) || (bool)ext.GetValue(profil.Source)) return null;
            string filles = TexteStatique(type, "GIRLS_FOLDER"), images = TexteStatique(type, "IMAGES_FOLDER"), fichier = TexteStatique(type, "PORTRAIT_FILE_NO_EXTENSION");
            return String.IsNullOrEmpty(filles) || String.IsNullOrEmpty(images) || String.IsNullOrEmpty(fichier) ? null : filles + profil.Dossier + "/" + images + fichier;
        }
    }
}
