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
TEMP="$(mktemp -d)"
trap 'rm -rf -- "$TEMP"' EXIT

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
  "$SRC/VenusEtat.cs" "$SRC/VenusLectureJeu.cs" "$SRC/VenusRessources.cs" "$SRC/VenusConsentement.cs" "$SRC/VenusDialogues.cs" "$SRC/VenusProfilUI.cs" "$SRC/VenusApercuConnecte.cs" \
  "$SRC/VenusStockage.cs" "$SRC/VenusSession.cs" "$SRC/VenusSauvegardeIntegration.cs" "$SRC/VenusNotifications.cs" \
  "$SRC/VenusSuiviInteractions.cs" "$SRC/VenusEvenementsJeu.cs" "$SRC/VenusGestionEvenements.cs" "$SRC/VenusPontVentes.cs"

# Les fichiers utilisateur ne sont jamais écrasés à une mise à jour.
IA="$JEU/BepInEx/config/VenusClubIA"
mkdir -p "$IA"
for fichier in consignes.txt personnalites.txt; do
  if [ ! -e "$IA/$fichier" ]; then cp -- "$SRC/ia/$fichier" "$IA/$fichier"; fi
done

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
cp -- "$TEMP/VenusClubApercu.dll" "$DEST"
echo "Version expérimentale installée. Le suivi est désactivé par défaut ; sauvegardez après modification."
