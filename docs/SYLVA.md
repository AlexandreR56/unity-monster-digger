# Sylva · Forêt des loups

[Brief initial](ZONE_05_BRIEF.md) · [Sources](../art-source/environments/forest/) · [Recette](../Temp-agent/Sylva/)

## Accès et génération

Partir de Main. Le reçu `encounter/khepra-setek` ouvre le portail de Khepra. Le point d’arrivée de la scène additive `Zone05_WolfForest` est à (0, 0, 186,64) en coordonnées monde. La carte conserve `haunted-forest`, la destination `sylva-landing` et les anciens identifiants de découverte. Le passage de prévisualisation a été retiré du portail, de la carte et de la reprise. Ignis reste planifié.

Dans Unity 6000.5.3f1, enregistrer les scènes en cours avant d’utiliser **Tools / Monster Digger / Install Sylva wolf forest**. Le générateur remplace la racine Sylva et configure les connexions, la carte et les fouilles. Modifier les sources `Forest*.cs` avant régénération. Après régénération, relancer [la passe des sentiers et des bordures](WORLD_POLISH.md) pour retrouver les 22 fouilles et les rochers de rive. **Validate Sylva layout** contrôle les appuis, les deux portes, le NavMesh, les points de jeu et produit les vues de contrôle dans `Temp-agent/Sylva`. La recette de cette passe utilise des copies isolées et des emplacements de sauvegarde dédiés.

## Parcours et contenu

- Au sud, l’éclaireur patrouille près de la clairière des premières fouilles. Le grand chêne marque la bifurcation vers la cour du forestier. Le chalet reste fermé.
- À l’ouest, le reliquaire du chalet demande 40 de puissance cumulée et donne une jambe gauche rare VioletSkeletonWarrior. Le vallon rejoint la mare traversable. La cache secondaire de 35 pièces est liée au gardien du gué.
- À l’est, le camp et le bois des griffures ouvrent sur les tanières. Deux gardiens protègent le coffre de 115 pièces. Les empreintes convergent vers le rocher à la patte. Des traverses relient le vallon, le chalet et les tanières à l’axe central.
- Au nord, Varko attend dans la clairière lunaire. Recommandation de 52 de puissance, 208 PV, dégâts de 14, anticipation de 0,72 s, poursuite limitée à 8 m. Le reçu `encounter/sylva-varko` ouvre le portail. La butée visible reste au bout du pont. La récompense de victoire est de 82 pièces, via le service d’économie existant.
- Le seuil de 40 se situe entre celui de Khepra (36) et la puissance de l’équipe de recette de trois compagnons (44). Les valeurs sont des réglages de départ. La durée humaine de 25 à 40 minutes et la difficulté après une campagne complète restent à établir.

## Manifeste

| Source ou fichier | Emploi |
| --- | --- |
| `art-source/environments/forest` | Six PNG identiques par SHA-256 aux six fichiers fournis. Une seule planche RGBA distincte. Les références de composition et de sentier restent hors des assets du jeu. |
| `Art/Forest/meadow`, `understory`, `trail` | Trois sols importés avec une limite de 1 024 px. Mélange en coordonnées monde, répétition miroir, lisière et ombrage guidés par les volumes. |
| `decorations.png` | 19 régions UV pour plantes, champignons, mousses, racines, os et empreintes. Regroupement en 16 maillages de sol. Le cœur de la souche fournit aussi les cernes du bois coupé. |
| `woodland-volume.png` | Atlas peint pour écorce, branches de sapin, feuillage de chêne et roche moussue. Trois sapins, deux chênes, trois affleurements, souche et bois tombé, créés par anneaux de géométrie dans Unity. |
| `woodland-kit.png` | Atlas peint pour bois, ardoises, soubassements et toile. Chalet, camp, clôtures et panneaux construits en volumes. Aucun appel Meshy. |
| `Wayfinder.prefab` | Douze panneaux de bois. L’axe de chaque flèche suit un segment de sentier et les six pictogrammes conservent leur orientation. |
| Production existante | Six emplacements Werewolf, rig et animations humanoïdes, couronne de boss, coffre et reliquaire, pont royal, porte, effets de Murka, parallaxe et occultation. Varko réutilise le garou agrandi. Aucun nouveau rig quadrupède. |

## Architecture et budget

`ForestAuthoring` définit le relief, les chemins et les récompenses. `ForestDecor`, `ForestComposition`, `ForestPineArt`, `ForestLandmarks` et `ForestSigns` génèrent les volumes et les matériaux. La scène utilise le chargement additif de `CemeteryTerritoryStreaming`, les mêmes surfaces de navigation que les autres zones et la mise en veille des ennemis éloignés à 29 m. La forêt garde un seul niveau logique. Les maillages de végétation basse sont séparés pour le rejet hors champ. Les troncs ont des capsules et la roche des boîtes simples. Le filtrage de proximité de l’occultation réutilise les limites des décors fixes. Les lumières de guidage utilisent des matériaux et la teinte du terrain.

