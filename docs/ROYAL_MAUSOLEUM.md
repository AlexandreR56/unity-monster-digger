# Mausolée royal et accès vers le marais

Dans `Main`, franchir le pont nord et suivre le cimetière jusqu'au mausolée. Le
Roi des squelettes garde le portail arrière. Sa victoire ouvre les deux battants
et libère le pont vers le marais. Un muret de pierre ferme le bout de la passerelle
et permet de faire demi-tour tant que le marais est en préparation.

## Intégration

- La [scène du cimetière](../Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity)
  contient le [prefab du nouveau mausolée](../Assets/MonsterDigger/Art/Cemetery/Zone02/RoyalMausoleumWalls.prefab).
  Les deux arches étaient déjà ouvertes dans l'export. Le
  [script Blender](../tools/rigging/prepare_royal_mausoleum.py) a élargi localement
  les jambages et réduit la géométrie de 19 663 à 6 288 triangles. L'échelle
  Unity est uniforme. Les murs sont répartis en quatre parties pour permettre
  au système de masquage de traiter l'arche qui occulte le joueur ou un
  compagnon. Le matériau utilise l'albédo 1K et QuickOutline à 1,5.
- Le sol physique reste celui du plateau. Un dallage au-dessus du terrain et
  des colliders simples le long des murs délimitent l'arène. Les flammes
  violettes reprennent les particules des braseros de la zone. Le coffre royal
  est décalé à droite. Le Roi conserve son rig, ses attaques et ses récompenses.
- Les cinq braseros utilisent une flamme violette à plusieurs langues
  animées, avec un cœur plus chaud et des braises qui remontent. Les flammes
  royales sont centrées sur leurs coupes. Chaque effet partage un quad
  de deux triangles et une passe URP avec transparence. Les halos
  existants restent sans lumière temps réel. Le bundle du prefab a
  compilé pour Android OpenGLES3. Le rendu du feu a été validé par le joueur.
- Le portail reprend les deux battants et le cadenas crâne du portail nord,
  avec les chaînes du kit médiéval. Les VFX et le son de rupture existants
  accompagnent l'ouverture en environ quatre secondes. La caméra suit le joueur
  pendant la séquence, qui laisse le butin disponible.
- La preuve de victoire est le reçu sauvegardé `encounter/skeleton-king`.
  La zone rétablit l'état du portail à partir de ce reçu à chaque chargement.
  Une sauvegarde antérieure qui contient le reçu ouvre les battants sans rejouer
  le combat. La carte montre la liaison débloquée, tandis que le marais reste
  hors des destinations de voyage rapide. Le pourcentage du cimetière continue
  d'être calculé à partir de ses objectifs.
- Le pont réutilise `GothicFootbridge`, le décor rocheux et le vide avec
  parallaxe. Le sol physique est continu. Une liaison NavMesh à double sens
  couvre le raccord de rive quand les battants sont ouverts. Le joueur
  franchit la jonction à pied par le système de déplacement existant.
  Les quatre exports Meshy sont conservés avec leurs empreintes et les ZIP
  suivent Git LFS. [Manifeste](../art-exports/meshy/royal-mausoleum-walls/manifest.json)

## Connecter la future zone 3

1. Créer la scène du marais et l'ajouter au profil de build actif. Assigner
   son chemin complet dans `Destination Scene` sur `zone02-to-zone03` dans
   la scène du cimetière. L'identifiant de la carte est `putrid-swamp`.
2. Aligner la rive du marais avec `Zone 03 arrival seam` à
   `(0, 0, 78.64)`. Un MeshCollider de sol à la racine de la nouvelle
   scène doit couvrir la jonction à niveau, y compris les points à
   `x = ±1.35`. Le préchargement commence à proximité de `Zone 03 preload`,
   à `z = 74.7`, après ouverture du portail.
3. Vérifier le franchissement dans les deux sens. La scène additive ouvre
   l'arrêt provisoire dès que son terrain rencontre la jonction. Le retour
   emprunte le même pont et l'ancre `Zone 02 return` est à `z = 72`. Main,
   le joueur et son armée restent résidents. Le marais et la zone 2 se
   déchargent au retour vers la zone sûre après le passage des alliés.
4. Quand le contenu du marais sera jouable, configurer ses repères, sa
   destination de carte et son point de reprise. Les sauvegardes de cette
   itération conservent le point de reprise existant de la zone 2.

## Contrôles effectués

En Play Mode, les scénarios isolés ont exercé la défaite du joueur et la
mort du Roi par injection de dégâts dans le combat existant, le déverrouillage
et l'arrêt sûr sur la passerelle. Une interruption pendant l'animation a
été suivie d'un redémarrage depuis la sauvegarde, avec portail ouvert et
Roi vaincu absent. Une copie de la sauvegarde existante sans victoire est
restée verrouillée. La recette de géométrie finale a vérifié la liaison
dans les deux sens après ouverture et son blocage avant la victoire.
Les scripts Android standard et EverMaker compilent dans Unity 6000.5.3f1.
La recette sur téléphone et les passages avec les plus grandes armées
restent à exécuter.

## Recette reproductible

Ouvrir `Main` en vue Game portrait. Utiliser une nouvelle partie isolée, puis
une copie d'une sauvegarde de zone 2. Observer la première arrivée et ressortir
de l'arène avant de combattre. Essayer de rejoindre le pont au tap et au
joystick avant la victoire, en longeant les deux murs. Revenir avec plusieurs
créatures de tailles différentes et jouer une défaite puis une victoire.
Ramasser le butin, tester l'arrêt du pont et le retour. Rejouer le test en
fermant l'application pendant le mouvement du cadenas, puis vérifier l'ouverture
au retour, l'unicité des récompenses et l'absence de voyage rapide vers le
marais. Répéter depuis une sauvegarde portant déjà le reçu du Roi. Terminer
par un aller-retour sur le pont de la zone 1, le laboratoire, le marchand
et l'inventaire. Sur téléphone, profiler cette traversée avec les créatures
visibles et relever CPU, GPU, mémoire et taille du build.
