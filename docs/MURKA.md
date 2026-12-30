# Murka, le marécage putride

## Sources et composition

Les six PNG originaux de `temp-dev` sont conservés à l’identique dans
[art-source/environments/swamp](../art-source/environments/swamp/).

| Source | Usage |
| --- | --- |
| [1. Boue](../art-source/environments/swamp/mud.png) | Couche principale de terre brune, zones dégagées |
| [2. Berge humide](../art-source/environments/swamp/wet-bank.png) | Transition peinte entre sol humide et eau |
| [3. Sol envahi](../art-source/environments/swamp/overgrown-ground.png) | Îlots de mousse et de végétation dense |
| [4. Pierres et bois](../art-source/environments/swamp/stone-and-timber.png) | Accents discontinus le long des passages et des ruines |
| [5. Planche de décors](../art-source/environments/swamp/decorations.png) | Mousse, nénuphars, roseaux, bois, ossements et champignons, placés par groupes |
| [6. Vue d’ensemble](../art-source/environments/swamp/layout-reference.png) | Référence pour la disposition et la direction artistique |

Le quai du pont royal débouche sur une rive éclairée. Un passage sinueux
relie les îlots bas à la ruine du nord. Les zones de roseaux et de
champignons sont disposées le long des berges et des bifurcations. Des
dalles et du bois indiquent certains passages sans former une allée
continue. Six nappes d’eau basse séparent les îlots sans interdire de
couper à travers. Les grandes silhouettes réutilisent les roches, arbres,
arches et lanternes du cimetière. La palette privilégie la terre chaude,
les mousses olive et les eaux vertes sous l’éclairage nocturne existant.

Le plateau mesure 1 791 m². Le bord présente une succession de terre peinte,
de végétation et de saillies rocheuses sur une berge en retrait. La surface
visible et les collisions utilisent la même limite. Le raccord sud épouse
le tablier existant. Les cartes de détails sont regroupées par secteur
pour éviter un objet et un collider par élément décoratif.

## Flux de jeu

`Zone03_PutridSwamp` est une scène additive. Le reçu du Roi squelette ouvre
l’accès et la carte. Le chargement commence près du portail royal. Le
barrage provisoire reste en place jusqu’à ce que trois points du raccord
aient un sol physique. Il revient quand la scène est libérée. Le joueur,
l’armée, la caméra et les services restent dans `Main`. Le NavMesh inclut
la surface du marécage au même titre que les sols et ponts existants.

Le niveau d’eau est à 0,13 unité au-dessus du sol plat. L’eau n’a aucun
collider. Les pas du joueur et des compagnons produisent des ronds et des
éclaboussures JMO amortis par des pools bornés. Les effets ne partent pas
au repos. Les grands éléments de décor sont inscrits dans le fondu
d’occultation déjà utilisé par le cimetière.

Six fouilles sèches donnent 80 % de pièces de Frankenstein et 20 % des autres familles. Elles utilisent le détecteur, le sac, les animations
et les reçus de sauvegarde existants. Murka ajoute trois lieux de carte
et son point d’arrivée. La sauvegarde de schéma 7 accepte l’indication
facultative de résidence dans le marais. Une ancienne sauvegarde conserve
son comportement. Frankenstein garde la ruine du nord. Sur une nouvelle partie, il faut vaincre Frankenstein pour découvrir la porte et entrer en Égypte. Les anciennes découvertes restent valides. Trois patrouilleurs de sa famille gardent les berges et le gué.

Le chargement de Murka instancie les six pièces de Frankenstein via ArmyCombat. Le déchargement retire le groupe murka-. Le boss de 290 PV, recommandé à 55 de puissance, combat autour de (-2,4 m, 113,8 m), avec une anticipation de 0,74 s, un rayon de détection de 6,2 m et une poursuite limitée à 7 m. La victoire compte sur la carte et donne la tête et 58 pièces via les reçus `encounter/murka-frankenstein` et `victory/murka-frankenstein`. Le portrait provient de la tête du catalogue.

Le mélange des couches de sol utilise des poids bornés. Les six nappes vertes utilisent la variante _MARSH avec ondulations et bulles intermittentes. La hauteur des éclaboussures est réglée à 32 % dans Murka.

## Reproduction et recette

**Tools / Monster Digger / Install Murka swamp** génère la scène et relie
les six fouilles, la destination du pont et le catalogue existant. Conserver
la forme d’arrivée et la continuité avec le tablier lors des itérations.
Le sol peint compte 5 814 triangles. La surface physique séparée en compte
38. Les cinq textures de production sont importées en 1K. Le sol échantillonne
des motifs carrés de 3,4 m dans le repère du monde, avec filtrage
anisotrope. Les poids de mélange contrôlent les transitions de surface.

La recette Unity part de `Main` avec des sauvegardes isolées. Le portail
reste fermé et la scène absente sans le reçu du Roi. Après victoire, le
NavMesh guide le joueur du portail jusqu’à l’arrivée à Murka puis dans l’eau.
Les compagnons et le joueur produisent les effets de pas. La première
fouille de Murka est restaurée sans doublon après déchargement et relance.
La relance replace trois compagnons à l’arrivée. Le voyage depuis Luma
recharge les deux scènes additives avant de déplacer le groupe. La recette
des anciens chemins et cavités d’Ossia reste au vert.

La vue de gué avec trois compagnons affiche une médiane de 200 appels de
rendu et 144 841 triangles sur 15 échantillons de l’éditeur. Les scripts
Player Android standard et EverMaker compilent. Les deux matériaux de
surface et leurs shaders ont été compilés dans un bundle Android. Les
temps d’image et l’occupation mémoire sur téléphone restent à mesurer.
Les captures [du quai](../Temp-agent/Murka/arrival.png) et
[du gué](../Temp-agent/Murka/wading.png) montrent la projection de sol finale.


## Cour de Frankenstein

Le centre de la cour et la porte nord partagent la même abscisse.
Les quatre bobines encadrent une plateforme en cuivre et fer marquée
d’un éclair. Le sol conserve son collider et les plantes sont écartées du
disque de combat. Les arbres morts et les rochers qui prolongent les berges
sont des variantes des modèles du cimetière. Les ouvertures des deux ponts
restent dégagées. La cour, les nouveaux coffres et les deux cercueils sont
installés par `ArenaAuthoring.Bake` après la génération du marécage.

La défaite de Frankenstein révèle la porte en ruine sans exiger d’approche
supplémentaire. Une ancienne sauvegarde qui connaissait déjà cette porte
conserve son accès. Les tombes Marsh light et East shore sont placées
respectivement en (−13,3 m, 104,7 m) et (18,65 m, 103,7 m) pour dégager
les indications de puissance devant le couvercle.

Dans l’eau du marais, le soin automatique est suspendu et les coups de pelle sont espacés de 3 secondes au lieu de 2.
