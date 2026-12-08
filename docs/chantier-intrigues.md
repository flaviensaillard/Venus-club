# Chantier des intrigues : jeu et Ollama

## Exploration concrète

Dans l'assembly 9.5.0.1, `BoothGameBehavior.EndBoothGame` appelle `StaticFunctions.PassADay(true, true)` : le jour change, une autosauvegarde est demandée, puis la scène du club est chargée. Le planning peut appeler la même méthode sans soirée de cabine : l'incrément du jour, ou `comeFromWork` seul, ne suffit donc pas à prouver une soirée. `ClubBehaviors.DisplayRecap` enregistre un dialogue natif ; `dayRecapOver` est mis à vrai à sa fin. Ces points d'accroche sont désormais raccordés expérimentalement, mais pas vérifiés en jeu.

La classe `Client` observée contient type, préférences et état de cabine, sans identifiant personnel persistant démontré. Le pont existant ne sait pas détecter une agression et ne doit pas déduire une agression d'une prestation normale. Les nouveaux clients et incidents sont des éléments narratifs fictifs du mod, distincts des clients natifs.

Ollama est déjà contacté en local avec `/api/tags` puis `/api/generate`, le modèle choisi dans `modele.txt` ou le premier disponible. Il ne conserve pas à lui seul une mémoire fiable entre appels : le mod doit transmettre à chaque requête un contexte sélectionné et conserver lui-même les faits et choix. L'API est asynchrone ; aucune sortie générée n'est une commande de jeu. La machine du joueur et le modèle réel restent à tester.

## Première tranche commencée

- `VenusIntrigues.cs` contient les structures persistables : client fictif avec identifiant stable, incident déclaré avec nature bornée, fille concernée, éventuelle témoin et décision du patron. Six types de plainte ont un texte de secours adapté au club ; ce n'est pas un détecteur d'agression.
- Les connaissances sont enregistrées séparément par fille. La personne et la témoin désignée connaissent l'incident ; seule la personne concernée apprend automatiquement la décision annoncée. Une transmission entre deux filles est une opération distincte, contrôlée et sans transfert de ce que la source ignore. Les profils sont revalidés majeurs et uniques.
- La méthode Ollama `GenererIncident` ne transmet que le contexte autorisé de la locutrice, sa mémoire et sa personnalité. Elle produit une réplique bornée, sans modifier les faits ou statistiques ; des textes de secours existent. Le modèle peut néanmoins inventer ou contredire des éléments dans sa prose : les consignes ne constituent pas une garantie.
- Les nouvelles données sont facultatives dans l'état annexe du slot. Les tests simulent un serveur local Ollama, vérifient l'isolement des connaissances, l'absence de requête pour une fille non informée, la compatibilité d'anciens JSON et la persistance entre slots. Compilation contre les références Unity du jeu avec stubs BepInEx/Harmony ; pas de lancement en jeu ni avec le modèle réel.

## Progression du dossier (hors jeu)

Un premier moteur de progression a été ajouté à `VenusIntrigues.cs` : avertissement préalable par une collègue si elle est disponible, plainte le lendemain si l'avertissement est ignoré, retour du client si la plainte est ignorée ou couverte, deuxième plainte impliquant une autre adulte, révélation, alliée distincte lorsqu'elle existe, puis confrontation et partage explicite des faits. Les choix sont enregistrés et les étapes sont espacées d'au moins un jour. Soutenir la personne ou interdire le retour termine cette branche. Prendre l'avertissement au sérieux empêche le premier incident fictif de se produire ; l'ignorer ouvre la branche de la plainte. La protection contre paiement propose 500 $ et nécessite une confirmation distincte ; elle utilise `EarnMoney` et vérifie le solde et le compteur de revenus. Un résultat incertain suspend le suivi. Une scène distincte de division entre collègues a depuis été ajoutée : voir ci-dessous. Tests simulés de la chaîne, cas refusés, sauvegarde/rechargement et mémoire croisée.

Le plugin appelle maintenant ce moteur, mais son fonctionnement réel en jeu n'est pas validé.

## Préparation de la fermeture

`VenusPontMatin.cs` prépare un hook sur `BoothGameBehavior.EndBoothGame`, distinct de `PassADay` (qui peut être appelé sans soirée en cabine). `PreparationMatin.FermerSoiree` prépare éventuellement un dossier fictif pour le lendemain, au maximum un dossier inachevé, avec déduplication par jour, sans rattrapage et avec contrôle des adultes. Le client et la nature sont d'abord choisis dans des listes de secours. Une requête asynchrone demande ensuite à Ollama de proposer un nom, un caractère, un type de plainte et une précision ; le JSON et la nature sont contrôlés avant application. La première intrigue client est garantie lorsque sa création est autorisée et qu’une fiche admissible existe ; les autres dilemmes ont priorité, et les intrigues client suivantes ont une chance sur quatre sans dossier ouvert. La sélection se limite aux adultes recrutées ayant déjà une fiche de suivi ; elle ne prouve pas leur présence pendant cette soirée. Ce sont des incidents inventés par le mod, non des faits observés.

**Le hook est instancié dans le plugin** quand ses signatures sont reconnues ; il est limité aux parties dont le suivi est actif et sain. Tests du planificateur et du hook simulé ; aucun test réel de Harmony ou du jeu. Le marqueur n'est durable qu'après sauvegarde du slot actif et reste soumis aux limites de synchronisation des sauvegardes.

## Scène de bureau préparée

`VenusIntriguesUI.cs` contient une première scène autonome réutilisant le fond et le portrait natifs quand ils sont disponibles. La plainte initiale et la deuxième plainte demandent une réplique à Ollama avec texte de secours ; les étapes du retour et de la confrontation ont pour l'instant un texte fixe. Le joueur peut reporter ou choisir une réponse. La seconde plainte est préparée avant son affichage et n'est pas recréée au report. La réponse IA arrivée après fermeture est ignorée.

