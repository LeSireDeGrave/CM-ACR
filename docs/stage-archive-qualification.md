# Qualification des archives de spéciales

Inspection effectuée en listant les entrées des archives situées dans `Téléchargements/ACR/Circuits`. Aucun script ou installateur n’a été exécuté et aucun contenu n’a été installé pendant cette inspection.

| Archive | Structure observée | Décision |
| --- | --- | --- |
| `ACR_Semetin_Installer_v0.8.1_r4.zip` | 100 entrées, dont 96 PAK/UCAS/UTOC de ressources de menu localisées et `INSTALL_Semetin.bat` | Refusée par l’import direct de spéciale : pas de triplet de spéciale ACR reconnu. Le BAT reste inerte. |
| `ACR_Tossa_Sant_Feliu_FULL_Installer_v0.9.8_r3.zip` | 101 entrées, dont 96 fichiers Unreal de menu et `INSTALL_Tossa_Sant_Feliu.bat` | Refusée pour la même raison; l’installeur n’est jamais lancé. |
| `acrb_s_acrbrouteduvolcanonalltrails_P.zip` | Trois fichiers à la racine : un PAK, un UCAS et un UTOC portant le même identifiant `acrb_s_…` | Acceptée comme spéciale directe après vérification des empreintes des trois fichiers. |
| `Crequy_ACR07_v3.7z` | 595 entrées, 51 fichiers Unreal formant 17 triplets `zzz_ACR_Maps…`, plus des scripts et outils | Refusée : plusieurs groupes de paquets génériques et scripts donnent une composition de mod ambiguë. Aucun outil n’est exécuté. |
| `Giraglia 2006 - Macinaggio Centuri v1.0.zip` | 14 entrées, dont quatre triplets explicitement nommés `COPY INTO ~mods`: une spéciale, un registre et deux dépendances `pakchunk99-`; README et crédits | Acceptée après vérification des quatre triplets; seules ces données Unreal reconnues sont installables. |
| `Mouto&pons Two Women, One Legend.zip` | Métadonnées de livrée et textures DDS/PNG, sans paquet Unreal de spéciale | Refusée par l’import de spéciales. |

Les archives ZIP, RAR et 7z sont ouvertes en lecture avec SharpCompress. L’analyse retient uniquement les entrées PAK/UCAS/UTOC qualifiées et contrôle leurs triplets et leurs noms cibles. Un bundle avec plusieurs triplets `zz_acrmg_s_…` ou `acrb_s_…` et un registre partagé est catalogué ensemble; les conflits de noms cibles restent bloquants. Les dossiers décompressés passent par le même analyseur après création d’une copie temporaire locale contenant les seuls fichiers Unreal et crédits reconnus.

Les scripts et installateurs peuvent être présents dans un conteneur, mais ils ne sont jamais exécutés. Pour Semetin et Tossa, une lecture textuelle des BAT a confirmé que le triplet de carte est copié dans `acr\Content\Paks`, puis que des triplets de menu globaux sont reconstruits/remplacés en parcourant les autres paquets installés. Les BAT retirent aussi des copies de paquets de menu de plusieurs emplacements. Le moteur CM-ACR n’écrit volontairement que dans `~mods`; il ne reproduit donc pas ces suppressions ou modifications globales. Ces deux archives sont conservées en bibliothèque avec l’état « À qualifier » et l’installation bloquée.

Créqui contient 17 triplets `zzz_ACR_Maps…` et des scripts/outils. Les fichiers ne sont pas attribués à des spéciales individuelles ou à des dépendances installables de façon sûre; l’archive est conservée et bloquée. Le ZIP Mouto ne contient pas de triplet Unreal de spéciale; aucun fichier n’est installé comme spéciale. Les triplets directs de Route du Volcan et Giraglia restent les seuls exemples de cette série qui passent l’analyse et les règles de destination/conflict.

Le moteur conserve désormais les archives dont les triplets Unreal sont présents mais dont le rôle, la composition, les dépendances ou les conflits ne sont pas qualifiés. Elles apparaissent comme « À qualifier », gardent leur archive originale dans la bibliothèque CM-ACR et ne peuvent pas lancer les actions d’installation, activation, désactivation ou désinstallation. Un conteneur sans Unreal reconnu peut également être conservé comme archive non identifiée; son extension seule ne le rend pas compatible.
