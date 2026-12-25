# Étude de la sauvegarde des setups ACR

## Périmètre et intégrité

Le fichier de sauvegarde ACR actuellement détecté a été copié dans un fichier temporaire isolé avant analyse. L’original n’a pas été modifié. La copie analysée mesurait 146 175 octets et son SHA-256 était `46B7ADE244D1FFFE343077C15B3EA986E658191D8BDE9B737D5DF1C4515D1DC2`.

La copie porte une enveloppe GVAS et contient le marqueur `CarSetupsSaveGameData`. L’analyse de lecture seule a trouvé 39 séquences candidates de métadonnées (version, identifiant de voiture et champs voisins) et le lecteur actuel en affiche 39. Ce résultat décrit le heuristique utilisé; il ne constitue pas une validation complète des limites ni de la structure de chaque record.

La lecture qualifie uniquement le recensement des métadonnées pour cet exemplaire. Elle ne décode pas les paramètres binaires et ne valide pas les longueurs de tous les blocs, les migrations, les identifiants durables ou le comportement pendant une écriture du jeu. CM-ACR synchronise donc la liste au démarrage et après les changements de fichier, sans écrire dans la sauvegarde et sans marquer les setups comme installés par CM-ACR.

## Export JSON fourni

Un export JSON fourni pour l’analyse contient `ExportVersion`, `ExportedBy`, `ExportedAt`, `SourceGame` et un tableau `Setups`. Son chemin, le nom du setup, l’auteur, la voiture et les valeurs personnelles ne sont pas publiés. `TemplateDataBase64` contient les données de réglage sérialisées. `SetupHash` n’est pas le SHA-256 direct des octets décodés : CM-ACR ne le traite donc pas comme une empreinte de fichier.

CM-ACR accepte les exports JSON reconnus avec ou sans BOM UTF-8, conserve la copie source et chaque record JSON brut, y compris `TemplateDataBase64`, `SetupHash` et les propriétés inconnues. L’export individuel conserve aussi les métadonnées inconnues de la racine et le payload du record sans recalculer le hash. La vue est organisée par véhicule; l’import depuis une collection de véhicule refuse tout record dont `CarName` ne correspond pas. Les annotations du carnet pilote et les favoris sont enregistrés séparément dans les données de CM-ACR. Le statut ACR reste « non vérifié ».

## Outils communautaires examinés

- [ACR Setup Studio — source du parseur](https://github.com/fredmayor88/acr-setup-studio/blob/main/js/setups/savefile.js) décrit une lecture et une sérialisation des enregistrements du fichier, en conservant l’en-tête et les autres setups. Le dépôt est sous [AGPL-3.0](https://github.com/fredmayor88/acr-setup-studio/blob/main/LICENSE). Son code n’est pas repris dans CM-ACR.
- [ACR Setup Studio Companion](https://github.com/fredmayor88/acr-setup-studio-companion/blob/main/README.md) documente des protections de mutation, notamment le refus d’écrire pendant que le jeu tourne, une sauvegarde préalable et un remplacement par fichier temporaire. Son dépôt est également sous [AGPL-3.0](https://github.com/fredmayor88/acr-setup-studio-companion/blob/main/LICENSE). Son code n’est pas repris.
- [AC Rally car setup manager by Sheldor](https://www.overtake.gg/downloads/ac-rally-car-setup-manager-by-sheldor.85944/) indique que les setups partagent un fichier, demande qu’un setup existe déjà, déconseille l’import pendant que le jeu tourne et annonce la création d’une sauvegarde avant modification. Le binaire communautaire n’est pas utilisé et aucune licence de code source n’a été identifiée sur sa page.

Ces sources indiquent qu’une insertion/suppression individuelle est techniquement possible avec un parseur de records et une sérialisation complète, mais elles ne suffisent pas à autoriser l’écriture de CM-ACR. Une qualification future doit comparer sur copies isolées les octets des records conservés, les setups créés dans le jeu, les noms/doublons, les versions de sauvegarde et la reprise après interruption. Toute écriture ACR reste bloquée jusque-là.

## Inventaire CM-ACR en lecture seule

CM-ACR lit l’enveloppe GVAS et recense les entrées dont les marqueurs de version, l’identifiant véhicule et les champs de métadonnées sont reconnaissables. Les noms, auteurs (quand présents), identifiants de spéciale, surfaces et versions ne sont affichés que lorsqu’ils sont présents dans le fichier; aucune date d’ajout n’est attribuée à ces entrées.

Ce lecteur n’est pas un parseur qualifié des paramètres complets. La consultation précise des valeurs, la comparaison des paramètres, l’export JSON compatible, la duplication d’un enregistrement ACR et la restauration dans le jeu restent bloqués pour ces entrées. Les JSON importés dans CM-ACR conservent leurs fonctions existantes de consultation, comparaison et export. Aucune écriture n’est effectuée sur `CarSetupsDataSaveSlot.sav`.

Les réglages d’origine ne sont pas présents comme enregistrements identifiés dans ce fichier de sauvegarde. Les ressources d’installation ACR observées sont des archives Unreal; leur extraction et leur association aux surfaces et spéciales n’ont pas été qualifiées dans cette intervention. CM-ACR n’affiche donc aucun réglage d’origine fictif. La comparaison de valeurs est disponible seulement entre JSON importés dont `Properties` est décodé; une comparaison impliquant un setup personnel ACR affiche les métadonnées uniquement.

L’Atelier mécanique propose une grille de véhicules, une collection par véhicule, des filtres par surface, rallye, spéciale et origine, ainsi qu’un carnet pilote local (état, note, chrono saisi, conditions et commentaires). Les écritures, duplications, renommages, suppressions et restaurations individuelles dans la sauvegarde ACR restent désactivés tant qu’un parseur complet et un remplacement transactionnel n’ont pas été qualifiés sur copies isolées.

Les boutons d’accès dossiers ouvrent les emplacements du jeu (spéciales, livrées ou sauvegardes) et les répertoires `Rallies`, `Liveries` ou `Setups` de la bibliothèque CM-ACR. Ils ne modifient pas les fichiers du jeu.
