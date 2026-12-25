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

Les scripts et installateurs peuvent être présents dans un conteneur, mais ils ne sont ni extraits pour exécution ni lancés. Les archives Semetin, Tossa et Créqui restent non qualifiées comme paquets directs de spéciales car leurs entrées observées sont des ressources de menu ou des triplets `zzz_ACR_Maps…` dont la composition dépend de leur installation externe. Leur simple présence dans un ZIP/7z ne les rend pas compatibles.
