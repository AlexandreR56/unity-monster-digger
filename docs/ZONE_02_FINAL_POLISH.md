# Finalisation du monde 2

Le [cahier des charges d’origine](ZONE_02_FINAL_POLISH_BRIEF.md) est archivé
à l’identique. La vidéo du 15 décembre montre les dessus plats des tombeaux
ouverts vers 50 s et 57 s, ainsi que l’ampleur des effets de combat vers 29 s.

## Rencontres et combat

`Main` conserve les six identifiants de rencontre et les mêmes récompenses.
Le premier squelette est enfoui près de l’arrivée du pont. Le squelette de
l’enclos patrouille sur un aller-retour court. Le squelette du cimetière bas
repose au sol. Le guerrier s’appuie près de la pierre tombale du secteur ouest.
Le Roi et le gardien du coffre conservent leurs rencontres.

Avant cette itération, la première rencontre était affaissée. La seule
apparition enfouie se trouvait à l’ouest et déplaçait la racine du rig sous
le sol. Les positions et poses des quatre rencontres s’éditent dans
`Main > GameManager > Army Sector`. Le générateur **Install Zone 02 gameplay**
reproduit cette disposition. **Apply Zone 02 encounter staging** applique ces
réglages à la scène enregistrée.

L’approche vérifie le sol, la ligne de vue et le NavMesh existant. Une première
projection de terre annonce le réveil. Le nuage de terre réutilise le sprite
peint de la pelle et les copeaux existants lorsque la main perce la surface.
Son SpriteRenderer est réemployé entre les apparitions. Le premier squelette
surgit sur le côté de l’allée, au-delà de l’arche. L’animation agit sur le
bassin et les os.
La racine n’est déplacée que pour se placer sur la surface navigable avant
l’apparition. Le combat commence après la pose de transition. Les variantes
rapide et lente durent 1,55 s et 1,92 s par défaut. La variante lente se règle
avec **Slow Emergence**. Le budget simultané vaut une apparition par défaut.
Trois amas de crânes et d’os près des pierres tombales enrichissent le décor.

Les compagnons de mêlée se répartissent sur huit positions autour de leur
cible. Le combat privilégie les places accessibles et libère les places
quand un compagnon change de cible ou se replie. La garde et les attaques
orientent les bras et avant-bras dans le repère du corps du rig Auto-Rig Pro.
Le bras libre reste abaissé et fléchi. Les tirs conservent leur portée.
Les particules d’impact sont à 62 % de leur échelle précédente et
les particules d’âme à 52 %. Les signaux du Roi et les reçus de victoire
utilisent les systèmes existants. L’achat Command est encore désactivé
dans le marchand et ne fixe pas de taille maximale d’armée.

## Sarcophages et fouilles

Le script Blender `tools/rigging/prepare_army_tomb.py` découpait le modèle
à une hauteur de 0,44 et remplissait les ouvertures des deux parties.
Le remplissage du corps produisait la surface au niveau du rebord.
Le script reconstruit `army-tomb.fbx` avec des parois intérieures en pierre
et un fond à 0,13 dans le repère du maillage. Quatre rayons de contrôle
vérifient le fond après l’opération booléenne. Les UV de l’intérieur
réutilisent l’atlas de pierre. Le modèle d’origine, les références du FBX
jouable et les colliders existants sont conservés. Le couvercle se soulève
légèrement, glisse au-delà du rebord puis tombe à côté du sarcophage.
La pose au sol est également restaurée lors du chargement d’un tombeau déjà
ouvert. Le tombeau collectif ordinaire et le massif utilisent le même corps corrigé.

Le départ de la fouille posait l’expression Focus et le premier impact
posait Effort. Une trouvaille commune ne déclenchait pas Delight dans
la présentation de récompense. L’émoticône de découverte reste raccordée
à la transition du détecteur vers un emplacement révélé. Les étoiles
accompagnent désormais la révélation de toute fouille terminée. Une
interruption efface l’expression et le retour à l’exploration masque la
présentation de la récompense précédente.

## Occultation

`CemeteryOcclusion` utilise le test des triangles des maillages et les blocs
de propriétés existants. Dans la scène additive, les arbres et les statues
désignés ainsi que les quatre sections du mausolée sont autorisés. Le pavage
de l’arène est une surface distincte. L’opacité cible est 32 % et le fondu
dure 0,20 s. Deux échantillons supplémentaires couvrent les épaules et un
court délai évite un retour prématuré à l’opacité. Le déchargement du
territoire libère les triangles mis en cache et restaure les matériaux.
L’écriteau **ZONE 2** et son emblème sont centrés au-dessus de l’arche du pont.