`CemeteryRoyalCrossing`, `CemeteryTapMovement` et `CemeteryMausoleum` gèrent la sortie et la recommandation sans nouveau gestionnaire. `LaboratoryController` rattache les rencontres et le reliquaire au chargement. Les six sources de pièces sont `sector5/dig-1` à `sector5/dig-6`. Leur découverte est exclue du calcul de progression du premier monde. Les fouilles, reçus de victoire, coffres et découvertes utilisent les données existantes. Aucune réinitialisation de partie.

## Mesure

`ForestValidation` reconstruit un NavMesh unique à partir des colliders physiques des deux scènes, avec le rayon du CharacterController augmenté de sa marge et de 0,06 m, une marche nulle et un voxel de 0,10 m. Pour chaque triangle du maillage de navigation, la projection XZ est comptée une fois si son centre est sur le sol du territoire et relié au départ par un chemin complet. Les ponts, obstacles et îlots détachés sont exclus. L’affectation des triangles au raccord par leur centre et la voxelisation rendent la mesure approximative. La version de départ donnait 1 898,76 m² et 8 730,80 m² (4,598×). Le premier tracé avant reprise des volumes donnait 4,115×.

Après ajout des rochers en Égypte, Khepra compte **1 841,43 m² accessibles** et Sylva **7 578,31 m²**, soit **4,115×** pour 8 617,1 m² de plateau brut. Le chemin principal mesuré par les points de passage du NavMesh atteint 118,1 m jusqu’à l’avant-porte. Les deux itinéraires latéraux font 108,4 et 104,1 m, les quatre traverses 36,9 / 28,4 / 25,4 / 34,3 m et la branche de la cache 11,6 m. Le trajet direct du boss à la lisière fait 88,2 m, soit environ 29 s à vitesse constante de 3 m/s, hors formations et combats. Ce calcul ne mesure pas une session de jeu.

## Reprise du clone eb203023

Le commit contenait le générateur revu et une scène plus ancienne. Le chalet, les sapins, les panneaux et la position de Varko ne correspondaient pas au rapport. Les deux atlas de volumes et de menuiserie manquaient. Les nouvelles peintures reprennent les quatre cadrans UV de chaque modèle. Les six sources de sol et de composition viennent du répertoire versionné. Le lecteur E et le dossier temporaire d’origine étaient absents de cette machine.

Le générateur vérifie les six textures avant de remplacer la forêt. Le validateur contrôle les maillages, les matériaux, les liaisons des atlas et les douze panneaux après réouverture de la scène. Pour chaque panneau, il retrouve le poteau par sa position, contrôle le pictogramme et compare l’axe de la flèche au départ du sentier avec une tolérance de 1°. Les huit itinéraires sont testés par le NavMesh. Une observation sans carte par un nouveau joueur reste nécessaire.

### Résultats de la reprise sur C

Unity 6000.5.3f1 sous Windows, cible éditeur Windows, rendu activé. La reconstruction a produit un plateau de 8 617,1 m². Avant la reprise des bordures de Khepra, le calcul du NavMesh donnait 1 898,81 et 7 578,31 m², ratio 3,991. Les seuils de navigation, 12 panneaux, 8 parcours, 6 fouilles, 10 rencontres et deux états de chaque porte passent le contrôle. Le GUID de la scène, initialement nul dans les paramètres de build, est maintenant vérifié. Les 64 ressources du dossier Forest sont reliées à la scène, directement ou via ses dépendances. Les 29 anciennes ressources sans référence ont été retirées. Les pierres de la tanière et de la lune ont une face biseautée, le camp un foyer de pierres et de bûches. Le sapin devant le panneau du chalet a été décalé.

La [vidéo de Play Mode](../Temp-agent/Sylva/Sylva.mp4) contient 785 images en 540 × 960 à 24 images/s, sans son. La fréquence est imposée pour l’enregistrement. La copie de Main utilise un portefeuille isolé et désactive la persistance des fouilles. Les reçus du roi et du pharaon et trois compagnons VioletSkeletonWarrior de puissance 15 ont été préparés en mémoire. La reprise atteint (0, 0,02, 189,64). L’éclaireur est vaincu et la première fouille révèle une tête de garou avec le sourire étoilé. Après la bifurcation, deux coupes repositionnent le groupe sur la traverse ouest puis à l’approche de Varko. Les déplacements filmés utilisent le moteur du jeu. Le premier essai s’est arrêté sur la pause de perte de focus. La prise réussie simule le focus dans la copie de test. L’exception d’indexation UnityEditor.Search observée précédemment se reproduit en entrant en lecture.

Les [onze vues de contrôle](../Temp-agent/Sylva/) sont des rendus de scènes en éditeur. Les images take-* proviennent du jeu en lecture. Ces médias sont locaux et exclus de Git. Les tests de portefeuille, de reprise sur disque, de victoire finale et de compilation Android décrits ci-dessous appartiennent à la session précédente. Ils n’ont pas été rejoués dans cette reprise. Aucun engagement sur les performances mobiles.

## Recette antérieure consignée dans eb203023

