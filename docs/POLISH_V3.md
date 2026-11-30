# Monster Digger · Polish V3

## Réanimation et laboratoire

Le piédestal physique et REVIVE passent par la validation existante. Le
snapshot est écrit avant l’animation. Le rig posé sur la table porte les
mêmes meshes jusqu’à la zone de rassemblement.

La mise en scène expose les durées sur **Laboratory Revival**. La durée
nominale est de 0,24 s pour le bouton, 0,60 s pour la charge, 0,46 s pour la
décharge, 0,84 s pour le réveil, 0,76 s pour la présentation, puis 1,40 s
pour la descente et la sortie. Deux lignes réutilisent le matériau électrique
JMO et relient les grandes bobines au torse. L’émetteur JMO déjà présent
suit le torse à l’impact. Le petit arc du piédestal s’éteint en fin de
décharge. Une deuxième source audio partage le mixer Brototo et module le son
de charge. Le mouvement des bras, genoux, tête et torse dépend des pièces
présentes. La caméra recule depuis le cadrage de présentation pendant la
descente. La créature respire et observe son entourage à l’arrivée.

Le cadrage rapproché se décale du côté du piédestal. Les halos statiques des
bobines sont resserrés et la table reçoit un apport chaud. La capsule Meshy
a une vitre opaque intégrée à son maillage. Un matériau sur ce même maillage
délimite la zone claire et simule un liquide vert, sa surface et ses bulles
en une passe opaque. La décharge pilote sa réponse lumineuse.
L’éclairage nocturne demeure celui d’URP. Aucun nouveau fond de laboratoire
n’a été ajouté. La référence d’assemblage complète contient déjà la table et
les équipements 3D visibles dans le jeu.

Les onglets gardent leur sélection dorée. La taille des illustrations et
des quantités augmente, et l’opacité des cadres répétitifs baisse. Les
miniatures d’anatomie sont des sprites calculés hors scène lors de
l’import des familles. Les quatre nouveaux sprites de jauge sont découpés
dans la planche gothique 6 par `tools/art/laboratory_polish_sprites.py`.
Les cadres, boutons et icônes restent composés dans le kit Layer Lab. Les
silhouettes utilisent leur atlas existant pour l’affichage et la validation
du glisser-déposer.

## Fouille et découverte

Le signal de confirmation utilise un bref gonflement doré, des étincelles,
le son existant et le retour haptique Android déjà raccordé lorsque
l’option et le réglage de l’appareil le permettent. Le fossoyeur ajuste sa
stance au début de la fouille par le CharacterController. Les impacts
restent calés sur les phases de la pelle. Les trois états de terre peinte,
les trous associés aux couches de terrain et la terre accumulée sont tous
réutilisés. L’amas grandit côté caméra opposé au joueur. Les morceaux plus
gros réutilisent le même système de particules et sa gravité.

La pièce surgit pendant 0,18 s puis se présente environ 0,58 s, jusqu’à
0,70 s pour une trouvaille rare. La mise en scène fixe son échelle,
oriente chaque type de pièce vers la caméra avec un réglage par site, et
emploie une émission et un halo partagé avec la découverte suivante.
La récupération anime la taille, l’orientation et le trajet jusqu’au sac.
La capacité, les sites et les pièces attribuées viennent de la boucle
existante.

## Cimetière et inventaire des ressources

- Les prefabs **HauntedTree**, **MonumentalTomb**, **FuneraryEnclosure** et
  **EntranceWatch** combinent arbres, tombes, statue, sarcophage, maçonnerie,
  grille, bougies, lanterne, lampadaire, citrouille et rochers Meshy. Les
  éléments éclairés restent indépendants. Les portails et cadenas déjà
  installés continuent à marquer les limites des secteurs.
- Le Meshy `decorated-tree` a été examiné. Il possède 3 574 triangles,
  un maillage, un matériau et un albédo 2048 × 2048 sans masque
  d’émission. La composition de référence a été reprise en modules pour
  isoler la lanterne et les flammes et garder la collision sur le tronc.
  Les sources Meshy produites avant V3 et leurs références sont conservées.
- Les modules 3D réutilisés sont importés avec un sous-maillage de
  couleur, des textures 1K et le contour QuickOutline de 1,5. Les maxima
  contrôlés par la bibliothèque de props sont 1 200 triangles pour les
  accessoires courants, 1 600 pour le sarcophage et 2 200 pour la statue.
  Le contrôle du piédestal utilise le socle et le bouton séparés livrés
  lors de la passe précédente.
- Les planches de mousse, herbe, racines, feuilles, petits cailloux, os et
  ombres étaient déjà découpées. Les placements V3 rejoignent les maillages
  de détails par tuiles de 20 m et un atlas. Les nouvelles bordures
  accompagnent le pavage peint existant. Les os décoratifs restent au sol.
  Quatre sprites d’amas, la poussière et les cinq trous par terrain sont
  déjà importés et réutilisés.
- Les lanternes conservent leurs masques de vitres. Le cœur jaune, son
  halo orange et sa projection sont traités dans les tuiles de halo. Les
  flammes varient dans le même shader. La directionnelle existante teste
  une intensité de 0,58 contre 0,48 auparavant. Aucun projecteur
  supplémentaire n’est instancié pour les lampadaires. Les fantômes
  conservent leur voile lavande, leur flottement et leur distance d’activité.
  Les effets de lucioles et de feuilles d’automne réutilisent JMO, avec
  un plafond de six particules par système.
  Le système d’occlusion teste les arbres et les grandes statues sur la
  ligne de vue du joueur et du trou.
