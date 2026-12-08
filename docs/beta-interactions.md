# Suivi expérimental — limites et tests

Le suivi automatique doit être activé explicitement dans le menu et nécessite une sauvegarde chargée. Il est désactivé par défaut. Les 29 packs listés par l’utilisateur ont été confirmés comme majeurs par celui-ci, et le champ d'âge chargé doit en plus indiquer au moins 18 ans. Les dossiers inconnus ou dupliqués sont exclus.

## Périmètre actuel

- Uniquement la fin spécifique interceptée par `OnEndInsideButtonPress`, dans une cabine dont l'activité vaut `SEX`, après début observé et retour de la cabine à l'état libre. La danse et les autres fins ne déclenchent pas le suivi. Les activités de groupe ne sont pas couvertes.
- Règle simplifiée acceptée : une aide de type `CONDOM` fournie pendant l'interaction est considérée comme une protection ; en absence de fourniture observée, elle est considérée comme absente. Si le début n'est pas observé, aucun événement n'est déclenché. Cette approximation n'est pas un constat médical.
- Probabilités expérimentales : 20 % sans pilule, 0,5 % avec ; tirage indépendant du générateur aléatoire du jeu. Un test de grossesse déjà en cours bloque un nouveau suivi.
- Notification de suivi et compteur de 10 jours. Les textes ne constituent pas encore les conversations au bureau.
- Aucun accouchement, effet financier, mécanisme de lait, récupération, crèche ou modification visuelle n'est encore lié au gameplay.
- Les réglages et états du mod ne sont enregistrés qu'en sauvegardant dans le même emplacement que celui chargé ; les autosaves et autres emplacements ne reçoivent pas encore une copie de l'état du mod.

## Vérifications

Les tests de logique, suivi, adaptateur, notifications, stockage et session utilisent des classes de jeu ou interfaces simulées. Les sources sont compilées contre les bibliothèques Unity du jeu et des stubs BepInEx/Harmony ; ceci ne valide pas les hooks, le chargement de sprites, les taux de probabilité, la sauvegarde ni l'intégration en session Proton réelle. Un essai sur une sauvegarde copiée reste indispensable.
