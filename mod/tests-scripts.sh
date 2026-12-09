#!/usr/bin/env bash
# Tests isolés des scripts Linux : utilise un faux HOME, un faux compilateur et un faux pgrep.
set -euo pipefail
SRC="$(cd -- "$(dirname -- "$0")" && pwd)"
T="$(mktemp -d)"
trap 'rm -rf -- "$T"' EXIT
export HOME="$T/home"; mkdir -p "$HOME" "$T/bin"
cat > "$T/bin/pgrep" <<'STUB'
#!/usr/bin/env bash
exit "${VENUS_TEST_PGREP:-1}"
STUB
cat > "$T/bin/mcs" <<'STUB'
#!/usr/bin/env bash
set -e
if [ "${VENUS_TEST_MCS_FAIL:-0}" = 1 ]; then exit 1; fi
for arg in "$@"; do case "$arg" in -out:*) printf 'nouvelle dll' > "${arg#-out:}";; esac; done
STUB
chmod +x "$T/bin/pgrep" "$T/bin/mcs"
export PATH="$T/bin:$PATH"
JEU="$HOME/Téléchargements/VCHH v9.5.0.1"
MANAGED="$JEU/Venus's Club Happy Hour_Data/Managed"
CORE="$JEU/BepInEx/core"; PLUGINS="$JEU/BepInEx/plugins"; IA="$JEU/BepInEx/config/VenusClubIA"
mkdir -p "$MANAGED" "$CORE" "$PLUGINS" "$IA"
touch "$CORE/BepInEx.dll" "$CORE/0Harmony.dll" "$MANAGED/mscorlib.dll" "$MANAGED/UnityEngine.CoreModule.dll"
printf 'ancienne dll' > "$PLUGINS/VenusClubApercu.dll"
printf 'consignes personnelles' > "$IA/consignes.txt"
if VENUS_TEST_PGREP=0 bash "$SRC/installer-apercu.sh" >/dev/null 2>&1; then echo "Installation autorisée pendant que le jeu tourne" >&2; exit 1; fi
if VENUS_TEST_PGREP=2 bash "$SRC/installer-apercu.sh" >/dev/null 2>&1; then echo "Erreur pgrep non détectée" >&2; exit 1; fi
[ "$(cat "$PLUGINS/VenusClubApercu.dll")" = 'ancienne dll' ] || exit 1
if VENUS_TEST_MCS_FAIL=1 bash "$SRC/installer-apercu.sh" >/dev/null 2>&1; then echo "Compilation en échec non détectée" >&2; exit 1; fi
[ "$(cat "$PLUGINS/VenusClubApercu.dll")" = 'ancienne dll' ] || exit 1
[ ! -e "$IA/personnalites.txt" ] || exit 1
bash "$SRC/installer-apercu.sh" >/dev/null
[ "$(cat "$PLUGINS/VenusClubApercu.dll")" = 'nouvelle dll' ] || exit 1
[ "$(cat "$IA/consignes.txt")" = 'consignes personnelles' ] || exit 1
[ -f "$IA/personnalites.txt" ] && [ -f "$IA/cadre-intrigues.txt" ] && [ -f "$IA/consignes-intrigues.txt" ] && [ -f "$PLUGINS/VenusClubAssets/creche.jpg" ] || exit 1
printf 'mes intrigues' > "$IA/consignes-intrigues.txt"
printf 'mon cadre' > "$IA/cadre-intrigues.txt"
for logo in bebe-fille.png bebe-garcon.png bebes-jumeaux.png femme-enceinte.png tire-lait.png; do
  cmp "$SRC/../assets-mod/logos/$logo" "$PLUGINS/VenusClubAssets/logos/$logo" || exit 1
