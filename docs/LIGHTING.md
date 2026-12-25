# Jour fantastique et lisibilité mobile

## Où régler la scène

La scène de départ est `Assets/MonsterDigger/Scenes/Main.unity`. Elle reste active pendant le chargement additif des quatre territoires. Le contrôleur Brototo **Cemetery Lighting** applique le profil partagé à l’activation et lors d’un changement du profil. Le chemin historique **Art/Lighting/CemeteryNight.asset** conserve ses références et son GUID. Les ponts n’interpolent aucune exposition. La scène de recette Foundation reste indépendante.

| Réglage | Avant | Jour |
| --- | --- | --- |
| Ambiance plate RVB | 0,39 / 0,43 / 0,51 | 0,68 / 0,735 / 0,825 |
| Directionnelle RVB | 0,79 / 0,87 / 1 | 1 / 0,95 / 0,865 |
| Intensité et force d’ombre | 0,77 et 0,30 | 1,18 et 0,48 |
| Ponctuelle du fossoyeur | 3,2 | 1,05 |
| Rayon et intensité du halo de marche | 1,55 et 0,32 | 1,12 et 0,065 |
| Intensité de base sur la table | 2,65 | 1,45 |
| Perspective, inclinaison et champ vertical | 52° et 40° | 48° et 36° |

L’angle du soleil de 52° et l’azimut de −32° préservent les volumes. Le ciel frais remplit les faces à l’ombre, le soleil plus chaud révèle le bois et la pierre. La réflexion reste à 0,5. Le profil Brototo reste sur Medium avec ses variations de flamme. Low les désactive. L’option de lumière supplémentaire de High reste désactivée. Les états du détecteur, des fouilles et des portes pilotent leurs propres couleurs et impulsions. Les lueurs statiques restent groupées par zone.

Le suivi Brototo garde son lissage de 0,18 s. Le décalage d’exploration est (0, 10,825643, −8,766433). À distance égale, le champ de 36° agrandit d’environ 12 % les silhouettes centrales. L’essai à 33° et 46° coupait davantage les menaces latérales. La table conserve son champ de 45° et le marchand celui de 43°. Le panneau EPIC s’efface partiellement quand le personnage passe derrière la cage. Les commandes et les zones d’interaction conservent leur emplacement.

## Origine de la pénombre et adaptation par zone

Dans les réglages Graphics et Quality, Android et iOS utilisent Mobile, `Mobile_RPAsset` et `Mobile_Renderer`, sous URP 17.5 Forward en espace linéaire. Le profil utilise le SRP Batcher, une échelle de 1 et un échantillon par pixel. Le HDR, le post-traitement de la caméra et le brouillard global sont désactivés. Aucun volume actif d’exposition, de tonemapping, de vignette ou de bloom ne pilotait l’obscurité. Aucune lightmap ni sonde précalculée à refaire. Les ambiances propres aux terrains proviennent surtout des matériaux, des couleurs de sommets, des détails peints et des shaders de sol.

| Zone | Cause et réglages locaux dans Art |
| --- | --- |
| Cimetière | Le terrain vert et les détails peints absorbaient le peu de lumière disponible. `Grass.terrainlayer` ajuste la plage diffuse et `GroundDetails.shader` permet de teinter les détails en conservant leur transparence. `GravediggerNight.mat` renforce le remplissage masqué du joueur. `SoftHalo.mat` atténue les halos groupés. |
| Pont et Ossor | Les planches, falaises, dalles et terres avaient des teintes sombres en plus de la lumière froide. `GothicFootbridge`, `Weathered cliff`, `Worn earth`, `Zone 02 soil` et `Zone 02 paving` séparent bois, pierre lavande et terre brune. Le fond de caméra rejoint `Void Blue` derrière les nuages existants. |
| Murka | `SwampGround` et `SwampSurface` différencient boue, végétation et eau bleu-vert. Les paramètres de sol `_DayTint` et `_SkyFill` remplacent les coefficients de nuit. Les masques de sommet et les reflets des lanternes restent locaux. |
| Khepra | `DesertGround` emploie les mêmes réglages avec un apport plus faible sur le sable clair. Les pierres ocre gardent leur modelé et leurs accents turquoise. |
| Sylva | `SylvaGround` dissocie `_Clearing` et `_Shade`. `SylvaCanopy` réchauffe le couvert. Les sous-bois gardent leur ombrage peint. |