## Fichiers

| Élément | Fichiers concernés |
| --- | --- |
| Scènes | `Main.unity`, `Zone02_AbandonedCemetery.unity` |
| Rencontres et combat | `ArmySector.cs`, `ArmyCombat.cs`, `CreatureArmy.cs`, `CreatureLocomotion.cs`, `Zone02GameplayAuthoring.cs`, `Zone02NaturalAuthoring.cs` |
| Navigation et fondu | `CemeteryTapMovement.cs`, `CemeteryTerritoryStreaming.cs`, `CemeteryOcclusion.cs` |
| Fouilles | `GravediggerExploration.cs`, `ExplorationEffects.cs` |
| Tombeaux | `army-tomb.fbx`, `prepare_army_tomb.py`, `MonumentalTomb.cs` |
| Recette | `Zone02CompositionReview.cs` |

## Recette

Blender 5.1.2 a exécuté les quatre mesures verticales du fond. Unity
6000.5.3f1 a compilé les scripts et exécuté **Validate Zone 02 walkable
layout** dans une copie isolée. La recette vérifie les dix emplacements
de fouille, les quatre positions de rencontre, la patrouille, le pont
et les chemins jusqu’à l’arène royale avant et après ouverture du portail.
Les deux fonds de sarcophage ont été mesurés sous le rebord et au-dessus du
sol dans les instances de `Main`.

| Scénarios du brief | Contrôles effectués |
| --- | --- |
| T01 à T08 | Profil neuf, ouverture du portail préparée par la recette, traversée sans armée, deux variantes d’émergence avec nuage brun, repli, réveil des deux squelettes au repos et patrouille. La première réanimation complète reste à rejouer. |
| T09 à T11 | Les compagnons ont ouvert les deux sarcophages par leur puissance collective. Les cavités sont visibles depuis la caméra de jeu et les récompenses ont été créées. Les deux couvercles reposent à 0,018 m du sol. Le ramassage en reprise reste à vérifier. |
| T12 à T15 | Surprise à la révélation, aucun déclenchement de l’expression d’effort dans la fouille exercée, interruption puis reprise, étoiles à la réussite. Sac plein et autres vitesses de fouille restent à rejouer. |
| T16 et T17 | Victoire avec un compagnon, puis contre le Roi avec trois compagnons et des positions distinctes. Les bras du premier squelette et de ses alliés restent hors de l’axe de T-pose pendant la frappe. À l’arrêt à Z 27,2, 16 des 20 compagnons du test de charge avaient atteint l’autre rive après deux secondes. Les passages avec une grande armée et la récupération d’une âme restent à reprendre. |
| T18 à T22 | Fondu puis restauration d’un arbre en jeu. La statue et les quatre sections du mausolée sont enregistrées par le système. Un déchargement a préservé les six rencontres. Les autres occultations, interfaces, cycles de chargement et retours après défaite restent à rejouer. |
| T23 à T26 | Défaite du Roi en combat automatique, ouverture du portail arrière, fermeture provisoire du pont en place. Une sauvegarde de schéma 4 a restauré trois compagnons. La relance après victoire a restauré le reçu, laissé le portail ouvert et écarté la réapparition du Roi. Les anciens achats restent à contrôler. |
| T27 et T28 | Le placement, les chemins et les cavités ont été régénérés et vérifiés dans la copie d’édition. Unity a compilé les scripts Android standard et EverMaker. Les marqueurs du Profiler, en éditeur avec trois compagnons, donnent 30,1 µs en médiane et 43,8 µs au 95e percentile pour le combat, 3,6 µs et 543,0 µs pour l’occultation. La comparaison avant/après reste ouverte, le script de recette de la version de référence dépendait d’un champ ajouté pendant cette itération. Aucune mesure sur téléphone. |

La [vidéo de l’émergence](../Temp-agent/Zone02Final/recordings/Zone02-emergence_Main_2026-12-15_07-43-43-288_dd30b5.mp4)
et les captures du [combat](../Temp-agent/Zone02Final/combat-skeleton-arms.png),
du [tombeau](../Temp-agent/Zone02Final/tomb-open.png) et
du [tombeau massif](../Temp-agent/Zone02Final/tomb-large-open.png) sont dans
le dossier local de recette. Les paires d’images avant et après y sont
également disponibles pour les sarcophages et l’arbre occultant.
