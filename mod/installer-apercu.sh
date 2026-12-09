#!/usr/bin/env bash
set -euo pipefail

JEU="$HOME/Téléchargements/VCHH v9.5.0.1"
MANAGED="$JEU/Venus's Club Happy Hour_Data/Managed"
CORE="$JEU/BepInEx/core"
PLUGINS="$JEU/BepInEx/plugins"
DEST="$PLUGINS/VenusClubApercu.dll"
ASSETS="$PLUGINS/VenusClubAssets"
SRC="$(cd -- "$(dirname -- "$0")" && pwd)"

if [ ! -d "$PLUGINS" ] || [ ! -f "$CORE/BepInEx.dll" ]; then
  echo "Installation BepInEx introuvable. Rien n'a été modifié." >&2
  exit 1
fi
if ! command -v pgrep >/dev/null 2>&1; then
  echo "La commande pgrep est nécessaire. Fermez le jeu avant l'installation." >&2
  exit 1
fi
if pgrep -f '[V]enus.s Club Happy Hour.exe' >/dev/null 2>&1; then
  echo "Le jeu semble encore ouvert. Fermez-le avant l'installation ; rien n'a été modifié." >&2
  exit 1
else
  code=$?
  if [ "$code" -ne 1 ]; then echo "Vérification du processus impossible (pgrep : $code). Rien n'a été modifié." >&2; exit 1; fi
fi
if ! command -v mcs >/dev/null 2>&1; then
  echo "Compilateur Mono mcs introuvable. Rien n'a été modifié." >&2
  exit 1
fi
for fichier in "$CORE/0Harmony.dll" "$MANAGED/mscorlib.dll" "$MANAGED/UnityEngine.CoreModule.dll" "$SRC/ia/consignes.txt" "$SRC/ia/consignes-intrigues.txt" "$SRC/ia/cadre-intrigues.txt" "$SRC/ia/preparer-ia.py" "$SRC/ia/personnalites.txt" "$SRC/ia/modele.txt" "$SRC/../assets-mod/cabinet-medical.jpg" "$SRC/../assets-mod/creche.jpg"; do
  if [ ! -f "$fichier" ]; then echo "Fichier requis introuvable : $fichier. Rien n'a été modifié." >&2; exit 1; fi
done
for logo in bebe-fille.png bebe-garcon.png bebes-jumeaux.png femme-enceinte.png tire-lait.png; do
  if [ ! -f "$SRC/../assets-mod/logos/$logo" ]; then echo "Logo requis introuvable : $logo. Rien n'a été modifié." >&2; exit 1; fi
done
TEMP="$(mktemp -d)"
NOUVEAU=""
nettoyer() { rm -rf -- "$TEMP"; if [ -n "$NOUVEAU" ]; then rm -f -- "$NOUVEAU"; fi; }
trap nettoyer EXIT

mcs -target:library \
  -out:"$TEMP/VenusClubApercu.dll" \
  -r:"$MANAGED/System.Runtime.Serialization.dll" \
  -r:"$MANAGED/System.Xml.dll" \
  -r:"$CORE/BepInEx.dll" \
  -r:"$CORE/0Harmony.dll" \
  -r:"$MANAGED/UnityEngine.dll" \
  -r:"$MANAGED/UnityEngine.CoreModule.dll" \
  -r:"$MANAGED/UnityEngine.IMGUIModule.dll" \
  -r:"$MANAGED/UnityEngine.TextRenderingModule.dll" \
  -r:"$MANAGED/UnityEngine.ImageConversionModule.dll" \
  -r:"$MANAGED/UnityEngine.JSONSerializeModule.dll" \
  -r:"$MANAGED/UnityEngine.UI.dll" \
  -r:"$MANAGED/UnityEngine.UIModule.dll" \
  "$SRC/VenusEtat.cs" "$SRC/VenusDilemmes.cs" "$SRC/VenusPlanning.cs" "$SRC/VenusReputation.cs" "$SRC/VenusDilemmesUI.cs" "$SRC/VenusIntrigues.cs" "$SRC/VenusEnergieIntrigue.cs" "$SRC/VenusMatin.cs" "$SRC/VenusPontMatin.cs" "$SRC/VenusIntriguesUI.cs" "$SRC/VenusLectureJeu.cs" "$SRC/VenusAffection.cs" "$SRC/VenusRessources.cs" "$SRC/VenusConsentement.cs" "$SRC/VenusDialogues.cs" "$SRC/VenusProfilUI.cs" "$SRC/VenusApercuConnecte.cs" \
  "$SRC/VenusStockage.cs" "$SRC/VenusSession.cs" "$SRC/VenusSauvegardeIntegration.cs" "$SRC/VenusNotifications.cs" \
  "$SRC/VenusSuiviInteractions.cs" "$SRC/VenusEvenementsJeu.cs" "$SRC/VenusRepos.cs" "$SRC/VenusPontRepos.cs" "$SRC/VenusPontDocuments.cs" "$SRC/VenusGestionEvenements.cs" "$SRC/VenusPontVentes.cs"

# Les fichiers utilisateur ne sont jamais écrasés à une mise à jour.
IA="$JEU/BepInEx/config/VenusClubIA"
mkdir -p "$IA"
for fichier in consignes.txt consignes-intrigues.txt cadre-intrigues.txt personnalites.txt modele.txt; do
  if [ ! -e "$IA/$fichier" ]; then cp -- "$SRC/ia/$fichier" "$IA/$fichier"; fi
done

# Outil de préchargement fourni par le mod : remplacement atomique sans suivre de lien cible.
NOUVEAU="$(mktemp "$IA/.preparer-ia-XXXXXX")"
cp -- "$SRC/ia/preparer-ia.py" "$NOUVEAU"
mv -f -- "$NOUVEAU" "$IA/preparer-ia.py"
NOUVEAU=""

# Sauvegarde et préparation avant de remplacer l'aperçu précédent.
if [ -f "$DEST" ]; then
  BACKUP="$(mktemp -d "$HOME/venus-apercu-avant-XXXXXX")"
  cp -p -- "$DEST" "$BACKUP/VenusClubApercu.dll"
  echo "Ancien aperçu sauvegardé dans : $BACKUP"
fi
mkdir -p "$ASSETS"
for image in cabinet-medical.jpg creche.jpg; do
  if [ ! -e "$ASSETS/$image" ]; then
    cp -- "$SRC/../assets-mod/$image" "$ASSETS/$image"
  fi
done
# Les logos font partie du mod et sont mis à jour à chaque installation.
# Chaque remplacement utilise un fichier temporaire dans le même dossier.
mkdir -p "$ASSETS/logos"
for logo in bebe-fille.png bebe-garcon.png bebes-jumeaux.png femme-enceinte.png tire-lait.png; do
  NOUVEAU="$(mktemp "$ASSETS/logos/.logo-XXXXXX")"
  cp -- "$SRC/../assets-mod/logos/$logo" "$NOUVEAU"
  mv -f -- "$NOUVEAU" "$ASSETS/logos/$logo"
  NOUVEAU=""
done
# Remplacement atomique dans le même dossier : ne suit pas un éventuel lien du nom cible.
NOUVEAU="$(mktemp "$PLUGINS/.VenusClubApercu-XXXXXX")"
cp -- "$TEMP/VenusClubApercu.dll" "$NOUVEAU"
mv -f -- "$NOUVEAU" "$DEST"
NOUVEAU=""
echo "Version expérimentale installée. Le suivi est désactivé par défaut ; sauvegardez après modification."
