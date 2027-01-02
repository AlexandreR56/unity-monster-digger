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
Les rencontres ordinaires incluent aussi au moins un duo et un trio par monde hostile.
Les patrouilles choisissent des destinations proches accessibles, avec des
pauses de durée variable. Le point d’exclamation jaune à contour noir indique la détection.

## Difficulté de campagne

Les PV et dégâts viennent directement de la rencontre. Les valeurs ordinaires
excluent les escortes. Le nombre de compagnons est un repère de conception.
La puissance affichée reste indicative. Aucun minimum de temps de combat.

| Monde | PV ordinaires | Dégâts ordinaires | Boss | PV | Dégâts | Puissance visée | Équipe |
|---|---:|---:|---|---:|---:|---:|---:|
| Ossia | 45–75 | 3–5 | Ossor | 180 | 6 | 36 | 3 |
| Murka | 80–120 | 5–7 | Frankenstein | 290 | 8 | 55 | 3–4 |
| Khepra | 125–185 | 6–9 | Setek | 460 | 11 | 80 | 4–5 |
| Sylva | 190–280 | 8–12 | Varko | 700 | 14 | 115 | 5–6 |
| Ignis | 290–420 | 10–15 | Azrak | 1 050 | 17 | 160 | 6–7 |

Pour le futur monde 7, cible de 430–600 PV ordinaires, 1 500 PV de boss,
210 de puissance et 7–8 compagnons. Ce monde reste à créer.

Le boss retrouve ses PV de départ une fois revenu chez lui. Son cercle
annonce une onde qui blesse les cibles à portée et en vue, y compris le
joueur sans aggro. Les compagnons sont repoussés. Ossor inflige 3 dégâts
à 3,15 m, Frankenstein 5 à 3,40 m et étourdit les alliés 0,9 s, Setek 7
à 3,65 m et retarde la frappe des alliés de 1,4 s, Varko 8 à 3,75 m et
accélère ses attaques pendant 3,5 s. Azrak inflige 10 dégâts à 4 m et
enflamme le joueur touché selon les règles de la lave. Les boss résistent
aux interruptions des compagnons. Les groupes combinent un premier garde
plus résistant et, dans les trios, un second plus rapide.

Les pièces obtenues en fouille, sur un ennemi, dans un coffre, un tombeau ou
en complétant la carte gagnent un bonus à partir de Murka. Par monde au-delà
d’Ossia, chaque pièce gagne 2 PV, le torse 4 PV et chaque bras 2 de puissance.
La tête et le torse gagnent chacun 1 de puissance tous les deux mondes.
Un corps complet gagne donc respectivement 4, 10, 14 ou 20 de puissance
et 14, 28, 42 ou 56 PV. La rareté reste indépendante. Le suffixe de monde
suit celui de rareté dans la sauvegarde, par exemple `skeleton.torso#Epic@4`.
Les anciens identifiants conservent leurs statistiques. Les offres du labo
et du marchand gardent leurs valeurs de base. La table montre la puissance
et les PV sur les pièces disponibles et les trie par ces deux valeurs
après le premier assemblage.

| Monde | Boss | Pouvoir |
|---|---|---|
| Ossia | Ossor | Tornade d’ossements |
| Murka | Frankenstein | Décharge et étourdissement |
| Khepra | Setek | Anneaux de sable et retard de la prochaine attaque |
| Sylva | Varko | Hurlement suivi de frappes accélérées |
| Ignis | Azrak | Spirale de feu et brûlure |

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
  contre les boss. Les boucliers réduisent les dégâts.
  Dès qu’une cible est à portée dans cet arc, le fossoyeur interrompt la fouille
  et réserve la pelle au combat, même entre deux coups. La fouille redémarre
  automatiquement une fois le geste terminé et l’arc dégagé si le fossoyeur
  reste immobile près du site. La portée, les dégâts et l’intervalle
  se règlent dans **Army Sector**.
- Avec des compagnons en état de combattre, chaque adversaire vise un compagnon
  avant de recevoir le premier coup de pelle. À cet impact, il a une chance sur
  quatre de prendre le joueur pour cible. Le résultat reste propre à cet ennemi
  jusqu’à la fin de la poursuite. Seul, le fossoyeur peut toujours être attaqué.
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
  immobilise. Les frappes des compagnons infligent 73 % de leur puissance
  arrondis, avec un minimum de 2 avant bouclier.
- Les entrées des cinq arènes affichent la puissance des compagnons vivants
  et la cible du boss sous la forme **30 / 36**. La puissance
  passe du rouge au vert à la cible. La ligne suivante indique **EASY** à partir
  de 125 % de la cible, **NORMAL** à partir de 100 %, **HARD** à partir de 75 %
  et **VERY HARD** en dessous. Ces valeurs ne verrouillent pas les arènes. Le pont d’Azrak coûte 50 pièces.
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

### Réouverture des tombeaux