- Les exports des familles Momie, Golem, Démon et Loup-garou, dont la
  version à deux yeux, attendent le workflow de validation et de rig
  distinct. Les planches d’interface alternatives, l’ancienne table et
  l’arbre monolithique restent des sources. V3 ne requiert aucun nouvel
  appel Meshy.

La bannière reste intégrée au décor du pavillon. Une animation indépendante
demanderait de disposer d’une bannière séparée ou d’un masque de déformation
sur ce maillage. Le son de la machine repose sur les clips Brototo existants
avec une réutilisation de MagicCombine pour la charge et la décharge.

## Recette et captures

- En Play Mode, les trois coups, l’amas et la collecte ont passé la recette
  sur terre, terre et herbe, et herbe. La suite exploratoire parcourt les trois
  secteurs. Les essais de laboratoire passent sur Skeleton, Frankenstein,
  l’hybride asymétrique et les configurations avec un ou deux membres absents.
- Le contrôle de skinning vérifie les poids et matrices de bind des douze
  pièces et 160 échantillons de déformation. Le contrôle de réanimation
  vérifie la continuité du rig, l’unicité de la validation, la restauration
  du snapshot isolé et l’interruption pendant la décharge ou la sortie.
- Unity a compilé les scripts Player Android avec la configuration par
  défaut et avec `BROTOTO_ENABLE_EVERMAKER`.
- La [vidéo de la boucle complète](../Temp-agent/PolishV3-Delivery/Gameplay-Polish-V3.mp4)
  dure 61,46 s. Le Gameplay Recorder Brototo a enregistré en continu les
  commandes simulées, six détections et fouilles, le dépôt, l’assemblage
  hybride, la décharge, la sortie et la reprise de l’exploration.
  L’image du MP4 livré reprend la piste originale. Le niveau audio de
  cette copie est relevé de 24 dB. Le mixeur du jeu et la prise brute
  gardent leur réglage.
- Les fichiers de recette et la planche V2/V3 sont dans
  [PolishV3-Delivery](../Temp-agent/PolishV3-Delivery), avec la
  [planche du cimetière](../Temp-agent/PolishV3-Delivery/Cimetiere-V3.jpg).
  Les relevés V2 sont
  dans [PolishV3-Before](../Temp-agent/PolishV3-Before). La prise instrumentée
  du laboratoire est dans [PolishV3-Final](../Temp-agent/PolishV3-Final).

### Avant et après en éditeur

Mesures dans Unity Editor sous Direct3D 12, avec Gameplay Recorder, audio
et rendu de la Game View en 1080 × 1920. Les colonnes donnent V2 puis V3.
Les i/s sont calculées sur les intervalles réels des images. Le MP4 est
encodé à 24 i/s.

| Parcours | i/s | CPU moyen | GPU moyen | Pic SetPass | Pic GC / image | Pic mémoire |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Cimetière | 23,2 → 21,4 | 73,19 → 75,96 ms | 11,70 → 12,09 ms | 70 → 89 | 1,05 → 1,94 Mo | 2,43 → 2,68 Go |
| Trois fouilles | 23,0 → 22,2 | 59,36 → 57,84 ms | 18,65 → 20,15 ms | 112 → 122 | 1,04 → 1,94 Mo | 2,51 → 2,78 Go |
| Laboratoire | 23,2 → 23,1 | 72,50 → 58,19 ms | 17,23 → 12,51 ms | 132 → 144 | 1,26 → 1,06 Mo | 2,51 → 2,62 Go |

Le compteur `ProfilerRecorder` des draw calls renvoie zéro sur ces prises.
`UnityStats` fournit des pics V3 de 172, 147 et 193 respectivement. Ce
relevé alternatif n’était pas activé dans la référence V2. Les pics de GC
et de mémoire comprennent le recorder et l’éditeur. Le parcours et les
effets diffèrent entre les deux versions. Le profilage sur téléphone
reste nécessaire pour attribuer les écarts et valider la cible 60 FPS.
ADB a renvoyé deux fois une liste vide.

### Éclairage et overdraw

L’essai isolé de la directionnelle alterne 0,48 et 0,58 à cadrage
identique, en 540 × 960. Les médianes de rendu et de lecture des pixels
passent de 4,40 à 4,36 ms à l’arbre, de 6,37 à 6,85 ms à la tombe,
de 3,68 à 3,00 ms à l’enclos et de 2,40 à 2,45 ms à l’entrée. Ces
écarts de signes différents ne permettent pas d’isoler un coût GPU.
Le réglage à 0,58 reste dans `CemeteryNight` pour relever les
surfaces tournées vers la lumière.

La [planche d’overdraw](../Temp-agent/PolishV3-Delivery/Overdraw-V3.jpg)
décode les niveaux de gris reconnus dans la sortie du débogueur URP,
avec un plafond de dix passes. Les pixels issus des shaders personnalisés
peuvent garder leur couleur et figurent en sombre. Les pixels reconnus
avec trois passes ou plus représentent 0,0 % à l’arbre hanté, 1,8 % à la
tombe, 17,3 % à l’enclos et 1,6 % à l’entrée, rapportés à l’image
entière. La couverture décodée varie de 69,3 à 91,7 %. Cette vue
partielle repère des superpositions de l’enclos en édition. La V2 ne
dispose pas d’un relevé comparable.
