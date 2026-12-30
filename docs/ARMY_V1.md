# Armée, combat et progression V1

La scène [Main](../Assets/MonsterDigger/Scenes/Main.unity) contient la zone
sûre du laboratoire et le cimetière abandonné au-delà du portail nord.
Le portail s’ouvre 2,45 s après l’arrivée de la première création.
La mise en scène dure 3,55 s et libère le collider pendant l’ouverture
des battants. Le tutoriel reprend la flèche dorée de livraison.
Une sauvegarde qui contient déjà une créature restaure le portail ouvert.
Le roi du cimetière garde l’accès au marécage.

## Cellules aux entrées

Deux cellules encadrent chaque arrivée des zones 2 à 5. Les paires sont
squelette et golem, Frankenstein et squelette, momie et démon, loup et
Frankenstein. Chaque corps comprend six pièces EPIC. Rester deux secondes
sur la dalle hors combat lance la vidéo. La dalle se remplit sans décompte
chiffré. Un départ annule la charge.
Une armée pleine, une vidéo indisponible ou une fermeture sans confirmation
laissent la cellule intacte. La récompense confirmée enregistre la cellule
et les six sources consommées avec l’armée. Le même acteur rejoint l’escorte.
Les cellules ne sont chargées qu’à proximité de leur entrée.

## Arènes et exploration

Au premier passage à l’entrée, la caméra présente le boss pendant 3,15 s
et les commandes restent suspendues. Le jeu enregistre la présentation par
identifiant de boss. Chaque boss grandit de 24 % et deux gardes accompagnent
sa première apparition. Les renforts ont un identifiant de butin individuel.
Les rencontres ordinaires incluent aussi un duo et un trio par monde hostile.
Les patrouilles choisissent des destinations proches accessibles, avec des
pauses de durée variable. Le point d’exclamation jaune à contour noir indique la détection.

Le combat du boss dure au moins 30 secondes d’engagement. Un plafond commun
à toute l’armée limite les dégâts cumulés selon le temps écoulé. Les PV
et le chronomètre reviennent à leur valeur initiale lorsque le boss rejoint
son point de départ après une fuite. Le cercle de 3,65 m annonce le recul
sans dégâts. La poussée vérifie les obstacles et le NavMesh.

| Monde | Boss | Pouvoir |
|---|---|---|
| Ossia | Ossor | Tornade d’ossements |
| Murka | Frankenstein | Décharge et étourdissement |
| Khepra | Setek | Anneaux de sable et retard de la prochaine attaque |
| Sylva | Varko | Hurlement suivi de frappes accélérées |

Une pièce lâchée par un ennemi reste au sol. Sa fiche apparaît lors du
ramassage. Un sac plein ne consomme pas la pièce. Les PV des compagnons
s’affichent pendant l’engagement. Après la première perte totale, la carte
guide vers Luma puis TELEPORT. La dérogation au verrou de combat est réservée
au premier retour de secours vers la zone sûre.

Les pièces de combat, y compris celles des compagnons morts, se ramassent à
1,50 m du fossoyeur. Toucher une pièce en suspension vise son point au sol
et cherche une position accessible dans ce rayon, y compris après rechargement.
Le joueur doit atteindre la portée de collecte. Les nouveaux restes de compagnon
se placent sur le sol navigable à proximité du décès quand il est disponible.
Chaque pièce prend une place. Avec une seule place et deux pièces proches,
la seconde reste au sol avec le signal **FULL** jusqu’à libération d’une place.
Le ramassage reprend automatiquement à proximité. Les objets jetés à la main
gardent leur délai et la condition de sortie de portée.

## Fonctionnement

- Le laboratoire transfère le rig exact de la créature réanimée à l’armée.
  Au rechargement, il remonte les mêmes pièces sur le rig commun. Les créatures
  partagent les clips, chacune avec un Animator et un graphe de locomotion.
- Les places s’étalent en arcs derrière le joueur et s’écartent pendant la fouille.
  Les passages utilisent une trace des positions déjà traversées par le
  fossoyeur. Le déplacement teste les obstacles par balayage de sphère.
  La séparation locale n’ajoute pas de colliders aux compagnons.
- Le polygone des murs de départ délimite la zone sûre. La poursuite prend fin
  à cette limite ou au-delà de la laisse de la rencontre. Les alliés sont
  rappelés à 7,5 m du fossoyeur et reprennent le combat dans un rayon de 3,2 m
  après le rappel. La recherche de menaces est échantillonnée toutes les 0,16 s.
- Les statistiques calculées par l’inventaire pilotent les dégâts, la vitesse
  et la santé des alliés. L’impact de mêlée intervient à 0,27 s, avec
  vérification de la portée et de la ligne de vue. Les poses utilisent les
  membres présents. Les ennemis affichent leur jauge pendant l’engagement.
