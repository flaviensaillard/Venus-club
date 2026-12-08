# Préparation d'un premier essai sous Linux Mint

**Essai suspendu** : les conséquences réelles demandées ne sont pas encore toutes implémentées. Ce document ne décrit pas une version validée en jeu. Fermez d'abord le jeu et Steam si nécessaire. Les scripts cherchent le processus du jeu, mais cette détection est indicative : vérifiez vous-même qu'il est fermé. Conservez Proton Experimental et la configuration BepInEx existante.

## 1. Récupérer le code

Dans un terminal, si le dossier `~/venus-mod-essai` n'existe pas déjà :

```bash
git clone --branch arena/1a9ac78c-venus-club https://github.com/flaviensaillard/Venus-club.git "$HOME/venus-mod-essai"
cd "$HOME/venus-mod-essai"
```

Si vous avez déjà ce dossier, ne relancez pas la commande `clone` : consultez d'abord son état avec `git -C "$HOME/venus-mod-essai" status` pour ne pas écraser des modifications personnelles.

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

Lancer le jeu avec Proton Experimental, charger une copie de partie, vérifier que l'interface s'ouvre, puis observer les messages et le journal BepInEx. Le suivi est désactivé par défaut. Une fois activé, les frais de crèche sont automatiques ; les ventes et bonus réels demandent toujours une confirmation distincte. Les ventes, frais et sauvegardes ne sont pas encore validés en jeu : il existe un risque de désynchronisation entre la partie et le fichier du mod. Ne pas utiliser une partie précieuse sans copie.

Ollama doit tourner localement pour les réponses générées ; sinon le texte de secours est utilisé. Les noms, messages et extraits de mémoire sont transmis au serveur Ollama local ; les sauvegardes du mod ne sont pas synchronisées atomiquement avec celles du jeu.

## Intrigues et dilemmes expérimentaux

Une première chaîne expérimentale est raccordée : après une fermeture de cabine observée et le rapport, une notification peut mener au bureau. Une première intrigue client est préparée dès qu’une fiche admissible existe et que les autres dossiers ne sont pas prioritaires ; les suivantes ne sont pas garanties chaque soir. La branche peut comprendre avertissement, plainte, retour du client, seconde plainte, révélation et confrontation. L'alliée nécessite une troisième adulte admissible. Si personne n'est disponible pour une seconde plainte, on peut attendre ou clore sans inventer de victime.

Le client est inventé par le mod ; aucune agression n'est détectée dans les interactions du jeu. Ollama peut proposer les éléments du récit et des répliques ; en cas d'échec, des secours sont disponibles. Le modèle peut inventer ou contredire des faits dans sa prose. Accepter de protéger le client demande une confirmation de **500 $** et modifie expérimentalement l'argent natif. En cas de résultat incertain, ne sauvegardez pas ; rechargez une copie cohérente. Les sauvegardes du jeu et du mod ne sont pas atomiques ; sauvegardez après un choix sur le slot chargé, pas seulement dans l'autosave.

Les cinq dilemmes grossesse et post-naissance sont également raccordés à une scène au matin, avec un possible versement d'aide de 200 $ après confirmation et une collecte de lait stockée dans le mod. La pression ne force pas une affectation au travail. Le repos accordé tente d'empêcher l'affectation en cabine. Les deux effets économiques expérimentaux et les sauvegardes demandent une copie de la partie.

Les douze autres sujets consignés sont aussi raccordés : dette, secret, dossier, division, aide conditionnelle, dissimulation, documents, surveillance, rapport, complicité, silence et registres. Ils sont tirés au sort après fermeture lorsqu’aucun dossier prioritaire n’est actif ; leur apparition n’est pas garantie pendant une courte session. Les choix abusifs donnent une confrontation différée, avec mémoires et bien-être par fille. Trois sujets nécessitent deux adultes distinctes. Ces situations sont fictives : la surveillance et les registres ne sont pas des systèmes natifs modifiés ; l’aide conditionnelle reste narrative. Les frais fabriqués transfèrent 200 $ de la fille au club (remboursement possible), et le paiement du silence transfère 200 $ à la fille sans la contraindre à se taire. Les papiers retenus bloquent expérimentalement le bouton de licenciement, pas un départ autonome. La réparation est une promesse narrative. Une personne devenue indisponible peut laisser une suite en attente.

Ne lancez pas encore l’essai complet : plusieurs décisions restent narratives. Les crochets, l’interface, le portrait et l’économie n’ont pas été validés dans le jeu. Sauvegarder manuellement sur le slot chargé après chaque choix ; l’autosauvegarde intervient avant les décisions du matin.

## Modèle et limites importantes

Pour utiliser un modèle précis plutôt que le premier disponible, inscrivez son nom exact (`ollama list`) sur une ligne dans `BepInEx/config/VenusClubIA/modele.txt`, dans le dossier du jeu. Le fichier et les autres consignes sont conservés lors des mises à jour. Si le modèle choisi est absent, le mod utilise les textes de secours, sans sélectionner silencieusement un autre modèle. Ollama doit être démarré sur le même PC.

Le repos après naissance tente d'empêcher l'affectation en cabine pendant la convalescence. Il dépend d'un hook expérimental et d'un suivi sain et actif : en cas d'incompatibilité ou d'erreur, le jeu peut laisser travailler la fille ; consulter le journal BepInEx. L'affichage du portrait natif en pied n'est pas garanti. Les réponses libres peuvent modifier l'affection native : Ollama classe le ton et le mod utilise la méthode du jeu pour appliquer au maximum un point en plus ou en moins par fille et par jour. Les messages neutres, ambigus ou non classés n'ont aucun effet natif ; le bouton de soutien agit séparément sur le bien-être du mod. Le classement peut se tromper et ce pont n'est pas validé en jeu. Si le résultat natif est incertain, ne sauvegardez pas et rechargez une copie cohérente. Le modèle réel, les hooks et l'ensemble des sauvegardes restent à vérifier dans le jeu.

## Logos

L'installateur copie les cinq logos validés. Le suivi affiche les pictogrammes de grossesse et de lactation ; la crèche affiche les comptes de naissances détaillées connues avec les pictogrammes fille, garçon et grossesse gémellaire. Les données anciennes peuvent ne pas préciser le sexe ; ces chiffres ne représentent pas la répartition actuelle des enfants en crèche. Si un logo manque ou ne peut être chargé, son compte est affiché en texte et le journal le signale. Le rendu réel reste à vérifier pendant l'essai.

## Frais de crèche

Une fois le suivi du mod activé, les frais de crèche sont automatiques, sans bouton d'activation : 50 $ par enfant présent en crèche et par jour de jeu consécutif observé. Aucun prélèvement s'il n'y a aucun enfant en crèche ; les enfants placés ailleurs ne sont pas comptés. Les événements n'ajoutent pas de frais séparés ; leurs effets d'ambiance restent propres au mod. Les jours non observés ne sont pas rattrapés ; si le solde est insuffisant, aucun débit ni rattrapage automatique. Le prélèvement est suspendu si le suivi ou le pont économique est indisponible. Les anciennes options de frais enregistrées sont ignorées. Ce pont économique est expérimental, non validé en jeu : conserver une copie de la partie et des données du mod.
