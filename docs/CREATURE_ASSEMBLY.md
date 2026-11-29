# Assemblage et réanimation des créatures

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

## Phase 2 — Table d’assemblage dans Main

La [référence portrait](../art-source/environments/laboratory/framing/assembly.png)
place la table dans l’axe de la caméra, encadrée par les bobines et les
équipements. Les onglets, pièces, jauges et le bouton REVIVE occupent le bas.
Le modèle réel sur la table reste la prévisualisation principale. L’interface
reprend les prefabs et sprites **Layer Lab GUI-TheStone** déjà utilisés par
`Main`. Les quatre onglets servent les six slots anatomiques. Les bras et les
jambes distinguent les côtés sur la table. La sélection au doigt choisit le
slot compatible le plus proche. Elle favorise un slot libre et permet un
remplacement à proximité d’un slot occupé.

- Dans `Main`, l’approche de **Laboratory Anchor** dépose le sac puis coupe
  les commandes pendant la décélération. La caméra principale interpole
  position, rotation et champ de vision vers **Assembly View** en 0,85 s.
  L’auvent s’escamote et le laboratoire physique reste en place. Le bouton
  de retour restaure la vue d’exploration. Le joueur doit sortir de la zone
  d’approche pour que le laboratoire puisse se rouvrir.
- **Heads**, **Bodies**, **Arms** et **Legs** utilisent les boutons, cadres,
  compteurs et jauges GUI-TheStone. Chaque onglet éclaire les silhouettes
  correspondantes sur le lit. Pendant le glisser-déposer, seule la cible
  compatible reste vive et son contour devient vert à portée d’aimantation.
  Une pièce posée remplace sa silhouette. Toucher la pièce la rend à la
  réserve. Pour un remplacement, le contour seul revient autour du membre.
  La nouvelle pièce prend la place de l’ancienne dans la même opération.
- Les six emplacements de départ sont garantis. `entry-path` dépose le
  torse Skeleton, `crooked-tree` la tête Skeleton, `first-tombs` et
  `old-entrance` ses deux jambes, `terrace-edge` et `arena-path` les deux
  bras Frankenstein. `east-enclosure` offre un bras de remplacement.
  La tête et le torse Frankenstein se trouvent dans les secteurs suivants.
- Le snapshot Brototo `cemetery-finds.json` passe au schéma 2. Une ancienne
  sauvegarde rétablit les objets transportés et traduit les sites déjà
  déposés selon l’affectation par site. L’identité d’instance est
  l’identifiant stable du site. Le dépôt et les réservations sont écrits
  dans le même snapshot. Les quantités disponibles excluent le brouillon.
  Les jauges POWER, SPEED et HP s’actualisent pendant le montage.
- Le bandeau confirme qu’une composition contient un torse et quatre pièces
  au minimum. La commande REVIVE attend le raccordement de la phase 3.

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
même si le laboratoire est ouvert.

La vérification Play Mode en 540 × 960 a utilisé une sauvegarde de test
isolée, au schéma 1 au départ. Elle a couvert le dépôt d’une pièce portée,
la transition sur la caméra principale, un lâcher hors cible, un hybride
de six pièces, le remplacement et le retrait, l’écriture avec copie de
secours, la relecture du brouillon depuis le disque et une deuxième entrée
après sortie de la zone. Les gestes ont été envoyés aux gestionnaires
uGUI dans l’éditeur. Le tactile physique et le temps réel de collecte des
six pièces restent à vérifier sur téléphone. La capture se trouve dans
`Temp-agent/Laboratory/Laboratoire.png`.

## Phases suivantes — Réanimation et retour de la créature

- Le brouillon réserve les pièces par identité. Avec un torse et quatre pièces
  au minimum, REVIVE devra valider
  la composition, consomme les pièces, crée le monstre et écrit sa collection
  dans le même snapshot avant de lancer la mise en scène. Rouvrir la collection
  après interruption doit restituer l’identité et la composition enregistrées.
- La commande REVIVE est unique selon le brief courant. La charge demeure
  visible. Le kit **JMO Cartoon FX Remaster** contient
  `CFXR4 Sparks Explosion` et `CFXR Magic Poof`. Examiner leur rendu URP
  et le coût de leurs émetteurs avant sélection. Les sons Brototo
  `MagicCombine`, `Discovery` et `CollectPop` sont des candidats.
  EverMaker intervient dans les publicités, le consentement et l’attribution.
- Pour le retour, garder le même monstre assemblé et faire chevaucher sa
  descente vers le rassemblement et le recul de caméra. Les variantes
  incomplètes cumulent les pénalités de leurs slots absents. Tester le plus
  tôt possible les doublons, les remplacements, l’interruption de la
  transaction et les entrées répétées. La boucle complète sera capturée avec
  **Gameplay Recorder**, audio et représentation du toucher.
