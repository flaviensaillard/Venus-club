# Préparation d'un premier essai sous Linux Mint

**Version expérimentale pour un premier essai** : les effets raccordés ci-dessous ont été testés avec des doubles, pas dans le jeu réel. Fermez d'abord le jeu et Steam si nécessaire. Les scripts cherchent le processus du jeu, mais cette détection est indicative : vérifiez vous-même qu'il est fermé. Conservez Proton Experimental et la configuration BepInEx existante.

## 1. Récupérer le code

Dans un terminal, si le dossier `~/venus-mod-essai` n'existe pas déjà :

```bash
git clone --branch arena/1a9ac78c-venus-club https://github.com/flaviensaillard/Venus-club.git "$HOME/venus-mod-essai"
cd "$HOME/venus-mod-essai"
```

Si vous avez déjà ce dossier, ne relancez pas `clone`. Vérifiez d'abord `git -C "$HOME/venus-mod-essai" status` : s'il contient des changements personnels, préservez-les. S'il est propre et sur la branche indiquée, récupérez la dernière version avec :

```bash
cd "$HOME/venus-mod-essai"
git pull --ff-only origin arena/1a9ac78c-venus-club
```

## 2. Faire une copie locale avant tout essai

Depuis le dossier du dépôt :

```bash
bash mod/sauvegarder-avant-essai.sh
```

Le script copie le dossier Proton connu, y compris `VenusClubMod` s'il existe, dans un nouveau dossier `~/sauvegarde-venus-avant-essai-*`. Il compare ensuite la copie aux fichiers sources. **Gardez le chemin affiché.** Si le script indique une erreur, n'utilisez pas la copie incomplète. Ne déplacez ni n'effacez la sauvegarde originale.

La détection automatique du jeu n'est pas une garantie : la copie n'est fiable que si le jeu et les processus susceptibles d'écrire ces fichiers sont bien arrêtés. Si votre chemin de sauvegarde a changé, le script échoue sans chercher ailleurs.

## 3. Installer l'aperçu expérimental

```bash
bash mod/installer-apercu.sh
```

Le script vérifie certains fichiers du jeu et BepInEx ainsi que le compilateur `mcs`, compile d'abord dans un dossier temporaire, conserve une copie de l'ancienne DLL du mod si présente, puis remplace la DLL. Les fichiers de consignes et personnalités déjà personnalisés ne sont pas écrasés. Si un prérequis manque ou que la compilation échoue, lire le message plutôt que de copier manuellement une autre DLL. La sauvegarde du jeu n'est pas modifiée par cet installateur.

Les ressources et le code ont été vérifiés hors jeu avec des doubles BepInEx/Harmony ; cela ne prouve pas le comportement des véritables hooks. Le ZIP ancien dans `livrables/` ne représente pas nécessairement cette version : ne pas l'utiliser pour cet essai.

## 4. Essai complet

Lancer le jeu avec Proton Experimental, charger une copie de partie, vérifier que l'interface s'ouvre, puis observer les messages et le journal BepInEx. Le suivi est désactivé par défaut : ouvrez « Suivi du club » puis activez « Suivi : DÉSACTIVÉ » dans l’onglet Grossesses. Ouvrir cet onglet crée les fiches des adultes recrutées ; seules les fiches présentes peuvent participer aux intrigues. Enregistrez ensuite sur le slot chargé. Une fois activé, les frais de crèche sont automatiques ; les ventes et bonus réels demandent toujours une confirmation distincte. Les ventes, frais et sauvegardes ne sont pas encore validés en jeu : il existe un risque de désynchronisation entre la partie et le fichier du mod. Ne pas utiliser une partie précieuse sans copie.

Ollama doit tourner localement pour les réponses générées ; sinon le texte de secours est utilisé. Les noms, messages et extraits de mémoire sont transmis au serveur Ollama local ; les sauvegardes du mod ne sont pas synchronisées atomiquement avec celles du jeu.

## Intrigues et dilemmes expérimentaux

Une première chaîne expérimentale est raccordée : après une fermeture de cabine observée et le rapport, une notification peut mener au bureau. Une première intrigue client est préparée dès qu’une fiche admissible existe et que les autres dossiers ne sont pas prioritaires ; les suivantes ne sont pas garanties chaque soir. La branche peut comprendre avertissement, plainte, retour du client, seconde plainte, révélation et confrontation. L'alliée nécessite une troisième adulte admissible. Si personne n'est disponible pour une seconde plainte, on peut attendre ou clore sans inventer de victime.

Le client est inventé par le mod ; aucune agression n'est détectée dans les interactions du jeu. Ollama peut proposer les éléments du récit et des répliques ; en cas d'échec, des secours sont disponibles. Le modèle peut inventer ou contredire des faits dans sa prose. Accepter de protéger le client demande une confirmation de **500 $** et modifie expérimentalement l'argent natif. En cas de résultat incertain, ne sauvegardez pas ; rechargez une copie cohérente. Les sauvegardes du jeu et du mod ne sont pas atomiques ; sauvegardez après un choix sur le slot chargé, pas seulement dans l'autosave.

