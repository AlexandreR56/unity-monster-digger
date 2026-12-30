# Carte du monde et exploration

Dans **Main**, le troisième raccourci ouvre la carte en portrait.
Glisser pour déplacer la carte, pincer
pour zoomer, toucher un territoire pour afficher sa fiche. La molette
fonctionne aussi dans l’éditeur. La carte suspend le jeu avec la pause Brototo.
La fiche conserve le portrait, le nom doré et le pourcentage entre
parenthèses. Le bouton vert **TELEPORT** sous le nom reste désactivé
quand le voyage est indisponible. En combat, il affiche **IN COMBAT** sauf
si le retour de secours est disponible. La croix et le bandeau violet
**CLOSE** permettent de reprendre le combat. Un appui sur ces boutons ou
sur **TELEPORT** reste valide si le doigt bouge et se relève sur le même bouton.

## Tester les portes

Dans Main, sélectionner **GameManager → Gravedigger Exploration → World Testing → Unlock All Gates**.
En Play Mode, les portes entre territoires s’ouvrent et la carte accepte les six
destinations jouables. Les sept ponts internes à Ignis restent payants. Le pont
de sortie vers le monde 7 conserve sa barrière de fin.
Le retour aux verrous normaux attend la zone sûre pour ne pas enfermer le
joueur. Les victoires et la position de reprise ne sont pas attribuées par
la case. Les objets ramassés, les dépenses et les vrais combats continuent
de compter. Le champ est exclu des builds.

## Boussole et trésors

La mini-carte circulaire en haut à gauche reste orientée au nord (+Z).
Son diamètre au repos vaut 30 % du petit côté. Le fond est à 50 % d’opacité.
La bordure indépendante de 768 px garde le contour lisse sans augmenter
les échantillons de navigation. Le N blanc reprend la police du sac. Les
repères et le joueur mesurent respectivement 46,5 et 67,5 unités sur la
mini-carte et 78 et 135 unités sur la carte de voyage, avant mise à l’échelle.
Les points d’interrogation utilisent une taille de police de 40.
Dans Luma, le libellé doré **SHOP** (taille 30, contour noir de 0,50) apparaît
dès que l’échoppe est débloquée. Il suit la position du bâtiment en vue réduite et
agrandie, y compris si le joueur n’a pas encore visité le comptoir.
Un toucher agrandit ou replie la carte. Le terrain provient du NavMesh
actif, échantillonné sur plusieurs images. Les cellules visitées sont
enregistrées sous `field/<territoire>/<cellule>`. Un point d’interrogation
devient un pictogramme quand le lieu est découvert. Le menu du bas conserve
la carte de voyage au troisième emplacement et les réglages au quatrième.

| Zone | Coffres ajoutés | Coffres au total | Cercueils ajoutés | Force requise pour les nouveaux cercueils |
|---|---|---|---|---|
| Luma | 3 | 3 | 1 | 8 |
| Ossia | 1 | 3 | 1 | 19 |
| Murka | 3 | 3 | 2 | 25 et 28 |
| Khepra | 2 | 3 | 1 | 32 |
| Sylva | 1 | 3 | 2 | 36 et 45 |
| Ignis | 6 | 6 | 0 | — |

Les vingt et un coffres utilisent une boîte de collision indépendante du couvercle.
Les gardes protègent les abords. La proximité suffit pour ouvrir un coffre,
y compris en solo. Les pièces utilisent le pool du portefeuille et retombent
en couronne avant de rejoindre le compteur. Le paiement précède l’animation.

Les gains des dix coffres supplémentaires vont de 8 à 52 pièces. Seul le
coffre gardé d’origine ouvre la boutique. Les sept cercueils remettent
chacun une pièce du guerrier squelette violet. Les nouveaux repères sont
facultatifs et ne modifient pas les pourcentages des anciennes parties.
Les reçus du portefeuille et les objets de fouille portent des identifiants
distincts dans `trails/`. Garder ces identifiants si les décors changent de nom.

## Composition Unity

[WorldMapCatalog.asset](../Assets/MonsterDigger/Art/UI/WorldMap/WorldMapCatalog.asset)
définit les huit territoires, leurs coordonnées, leurs connexions et leurs
objectifs. [World Territory.prefab](../Assets/MonsterDigger/Art/UI/WorldMap/World%20Territory.prefab)
compose chaque miniature, son brouillard, son cadenas, son aperçu du boss, sa
progression et ses marqueurs à partir des données. Chaque chemin ou pont
est un élément indépendant qui suit une liaison du catalogue.

Le ciel nocturne, les étoiles, les brumes d’arrière-plan, les chemins, les
biomes et les marqueurs sont dessinés par couches. Les sprites de terrain et
de boss ont leurs atlas. La présentation de la carte se charge à sa première
ouverture. [Illustrations originales](../art-source/interface/world-map/)

## Noms affichés

Les noms propres restent identiques dans toutes les langues. Les identifiants
des territoires et des rencontres restent ceux de la sauvegarde.

| Territoire | Carte | Boss |
| --- | --- | --- |
| Cimetière sécurisé | Luma | — |
| Cimetière abandonné | Ossia | Ossor |
| Marais putride | Murka | Frankenstein |
| Nécropole antique | Khepra | Setek |
| Forêt maudite | Sylva | Varko |
| Terres infernales | Ignis | Azrak |
| Ruines des Titans | Titanor | Koro |
| Royaume des morts | Noctis | Morven |

