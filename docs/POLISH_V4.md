# Monster Digger — Polish V4

## Éclairage et matériaux

Les masques d’émission Meshy existaient déjà. Pour certains matériaux, le
validateur URP réévaluait la variante `_EMISSION` à partir de l’état
`EmissiveIsBlack`. La vitrine pouvait perdre son émission alors que le halo
texturé, rendu indépendamment, restait visible au pied du lampadaire. Le
correctif configure ensemble le masque, la couleur, les indicateurs GI du
matériau et la variante du shader. Il s’applique aussi lors de la régénération
des matériaux. Les zones peintes hors du masque conservent leurs couleurs.
Les matériaux examinés utilisent des normales de maillage lissées. Le
lampadaire audité a un Metallic de 0 et un Smoothness de 0,12.

La directionnelle existante passe de 0,58 à 0,77 avec une ambiance plus
neutre. Les sources chaudes conservent leurs halos localisés. Le laboratoire
utilise une lumière de table plus chaude et moins saturée pour faire ressortir
la créature avant la décharge. Aucun projecteur dynamique supplémentaire.

[Comparatif des six cadrages](../Temp-agent/PolishV4/Comparatif-eclairage.jpg)
et [mesures brutes](../Temp-agent/PolishV4/after-lighting/render-ms.txt).
Le comparatif inclut le lampadaire avec les halos de sol désactivés.
Les valeurs ci-dessous sont des médianes de rendu et de lecture des pixels
avec une caméra éditeur à 540 × 960 sur le même poste.

| Cadrage | Avant | Après éclairage |
| --- | ---: | ---: |
| Lampadaire | 5,70 ms | 6,23 ms |
| Tombe | 5,99 ms | 6,12 ms |
| Arbre décoré | 5,67 ms | 5,10 ms |
| Statue | 5,68 ms | 5,62 ms |
| Exploration | 5,57 ms | 5,81 ms |
| Laboratoire | 4,38 ms | 6,83 ms |

## Réanimation et laboratoire

Le bouton UI et le piédestal passent par la même validation. Les arcs JMO
partent des bobines et ciblent en priorité le torse, puis les membres
présents. La décharge débouche sur une contraction, le mouvement des
membres, une pose assise ou basse, puis une pose vivante. La descente garde
la table dans le cadre plus longtemps et déclenche un son au contact du sol.
Les poses procédurales s’appliquent à l’armature existante. Les créatures
sans jambes utilisent la trajectoire basse. La durée nominale est de 4,74 s.
L’écran affiche l’icône d’épée native du laboratoire et la puissance calculée.
Le cadre des cartes est atténué, les miniatures et onglets sont agrandis,
les jauges segmentées sont renforcées et les quantités viennent de l’inventaire.

## Exploration et assets

Le cimetière réemploie les compositions Meshy validées, les variantes de
citrouilles, les rochers, les pierres tombales et les sources chaudes. Les
petits éléments peints et halos utilisent les tuiles mutualisées. Les sprites
existants de sol, de bordures, d’amas et de trous restent la base de
l’excavation. La terre projetée gagne en volume et le bord du trou varie
légèrement entre les sites. La révélation garde le véritable maillage et
réserve la réaction la plus forte du fossoyeur aux pièces rares.

Le contrôle d’implantation teste des dégagements physiques et trois rayons
visuels. En jeu, la fouille active est prioritaire pour l’atténuation des
obstacles enregistrés. Le compagnon suit le fossoyeur à distance et se range
pendant la fouille. Le passage par les grilles fermées reste soumis à la
progression. Pour plusieurs créatures, il faudra des places de formation,
une résolution des encombrements et du contournement local ainsi qu’une
validation tactile des passages ouverts.

La V4 réutilise le son de contact doux pour la descente. Un cri propre à
chaque famille et un clip de redressement dédié à chaque morphologie restent
indisponibles. L’animation de transition utilise les os présents. Le fond
rapproché reste celui du laboratoire validé.

## Vérifications d’implantation

Les 33 sites actifs de la scène ont été contrôlés. Trois positions ont
changé autour de la tombe monumentale, dont la fouille `first-tombs` et deux
pièces de Momie. Les identifiants de sauvegarde sont conservés. Le contrôle
en jeu regarde aussi les bords du trou et poursuit l’atténuation pendant
l’extraction. Le trajet d’exploration conserve les proportions du fossoyeur
et la caméra portrait existante.

Les neuf ouvertures ont passé un balayage de sphère de rayon 0,29 unité avec
leur bloqueur temporairement écarté. La bande continue des axes dégagés
mesure entre 2,0 et 2,8 unités, avec trois axes parallèles dégagés à chaque
portail. Ce test local vérifie les colliders existants dans les passages.
[Relevé des passages](../Temp-agent/PolishV4/Overdraw/passages.txt)

