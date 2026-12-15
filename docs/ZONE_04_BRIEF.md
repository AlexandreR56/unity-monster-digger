# Monster Digger - World 4 : La nécropole des pharaons

## 1. Mission

Implémenter le quatrième monde de Monster Digger, une nécropole inspirée de l'Égypte ancienne. Il doit être jouable de bout en bout, cohérent avec la carte du monde et identifiable en quelques secondes. Ne pas produire un simple changement de couleur du cimetière des squelettes ou du marécage.

Exécuter les travaux dans le projet Unity existant. Ne pas s'arrêter à un compte rendu, un concept ou une scène de démonstration isolée. Procéder par étapes, vérifier chaque étape et terminer par un rapport de validation factuel.

## 2. Audit obligatoire avant modification

- Lire les instructions du dépôt (AGENTS.md, documentation et conventions existantes), les briefs Markdown des mondes précédents et les corrections disponibles dans `temp-dev` ou son équivalent réel.
- Inspecter les scènes, générateurs, prefabs, matériaux, systèmes de navigation, chargement des territoires, sauvegarde, carte, combats, loot, équipements et économie existants.
- Identifier la nomenclature réelle des territoires : la zone initiale peut porter un index 0. Le présent brief désigne le quatrième territoire jouable, après le marécage et avant le monde suivant. Ne pas décaler les identifiants persistants existants.
- Relever les points d'entrée et de sortie réels du monde 3 et les conditions de déverrouillage existantes.
- Faire un état de référence (compilation, console, captures et mesures disponibles) avant de modifier le projet.
- Ne pas écraser les travaux non commités. Ne pas réinitialiser les scènes ou les données existantes.
- Réutiliser les systèmes et outils de production déjà en place, y compris les scripts de génération et le pipeline Meshy/Blender si nécessaires. Ne pas installer un nouveau framework sans justification.

## 3. Ressources fournies et règles d'import

Rechercher le dossier `MonsterDigger_World04_Egypt` dans `temp-dev` ou dans le chemin où le pack a été déposé. Si le ZIP n'est pas extrait, l'extraire dans le dossier de travail des sources, pas directement dans les assets runtime. Conserver les originaux.

| Fichier | Utilisation |
|---|---|
| `textures/01_sand.png` | Texture de sable principale, 1024 x 1024, issue d'une génération individuelle. Bords égalisés. |
| `textures/02_compacted_sand_derived.png` | Variante compacte, 1024 x 1024, adaptation de la texture de terre originale. |
| `textures/03_excavation_soil_derived.png` | Terre de fouille plus sombre, 1024 x 1024, adaptation de la texture originale. |
| `textures/04_sandstone_paving_PROTOTYPE.png` | Dallage de grès provisoire, extrait d'une petite planche puis agrandi. |
| `textures/05_buried_paving_PROTOTYPE.png` | Transition sable/pierre provisoire, même limitation. |
| `textures/06_hieroglyph_paving_PROTOTYPE.png` | Dallage orné provisoire, même limitation. |
| `decorations/egypt_decoration_sheet_alpha.png` | Planche PNG RGBA détourée, à découper avec marge et à contrôler. |
| `references/01_egypt_overview.png` | Composition générale, référence artistique uniquement. |
| `references/02_egypt_night_reference.png` | Éclairage nocturne, référence artistique uniquement. |
| `references/03_egypt_art_direction_board.png` | Palette, architecture et répertoire de formes. |
| `references/04_egypt_modular_assets_board.png` | Variantes architecturales, transitions, accessoires. |
| `references/05_original_prop_sheet.png` | Source originale non détourée, à conserver hors build. |
| `references/06_ground_composition_reference.png` | Exemple de composition du terrain, pas une texture à appliquer. |

IMPORTANT : les illustrations peuvent montrer un laboratoire, des portails magiques, des marches ou des bâtiments qui ne sont pas prévus dans le gameplay. Ne pas les reproduire littéralement. Le laboratoire principal et le marchand restent à leur emplacement actuel. Ne pas créer un deuxième laboratoire ou un nouveau système de téléportation sans décision explicite.

Les trois textures marquées PROTOTYPE sont des crops agrandis, pas des textures natives 1024. Vérifier leur netteté à la caméra réelle et les remplacer si nécessaire par un matériau de grès de qualité équivalente obtenu à partir des ressources existantes ou d'une texture adaptée. Ne pas présenter ces prototypes comme des textures HD validées.

