# Finition V2 de Monster Digger

## Éclairage et terrain

La directionnelle et l’ambiance sont moins violettes. La ponctuelle **Gravedigger > Character key** suit le fossoyeur, sans ombre et avec une portée de 2,90. Elle utilise les lumières additionnelles par sommet du profil URP mobile existant. Le halo du joueur reste réglable sur **Player Light Controller**. Le rayon est passé de 1,86 à 1,55. L’émission du matériau du joueur a été fortement réduite. Les garnitures du joueur et les objets voisins réagissent désormais à une lumière orientée. L’émission des lampadaires se concentre sur les vitres. Deux halos compacts et un scintillement par sommet valorisent la flamme. Les vrais éclairages additionnels se relaient entre le joueur et la table pendant le fondu de caméra.

La prévisualisation a comparé le cadrage actuel à un rapprochement de 12 % avec une inclinaison modifiée de 4°. La scène garde le cadrage existant pour préserver la lecture des bords et des obstacles. Une vérification périodique des triangles des arbres teste le rayonnement entre la caméra, le fossoyeur et la fouille. L’arbre qui masque la vue s’atténue puis revient à son matériau opaque. Deux matériaux partagés et un bloc de propriétés suffisent pour ce cas. Les fantômes passent au blanc lavande avec une transparence et un balancement légers.

Les compositions reprennent les mêmes modèles. Des bougies rejoignent les tombes, des pierres et de la mousse ancrent les sarcophages et les lanternes, et l’ombre de contact a un centre plus lisible. La couche **Mossy Stone** passe de 2,65 à 2,49 unités. Le mélange à grande échelle avec **Dirt and Grass** est peint dans la carte de poids existante du Terrain. Il n’ajoute ni passe de rendu ni texture au shader.

## Recherche et excavation

L’onde reprend la portée existante avec un trait plus fin et un fondu plus progressif. Les trois coups pilotent la poussière, des fragments plus lisibles et un amas qui grandit à côté du trou. L’amas et les particules reprennent la teinte de la couche dominante. L’amas utilise une seule instance par fouille et s’efface après la récupération ou l’annulation. Les trous finaux restent adaptés à leur terrain. **Shovel Haptics** peut activer un retour de type *clock tick* sur Android et suit le réglage haptique du système.

La vraie pièce 3D remonte du trou vers le côté opposé au joueur dans l’image. Elle se tourne vers la caméra, prend momentanément du volume et rejoint le sac. Une émission basée sur l’albédo éclaire la pièce. La rareté déjà définie choisit une variante visuelle et sonore. La durée de révélation de base est 0,58 s, portée à 0,72 s pour une pièce remarquable. Le sac reste compact et le badge existant réagit à la collecte.

## Laboratoire

Les neuf planches fournies sont archivées dans [polish-v2](../art-source/environments/laboratory/interface/polish-v2). Le script `tools/art/laboratory_polish_sprites.py` en extrait six sprites indépendants. Le panneau, la plaque, les deux états d’onglet, les cadres de pièces et la surface verte de REVIVE habillent les contrôles Layer Lab existants. Les jauges ont gagné en hauteur et s’éclairent quand une statistique monte. Les miniatures d’origine sont déjà des sprites calculés hors scène. Les silhouettes anatomiques utilisent le même atlas et un contour légèrement renforcé.

Le piédestal réutilise le prefab de la première passe. Son capuchon s’enfonce puis revient, et le bouton de l’interface appelle exactement la même action. Un éclairage ponctuel chaud sur la table s’ouvre à l’approche. L’arc est local aux deux électrodes et les particules JMO sont réutilisées avec un émetteur préinstallé et sans sa ponctuelle. Le rig assemblé réagit, se redresse puis rejoint les repères **Revival floor landing** et **Creature gathering spot**, réglables sous **Laboratory**. Les créatures à deux jambes utilisent la marche humanoïde ; les variantes à une jambe ou sans jambes gardent leurs pièces et une sortie adaptée.

REVIVE avait jusqu’ici un état visuel. Le nouveau bouton vérifie la règle déjà affichée par l’interface (torse et quatre pièces minimum), puis enregistre la composition, les sources et les caractéristiques avant le lancement de l’animation. La réserve, le brouillon et le monstre sont enregistrés dans la même opération Brototo. Les schémas de sauvegarde 1 et 2 restent lisibles. Le réglage d’inventaire illimité crée un essai de réanimation temporaire. La scène affiche la créature la plus récente à la zone de rassemblement et garde les autres entrées dans la sauvegarde.

## Mesures en édition

Comparaison de cinq prises fixes identiques de 540 × 960 couvrant `Camera.Render` et la lecture des pixels. Ce temps combine rendu, attente et transfert. La cadence et les temps GPU sont relevés séparément en Play Mode.