Les repères de trésor utilisent les pictogrammes du catalogue lorsqu’ils sont disponibles.
Les étoiles du ciel sont décoratives.

## Accès et progression

- Le cimetière sécurisé est accessible au départ. Le cimetière abandonné
  reprend l’état persistant du portail nord. Le raccourci réagit après
  l’ouverture du portail. Au premier affichage suivant, le brouillard
  se retire et le cadenas disparaît.
- Murka s’ouvre avec le reçu du Roi squelette. Découvrir l’arrivée du pont
  dans le marais active sa destination de voyage. Murka comptabilise trois
  lieux, six types de pièces déterrées et la victoire sur Frankenstein. [Murka](MURKA.md)
- [Khepra](KHEPRA.md) se déverrouille à la porte en ruine de Murka après la victoire sur Frankenstein. Les découvertes antérieures restent valides. La carte compte six emplacements anatomiques, l’arrivée, l’oasis, le tombeau, le coffre et Setek.
- Sylva devient accessible après Setek. La victoire sur Varko ouvre [Ignis](IGNIS.md). Le voyage mène au sud, sur le plateau A. Les sept ponts passent du rouge au vert à mesure des réparations. La progression compte les ponts, les six coffres, les six emplacements anatomiques et Azrak.
- Les deux derniers territoires restent des aperçus. Les portraits des boss
  gardent leurs couleurs sur la carte et dans la fiche de chaque zone.
  Le brouillard et le cadenas indiquent les territoires verrouillés. Une sélection ne déplace jamais le joueur vers eux.
- Les marqueurs du laboratoire, du portail nord, du Roi des squelettes,
  et du portail de voyage du vieux cimetière utilisent leurs
  positions dans Main. La projection est schématique et suit les
  coordonnées du joueur dans son secteur. Les vendeurs et
  portails futurs pourront être ajoutés au catalogue avec leurs positions.
- Le cimetière sécurisé compte les six emplacements anatomiques découverts
  et le portail nord. Ossia compte six types de pièces anatomiques
  découverts en fouille, son portail de voyage, son boss, son tombeau et
  ses deux coffres d’origine. Le calcul arrondit à l’entier inférieur. À 100 %,
  la couronne apparaît. Sélectionner la zone attribue automatiquement sa récompense unique.
  Elle est déposée près du laboratoire. Les récompenses actuelles
  reprennent des pièces du catalogue anatomique existant.
- Le laboratoire devient une destination permanente après l’ouverture
  du portail nord. Dans le vieux cimetière, s’approcher du marqueur
  de voyage active la destination. Le voyage est gratuit, indisponible
  en combat, et rassemble les compagnons actifs à l’arrivée. Le premier
  retour de secours vers Luma après perte de toute l’armée fait exception.
  Le tutoriel guide le joueur vers la carte, la zone sûre puis TELEPORT.
  Il se termine après un déplacement réussi.
- Brototo enregistre les découvertes et les animations vues dans le schéma
  5. Les ouvertures, les résultats des rencontres et les récompenses
  restent liés aux identifiants déjà utilisés dans la sauvegarde. La
  complétion est recalculée depuis ces faits. Une sauvegarde de schéma
  1 à 4 utilise sa progression existante.

**Tools → Monster Digger → Install World Map** raccorde les assets et le
HUD dans Main. Les textes, positions et objectifs se règlent ensuite
dans le catalogue. Le troisième secteur physique historique reste fermé.

## Vérifications

Recette tactile à faire devant Frankenstein, avec un compagnon encore en combat.
Ouvrir la carte, sélectionner la zone sûre et vérifier que **IN COMBAT** apparaît.
Fermer avec **CLOSE** en décalant légèrement le doigt sur le bouton et vérifier
que le combat reprend. Répéter avec la croix. Après avoir semé les ennemis,
rouvrir la carte, déplacer et zoomer la vue, choisir la zone sûre et vérifier
que **TELEPORT** accepte le même geste. Vérifier aussi le premier retour
guidé après perte de toute l’armée.

Dans l’éditeur, une sauvegarde isolée a servi à contrôler l’ouverture et la
fermeture du menu, le pincement à deux pointeurs simulés, le retrait du
brouillard après activation du portail et l’absence de destination pour
les régions à venir. Le voyage a rejoint le marqueur du cimetière,
l’activation a été écrite dans la sauvegarde et un ennemi engagé a bloqué
le voyage suivant. Un état à 100 % a donné une récompense au laboratoire.
Une deuxième demande a été rejetée. Le fichier sauvegardé au schéma 5
contient une seule récompense et sa somme de contrôle a été vérifiée.
Les scripts Player Android compilent avec et sans EverMaker.

La recette tactile et le profilage à 60 i/s sur téléphone restent à faire.
[Avant ouverture du portail](../Temp-agent/WorldMap/Map-Locked.png) ·
[Après la révélation](../Temp-agent/WorldMap/Map-Accessible.png)

## Contrôle des coffres en Play Mode

Dans une copie de Main avec les quatre scènes additives chargées pour
le test, sans compagnon ni défaite de garde, placer le joueur à 1,52 m de
chaque coffre et appeler deux fois le traitement de proximité. Sur les
15 identifiants distincts, chaque boîte de collision était active et le
portefeuille isolé a reçu exactement le montant configuré. Un essai
supplémentaire de marche dirigée à travers Hollow dans Luma a arrêté le
joueur à 0,66 m du centre. Le parcours à pied entre les 15 coffres reste
à vérifier dans une partie normale.
