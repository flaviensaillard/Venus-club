# Consignes et personnalités pour Ollama

Ces deux fichiers UTF-8 sont copiés lors de l'installation vers `BepInEx/config/VenusClubIA/` du jeu **uniquement s'ils n'existent pas**. Modifiez les copies installées avec un éditeur de texte, jeu fermé ou entre deux requêtes : elles sont relues à chaque requête. Gardez les titres `[nom du dossier]` exactement identiques aux girlpacks. Les descriptions sont des personnalités de fiction et pas des faits sur les personnes réelles.

La mémoire appartient au fichier annexe du mod pour chaque emplacement de sauvegarde, et non à ces fichiers. Elle suit les limites et les risques du système de sauvegarde séparée. L'historique complet enregistré n'est pas entièrement envoyé au modèle : seuls des extraits récents sont injectés, avec les décisions enregistrées et l'état actuel. Ollama tourne localement sur le port standard. Les noms et le texte de vos conversations lui sont transmis, ainsi que les statistiques disponibles ; ils ne sont pas envoyés à un service distant par le mod. Ollama ou son modèle peuvent avoir leur propre comportement de journalisation.

Une réponse libre n'exécute pas d'action par elle-même. Seules les actions explicites autorisées et confirmées par le mod changent son état ; aucune écriture automatique dans les statistiques natives du jeu n'est actuellement validée.