Découper la planche transparente en sprites indépendants : cailloux, fragments de dalles, plaques de sable, herbes sèches, arbustes, ossements, poteries, ruines basses, etc. Vérifier les contours alpha, l'absence de fond résiduel, le padding, les pivots, la densité de pixels et les overlaps avant l'atlas. Ne pas utiliser les illustrations 2D des grands bâtiments ou des statues comme faux volumes visibles sous tous les angles. Elles servent de références pour les meshes 3D.

Tester toutes les textures en répétition 2x2 et à l'échelle de jeu. Aucun raccord visible, étirement, motif trop répétitif ou bord de planche ne doit rester. Garder les références et fichiers sources lourds hors build.

## 4. Direction artistique

Le style reste celui de Monster Digger : cartoon fantasy tout public, textures peintes à la main, grain doux, formes robustes et lisibles, pierres légèrement facettées, pas de photoréalisme.

Palette indicative :
- sable : ocre doux, beige doré (#C99B5E, #D9B47A) ;
- sable humide/compact et terre : brun terreux (#A77B4C, #90613D) ;
- grès : miel, beige et brun rosé (#C5A276, #95704E) ;
- accents décoratifs : lapis-lazuli, turquoise, or patiné ;
- ombres : brun-violet et bleu nuit, cohérents avec le monde précédent ;
- lumière : ambre chaud pour les lanternes et braseros, magie violette réservée aux événements et éléments importants.

Choisir une ambiance de désert au crépuscule ou de nuit claire. Le sol doit rester suffisamment lumineux pour distinguer personnage, ennemis et butin. Les références en plein jour servent à la composition, pas à imposer une rupture d'éclairage. Ne pas rendre tout orange ou tout violet. Éviter les ombres fortes intégrées dans les textures qui contredisent la lumière Unity.

Le vide sous le territoire conserve son rôle dans la géographie du jeu. Adapter la brume/les nuages existants à une ambiance poussiéreuse chaude, sans remplacer le gouffre par un désert jouable infini. Garder la parallaxe et la caméra habituelles.

## 5. Level design : construire des lieux, puis les chemins

Commencer par un blockout à l'échelle réelle du personnage et de son armée. Comparer la taille et la densité au monde 3. Viser une durée de découverte et de progression comparable ou légèrement supérieure, sans agrandir artificiellement la surface. Les chiffres ci-dessous sont des hypothèses de travail, pas des obligations de chronométrage.

Créer un terrain aux contours organiques, avec une progression principale lisible depuis le pont d'entrée jusqu'au temple royal. Ajouter deux branches secondaires utiles et au moins un raccourci cohérent vers l'entrée si la géographie le permet. Le joueur peut revenir en arrière librement.

| Secteur | Composition et gameplay |
|---|---|
| A - Porte de la nécropole | Deux piliers, statues de gardiens, dunes. Accueil et découverte immédiate du nouveau biome. Première rencontre simple. |
| B - Champ de fouilles | Grandes poches de sable, fragments de poteries, ossements et petits vestiges. Premiers membres de momie. |
| C - Allée des obélisques | Dallage discontinu, colonnes et ombres des ruines. Point de repère central, combats intermédiaires. |
| D - Tombeaux ensablés | Sarcophages, murets bas, jarres canopes. Obstacle à puissance collective et récompense rare. |
| E - Cour du trésor | Enclos de ruines ouvert, coffre gardé. Récompense en or. |
| F - Petite oasis | Palmiers en groupes, petite mare ou dépression humide, végétation basse. Respiration et route secondaire. Si l'eau est introduite, réutiliser celle du marécage. |
| G - Temple du pharaon | Grande cour ouverte sans toiture, repère monumental, combat de boss, sortie verrouillée vers le monde suivant. |

Les positions exactes sont à ajuster aux connexions de la carte. La disposition doit être conçue à la main, même si des outils génèrent les meshes ou décorations. Les secteurs ne doivent pas être séparés par des murs artificiels s'il n'y a pas de raison de gameplay.

Les chemins relient les lieux : sable tassé, dalles de grès dégradées, parties ensevelies, croisements asymétriques, élargissements naturels. Pas de tracé circulaire systématique, de rubans de largeur constante, de grille visible, de chemin répétitif ni de boucle sans destination. Prévoir des zones larges où les créatures combattent sans se bloquer.

Composition : environ 55 % sable et terrain de fouille, 20 % chemin compact, 15 % dallage/ruines basses, 10 % oasis/végétation et autres surfaces. Valeurs artistiques approximatives, non à imposer à la scène. Varier les regroupements de petits objets, laisser de l'espace de respiration et limiter le bruit visuel.

## 6. Bordures et géométrie

Capitaliser sur les corrections des mondes 1 et 2 :
- contours non circulaires, falaises de grès sous les bords, rochers irréguliers, ruines effondrées et fragments de murets visibles ;
- pas de bordure polygonale nue, de barrière uniforme ou de grande plaque rectangulaire masquant le vide ;
- surface visible, colliders, limites navigables et zones de fouille doivent correspondre ;
- aucun spawn, loot ou point de fouille dans le vide ;
- raccords de pont affleurants, sans trou, marches inutiles ni z-fighting ;
- aucune chute punitive : obstacles visibles et collisions cohérentes ;
- adapter et recompiler le générateur réel si le terrain est généré, ne pas réparer uniquement la scène temporaire.

## 7. Meshes et composition 3D

Priorité absolue : réutiliser les meshes existants avec des variantes de matériaux (grès et décoration lapis/or), si leur silhouette convient. Réutiliser les arbres, rochers, braseros, coffres, portails, ponts et systèmes de sarcophages adaptés. Les petits éléments sont traités par decals, atlas et meshes simples.

Si les ressources réellement présentes ne suffisent pas, dresser une liste des nouveaux assets avec le besoin précis, et utiliser les références du pack pour Meshy/Blender. Budget de génération volontairement limité. Propositions prioritaires :
1. Colonne égyptienne modulaire, version entière et cassée issue du même modèle.
2. Obélisque de grès avec gravures stylisées.
3. Statue de gardien Anubis ou sphinx sur socle.
4. Sarcophage égyptien, base creuse et couvercle indépendant (si le modèle existant ne convient pas).
5. Palmier stylisé avec variations de taille et rotation.
6. Temple royal à ciel ouvert (arène), avec façade et deux ouvertures.

Si un modèle existant est utilisable, ne pas le régénérer. Pour chaque génération, contrôler les permissions, le coût et les outils disponibles ; ne pas lancer de générations multiples payantes non nécessaires. Si la génération est bloquée, terminer avec un blockout propre et des prefabs remplaçables et signaler précisément les assets manquants.

Pivots propres, orientation cohérente, échelles physiques, matériaux partagés, UV et textures importées correctement. Colliders simples, LOD si utile. Les éléments hauts doivent utiliser le mécanisme de désoccultation existant. Le temple doit rester ouvert : pas de toit, d'escalier bloquant, de colonnes au centre ni de boss fusionné à la géométrie. Prévoir une sortie royale au fond.

## 8. Gameplay et identité du monde

Conserver la boucle existante : fouille, collecte, dépôt au laboratoire, assemblage, combat, or et améliorations du marchand. Ne pas créer un nouveau système de combat ou d'économie.

Famille principale proposée : momies. Exploiter les meshes, membres, rigs, animations et définitions de loot existants. Vérifier qu'une momie complète est réellement disponible. Les membres équipés rares peuvent être adaptés avec des accessoires égyptiens déjà présents : coiffure de pharaon, bras khopesh stylisé ou bouclier, torse orné. Les accessoires doivent avoir un impact visuel et, si une mécanique existante le prévoit, un impact de gameplay. Ne pas introduire une nouvelle statistique juste pour cette zone. Préserver la compatibilité des six emplacements anatomiques.

Variations d'apparition : momie qui émerge du sable avec poussière, momie couchée qui se relève, momie dormant près d'un tombeau, patrouille. Réutiliser les états et VFX des squelettes. Une première émergence depuis le sable est garantie sur le parcours principal. Aucun ennemi ne doit apparaître sous les pieds du joueur sans signal préalable. Les groupes sont espacés pour permettre la collecte et la retraite.

Option P1 : sarcophage animé qui s'ouvre et libère une momie, seulement si le couvercle indépendant et le comportement existant le permettent. Prévoir une animation sûre, aucune intersection visuelle et pas de doublon de récompense.

Le sable est praticable normalement. Effets de pas et poussière discrets, sans réduction de vitesse imposée ni système de survie. La fouille est autorisée dans les surfaces sablonneuses configurées, pas au milieu des murs et dalles du temple. Conserver les expressions de découverte et de satisfaction existantes, sans expression d'effort pendant la fouille. Si la petite oasis est utilisée, appliquer les règles d'eau peu profonde déjà présentes, pour le joueur et son armée, et garder l'eau profonde non praticable uniquement si cela est clairement matérialisé.

Scarabées et scorpions : décor ou ennemis optionnels uniquement si un système/mesh adapté existe. Ne pas bloquer cette itération sur un nouveau rig ou une nouvelle famille.

## 9. Progression et récompenses

Créer des rencontres progressives à partir des données réelles du monde 3 et des améliorations achetables. Aucun ajustement global des statistiques des autres mondes.

- Première rencontre accessible avec une armée normalement constituée à la sortie du monde 3.
- Première victoire rapide et récompense anatomique lisible, idéalement une pièce de momie.
- Points de fouille et ennemis avec table de loot spécifique au monde, garantissant la possibilité de découvrir la famille momie. Rareté et puissance calibrées par rapport à la progression réelle.
- Tombeau à puissance collective (réutiliser le système de sarcophage) avec indication de puissance actuelle/requise. Ne pas inventer de seuil absolu avant audit des statistiques.
- Coffre gardé contenant de l'or, récompense ponctuelle persistante. Réutiliser les mécanismes de pièces, de collecte et de coffre existants.
- Récompenses rares et éventuellement diamants selon l'économie déjà définie, pas de nouvelle monnaie, pas de récompense de boss répétable accidentellement.
- Le joueur doit pouvoir retourner au laboratoire, changer son armée et revenir naturellement. Conserver la défaite non punitive telle qu'elle existe.

Cible indicative : 15-25 minutes de première progression intéressante jusqu'au boss, à mesurer et ajuster sans attente artificielle. Pas de promesse de rétention ou d'équilibrage sans tests réels.

## 10. Boss : le pharaon maudit

Réutiliser le système de boss du roi des squelettes. Le pharaon est une proposition thématique ; vérifier si un boss momie/pharaon existe déjà et le réutiliser en priorité.

Le temple doit être clairement reconnaissable avant le combat. Grande cour à ciel ouvert permettant le déplacement du joueur et de plusieurs créatures, entrée libre, sortie royale au fond. Les piliers latéraux et les statues ne doivent pas bloquer la caméra ou la navigation.

Boss lisible : silhouette plus grande, animation d'intimidation, portée d'aggro et de poursuite maîtrisée, attaque forte anticipable, feedback de danger et de dégâts. Éviter la mort instantanée de l'armée et le combat illisible. Reprendre le système de recommandation de puissance et d'affichage déjà présent. Si nécessaire, un pouvoir de zone de poussière télégraphié peut être ajouté via les mécanismes d'attaque existants, sans système parallèle.

La mort du boss déclenche une récompense unique et la séquence de déverrouillage existante. Sauvegarder l'état avant qu'une interruption ne permette de dupliquer la récompense ou de rebloquer le portail.

## 11. Connexions des mondes et carte

- Relier le pont sortant du marécage à l'entrée de la nécropole, sans téléportation visible si l'architecture actuelle permet le chargement additif.
- Précharger la scène au moment adapté, suffisamment tôt pour qu'elle soit prête à la traversée. Ne décharger les territoires précédents que lorsque le joueur, l'armée et les dépendances peuvent être déplacés/sauvegardés sans perte.
- Utiliser les identifiants et services réels du projet, aucun nouveau gestionnaire global redondant.
- Le retour doit être possible dans les deux sens sans doublon du joueur ou des monstres, sans perte de loot ou d'état de combat.
- Ajouter les informations et POI du monde à la carte existante : état, boss, coffre, tombeau, découverte et progression, conformément aux conventions réelles.
- Réutiliser le portail à deux battants avec crâne, chaînes et animation d'ouverture. Ne pas changer le verrouillage des mondes précédents.
- Au nord, préparer le pont vers le territoire suivant après la victoire contre le pharaon. Si le monde suivant n'existe pas, sécuriser la fin du pont avec une limite visible. Ne pas développer ce monde ici.

## 12. Performance et sauvegarde

Cible 60 FPS sur l'appareil Android de référence, à mesurer et non à supposer. Comparer le niveau 4 à un niveau existant de densité comparable, dans les mêmes conditions.

Réutiliser les matériaux, atlas, instancing/batching selon le pipeline réel, LOD et pooling de VFX. Limiter lumières temps réel, transparences superposées, shadow casters, post-processing et décor masqué. Pas de mesh complexe par petit caillou, ni de shader de sable coûteux. Ne pas charger les images de concept dans le runtime.

Éviter des scans ou allocations récurrentes par créature/decoration. Utiliser les systèmes de streaming et d'activation existants. Vérifier le temps de chargement, le pic mémoire, le retour arrière, les transitions et la taille du build. Le streaming réduit potentiellement la mémoire en jeu, pas nécessairement la taille installée.

Sauvegarde persistante : déblocages, boss, coffres, tombeaux, état des découvertes et économie selon le modèle existant. Migration non destructive pour les parties déjà avancées. Les identifiants d'assets et de zones persistants doivent rester stables. Aucune réinitialisation de la sauvegarde pour masquer un bug.

## 13. Plan d'exécution et priorités

P0 : audit, intégration des textures et sprites, blockout, composition naturelle, bordures/collisions, connexion au marécage, réutilisation des systèmes, momies et loot, boss/portail, sauvegarde et tests.

P1 : variantes d'architecture et d'apparition, sarcophage animé, oasis, effets de sable, mise en scène du temple et ajustements artistiques.

P2 : secrets supplémentaires, détails d'ambiance et nouveaux accessoires si le socle est validé. Ne pas ajouter de nouvelles mécaniques, monnaies, publicités ou nouveaux écrans dans cette itération.

Ordre : 1) audit et plan, 2) blockout et navigation, 3) décor et DA, 4) contenu gameplay, 5) transition et persistance, 6) tests et polish. Ne pas passer des heures sur une texture avant que le parcours soit validé. Utiliser des substituts clairs si un asset manque, pas de mesh faux ou de résultat présenté comme définitif.

