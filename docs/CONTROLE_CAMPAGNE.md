# Contrôle de campagne du 31 décembre 2026

## Circulation

Les plans de référence sont dans `Temp-dev/Level-design`, hors Git. Les quatre
scènes de production contiennent chacune un groupe `Expedition routes` sous le
terrain. Ses trois branches A, B, C suivent les coordonnées X/Z des plans.
La commande Unity `Tools/Monster Digger/Rebuild routes 02-05` remplace ce groupe.
Les collisions physiques sont utilisées par le déplacement tactile. Luma
conserve ses chemins. À Ignis, seule la destination de sortie change.

| Zone | Implantation | Destinations accessibles | Sommets du trajet de référence |
|---|---|---:|---:|
| Ossia | Roches, arbres morts, muret et stèles en décalé | 22/22 | 9 |
| Murka | Deux gués autour de la digue centrale | 17/17 | 4 |
| Khepra | Murets de grès et colonnes brisées autour des cours | 18/18 | 8 |
| Sylva | Rochers et sapins en deux boucles | 28/28 | 11 |
| Titanor | Crêtes en quinconce et plateau nord | 25/25 | 5 |

Contrôle ponctuel dans une copie Unity. Reconstruction du NavMesh à partir
des colliders actifs et du sol de chaque zone, avec la capsule de Main, marge
de 6 cm, escalade nulle et voxels de 10 cm. Chaque trajet part de l’entrée.
Tolérance de projection de 1,25 m aux fouilles et de 2,45 m aux repères du plan.
Le rayon direct jusqu’à l’arène ou au boss rencontre un obstacle dans les cinq
cas. Les destinations comprennent les repères et les fouilles, avec certains
points communs. Cette vérification ne mesure pas le passage d’une armée complète.

## Premier départ

Sur une copie de Main en Play Mode, les entrées automatisées visent les
fouilles proches, l’entrée du labo, le montage et deux étapes du trajet vers
Ossia. Le temps est celui du jeu accéléré. Le premier essai avant modification
donnait une création à 39,5 s puis une réouverture du labo vide à 50,9 s.

| Étape après modification | Temps de jeu |
|---|---:|
| Première fouille en cours | 5,9 s |
| Première pièce dans le sac | 9,8 s |
| Première création | 38,9 s |
| Portail ouvert | 45,9 s |
| Arrivée à Ossia | 56,0 s |
| Première victoire | 64,9 s |

L’essai avec sauvegarde désactivée a contrôlé le premier retrait du calendrier,
le gain de la mission de création et la famille Skeleton. Un second appel
immédiat a été refusé pour chacun. Les missions de cinq fouilles et trois
victoires rapportent respectivement 20 et 30 pièces. Chaque nouvelle famille
offre 15 pièces une fois. Le premier squelette a 30 PV, inflige 2 dégâts
et rapporte 20 pièces.

Un second essai a utilisé un fichier de progression isolé et un portefeuille
en mémoire. Huit dates espacées de deux jours ont permis de vérifier le cycle
du calendrier et les doubles retraits. Avec un sac plein, la mission de création
a ajouté une place et la pièce Rare. La relecture a conservé le reçu, le sac
et le niveau 2 obtenu après trois victoires simulées. Après une perte, le délai
a été relu sur disque. Une fois son échéance simulée, la récupération a préservé
le nom et le niveau après une nouvelle lecture. Une seconde récupération a échoué
comme prévu.

## Titanor

La sortie d’Ignis exige la victoire contre Azrak. La scène additive contient
12 fouilles, 3 caches gardées et 10 rencontres dont Koro. Sa puissance
conseillée est de 210. Le boss réutilise un golem aux bras de démon avec
1 500 PV et une onde de 4,3 m. Le générateur est `TitanAuthoring`.
Le voyage par la méthode de la carte, avec les portails déverrouillés en mode
de test, a chargé les six scènes additives. L’arrivée dans Titanor et la présence
de Koro ont été contrôlées. Vérifier sur téléphone le passage du pont après
Azrak en progression normale, la reprise, le combat et les gains après redémarrage.

La publication et les cohortes réelles restent à contrôler. Pour chaque version,
comparer le nombre d’installations arrivées à maturité J+1, les retours, la
première création, la première victoire et les abandons avant le portail.
Les temps pilotés ne permettent pas de conclure à une évolution de D1.