Windows 11, Unity 6000.5.3f1 en batch avec rendu. Scène de départ Main. Les essais Play Mode ont utilisé une copie de travail, des sauvegardes de recette et des emplacements d’économie isolés. Les parcours utilisent le déplacement du jeu sur les ponts. Entre les différents tests, le banc repositionne le groupe et la caméra. Le montage vidéo assemble des séquences discontinues.

| Contrôle | Constat |
| --- | --- |
| Éditeur | Les deux verrouillages, trois appuis à la jonction, les huit tracés, les six fouilles, dix rencontres, huit points de parcours et douze panneaux passent la recette. Les contrôles de panneau vérifient le maillage du pictogramme et l’absence de symétrie négative. |
| Accès | Partie neuve verrouillée. Avant Setek, parcours de Murka à Khepra puis refus d’accès par la carte et le chargement. Après Setek, reprise du reçu du pharaon, du tombeau et du coffre de Khepra. |
| Traversée | Aller, retour, aller avec 1, 3 et 6 compagnons. Vérification du territoire courant et de la taille de l’équipe. Six est le plus grand groupe testé, sans plafond explicite établi. |
| Découverte | Éclaireur vaincu, tête Werewolf déterrée puis ramassée après reprise, dépôt au laboratoire et placement sur la table. Les six maillages du rig hybride tête de garou et corps squelette sont présents. |
| Récompenses | Groupe faible refusé au reliquaire, ouverture avec trois compagnons rétablis et avec six. Deux gardiens vaincus, coffre de 115 pièces payé une seule fois. Retraite de l’arène, retour, défaite de Varko et pont praticable après ouverture. |
| Reprise | Restauration de Sylva, du reliquaire, du boss, du coffre et du portail. Rejet de la seconde attribution pour le coffre et le boss. Deux déchargements et rechargements supplémentaires avec une seule forêt, un seul joueur et un effectif inchangé. |
| Android | Compilation des scripts joueur réussie en configuration standard et avec BROTOTO_ENABLE_EVERMAKER dans la copie ciblant Android. Aucun APK produit. |
| Console | Pas d’erreur C# finale de Sylva. Une exception de l’indexeur UnityEditor.Search.SearchInit.IndexationOnStartup se produit lors du passage en lecture dans la copie de recette. Elle est distincte des contrôles du jeu. Avertissements de dépréciation de packages et d’outils éditeur. |
| Sources | Vérification des six SHA-256, du canal alpha de la planche, répétitions 2×2 et 4×4 et inspection de captures portrait. Les motifs de sol restent issus des originaux. |

Les premiers essais ont exposé un ratio de départ trop élevé, un test de trajet qui demandait de traverser le portail encore fermé, une transition de test contournant la zone de préchargement du marécage et un portefeuille de recette initialisé trop tard. Le test de reprise a été refait en chargeant les deux fichiers avant l’initialisation. Une équipe déjà presque vaincue en Égypte a échoué au seuil de 40 après le premier affrontement. Les essais réussis du reliquaire et du boss utilisaient les mêmes compositions rétablies.

## Profilage antérieur et limites

Sur la passe de jeu à trois compagnons, 0,11 s entre le placement en approche et la disponibilité de la surface. La mémoire allouée signalée par Unity est passée de 735 à 751 Mio au maximum échantillonné pendant cette transition. Cette durée exclut la fin de la reconstruction du NavMesh. Pendant la recette de reprise, 755 puis 757 Mio aux deux demandes de déchargement, 761 Mio aux deux rechargements. Ces observations ponctuelles ne permettent pas d’exclure une fuite lente.

Moyennes arrondies de 15 échantillons par emplacement, pendant la même session en éditeur avec six compagnons. Les appels et triangles proviennent de UnityStats et la mémoire de Profiler.GetTotalAllocatedMemoryLong. Les valeurs incluent la session de l’éditeur. Les dernières corrections de position et de teinte des médaillons sont postérieures à ces mesures.

| Vue | Appels de rendu | Triangles | Mémoire allouée (Mio) |
| --- | ---: | ---: | ---: |
| Khepra, oasis | 259 | 228 445 | 739 |
| Sylva, clairière | 268 | 224 383 | 762 |
| Sylva, bosquet | 217 | 225 324 | 763 |
| Sylva, combat de Varko | 243 | 219 330 | 764 |

Le surcoût maximal mesuré en appels est de 9 en clairière. Avec ces données et la mise en veille existante, la première version conserve une scène additive et des colliders fixes pour une navigation continue. La décision de segmenter davantage dépendra du temps CPU/GPU et de la mémoire sur appareil.

**Vérifications restantes**. Aucun appareil connecté. FPS, temps CPU/GPU, allocations GC par image, surdessin, taille installée et stabilité sur une session longue restent à mesurer. La navigation sans carte par un nouveau joueur, la lisibilité sur écran physique, l’intégralité des combinaisons hybrides, la campagne continue depuis une partie neuve, la boutique et l’équilibrage ne sont pas validés. Les contrôles automatisés ne remplacent pas ces essais.

[Vue globale](../Temp-agent/Sylva/00-overview.jpg) · [Captures](../Temp-agent/Sylva/) · [Séquences de jeu](../Temp-agent/Sylva/Sylva.mp4)
