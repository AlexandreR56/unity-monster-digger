# Assemblage et réanimation des créatures

## Atelier dans Main

Le cadrage de montage vise le centre des emplacements avec un décalage
horizontal de 0,15 m. La caméra est en retrait de 2,85 m, à 3,34 m au-dessus
du plan, avec un champ vertical de 45°. La zone aimantée utilise les dimensions
en pixels de cette caméra. Au premier montage, la main guide le joueur dans
l’ordre **tête → torse → bras → jambe**. Elle saute les catégories déjà
montées ou sans pièce disponible et privilégie une jambe après le premier
bras. Elle indique l’onglet, la flèche précédente ou suivante si nécessaire,
puis une carte utilisable. Dès que la recette est valide, elle désigne CRAFT.
Le torse et trois autres pièces suffisent.
Le récapitulatif montre uniquement l’icône de puissance et le total des pièces.
La majorité anatomique détermine toujours le pouvoir en combat.
Les cartes indiquent la quantité en noir à partir de deux exemplaires.

Le laboratoire propose jusqu’à deux cartes vidéo indépendantes. Chaque
vidéo récompensée validée par FullscreenAds (`laboratory_parts`) accorde
le membre de la carte choisie. Sans vidéo disponible, la carte
affiche NO AD et reste désactivée. Chaque carte conserve son propre délai
de dix minutes réelles, réglable dans GravediggerExploration. Les anciennes
sauvegardes appliquent le délai commun restant aux deux cartes.

Les offres privilégient deux emplacements distincts manquants puis la famille
dominante. Sans brouillon, le jeu privilégie la famille la plus complète en
réserve. Si une seule pièce manque, une seule offre apparaît. Chaque offre vidéo garantit
une pièce EPIC. Les cartes au liseré doré sont centrées en hauteur.
La pièce est utilisable immédiatement sur la table et rejoint le sac à la
sortie si elle reste libre. Si les pièces libres occupent déjà toutes les places,
la carte annonce **+1 SLOT** et la même vidéo offre une place permanente.
La sauvegarde enregistre ensemble la pièce `reward/`, la capacité et l’échéance UTC.
Les anciennes pièces `lab/` restent disponibles dans la réserve.

Après une création, deux secondes dans le rayon d’entrée après le retour du
contrôle et l’arrivée du compagnon relancent le montage. La première ouverture
du portail est prioritaire. Quitter le rayon ou fermer manuellement le laboratoire
annule ce retour automatique.
En cas d’échec d’écriture, la pièce reste en mémoire pour la prochaine sauvegarde.

## Quatre familles supplémentaires

La Momie, le Golem, le Démon et le Loup-garou à deux yeux utilisent les
maillages Meshy existants. Leurs 24 pièces partagent le rig Humanoid du
laboratoire. Les skins sont stockés dans un FBX séparé pour préserver les
références des pièces Skeleton et Frankenstein déjà installées. La découpe
retient la queue du Loup-garou au torse et garde les épaulières du Golem
avec son corps. Les quatre albédos sont importés en 1K.

Les pièces se trouvent dans 24 fouilles du secteur de départ. La Momie
occupe le sud-ouest, le Golem le sud-est, le Démon l’est et le Loup-garou
l’ouest. Chaque famille possède ses six emplacements. Le laboratoire
présente le stock disponible en tête de catégorie. Les profils de
statistiques d’origine servent de réglage initial, avec le profil lourd
pour le Golem. Les neuf fouilles historiques gardent leurs identifiants.

```sh
python3 tools/rigging/build_creature.py art-exports/meshy/extended-humanoids/rig/rig.json --stage build --unity
```

Le menu **Tools > Monster Digger > Integrate additional creature families**
importe les pièces et leurs miniatures, vérifie les poses de référence sur
le prefab existant et raccorde le catalogue et les sites dans `Main`.
Les nouveaux sites utilisent les deux prefabs de fouille dans
`Assets/MonsterDigger/Art/Cemetery/Polish`.

Pendant la marche de sortie, la réanimation corrige uniquement la rotation
horizontale excessive des pieds après le retargeting de `DwarfWalk`.
La correction entre progressivement et conserve le déroulé vertical du
pied. En mode édition, le pic mesuré sur 48 poses de pieds passe de
82,3° à 12,0°. Le contrôle Unity vérifie 36 palettes de poids et de bind
poses et 312 déformations échantillonnées sur des créatures complètes,
hybrides et incomplètes.