## Recette des parcours après le commit a16d1d05

Contrôles du 31 décembre 2026 dans une copie de Main avec Unity 6000.5.3f1.
Pour les deux traversées, le pilote reproduit les fouilles, l’assemblage au
laboratoire, les déplacements par destination et les combats du jeu. Les
sauvegardes de progression et du portefeuille sont désactivées. Les portails
de test restent désactivés et les dégâts sont ceux du jeu. L’équipe est
complétée à huit après la première création avec sept compagnons épiques
de test. Cette recette couvre la circulation et les conditions de passage.
L’acquisition des huit places et la collecte normale des pièces restent à tester.

### Traversées en Play Mode

Lors du premier passage sans renfort, les huit compagnons atteignent et
battent Setek. Un compagnon tombe dans Sylva puis les sept autres dans
l’arène de Varko. Le personnage retourne à Luma avec le sac plein. Le
marchand s’ouvre au premier retour après le combat du roi. Le pilote ne
fermait pas cette fenêtre et le premier essai a été arrêté à cet endroit.

Le second essai repart de zéro. Le pilote s’arrête environ neuf secondes
avant les dernières arènes et complète les places vacantes hors combat
avec des pièces épiques du monde courant. Le joueur tombe une fois face à
Setek, réapparaît à Luma et peut revenir le battre. Les six victoires
déclenchent les butins attendus. À Ignis, le portefeuille passe de 524 à
474 pendant la construction du pont. La sortie après Azrak mène à Titanor.

| Boss | Durée du combat gagné en secondes de jeu | Compagnons vivants à la victoire | Premier chargement de scène dans l’éditeur |
|---|---:|---:|---:|
| Ossor | 5 | 8 | 365 ms |
| Frankenstein | 3 | 8 | 434 ms |
| Setek | 20 | 5 | 513 ms |
| Varko | 8 | 8 | 707 ms |
| Azrak | 10 | 6 | 501 ms |
| Koro | 23 | 1 | 90 ms |

Les durées de combat viennent des événements locaux du jeu et excluent
l’approche. La dernière colonne reprend la première opération de chargement
Unity de chaque scène durant ce passage. Ces valeurs isolées sur PC ne
mesurent ni une interruption perceptible ni les performances Android.

### Suivi de l’armée

Après la défaite face à Setek, une destination lointaine lancée depuis Luma
crée un écart maximal observé de 71,2 m entre le joueur et le dernier
compagnon. L’écart décroît une fois le personnage à l’arrêt. À la fin du
second combat contre Setek, il reste encore environ 34 m d’écart avant
le regroupement de test. Vérifier en priorité la vitesse de rattrapage et
le suivi des virages sur les trajets qui traversent plusieurs zones.

### Journal et bestiaire

Les captures locales sont réunies dans `Temp-dev/Recette-campagne/Journal.html`.
Les formats portrait testés sont 540 × 960, 540 × 1200 et 768 × 1024.
La collection simulée présente huit familles débloquées et deux silhouettes.
Les boutons sont dans les limites de l’écran pour les trois formats.
Sur les sept cases du calendrier, les jours et les montants touchent ou
chevauchent le bord doré. Les cadres violets conservent les proportions
du sprite horizontal dans une case presque carrée.

Les actions du raccourci, du retrait de 5 pièces, des onglets, des deux
boutons de pagination et de la fermeture ont été déclenchées par leurs
gestionnaires Unity. Le passage d’une page à l’autre affiche bien la
dixième famille. Le toucher physique et les encoches dépendent de l’appareil.

### Parcours isolés et retours ennemis

Sur chaque terrain examiné, quatre parcours NavMesh ont été rejoués à
la vitesse de course avec huit compagnons, au pas de 40 ms. Les deux axes
sont parcourus dans les deux sens. Après quatre secondes d’arrêt, neuf
trajets sur vingt laissaient au moins un compagnon à plus de 4 m. Après
quinze secondes, les 160 arrivées individuelles sont toutes à moins de 2,8 m.
Le maximum de retard pendant une course isolée est de 23,3 m à Sylva.

