# CM-ACR — règles du projet

- Développer uniquement dans `C:\Dev\CM-ACR`.
- Application locale, Windows x64, C#/.NET 10, Avalonia 12.2.2, architecture séparant interface, modèles et services.
- Ne jamais écrire dans l'installation du jeu ou les sauvegardes sans format et transaction qualifiés. Préserver les données utilisateur.
- Priorité produit : Rallyes/Stage Mods, puis Livrées, Setups et Garage. Pour les Stage Mods, garder la source intacte, analyser le paquet, cibler seulement `acr\Content\Paks\~mods`, bloquer les collisions et exiger que le jeu soit fermé.
- Ne jamais exécuter scripts ou binaires provenant d'un contenu importé. Toute analyse d'archive doit résister aux chemins de traversée et liens.
- Ne pas présenter une fonction comme opérationnelle tant qu'elle n'est pas implémentée et qualifiée.
- Conserver les sources importées intactes ; stocker uniquement un catalogue local CM-ACR.
- Pas de cloud, télémétrie, compte ni dépendance réseau requise au fonctionnement.
- Vérifications sobres : compilation Release finale et contrôles ciblés nécessaires, sans campagnes redondantes.