- En zone de combat, le fossoyeur attaque automatiquement avec sa pelle,
  même en mouvement ou seul. Il vise l’ennemi visible le plus proche dans un
  arc de 120° devant lui, à 1,5 m au maximum. Il vérifie de nouveau la portée,
  l’angle et les obstacles à l’impact, 0,26 s après le début du geste.
  Le coup inflige 3 dégâts de base toutes les 2 s, sans recul, y compris
  contre les boss. Les boucliers et le plafond des boss s’appliquent.
  Dès qu’une cible est à portée dans cet arc, le fossoyeur interrompt la fouille
  et réserve la pelle au combat, même entre deux coups. La fouille redémarre
  automatiquement une fois le geste terminé et l’arc dégagé si le fossoyeur
  reste immobile près du site. La portée, les dégâts et l’intervalle
  se règlent dans **Army Sector**.
- Les ennemis humanoïdes donnent une pièce de la composition affichée.
  Chaque boss garantit la variante **Legendary** de sa pièce, avec ses accessoires.
  La récompense passe par la révélation habituelle,
  puis par le sac et le dépôt au laboratoire. Un sac plein laisse la pièce
  sur place, y compris au rechargement. Un identifiant par rencontre lie
  le résultat, la récompense et la source consommée.
- À zéro PV, un compagnon quitte l’armée active et rejoint les morts de l’onglet Army. Un seul instantané
  conserve son retrait, la consommation de ses sources et les objets au sol.
  Tirer sans remise parmi les pièces équipées avec 25 % de chances de ne rien
  laisser, 50 % pour une et 25 % pour deux. La récupération au laboratoire
  reste réservée aux anciennes sauvegardes. Après une défaite totale, les
  premières fouilles consommées peuvent servir à reconstruire une équipe.
- La famille majoritaire donne le pouvoir, avec priorité au torse en cas
  d’égalité entre familles dominantes. La proportion de pièces renforce
  l’effet. Le loup griffe à chaque frappe. Sur un tirage de 1 sur 6 par
  attaque, le squelette lance un os, Frankenstein saute et étourdit, la momie
  immobilise. Le plafond de dégâts par frappe vise au moins dix secondes en
  duel à pleine santé. Plusieurs attaquants peuvent conclure plus vite.
- Les entrées des quatre arènes affichent la puissance des compagnons vivants
  et la cible du boss (36, 42, 48 ou 52) sous la forme **30 / 42**. La puissance
  passe du rouge au vert à la cible. La ligne suivante indique **EASY** à partir
  de 125 % de la cible, **NORMAL** à partir de 100 %, **HARD** à partir de 75 %
  et **VERY HARD** en dessous. L’accès aux boss reste libre.
  Les tombeaux comparent les valeurs
  utilisées pour leur ouverture, en puissance ou en nombre de compagnons.
  L’épée du laboratoire identifie la puissance au sol et dans la liste
  des compagnons. Le premier tombeau monumental demande 24 de puissance.
- À 4,1 m ou moins, si les compagnons vivants et hors combat atteignent
  le seuil, les contours du socle et du couvercle passent au doré.
  Les étincelles de découverte suivent le couvercle. Sortir du rayon,
  perdre la puissance nécessaire ou ouvrir la tombe rétablit les contours
  d’origine et arrête l’émission.
- Le retour du fossoyeur près du laboratoire conserve le sac, les monnaies
  et les créatures. Jusqu’à trois compagnons participent à la poussée.
  Pendant l’approche de leur place, les pousseurs ignorent la séparation
  entre alliés et les collisions avec le joueur et le sarcophage visé.
  Ils retrouvent leur déplacement habituel dès la fin de leur affectation.
  Le couvercle et le corps du tombeau reprennent deux pièces séparées dans
  Blender à partir du sarcophage déjà intégré.

Les jauges des PNJ s’orientent après les déplacements et rotations des
combattants. La jauge de boss occupe le haut de la zone sûre tant que le
joueur reste dans l’arène. À la victoire, le reçu du butin déclenche
un délai de 2,2 secondes. La caméra rejoint la porte, le cadenas et les chaînes
tombent, les battants pivotent, puis le suivi du joueur reprend. Pendant ces
3,55 secondes, le contrôleur suspend les déplacements, les fouilles et le
combat. Sous 25 % de vie, le boss alterne progressivement entre son apparence
normale et un rouge vif. Ses attaques se résolvent 25 % plus vite pendant
cette phase. Un rechargement restaure directement le portail ouvert.

