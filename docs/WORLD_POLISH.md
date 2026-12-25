# Finition du cimetière et de l’excavation

## Fouilles et bords des cinq territoires

Après une reconstruction des zones, utiliser **Tools / Monster Digger / Bake trail finds and rocky shores** sur des scènes enregistrées. Cet outil écrit dans Main et dans les quatre scènes additives. Il complète les tableaux de fouilles après les entrées historiques et conserve leurs indices de sauvegarde. Les objets de décor sont regroupés dans un maillage par territoire, sans nouveau collider ni ombre portée. Les bords suivent la falaise de Luma et les barrières physiques des autres zones, avec les ouvertures des ponts. Les roches reprennent le matériau de Luma, le grès de Khepra ou les trois affleurements de Sylva.

| Territoire | Sites de fouille | Évolution |
| --- | ---: | --- |
| Luma | 33 | Deux anciens emplacements hors sol déplacés avec leurs identifiants |
| Cimetière | 16 | Six ajouts |
| Murka | 12 | Six ajouts |
| Khepra | 12 | Six ajouts |
| Sylva | 22 | Seize ajouts dont un à 1,45 m de l’arrivée par la carte |

La terre remuée signale les sites encore enfouis des territoires 2 à 5. À portée du détecteur, le prochain balayage démarre sans attendre la fin du délai de veille si aucune onde ne circule. Les rayons et les règles de collecte restent inchangés. Les anciens sites déjà récoltés gardent leur état.

### Contrôle Unity du 17 décembre 2026

Dans une copie de Main en Play Mode, avec portes déverrouillées pour la recette,
les 95 sites ont un sol accepté par la fouille et un chemin NavMesh complet
depuis leur arrivée de zone. Une fouille par zone a atteint l’état Carried.
La première de Sylva a conservé cet état après un voyage vers Luma, un retour
et la relecture du fichier de progression isolé. Les vues de bordure ont été
contrôlées en portrait dans l’éditeur. Les performances Android restent à mesurer.

## Production et sources

