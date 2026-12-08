# Intégration du mod — état de l'analyse

## Observations confirmées

- Version analysée : Venus's Club Happy Hour 9.5.0.1, Unity 2019.4.38f1, Mono.
- `StaticFunctions.Load(string)` retourne un booléen ; `StaticFunctions.Save(string)` retourne `void`.
- Le test utilisateur confirme `Load("save.sav_1")` avec retour `True`, puis `Save("save.sav_1")` dans la même session.
- L'implémentation utilise `Application.persistentDataPath` pour la lecture et l'écriture de fichiers de sauvegarde ; les détails d'échec de Save restent à vérifier.
- `GMClubData.day` existe ; vérifier ses mises à jour réelles et son comportement à un chargement plus ancien.
- `GameMasterGlobalData.employedGirlsList` et `GirlClass` existent ; leur stabilité d'identifiants et le cycle de vie des portraits ne sont pas encore vérifiés.

## Contraintes de conception

- Module désactivé par défaut, interface visible. Ne pas modifier les sauvegardes du jeu d'origine.
- Une sauvegarde de mod distincte pour chaque fichier de sauvegarde du jeu, et traitement séparé des sauvegardes automatiques. Aucune transition en arrière ne doit déclencher des effets en double.
- Un nom de fichier ne garantit pas une identité stable de partie après écrasement d'un emplacement. Il faut vérifier si le jeu expose un identifiant de partie fiable ; sinon ne pas reprendre silencieusement les données d'une ancienne partie écrasée.
- Traiter l'échec de chargement, la création de partie, les sauvegardes manuelles et automatiques, ainsi que les restaurations de copies avant toute activation de gameplay.
- Un âge mineur, absent ou incertain exclut le personnage des mécaniques concernées. La confirmation d'un seul pack ne confirme pas les autres.
- Le déclenchement d'une mécanique ne doit pas être déduit d'une activité non pertinente ou d'une simple sélection. Examiner la protection et la finalisation effective de l'événement.
- Ne pas journaliser les dialogues, les noms de personnages ou les chemins complets par défaut.

## Éléments en attente

1. Vérifier le succès réel de `Save`, ses exceptions et sa synchronisation ; son retour `void` n'est pas une confirmation que les données sont intactes.
2. Tracer en lecture seule les noms de sauvegarde lors d'une partie neuve et d'un autosave, puis tester l'écrasement d'un emplacement sur une copie jetable.
3. Déterminer un identifiant de partie fiable, sans risque de réassocier les données d'une partie antérieure.
4. Vérifier comment l'écran du club, les portraits et les événements de journée se comportent en jeu.
5. Construire et tester une persistance séparée avant d'ajouter les effets de gameplay ou des bonus économiques.

## Interface

- L'utilisateur a testé l'aperçu du bouton et des onglets ; il a confirmé le placement et l'absence de clics au travers dans son essai.
- Les fonds du cabinet et de la crèche sont disponibles dans `assets-mod/`, mais pas encore intégrés.
- Aucun dialogue, portrait, suivi ou effet de gameplay n'est encore implémenté.
