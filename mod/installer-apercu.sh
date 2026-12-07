#!/usr/bin/env bash
set -euo pipefail

JEU="$HOME/Téléchargements/VCHH v9.5.0.1"
MANAGED="$JEU/Venus's Club Happy Hour_Data/Managed"
CORE="$JEU/BepInEx/core"
PLUGINS="$JEU/BepInEx/plugins"
DEST="$PLUGINS/VenusClubApercu.dll"
ASSETS="$PLUGINS/VenusClubAssets"
SRC="$(cd -- "$(dirname -- "$0")" && pwd)"

if [ -e "$ASSETS" ]; then
  echo "Le dossier d'images existe déjà ; rien n'a été écrasé : $ASSETS" >&2
  exit 1
fi
if [ ! -d "$PLUGINS" ] || [ ! -f "$CORE/BepInEx.dll" ]; then
  echo "Installation BepInEx introuvable. Rien n'a été modifié." >&2
  exit 1
fi
TEMP="$(mktemp -d)"
trap 'rm -rf -- "$TEMP"' EXIT

mcs -target:library \
  -out:"$TEMP/VenusClubApercu.dll" \
  -r:"$CORE/BepInEx.dll" \
  -r:"$MANAGED/UnityEngine.dll" \
  -r:"$MANAGED/UnityEngine.CoreModule.dll" \
  -r:"$MANAGED/UnityEngine.IMGUIModule.dll" \
  -r:"$MANAGED/UnityEngine.TextRenderingModule.dll" \
  -r:"$MANAGED/UnityEngine.ImageConversionModule.dll" \
  -r:"$MANAGED/UnityEngine.UI.dll" \
  -r:"$MANAGED/UnityEngine.UIModule.dll" \
  "$SRC/VenusEtat.cs" "$SRC/VenusLectureJeu.cs" "$SRC/VenusProfilUI.cs" "$SRC/VenusApercuConnecte.cs"

# Sauvegarde et préparation avant de remplacer l'aperçu précédent.
if [ -f "$DEST" ]; then
  BACKUP="$(mktemp -d "$HOME/venus-apercu-avant-XXXXXX")"
  cp -p -- "$DEST" "$BACKUP/VenusClubApercu.dll"
  echo "Ancien aperçu sauvegardé dans : $BACKUP"
fi
mkdir "$ASSETS"
cp -- "$SRC/../assets-mod/cabinet-medical.jpg" "$ASSETS/"
cp -- "$SRC/../assets-mod/creche.jpg" "$ASSETS/"
cp -- "$TEMP/VenusClubApercu.dll" "$DEST"
echo "Aperçu connecté installé. Aucune mécanique active et aucun réglage sauvegardé."