Les losanges de fin de jauge sont retirés des alliés et des ennemis. Celui du
fossoyeur reste visible avec un contour noir.

## Réglages de départ

Les valeurs se modifient dans **Army Sector** sur **GameManager**.
Le premier secteur dangereux comporte six nouvelles fouilles. Aucune
excavation ne déclenche de rencontre avec le ver ni de gain associé.

| Rencontre | Santé | Dégâts | Vitesse | Intervalle d’attaque | Pièce |
| --- | ---: | ---: | ---: | ---: | --- |
| Premier Squelette | 16 | 3 | 1,62 | 1,55 s | Tête de Squelette |
| Squelette sauvage | 27 | 5 | 1,85 | 1,30 s | Bras gauche de Squelette |
| Frankenstein corrompu | 58 | 12 | 1,38 | 1,70 s | Torse de Frankenstein |
| Hybride | 69 | 13 | 1,83 | 1,25 s | Bras gauche de Démon |
| Roi des squelettes | 178 | 21 | 1,43 | 1,72 s | Torse de Golem |


## Assets

- [Références 2D](../art-source/interface/army-v1/) de la deuxième livraison.
  Les huit PNG sont classés et importés en sprites. Le HUD emploie les icônes
  de groupe, puissance, crâne de danger, couronne, soin et récupération.
- [Couronne](../art-exports/meshy/skeleton-king-crown/) et
  [ver](../art-exports/meshy/giant-grave-worm/) générés par Meshy pour 30 crédits.
  Blender produit respectivement 1 196 et 4 996 triangles. L’import limite
  l’albédo à 1K et applique QuickOutline à 1,5. Le modèle du ver est conservé hors jeu.
- L’explosion électrique, l’impact étoilé et l’âme reprennent JMO. Les sons
  MagicCombine, CollectPop et Discovery passent par le mixer Brototo.
- Le [lot Meshy](../tools/meshy/army-v1.json) contient aussi le coffre, le
  sarcophage de la nouvelle référence, l’épaulière et le sceptre. Les quatre
  tâches demandent 60 crédits. Le solde relevé après la couronne et le ver
  est de 5 crédits.

## Contrôles des arènes en Play Mode

Scène Main copiée pour les essais, sauvegardes isolées et armées injectées.
Les mesures sont en secondes du chronomètre d’engagement du boss, en temps
de jeu avec accélération du test. Elles proviennent de plusieurs passes
successives et ne représentent pas une campagne complète.

| Boss | Compagnons au départ | Secondes jusqu’à la victoire |
|---|---|---|
| Ossor | 3 | 30,50 |
| Frankenstein | 3 | 30,81 |
| Setek | 5 | 30,06 |
| Varko | 3 | 30,66 |

Chaque victoire a déclenché le pouvoir et le recul. Devant Setek, une
équipe de trois avec un joueur presque immobile a perdu. Le test suivant
a changé à la fois les déplacements et la composition de l’armée.
Les essais ne démontrent donc aucun seuil de victoire garanti.
Les combats avec huit compagnons et le coût sur téléphone restent à mesurer.

## Soin et réanimation

La jauge du fossoyeur apparaît au-dessus de lui dès la première blessure
et disparaît à pleine vie ou à la défaite. À trois coups au plafond de dégâts
ou moins, elle clignote deux fois par seconde. Dans Main, 30 PV de base donnent
60 PV maximum et des coups limités à 5 PV, soit une alerte à 15 PV inclus.

Hors combat, le fossoyeur récupère 10 % de ses PV maximaux par seconde de jeu
en exploration, soit 6 PV par seconde dans Main. La même règle vaut en zone
sûre, sur le pont protégé et en territoire hostile. Un engagement de l’armée
ou un coup de pelle suspend le soin. La réapparition au laboratoire rend
immédiatement tous les PV.

Dans le périmètre sûr de Luma, les alliés vivants gardent leur jauge verte.
Ils récupèrent chaque seconde 1/120 de leurs PV maximaux. Les fractions
s’accumulent pendant la session. Les croix disparaissent une fois la jauge pleine.

La liste `fallen` conserve les dix derniers compagnons morts, sans occuper de
place dans le sac ou dans l’armée active. Au onzième décès, la fiche la plus
ancienne sort de la liste. Une sauvegarde antérieure plus longue conserve ses
dix dernières entrées au chargement. Réanimer un compagnon libère sa fiche.

