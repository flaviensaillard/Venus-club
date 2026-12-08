#!/usr/bin/env bash
# Installe la version expérimentale intégrale depuis ce dépôt, sans toucher aux sauvegardes originales.
set -euo pipefail
SRC="$(cd -- "$(dirname -- "$0")" && pwd)"
JEU="$HOME/Téléchargements/VCHH v9.5.0.1"
SOURCE_DEFAUT="$HOME/.steam/steam/steamapps/compatdata/3790155431/pfx/drive_c/users/steamuser/AppData/LocalLow/Tobe_Disgruntler/Venus's Club_ Happy Hour"
SAVE="${VENUS_SAVE_DIR:-$SOURCE_DEFAUT}"

if ! command -v pgrep >/dev/null 2>&1; then echo "Erreur : pgrep est requis. Rien n'a été installé." >&2; exit 1; fi
if pgrep -f '[V]enus.s Club Happy Hour.exe' >/dev/null 2>&1; then
  echo "Fermez d'abord le jeu. Rien n'a été installé." >&2; exit 1
else
  code=$?; if [ "$code" -ne 1 ]; then echo "Impossible de vérifier si le jeu est fermé. Rien n'a été installé." >&2; exit 1; fi
fi
if [ ! -f "$JEU/BepInEx/core/BepInEx.dll" ] || [ ! -f "$JEU/BepInEx/core/0Harmony.dll" ] || [ ! -d "$JEU/BepInEx/plugins" ]; then
  echo "Jeu ou BepInEx introuvable dans : $JEU. Rien n'a été installé." >&2
  echo "Installez d'abord BepInEx pour ce jeu ou adaptez le chemin du jeu dans les deux scripts installer-complet.sh et installer-apercu.sh." >&2; exit 1
fi
if ! command -v mcs >/dev/null 2>&1; then
  echo "Le compilateur Mono (mcs) est nécessaire et n'a pas été trouvé." >&2
  echo "Sur Linux Mint : sudo apt-get update && sudo apt-get install mono-mcs" >&2
  echo "Puis relancez cette installation. Aucun fichier du jeu n'a été modifié." >&2; exit 1
fi

if [ -d "$SAVE" ] && find "$SAVE" -maxdepth 1 -type f -name 'save.sav*' -print -quit | grep -q .; then
  echo "Sauvegarde des parties et des données du mod existantes…"
  VENUS_SAVE_DIR="$SAVE" bash "$SRC/sauvegarder-avant-essai.sh"
elif [ -d "$SAVE" ] && [ -d "$SAVE/VenusClubMod" ]; then
  # Même sans sauvegarde reconnue, ne jamais ignorer des données mod existantes.
  echo "Données du mod présentes mais aucune sauvegarde save.sav* reconnue dans $SAVE." >&2
  echo "Copiez ce dossier manuellement et vérifiez VENUS_SAVE_DIR avant de relancer. Rien n'a été installé." >&2; exit 1
elif [ -d "$SAVE" ] && [ -n "$(find "$SAVE" -mindepth 1 -maxdepth 1 -print -quit)" ]; then
  echo "Dossier de sauvegarde non vide mais aucune partie reconnue : $SAVE" >&2
  echo "Copiez et vérifiez ce dossier manuellement avant de relancer. Rien n'a été installé." >&2; exit 1
else
  echo "Aucune sauvegarde existante reconnue dans $SAVE : aucune copie automatique."
  echo "Si vous utilisez un autre dossier de sauvegarde, effectuez une copie manuelle avant de jouer."
fi

bash "$SRC/installer-apercu.sh"
printf '\nInstallation terminée : grossesse, lactation, crèche, dialogues et intrigues sont dans le même mod.\n'
printf 'Le suivi doit être activé dans le jeu ; sauvegardez sur le slot chargé après vos choix.\n'
if ! command -v ollama >/dev/null 2>&1; then
  echo "Ollama n'a pas été trouvé dans le PATH : les dialogues utilisent le secours tant que le serveur local ne répond pas."
else
  echo "Ollama détecté ; démarrez son serveur et vérifiez qu'un modèle local est installé."
fi
printf 'Les fonctions restent expérimentales ; consultez docs/premier-essai.md avant le test.\n'
