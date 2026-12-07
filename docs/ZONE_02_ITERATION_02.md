# Cimetière abandonné · itération 02

[Cahier des charges](ZONE_02_ITERATION_02_BRIEF.md) · [Fondations et première recette](ZONE_02_BLOCKOUT.md)

La capture locale `MonsterDigger_Main_2026-12-04_09-11-35-938_eadae7.mp4`
a servi de référence. Les images à 6, 35 et 50 s montrent le raccord du pont,
la principale perte de l’armée pendant le combat et la sortie sans or.
Le plateau mesure 1 982,5 unités², soit 2,33 fois la zone sûre.
Le mausolée utilise une échelle uniforme de 12,32. Le décor mesure environ
9,85 unités de large, 5,54 de haut et 11,87 de profondeur. Le passage
sous l’arche donne directement sur le sol du plateau. Les marches,
le socle arrière et les fragments dans la salle ont été retirés dans Blender.
Les collisions se trouvent le long des murs et l’arène du Roi fait
7,60 unités de large.

## Parcours et scènes

| Secteur | Repère et rôle |
| --- | --- |
| Entrée | Culée en pierre, arbre tortueux et premier adversaire inerte |
| Cimetière inférieur | Tombes groupées, terre et premier ennemi enterré |
| Place funéraire | Statue éclairée par deux braseros, carrefour entre les branches |
| Cimetière des guerriers | Enclos brisé, arme abandonnée et adversaire équipé |
| Crypte | Sarcophage à 24 de puissance et tombeau massif à 40 avec deux pièces |
| Trésorerie | Coffre à 24 pièces d’or avec deux gardiens avant le boss |
| Mausolée royal | Arène ouverte, Roi, coffre royal et passage vers le marais |

`Main` conserve le joueur, le laboratoire, le portefeuille, la carte et l’armée.
`Zone02_AbandonedCemetery` contient le sol, le décor et les coffres. Le pont
conserve ses garde-corps et son sol navigable. Le [correctif du sol](CEMETERY_GROUND_HOTFIX.md)
a repris les jointures. Les falaises conservent le contour du plateau et ses
limites physiques. Le vide utilise trois profondeurs et des coefficients de
parallaxe de 0,10, 0,25 et 0,45.

Le préchargement commence à 13 unités de la rive et le déchargement au-delà
de 23 unités, quand les compagnons ont quitté le pont. La carte et la
sauvegarde utilisent la rive de la scène chargée. La sauvegarde de schéma 6
retient le territoire. Le retour après redémarrage rejoint le point d’arrivée
de la zone 02 après chargement du sol. Les anciens formats sont acceptés.

## Combat et progression

| Rencontre | PV | Dégâts | Intervalle de frappe |
| --- | ---: | ---: | ---: |
| Squelette d’entrée | 16 | 3 | 1,52 s |
| Squelette des fosses | 22 | 4 | 1,58 s |
| Garde commun | 24 | 4 | 1,48 s |
| Guerrier équipé | 44 | 7 | 1,46 s |
| Tireur garde du coffre | 29 | 4 | 1,68 s |
| Roi des squelettes | 120 | 12 | 1,95 s |

Le squelette de base complet totalise 12 de puissance et 31 PV. Ses dégâts
effectifs contre un ennemi sans bouclier sont d’environ 9 par frappe. Deux coups
suffisent donc pour la rencontre d’entrée. La recommandation de 36 au mausolée
correspond à trois squelettes de référence. Ces valeurs servent de point de
départ pour une partie découverte.

- L’entrée attribue un crâne commun et 8 pièces d’or. La victoire et le
  reçu d’or sont rapprochés au chargement, y compris pour les anciennes
  sauvegardes qui avaient déjà vaincu l’ennemi.
- Le Roi n’engage qu’à l’intérieur de l’arène. Sa frappe a une anticipation
  supplémentaire de 0,47 s et un signal violet. La retraite le ramène à sa
  position initiale.