Le lot [world-polish.json](../tools/meshy/world-polish.json) comprend six accessoires et quatre familles anatomiques. Chaque tâche texturée est estimée à 15 crédits Meshy. Le lot a été lancé avec un plafond de 150 crédits. Le lanceur attend le téléchargement complet avant de passer à l’élément suivant. Les GLB, FBX, albédos et manifestes sont classés dans `art-exports/meshy`. Les vues de Skeleton et Frankenstein sont des doublons octet pour octet des sources validées. Leurs modèles existants restent la référence. Les quatre nouvelles familles sont disponibles comme sources Meshy pour une validation avant rig et intégration anatomique. [Tarifs Meshy](https://docs.meshy.ai/en/api/pricing)

Les dix planches peintes sont archivées sous [world-polish](../art-source/environments/cemetery/2d/world-polish). L’outil `tools/art/world_polish_sprites.py` découpe les planches au format 2D. Il rassemble les ombres, mousses, herbes, racines, feuilles, cailloux et os décoratifs sur un atlas. Le marqueur, la poussière et la terre remuée servent de sprites. Les trouvailles récupérables reprennent les vraies pièces du rig assemblable.

## Implantation et réglages dans Main

- **Cemetery Layout > Cemetery Compositions** porte les variantes de sépultures, clôtures, rochers, bosquets et veillées. Les prefabs se trouvent dans `Assets/MonsterDigger/Art/Cemetery/Polish/Compositions`. Les placements longent les itinéraires existants. Les petites décorations n’ajoutent aucun collider. Les deux fantômes périphériques restent décoratifs. Celui de Luma se tourne vers la caméra et donne deux pièces à moins de 1,65 m par un passage praticable. Le portefeuille écrit ensemble le solde et l’échéance UTC de la prochaine rencontre. Après 60 secondes, une zone accessible est tirée parmi les territoires jouables. Le fantôme attend que cette zone soit visitée et que le NavMesh indique un chemin complet depuis son point d’arrivée. La même instance suit les changements de territoire.
- **Cemetery Ground Details** regroupe ombres de contact et détails 2D dans des maillages par tuiles de 20 unités. Le matériau Unlit partagé utilise un atlas et une lecture de texture par fragment. Les couches sont légèrement au-dessus du sol. Les cinq textures de terrain sont conservées et leur mélange a été adouci. La couche **Mossy Stone** passe de 3,40 à 2,65 unités dans `Tile Size`. Le réglage est réversible directement sur le TerrainLayer.
- L’éclairage reste sur le profil URP mobile. Le halo du joueur est concentré à 1,12 unité et l’albédo du fossoyeur bénéficie d’un apport émissif. Les lanternes associent un cœur jaune, une projection orange plus courte et un scintillement léger par sommet. Les bougies et les citrouilles utilisent des masques d’émission. Le laboratoire conserve ses meshes, ses dimensions et son interface. Les sphères Tesla et les lanternes sont renforcées. L’auvent passe par un fondu court avant sa désactivation.
- Une seconde composition caméra a été capturée avec un rapprochement de 12 % et une inclinaison réduite de 4°. Le rapprochement améliore la taille du fossoyeur mais réduit le dégagement latéral et la lecture des abords. Les deux essais historiques sont dans `Temp-agent/WorldPolish`. Le [réglage de jour](LIGHTING.md) retient désormais une inclinaison de 48° et un champ vertical de 36° après comparaison sur les cinq zones.

## Recherche, creusage et récompense

Le détecteur réutilise la distance déjà calculée pour lisser fréquence et intensité. Le signal doré peint et son contour irrégulier marquent la trouvaille. La confirmation visuelle dure au minimum 0,30 s avant que le creusage puisse démarrer. Le marqueur s’efface dès la prise de la pelle.

Les trois impacts restent pilotés par les phases de l’animation. Le premier remue la terre, le deuxième fait apparaître le trou partiel et le troisième dégage la pièce. Le trou final conserve la correspondance entre les cinq couches du terrain et leurs sprites. La profondeur est simulée par les ombres peintes, la superposition de plans et l’occultation de la pièce par le terrain. Annuler un creusage remet les sprites et la visibilité en état. Les états sauvegardés et les règles de collecte restent portés par le composant existant.

Les effets réutilisent le mixer, les sons d’impact et de collecte, les deux émetteurs d’exploration et le matériau d’étoiles JMO. Le sprite de poussière est remis en jeu sur le même renderer à chaque impact. La pièce jaillit, tourne, prend du volume puis rejoint le sac. Le badge d’inventaire rebondit à la collecte. Le temps d’excavation reste réglable sur **Gravedigger Exploration**. Les prises standards utilisent les trois secondes déjà configurées. Aucune préférence haptique déjà raccordée n’a été trouvée dans cette boucle.

## Validation et limites

Les captures comparatives utilisent cinq cadrages fixes de la même caméra dans Unity, à 540 × 960. Chaque médiane porte sur huit appels `Camera.Render` et `ReadPixels` après deux passages de chauffe. Cette mesure inclut la synchronisation et le transfert de pixels. Elle ne donne ni le temps GPU isolé ni une cadence de jeu. Les mesures CPU, GPU, overdraw, GC en build et les 60 FPS restent à vérifier sur un téléphone. Aucun appareil Android n’était connecté pendant l’intervention.

Le Gameplay Recorder de Brototo capture la fenêtre Game à 1080 × 1920 avec audio. Le parcours de validation utilise des gestes synthétiques sur le joystick et une partie de test temporaire. Le comparatif `Comparatif.jpg` et la vidéo finale `Gameplay-Cimetiere.mp4` (266 images à 24 i/s, 11,08 s, pistes vidéo et audio vérifiées) se trouvent dans `Temp-agent/WorldPolish`.

| Cadrage | Avant | Après |
| --- | ---: | ---: |
| Départ | 8,77 ms | 6,69 ms |
| Allée | 8,00 ms | 3,82 ms |
| Laboratoire | 7,70 ms | 3,94 ms |
| Ruine | 6,79 ms | 3,70 ms |
| Nécropole | 7,46 ms | 3,76 ms |

Les mesures Play Mode ont atteint ponctuellement 92 SetPass calls, 1,03 Mo alloués par image et 4,75 Go de mémoire totale en incluant l’éditeur et l’enregistreur. Le compteur de draw calls a renvoyé zéro avec le recorder actif. Ces chiffres concernent la session de capture. Le GPU, les draw calls, l’overdraw et le coût mémoire en build doivent être mesurés sur appareil pour toute conclusion.

Deux contrôles Play Mode ont été réalisés. Une boucle filmée vérifie l’apparition du marqueur, les trois impacts, la révélation de la pièce anatomique, son passage dans le sac et le dépôt en revenant au laboratoire. Un essai séparé enregistre l’annulation du premier coup et le retour du visuel intact, puis sept excavations consécutives à 2,45 s. Les sept pièces sont déposées une fois chacune. Les journaux sont dans `Temp-agent/WorldPolish/play.txt` et `Temp-agent/WorldPolish/soak.txt`. Les scénarios utilisent une mémoire de progression temporaire.

Les six accessoires ont été générés, préparés et intégrés. Les maillages du chandelier simple, du groupe de bougies, de la citrouille, du sarcophage, de la statue et du fantôme comptent respectivement 696, 1196, 1195, 1525, 2195 et 946 triangles. Les dix demandes du lot initial ont consommé 150 crédits au total.

Les planches fournies couvrent les besoins du cimetière et du creusage de cette passe. Une surface ou un masque dédié serait nécessaire pour animer le liquide du réservoir existant, dont le volume est intégré au modèle. Les particules d’ambiance restent limitées aux sources et découvertes visibles.

## Complément laboratoire et VFX

Le [second lot Meshy](../tools/meshy/world-polish-followup.json) a consommé 45 crédits pour le piédestal, son capuchon indépendant et le loup-garou révisé. La vue de profil a été écartée de cette seconde génération. Deux yeux jaunes sont visibles sur le rendu de face, un seul sur le profil vu dans Blender. La référence active pour le prochain rig est `art-exports/meshy/werewolf-two-eyes`. La première génération est conservée dans les archives de production.

Le prefab **Revival Control** est disponible sous `Assets/MonsterDigger/Art/Laboratory/RevivalControl`. Le capuchon rouge, son éclair et le piédestal sont positionnés dans un même prefab. Le capuchon est une pièce mobile distincte. Blender supprime l’arc soudé aux bobines et reprend le pictogramme en géométrie. Le contrôle est prêt à être positionné et animé sans intervenir dans la séquence de réanimation existante. Les références peintes sont dans `art-source/environments/laboratory/props/revival-control`.

La section **Cartoon FX Remaster** du package JMO fourni est importée avec les GUID d’origine. Les fichiers JMO installés auparavant ont été conservés, notamment la configuration shader URP. Les modules Legacy et Easy Editor fournis sont archivés hors d’Assets. Les scripts de démonstration Legacy référencent des classes absentes du package et empêchaient la compilation dans Unity 6. Les effets utilisés dans l’exploration restent l’émetteur d’étoiles JMO adapté et les particules de terre gérées par le contrôleur existant.
