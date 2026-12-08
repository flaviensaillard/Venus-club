#!/usr/bin/env bash
# Tests autonomes : Mono/mcs requis. Aucun fichier du jeu n'est modifié.
set -euo pipefail
SRC="$(cd -- "$(dirname -- "$0")" && pwd)"
TMP="$(mktemp -d)"
trap 'rm -rf -- "$TMP"' EXIT
command -v mcs >/dev/null && command -v mono >/dev/null || { echo "Mono et mcs sont requis." >&2; exit 1; }
BASE=("$SRC/VenusEtat.cs" "$SRC/VenusDilemmes.cs" "$SRC/VenusPlanning.cs" "$SRC/VenusReputation.cs" "$SRC/VenusIntrigues.cs" "$SRC/VenusEnergieIntrigue.cs" "$SRC/VenusNotifications.cs" "$SRC/VenusLectureJeu.cs")
run() {
  local test="$1"; shift
  mcs -nologo -r:System.Runtime.Serialization -main:"$test" -out:"$TMP/$test.exe" "${BASE[@]}" "$@"
  mono "$TMP/$test.exe"
}
run VenusEnergieIntrigueTests "$SRC/VenusEnergieIntrigueTests.cs"
run VenusReputationTests "$SRC/VenusReputationTests.cs"
run VenusPlanningTests "$SRC/VenusPlanningTests.cs"
run VenusDilemmesUITests "$SRC/VenusAffection.cs" "$SRC/VenusDialogues.cs" "$SRC/VenusRessources.cs" "$SRC/VenusIntriguesUI.cs" "$SRC/VenusIntriguesUITests.cs" "$SRC/VenusDilemmesUI.cs" "$SRC/VenusDilemmesUITests.cs"
run VenusIntriguesUITests "$SRC/VenusAffection.cs" "$SRC/VenusDialogues.cs" "$SRC/VenusRessources.cs" "$SRC/VenusIntriguesUI.cs" "$SRC/VenusIntriguesUITests.cs"
run VenusPontMatinTests "$SRC/VenusPontMatin.cs" "$SRC/VenusPontMatinTests.cs"
run VenusDilemmesTests "$SRC/VenusRepos.cs" "$SRC/VenusStockage.cs" "$SRC/VenusGestionEvenements.cs" "$SRC/VenusDilemmesTests.cs"
run VenusTransactionIntriguesTests "$SRC/VenusGestionEvenements.cs" "$SRC/VenusTransactionIntriguesTests.cs"
run VenusMatinTests "$SRC/VenusMatin.cs" "$SRC/VenusMatinTests.cs"
run VenusIntriguesTests "$SRC/VenusStockage.cs" "$SRC/VenusIntriguesTests.cs"
run VenusEtatTests "$SRC/VenusEtatTests.cs"
run VenusNotificationsTests "$SRC/VenusNotificationsTests.cs"
run VenusLectureJeuTests "$SRC/VenusLectureJeuTests.cs"
run VenusReposTests "$SRC/VenusRepos.cs" "$SRC/VenusReposTests.cs"
run VenusPontReposTests "$SRC/VenusPontRepos.cs" "$SRC/VenusPontReposTests.cs"
run VenusPontDocumentsTests "$SRC/VenusPontDocuments.cs" "$SRC/VenusPontReposTests.cs" "$SRC/VenusPontRepos.cs" "$SRC/VenusPontDocumentsTests.cs"
run VenusConsentementTests "$SRC/VenusConsentement.cs" "$SRC/VenusConsentementTests.cs"
run VenusRessourcesTests "$SRC/VenusRessources.cs" "$SRC/VenusRessourcesTests.cs"
run VenusAffectionTests "$SRC/VenusDialogues.cs" "$SRC/VenusAffection.cs" "$SRC/VenusAffectionTests.cs"
run VenusDialoguesTests "$SRC/VenusDialogues.cs" "$SRC/VenusDialoguesTests.cs"
run VenusStockageTests "$SRC/VenusStockage.cs" "$SRC/VenusStockageTests.cs"
run VenusSessionTests "$SRC/VenusStockage.cs" "$SRC/VenusSession.cs" "$SRC/VenusSessionTests.cs"
run VenusSuiviInteractionsTests "$SRC/VenusSuiviInteractions.cs" "$SRC/VenusSuiviInteractionsTests.cs"
run VenusGestionEvenementsTests "$SRC/VenusConsentement.cs" "$SRC/VenusGestionEvenements.cs" "$SRC/VenusGestionEvenementsTests.cs"
run VenusFraisCrecheTests "$SRC/VenusConsentement.cs" "$SRC/VenusGestionEvenements.cs" "$SRC/VenusFraisCrecheTests.cs"
run VenusPontVentesTests "$SRC/VenusGestionEvenements.cs" "$SRC/VenusPontVentes.cs" "$SRC/VenusPontVentesTests.cs"
PONT=("$SRC/VenusStockage.cs" "$SRC/VenusSession.cs" "$SRC/VenusSauvegardeIntegration.cs" "$SRC/VenusSuiviInteractions.cs" "$SRC/VenusEvenementsJeu.cs" "$SRC/VenusIntegrationTests.cs")
run VenusIntegrationTests "${PONT[@]}"
run VenusEvenementsJeuTests "${PONT[@]}" "$SRC/VenusEvenementsJeuTests.cs"
echo "Tests autonomes réussis. Ils ne valident pas les véritables hooks ni l'interface en jeu."
