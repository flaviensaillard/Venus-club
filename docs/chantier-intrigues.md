# Chantier des intrigues : jeu et Ollama

## Exploration concrète

Dans l'assembly 9.5.0.1, `BoothGameBehavior.EndBoothGame` appelle `StaticFunctions.PassADay(true, true)` : le jour change, une autosauvegarde est demandée, puis la scène du club est chargée. Le planning peut appeler la même méthode sans soirée de cabine : l'incrément du jour, ou `comeFromWork` seul, ne suffit donc pas à prouver une soirée. `ClubBehaviors.DisplayRecap` enregistre un dialogue natif ; `dayRecapOver` est mis à vrai à sa fin. Ces points d'accroche sont candidats, pas encore raccordés aux nouvelles intrigues ni vérifiés en jeu.

La classe `Client` observée contient type, préférences et état de cabine, sans identifiant personnel persistant démontré. Le pont existant ne sait pas détecter une agression et ne doit pas déduire une agression d'une prestation normale. Les nouveaux clients et incidents sont des éléments narratifs fictifs du mod, distincts des clients natifs.

Ollama est déjà contacté en local avec `/api/tags` puis `/api/generate`, le modèle choisi dans `modele.txt` ou le premier disponible. Il ne conserve pas à lui seul une mémoire fiable entre appels : le mod doit transmettre à chaque requête un contexte sélectionné et conserver lui-même les faits et choix. L'API est asynchrone ; aucune sortie générée n'est une commande de jeu. La machine du joueur et le modèle réel restent à tester.

## Première tranche commencée

- `VenusIntrigues.cs` contient les structures persistables : client fictif avec identifiant stable, incident déclaré avec nature bornée, fille concernée, éventuelle témoin et décision du patron. Trois types de plainte ont un texte de secours adapté au club ; ce n'est pas un détecteur d'agression.
- Les connaissances sont enregistrées séparément par fille. La personne et la témoin désignée connaissent l'incident ; seule la personne concernée apprend automatiquement la décision annoncée. Une transmission entre deux filles est une opération distincte, contrôlée et sans transfert de ce que la source ignore. Les profils sont revalidés majeurs et uniques.
- La méthode Ollama `GenererIncident` ne transmet que le contexte autorisé de la locutrice, sa mémoire et sa personnalité. Elle produit une réplique bornée, sans modifier les faits ou statistiques ; des textes de secours existent. Le modèle peut néanmoins inventer ou contredire des éléments dans sa prose : les consignes ne constituent pas une garantie.
- Les nouvelles données sont facultatives dans l'état annexe du slot. Les tests simulent un serveur local Ollama, vérifient l'isolement des connaissances, l'absence de requête pour une fille non informée, la compatibilité d'anciens JSON et la persistance entre slots. Compilation contre les références Unity du jeu avec stubs BepInEx/Harmony ; pas de lancement en jeu ni avec le modèle réel.

## Progression du dossier (hors jeu)

Un premier moteur de progression a été ajouté à `VenusIntrigues.cs` : plainte, retour du client si la plainte est ignorée ou couverte, deuxième plainte impliquant une autre adulte, puis confrontation et partage explicite des faits. Les choix sont enregistrés et les étapes sont espacées d'au moins un jour. Soutenir la personne ou interdire le retour termine cette branche. La protection contre paiement et la division sont pour l'instant **des choix narratifs enregistrés uniquement**, sans transaction ni conséquence de jeu native. Tests simulés de la chaîne, cas refusés, sauvegarde/rechargement et mémoire croisée.

Ce moteur n'est pas encore appelé par l'interface ou le jeu : il ne déclenche aucun événement de lui-même et ne constitue pas une intrigue jouable.

## Préparation de la fermeture

`VenusPontMatin.cs` prépare un hook sur `BoothGameBehavior.EndBoothGame`, distinct de `PassADay` (qui peut être appelé sans soirée en cabine). `PreparationMatin.FermerSoiree` prépare éventuellement un dossier fictif pour le lendemain, au maximum un dossier inachevé, avec déduplication par jour, sans rattrapage et avec contrôle des adultes. Le choix du client et de la nature utilise pour l'instant des listes et un tirage internes, pas Ollama. La sélection se limite aux adultes recrutées ayant déjà une fiche de suivi ; elle ne prouve pas leur présence pendant cette soirée. Ce sont des incidents inventés par le mod, non des faits observés.

**Le hook n'est pas activé dans le plugin** : cela évite de créer en secret des intrigues tant que l'écran et le déroulement ne sont pas prêts. Tests du planificateur et du hook simulé ; aucun test réel de Harmony ou du jeu. Le marqueur n'est durable qu'après sauvegarde du slot actif et reste soumis aux limites de synchronisation des sauvegardes.

## Scène de bureau préparée

`VenusIntriguesUI.cs` contient une première scène autonome réutilisant le fond et le portrait natifs quand ils sont disponibles. La plainte initiale et la deuxième plainte demandent une réplique à Ollama avec texte de secours ; les étapes du retour et de la confrontation ont pour l'instant un texte fixe. Le joueur peut reporter ou choisir une réponse. La seconde plainte est préparée avant son affichage et n'est pas recréée au report. La réponse IA arrivée après fermeture est ignorée.

La vue a été testée avec des classes Unity simulées, sans tester son rendu dans le jeu. **Elle n'est pas appelée par le plugin**, pas plus que le pont de fermeture : il reste à brancher l'ouverture après le rapport et à traiter les conséquences avant l'activation. Les choix actuels sont narratifs uniquement. L'interface n'offre pas encore la saisie libre pour ces intrigues.

## Ce qui reste à construire

Il n'y a pour l'instant **ni création automatique de clients et d'incidents par Ollama**, ni raccordement à une soirée, ni file du matin, ni raccordement de l'écran du bureau pour ces intrigues, ni actions réelles ou raccordement de la progression des scénarios retenus. Les données et la génération de répliques existent sous forme de fondations testées hors jeu, pas comme une fonctionnalité jouable.

À prévoir : création et validation de propositions d'incidents et de clients (avec secours), horodatage et déduplication d'une nuit vraiment observée, présentation après le rapport natif sans interférence, file persistée, choix et suites (« client protégé », récidive, alliée, retour de bâton), propagation explicite des connaissances et actions de jeu strictement bornées. Une réponse générée peut être affichée comme dialogue, jamais interprétée comme une décision validée.

L'autosauvegarde du jeu précède les choix du matin et, sur un autre slot, ne reçoit pas automatiquement l'état annexe du mod. Les sauvegardes ne sont pas atomiques : aucun mécanisme n'assure encore la reprise exacte d'une intrigue après crash ou rechargement d'autosave. Essayer seulement sur une copie lorsque la fonctionnalité sera prête.
