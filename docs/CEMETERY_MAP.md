# Carte du cimetière

La [vue de référence](../art-source/environments/cemetery/2d/cemetery-overview-reference.png)
place l’entrée au sud, l’allée au centre, le laboratoire au fond du premier
enclos et un passage latéral derrière une grille. La carte est dans
[Main.unity](../Assets/MonsterDigger/Scenes/Main.unity).

La [zone 02 additive](ZONE_02_BLOCKOUT.md) utilise le portail nord comme
unique sortie de la zone sûre. Les trois anciennes ouvertures latérales et
sud sont devenues des sections fixes de muret et de grille.

| Secteur | Composition | Accès |
| --- | --- | --- |
| 1. Entrée et laboratoire | Allée existante, petites clairières de tombes, terrasse pavée du laboratoire et emplacement de l’arène | Ouvert au départ |
| 2. Vieux cimetière | Boucles de terre irrégulières autour des sépultures, bosquets d’arbres morts et ruine basse | Quatre passages du premier enclos |
| 3. Nécropole | Allées pavées et cour avec îlot funéraire. Les chemins secondaires rejoignent les portes et le pourtour | Cinq passages dans la séparation orientale |

Les groupes `Sector 2 Gates` et `Sector 3 Gates` sont actifs dans
`Cemetery Layout`. Chaque groupe contient les vantaux et les colliders qui
ferment les passages. Pour prévisualiser l’extension pendant le Play Mode,
désactiver le groupe du secteur 2, puis celui du secteur 3. Les murs restent
en place et les secteurs précédents restent accessibles. L’achat des secteurs
et les conditions de progression seront raccordés selon le game design.

## Dimensions et recette

Le contour irrégulier vise un diamètre jouable de 180 unités. Le fossoyeur
sprinte à 3 unités par seconde. Le Terrain de 230 × 230 unités laisse une
marge de rendu au-delà de l’enceinte. La capsule du joueur reste sur le
plan horizontal.

Avec toutes les grilles ouvertes, les huit diamètres échantillonnés tous les
22,5° représentent de 179,04 à 183,38 unités de parcours navigable.
Le calcul donne de 59,80 à 61,25 secondes à partir de la vitesse et de
l’accélération du prefab. Le calcul du parcours utilise les colliders de
`Main` et prend en compte la largeur de la capsule. La vérification atteint
la terrasse dès le départ. Le vieux cimetière devient accessible à la
première ouverture et la cour de la nécropole à la seconde.

La capsule Unity a rejoué chacun des huit diamètres dans les deux sens, avec
les colliders de la scène, en mode édition. Les 16 traversées simulées vont
de 59,78 à 61,22 secondes avant la réimplantation du mobilier des enceintes.
Après cette réimplantation, une capsule a vérifié en mode édition les neuf
passages fermés et le dégagement au retrait de leur collider de portail.

## Itération

`Cemetery Layout` regroupe les enceintes, les passages et les décors par
secteur. Les accessoires réutilisables sont dans
[`Art/Cemetery/Props`](../Assets/MonsterDigger/Art/Cemetery/Props).
Les cinq couches de sol restent éditables avec **Cemetery Ground → Paint
Terrain → Paint Texture**. La composition est enregistrée dans
`ExpandedCemeteryGround.asset`. La terrasse accueille le laboratoire au
point indiqué par le cube de repère. Le point de dépôt se trouve à l’entrée.

La réimplantation utilise des sections plus courtes, des portails à 60 % de
leur largeur précédente et des murs d’environ 76 % de l’épaisseur précédente.
Les poteaux suivent les ouvertures resserrées. Les raccords permanents restent
en place quand les groupes de grilles sont désactivés.

La commande **Tools → Monster Digger → Build cemetery map** utilise
`CemeteryMapLayout.cs` pour les chemins et passages, puis
`CemeteryMapDecoration.cs` pour les accessoires. Elle prépare la carte
sur une scène issue du terrain de départ. Les retouches de la carte
existante se font directement dans `Main`.
