MONSTER DIGGER - WORLD MAP 2D

21 assets demandes + 7 portraits bonus.

map/ : illustration globale sans UI, 2048 x 2048, opaque.
biomes/ : 8 miniatures independantes sans cadenas, 512 x 512, RGBA.
effects/ : brouillard violet 512 x 512, RGBA.
ui/ : 4 icones 256 x 256, RGBA.
boss_silhouettes/ : 7 silhouettes sombres 512 x 512, RGBA.
boss_portraits/ : 7 portraits couleurs 512 x 512, RGBA.

UNITY
Importer les PNG comme Sprite (2D and UI), Sprite Mode Single.
Brouillard : alpha graduel, ne pas utiliser Alpha Clip.
Les marqueurs, cadenas, etats de progression et portraits doivent etre places
dynamiquement. La carte globale est une illustration de reference, pas un plan
metrique ni une topologie de progression validee. Les miniatures constituent
la base de la version modulaire. Ne pas superposer automatiquement les
miniatures sur le fond illustre qui contient deja les biomes.

LIMITES
Les elements independants ont ete detoures depuis des planches generees et
redimensionnes aux dimensions cibles. Les dimensions ne correspondent pas
a une resolution native de generation. Les miniatures 2 et 3 sont moins
detaillees et leurs bases plus plates. Le marqueur joueur est un crâne
encapuchonne generique, pas un portrait exact du fossoyeur.