## Créatures et combat

Le défaut intermittent du trait avait trois causes. Le remplissage QuickOutline lisait un canal UV4 facultatif sur les corps animés. Le casque et le bouclier pouvaient manquer au masque. Le pont, lui-même détouré, pouvait supprimer le contour des personnages superposés. Les ennemis recevaient aussi une deuxième paire de passes sur chaque membre.

Le matériau partagé `CreatureOutline.mat` règle la largeur à 1,8. Le shader utilise les normales déformées par l’animation et teste la profondeur. `CreatureMask` marque uniquement le bit 2 du stencil, dans la file 3111 après le décor. La silhouette lit ce bit dans la file 3112. Les 48 pièces des huit familles, la tête royale et `Egypt/Setek.asset` portent la même référence de masque. Le casque, le bouclier, les armes et la couronne utilisent la même paire de matériaux lors de l’équipement. Les accessoires actuels ont tous un seul sous-maillage. Vérifier ce point avant d’en ajouter. Le fossoyeur et le décor conservent QuickOutline à 1,5.

`MonsterRigBinder` associe la surface, le masque et le contour à chaque pièce. `CreatureArmy` transmet la variante rouge partagée par les adversaires que `ArmyCombat` libère à la fin de la session. Les compagnons gardent le trait noir. L’impact de mêlée est resserré. `ActorShadows` regroupe les ombres de contact des acteurs proches dans un maillage dynamique de dix triangles par acteur avec le matériau existant `Woodland shade`. `ArmySector` porte la référence et `LaboratoryController` suspend le rendu au laboratoire. `LaboratoryRevival` conserve les impulsions électriques et `EpicCage` tolère la destruction anticipée du décor au déchargement.

Les outils d’édition concernés sont `CemeteryGroundAuthoring`, `CemeteryNightLightingAuthoring`, `Zone02ArtAuthoring`, `Zone02BlockoutAuthoring`, `Zone02NaturalAuthoring`, `ArmyV1Authoring` et `ModularCreatureAuthoring`. Les sources des textures et des modèles, les packages et les frameworks restent intacts.

### Couleur validée

`CreatureSurface.shader` réutilise la passe Forward de Lit dans URP 17.5. Le réglage intervient sur les pigments en espace linéaire et maintient l’émission utilisée pour les coups, les attaques et le laboratoire. Une comparaison à pose identique avec les reflets désactivés a montré peu de différence. Les variations de saturation avaient un effet beaucoup plus net. Le réglage maximal jaunissait les os.

Le réglage retenu amplifie l’écart entre les canaux, avec une atténuation progressive vers les hautes lumières. Dans le shader, `vibrance` règle la saturation et `lift` relève les ombres colorées. Le champ **Tint** affine chaque matériau de famille dans `Art/Creatures` pour Demon, Frankenstein, Golem, Mummy, Skeleton, SkeletonPirate, VioletSkeletonWarrior et Werewolf. Le même matériau est utilisé par les deux camps. Le calcul n’ajoute ni lecture de texture ni passe plein écran. À la prochaine mise à jour d’URP, recompiler et vérifier la fonction d’initialisation de surface appelée par `LitForwardPass.hlsl`.

### Textures de décor adoucies

`WorldTexturePalette.cs` réduit la saturation et le contraste des textures de couleur à l’import. Le réglage couvre les sols et les décors des cinq zones, le laboratoire, l’étal du marchand, ainsi que les textures des chaînes et des coffres. La transformation travaille en sRGB autour d’un gris moyen et conserve le canal alpha et le format d’import. Le coefficient de contraste reste à 0,80. La saturation passe de 0,74 à 0,82 et les tons moyens gagnent jusqu’à 12 niveaux sur 255. Les cartes techniques, les masques d’émission, les accessoires des créatures et les visuels de gameplay restent hors de ce traitement. Les textures source restent intactes et le calcul ne s’exécute pas en jeu. Incrémenter `GetVersion()` après un changement de la correction pour invalider le cache d’import Unity.

