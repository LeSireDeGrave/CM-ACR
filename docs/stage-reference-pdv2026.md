# Qualification du premier Stage Mod

## Archive observée

Fichier source : `Plaine des Vosges 2026.rar` (archive fournie pour la qualification; chemin local omis)  
Taille RAR : 221,064,382 octets. L’archive présente 8 entrées dont un répertoire racine et 7 fichiers.

Le fichier de crédits identifie **Mirecourt (SS1) — Plaine des Vosges 2026 (FR)**, construit avec ACR Map Generator 0.11.1. Il donne la licence de conception CC BY-SA 4.0 et les crédits OSM/IGN. CM-ACR conserve ce texte au catalogue local quand l’archive est importée.

Le mod est un paquet Unreal IoStore : deux triplets `.pak`, `.ucas`, `.utoc` — un registre ACRMG partagé et un paquet de spéciale. Tous les six flux se lisent jusqu’au bout depuis le RAR et leur empreinte SHA-256 a été calculée sans extraire ni changer l’archive.

| Groupe | Préfixe | Taille totale |
|---|---|---:|
| Registre partagé | `zz_acrmg_registry_32_P` | 3,803,291 octets |
| Mirecourt SS1 | `zz_acrmg_s_acrmgplainedesvosges2026ss1_P` | 605,751,196 octets |

## Destination qualifiée

Destination des six fichiers pour les nouvelles installations :

`C:\Program Files (x86)\Steam\steamapps\common\Assetto Corsa Rally\acr\Content\Paks\~mods\<id-de-spéciale>`

Lors de la qualification, une copie correspondante des six fichiers Unreal et du fichier de crédits a été observée dans un dossier `~mods`. Les fichiers et leur correspondance avec l’archive ont été contrôlés; aucun chemin utilisateur, horodatage local ni empreinte du contenu utilisateur n’est publié ici.

CM-ACR garde le triplet du registre et le triplet de spéciale ensemble dans un sous-dossier par paquet, sans recopier l’enveloppe du RAR. La bibliothèque conserve l’archive et les crédits. Le [README de l’ACR Launcher communautaire](https://github.com/VictorLab75/AssettoCorsaRally-Launcher) documente également l’organisation des mods par sous-dossiers de `~mods` et indique que ce rangement ne change pas le chargement du jeu. Son code est source-disponible, mais sa licence interdit la réutilisation : CM-ACR n’en reprend aucun code. CM-ACR n’a pas lancé cette spéciale pour qualifier son chargement en course.

Les opérations CM-ACR vérifient que le jeu est fermé et que chaque fichier extrait correspond à l’empreinte du catalogue. Elles refusent un conflit ou un doublon sans écraser de fichier. La désactivation déplace le triplet de spéciale et le registre lorsqu’il n’est pas utilisé par un autre paquet dans le même emplacement, vers `ACR-Disabled-Mods`. La désinstallation retire les fichiers inchangés de ce paquet; une copie de registre référencée ailleurs est conservée.

## État

Archive analysée et qualifiée comme Stage Mod ACRMG : l’entrée de catalogue est Mirecourt SS1, dans Plaine des Vosges 2026, version ACR Map Generator 0.11.1. Le cycle installation, désactivation, activation et désinstallation a été contrôlé dans un dossier `~mods` temporaire avec l’archive réelle. Le conflit d’un fichier différent est refusé. L’archive source et la sauvegarde ACR des setups sont restées identiques. La copie préexistante du jeu est détectée par hash; le chargement de cette spéciale en course n’a pas été lancé pendant la recette.
