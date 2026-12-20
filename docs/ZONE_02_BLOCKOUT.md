# Cimetière abandonné · blockout

Le [cahier des charges](ZONE_02_BRIEF.md) fixe le périmètre et l’ordre des
phases. Dans l’enregistrement du 3 décembre, la carte montre deux îlots reliés
à 00:37. À 00:45, le fossoyeur et son escorte avancent sur la grande surface de
terre et d’herbe du cimetière existant. Le blockout raccorde le portail nord à
un second plateau séparé par le vide.

## Plan implanté

Les surfaces sont mesurées sur les contours de sol, avant retrait de la surface
occupée par le décor. La zone sûre mesure **850,8 unités²** et le cimetière
abandonné **1 982,5 unités²**, soit **2,33 fois** la zone sûre.
Le passage praticable fait **4,4 unités** de large. Il couvre **6,1 unités**
entre le portail et la rive, soit **4,1 s calculées** à la vitesse de marche
de 1,5 unité/s. Les durées tactiles restent à mesurer.

| Repère | Position X / Z | État |
| --- | --- | --- |
| Portail nord et passerelle | 0 / 16,9 à 23 | Portail existant, passerelle texturée au-dessus du vide |
| Entrée et enseigne | −2,6 / 24,7 | Pilier existant, enseigne dynamique et emblème |
| Premier squelette et arbre | −2,2 / 27,1 | Squelette inerte à l’arrivée, arbre réutilisé |
| Fosses | −10,2 / 36,3 | Fouilles et squelette qui émerge de terre |
| Coffre gardé | 13,2 / 40,1 | Deux gardes, récompense unique de 24 pièces d’or |
| Carrefour | 0 / 42 | Connexion entre le chemin principal et les branches |
| Fouilles rares | −10,8 / 52,9 | Fouilles équipées et guerrier de la branche ouest |
| Tombeau collectif | 10,7 / 53,8 | Sarcophage existant, seuil de puissance 24 et récompense persistante |
| Esplanade | 0 / 61,2 | Roi des squelettes et accès de retraite |
| Mausolée | −4,5 / 65,2 | Chapelle texturée, halo violet et découverte caméra |
| Sortie vers le marais | 1 / 70,7 | Grille, cadenas crâne et amorce de passerelle |

Le chemin central relie le pont à la sortie. Les deux branches se reconnectent
au sud du parvis, avec une traversée au carrefour. L’emplacement des autres
rencontres et les identifiants des fouilles restent ceux de la boucle existante.

## Scènes et chargement

**Main** conserve le joueur, le laboratoire, le HUD, la caméra, l’armée, le
système de combat, les découvertes et la sauvegarde Brototo. Le terrain peint
de départ est repris dans une copie percée autour du plateau. Les groupes
visuels des anciens secteurs extérieurs sont désactivés dans Main. La
passerelle et ses colliders appartiennent à Main.
Le décor de la passerelle utilise le même facteur de 11,47808 sur les trois
axes. L’amorce du marais reprend son propre facteur de 5,17808. Le menu
**Tools → Monster Digger → Match footbridge proportions** applique le facteur
Z de chaque instance à ses deux autres axes, autour du centre du tablier.
La navigation repose sur le maillage de marche séparé.
Le portail nord est la seule sortie de la zone sûre. Les anciennes
ouvertures à l’est, à l’ouest et au sud sont fermées par un muret surmonté
d’une grille fixe. Leurs colliders ont été conservés comme limites permanentes.

Conserver **Terrain Holes** activé dans [Mobile_RPAsset](../Assets/Settings/Mobile_RPAsset.asset).
Dans Main, `CloneSafeTerrain` découpe le terrain de la zone sûre avec
`TerrainData.SetHoles`. Sans cette option, URP retire à la compilation les
variantes de Terrain Lit qui appliquent le masque. Le sol déborde alors sous
le pont et sur les plateaux chargés en additif. Sur Android, vérifier le vide
des deux côtés du tablier et la texture du chemin après chaque arrivée.

[Zone02_AbandonedCemetery](../Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity)
contient le plateau, les chemins et le décor provisoire. **Cemetery Territory
Streaming** précharge cette scène à 13 unités de la rive si le portail nord
est ouvert. Le cheminement est fermé juste avant la rive jusqu’à la présence
du collider de sol du territoire. La scène est libérable à plus de 23 unités
de la rive lorsque le joueur et les compagnons ont quitté le secteur
du pont. Le voyage rapide demande lui aussi la présence du sol avant de
déplacer le joueur. Les transferts métier restent dans Main pendant cette phase.

La navigation au tap utilise les maillages praticables des plateaux et du
pont, ainsi que les collisions du secteur chargé. La préparation asynchrone
du NavMesh se renouvelle lorsque les grilles ou la résidence du territoire
changent, à la prochaine demande de trajet.

## Habillage

Le plateau utilise la terre sombre existante et les allées reprennent les
dalles moussues du cimetière, avec des bords fondus dans la terre.
L’entrée, les deux branches et le parvis sont
ponctués de tombes, arbres morts, rochers, grille et murets réutilisés.
Huit lampadaires utilisent le matériau émissif existant et un seul maillage
de halos. Les nouveaux accessoires sont visuels et implantés sur les bords
des parcours. Le décor du cimetière reste dans la scène additive. Le fond bleu-violet et les deux couches de nuages parallaxes suivent la caméra depuis Main.

## Ressources et intégration