La saturation commune des créatures baisse de 0,92 à 0,74 dans `CreatureSurface.shader`. Le profil d’éclairage et la caméra conservent leurs valeurs. Les mesures de la refonte ci-dessous datent d’avant cette retouche des textures.

## Contrôles dans Unity

Base locale du 22 décembre 2026 à la révision `22c70a82` avec les changements qui existaient déjà. L’état Git initial et les copies des fichiers concernés sont conservés dans `Temp-agent/DayQA`. Les essais ont été exécutés dans la copie isolée `Temp-agent/GroundQA` pour préserver la session de travail et les sauvegardes. Les 90 fichiers Unity existants modifiés et les 10 fichiers ajoutés, métadonnées comprises, ont été comparés octet par octet entre les deux projets.

Les positions de référence du joueur dans le plan XZ sont (0, 6), (0, 16), (0, 20), (0, 24), (0, 31) et (−5, 38). La caméra est recentrée par le suivi existant. Les prises utilisent des sauvegardes de test séparées selon la progression. Ce sont des points de comparaison reproductibles inspirés des séquences décrites. Les animations, les récompenses et certaines phases de combat peuvent différer.

- Cimetière, pont, arche d’Ossor, statue et brasero, marécage, désert et forêt en Play Mode portrait à 720 × 1280. Une traversée continue va de Z = 13 à la place d’Ossor. Les autres territoires ont été vérifiés depuis des sauvegardes et positions dédiées.
- Patrouilles, attaque à plusieurs, quatre boss, coffre, détecteur, fouille et pièce exhumée. Les jauges peuvent se superposer pendant une mêlée et les impacts blancs couvrent brièvement une partie des combattants. Aucune refonte de l’interface.
- Table, surbrillance, glisser-déposer par événements de pointeur, vérification de la tête montée, changement de pièces, réanimation et retour de caméra après fermeture de la prévisualisation MAX. Le passage par le marchand vérifie les offres, l’achat du détecteur sur la sauvegarde isolée et l’apparition du nouvel état de l’offre de bottes.
- L’indexeur Unity Editor Search signale une `ArgumentOutOfRangeException` au démarrage, déjà présente avant les changements. Le contrôle de jeu exclut cette pile précise. Un premier essai de déplacement en Égypte précédait le chargement du sol. Il a été écarté et repris en attendant le collider du territoire. La tête spécifique de Setek utilise désormais le masque commun, vérifié en combat.
- Les documents visuels sont dans `temp-dev/Daylight` hors Git. Ouvrir `index.html` pour les 26 vues en trois colonnes. La colonne centrale est l’essai diurne à cadrage initial, la dernière inclut la caméra, les contours et les couleurs retenus. `Saturation.jpg` compare l’ancien et le nouveau réglage à pose identique. `Exploration.mp4` est une capture du recorder Brototo.

## Performances

Unity 6000.5.3f1 sur Windows, Direct3D 12 et RTX 3060, cible Android et qualité Mobile. L’éditeur utilise une directionnelle avec ombres et une ponctuelle sans ombre en exploration, avant et après. Au laboratoire la ponctuelle du personnage s’éteint pendant que celle de la table prend le relais. Le marchand utilise aussi le remplissage latéral existant. URP conserve une seule cascade, un atlas principal de 1 024, une portée de 20 m et deux éclairages supplémentaires par objet sans ombres. Le profil mobile désactive le filtrage doux même si la lumière de la scène demande Soft. Aucun changement de preset, de résolution ou d’espace colorimétrique.

