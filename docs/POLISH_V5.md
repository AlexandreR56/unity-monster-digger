# Monster Digger — Polish V5

## Excavation et visibilité

La prise V4 montre les branches de l’arbre décoré recouvrant le fossoyeur et la
récompense pendant la seconde excavation. L’atténuation ciblait un seul
maillage à la fois et les rayons pointaient surtout vers la surface du trou.
L’arbre lui-même passait le filtre de visibilité, puis ses triangles étaient
rejetés par un seuil de parallélisme absolu. Son échelle de transformation
était d’environ 474 et ses coordonnées de maillage étaient très petites.
Le seuil est maintenant relatif aux longueurs dans le repère du maillage.
La V5 échantillonne le fossoyeur, le trou et ses bords, le centre réel de la
pièce et le compagnon visible. Elle atténue les maillages opaques concernés
avec des matériaux URP partagés pendant le passage. Leurs matériaux, contours
et paramètres de rendu sont restaurés après l’occlusion. Le toit du laboratoire
garde son propre fondu.

Le contrôle en édition trouve une posture claire pour chacun des 33 sites.
Il vérifie le dégagement physique, la zone de pelle, le trou et la hauteur
de présentation de la pièce depuis la caméra de suivi. Une recherche de
96 positions dans un rayon de 2 m sert aux implantations qui échouent à ce
contrôle. Les 33 positions et les identifiants de sauvegarde sont conservés.
Le trou apparaît au premier impact et s’élargit aux deux suivants. La terre
peinte, les fragments et les sons sont déclenchés aux impacts existants.

## Laboratoire et inventaire

Les cartes prennent le cadre violet peint simplifié, monté sur l’interface
GUI-TheStone. Les onglets utilisent quatre illustrations anatomiques et un
cadre doré pour la catégorie choisie. Les membres gardent leurs miniatures 3D
prérendues. Leur plus grand axe occupe environ 81 % de la carte sur les
exemples mesurés. Les silhouettes indisponibles restent visibles et les pièces
disponibles ouvrent chaque catégorie. Le stock exact s’affiche en `xN`.
Les jauges segmentées sont légèrement plus épaisses. Les six guides de la
table utilisent du lavande pour les emplacements vides, du blanc pour la
catégorie choisie et du vert quand le dépôt est valide. Le bouton REVIVE
conserve sa présentation et sa validation.

À la sixième prise, l’icône du sac utilise le rebond de Brototo, le compteur
s’illumine et le carillon StarChime se joue. Une flèche dorée guide la première
livraison. Elle disparaît au dépôt ou à l’entrée du laboratoire. Le radar
s’efface pendant la fouille, la révélation et le retour avec le sac plein.
Les sites déjà signalés et les pièces sorties du sol gardent leur état.
Le sac présente les trois trouvailles les plus récentes et les écarte
visuellement pendant la fouille et la révélation. Les six objets restent
comptabilisés. L’animation de collecte vers le sac utilise toujours le
véritable maillage de la pièce.

## Composition et éclairage

Les lisières pavées reçoivent quelques touffes, pierres, feuilles et plaques
de mousse. Les variations plus larges reprennent deux découpes de la terre
moussue fournie. L’ensemble est intégré à quatre maillages de sol existants
et à leur atlas partagé. Les compositions 3D, leurs passages et les textures
de base du Terrain sont conservés. Le trajet d’exploration et l’angle du
laboratoire conservent leurs cadrages.

L’essai à cadrage comparable a évalué une directionnelle légèrement relevée
et moins bleue, une correction de la couche d’herbe, le spéculaire de la
statue et la rugosité des bobines. Le rendu évoluait peu et le point chaud
sur la statue demeurait lorsque le fossoyeur la longeait. Les réglages
d’éclairage V4 ont été retenus. Les masques émissifs déjà posés gardent les
flammes, les ouvertures des citrouilles et les vitrines des lampadaires
identifiables. La charge Tesla pulse légèrement avant la décharge, avec les
arcs et les particules JMO déjà utilisés en V4.