Dans **Army**, une seule fiche **DEAD** suit les vivants et présente le dernier
mort à l’ouverture. Deux flèches permettent de parcourir les dix derniers morts
en boucle, avec un compteur de position. Elles disparaissent pour un seul mort.
Le bandeau rouge **DEAD X/X** chevauche le haut du portrait. L’épée et la
puissance du compagnon sélectionné occupent la colonne à côté du portrait.
Le total de puissance compte uniquement les vivants.
**REVIVE** propose une vidéo volontaire si une place est disponible et que
MAX est prêt. Quand l’armée est pleine, le bouton désactivé affiche
« army full, buy upgrade to shop » et masque le pictogramme vidéo.
Le rappel de récompense retire cette fiche, rétablit les pièces avec de
nouvelles sources réservées et crée un compagnon vivant à côté du joueur.
Une seconde notification pour la même fiche est ignorée. La consommation des
anciennes sources et les objets au sol restent acquis. Les sauvegardes
antérieures à cette liste ne permettent pas de retrouver les morts déjà effacés.

Les unités Android sont configurées localement. Contrôler sur appareil la publicité
complète, la fermeture sans récompense, une interruption et le retour dans Army.
Vérifier aussi le onzième décès, la reprise et la dernière place disponible.

## Ancienne recette de la mort définitive

Dans une copie isolée de Main, collecter six emplacements différents,
vérifier le retour de la caméra puis créer le compagnon. Provoquer sa perte
avec un tirage donnant deux objets. En Play Mode, après la chute, le groupe
et la sauvegarde contenaient zéro compagnon. La relecture du fichier après
retrait des deux objets de la liste active a restauré les deux objets.
Il reste à éprouver les pertes simultanées et les interruptions sur téléphone.

## Recette et capture historiques avant la mort définitive

Depuis **Main**, démarrer avec une progression neuve. La route de recette
collecte les six premières pièces au radar, les dépose puis remplit la table.
Le portail nord mène au premier Squelette. Le brasier du portail et la
flèche apparaissent automatiquement. En poursuivant vers le nord, les
fouilles du secteur complètent le butin de combat pour une deuxième création.
Le panneau Armée affiche les créatures prêtes, blessées et en récupération.

Les contrôles ont utilisé une sauvegarde isolée. Depuis une partie neuve,
la première fouille a été ramassée à 7,21 s et la première réanimation
confirmée à 63,96 s. Le premier compagnon a traversé le portail, vaincu le
Squelette automatiquement et le fossoyeur a ramassé la tête dans son sac.
La reprise de cette sauvegarde a permis de récolter trois autres pièces,
de les déposer, de réanimer une deuxième créature et de déplacer les deux.
Le test ciblé a laissé le Roi des squelettes vaincre un allié en combat
automatique, avant de vérifier son identité après récupération gratuite. Ce
test a placé le joueur aux points de contrôle de la rencontre et du laboratoire.

Au rechargement, le portail a réapparu ouvert, les deux créatures ont exactement
retrouvé leurs maillages et le premier butin est resté unique.
La compilation des scripts Android a réussi avec et sans le symbole
EverMaker. ADB ne détectait aucun téléphone.

La [vidéo de recette](../Temp-agent/ArmyV1/Monster-Digger-Army-V1.mp4) monte
trois prises Gameplay Recorder depuis la même progression isolée, avec
audio et pointeur de simulation. Le parcours et les deux créations sont
joués dans Main. La dernière prise utilise les points de contrôle du test
de défaite et de récupération.

## Mesures dans l’éditeur

Le test de circulation rejoue sept points de passage sur un aller-retour
entre le laboratoire et le cimetière abandonné. Le recorder et les ennemis
sont désactivés pendant cet échantillon. Le décompte du portail indique
les compagnons déjà au-delà du seuil au demi-tour du joueur. Les appels
de dessin proviennent de UnityStats.

| Compagnons | Images/s moyennes | GPU moyen | Draw calls max. | SetPass max. | GC max./image | Déjà passés au demi-tour |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 251,9 | 0,68 ms | 119 | 45 | 37 667 octets | 1/1 |
| 3 | 300,7 | 0,65 ms | 157 | 63 | 104 123 octets | 3/3 |
| 5 | 285,4 | 0,66 ms | 194 | 77 | 86 905 octets | 5/5 |
| 10 | 256,2 | 0,65 ms | 283 | 101 | 104 923 octets | 10/10 |
| 20 | 233,9 | 0,66 ms | 432 | 146 | 38 959 octets | 17/20 |

Les sept points ont été atteints pour chaque taille de groupe. À vingt,
trois compagnons avaient encore du retard au demi-tour. Le passage en grand
groupe, la lisibilité des combats nombreux et la cible des 60 i/s restent
à mesurer sur appareil. Le tombeau à trois
et les options de récupération payante restent à éprouver dans une partie.
Le retour du fossoyeur rétablit directement le cadrage au laboratoire.
La transition de caméra reste à finir.
