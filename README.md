# CM-ACR

**Content Manager for Assetto Corsa Rally** · logiciel communautaire indépendant et non officiel  
Conçu par Pilote X (N° 68), avec l'aide de l'IA · ChatGPT

CM-ACR est une application Windows x64 locale pour organiser du contenu Assetto Corsa Rally. L'application fonctionne hors ligne pour la gestion de la bibliothèque. Son module prioritaire est **Rallyes & Spéciales**.

## Fonctionnalités disponibles

- Détection de l'installation d'Assetto Corsa Rally, avec sélection manuelle du dossier du jeu.
- Import et catalogue persistant d'archives de Stage Mods qualifiées, avec nom de spéciale, dates, empreintes, favoris et état d'installation vérifié.
- Installation et réinstallation d'une spéciale depuis la copie conservée par CM-ACR, activation/désactivation et désinstallation du jeu en conservant la bibliothèque CM-ACR.
- Détection de doublons, conflits de fichiers et changements externes avant les actions sur les mods. Les scripts et installateurs contenus dans les archives ne sont pas exécutés.
- Inventaire en lecture seule des voitures et livrées présentes dans ACR.
- Import local d'exports JSON de setups, classement par véhicule, consultation des paramètres décodés, comparaison, favoris et export JSON. Le catalogue ne prétend pas qu'un setup importé est installé dans ACR.
- Trois thèmes (Système, Clair et Sport), neuf langues hors ligne, et accès aux dossiers réels du jeu et des bibliothèques CM-ACR.

## Limites connues

- La compatibilité des archives de spéciales est déterminée par leur structure interne, pas uniquement leur extension. Les triplets Unreal PAK/UCAS/UTOC et dépendances ne sont acceptés que lorsque leur rôle est qualifié. Les résultats des archives réelles examinées sont dans [la qualification des archives](docs/stage-archive-qualification.md), et le cas de référence Plaine des Vosges 2026 dans [sa fiche dédiée](docs/stage-reference-pdv2026.md).
- ZIP, RAR, 7z et dossiers peuvent être examinés, mais une extension prise en charge par le sélecteur ne garantit pas que le contenu soit installable. Certaines structures multi-spéciales, dépendances communes ou archives contenant des outils/scripts restent ambiguës et sont refusées à l'installation.
- Les livrées sont actuellement recensées en lecture seule. L'installation, l'activation et la désinstallation automatisées des livrées ne sont pas qualifiées.
- Les setups personnels repérés dans la sauvegarde ACR sont consultés en lecture seule. L'écriture, la restauration et la suppression individuelles dans les sauvegardes réelles restent désactivées tant que le format et la procédure n'ont pas été qualifiés sur des copies isolées. Les réglages d'origine ne sont pas encore identifiés de manière fiable.
- Les paramètres dont le format binaire n'est pas décodé ne sont pas présentés comme des valeurs comparables.

## Données locales et protection

Les préférences et catalogues CM-ACR sont stockés sous `%LOCALAPPDATA%\CM-ACR`. Par défaut, les copies de bibliothèque se trouvent sous `%LOCALAPPDATA%\CM-ACR\Library`. Les originaux des utilisateurs ne sont pas déplacés. CM-ACR ne modifie pas les sauvegardes ACR pendant la découverte ou la consultation en lecture seule.

Les fichiers compilés, journaux, archives de mods, contenus personnels et sauvegardes de jeu ne font pas partie des sources à publier. Voir [.gitignore](.gitignore).

## Documentation technique

- [Étude du format des setups](docs/setup-format-study.md)
- [Qualification des archives de spéciales](docs/stage-archive-qualification.md)
- [Qualification de Plaine des Vosges 2026](docs/stage-reference-pdv2026.md)

Les captures `docs/screenshots/` n'étaient pas présentes dans le dossier de travail au moment de préparer ce checkpoint; aucune image illustrative n'est présentée comme une capture réelle.

## Démarrage en développement

- Projet : `src/CMACR/CMACR.csproj`
- Solution : `CM-ACR.slnx`
- Lancement : `dotnet run --project src/CMACR`
- Cible : Windows x64, .NET 10, Avalonia 12

## Licence

CM-ACR est distribué sous licence MIT. Voir [LICENSE](LICENSE). Assetto Corsa Rally et ses marques appartiennent à leurs ayants droit. CM-ACR est un projet communautaire indépendant et non officiel.

---

# CM-ACR (English)

**Content Manager for Assetto Corsa Rally** · independent, unofficial community software  
Created by Pilote X (No. 68), with help from AI · ChatGPT

CM-ACR is a local Windows x64 application for organising Assetto Corsa Rally content. Library management works offline. **Rallies & Stages** is the primary module.

## Available features

- Assetto Corsa Rally installation discovery, with manual game-folder selection.
- Persistent catalogue and import of qualified Stage Mod archives, including stage name, dates, file hashes, favourites and verified installation state.
- Install or reinstall a stage from the copy retained by CM-ACR, enable/disable it, and uninstall it from the game while keeping it in the CM-ACR library.
- Detection of duplicate files, conflicts and external changes before mod operations. Installers and scripts inside archives are never executed.
- Read-only inventory of cars and liveries found in ACR.
- Import of setup-export JSON files, organisation by car, viewing decoded parameters, comparison, favourites and JSON export. An imported catalogue entry is not reported as installed in ACR.
- System, Light and Sport themes, nine offline languages, and shortcuts to the actual game and CM-ACR library folders.

## Known limitations

- Stage archive compatibility is based on internal structure, not the file extension alone. Unreal PAK/UCAS/UTOC triplets and dependencies are accepted only when their role is qualified. Findings from inspected real archives are documented in the [stage archive qualification](docs/stage-archive-qualification.md); the Plaine des Vosges 2026 reference case is described [here](docs/stage-reference-pdv2026.md).
- ZIP, RAR, 7z and extracted folders can be inspected, but a file picker accepting an extension does not mean every archive can be installed. Ambiguous multi-stage layouts, shared dependencies and archives containing tools or scripts are refused for installation.
- Liveries are currently inventoried read-only. Automated livery installation, activation and removal have not been qualified.
- Personal setups found in the ACR save are read-only. Writing, restoring or individually removing setups from real saves remains disabled until the format and procedure have been qualified on isolated copies. Original game setups have not yet been reliably identified.
- Values from undecoded binary parameters are not presented as comparable setup values.

## Local data and safety

CM-ACR preferences and catalogues are stored under `%LOCALAPPDATA%\CM-ACR`. The default library copy location is `%LOCALAPPDATA%\CM-ACR\Library`. User originals are not moved. ACR save files are not modified during discovery or read-only inspection.

Build outputs, logs, mod archives, personal content and game saves are excluded from source publication. See [.gitignore](.gitignore).

## Technical documentation

- [Setup format study](docs/setup-format-study.md)
- [Stage archive qualification](docs/stage-archive-qualification.md)
- [Plaine des Vosges 2026 qualification](docs/stage-reference-pdv2026.md)

No `docs/screenshots/` captures were present in the working folder when this checkpoint was prepared; no illustrative image is labelled as a real screenshot.

## Development

- Project: `src/CMACR/CMACR.csproj`
- Solution: `CM-ACR.slnx`
- Run: `dotnet run --project src/CMACR`
- Target: Windows x64, .NET 10, Avalonia 12

## Licence

CM-ACR is distributed under the MIT License. See [LICENSE](LICENSE). Assetto Corsa Rally and its trademarks belong to their respective owners. CM-ACR is an independent, unofficial community project.
