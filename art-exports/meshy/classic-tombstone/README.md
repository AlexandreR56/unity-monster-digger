# Pierre tombale classique

La [référence de face](../../../art-source/environments/cemetery/3d-references/tombs/classic-front.png)
a été soumise à Meshy T2.5 en image unique. La génération texturée a consommé
15 crédits. Le dossier conserve le GLB, le FBX, l’albédo source et l’aperçu Meshy.

Le maillage de 4 562 triangles a été réduit dans Blender à 1 200 triangles par
décimation, avec les UV conservés, des normales lissées et un pivot au sol.
L’albédo a été contrôlé seul sur la face, les côtés et le dos. Meshy a reproduit
la croix sur les deux faces.

Le [prefab Unity](../../../Assets/MonsterDigger/Art/Cemetery/ClassicTombstone/ClassicTombstone.prefab)
mesure 1,05 unité de haut. Il utilise un albédo importé en 1 024 × 1 024,
QuickOutline à 1.5 et une boîte de collision latérale. La première instance est
placée sur la lisière droite du chemin dans
[Main.unity](../../../Assets/MonsterDigger/Scenes/Main.unity).
