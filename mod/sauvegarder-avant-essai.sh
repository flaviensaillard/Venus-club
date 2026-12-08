#!/usr/bin/env bash
# Copie locale des sauvegardes jeu ET données annexes avant un essai ; ne modifie aucun fichier source.
set -euo pipefail
SOURCE_DEFAUT="$HOME/.steam/steam/steamapps/compatdata/3790155431/pfx/drive_c/users/steamuser/AppData/LocalLow/Tobe_Disgruntler/Venus's Club_ Happy Hour"
SOURCE="${VENUS_SAVE_DIR:-$SOURCE_DEFAUT}"
if ! command -v pgrep >/dev/null 2>&1; then echo "La commande pgrep est nécessaire pour vérifier que le jeu est fermé." >&2; exit 1; fi
if pgrep -f '[V]enus.s Club Happy Hour.exe' >/dev/null 2>&1; then
  echo "Le jeu semble encore ouvert. Fermez-le avant de copier les sauvegardes." >&2; exit 1
else
  code=$?
  if [ "$code" -ne 1 ]; then echo "Vérification du processus impossible (pgrep : $code). Rien n'a été modifié." >&2; exit 1; fi
fi
if [ ! -d "$SOURCE" ]; then echo "Dossier de sauvegarde Proton introuvable : $SOURCE" >&2; exit 1; fi
if ! find "$SOURCE" -maxdepth 1 -type f -name 'save.sav*' -print -quit | grep -q .; then
  echo "Aucune sauvegarde save.sav* trouvée. Rien n'a été copié." >&2; exit 1
fi
DEST="$(mktemp -d "$HOME/sauvegarde-venus-avant-essai-XXXXXX")"
echo "Copie de sécurité locale : $DEST"
if ! cp -a -- "$SOURCE/." "$DEST/"; then
  echo "Copie incomplète, ne l'utilisez pas : $DEST" >&2; exit 1
fi
if ! diff -qr -- "$SOURCE" "$DEST" >/dev/null; then
  echo "Les fichiers ont changé ou la copie diffère. Ne l'utilisez pas : $DEST" >&2; exit 1
fi
echo "Copie vérifiée, comprenant les données du mod si elles existent. Conservez ce dossier."