| Vue | Référence V1 | Essai éclairage V2 | V2 finale |
| --- | ---: | ---: | ---: |
| Départ | 8,24 ms | 12,11 ms | 7,24 ms |
| Allée | 7,87 ms | 7,99 ms | 4,92 ms |
| Laboratoire | 12,06 ms | 7,95 ms | 2,65 ms |
| Ruine | 7,79 ms | 13,06 ms | 2,32 ms |
| Nécropole | 7,90 ms | 11,56 ms | 2,17 ms |

Le comparatif final est disponible dans `Temp-agent/PolishV2/Comparatif-Cimetiere.jpg`. Une mesure par paires alterne l’état de la ponctuelle du joueur dans la scène finale. L’écart observé varie de −2,64 à +0,61 ms entre cadrages avec la méthode rendu et lecture des pixels. Cette dispersion indique que l’essai en édition ne permet pas d’isoler un coût GPU stable de la ponctuelle.

Aucun téléphone n’était connecté à ADB. Les 60 FPS, le GPU et l’overdraw sur téléphone restent à mesurer avec le Profiler et le Frame Debugger sur le même trajet. Les gestes des prises en éditeur sont simulés.

## Validation du laboratoire et du rig

La recette Unity vérifie les poids, les indices et les matrices de bind des 12 parties existantes, puis échantillonne la marche sur 7 compositions. Les 160 déformations échantillonnées passent le contrôle des coordonnées et des arêtes. Le test couvre les deux familles complètes, les échanges de jambes, l’asymétrie et une créature à une jambe. Le pipeline de génération des corps n’a pas été modifié.

La boucle de laboratoire vérifie les six glisser-déposer, le piédestal visible et cliquable, l’arc et le retour à l’exploration. Le même rig et les six meshes choisis continuent à exister dans le monde. Un second appui est refusé pendant la séquence. Une relecture du snapshot de test retrouve l’identifiant du monstre et exclut les six pièces consommées de la réserve.

Le contour QuickOutline du pavillon est rattaché aux seuls meshes des éléments de décor. Les silhouettes et les halos du laboratoire gardent leurs matériaux et évitent la préparation de normales sur leurs quads. L’émetteur JMO garde ses particules préchargées. Son nettoyage automatique, sa lumière et ses secousses de caméra sont désactivés sur l’instance du projet.

## Enregistrements et endurance

Les fichiers ci-dessous se trouvent sous `Temp-agent/PolishV2`. Brototo Gameplay Recorder les a encodés en portrait 1080 × 1920 à 24 i/s. Les quatre conteneurs ont une piste audio.

| Prise | Durée | Contrôle |
| --- | ---: | --- |
| `V2-Exploration.mp4` | 6,75 s | Déplacements dans trois zones. Le scénario repositionne le joueur entre les secteurs. |
| `V2-Excavations.mp4` | 13,17 s | Terre, terre et herbe, herbe. Trois impacts et un amas par site. Révélation et collecte du mesh sur les trois. |
| `V2-Laboratoire.mp4` | 14,58 s | Approche, montage de six pièces, activation du piédestal, réveil, marche et retour au cimetière. |
| `V2-Endurance.mp4` | 45,79 s | Neuf excavations dans la même session, dont les sites des secteurs avancés et les pavés. |

Les compteurs suivants sont ceux d’Unity Editor pendant l’enregistrement. La cadence découle des intervalles de frame, indépendamment des 24 i/s du fichier vidéo. Les temps CPU et GPU sont les moyennes brutes de Frame Timing.

| Prise | Cadence éditeur | CPU | GPU | Pic SetPass | Pic GC par image | Mémoire totale min. / pic / fin |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| Exploration | 23,3 i/s | 130,02 ms | 2,95 ms | 84 | 2,14 Mo | 5,11 / 5,15 / 5,15 Go |
| Excavations | 22,8 i/s | 118,50 ms | 2,55 ms | 112 | 1,60 Mo | 5,08 / 5,22 / 5,21 Go |
| Laboratoire | 23,2 i/s | 85,37 ms | 2,86 ms | 134 | 1,14 Mo | 5,02 / 5,20 / 5,17 Go |
| Endurance | 23,9 i/s | 53,95 ms | 2,65 ms | 128 | 2,13 Mo | 5,10 / 5,36 / 5,31 Go |

Le compteur Draw Calls renvoie zéro dans cette configuration éditeur. L’overdraw n’a pas été instrumenté. La mémoire inclut l’éditeur, les ressources importées et l’encodage. Sa hausse pendant le test d’endurance appelle une mesure séparée en build pour isoler la contribution du jeu. Les neuf fouilles ont terminé et les effets ont repris à chaque fouille.

Les sprites de cadre et les chutes de terre fournis couvrent les éléments de cette passe. Le retour haptique Android reste à vérifier sur appareil. Les mesures mobiles sont à relever sur un trajet reproduit avec et sans le recorder.