- Le coffre royal accorde 38 pièces et un crâne couronné épique équipé via le
  rig et la couronne existants. La carte et le portail indiquent le
  déblocage du marais après la victoire. La barrière physique reste en
  place en l’absence de terrain de destination.
- Le tombeau massif réutilise la même mécanique que le premier. Ses deux
  récompenses ont des identifiants distincts et les pièces déjà attribuées
  sont conservées si l’ouverture est interrompue.
- Le passage à 60 de puissance reste un objectif P2.

## Production 3D

Les [références d’origine](../art-source/environments/gothic-world/iteration-02)
proviennent du dépôt temporaire. Chaque export dispose de son manifeste
dans `art-exports/meshy/zone02-*`. Le lot a utilisé 50 crédits.

| Modèle | Triangles source contrôlés | Intégration |
| --- | ---: | --- |
| [Mausolée royal ouvert](../art-exports/meshy/zone02-royal-open-mausoleum/manifest.json) | 4 616 → 3 179 | Albédo 1K, escalier et débris retirés, sol du plateau et colliders latéraux séparés |
| [Statue du guerrier](../art-exports/meshy/zone02-skeletal-warrior-statue/manifest.json) | 2 734 | Albédo 1K et collider de socle |
| [Brasero gothique](../art-exports/meshy/zone02-skull-brazier/manifest.json) | 1 607 | Albédo 1K, cuve vide, point VFX et lueur simulée |
| [Arbre tortueux](../art-exports/meshy/zone02-twisted-dead-tree/manifest.json) | 2 534 | Maillage Meshy, matériau bois uni et collider de tronc |

Les quatre prefabs sont dans `Assets/MonsterDigger/Art/Cemetery/Zone02`.
Les trois modèles texturés ont un seul albédo. Les flammes des braseros utilisent un émetteur URP et la brume violette
existante. Le prefab JMO testé affichait du magenta avec le pipeline actuel. Les contours
Unity utilisent QuickOutline à 1,5. Les valeurs d’équilibrage sont sérialisées
sur `ArmySector` dans Main et sur les prefabs de coffres du cimetière.

## Recette et mesures

L’APK de l’itération précédente mesure 95,69 Mo. Les mesures CPU/GPU, la
mémoire en traversée, le build comparatif et la cible 60 FPS demandent
une recette Android. La durée de 15 à 20 minutes reste une hypothèse.

La recette Play Mode a utilisé `Main`, la scène additive réelle et des
sauvegardes isolées.

- Une sauvegarde de schéma 4 a restauré le portail nord. Les 8 pièces dues
  pour la première victoire ont été créditées avec leur reçu.
- Le passage du pont a déclenché le changement de territoire. Le NavMesh
  Unity a trouvé un trajet complet de la rive au sol intérieur de l’arène.
- Le Roi est resté hors combat avant son périmètre, s’est activé dans
  l’arène et a décroché au retour vers l’allée.
- Un coup final simulé a vérifié la transaction du coffre royal, le crâne
  couronné et le rejet d’un second reçu. La carte a signalé le déblocage
  et la barrière physique a continué de bloquer la destination absente.
- Trois créatures équipées (44 de puissance totale) ont vaincu le Roi
  en combat automatique. La prise avec le mausolée rehaussé est dans
  `Recordings/Zone02-Iteration02`.
- Au redémarrage suivant, le joueur a rejoint le point d’arrivée après
  chargement. Le crâne persistait et le Roi vaincu n’a pas réapparu.

- Trois créatures équipées ont ouvert le tombeau massif à 40 de puissance.
  Les deux pièces anatomiques ont été créées. Le rayon de poussée de 2,05
  unités et le maintien de la destination individuelle contournent le socle
  et le joueur pendant le placement.

La boucle complète sur sauvegarde vierge, le sac plein, la reprise de la
crypte après redémarrage, les armées de cinq et la capacité maximale restent
à valider. Les captures avant/après et la vidéo du combat royal avec son
sont disponibles localement dans `Recordings/Zone02-Iteration02`.
