# Khepra · Nécropole antique

[Brief](ZONE_04_BRIEF.md) · [Vue globale](../Temp-agent/Khepra/overview.png) · [Entrée](../Temp-agent/Khepra/entry.png) · [Fouilles](../Temp-agent/Khepra/excavations.png) · [Obélisque](../Temp-agent/Khepra/avenue.png) · [Oasis](../Temp-agent/Khepra/pool.png) · [Tombeau](../Temp-agent/Khepra/tomb.png) · [Couvercle au sol](../Temp-agent/Khepra/vault.png) · [Coffre](../Temp-agent/Khepra/tribute.png) · [Setek](../Temp-agent/Khepra/fight.png) · [Temple](../Temp-agent/Khepra/temple.png) · [Sortie](../Temp-agent/Khepra/bridge.png)

Les captures sont locales dans Temp-agent. La vue globale est orthographique. Les autres utilisent la caméra de jeu en portrait. Sur certaines captures de combat, le bandeau de présentation du butin précédent est encore en cours de disparition.

## Accès et production

Démarrer dans Main. La défaite du Roi squelette ouvre Murka. Pour les nouvelles parties, vaincre Frankenstein avant de découvrir la ruine. La découverte de la porte en ruine existante déclenche maintenant l’ouverture du passage nord. Le groupe rejoint Khepra par le pont, puis peut revenir à son entrée par la carte. La victoire contre Setek ouvre le passage vers Sylva.

- Le territoire conserve l’identifiant ancient-necropolis. La scène additive Zone04_AncientNecropolis est inscrite dans EditorBuildSettings. Les options de la carte sont ajoutées en fin d’énumération. Le schéma 7 accepte l’absence du champ inNecropolis.
- Main reçoit les six fouilles sector4 et la tête équipée de Setek dans le catalogue. Le raccord de Murka modifie la rive nord, les collisions et la fermeture du passage. La scène d’Ossia reste inchangée. Les portails reprennent le prefab de pont, la serrure, les chaînes et les battants du Roi.
- Les menus Tools / Monster Digger / Install Murka swamp et Install Khepra necropolis reconstruisent respectivement la rive de départ et la destination. NecropolisAuthoring et NecropolisDecor utilisent les fonctions de SwampAuthoring et des générateurs d’Ossia. En cas de reconstruction complète, faire Murka en premier. Sauvegarder les travaux avant tout lancement.
- CemeteryTerritoryStreaming, CemeteryTapMovement, CemeteryRoyalCrossing, CemeteryMausoleum et CemeteryOcclusion gèrent le passage, la navigation et la caméra. Necropolis porte les rencontres et le tombeau. LaboratoryController et ArmyCombat activent le contenu avec la scène. GravediggerExploration, ArmySector, SwampWater, ExplorationEffects, CemeteryVoidParallax et WorldMap réutilisent les systèmes du projet.
- L’agrandissement porte le terrain de 1 908 à 2 288 m² (+19,9 %), pour 5 661 triangles de surface. Les branches desservent le tombeau à l’ouest et le coffre à l’est. L’oasis ramène à la porte sud. Les UV du sable restent carrés, avec une répétition de 3,4 m.

Les bordures regroupent 151 éléments supplémentaires en grès, dont des rochers et des pans de murs. Les 30 jarres partagent quatre maillages à dix côtés et le matériau Glazed stone. Les fragments restent au sol. Le NavMesh accessible mesure 1 841,43 m² après cet habillage.

## Manifeste

Les [sources](../art-source/environments/egypt/) et le brief ont été comparés par SHA-256 avant rangement. Les six références et trois prototypes restent hors build. Les [ressources Unity](../Assets/MonsterDigger/Art/Egypt/) comprennent les éléments suivants.

| Ressource | Utilisation |
| --- | --- |
| 01, 02, 03 et DesertGround | Sable, sol compact et terre de fouille, mélange par sommet. Les six textures ont des bords opposés identiques. [Aperçu 2 × 2](../Temp-agent/Khepra/tiles.png). |
| 04, 05, 06 | Prototypes écartés. Le dallage est un maillage de grès ébréché. |
| Details | 25 découpes alpha sur cellules de 204 px, marge minimale de 9 px. Décors bas et fragments regroupés en six maillages. |
| Temple surfaces | Atlas peint créé avec ImageGen, import 1K, 12 matières. UV des volumes, sans contours dans la texture. |
| Lotus column, Broken column, Jackal sentinel, Date palm, Sun needle, Pylon | Six prefabs modulaires Unity remplaçables. Pas de modèle égyptien dédié dans le pack. Aucun crédit Meshy consommé. Temple composé sans toit. |
| Ressources existantes | Rochers et murets avec matériau grès, SkullBrazier et variante ambre du shader, pont gothique, tombeau creux et couvercle, coffre gardé, six pièces Mummy, couronne, effets de poussière et eau de Murka. |