Les valeurs suivantes sont des médianes avant → après au même point de référence. Les colonnes de temps viennent de `UnityStats.frameTime` et `UnityStats.renderTime` en millisecondes. La mémoire représente le total alloué selon `Profiler.GetTotalAllocatedMemoryLong`, éditeur inclus. Échantillonnage toutes les cinq images environ. Les prises incluent des lectures d’image et les séquences du laboratoire et du marchand incluent leurs transitions. Les sessions initiales et la série enchaînée ne chargent pas les caches dans le même ordre. Les écarts ne permettent pas de déduire une économie de mémoire sur appareil.

| Point | Échantillons | Draw calls | SetPass | Image CPU ms | Rendu CPU ms | Mio |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Cimetière | 44 → 61 | 213 → 184 | 69 → 52 | 2,71 → 2,08 | 1,70 → 1,27 | 730 → 735 |
| Pont | 42 → 56 | 274 → 236 | 93 → 65 | 2,97 → 2,24 | 1,88 → 1,41 | 731 → 736 |
| Statue | 46 → 58 | 159 → 159 | 56 → 49 | 2,69 → 2,15 | 1,66 → 1,32 | 731 → 740 |
| Murka, boss | 189 → 237 | 315 → 269 | 128 → 82 | 3,45 → 2,75 | 2,33 → 1,78 | 750 → 680 |
| Khepra, désert | 30 → 36 | 188 → 183 | 74 → 65 | 3,22 → 2,82 | 2,23 → 1,80 | 760 → 693 |
| Khepra, boss | 147 → 228 | 330 → 281,5 | 123 → 81 | 3,68 → 2,75 | 2,51 → 1,76 | 766 → 696 |
| Sylva, sous-bois | 34 → 41 | 133 → 141 | 44 → 41 | 2,75 → 2,38 | 1,72 → 1,46 | 785 → 726 |
| Sylva, boss | 127 → 175 | 278 → 246 | 111 → 59 | 3,70 → 2,61 | 2,45 → 1,64 | 787 → 727 |
| Fouille | 359 → 436 | 149 → 130,5 | 54 → 51 | 2,34 → 2,00 | 1,34 → 1,14 | 706 → 676 |
| Laboratoire | 404 → 683 | 141 → 126 | 54 → 45 | 2,47 → 1,94 | 1,42 → 1,12 | 722 → 687 |
| Séquence du marchand | 394 → 660 | 259 → 186 | 108 → 69 | 3,37 → 2,81 | 2,32 → 1,87 | 760 → 728 |

Le champ plus étroit réduit le nombre d’objets dans certaines vues. À cadrage initial, l’essai intermédiaire de jour sur le pont donnait 277 draw calls, 95 SetPass et 2,95 ms par image. Le résultat final combine cadrage, éclairage, gestion des contours et variations de jeu. Le sous-bois affiche huit draw calls supplémentaires, à surveiller avec l’overdraw des effets. L’essai du marchand inclut désormais un achat, ce qui change la durée relative de chaque écran.

Les huit scénarios de la série finale ont atteint leur point de sortie avec succès. Unity a compilé les scripts du lecteur Android et 48 combinaisons de cible, variante et étape vertex ou fragment sur les neuf shaders modifiés ou ajoutés, en OpenGL ES 3 et Metal. L’enregistrement dure 10,58 s à 24 images par seconde en 1080 × 1920 avec audio. La cadence est celle du recorder.

### Vérifications restantes

Aucun appareil connecté à ADB. Le test de compilation des scripts Android et des variantes de shaders GLES3 et Metal dans l’éditeur ne couvre ni le packaging ni l’exécution sur téléphone. Aucun APK, AAB ou projet Xcode produit pour cette passe. Temps GPU et FPS mobiles inconnus.

Sur le même appareil et à température stabilisée, reproduire le trajet complet avec chargement et déchargement des territoires, puis un combat dense, une fouille et une réanimation. Vérifier la lisibilité à luminosité modérée et en extérieur, les contrastes sur différentes dalles, le stencil du pont, les écrans étroits et l’overdraw des VFX. Comparer CPU, GPU, mémoire, draw calls et SetPass au même niveau de qualité. Viser 16,67 ms par image sur les appareils capables de 60 FPS et 33,33 ms sur les profils à 30 FPS.
