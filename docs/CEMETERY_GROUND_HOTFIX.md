# Hotfix P0 · sol et bordures du cimetière

La capture `MonsterDigger_Main_2026-12-04_14-54-11-460_0d6af1.mp4` montre les
coupes dans l’herbe vers 15 s, le passage sur fond abyssal vers 19 s et le
raccord du portail vers 27 s. La première sonde Play Mode sur `Main` a
trouvé un vide dans le rendu à **380 des 588 positions** où le collider du
sol supportait pourtant le joueur près de la clôture.

## Cause et correction

Le générateur copiait le Terrain peint de 230 unités et découpait ses trous
dans les 32 × 32 cellules du relief existant. Une cellule mesurait 7,1875
unités. Le rendu supprimait ou conservait la cellule entière selon son centre,
alors que le collider, la navigation et la falaise utilisaient le contour
continu de l’enceinte. Le tablier était physiquement raccordé et les dalles
rectangulaires ajoutées côté portail restaient isolées dans la découpe.

- `Zone02BlockoutAuthoring.cs` dérive le sol de la zone sûre, son collider
  et la tête de la falaise du même contour. Le rebord de 0,65 unité porte les
  pieds des clôtures. Le masque à 1 024 × 1 024 cellules conserve toutes
  celles qui peuvent toucher l’emprise physique. La peinture originale, son
  échelle et les positions de l’enceinte restent celles du Terrain de Main.
- `Main.unity`, `Safe Cemetery Terrain.asset`, `safe-ground.asset` et
  `safe-cliff.asset` ont été régénérés. Le menu
  **Tools → Monster Digger → Install Zone 02 blockout** applique aussi
  ces corrections à la scène existante. Il ajoute au tablier un fond en bois sous les planches, sans nouveau collider.
- `Zone02Iteration02Authoring.cs` conserve les ancrages latéraux existants
  et retire les deux dalles rectangulaires du parcours de génération. Le
  Terrain de la zone sûre et le sol de la zone 2 rejoignent le tablier conservé.
- `CemeteryTerritoryStreaming.cs` et `GravediggerExploration.cs` vérifient
  les surfaces de fouille avant la révélation et le creusement.
  Le tablier est distingué des deux plateaux. Les pièces déjà déterrées
  gardent leur fonctionnement de collecte.
- Le sol de la zone 2 partage son maillage de rendu et de collision. Le
  fond violet et ses couches restent sous le jeu. La logique de portail,
  d’armées, de sauvegarde et de chargement est conservée.

## Contrôles

| Contrôle | Résultat |
| --- | --- |
| Reproduction en Play Mode dans Main | 380 positions dans les trous de rendu sur 588 positions ayant un support de marche |
| Régénération et contrôle géométrique de Main | 0 trou sur ces 588 positions. Les 588 points sondés sur le tracé des clôtures disposent aussi d’un sol visible |
| Jonction du pont | 639 sur 639 échantillons avec support physique et visible entre Z 16 et 23 |
| NavMesh avec les colliders des deux scènes | Aucun chemin complet à travers le portail fermé. Chemin complet jusqu’en zone 2 lorsque les deux barrières de passage sont libérées |
| Zone 2 | Maillage commun pour rendu et collisions. Les 18 emplacements des rencontres, fouilles et coffres sont sur le plateau |
| Fond abyssal | Aucun collider dans sa hiérarchie |

La première fouille de la zone 2 était hors du plateau en `(3,6 / 23)`.
Elle est désormais en `(5 / 26,3)`. Son identifiant et sa récompense sont
conservés. Le correctif ne change pas le format de sauvegarde.

Les images de l’ancien enregistrement et les vues portrait de contrôle
sont disponibles localement dans `Temp-agent/Zone02GroundHotfix`.
La recette manuelle reste à faire sur la version corrigée, notamment le
longeage des clôtures, la traversée avec l’armée, le redémarrage, la boucle
du laboratoire et Android.
