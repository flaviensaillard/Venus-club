# Venus Club — état du développement

L'aperçu 0.3 installé chez l'utilisateur affiche le bouton du club, les trois onglets, les fonds et les portraits filtrés. L'utilisateur a confirmé que Lily Rader apparaît après correction de la liste `GMRecruitmentData.recruitedGirlsList`.

## Code préparé mais non installé

- `VenusEtat.cs` : états et règles de base (simulation sans Unity).
- `VenusStockage.cs` / `VenusSession.cs` : sauvegarde annexe associée à une empreinte de fichier et à un emplacement.
- `VenusSauvegardeIntegration.cs` : hooks des méthodes `StaticFunctions.Load` et `StaticFunctions.Save` et fermeture à l'ouverture d'une nouvelle partie.
- `VenusApercuConnecte.cs` : réglage de la pilule relié à la session expérimentale ; aucune mécanique d'événement n'est activée.

Les tests des règles, de la session, du stockage et du pont passent hors Unity ; Unity JSON et Harmony ont été remplacés par des simulateurs pour ces tests. Les sources compilent contre les bibliothèques Unity du jeu et des interfaces simulées BepInEx/Harmony. Ce n'est pas une validation de fonctionnement dans le jeu ni une validation avec les bibliothèques Harmony et JsonUtility réelles.

## Limites importantes

- Une sauvegarde différente, y compris automatique, ne reçoit pas silencieusement les données d'un autre emplacement.
- Une empreinte de sauvegarde incorrecte bloque la restauration au lieu de créer une session liée aux mauvaises données.
- La liste de personnes confirmées est actuellement restreinte à Lily Rader, et le champ d'âge chargé doit également être supérieur ou égal à 18 ans ; doublons ou valeurs inconnues sont exclus.
- Les mécanismes de déclenchement, de jour, d'économie, de conversation et la crèche ne sont pas encore intégrés. L'existence d'un bouton de fin ne confirme pas à elle seule la fin de l'événement ni l'absence de protection.
- Aucun prototype de sauvegarde du mod ne doit être présenté comme fonctionnel avant un essai sur une sauvegarde copiée, depuis un processus Proton réel.