## Ressources

- Les [sources UI du laboratoire](../art-source/environments/laboratory/interface/polish-v5/)
  conservent les trois cadres et les quatre illustrations anatomiques. Le
  cadre orné reste dans les sources. Les visuels du jeu viennent du cadre
  violet simplifié, du cadre doré et des quatre illustrations. Le cadre violet
  qui entourait les jambes a été retiré du pictogramme dérivé.
- La [flèche](../art-source/environments/cemetery/2d/world-polish/laboratory-direction-arrow.png)
  est recadrée dans le HUD. La [terre moussue](../art-source/environments/cemetery/2d/world-polish/painted-mossy-earth-v5.png)
  fournit deux tuiles peintes pour l’atlas. Le [fond du laboratoire](../art-source/environments/laboratory/framing/interior-backdrop-v5.png)
  reste une référence. Son mobilier illustré chevaucherait la composition 3D actuelle.
- Les [deux vues de l’arbre décoré](../art-source/environments/cemetery/props/decorated-tree/)
  étaient déjà classées et correspondent bit pour bit aux fichiers reçus.
  Le cimetière conserve les productions Meshy intégrées, dont l’arbre, la
  statue, les tombes, les clôtures et les accessoires. La boucle réemploie le
  fossoyeur, sa pelle, son détecteur, le laboratoire et les anatomies modulaires.
- Le matériel existant couvre les retouches retenues. Un appareil Android
  connecté reste nécessaire pour la mesure physique.

## Recette Unity

Le scénario ouvre `Main` avec un chemin de sauvegarde neuf et les réglages
de jeu de la scène. Les ressources anatomiques de développement sont
désactivées. Le parcours atteint six sites dont les pièces sont attribuées
dans la scène, sans tirage aléatoire pendant la collecte. Les valeurs sont
mesurées en temps de simulation depuis la prise en main du fossoyeur.

| Étape | Temps |
| --- | ---: |
| Première détection | 1,63 s |
| Première pièce dans le sac | 5,75 s |
| Sac plein | 42,50 s |
| Arrivée dans l’interface du laboratoire | 50,04 s |
| Réanimation validée | 55,38 s |
| Exploration avec le compagnon | 62,75 s |

Le [parcours complet](../Temp-agent/PolishV5/Play/Complete.txt) contrôle
l’effacement du radar et des marqueurs avec le sac plein, le guidage puis
son retrait après dépôt, les six glisser-déposer, le déclenchement via le
piédestal, les arcs et la puissance, la descente et la reprise avec le
compagnon. Les pièces ne peuvent pas servir à une deuxième réanimation
après consommation. Une [nouvelle session Play Mode](../Temp-agent/PolishV5/Play/Reload.txt)
recharge les six identités, le stock et les six maillages du compagnon depuis
la sauvegarde isolée. `Main` utilise le catalogue existant, ce qui laisse le
joueur libre de prendre un autre itinéraire.

La [recette des abords](../Temp-agent/PolishV5/Play/Monuments.txt) couvre
l’arbre, la statue, les tombes de l’entrée, l’enclos et le laboratoire. Les
cinq fouilles montrent le trou dès le premier impact et se terminent après
les trois coups avec la pièce 3D effectivement collectée. La
[trace de l’arbre](../Temp-agent/PolishV5/Play/TreeTrace.txt) vérifie que le
maillage d’obstruction est détecté pendant la révélation. Une recette
hybride sans jambes et des interruptions de réanimation complètent le
parcours intégral.

Une [recette tactile ciblée](../Temp-agent/PolishV5/Play/TouchInput.txt)
utilise un périphérique tactile synthétique dans l’Input System de `Main`.
Elle vérifie l’appui, le déplacement et l’arrêt au relâchement. Dans la
prise complète, le scénario reproduit les gestes du joystick et les
glisser-déposer via les composants UI. La [compilation des scripts Android](../Temp-agent/PolishV5/Play/Android.txt)
passe avec les deux configurations de defines du projet.

## Mesures de performances

