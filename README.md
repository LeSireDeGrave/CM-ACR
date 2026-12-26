<div align="center">

# CM-ACR

**Content Manager for Assetto Corsa Rally** · **V1.0.1**

### Déposer. Installer. Rouler.

[![Version](https://img.shields.io/badge/version-1.0.1-e3263b)](https://github.com/LeSireDeGrave/CM-ACR/releases/latest)
[![Windows](https://img.shields.io/badge/Windows-11%20x64-0078D4)](#installation)
[![Licence MIT](https://img.shields.io/badge/licence-MIT-20a66a)](LICENSE)
[![Discord](https://img.shields.io/badge/Discord-Communauté-5865F2?logo=discord&logoColor=white)](https://discord.gg/Y4zg9tPHQ)

**Pilote X — N° 68** · Développé avec l'aide de l'IA · ChatGPT

Logiciel libre, gratuit, local et communautaire. Indépendant et non officiel.

[Télécharger CM-ACR V1.0.1](https://github.com/LeSireDeGrave/CM-ACR/releases/latest/download/CM-ACR-Setup-v1.0.1-win-x64.exe) · [Signaler un problème](https://github.com/LeSireDeGrave/CM-ACR/issues) · [Discord](https://discord.gg/Y4zg9tPHQ)

</div>

## Présentation

CM-ACR aide à organiser les rallyes, spéciales, livrées et setups d'Assetto Corsa Rally depuis une bibliothèque locale persistante. L'interface propose trois thèmes et neuf langues. La gestion des rallyes et spéciales est le module principal.

> Les captures d'écran réelles ne sont pas incluses dans ce dépôt : aucun fichier de capture exploitable n'était disponible pendant la préparation de la publication. Aucune maquette n'est présentée comme une capture de l'application.

## Fonctionnalités

### Rallyes & spéciales

- Import de plusieurs archives ZIP, RAR, 7z et dossiers décompressés.
- Analyse de la structure interne et des triplets Unreal avant de qualifier un paquet.
- Bibliothèque locale persistante, vignettes, favoris et dates.
- Installation, réinstallation, activation, désactivation et désinstallation des paquets qualifiés.
- Contrôle des doublons, conflits de fichiers et modifications effectuées hors de CM-ACR.
- Les installateurs et scripts contenus dans les archives ne sont jamais lancés automatiquement.


### Correctif V1.0.1 — spéciales

- Installation complète des paquets qualifiés, y compris les archives contenant plusieurs spéciales et leurs crédits ; correction des chemins d’entrées RAR.
- Détection et réparation des fichiers manquants ; réanalyse du manifeste avant opération et protection des registres et dépendances partagées.
- Protection des fichiers modifiés à l’extérieur ; les installations manuelles peuvent être reconnues après import de leur archive et vérification des empreintes.
- Commandes de vérification et de réparation, menu contextuel et filtres traduits ; suppression du nettoyage automatique injustifié des copies de bibliothèque.

Pour mettre à jour la V1.0.0, fermez CM-ACR puis lancez l’installateur V1.0.1 : il utilise le même emplacement et conserve bibliothèque, catalogue et préférences.

### Atelier des livrées

- Collections organisées par véhicule.
- Import depuis l'atelier, Mon garage ou une fiche véhicule, y compris par glisser-déposer.
- Bibliothèque persistante, installation, réinstallation et retrait des livrées personnalisées gérées.
- Détection de compatibilité et accès direct aux dossiers du jeu et de CM-ACR.

### Atelier mécanique

- Collections par voiture et import des exports JSON avec vérification du véhicule.
- Consultation des setups personnels détectés dans ACR en lecture seule.
- Affichage des propriétés décodées, favoris, comparaison lorsque les valeurs sont disponibles, export et carnet d'essais.
- Détection des doublons de catalogue sans écrire dans les sauvegardes ACR.

### Mon garage et interface

- Vignettes des véhicules détectés et accès à leurs collections.
- Import direct de livrées et setups depuis le véhicule sélectionné.
- Thèmes Système, Clair et Sport; français, anglais, allemand, danois, italien, espagnol, chinois simplifié, japonais et coréen.
- Navigation contextuelle, sélecteur Globe et liens vers les emplacements réels.

## Installation

Téléchargez `CM-ACR-Setup-v1.0.1-win-x64.exe` depuis la [Release V1.0.1](https://github.com/LeSireDeGrave/CM-ACR/releases/latest). L'installation se fait par utilisateur sous `%LOCALAPPDATA%\Programs\CM-ACR`, avec un raccourci du menu Démarrer et une option facultative pour le Bureau. L'installateur embarque l'application et son runtime .NET; aucune installation manuelle du runtime n'est requise.

La désinstallation de CM-ACR retire les fichiers de l'application et ses raccourcis. Elle ne supprime pas la bibliothèque, le catalogue, les préférences, les setups ou autres contenus utilisateur et ne modifie pas l'installation d'Assetto Corsa Rally.

## Limites connues

- Un fichier différent n’est jamais remplacé automatiquement ; sa restauration avec sauvegarde n’est pas encore proposée.
- La découverte autonome des installations manuelles reste à développer : importez leur archive correspondante pour vérifier les empreintes.
- La cause historique exacte de l’installation incomplète observée en V1.0.0 n’a pas pu être établie.

- L'acceptation d'une extension ZIP, RAR ou 7z ne garantit pas que le contenu puisse être installé. Les archives sont évaluées d'après leur structure réelle; les dépendances partagées et certains triplets Unreal restent à qualifier.
- Les mods non qualifiés ne sont pas installés automatiquement. Suivez les instructions de leur auteur pour une installation manuelle. Semetin, Tossa Sant Feliu et Créqui font partie des structures encore non qualifiées.
- Les setups personnels ACR sont en lecture seule lorsque leurs paramètres binaires ne sont pas décodés. CM-ACR n'écrit pas dans les sauvegardes ACR; les réglages d'origine ne sont pas encore identifiés de manière fiable.
- Une comparaison des valeurs est proposée seulement lorsque les paramètres nécessaires sont effectivement décodés.

Les contrôles de dépendances non finalisés et leurs réserves restent décrits dans [l’audit V1.0.0](docs/dependency-audit-v1.0.0.md).

## Bibliothèque et confidentialité

CM-ACR fonctionne localement et ne requiert pas de compte. Les préférences et catalogues sont sous `%LOCALAPPDATA%\CM-ACR`; l'emplacement de la bibliothèque de contenu est configurable. La découverte et la consultation des setups ne modifient pas les sauvegardes du jeu.

## Documentation

- [Étude du format des setups](docs/setup-format-study.md)
- [Qualification des archives de spéciales](docs/stage-archive-qualification.md)
- [Référence Plaine des Vosges 2026](docs/stage-reference-pdv2026.md)
- [Notices des composants tiers](docs/third-party-notices.md)
- [Provenance des illustrations](docs/artwork-provenance.md)
- [Contrôle de sécurité des dépendances](docs/dependency-audit-v1.0.0.md)
- [Script Inno Setup](installer/CM-ACR.iss)

## Liens officiels

[Dépôt](https://github.com/LeSireDeGrave/CM-ACR) · [Téléchargements](https://github.com/LeSireDeGrave/CM-ACR/releases) · [Signaler un problème](https://github.com/LeSireDeGrave/CM-ACR/issues) · [Discord](https://discord.gg/Y4zg9tPHQ) · [Licence MIT](https://opensource.org/license/mit)

## Communauté et assistance

[Rejoindre le Discord officiel — Le Sire de Grave · Software Studio](https://discord.gg/Y4zg9tPHQ) pour obtenir de l'aide, signaler des problèmes, proposer des améliorations et suivre les actualités des logiciels.

## Licence et crédits

Le code CM-ACR est sous licence MIT; voir [LICENSE](LICENSE). Les composants tiers sont indiqués dans [les notices](docs/third-party-notices.md). Les fichiers graphiques de `assets/` ont des conditions de redistribution distinctes qui ne sont pas documentées dans le dépôt. Assetto Corsa Rally et ses marques appartiennent à leurs ayants droit. CM-ACR est un logiciel communautaire indépendant et non officiel.

---

## English

**Content Manager for Assetto Corsa Rally** · **V1.0.1**

### Drop. Install. Drive.

CM-ACR is a free, local content library manager for Assetto Corsa Rally. It is independent, unofficial community software by Pilote X (No. 68), developed with help from AI · ChatGPT. It works without a mandatory account and provides three themes and nine offline languages.

### Features

- **Rallies & Stages:** multi-file ZIP, RAR, 7z and extracted-folder import; internal package analysis; persistent library; install, reinstall, enable, disable and uninstall qualified stage packages; duplicate and conflict detection.
- **Liveries:** per-car collections, import from the garage or a vehicle page, compatibility checks, persistent library, install and removal of managed custom liveries.
- **Setups:** per-car collections, setup JSON import, read-only discovery of personal ACR setups, decoded parameter display, favourites, comparison when values are available, JSON export and driver notebook.
- **Garage and interface:** detected vehicle cards, contextual navigation, direct folder access, System, Light and Sport themes, and nine languages.

Archive extensions alone do not guarantee compatibility. Unqualified mods require manual installation following their authors' instructions. Personal setups found in ACR saves remain read-only when their binary parameters have not been decoded; CM-ACR does not write to ACR save files. Original setups are not yet reliably identified.


### V1.0.1 stage hotfix

Qualified packages install all required Unreal files and matching credits, including bundles with multiple stages; RAR entry paths are handled correctly. Missing files are detected and restored after reanalysing the archive manifest. Shared registries and dependencies are preserved, and externally modified files are protected. Manual installations can be recognised after importing the corresponding archive and verifying hashes. Integrity and repair commands, a stage context menu and translated filters are available; unjustified automatic deletion of library copies has been removed.

Automatic replacement of different files is blocked. Automatic discovery of manual installations is not yet available. Some complex mods require manual installation; personal ACR setups remain read-only when their binary parameters have not been decoded. The exact historical cause of the V1.0.0 incomplete installation could not be established. This release does not resolve every mod incompatibility.

To upgrade from V1.0.0, close CM-ACR and run the V1.0.1 installer. It retains the existing per-user location, library, catalogue and preferences.

### Download and support

Download the Windows 11 x64 installer from [GitHub Releases](https://github.com/LeSireDeGrave/CM-ACR/releases/latest). It includes the .NET runtime. The per-user installer uses `%LOCALAPPDATA%\Programs\CM-ACR`; uninstalling the app preserves the CM-ACR library, catalogue, preferences and game content.

[Join the official Le Sire de Grave - Software Studio Discord](https://discord.gg/Y4zg9tPHQ) for support, bug reports, feature suggestions and software updates.

CM-ACR source code is licensed under the [MIT License](LICENSE). See [third-party notices](docs/third-party-notices.md) and the [technical documentation](docs/).