Pour tester le retour des ennemis ordinaires, on projette jusqu’à 24 points
autour de chaque poste à 83 % du rayon de poursuite. On conserve les points
dont le chemin NavMesh est complet, contenu dans la zone et de longueur
inférieure ou égale au rayon. Le test applique le déplacement physique
`CreatureArmy.Step` en direction du poste comme lors du retour, durant
15 s maximum. Le seuil d’arrivée est 0,55 m. Les départs sont imposés,
sans simuler une poursuite préalable. Le ratio de blocages obtenu ne donne
donc pas une fréquence observée chez les joueurs.

| Monde | Cas de retour | Hors du seuil à 15 s | Adversaires concernés |
|---|---:|---:|---|
| Ossia | 118 | 4 | wild-skeleton, corrupted-frankenstein, grave-hybrid |
| Murka | 71 | 0 | — |
| Khepra | 146 | 14 | khepra-scout, khepra-digger, khepra-sentry, khepra-warden |
| Sylva | 208 | 6 | sylva-ford, sylva-camp, sylva-ravine |
| Titanor | 192 | 0 | — |
| Total | 735 | 24 | 10 adversaires |

Cas reproductible à Khepra, coordonnées X/Z. Le garde `khepra-sentry`
part de (4,52 / 147,25) et doit atteindre (1,20 / 153,00). Le chemin
mesure 7,6 m pour un rayon de 8 m. Il reste à (3,04 / 148,85) contre
le muret, sans avancer pendant les cinq dernières secondes. Aucun retour
immobile de plus de cinq secondes n’a été relevé pendant la seconde traversée
pilotée. Le test isolé met en évidence des positions à risque supplémentaires.

Un essai séparé avec une équipe Rare renouvelée à chaque arène a vérifié
les cinq conditions de chargement des mondes suivants, verrouillées avant
le boss puis déverrouillées à sa défaite. Le pont d’Ignis a également repris
après cinq versements et s’est ouvert pour exactement 50 pièces au total.

### Limites

Aucun appareil détecté par ADB ni émulateur configuré durant cette recette.
Restent le contrôle tactile, le temps de chargement, la cadence et la mémoire
sur un appareil Android. Les essais n’ont modifié aucun script de production.

## Corrections du suivi, des retours et du calendrier

### Compagnons

En escorte libre, la vitesse augmente progressivement entre 3 et 7,5 m
de retard, jusqu’à 1,75 fois la course du joueur. Les compagnons peuvent
viser jusqu’à cinq traces plus loin si leur gabarit passe. Sinon ils suivent
les traces une par une. Le combat et le travail sur les tombes conservent
leurs vitesses. Aucun déplacement instantané n’a été ajouté.

Sur les 20 parcours isolés, le plus grand écart en course passe de 23,3 à
7,2 m. Après quatre secondes d’arrêt, les 160 arrivées sont à moins de 2,7 m
du joueur. Aucun parcours ne dépasse 4 m à cet instant, contre neuf auparavant.

Essai supplémentaire dans une copie Unity en Play Mode, de Luma à Khepra
(Z de 16,9 à 172,3). Deux groupes de huit compagnons parcourent le même
chemin calculé sur le NavMesh, avec l’ancien puis le nouveau suivi. Portails
ouverts pour le test, sans combats. Les distances sont les écarts maximaux
en mètres. Chaque cellule donne la mesure avant puis après correction.

| Pas simulé | Vitesse du joueur | Pic | À l’arrêt du joueur | Quatre secondes après |
|---|---:|---:|---:|---:|
| 40 ms | 3 m/s | 54,0 → 4,8 | 53,9 → 3,9 | 47,1 → 2,6 |
| 40 ms | 3,48 m/s | 56,4 → 4,7 | 56,4 → 3,8 | 48,7 → 2,7 |
| 130 ms | 3 m/s | 51,5 → 4,3 | 51,5 → 3,4 | 44,9 → 2,6 |
| 130 ms | 3,48 m/s | 37,7 → 4,2 | 37,6 → 3,3 | 31,4 → 2,6 |

Le pic de 71,2 m de la traversée avec combats relève d’un autre scénario.

### Ennemis

En poursuite et au retour, si le trajet direct est bloqué, l’ennemi utilise
les virages d’un chemin complet du NavMesh. Chaque pas reste soumis aux
collisions et aux limites du secteur et de l’arène. Le chemin est réutilisé
pendant 0,6 s au maximum ou jusqu’à un déplacement de la cible de plus de
1,5 m. Le retour utilise la vitesse de l’ennemi, y compris pour les patrouilles.

