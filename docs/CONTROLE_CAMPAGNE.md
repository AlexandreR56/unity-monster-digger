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