## Recette Unity

Les essais Play Mode ont couvert le Squelette, Frankenstein, un hybride
des six familles, un hybride à une jambe, un hybride sans jambes et deux
interruptions de réanimation, pendant la décharge et pendant la sortie.
Chaque essai a vérifié la continuité des maillages et de l’Animator ou la
reprise de la séquence interrompue. Le validateur a contrôlé 36 ensembles
de bind poses et de poids, puis 312 échantillons de déformation animée.
Sur les 48 poses de pieds échantillonnées, l’écart maximal de lacet passe
de 82,3° à 12,0° avec le correctif de locomotion repris du lot précédent.
Les pénalités spécifiques au combat restent dans le périmètre de la future
spécification. Le calcul actuel des statistiques dépend des pièces installées.

Le relevé [d’overdraw à cadrage comparable](../Temp-agent/PolishV4/Comparatif-overdraw.jpg)
affiche les pixels reconnus par le diagnostic URP à trois passes ou plus.
La couverture utile de ce décodage varie selon la zone et les shaders.
Ce relevé sert à localiser les superpositions, notamment dans l’enclos.

La [prise complète](../Temp-agent/PolishV4/Gameplay-Polish-V4.mp4) dure 61,75 s
et provient du Gameplay Recorder Brototo en 1080 × 1920 à 24 i/s. La main
matérialise les entrées de la recette automatisée dans l’éditeur. Le gain
audio de la copie de consultation est relevé de 24 dB. Le fichier brut et le
[journal](../Temp-agent/PolishV4/Play/Complete.txt) restent disponibles.
La sauvegarde isolée a démarré avec 33 sites enfouis et un inventaire vide.
Le parcours dirigé déclenche la première détection à 3,03 s et collecte la
première pièce à 7,20 s. Il valide six fouilles sur trois familles de terrain,
le dépôt, le glisser-déposer des six pièces, le piédestal, le suivi du
compagnon et la consommation unique. Le rechargement reconstruit les six
maillages de l’hybride. La [fouille près de la statue](../Temp-agent/PolishV4/Excavation-statue-apres.jpg)
reste visible pendant l’interaction. Les scripts Player Android compilent
avec les deux configurations de defines du projet.

## Performances

### Prise complète avec Gameplay Recorder

| Relevé Unity Editor, Direct3D 12 | V3 | V4 |
| --- | ---: | ---: |
| Images/s calculées sur les intervalles réels | 23,5 | 23,5 |
| CPU moyen | 46,22 ms | 42,52 ms |
| GPU moyen | 20,83 ms | 14,26 ms |
| Pic draw calls selon `UnityStats` | 209 | 221 |
| Pic SetPass | 150 | 159 |
| Pic GC par image | 1,94 Mo | 1,91 Mo |
| Pic mémoire éditeur | 2,88 Go | 2,83 Go |

Le relevé compare deux prises complètes au même format. Les parcours, les
chargements et le contenu installé ont évolué. Le recorder et l’éditeur
sont inclus. Le compteur standard de draw calls a renvoyé zéro dans les deux
prises et `UnityStats` fournit le relevé exploitable. Le CPU et le GPU
baissent sur ces prises tandis que les pics de rendu montent. Le protocole
ne mesure pas le coût exclusif de la V4.

### Charge de créatures sans recorder

Sept secondes par scénario dans une vue fixe. Les créatures contiennent
six pièces hybrides, une armature et un Animator. La colonne Animation
chronomètre l’évaluation manuelle de l’ensemble des graphes Playables par
image. Elle exclut le rendu des maillages.

| Créatures | CPU moyen | GPU moyen | Animation par image | Pic draw calls | Pic mémoire |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1 | 3,79 ms | 1,27 ms | 0,037 ms | 116 | 2,66 Go |
| 5 | 3,85 ms | 1,28 ms | 0,126 ms | 188 | 2,67 Go |
| 10 | 4,22 ms | 1,29 ms | 0,234 ms | 278 | 2,71 Go |
| 20 | 4,57 ms | 1,32 ms | 0,443 ms | 458 | 2,69 Go |

Les pics SetPass s’élèvent à 42 sur ces quatre prises. Les pics GC par image
vont de 1,88 à 1,90 Mo. Les mesures de mémoire comprennent le processus de
l’éditeur. Les relevés du [dossier Play](../Temp-agent/PolishV4/Play/) donnent
les valeurs brutes. Aucun Android physique n’était connecté via ADB. Les
60 FPS, les interactions tactiles physiques et les coûts d’une formation
en mouvement restent à vérifier sur téléphone.