## Progression

Huit rencontres, dont une émergence à l’arrivée. Les six fouilles couvrent les six emplacements de momie. Les deux premières sont garanties, les quatre autres ont une alternative rare du même emplacement à 18 % avant bonus. Le tombeau demande 36 de puissance (trois momies de 12, entre les seuils précédents de 24 et 40). Il donne le bras droit rare du guerrier violet. Deux gardes protègent 105 pièces. Setek a 185 PV, 13 de dégâts, une anticipation supplémentaire de 0,68 s, une cour délimitée et une recommandation de 48. Il donne 72 pièces et une tête épique avec couronne, puissance 4 et santé 9. L’ouverture suit l’écriture du reçu encounter/khepra-setek. Aucun changement de monnaie ni d’équilibrage des autres mondes.

## Recette du 15 décembre 2026

Unity 6000.5.3f1, copie isolée, départ depuis Main. Les déplacements de contrôle entre secteurs emploient des repositionnements. Les traversées utilisent les trajets réels du moteur. Les sauvegardes de contrôle ne touchent pas aux parties de l’utilisateur.

| Tests du brief | Résultat et limites |
| --- | --- |
| 1–3 | Compilation éditeur et scripts Android standard et EverMaker réussie. Exception UnityEditor.Search.SearchInit à l’indexation déjà présente avant travaux. Aucun nouvel échec de script ou shader dans les passes finales. Partie neuve verrouillée. Reprise d’une partie de trois créatures. Pas de comparaison exhaustive de chaque achat. |
| 4–9 | Trajets aller, retour, aller avec 1, 3 et 6 compagnons. Aucun plafond actif identifié, Command est réservé. 168 points de support sur le raccord sud. Chemins NavMesh complets vers huit rencontres et six fouilles. Vérification du territoire courant sur la carte et du voyage retour. Tous les bords, butins mobiles et marqueurs tactiles restent à tester manuellement. |
| 10–13 | Première victoire et fouille, ramassage après relance, dépôt au laboratoire et tête Mummy sur un hybride Skeleton à six maillages. La tête ajoute 1 puissance, 1 vitesse et 3 PV. Revue des expressions et de toutes les poses en mouvement à compléter. |
| 14–19 | Refus du tombeau avec un compagnon, ouverture à trois, restauration du couvercle au sol. Coffre gardé crédité une fois, second crédit refusé après relance. Sortie inaccessible avant victoire. Retrait de la zone du boss par repositionnement, retour, victoire, chemin vers le pont, déchargement, voyage et relance avec portail ouvert et reçus conservés. Pas de test d’interruption à chaque image ni de nouvelle mesure de la cavité. |
| 20–21 | [Fondu constaté](../Temp-agent/Khepra/fade.png) derrière un obélisque. Les compagnons sont échantillonnés. Vérification visuelle de la projection et des décors. Toutes les configurations d’occultation ne sont pas couvertes. |
| 22 | Médianes sur 15 relevés UnityStats avec trois compagnons. Murka avant et après, 200 appels et 144 941 triangles. Oasis de Khepra, 173 appels et 151 545 triangles. Scènes et API graphiques différentes, comparaison indicative. Découverte, ouverture et chargement en 2,42 s. Mémoire allouée éditeur de 715 à 726 Mio au maximum échantillonné pendant cette transition. Bundle de cinq matériaux Android, 2 507 385 octets. Taille installée et FPS sur appareil non mesurés. |
| 23 | Contrôles par étapes avec sauvegarde de trois compagnons de puissance totale 44. Pas de partie humaine chronométrée. L’objectif de 15 à 25 minutes pour Khepra reste à tester. |

Le contrôle de Murka repasse après intégration avec traversée royale, eau, effets du groupe, fouille, déchargement, rechargement et voyage depuis Luma. Les journaux, captures et sauvegardes de test restent dans Temp-agent/Khepra.
