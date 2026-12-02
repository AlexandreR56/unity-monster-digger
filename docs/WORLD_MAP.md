# Carte du monde et exploration

Dans **Main**, le troisième raccourci ouvre la carte en portrait. Le bouton
de visée recentre sur le fossoyeur. Glisser pour déplacer la carte, pincer
pour zoomer, toucher un territoire pour afficher sa fiche. La molette
fonctionne aussi dans l’éditeur. La carte suspend le jeu avec la pause Brototo.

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

## Accès et progression

- Le cimetière sécurisé est accessible au départ. Le cimetière abandonné
  reprend l’état persistant du portail nord. Le raccourci réagit après
  l’ouverture du portail. Au premier affichage suivant, le brouillard
  se retire et le cadenas disparaît.
- Les six autres territoires restent des aperçus. Les voisins accessibles
  rendent leur silhouette plus lisible et permettent de consulter
  l’aperçu du boss. Une sélection ne déplace jamais le joueur vers eux.
- Les marqueurs du laboratoire, du portail nord, du Roi des squelettes,
  du tombeau et du portail de voyage du vieux cimetière utilisent leurs
  positions dans Main. La projection est schématique et suit les
  coordonnées du joueur dans son secteur. Les coffres, vendeurs et
  portails futurs pourront être ajoutés au catalogue avec leurs positions.
- Le cimetière sécurisé compte les six emplacements anatomiques découverts
  et le portail nord. Le cimetière abandonné compte ses six emplacements
  de fouille, son portail de voyage, son boss et son tombeau. À 100 %,
  la couronne apparaît et la récompense peut être réclamée une fois.
  Elle est déposée près du laboratoire. Les récompenses actuelles
  reprennent deux pièces du catalogue anatomique existant.
- Le laboratoire devient une destination permanente après l’ouverture
  du portail nord. Dans le vieux cimetière, s’approcher du marqueur
  de voyage active la destination. Le voyage est gratuit, indisponible
  en combat, et rassemble les compagnons actifs à l’arrivée.
- Brototo enregistre les découvertes et les animations vues dans le schéma
  5. Les ouvertures, les résultats des rencontres et les récompenses
  restent liés aux identifiants déjà utilisés dans la sauvegarde. La
  complétion est recalculée depuis ces faits. Une sauvegarde de schéma
  1 à 4 utilise sa progression existante.

**Tools → Monster Digger → Install World Map** raccorde les assets et le
HUD dans Main. Les textes, positions et objectifs se règlent ensuite
dans le catalogue. Le troisième secteur physique historique reste fermé
et les six secteurs futurs sont uniquement représentés sur la carte.

## Vérifications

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