done
# La mise à jour remplace aussi un ancien logo sans suivre un lien de destination.
printf 'logo externe intact' > "$T/logo-externe"
rm "$PLUGINS/VenusClubAssets/logos/bebe-fille.png"
ln -s "$T/logo-externe" "$PLUGINS/VenusClubAssets/logos/bebe-fille.png"
bash "$SRC/installer-apercu.sh" >/dev/null
[ "$(cat "$T/logo-externe")" = 'logo externe intact' ] && [ ! -L "$PLUGINS/VenusClubAssets/logos/bebe-fille.png" ] || exit 1
cmp "$SRC/../assets-mod/logos/bebe-fille.png" "$PLUGINS/VenusClubAssets/logos/bebe-fille.png" || exit 1
PRECEDENT="$(find "$HOME" -maxdepth 1 -type d -name 'venus-apercu-avant-*' -print -quit)"
[ "$(cat "$PRECEDENT/VenusClubApercu.dll")" = 'ancienne dll' ] || exit 1
# Un lien cible ne doit pas entraîner d'écriture dans le fichier pointé.
printf 'externe intact' > "$T/externe"; rm "$PLUGINS/VenusClubApercu.dll"; ln -s "$T/externe" "$PLUGINS/VenusClubApercu.dll"
bash "$SRC/installer-apercu.sh" >/dev/null
[ "$(cat "$T/externe")" = 'externe intact' ] && [ ! -L "$PLUGINS/VenusClubApercu.dll" ] && [ "$(cat "$IA/consignes-intrigues.txt")" = 'mes intrigues' ] && [ "$(cat "$IA/cadre-intrigues.txt")" = 'mon cadre' ] || exit 1
SAVE="$T/sauvegardes"; mkdir -p "$SAVE/VenusClubMod"; export VENUS_SAVE_DIR="$SAVE"
printf 'partie originale' > "$SAVE/save.sav_1"; printf 'état séparé' > "$SAVE/VenusClubMod/slot.json"
if VENUS_TEST_PGREP=0 bash "$SRC/sauvegarder-avant-essai.sh" >/dev/null 2>&1; then echo "Copie autorisée pendant que le jeu tourne" >&2; exit 1; fi
if VENUS_TEST_PGREP=2 bash "$SRC/sauvegarder-avant-essai.sh" >/dev/null 2>&1; then echo "Erreur pgrep non détectée" >&2; exit 1; fi
bash "$SRC/sauvegarder-avant-essai.sh" >/dev/null
COPIE="$(find "$HOME" -maxdepth 1 -type d -name 'sauvegarde-venus-avant-essai-*' -print -quit)"
[ "$(cat "$COPIE/save.sav_1")" = 'partie originale' ] && [ "$(cat "$COPIE/VenusClubMod/slot.json")" = 'état séparé' ] || exit 1
[ "$(cat "$SAVE/save.sav_1")" = 'partie originale' ] || exit 1
# L'installateur complet utilise les mêmes protections et sauvegarde quand une partie existe.
[ "$(cat "$PLUGINS/VenusClubApercu.dll")" = 'nouvelle dll' ] || exit 1
if VENUS_TEST_PGREP=0 bash "$SRC/installer-complet.sh" >/dev/null 2>&1; then echo "Installateur complet autorisé pendant le jeu" >&2; exit 1; fi
AVANT=$(find "$HOME" -maxdepth 1 -type d -name 'sauvegarde-venus-avant-essai-*' | wc -l)
bash "$SRC/installer-complet.sh" >/dev/null
APRES=$(find "$HOME" -maxdepth 1 -type d -name 'sauvegarde-venus-avant-essai-*' | wc -l)
[ "$APRES" -eq "$((AVANT + 1))" ] && [ "$(cat "$SAVE/save.sav_1")" = 'partie originale' ] && [ "$(cat "$IA/consignes.txt")" = 'consignes personnelles' ] || exit 1
VENUS_SAVE_DIR="$T/nouvelle-partie" bash "$SRC/installer-complet.sh" >/dev/null
mkdir -p "$T/sans-slot/VenusClubMod"; printf 'données existantes' > "$T/sans-slot/VenusClubMod/state"
if VENUS_SAVE_DIR="$T/sans-slot" bash "$SRC/installer-complet.sh" >/dev/null 2>&1; then echo "Données sans sauvegarde ignorées" >&2; exit 1; fi
[ "$(cat "$T/sans-slot/VenusClubMod/state")" = 'données existantes' ] || exit 1
mkdir -p "$T/inconnu"; printf 'fichier inconnu' > "$T/inconnu/other"
if VENUS_SAVE_DIR="$T/inconnu" bash "$SRC/installer-complet.sh" >/dev/null 2>&1; then echo "Dossier non reconnu ignoré" >&2; exit 1; fi
printf 'Tests isolés des scripts réussis.\n'