La prise éditée dure 63,25 s. L’éditeur avec Gameplay Recorder relève
23,7 i/s, 42,07 ms de temps CPU et 12,30 ms de temps GPU moyens. Les pics
sont de 221 appels de dessin dans UnityStats, 166 SetPass, environ 580 Ko
d’allocations GC par image et 2,77 Go pour le processus de l’éditeur.
La cadence de capture cible 24 i/s.

Les charges fixes durent environ sept secondes par scénario. Le recorder
est désactivé. Chaque créature a six pièces, une armature et un Animator
actif. La colonne Animation chronomètre l’évaluation de tous les graphes
Playables sur une image. Le compteur standard d’appels de dessin renvoie
zéro dans ce contexte. Les mesures d’appels de dessin viennent de UnityStats.

| Créatures | i/s | CPU moyen | GPU moyen | Animation | Draw calls max. | SetPass max. | GC max./image | Mémoire max. |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 319 | 3,16 ms | 1,12 ms | 0,042 ms | 122 | 42 | 52 Ko | 2,67 Go |
| 5 | 301 | 3,36 ms | 1,09 ms | 0,132 ms | 188 | 42 | 40 Ko | 2,68 Go |
| 10 | 274 | 3,68 ms | 1,13 ms | 0,247 ms | 278 | 42 | 87 Ko | 2,69 Go |
| 20 | 241 | 4,18 ms | 1,07 ms | 0,470 ms | 458 | 42 | 44 Ko | 2,69 Go |

[Relevés Unity Editor](../Temp-agent/PolishV5/Play/). L’ADB Windows ne
détectait aucun téléphone connecté. Les 60 i/s sur téléphone, les gestes
physiques et la navigation d’une formation restent à mesurer.

## Préparation de l’armée

Le format de sauvegarde enregistre plusieurs monstres avec des identifiants
distincts et les pièces consommées. Le contrôleur d’escorte instancie le
dernier monstre et suit un seul décalage par rapport au joueur. Son balayage
de sphère et son contournement tangent immédiat suffisent aux déplacements
simples. Le code ne dispose pas encore d’un contournement de groupe ni d’une
gestion des encombrements aux portails. Le [relevé V4](../Temp-agent/PolishV4/Overdraw/passages.txt)
mesurait de 2,0 à 2,8 m sur les neuf passages. Les décors supplémentaires V5
sont des quads sans collider et les bloqueurs de secteur sont conservés.

La future formation peut réserver une place autour du joueur par identifiant,
resserrer temporairement le groupe aux portails et répartir les requêtes de
navigation sur plusieurs images. Réutiliser les rayons de visibilité
pour les compagnons visibles et garder le point de fouille prioritaire.
La progression devra distinguer le registre des créatures sauvegardées de
la composition du groupe actif. Conserver une armature et un Animator par
créature. Mesurer le coût cumulé des maillages indépendants et des contours
avant de décider d’un regroupement de maillages et d’une fréquence réduite
hors caméra.

## Captures

- [Fouille près de l’arbre](../Temp-agent/PolishV5/Comparatif-fouille-arbre.jpg).
  V4 à gauche et V5 à droite, au même emplacement et pendant la révélation.
- [Laboratoire](../Temp-agent/PolishV5/Comparatif-laboratoire.jpg).
  V4 à gauche et V5 à droite, à l’ouverture sur la catégorie tête.
- [Cimetière](../Temp-agent/PolishV5/Comparatif-cimetiere.jpg).
  V4 en haut et V5 en bas, avec les mêmes trois cadrages.
- [Essai d’éclairage](../Temp-agent/PolishV5/Comparatif-eclairage.jpg).
  À gauche le profil retenu et à droite la variante évaluée.
- [Prise complète](../Temp-agent/PolishV5/Gameplay-Polish-V5.mp4).
  Capture Brototo de 63,25 s en 1080 × 1920 à 24 i/s avec deux canaux audio à 48 kHz.
  La copie de consultation relève le niveau audio de 24 dB. La main matérialise
  les gestes injectés par le scénario Play Mode.