Les dilemmes de grossesse comprennent repos, aide, naissance, lait et promesse. L’aide confirmée transfère 200 $ du club au compte de la fille. Le repos et certaines pressions tentent d’agir sur le planning natif ; la capacité, l’énergie et les autres occupations peuvent faire refuser l’affectation. Le repos postnatal tente aussi de bloquer l’affectation en cabine. Le lait collecté reste dans le stock du mod ; la vente réelle des cocktails nécessite son activation séparée.

Les douze autres sujets sont préparés par tirage quand la file est libre : une courte session ne les montrera pas tous. Trois nécessitent une seconde adulte. Les frais fabriqués et registres peuvent transférer 200 $ de la fille au club, avec remboursement confirmé ; le silence, la faveur et l’aide conditionnelle peuvent transférer de l’argent dans l’autre sens. Pour une faveur, la fille peut refuser selon son état et son tempérament : aucun paiement n’est alors effectué. La surveillance enregistre les fins d’interactions sexuelles réellement observées par le pont ; après une observation, un chantage peut apparaître. Les rapports, registres et demandes manipulés sont enregistrés par le mod et visibles sur la fiche ; ils ne modifient pas des documents natifs inexistants. Les papiers retenus tentent de bloquer le bouton natif de licenciement et peuvent être rendus sur la fiche. Une confrontation persistante peut réduire la réputation native ; les choix peuvent modifier les affections natives des personnes concernées.

Les clients et plaintes sont inventés par le mod : leur retour n’est **pas** relié à l’identité d’un client natif, et aucune agression n’est détectée dans le jeu. À l’ouverture d’une plainte, une baisse d’énergie native est tentée une seule fois par personne et incident. L’aide promise à l’alliée peut être suspendue ou versée après confirmation ; elle peut résister à la menace. Ces effets ne constituent pas une simulation autonome complète des relations ni des départs.

Sauvegarder manuellement sur le slot chargé après chaque choix ; l’autosauvegarde intervient avant les décisions du matin. Les crochets, l’interface, le portrait et tous les effets natifs restent à vérifier sur PC. En cas de suivi suspendu ou de résultat incertain, ne sauvegardez pas : rechargez une copie cohérente.

## Modèle et limites importantes

Pour utiliser un modèle précis plutôt que le premier disponible, inscrivez son nom exact (`ollama list`) sur une ligne dans `BepInEx/config/VenusClubIA/modele.txt`, dans le dossier du jeu. Le fichier et les autres consignes sont conservés lors des mises à jour. Si le modèle choisi est absent, le mod utilise les textes de secours, sans sélectionner silencieusement un autre modèle. Ollama doit être démarré sur le même PC.

Le repos après naissance tente d'empêcher l'affectation en cabine pendant la convalescence. Il dépend d'un hook expérimental et d'un suivi sain et actif : en cas d'incompatibilité ou d'erreur, le jeu peut laisser travailler la fille ; consulter le journal BepInEx. L'affichage du portrait natif en pied n'est pas garanti. Les réponses libres peuvent modifier l'affection native : Ollama classe le ton et le mod utilise la méthode du jeu pour appliquer au maximum un point en plus ou en moins par fille et par jour. Les messages neutres, ambigus ou non classés n'ont aucun effet natif ; le bouton de soutien agit séparément sur le bien-être du mod. Le classement peut se tromper et ce pont n'est pas validé en jeu. Si le résultat natif est incertain, ne sauvegardez pas et rechargez une copie cohérente. Le modèle réel, les hooks et l'ensemble des sauvegardes restent à vérifier dans le jeu.

## Logos

L'installateur copie les cinq logos validés. Le suivi affiche les pictogrammes de grossesse et de lactation ; la crèche affiche les comptes de naissances détaillées connues avec les pictogrammes fille, garçon et grossesse gémellaire. Les données anciennes peuvent ne pas préciser le sexe ; ces chiffres ne représentent pas la répartition actuelle des enfants en crèche. Si un logo manque ou ne peut être chargé, son compte est affiché en texte et le journal le signale. Le rendu réel reste à vérifier pendant l'essai.

## Frais de crèche

Une fois le suivi du mod activé, les frais de crèche sont automatiques, sans bouton d'activation : 50 $ par enfant présent en crèche et par jour de jeu consécutif observé. Aucun prélèvement s'il n'y a aucun enfant en crèche ; les enfants placés ailleurs ne sont pas comptés. Les événements n'ajoutent pas de frais séparés ; leurs effets d'ambiance restent propres au mod. Les jours non observés ne sont pas rattrapés ; si le solde est insuffisant, aucun débit ni rattrapage automatique. Le prélèvement est suspendu si le suivi ou le pont économique est indisponible. Les anciennes options de frais enregistrées sont ignorées. Ce pont économique est expérimental, non validé en jeu : conserver une copie de la partie et des données du mod.
