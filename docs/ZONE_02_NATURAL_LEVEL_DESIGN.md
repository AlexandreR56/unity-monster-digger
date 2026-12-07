# Composition du Cimetière abandonné

L'allée principale mène du pont nord à la place funéraire, puis au mausolée.
Quatre embranchements desservent les tombes basses, le cimetière des guerriers,
le coffre gardé et la crypte. Les allées restent des repères peints sur un sol
continu. Les combats, la fouille et les interactions utilisent leurs règles
existantes. [Cahier des charges](ZONE_02_NATURAL_LEVEL_DESIGN_BRIEF.md)

## Terrain, décor et reconstruction

- Le plateau conserve ses deux jonctions de pont. Quarante points dessinent
  les avancées et les renfoncements. Les strates de la falaise, les prises de
  roche, les clôtures effondrées et les verges peintes rendent la rupture de
  terrain lisible. Des colliders simples suivent le rebord. Les petites
  pierres, feuilles et zones de mousse utilisent une seule maille de détails
  avec l'atlas existant.
- L'allée a des bords fondus et une largeur variable. Les dalles s'élargissent
  autour de la statue et à l'approche royale. Les passages secondaires en
  terre tassée se terminent aux lieux qu'ils desservent. Les tombes, braseros,
  arbres, bougies et pièces de clôture proviennent du kit de la zone.
- La [scène additive](../Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity),
  les meshes de plateau et de falaise dans `Zone02Blockout` et les
  [assets locaux](../Assets/MonsterDigger/Art/Cemetery/Zone02/Natural)
  portent les changements. Le [générateur](../Assets/MonsterDigger/Editor/Zone02NaturalAuthoring.cs)
  remplace son propre groupe de composition, réutilise les GUID des meshes
  et conserve les interactions hors du groupe. Dans Unity, lancer
  **Tools → Monster Digger → Compose natural Zone 02** pour le régénérer.
- Le masquage de la caméra enregistre les grands décors au chargement du
  cimetière. Il rétablit leur état au déchargement. Le portail royal et son
  arrêt provisoire restent raccordés au terrain. [Mausolée royal](ROYAL_MAUSOLEUM.md)

## Captures et mesures

Les captures locales sont dans `Temp-agent/Zone02NaturalComparison`, sous
`avant` et `apres`. Les deux séries utilisent les mêmes sept cadrages
dont six en portrait avec le cadrage du joueur. Les menus **Capture Zone 02
before composition** et **Capture Zone 02 after composition** enregistrent
les vues et l'inventaire de géométrie.

| Mesure d'édition | Avant | Après |
| --- | ---: | ---: |
| Surface du plateau | 1 982,50 u² | 1 988,14 u² |
| MeshRenderers actifs du décor | 83 | 137 |
| Triangles des meshes actifs avant culling | 95 095 | 158 502 |
| Colliders statiques activés | 71 | 103 |

La surface augmente de 0,28 %. Les nombres de triangles et de renderers
décrivent les ressources actives réparties dans toute la scène. Ils ne
mesurent pas une image rendue sur téléphone. Aucun appareil Android n'était
relié par ADB. Le temps CPU/GPU, les draw calls, la mémoire en traversée,
la taille d'un nouvel APK et l'objectif 60 FPS restent à mesurer sur
appareil.

## Procédure de recette manuelle

La recette **Validate Zone 02 walkable layout** a vérifié dans Unity les
trajets vers les secteurs, le premier pont dans les deux sens, le
franchissement royal avec ses deux états et l'arrêt du pont vers le marais.
Les dix points de fouille sont supportés par le plateau. La reconstruction
a été relancée avec les mêmes mesures de surface et de géométrie.
Le Play Mode a confirmé un franchissement à pied du premier pont et du
pont royal avec un profil neuf, la reprise après interruption de
l'ouverture et le chargement d'une copie de sauvegarde existante. Les
scripts Android standard et EverMaker ont compilé. La recette isolée du
marchand a également réussi.

Depuis une copie de sauvegarde existante, ouvrir `Main` en vue Game portrait.
Traverser le premier pont, rejoindre chaque lieu par l'allée puis par la terre.
Marcher contre le rebord de chaque côté et essayer le trajet au tap vers le
vide. Faire demi-tour en combat et vérifier le suivi avec une créature, puis
trois et la plus grande armée utilisée dans le jeu. Fouiller les emplacements
proches des tombes et des bords. Vérifier la lisibilité et la collecte autour
du trésor et des sarcophages, puis l'ouverture du portail et le retour sur le
pont royal. Répéter des allers-retours entre les scènes avec le Profiler et
vérifier le laboratoire, le marchand, l'inventaire, l'or et le coffre gardé
après reprise.
