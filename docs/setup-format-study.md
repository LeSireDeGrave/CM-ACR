# Étude de la sauvegarde des setups ACR

## Périmètre et intégrité

Le fichier de sauvegarde ACR a été étudié sur une copie isolée. Les chemins locaux, empreintes et données d’inventaire personnels ne sont pas publiés. L’original n’a pas été modifié.

La copie porte une enveloppe GVAS et contient le marqueur `CarSetupsSaveGameData`. Un parseur de contrôle en lecture seule décode les FString et les tableaux connus, puis arrive exactement à la limite du bloc annoncée. Le résultat confirme qu’un inventaire des enregistrements personnels est possible sans publier leur nombre, leurs noms ou leur répartition par véhicule.

Cette correspondance structurelle qualifie la lecture d’inspection pour cet exemplaire. Elle ne qualifie pas encore l’écriture, les migrations entre versions ACR, les doublons, les identifiants stables, ni le comportement lorsque le jeu est ouvert. CM-ACR ne modifie donc pas ce fichier et ne marque aucun setup catalogué comme installé.

## Export JSON fourni

Un export JSON fourni pour l’analyse contient `ExportVersion`, `ExportedBy`, `ExportedAt`, `SourceGame` et un tableau `Setups`. Son chemin, le nom du setup, l’auteur, la voiture et les valeurs personnelles ne sont pas publiés. `TemplateDataBase64` contient les données de réglage sérialisées. `SetupHash` n’est pas le SHA-256 direct des octets décodés : CM-ACR ne le traite donc pas comme une empreinte de fichier.

CM-ACR accepte les exports JSON reconnus, conserve une copie locale du JSON original dans la bibliothèque Setups, permet de consulter et comparer les propriétés, d’exporter une entrée JSON et de retirer une entrée du catalogue. Le statut ACR reste « non vérifié ». Ces opérations ne touchent pas aux sauvegardes du jeu.

## Outils communautaires examinés

- [ACR Setup Studio — source du parseur](https://github.com/fredmayor88/acr-setup-studio/blob/main/js/setups/savefile.js) décrit une lecture et une sérialisation des enregistrements du fichier, en conservant l’en-tête et les autres setups. Le dépôt est sous [AGPL-3.0](https://github.com/fredmayor88/acr-setup-studio/blob/main/LICENSE). Son code n’est pas repris dans CM-ACR.
- [ACR Setup Studio Companion](https://github.com/fredmayor88/acr-setup-studio-companion/blob/main/README.md) documente des protections de mutation, notamment le refus d’écrire pendant que le jeu tourne, une sauvegarde préalable et un remplacement par fichier temporaire. Son dépôt est également sous [AGPL-3.0](https://github.com/fredmayor88/acr-setup-studio-companion/blob/main/LICENSE). Son code n’est pas repris.
- [AC Rally car setup manager by Sheldor](https://www.overtake.gg/downloads/ac-rally-car-setup-manager-by-sheldor.85944/) indique que les setups partagent un fichier, demande qu’un setup existe déjà, déconseille l’import pendant que le jeu tourne et annonce la création d’une sauvegarde avant modification. Le binaire communautaire n’est pas utilisé et aucune licence de code source n’a été identifiée sur sa page.

Ces sources indiquent qu’une insertion/suppression individuelle est techniquement possible avec un parseur de records et une sérialisation complète, mais elles ne suffisent pas à autoriser l’écriture de CM-ACR. Une qualification future doit comparer sur copies isolées les octets des records conservés, les setups créés dans le jeu, les noms/doublons, les versions de sauvegarde et la reprise après interruption. Toute écriture ACR reste bloquée jusque-là.

## Inventaire CM-ACR en lecture seule

CM-ACR lit l’enveloppe GVAS et recense les entrées dont les marqueurs de version, l’identifiant véhicule et les champs de métadonnées sont reconnaissables. Les noms, auteurs (quand présents), identifiants de spéciale, surfaces et versions ne sont affichés que lorsqu’ils sont présents dans le fichier; aucune date d’ajout n’est attribuée à ces entrées.

Ce lecteur n’est pas un parseur qualifié des paramètres complets. La consultation précise des valeurs, la comparaison des paramètres, l’export JSON compatible, la duplication d’un enregistrement ACR et la restauration dans le jeu restent bloqués pour ces entrées. Les JSON importés dans CM-ACR conservent leurs fonctions existantes de consultation, comparaison et export. Aucune écriture n’est effectuée sur `CarSetupsDataSaveSlot.sav`.

Les réglages d’origine ne sont pas présents comme enregistrements identifiés dans ce fichier de sauvegarde. Les ressources d’installation ACR observées sont des archives Unreal; leur extraction et leur association aux surfaces et spéciales n’ont pas été qualifiées dans cette intervention. CM-ACR n’affiche donc aucun réglage d’origine fictif.

Les boutons d’accès dossiers ouvrent les emplacements du jeu (spéciales, livrées ou sauvegardes) et les répertoires `Rallies`, `Liveries` ou `Setups` de la bibliothèque CM-ACR. Ils ne modifient pas les fichiers du jeu.