La première ouverture conserve les récompenses prévues dans la scène.
Quand la dernière pièce entre dans le sac, le couvercle revient en 0,75 s.
Un sac plein laisse la pièce au sol et la tombe ouverte. La plaque au sol
affiche le temps restant et le prochain seuil à moins de 4,1 m. Chaque
tombe attend entre 60 et 180 secondes, même si le jeu est fermé.

Après n ouvertures entièrement ramassées, la puissance requise augmente
de 20 % du seuil initial par ouverture, avec arrondi du total au supérieur.
Le seuil de 24 passe à 29, puis à 34. Chaque pièce a une probabilité de
promotion de 10 % × n, plafonnée à 100 %. Après chaque promotion réussie,
la probabilité est divisée par deux pour le palier suivant du même tirage,
jusqu’à Legendary. Les deux coefficients se règlent dans ArmySector.

Chaque cycle conserve ses propres sources d’inventaire. La première ouverture
garde les identifiants de carte et les suivantes ajoutent `/repeat/n`. Le
premier reçu du lot porte l’échéance UTC, enregistrée avec le dernier ramassage.
Une ancienne tombe déjà vidée démarre son premier décompte au chargement.
L’interstitiel `tomb_open` suit le délai partagé de trois minutes à chaque
ouverture réussie, une seule fois pour tout le lot.

### Jauges des PNJ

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
| Premier Squelette | 45 | 3 | 1,62 | 1,52 s | Tête de Squelette |
| Squelette sauvage | 55 | 4 | 1,75 | 1,48 s | Bras gauche de Squelette |
| Frankenstein corrompu | 60 | 4 | 1,54 | 1,58 s | Torse de Squelette |
| Hybride | 75 | 5 | 1,56 | 1,46 s | Bras gauche de Guerrier violet |
| Gardien du coffre | 62 | 4 | 1,83 | 1,68 s | Bras droit de Pirate |
| Roi des squelettes | 180 | 6 | 1,43 | 1,95 s | Torse légendaire de Squelette |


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

## Essais isolés après rééquilibrage

Copie de Main en Play Mode, équipes injectées à pleine vie, joueur immobile
à 3,1 m du boss, deux escortes présentes. Combat et locomotion avancés par
pas de 0,04 s, sans trajet d’approche, streaming ni placement automatique des
gardes sur le NavMesh. Les durées portent sur le boss, hors fin des gardes.
Le temps de la pelle ne progresse pas comme dans une partie en temps réel.

Avec trois squelettes communs de puissance totale 36 et la même graine par
arène, Ossor tombe en 13 s avec deux survivants. À la perte du dernier
compagnon, Frankenstein conserve 137 PV, Setek 415, Varko 664 et Azrak
1 023. Cette première passe ne comprenait pas la brûlure d’Azrak.

Trois essais par arène avec les graines 777 à 779, les pièces communes du
monde d’origine de chaque famille et quelques pièces rares pour atteindre la
puissance cible. La brûlure d’Azrak est active sur cette passe. Les quinze
essais se terminent par la mort du boss.

| Monde | Composition | Puissance | Durée | Survivants | PV joueur sur 60 |
|---|---|---:|---:|---:|---:|
| Ossia | 3 squelettes | 36 | 10,4–13 s | 2 | 54–57 |
| Murka | 1 squelette, 2 Frankenstein | 56 | 14,7–16,1 s | 3 | 50 |
| Khepra | 1 squelette, 2 Frankenstein, 1 momie | 80 | 17,2–24,5 s | 1–4 | 39–46 |
| Sylva | 2 Frankenstein, 2 momies, 1 loup | 115 | 15,8–16,9 s | 3–4 | 44 |
| Ignis | 1 Frankenstein, 2 momies, 1 loup, 2 Cendrés | 160 | 15,6 s | 4–5 | 24 |