Les deux déplacements ont été comparés sur les mêmes 735 départs avec
le seuil horizontal du jeu de 0,55 m, y compris au contrôle final. Un
contrôle en 3D comptait à tort un garde à Khepra à cause des 4 cm de
dénivelé. En 15 s simulées, les échecs passent de 24 à 0, dont 4 à Ossia,
14 à Khepra et 6 à Sylva avant correction. Murka et Titanor restent à zéro.
Ces essais isolent le déplacement sur un NavMesh reconstruit par zone.

### Calendrier

Les sept cadres utilisent le découpage en neuf parties du sprite existant.
Les jours et les montants sont recentrés et la mention DONE est ajustée.
Le retrait du premier jour affiche 5 pièces au compteur et CLAIMED sur le
bouton. Comparatif local des trois formats avant correction, après correction
et après collecte dans `Temp-dev/Recette-campagne/Journal.html`.
Contrôle en Play Mode uniquement. La validation sur Android reste à faire.

## Démarrage, offre légendaire et journal

Contrôle dans une copie de Main en Play Mode sur progression vierge. Le joueur
a la main dès le départ. La cible de la première fouille se situe en X/Z
(−2,80 / −4,08). Après la première collecte, la cible de fouille est vide.
À Ossia, la position du premier squelette est libre sur un rayon de 55 cm
et à environ 4,6 m du centre de chaque cage. La nouvelle position change
le nombre de départs admissibles du test de retour. Les 728 retours aboutissent.

Le simulateur MAX de l’éditeur a reçu la demande de vidéo après la fouille
à pied. Un échec simulé laisse le butin disponible au sol. Après nouvelle
tentative, deux confirmations successives donnent un seul torse de momie
Legendary et le compteur passe de 1 à 2. Au cycle suivant, avec deux places
occupées sur deux, la vidéo de place supplémentaire donne la jambe annoncée
et le sac passe à 3/3. Les confirmations ont été injectées dans le composant
publicitaire de l’éditeur. Aucune diffusion publicitaire Android vérifiée.

Le journal sépare les cadeaux et les missions. Le bestiaire passe à deux
familles par page. La navigation jusqu’à la cinquième page, le retour,
le retrait quotidien et une récompense de famille ont été exercés avec des
familles simulées. Les captures locales sont dans
`Temp-dev/Recette-campagne/Journal.html`.

## Sols et tracés après e7ab68ae

Le comparatif local `Temp-dev/Level-design/Sols/index.html` présente chaque
scène vue du dessus, en entier puis en détail. Il montre les décors fixes
en édition. Les cages, les combats et les personnages créés au lancement
ne figurent pas dans ces vues. Luma et Ignis restent inchangées.

| Monde | Chemin principal | Embranchements |
|---|---|---|
| Ossia | Pavés entre les cages puis à l’est des arbres et à l’ouest du muret | Terre usée vers les tombes et les stèles, pavés vers le coffre |
| Murka | Deux berges de pierres plus claires autour du bassin | Sentiers de vase vers les caches et la rive aux champignons |
| Khepra | Sable tassé contournant les cours en grès | Caveau, tribut, oasis et fouilles |
| Sylva | Terre entre les sapins, avec de la mousse près des racines | Loge, camp, tanière, clairières et tronc creux |
| Titanor | Dalles de pierre sombre avec incrustations, disposées dans les cols | Petites dalles de terre cuite vers les reliques et fouilles |

Le rendu utilise les textures en place. Les coordonnées des chemins sont
définies dans les outils d’édition de chaque monde. Les maillages visuels
enregistrent le mélange des textures par sommet à Murka, Khepra et Sylva.
Les surfaces de marche, les colliders et les points d’intérêt restent en
place. Le maillage de rendu passe à 11 857 sommets à Murka, 11 545 à Khepra
et 25 975 à Sylva. L’impact sur téléphone reste à mesurer.

En éditeur, une sphère de rayon 31 cm à 39 cm du sol teste le centre des
chemins, hors sol et déclencheurs. Aucun chevauchement avec un collider fixe
de la scène sur les 4 291 points contrôlés, dont 214 à Ossia, 628 à Murka,
976 à Khepra, 2 268 à Sylva et 205 à Titanor. Le contrôle échantillonne les
pavés ou les lignes centrales. Il ne garantit pas la largeur libre aux bords
ni le passage d’un groupe en combat.
