# Proposition : déclencher les intrigues au matin

Cette note décrit une **proposition**, pas une fonctionnalité implémentée. Elle s'appuie sur une lecture statique de l'assembly de Venus's Club Happy Hour 9.5.0.1 et du mod ; l'ordre et le rendu restent à confirmer en jeu.

## Ce que fait le jeu actuellement

- La fin d'une soirée en cabine passe par `BoothGameBehavior.EndBoothGame`, appelée automatiquement à la fin du compte à rebours ou par `OnEndDayButtonPress`.
- `EndBoothGame` appelle `StaticFunctions.PassADay(true, true)`. Cette méthode traite notamment les salaires et repos, incrémente `GMClubData.day`, programme le rapport, lance une autosauvegarde et charge la scène du club.
- Au retour au club, `ClubBehaviors.Awake` appelle `DisplayRecap`. Selon `displayDayRecap`, le jeu enregistre un dialogue de rapport ; après la fin de ce dialogue, `dayRecapOver` est mis à vrai. Le système natif `DialogSystemBehavior` gère sa propre file de dialogues.
- Attention : `ClubBehaviors.OnNextDayButtonPress` est un autre chemin qui incrémente aussi le jour, et le planning peut appeler `PassADay(true, true)` même si aucune fille ne travaille. Un changement de jour ou le seul indicateur `comeFromWork` ne prouve donc pas qu'une soirée en cabine a été observée.
- L'autosauvegarde de `PassADay` précède le retour au club et les choix proposés au matin. Le mod ne sauvegarde son état annexe que sur le slot actuellement chargé ; une autosauvegarde sur un autre slot ne reçoit pas automatiquement ses données. Les fichiers du jeu et du mod ne sont pas atomiques.

## Proposition de déroulement

1. **Pendant la soirée** : le mod enregistre les faits qu'il peut réellement observer, dans la limite de ses hooks expérimentaux, et conserve séparément les événements inventés par son propre scénario. Une interaction observée n'est pas une preuve d'agression : une intrigue de ce type doit être annoncée comme un événement fictif du mod, jamais déduite automatiquement d'un acte du jeu.
2. **À la fermeture effectivement observée** : marquer une nuit terminée avec l'identifiant de la partie et le jour, sans se baser uniquement sur l'incrément du jour. Un retour depuis le planning sans soirée et un rechargement ne doivent pas créer de faux événement.
3. **Au matin, après le rapport natif** : quand le retour au club et la fin du rapport sont confirmés, signaler qu'une fille souhaite parler au patron. Prévoir une file d'événements en attente par partie et une clé unique par nuit et intrigue pour éviter les doublons lors d'un changement de scène ou rechargement.
4. **Au bureau existant** : le joueur ouvre la conversation. Portrait du jeu, dialogues Ollama ou textes de secours et choix explicites. Éviter de superposer l'écran du mod à un dialogue natif encore actif ; le mécanisme exact reste à tester.
5. **Après un choix** : stocker les faits et décisions par partie, ainsi que ce que chaque fille sait réellement. Les changements d'argent ou de statistiques devraient passer par des actions de code bornées et vérifiées, jamais par une commande arbitraire de l'IA. Sauvegarder dans le slot chargé ; ne pas prétendre que l'autosauvegarde antérieure contient ce choix.

## Exemples de conditions proposées

- **Avertissement ignoré** : un scénario du mod a identifié une témoin et une collègue adultes ; au matin, la témoin avertit le patron. Le choix de protéger ou d'ignorer est enregistré.
- **Couvrir une agression** : une accusation fictive propre au scénario est en attente ; au matin, la personne concernée en parle. Le patron choisit d'aider, de refuser ou d'étouffer l'affaire.
- **Client protégé et retour** : seulement si le patron a déjà été averti ou a déjà couvert une plainte et que le scénario enregistre son choix. Le même client serait un personnage **créé et suivi par le mod** : la classe `Client` examinée n'expose pas d'identifiant individuel persistant démontré.
- **Deuxième victime** : seulement si l'affaire existe déjà, si le patron a laissé ce client revenir et si une seconde adulte distincte est disponible. L'événement reste une fiction du mod, pas une interprétation des images du jeu.
- **Alliée retournée et diviser pour régner** : il faut au moins deux filles adultes distinctes, une situation commune connue et des décisions passées adaptées. Une fille ne connaît pas automatiquement ce qu'une autre sait.
- **Retour de bâton** : déclenchable plus tard si des filles ont appris assez de faits ou échangé des informations contradictoires. Il faut construire explicitement cette mémoire croisée ; la mémoire actuelle est séparée par fille et par slot.
- **Grossesse, travail, lactation, promesses et placement** : conditions basées sur les états et choix déjà suivis par le mod ; les promesses, leur échéance et leur respect nécessitent de nouveaux enregistrements.

## Limites et points à décider

Le pont actuel des interactions ne suit qu'une fin précise observée ; il n'identifie ni agression ni client récurrent. La discussion existante est limitée à la grossesse réelle ou à la période de lactation : les nouvelles intrigues entre plusieurs filles nécessitent une extension dédiée. Les événements retenus ne sont pas codés. Ollama peut produire du texte mais ne doit pas inventer des faits enregistrés ni exécuter des actions lui-même.

Proposition : **au plus un événement principal par matin**, les autres restant en attente, avec une option de report ; la fréquence et le caractère obligatoire ou non de certaines confrontations restent à décider. Aucune garantie sans essai sur copie, surtout pour l'interface, les sauvegardes et l'ordre des dialogues natifs.