Avec les deux pièces rares du squelette revenues en commun à Khepra,
l’équipe de puissance 78 perd deux fois sur trois. Cet échantillon ne
permet pas de prédire un taux de victoire. Surveiller en particulier le
coût des pertes à Khepra et le délai des places de [Command](MERCHANT_V1.md#command).

Une passe de régression a vérifié les cinq retours rapides en arène. Même
si le joueur revient avant le boss, celui-ci récupère tous ses PV à son
point de départ et annule son onde. Chaque reçu de victoire refuse une
deuxième attribution du butin.

La vérification de butin couvre les 40 rencontres et 32 escortes. Après
victoire sur chacun des cinq boss, relecture des cinq objets légendaires au
sol depuis une sauvegarde isolée, avec reconstruction des variantes.
Une pièce épique avec et sans suffixe de monde a aussi été comparée après
vidage du cache. La partie complète, les retours au labo et l’économie
sur la durée restent à mesurer sur téléphone.

## Archives des arènes en Play Mode avant le rééquilibrage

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
et disparaît à pleine vie ou à la défaite. À 25 % des PV ou moins, elle
clignote deux fois par seconde. Dans Main, 30 PV de base donnent 60 PV maximum
et une alerte à 15 PV inclus.

Hors combat, le fossoyeur récupère 5 % de ses PV maximaux par seconde,
soit 3 PV dans Main. La limite est de 45 PV hors de la zone sûre et de 60 PV
dans celle-ci. Sortir à pleine vie conserve les 60 PV. Un engagement de l’armée,
un coup de pelle ou une brûlure suspend le soin. La réapparition au laboratoire
rend immédiatement tous les PV.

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

## Lecture des impacts

La pose de contact est calée sur les dégâts à 270 ms pour une frappe de
580 ms, hors anticipation supplémentaire et accélération des boss.
Le bassin avance au maximum de 23 cm pendant la frappe de mêlée.
Seul le squelette animé bouge. Le buste réagit selon la provenance du
coup pendant 210 ms en garde ou en attaque, avec une amplitude réduite
pour un boss. Le son du tir accompagne le départ du projectile
depuis la main. Les petites jauges des combattants gardent la portion
perdue en or pendant 110 ms puis la résorbent à 2,4 barres par seconde.

### Gestes des combattants

Les adversaires et compagnons utilisent les mêmes poses pilotées par
`CreatureLocomotion.Strikes.cs`. Le bras actif détermine le geste.
La famille dominante garde la responsabilité du pouvoir. Après une
attaque de mêlée terminée, les bras alternent si les deux sont utilisables.
Un bouclier reste en garde si l’autre bras est disponible. Un corps sans bras
frappe du buste. Les interruptions libèrent les appuis et conservent le délai
de frappe déjà engagé.

| Bras | Mouvement |
| --- | --- |
| Squelette | Direct |
| Guerrier violet | Taille à l’épée ou garde au bouclier |
| Pirate | Tir du pistolet ou pointe de dague si la mêlée est active |
| Frankenstein | Poing levé, saut écrasant lors du spécial de mêlée |
| Momie | Bras tendu vers la cible |
| Loup-garou | Balayage des griffes |
| Golem et Garde infernal | Coup lourd puis frappe des deux bras si les deux sont lourds |
| Démon et Azrak | Crochet |
| Cendré | Uppercut |

Le pistolet part à 75 ms et le lancer d’os à 125 ms du début du geste,
après l’éventuel avertissement. La durée du vol s’ajuste au temps restant
avant l’impact. Le déclenchement des dégâts appartient toujours à
`ArmyCombat`. Un tir interrompu après le départ peut finir sa trajectoire
visuelle sans infliger de dégâts.

Les créatures bipèdes compensent le déplacement du bassin par la flexion
des jambes et un pas du côté actif. Les griffes et lames réutilisent les
traînées de `StrikeEffects`, orientées selon la direction du coup.
À contrôler dans Main sur une créature mixte, une créature incomplète,
un tireur et une mêlée de groupe avec un boss. Vérifier les appuis,
les transitions après interruption et le coût sur téléphone.

## Retour des adversaires et revanches

Une victoire ordinaire sur un adversaire principal fixe une échéance UTC
aléatoire de 4 à 9 minutes. Les anciennes victoires sans échéance sont
éligibles immédiatement. Le retour effectif se fait en exploration, dans
le monde courant, hors fouille, combat et zone sûre. Une seule apparition
est permise à la fois, puis les suivantes sont espacées de 14 à 32 secondes
dans ce monde. La cible simultanée est de 40 % des adversaires principaux
déjà vaincus, arrondie au plus proche avec un minimum de un. Les escortes
et les boss sont exclus de ce tirage.

`ArmyCombat.Returns` tire un lieu éligible au hasard et cherche un emplacement
sur le NavMesh à proximité. Les contrôles portent sur le volume visible par
la caméra, les 9 m autour du joueur, le cône frontal jusqu’à 16 m, la distance
aux alliés et ennemis, la lave, les arènes et les surfaces autorisées.
En cas de refus, la tentative suivante est différée. Un adversaire initialement
fixe a 55 % de chances de recevoir une petite patrouille.

Les six boss reviennent exclusivement sur demande. Après la chute ou la
relecture de la victoire, une dalle **Respawn Boss** remplace la puissance
recommandée à l’entrée. Un arrêt de 1,5 s hors combat relance gratuitement
la présentation puis le boss seul à pleine vie. Le départ annule la charge.
Aucune vidéo ni dépense. La première victoire et les portails restent acquis.

Les champs facultatifs `returnAfterUtc` et `rematchWins` du butin initial
suivent les retours dans la sauvegarde existante. Les revanches font progresser
le journal et les compagnons sans créer de seconde pièce. Le portefeuille
attribue 25 % de l’or initial arrondi, avec un reçu par numéro de revanche.
La relecture reprend le dernier versement interrompu. Les placements,
patrouilles et affrontements en cours sont temporaires. Après déchargement,
un boss déjà vaincu se redemande sur sa dalle. Les réglages de délai,
densité, distance minimale et prime sont dans `ArmySector`.