## 14. Tests de réception obligatoires

1. Compilation sans nouvelle erreur et console Unity contrôlée.
2. Nouvelle partie : mondes précédents inchangés, accès au monde 4 impossible avant la condition prévue.
3. Partie existante : déblocages, équipement, monnaie et armée conservés.
4. Traversée marécage -> Égypte puis retour, dans les deux sens et plusieurs fois.
5. Traversée avec différentes tailles d'armée, dont une armée maximale autorisée.
6. Aucun trou, sol invisible, flottement, collision invisible incohérente ou saut de caméra sur les ponts.
7. Carte : position, déblocage, POI, état du boss, sortie suivante cohérents.
8. Revue des chemins et bordures depuis la vue globale puis la caméra de jeu.
9. Aucun point de fouille, ennemi ou loot dans le vide ou dans un obstacle.
10. Fouille : détection, animation, expressions, récompense et transport fonctionnels.
11. Première momie : apparition depuis le sable, combat, loot et intégration au laboratoire.
12. Membre de momie monté sur un hybride compatible, stats et rendu contrôlés.
13. Navigation et retraite lors d'un combat à proximité de ruines et de bordures.
14. Tombeau : puissance insuffisante, puissance suffisante, ouverture et persistance.
15. Sarcophage réellement creux, couvercle indépendant, pas de z-fighting.
16. Coffre gardé : attribution de l'or une seule fois.
17. Boss : difficulté progressive, télégraphe, fuite et retour, victoire.
18. Ouverture du portail royal et pont vers la limite temporaire du territoire suivant.
19. Relance du jeu avant et après la victoire, aucune régression d'état.
20. Occlusion des joueurs/alliés par colonnes, palmiers et murs.
21. Répétition des textures et qualité des sprites à la caméra réelle.
22. Tests mémoire et FPS, chargement/déchargement, comparaison taille du build si possible.
23. Test complet du monde depuis une sauvegarde représentative du joueur normal.

## 15. Livrables attendus

- Scène et prefabs intégrés au projet réel, configuration de progression et de loot, références à jour.
- Sources originales conservées, assets runtime optimisés, manifeste des textures/sprites/meshes utilisés et remplacés.
- Captures de la vue globale, de l'entrée, du champ de fouilles, des tombeaux, du coffre et de l'arène à la caméra du joueur.
- Rapport concis : fichiers modifiés, décisions, assets manquants, mesures, tests exécutés et résultats. Distinguer vérifié, non vérifié et bloqué. Ne pas déclarer une cible FPS atteinte sans mesure sur appareil.

Le résultat doit être un monde de Monster Digger à part entière, pas un décor égyptien superposé à un terrain vide. Priorité à la qualité de composition, à la lisibilité et à la continuité avec les trois premiers territoires.