La vue est appelée par le plugin au bureau, après vérification de `dayRecapOver` et du marqueur d'une fermeture de cabine observée la veille ; un message au club oriente vers le bureau. Elle a été testée avec des classes Unity simulées, sans tester son rendu dans le jeu. La saisie libre transmet le message et les souvenirs de cette fille à Ollama ; une deuxième requête classe le ton. Le pont peut appliquer ±1 d'affection native pour le classement ou un choix explicite, au maximum une fois par fille et par jour, partagé avec les autres dialogues. Échec incertain : suivi suspendu. Absence ou classement ambigu : aucun effet. Le résultat de la classification peut être erroné.

## Dilemmes grossesse et après-naissance : raccordement expérimental

`VenusDilemmes.cs` prépare cinq situations par fille et par cycle : repos ou pression au travail ; aide financière suivie d'un chantage possible ; discussion après une préférence de naissance ignorée ; refus ou pression pour la collecte du lait ; promesse de repos tenue ou rompue. Les choix, bien-être du mod et souvenirs sont enregistrés séparément par partie et par fille. La collecte demandée alimente uniquement le stock du mod ; la pression ne force pas l'affectation au travail. Le repos accordé prépare un blocage expérimental d'affectation lié à la grossesse et au jour concernés.

Une transaction isolée permet de préparer une aide de 200 $ avec vérification du débit, contrôle du dossier, anti-doublon et signalement d'un résultat incertain. Elle est appelée depuis le bureau après confirmation explicite, et le suivi est suspendu en cas de résultat incertain. La suite de chantage est narrative, sans contrainte de travail native.

Ces cinq dilemmes sont raccordés au matin, au bureau et à Ollama, avec textes de secours et saisie libre. Un seul dossier actif est préparé à la fois ; les dilemmes admissibles sont prioritaires sur une nouvelle intrigue de client. Le choix explicite et les réponses classées peuvent modifier l'affection native, au maximum une fois par fille et par jour. Tests hors jeu : conditions d'âge et d'identité, un sujet par cycle, mémoire, promesse, bien-être, stockage, bornes, repos, débit fictif et échec après mutation. Les DLL Unity ont été compilées avec stubs BepInEx/Harmony ; aucun test réel.

## Douze autres sujets : première version raccordée

Dette fabriquée, secret, dossier, division, aide conditionnelle, dissimulation, documents, surveillance, rapport, complicité, silence et registres disposent chacun d’une scène et de choix. Chaque sujet ne peut être créé qu’une fois par partie. La fermeture peut en préparer un par tirage (une chance sur quatre lorsque les dossiers prioritaires sont libres) ; une confrontation suit au plus tôt le lendemain après un choix abusif. Une collègue distincte et adulte est requise pour division, rapport et complicité ; elle apprend explicitement les faits à la confrontation. Le bien-être et les souvenirs sont séparés par personnage, et l’affection native peut évoluer dans la limite commune d’un point par jour. Le même bureau, Ollama et les textes de secours sont utilisés. Les tests couvrent les douze sujets, branches, délais, identité, transmission et sauvegarde ; l’interface est simulée.

Plusieurs conséquences restent narratives : promotion, surveillance, manipulation des rapports et registres, et suspension d’aide ne sont pas imposées au jeu natif. Les frais fabriqués peuvent prélever 200 $ du compte natif de la fille au profit du club, puis être remboursés ; les papiers retenus bloquent expérimentalement le bouton natif de licenciement. Le paiement de silence transfère 200 $ du club au compte natif de la fille, sans garantir son silence. La réparation est une promesse et le mod ne simule pas des réactions autonomes entre toutes les filles. Si une personne nécessaire devient indisponible, le dossier peut rester en attente et retarder les nouveaux dossiers. Les choix sont conservés à la sauvegarde du slot chargé seulement.

## Demande de conséquences réelles : chantier inachevé

Le paiement de silence et l’aide transfèrent 200 $ du club vers la fille ; les frais fabriqués transfèrent 200 $ dans l’autre sens, avec remboursement possible. Chaque transfert exige confirmation, contrôle des soldes et anti-doublon ; les tests utilisent une fausse économie. Les documents retenus bloquent expérimentalement le licenciement par le bouton natif, et peuvent être rendus à la confrontation ou depuis la fiche ; cela ne simule pas un départ autonome. Le pont d’affection des dilemmes sombres ne requiert plus une grossesse, ce qui corrige l’absence d’effet natif pour ces scènes. Plusieurs autres choix restent seulement narratifs : leur transformation en mécaniques effectives reste à concevoir, raccorder et tester. Une nouvelle partie ne valide ni les hooks ni la synchronisation des sauvegardes. Ne pas présenter cette version comme prête pour l’essai demandé.

## Limites avant l’essai sur PC

La chaîne client n’est pas un détecteur d’agression. L’aide menacée de l’alliée est narrative. Les paiements confirmés de 500 $ et 200 $, les frais de crèche, le repos et l’affection sont des ponts expérimentaux. Ollama peut inventer ou contredire des faits ; les textes de retour du client sont fixes au démarrage. Le vrai modèle local, le timing après rapport, le portrait entier, les hooks et les effets restent à vérifier dans le jeu.

L’autosauvegarde du jeu précède les choix du matin ; jeu et mod ne sont pas sauvegardés atomiquement. Sauvegarder manuellement sur le slot chargé après chaque choix et utiliser une copie. En cas de résultat économique ou d’affection incertain, ne pas sauvegarder et recharger une copie cohérente.