| Ressource | Provenance et intégration |
| --- | --- |
| Passerelle et ancrage | Meshy, découpe et redressement du tablier dans Blender. 2 030 et 3 544 triangles. Collisions de navigation conservées. |
| Mausolée | ImageGen, Meshy et Blender. 3 357 triangles et matériau dédié. Halo violet réutilisant l’éclairage Brototo. |
| Guerrier et brigand | Trois vues indépendantes par personnage. Meshy, Blender et Auto-Rig Pro. Douze pièces sur un Humanoid commun. |
| Épée, pistolet fantasy et dague | Meshy et Blender. 1 070, 1 163 et 936 triangles. Pivots ramenés aux poignées. Accessoires rigides liés aux mains. |
| Bouclier, casque et coffre | Prefabs existants. Le couvercle du coffre a son pivot dédié. |
| Bords, voies, mobilier, brume | Géométrie Unity, dalles et terre existantes, tombes, arbres, rochers, murets et grilles réutilisés. Deux couches de parallaxe à partir de la brume de la carte. |
| Roi, sarcophage, portail et verrou | Réutilisés du projet. Les identifiants de sauvegarde existants sont conservés. |

Les cinq nouvelles textures d’environnement et d’accessoires sont importées
en 1 024 px avec la couleur de base. Les sources conservent les PNG 2 048 px.
Les références de falaise et de clôture brisée sont archivées. Les falaises
et les limites visibles actuelles utilisent les modules et maillages existants.
La génération du mausolée et des trois accessoires a consommé 60 crédits Meshy.

## Gameplay et paramètres

- Le premier squelette a 16 PV. Les variantes utilisent une présentation
  couchée, enterrée, éparse ou déjà debout avec un délai d’éveil. La poursuite
  prend fin à la rive du pont.
- Les fouilles supplémentaires donnent accès à des membres peu communs et rares.
  Les quatre nouvelles fouilles proposent chacune deux récompenses pondérées.
  Les chances de l’alternative sont 45 %, 40 %, 65 % et 50 % selon le site.
  Le résultat est enregistré avec l’identité de la fouille dès qu’elle est déterrée.
- Le coffre exige deux gardes vaincus. Le reçu stable
  `zone02/guarded-chest` et les 24 pièces d’or sont enregistrés ensemble dans
  la sauvegarde Brototo de l’économie. Le rechargement du territoire restaure
  la pose ouverte du coffre.
- Le bras bouclier réduit les dégâts reçus de 24 %. Le bras du tireur a une
  portée de 3,8 unités. Le choix du coup dépend de la distance, avec une seule
  résolution de dégâts par attaque.
- La caméra du mausolée se décale pendant 2,45 s à la première découverte.
  Le déplacement du joueur ou une interaction prioritaire peut interrompre
  la séquence. La grille du marais reste physiquement fermée et son message
  se met à jour lorsque la victoire du Roi est enregistrée.
- Le Roi est configuré à 168 PV et 19 dégâts. Le coffre, le tombeau et le Roi
  alimentent la complétion de la carte via les reçus de sauvegarde.

## Vérifications et suites

- **Éditeur**. Le calcul NavMesh entre les rives donne un chemin complet avec
  le pont ouvert et un chemin partiel avec le portail ou la barrière fermés.
  L’import des pièces a contrôlé 48 jeux de bind poses et poids, un Avatar
  Humanoid partagé et 312 échantillons de déformation animée.
- **Play Mode avec sauvegarde isolée de schéma 4**. Portail et deux compagnons
  restaurés. Demi-tour, traversée, retour, sauvegarde et déchargement additif
  réussis. Coffre gardé testé en injectant les défaites par leur interface métier.
  Les 24 pièces sont créditées une fois. Le rechargement restaure le coffre
  ouvert sans réattribuer sa récompense. La découverte du mausolée a
  enregistré son repère une seule fois. Un compagnon restauré a vaincu
  le squelette d’entrée en combat automatique depuis l’allée.
- **À valider**. Recette tactile sur téléphone, sauvegarde vierge, vrai combat
  avec plusieurs compositions, récompenses avec sac plein, persistance du
  Roi et du tombeau après redémarrage, résistance aux interruptions et voyage
  rapide en combat. Ajuster les probabilités des fouilles et l’équilibrage sur les retours de jeu.
- **APK Android de test**. Version 0.1.0, code 1, Unity 6000.5.3f1.
  L’archive vérifiée mesure **95 690 092 octets (95,69 Mo)**. Les deux scènes
  sont présentes dans le rapport. Les données Unity représentent 62,75 Mo
  compressés et les bibliothèques natives 26,12 Mo. Le relevé n’a pas d’APK
  de référence antérieur à comparer.
- Dans le détail non compressé de Unity, la copie du terrain de la zone sûre
  représente 10,7 Mo. Les cinq textures de trous de fouille existantes
  représentent environ 40 Mo ensemble. Les cinq nouvelles textures du pont,
  du mausolée et des accessoires représentent environ 3 Mo ensemble.
- **À mesurer sur appareil**. Temps CPU/GPU, mémoire de traversée, GC, draw calls,
  overdraw et durée tactile. Aucun Android n’était connecté lors de la recette.
- **Captures Gameplay Recorder**. Trois MP4 avec audio, en portrait 1080 × 1920
  à 24 i/s, dans `Recordings/Zone02`. La passerelle est franchie avec deux taps
  injectés dans le système tactile de Unity. Les autres prises montrent le
  mausolée et le premier combat avec un compagnon. Les scénarios partent de
  sauvegardes isolées. La session complète jusqu’au Roi et au retour au
  laboratoire reste à enregistrer.