## Phase 1 — Skeleton et Frankenstein

Les références utilisateur de face, profil et dos sont classées sous
`art-source/characters/skeleton/t-pose` et `art-source/characters/frankenstein/t-pose`.
Les deux personnages sont en T-pose. La capuche masque une partie du cou du
squelette. Le gilet et les épaules de Frankenstein rendent les futurs
raccords mixtes particulièrement visibles. La vue de profil sert notamment
à vérifier la profondeur des épaules, du bassin, des mains et des chaussures.

Les tâches Meshy 6 Lite en multivue sont documentées dans
`art-exports/meshy/skeleton` et `art-exports/meshy/frankenstein`. Chaque
génération vise 3 000 triangles et produit un albédo 2K source. L’intégration
vise un atlas 1K et un matériau par famille. La demande précise que les
contours seront rendus dans Unity, avec QuickOutline à 1,5. Les GLB et FBX
sources sont conservés. Le contrôle porte séparément sur la géométrie et
l’albédo. Les deux générations ont consommé 15 crédits chacune. Les GLB
mesurent 3 141 triangles pour Skeleton et 3 102 pour Frankenstein. Les deux
maillages sources ont été validés par l’utilisateur.
[Tarifs Meshy](https://docs.meshy.ai/en/api/pricing)

### Contrat pour l’armature commune

1. Importer une copie de travail de chaque GLB dans Blender. Utiliser Z haut,
   face vers −Y et origine au contact du sol, selon le pipeline existant. Fixer
   dans un fichier de référence unique les repères communs des épaules,
   coudes, poignets, hanches, genoux, chevilles, du cou et du bassin. Choisir
   leurs coordonnées après mesure des deux modèles.
2. Ajuster les maillages à ces articulations en préservant la masse des bras
   de Frankenstein et la finesse du squelette. Ajuster aussi la profondeur.
   Créer l’armature Auto-Rig Pro une fois et lier les deux maillages à cette
   même armature dans sa pose de repos. Réutiliser le lanceur
   `tools/rigging/build_creature.py` et les fonctions d’import et d’export
   existantes. Le profil `modular-humanoid` ajuste une fois le rig de
   référence et partage les os d’export aux deux familles.
3. Découper après le bind. Le torse conserve le bassin. Chaque bras conserve sa
   main et chaque jambe son pied. Conserver UV, normales et poids aux raccords.
   Donner un léger emboîtement aux manchettes et aux raccords du cou et du
   bassin sans fermer les vides intentionnels du squelette.
4. Exporter une armature et un Avatar Humanoid de référence, puis les
   meshes skinnés. Les os sont identifiés par leur chemin relatif à la racine
   commune. L’ordre des os de chaque renderer suit la palette de son mesh.
   Valider les importations au repos avec
   `bone.worldToLocalMatrix * renderer.localToWorldMatrix`, comparée à
   `mesh.bindposes[index]` dans le repère du renderer. Vérifier les indices,
   les matrices finies, les poids normalisés, les sommets non pondérés,
   les transformations racine et les dépendances osseuses de chaque pièce.
5. Dans Unity, rattacher les parties à un seul Avatar et Animator. Vérifier les
   douze pièces dans les deux créatures complètes, deux hybrides avec échanges
   réciproques des bras ou du torse, puis un cas asymétrique. Examiner le cou,
   les épaules, le bassin, les coudes et les genoux en pose neutre, flexion,
   marche et réveil. Les tests visuels doivent inclure un torse Skeleton avec
   un ou deux bras Frankenstein. Mesurer les budgets réels après découpe.

### Reproduction et contrôles réalisés

```sh
python3 tools/rigging/build_creature.py art-exports/meshy/modular-humanoids/rig/rig.json --stage build --unity
```

Le fichier `rig.json` contient les repères mesurés par famille et le repos
commun. Blender 5.1.2 et Auto-Rig Pro 3.79.14 recalent les articulations,
pondèrent les deux familles sur le même rig et exportent douze meshes
skinnés. La découpe est triangulée et conserve les UV et les poids.
Les emmanchures sont obliques pour conserver les pans de gilet au torse.
Le parcours conserve un `.blend` éditable, le FBX et un reçu par pièce.
Les albédos source de 2 048 px sont redimensionnés à 1 024 px pour Unity.
Les douze icônes de 256 px sont rendues depuis les pièces correspondantes.

Dans Unity, lancer **Tools > Monster Digger > Import modular creature rig**.
Le menu construit `MonsterDiggerRig.prefab`, les palettes mutualisées et les
douze définitions dans `Assets/MonsterDigger/Art/Creatures`. Les définitions
portent chacune leur identifiant stable, leur sprite, leur rareté, leurs
statistiques et les références de skin. Les contributions d’équilibrage
sont éditables par pièce. Pour ajouter une famille, mesurer ses repères
dans le même espace, ajouter son entrée au fichier de rig, fournir son
albédo 1K puis relancer l’import. Les joints et coupures font partie du
contrat à préserver pour les familles existantes.

Après découpe, les six pièces totalisent 4 124 triangles pour Skeleton et
4 441 pour Frankenstein. Ces nombres incluent les surfaces de raccord.
Le menu a vérifié les bind poses au repos, les palettes osseuses et les poids
normalisés des douze pièces. Il a échantillonné le clip Humanoid
`DwarfWalk` à quatre instants sur cinq assemblages, dont une combinaison
asymétrique. Le mouvement de la cuisse est vérifié et les 120 meshes
animés échantillonnés ont des sommets valides. La planche
`Temp-agent/CreatureReview/Hybridations.jpg` montre la T-pose des deux
familles et les deux échanges réciproques de bras dans Blender.
Les raccords en conditions de jeu, le réveil et les performances mobiles
restent à évaluer. Le prefab de rig et ses données sont disponibles dans le
projet. L’assemblage jouable dans `Main` appartient à la phase 2.

### Correction du skinning des pièces

Le GLB de Frankenstein ne contient aucun groupe de déformation. En
rejouant le bind Auto-Rig Pro sur le maillage complet, avant la découpe,
66 sommets de la future jambe droite étaient déjà pondérés par le pouce
droit, jusqu’à 97,98 %. La partie découpée conservait 66 influences de
pouce, jusqu’à 100 % après normalisation. Lorsque les bras descendaient
sur le lit, ces sommets entraînaient les triangles attachés à la jambe.
Les vérifications Unity des palettes, des matrices de repos, de la
racine et du repère du renderer ont confirmé que le rattachement
appliquait bien les os indiqués par le FBX.

Le pipeline Blender retient les influences de la chaîne de chaque
emplacement après découpe, avec une zone de recouvrement du bassin pour
le haut des cuisses. Un sommet dont les influences fiables sont
insuffisantes est pondéré par les deux segments autorisés les plus
proches. Les poids sont limités à quatre et normalisés. La règle
s’applique à toute famille. L’import Unity vérifie aussi les
influences anatomiques et les arêtes étirées dans les poses animées.
Les douze pièces corrigées gardent le nombre de triangles initial.
En Play Mode, le remplacement d’une jambe utilisant un autre maillage
révélait en plus une erreur de flux de sommets du skinning GPU. Le binder
désactive désormais le renderer et libère le maillage avant de changer
la palette osseuse. Il réactive le renderer après avoir appliqué le
nouveau mesh. Le remplacement Skeleton vers Frankenstein et le retour
caméra ont ensuite passé la recette.

## Phase 2 — Table d’assemblage dans Main

La [référence portrait](../art-source/environments/laboratory/framing/assembly.png)
place la table dans l’axe de la caméra, encadrée par les bobines et les
équipements. Les onglets, pièces, indicateurs et le bouton CRAFT occupent le bas.
Le modèle réel sur la table reste la prévisualisation principale. L’interface
reprend les prefabs et sprites **Layer Lab GUI-TheStone** déjà utilisés par
`Main`. Les quatre onglets servent les six slots anatomiques. Les bras et les
jambes distinguent les côtés sur la table. La sélection au doigt choisit le
slot compatible le plus proche. Elle favorise un slot libre et permet un
remplacement à proximité d’un slot occupé.

- Dans `Main`, l’entrée effective dans le laboratoire dépose les pièces et
  coupe les commandes pendant la décélération. À la sortie, le sac récupère
  les pièces de terrain que la table et les créatures ne réservent plus.
  Avec dix pièces au départ, un montage de six laisse quatre pièces dans le sac,
  un montage de quatre en laisse six. Les doublons restent distincts par source.
  Les pièces de la boutique et des offres du laboratoire restent en réserve.
  La caméra principale interpole position, rotation et champ de vision vers **Assembly View** en 0,85 s.
  L’auvent s’escamote et le laboratoire physique reste en place. Le bouton
  de retour restaure la vue d’exploration. Le joueur doit sortir de la zone
  d’approche pour que le laboratoire puisse se rouvrir.
- **Heads**, **Bodies**, **Arms** et **Legs** utilisent les boutons, cadres,
  compteurs et icônes GUI-TheStone. Chaque onglet éclaire les silhouettes
  correspondantes sur le lit. Toucher une carte disponible place directement
  le membre dans le bon emplacement, avec remplacement si nécessaire.
  Pendant le glisser-déposer, seule la cible
  compatible reste vive et son contour devient vert à portée d’aimantation.
  Une pièce posée remplace sa silhouette. Toucher la pièce sur le lit la rend à la
  réserve. Pour un remplacement, le contour seul revient autour du membre.
  La nouvelle pièce prend la place de l’ancienne dans la même opération.
- Les six emplacements de départ sont garantis. `entry-path` dépose le
  torse Skeleton, `crooked-tree` la tête Skeleton, `first-tombs` et
  `old-entrance` ses deux jambes, `terrace-edge` et `arena-path` les deux
  bras Frankenstein. `east-enclosure` offre un bras de remplacement.
  La tête et le torse Frankenstein se trouvent dans les secteurs suivants.
- Les réservations ont été introduites au schéma 2 de `cemetery-finds.json`. Une ancienne
  sauvegarde rétablit les objets transportés et traduit les sites déjà
  déposés selon l’affectation par site. L’identité d’instance est
  l’identifiant stable du site. Le dépôt et les réservations sont écrits
  dans le même snapshot. Les quantités disponibles excluent le brouillon.
  La puissance et le pouvoir s’actualisent pendant le montage.
- Le bouton CRAFT s’illumine et devient utilisable lorsqu’une composition
  contient un torse et quatre pièces au minimum.

Les réglages se trouvent sur **GameManager > Laboratory Controller** et au
repère **Laboratory > Assembly View**. La commande d’édition
**Frame assembly camera from table targets** recalcule le cadrage à partir
des repères du rig sur le lit.

Les six silhouettes adoptent la pose de l’armature sur le plan de la
table. Elles partagent un atlas de masques 512 × 256 et un matériau Unlit.
Le shader anime le contour des emplacements de l’onglet actif. Les
emplacements remplis masquent leur rendu et conservent leur zone tactile.
Pour recalculer les contours après un changement de pose sur la table,
utiliser **Tools > Monster Digger > Rebuild anatomical table silhouettes**.
Les captures de contrôle dans la caméra de `Main` sont regroupées dans
`Temp-agent/Laboratory/Slots/Comparatif.jpg`. Le contrôle en édition
montre aussi une déformation de la jambe droite 3D de Frankenstein dans
cette pose, consignée dans `Frankenstein-jambe-droite.png` au même endroit.

Pour essayer toutes les pièces, cocher **Unlimited Assembly Parts** dans
**Main > GameManager > Gravedigger Exploration > Assembly Testing**.
Les cartes des douze pièces deviennent disponibles et le brouillon de test
reste en mémoire. Décocher la case restitue immédiatement le brouillon normal,
même si le laboratoire est ouvert. L’option est active en édition ou dans
un Development Build.

### Refonte de la présentation

Par rapport à `assembly.png`, le lit et les deux bobines forment le
point central dans le décor 3D. Le cadrage perspective s’élargit
légèrement et le fossoyeur se décale pendant l’approche. Le recul
caméra le ramène à son point d’entrée. Une émission chaude discrète
appliquée aux matériaux des pièces monte avec la transition. Elle
réutilise les albédos du rig. L’éclairage global du cimetière est conservé.

Le bandeau inférieur reprend les cadres et boutons GUI-TheStone. Quatre
pictogrammes anatomiques remplacent les titres de catégories, avec un
cadre doré pour la sélection. Les miniatures sont calculées dans
Blender, centrées sur la silhouette principale puis importées en
sprites de 256 px. Les cartes reprennent le fond du sac et une bordure de
rareté. Sur les cartes des jambes, la pièce en couleur est du même côté
que sa cible sur la table. La silhouette gris clair en miroir indique
l’autre jambe. Le bouton vert à tête de mort porte le libellé CRAFT à contour noir. L’état du torse est montré sur la table.

`LaboratoryAssemblyUI.Layout()` applique à l’ouverture initiale les réglages
du HUD ajustés en Play Mode. Le bandeau s’ancre de (0, 0) à (1, 0,375)
dans la zone sûre et déborde en bas pour prolonger le décor. Les actions
du bas reprennent les boutons du sac. **CLOSE** à gauche ferme le laboratoire
et **CRAFT** à droite lance la réanimation de la composition valide. Le centre
de CRAFT est à 212 unités du bas du bandeau. Le texte de CLOSE est centré
à la même hauteur que celui de CRAFT. La croix en haut à droite conserve
son raccourci de fermeture et sa zone tactile de 180 × 180 unités, avec une croix de 104,4 × 104,4 et une marge de 12 unités à droite.

À chaque pose, remplacement ou retrait, le laboratoire recalcule les
quantités disponibles et revient à la première page de l’onglet actif.
Les pièces en réserve passent devant les cartes grisées, y compris si
un autre exemplaire de la même pièce est déjà monté.

Sous les quatre onglets de 170 × 170, chaque page affiche jusqu’à huit
pièces sur deux rangées de quatre, de gauche à droite. Les deux rangées
acceptent le toucher et le glisser-déposer. Les flèches se centrent entre
les rangées et conservent une zone tactile de 114 × 114 dans la zone sûre.
Les cartes s’adaptent à la hauteur disponible au-dessus de CRAFT, même
au maximum de sa pulsation.

Pendant le montage, la puissance s’affiche sur un fond noir à 50 % d’opacité.
Le haut du cadre suit le bord inférieur des deux silhouettes de jambes
projetées à l’écran, même quand les jambes manquent. Le cadre laisse
passer les gestes sur la table. Chaque hausse ou baisse de puissance pendant
le montage fait rebondir le cadre pendant 0,24 s. Le bord supérieur reste
fixé aux pieds pendant le rebond.

L’import Unity a validé 160 échantillons du clip de marche. Le test
Play Mode a contrôlé 40 maillages skinnés dans la pose réelle du lit sur
sept compositions, dont les deux familles complètes, des échanges de
jambes dans les deux sens, des jambes mixtes, une jambe isolée et des
bras asymétriques. Ces tests précèdent la finition V2. Les 60 FPS restent
à mesurer sur un téléphone.

La vidéo Gameplay Recorder et le comparatif avec la référence se trouvent
dans `Temp-agent/LabRefonte`. La prise Play Mode couvre l’entrée, le choix
des catégories, l’assemblage hybride, le remplacement de la jambe droite,
l’éclairage du bouton CRAFT et le retour à l’exploration. Les événements
de glisser-déposer ont été exécutés par le scénario de contrôle.

La vérification Play Mode en 540 × 960 a utilisé une sauvegarde de test
isolée, au schéma 1 au départ. Elle a couvert le dépôt d’une pièce portée,
la transition sur la caméra principale, un lâcher hors cible, un hybride
de six pièces, le remplacement et le retrait, l’écriture avec copie de
secours, la relecture du brouillon depuis le disque et une deuxième entrée
après sortie de la zone. Les gestes ont été envoyés aux gestionnaires
uGUI dans l’éditeur. Le tactile physique et le temps réel de collecte des
six pièces restent à vérifier sur téléphone. La capture se trouve dans
`Temp-agent/Laboratory/Laboratoire.png`.

## Réanimation et retour de la créature

- Le brouillon réserve les pièces par identité. Avec un torse et quatre pièces
  au minimum, CRAFT valide la composition, consomme les réservations et
  ajoute la créature au schéma 3 du même snapshot Brototo avant les effets.
  La lecture accepte les sauvegardes des schémas 1 et 2.
- Le piédestal et la commande d’écran partagent la même validation. Le
  capuchon descend, les bobines se chargent et le laboratoire rejoue ses
  étincelles JMO, avec les sons Brototo `CollectPop`, `MagicCombine` et
  `StarChimeFinish`. Le même rig se redresse et descend pendant le recul
  de la caméra. Les repères de sortie sont configurables sous **Laboratory**.
- La dernière créature est reconstruite à son point d’attente lors d’une
  nouvelle session. Le mode illimité permet un essai temporaire. Les règles
  d’accès à l’arène et la progression économique sont indépendantes de cette
  finition. Les mesures et prises V2 sont regroupées dans
  [Finition V2](POLISH_V2.md).

## Démarche des créatures assemblées

Les 12 FBX fournis sont dans `Assets/MonsterDigger/Art/Creatures/Animations`.
Le menu **Tools > Monster Digger > Import creature animations** configure
les clips Humanoid et référence le catalogue sur le prefab du rig commun.
L’escorte et la sortie du laboratoire gardent le déplacement piloté par le
jeu. Les changements d’allure utilisent un fondu sur le même Animator.

| Composition | Mouvement |
| --- | --- |
| Squelette ou profil neutre | Démarche légère et course `Running` |
| Frankenstein | Pas traînant et `Zombie Run` plus lent |
| Momie | Démarche voûtée et `Zombie Run` plus vif |
| Golem | Cadence lourde et `Mutant Run` ralenti |
| Démon | Cadence nerveuse et `Mutant Run` |
| Loup-garou avec quatre membres | `Running Crawl` à vive allure |
| Loup-garou à deux jambes avec un bras manquant | Course bipède `Running` |
| Créature sans jambe avec deux bras | `Zombie Crawl` calé sur les appuis des bras |
| Créature avec une jambe | Bonds sur le pied présent, avec ou sans bras |

Une paire de jambes de la même famille donne la démarche. Le torse tranche
pour les jambes mixtes. Les torses de Momie et Frankenstein utilisent
`Zombie Idle` lorsque deux jambes sont présentes. Les créatures dotées
des quatre membres et d’une tête expressive peuvent jouer `Zombie Scream`
ou `Mutant Roaring` une fois à leur arrivée au sol, tant que l’escorte
reste immobile. Le profil se recalcule à partir des pièces à chaque
réanimation et à la reconstruction depuis une sauvegarde.

Les [gestes de combat](ARMY_V1.md#gestes-des-combattants) sont calculés
sur le rig selon les membres présents. Les clips `Kicking`, `Punching`,
`Stabbing` et `Zombie Attack` restent disponibles dans le projet.
Les clips les plus utiles à ajouter sont
une marche lourde, une marche légère, une marche de mort-vivant traînante
et un repos au ras du sol
pour les corps qui rampent. Des transitions debout-quadrupède permettraient
de donner davantage de poids au passage en course du Loup-garou.

### Appuis et gestes hors combat

Pour une jambe, la sortie du laboratoire et l’escorte partagent le même cycle.
La vitesse pilote la cadence et la hauteur du bond (8,5 à 19 cm).
Une flexion absorbe le contact, le pied se replie en vol et les bras présents
équilibrent le torse. Le mouvement porte sur le squelette animé. La trajectoire
et les collisions restent gérées par l’escorte. Les actions de combat et de
poussée libèrent l’appui avant de prendre la main.

Les travailleurs orientent les bras vers le bord du couvercle, puis les
relâchent à la fin de la glissade. Les cages, le passage de la table au sol,
la reprise d’escorte et la chute ont une pose explicite des bras pour éviter
l’apparition de la pose en T du modèle.

## Contrôle de l’atelier en Play Mode

Unity 6000.5.3f1 sous Windows, scène Main copiée et fichiers isolés. Les
captures de contrôle utilisent une cible de rendu 540 × 960. Les entrées
ont été pilotées par script. Vérifier séparément le confort tactile sur téléphone.

- Avec cinq pièces de loup disponibles, deux demandes successives du lot
  ont donné sept pièces au total. Le compte à rebours a repris après lecture du fichier.
- Les six appels de début, déplacement et fin de glisser vers les centres
  projetés ont placé les bonnes pièces. Les six zones étaient dans le champ.
- Après création, le compagnon blessé a récupéré progressivement ses PV
  puis atteint son maximum après simulation du soin sur 120 secondes.
- Après décès et relecture, une fiche morte figurait dans le sac. La tentative
  sans vidéo disponible a gardé cette fiche. Deux appels directs du traitement
  de récompense ont produit un seul acteur et un seul compagnon enregistré.
  La seconde relecture a retrouvé les mêmes six identifiants de pièces.
  La diffusion publicitaire elle-même reste à valider.
