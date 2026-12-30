# Monster Digger - World 6 : Infernal Lands

## 1. Mission

Développe le sixième monde de Monster Digger, les Terres infernales, après la Forêt des loups. Le boss est le Diable (Devil / Demon Lord selon la nomenclature existante).

Ce monde doit être vaste, lumineux, facilement lisible sur téléphone et offrir une nouveauté concrète de gameplay : plusieurs grands plateaux de roche volcanique séparés par des rivières de lave. Ils sont reliés par des ponts de pierre initialement cassés, que le joueur reconstruit en dépensant 10 pièces d'or par pont.

Il faut également ajouter deux nouvelles familles anatomiques humanoïdes : le Cendré (Ashborn) et le Garde infernal (Infernal Guard). Leurs six membres doivent pouvoir être récupérés et utilisés pour créer des monstres hybrides dans le laboratoire avec ceux des précédents mondes.

Le résultat doit être jouable dans le vrai projet, pas seulement un blockout ou une scène de démonstration. Respecte toutes les conventions et corrections des mondes précédents. Ne réécris pas les fonctionnalités centrales qui marchent déjà.

## 2. Audit et reprise de l'existant

Avant toute modification :
- Lire AGENTS.md et les directives précédentes disponibles dans le projet et temp-dev, en particulier les briefs des mondes 1 à 5, les corrections de limites de terrain, les transitions, le rig modulaire, l'UI du laboratoire, le marchand et la refonte lumineuse récente.
- Inspecter l'implémentation actuelle et prendre comme référence la version la plus récente, même si un ancien brief disait de rendre le jeu plus sombre.
- Identifier la nomenclature réelle des scènes, les IDs et le portail de sortie du monde 5. World 6 désigne le territoire après la forêt, indépendamment de l'index interne.
- Mesurer la surface réellement praticable du monde 5 et la taille maximale des groupes de monstres. Relever les performances existantes, le budget mémoire, les contraintes mobiles et le coût des assets déjà chargés.
- Identifier les systèmes de construction/paiement, wallet, animation de collecte et dépenses de pièces, sauvegarde, navigation de l'armée, streaming, points de fouille, coffres, loot, boss et carte.
- Inventorier les meshes et prefabs réutilisables : falaises, pierres, arbres morts, arches, statues, ruines, ponts, portail à double battant, cadenas crâne, chaînes, torches, braseros, pièces d'or, effets JMO et UI.
- Identifier le squelette commun et les conventions d'import, découpe, rigging, poids et génération des icônes de pièces. Vérifier si les assets du démon existant, du golem et des autres créatures peuvent servir de base sans ajouter de doublons inutiles.
- Préserver les changements non commités. Aucune opération Git destructive.

## 3. Ressources fournies dans ce répertoire

Le répertoire peut être déposé dans temp-dev. Utilise les fichiers suivants comme sources, puis importe les ressources nécessaires au runtime dans les dossiers appropriés du projet. Ne mets pas toutes les références ou sources HD dans le build.

| Fichier | Usage |
| --- | --- |
| textures/01_volcanic_ash.png | Terrain excavable, rouge terre cuite |
| textures/02_compact_basalt.png | Roches basses et sentiers, mauve-gris |
| textures/03_infernal_paving.png | Dalles de temple et ruines |
| textures/04_lava.png | Surface de lave non praticable |
| decals/01_ground_decals.png | Cailloux, cendres, fissures, trous de fouille, ossements |
| decals/02_decor_transitions.png | Pierres, cristaux, végétation sèche, transitions terre/basalte/dalles, chaînes, rune |
| references/01_gameplay_reference.png | Référence de composition à hauteur de caméra gameplay |
| references/02_plateau_network.png | Référence principale du monde fracturé et des ponts |
| meshy/01_ashborn_turnaround.png | Cendré, face/profil/dos, T-pose |
| meshy/02_infernal_guard_turnaround.png | Garde infernal, face/profil/dos, T-pose |
| meshy/03_devil_boss_turnaround.png | Diable, face/profil/dos, T-pose |
| meshy/04_stone_bridge_modular.png | Pont intact, culées cassées et emplacement de construction |
| da_reference/frankenstein_front.webp | DA et proportions de référence des monstres |
| da_reference/frankenstein_side.webp | Référence de profil |
| da_reference/frankenstein_back.webp | Référence arrière |

Les illustrations de composition ne sont pas des textures de terrain, des level designs métriques rigides, ni une instruction de reproduire chaque détail. La vue globale peut montrer des ponts complets, mais le jeu doit démarrer avec les sept ponts payants cassés conformément à ce brief. Le plateau de paiement doit toujours se trouver du côté déjà accessible.

Les quatre textures fournies sont carrées en résolution native 1254 x 1254. Les deux planches 2D et les quatre planches Meshy sont des PNG RGBA. Vérifie les raccords réels des textures en répétition 2x2 et 4x4, car les sources générées ne garantissent pas des bords parfaitement ISO ; traite les éventuelles cassures avant l'intégration. Contrôle les halos/pixels parasites de l'alpha des planches, découpe proprement les éléments et conserve leur contour peint. Adapte les résolutions et la compression à la politique mobile du projet (1024 pour une texture de sol comme point de départ si cohérent), sans écraser les sources originales.

Pour Meshy : séparer les vues front/side/back par crops propres, garder une échelle commune et ajouter les marges transparentes nécessaires si les objets sont proches des bords. Ne soumets pas une planche complète comme une seule vue de modèle. Contrôle la cohérence du résultat 3D avant import.

## 4. Direction artistique et éclairage

La nouvelle DA lumineuse du jeu est impérative. Univers volcanique fantastique, mystérieux mais cartoon, tout public. Éviter la scène nocturne rouge et noire : le joueur, les ennemis, les points de fouille et les récompenses doivent se distinguer immédiatement.

- Sol de terre cuite et cendres chaudes : rouge brique, cuivre et ocre.
- Basalte : gris mauve, violet cendré, bruns désaturés ; pas de noir écrasant.
- Ruines : pierres chaudes légèrement rosées et dorées, texture peinte.
- Lave : orange vif et jaune, valorisée par contraste avec les terrains, mais pas partout.
- Cristaux : touches dorées ou soufre, garder une différence visuelle nette avec les récompenses et indicateurs.
- Éclairage diurne chaud, ombres douces contrastées, ambiance légère peach/lavande dans le lointain. Adapter aux réglages réels des mondes déjà validés.

Conserve le grain peint à la main, les textures plates du sol enrichies de decals, les formes cartoon épaisses et le rendu de personnages inspiré du Frankenstein fourni : lignes sombres dessinées, grosse tête, mains et pieds massifs, texture mate peu réaliste. N'ajoute ni éclairs, flammes incrustées, fumée ou lueur aux modèles de créatures et de bâtiments si ces effets doivent être gérés par les VFX.

La lave et les zones praticables doivent se différencier par couleur, hauteur, bordures physiques et géométrie. Le soleil est la lumière principale : la lave peut utiliser une légère émission, mais éviter une lumière dynamique et des ombres pour chaque source.

## 5. Level design : huit plateaux reliés par sept ponts

Ce n'est plus une île unique : le monde est un réseau de huit morceaux de terrain rocheux, irréguliers et naturellement fracturés, entourés d'une grande étendue de lave. Pas de forme littérale de puzzle, pas de petites dalles à sauter. Ce sont de véritables plateaux, chacun assez grand pour explorer, creuser et combattre avec une armée.

Viser une surface praticable totale comparable au monde 5, voire 25 % de plus si cela apporte un vrai intérêt d'exploration et si les performances le permettent. Cette fourchette est une recommandation, pas une obligation de gonfler artificiellement la taille du niveau. Le monde doit paraître vaste grâce à sa composition et sa progression, pas par des trajets vides. Calcule la surface réelle hors lave et obstacles et adapte les dimensions à l'échelle du joueur.

Proposition de structure de départ (orientation à adapter à la géographie actuelle) :

| Plateau | Identité | Fonction |
| --- | --- | --- |
| A - Lisière des cendres | Arrivée depuis la forêt, plaines rouges, premiers ennemis | Première fouille et apprentissage du système de pont |
| B - Carrière de soufre | Cristaux, rochers, petit camp abandonné | Exploration et ressources, liaison vers le plateau central |
| C - Plaine du basalte | Grande zone ouverte, chemins sinueux | Carrefour central et combats intermédiaires |
| D - Ruines des arches | Vestiges, piliers, petites cours | Fouilles rares, Garde infernal |
| E - Vallon des cendres | Dépôts stratifiés, gros rochers, cheminements ouverts | Branche optionnelle, coffre/récompense |
| F - Sanctuaire infernal | Entrée de temple, braseros, ruines et écussons | Combats plus avancés et récompense |
| G - Belvédère du cratère | Lave visible, roches monumentales, large aire de combat | Dernières découvertes et préparation au boss |
| H - Arène du Diable | Grande plateforme dégagée, arène ronde sans toit | Combat final et accès au monde 7 |

Proposition de graphe :
- Pont 01 : A vers B
- Pont 02 : A vers C
- Pont 03 : B vers E
- Pont 04 : C vers D
- Pont 05 : C vers F
- Pont 06 : D vers G
- Pont 07 : F vers H

Le graphe est volontairement ramifié : le joueur peut débloquer différents itinéraires puis revenir, plutôt que suivre un seul couloir. L'arène doit être accessible par une progression équilibrée ; si nécessaire, réorganiser le graphe pour faire de G une étape de l'itinéraire principal ou un lieu optionnel attractif. Toutes les plateformes doivent être atteignables avec les sept ponts. Ne transforme pas les sept ponts en sept dépenses obligatoires pour finir le boss si certains plateaux sont prévus comme branches optionnelles. L'objectif est que le joueur ait envie d'explorer aussi les branches.

Le pont d'entrée forestier et le portail de sortie vers le monde 7 restent distincts des sept ponts internes à reconstruire. Le passage vers le monde 7 est verrouillé par le boss et ne nécessite pas de refaire un autre paiement arbitraire.

### Composition et circulation

Majorité du terrain praticable et dégagé. Créer d'abord les surfaces de navigation et leurs chemins, puis composer le décor. Les plaines de fouille comportent quelques groupes de rochers, cristaux et plantes sèches en périphérie ; ne pas recouvrir le sol d'objets.

Relier les chemins de basalte aux véritables destinations, aux ponts et aux ruines. Éviter les routes en quadrillage, les cassures abruptes et les objets qui flottent sur le vide. Construire des limites naturelles avec falaises de roche, rochers bas et culées. La lave se trouve sous les plateaux, jamais au niveau des zones de fouille. Aucun obstacle invisible au milieu d'une surface paraissant praticable.

Valider le déplacement de toute l'armée sur les ponts et dans les arènes. Les ponts sont larges, stables, suffisamment courts et leur surface est adaptée à la locomotion actuelle. Pas de saut, pas de plateforme mobile, pas de nage dans la lave.

## 6. Nouvelle mécanique : reconstruction de ponts par paiement

### Règles non négociables

- Sept ponts de pierre payants au lancement de ce monde, chacun initialement cassé et infranchissable.
- Prix fixe de **10 pièces d'or par pont**, sans augmentation progressive et sans monnaie additionnelle.
- Coût maximal pour reconstruire les sept : 70 pièces d'or.
- Chaque pont reste définitivement construit après paiement complet, y compris au retour dans le monde et après redémarrage du jeu.
- Les autres zones et anciens ponts conservent leur logique actuelle.
- Un seul paiement par pont, jamais 10 par direction ou 10 à chaque passage.
- Aucun paiement par publicité obligatoire, aucune restriction artificielle de temps.
- Préserver la monnaie du jeu et utiliser ses vrais services de wallet et de sauvegarde.

### Présentation en état cassé

Avant la reconstruction, le joueur voit les deux extrémités du pont, avec de vraies ruptures de maçonnerie et la lave visible entre elles. Le passage doit être physiquement bloqué, sans possibilité de traverser un trou invisible ou de faire tomber l'armée.

Un emplacement de paiement au sol est installé près de l'entrée du pont, mais sur la surface déjà accessible, suffisamment loin du bord pour ne pas générer d'accident. Utilise le style de pad et d'UI existant si disponible.

Au-dessus ou directement sur ce pad :
- Une grande icône de pièce d'or utilisée dans le reste du jeu.
- Le nombre de pièces restant à payer, initialement 10.
- Une petite pile de pièces physiques ou un équivalent 3D au sol, qui grandit pendant la dépense.
- Une légère indication visuelle d'interaction si nécessaire, sans ajouter un texte de tutoriel envahissant.

Le pad de la première construction doit être naturellement visible et facile à atteindre. Les autres reprennent le même code visuel. Si les deux côtés d'un pont sont accessibles via un autre itinéraire, les deux pads éventuels partagent exactement le même état persistant ; pas de paiement dupliqué. Privilégier un seul pad si suffisant.

### Paiement animé

Réutilise le système de dépenses de pièces du framework Brototo/Evermaker et sa façon habituelle de déclencher un achat par proximité/présence sur la zone.

Quand le joueur entre volontairement dans le pad :
1. Vérifier le nombre de pièces restantes et son solde disponible.
2. Chaque pièce réellement dépensée part visuellement du joueur, de son inventaire ou du compteur d'or (selon les conventions existantes), se dirige vers la pile au sol et l'agrandit.
3. Le compteur restant décroît de 10 à 9, 8, etc. Le wallet diminue au même rythme réel.
4. Retour sonore et visuel bref à chaque dépôt. Utilise le SFX de pièce existant, des timings rapides et un pool de pièces visuelles. Si paiement de 10 pièces complet, viser environ 0,7 à 1,3 seconde, sans attente frustrante.
5. Le paiement cesse si le joueur quitte volontairement le pad, si le solde atteint zéro ou si le coût restant est zéro.
6. Si le joueur possède seulement 4 pièces, dépenser au maximum 4, conserver la pile et afficher 6 restant. Lorsqu'il revient avec de l'or, poursuivre depuis 6, jamais depuis 10.

Pour éviter les doubles dépenses, le paiement doit être centralisé dans une transaction cohérente (wallet et nouvel état de construction). La trajectoire de la pièce est une représentation du paiement réellement enregistré, pas une seconde consommation de monnaie. Les callbacks d'animation n'ont pas le droit de réaliser une nouvelle transaction. Gérer les entrées/sorties rapides du trigger, le changement de scène, l'arrêt de l'application et les chargements des sauvegardes. Une créature alliée, une pièce au sol ou un ennemi ne doit jamais pouvoir déclencher le paiement.

Utiliser l'économie existante pour permettre au joueur de trouver au moins les 10 pièces nécessaires à son prochain pont viable dans les territoires déjà accessibles, ou de revenir librement au laboratoire/aux zones antérieures. Aucun blocage faute d'or. Préserver le prix explicitement demandé même si le joueur arrive avec une réserve importante : ce système sert aussi de progression satisfaisante, pas uniquement de sink économique.

### Reconstruction

Au moment où la dernière pièce est réellement payée :
- Bloquer immédiatement toute nouvelle dépense.
- Déclencher une courte reconstruction satisfaisante : les blocs de pierre du tablier et des parapets se remettent progressivement en place, avec un peu de poussière et un impact doux. Une animation de montage en 0,7 à 1,5 seconde est préférable à une apparition instantanée.
- La pile de pièces visuelles disparaît (ou est absorbée) à la confirmation, le prix et le pad se désactivent proprement.
- Faire coïncider exactement les meshes intacts avec les culées et le niveau des plateaux. Éviter l'impression qu'un pont entier flotte ou tombe sur le joueur.
- Activer les colliders et les liens de navigation seulement quand le pont est définitivement praticable. Retirer les obstacles de l'état cassé et rendre accessible le nouveau plateau.
- Ne pas retirer de force le contrôle du joueur ni déplacer la caméra en mode cinématique. Le joueur doit pouvoir avancer directement quand le pont est terminé. Garder l'animation visible à la caméra de jeu.

Le système doit rester data-driven : un prefab de pont constructible, deux états visuels principaux, des références à ses culées/plateaux et un ID persistant unique. Ne pas écrire sept scripts indépendants.

### Sauvegarde et streaming

Pour chaque pont, enregistrer l'ID stable et le nombre de pièces payées (0 à 10). Dériver l'état final de ce montant. Une sauvegarde ancienne qui ne connaît pas encore World 6 initialise les ponts à zéro, sans réinitialiser la progression des autres mondes.

Si paiement complet sauvegardé mais animation interrompue, recharger directement l'état construit sans nouvelle dépense. Si paiement partiel, afficher le vrai reste et reconstruire la pile visuelle. Ne pas persister les GameObjects de pièces individuelles : dériver leur nombre/hauteur du montant. Aucun reset si le chunk est déchargé.

Réutiliser le système de navigation actuel (NavMesh ou équivalent), par exemple contrôler la connexion entre deux surfaces par lien existant activé par état du pont, sans recalcul global coûteux à chaque achat. Vérifier que les alliés ne suivent pas le joueur à travers la lave et ne restent pas bloqués quand un nouveau pont devient accessible.

Mettre à jour la carte existante : plateaux, passages, ponts cassés/construits, indicateur de zones non accessibles et boss. Pas de nouveau système concurrent.

## 7. Modélisation environnementale et Meshy

Chercher dans les assets déjà disponibles avant de générer de nouveaux modèles. Utiliser Blender pour les formes simples et le découpage modulaire.

| Ressource | Priorité | Traitement |
| --- | --- | --- |
| Pont de pierre intact | P0 | Référence meshy/04_stone_bridge_modular.png. Générer séparément le module principal, puis adapter dans Blender à la largeur du joueur et de l'armée ; tablier plat, parapets bas, colliders simples |
| Culées de pont cassé | P0 | Découper/modéliser à partir du pont principal, débris raccordés aux deux extrémités, mêmes pivots et matériaux |
| Pad de paiement | P0 | Modèle simple de dalle carrée à coins de pierre ; Blender/Unity, pas forcément Meshy |
| Falaise volcanique modulaire | P0 | Réutiliser les falaises/rochers existants et adapter matériaux ; sinon générer un seul module déclinable |
| Grand groupe de cristaux | P1 | Cristaux de soufre stylisés, générer seulement si aucun modèle compatible |
| Entrée de temple infernal | P1 | Arche en pierre rouge, emblème démoniaque, 2 piliers ; les éléments mobiles séparés ; réutiliser les arches existantes quand possible |
| Arène | P0 | Construire avec modules de dallage, piliers, arcs et gradins périphériques existants. Pas de toit, pas d'escalier imposé à l'armée |
| Trident du Diable | P1 | Accessoire indépendant, adapter une arme disponible ou générer si nécessaire |
| Volcan monumental distant | P2 | Seulement si utile et économique. Réutiliser les rochers ; lave et fumée gérées par matériau/VFX séparés |
| Végétation sèche, chaînes, petites pierres | P0/P1 | Sprites et modèles existants, pas de nouvelle génération 3D pour chaque petit détail |

Les deux états du pont doivent être conçus ensemble. Ne génère pas deux ponts sans relation géométrique : partir du même pont intact et découper le modèle en parties modulaires, puis préparer l'état cassé et l'animation. Retouche les collisions et la hauteur dans Unity. Les parties de tablier doivent rester séparables si animation bloc par bloc. Utiliser des prefabs réutilisables ; ne pas créer un modèle différent pour chacun des sept ponts.

## 8. Deux familles humanoïdes et le boss

Respecter strictement les références Frankenstein fournies. Les trois planches meshy sont les versions finales de référence, avec contours dessinés et textures granuleuses, et remplacent les concepts sculptés précédents.

### Cendré (Ashborn)

Créature humanoïde cendrée mauve, stries orange peintes, grand regard, tête ronde en matière volcanique, petit pagne terracotta. Gabarit proche des créatures existantes, assez agile pour être différenciée du golem.

Rôle proposé : combattant mobile, attaques rapprochées plus rapides avec un petit impact incandescent ; une projection courte de braise peut être ajoutée si le système existant le permet. Ne pas introduire un nouveau système de brûlure complexe si cela n'apporte rien. Ses jambes peuvent améliorer la mobilité si c'est compatible avec les stats actuelles.

### Garde infernal (Infernal Guard)

Créature rouge/terre cuite, petites cornes ivoire, gantelets massifs, armure violette et bronze simple. Silhouette robuste et immédiatement identifiable.

Rôle proposé : combattant lourd, frontal, coups puissants de gantelets avec un impact clair ou un petit balayage. Torse/bras potentiellement plus résistants ou puissants selon les caractéristiques réellement disponibles. Ne pas le transformer en simple recoloration du Cendré.

### Diable (Devil / Demon Lord)

Boss rouge, grandes cornes sombres et armure violette/or. Plus imposant que ses serviteurs, mais conserve un gabarit d'animation humanoïde compatible. Un trident séparé est possible si un modèle et une animation fonctionnels sont disponibles. Ne pas générer de flammes intégrées dans sa mesh.

Rôle : boss final avec attaques lisibles et anticipation. Deux attaques principales possibles : frappe lourde/balayage et frappe au sol avec courte zone télégraphiée. Une attaque de trident est facultative. Réutiliser les systèmes de boss, d'aggro, de dégâts, de récupération et de récompenses existants. Pas de mécanique de combat à commandes multiples, pas d'attaque qui inflige un dégât invisible.

L'arène doit rester suffisamment vaste pour la plus grande armée autorisée. Pas de corniches invisibles, pas de lava dans sa surface principale, lumière de jour. Après la victoire, donner la récompense et la clé/crâne selon le système existant, puis ouvrir le portail vers le monde 7 avec l'animation actuelle. Préparer l'entrée vers les Ruines des titans sans implémenter ce monde dans ce chantier.

## 9. Rig, découpe Blender et compatibilité avec le laboratoire

Importer ou générer via Meshy les deux nouveaux humanoïdes et le boss à partir des vues fournies. Ne pas considérer une génération Meshy comme automatiquement riggée ou compatible.

Pour Cendré et Garde infernal :
1. Comparer les dimensions du corps, positions des épaules, hanches, cou, coudes, genoux et pieds avec le squelette de référence réel du jeu (Frankenstein est une référence visuelle, le rig Unity est l'autorité).
2. Retoucher dans Blender si nécessaire pour aligner les articulations. Garder les disproportions visuelles, mais éviter les articulations décalées. Appliquer les transformations et vérifier normales, UV et échelle.
3. Rigger sur l'armature humanoïde existante ou utiliser le pipeline du projet. Réutiliser les animations.
4. Découper les six pièces réelles : tête, torse, bras gauche, bras droit, jambe gauche, jambe droite. Conserver les bons vertex groups, poids, bones, bind poses et orientation. Les accessoires doivent suivre leur pièce anatomique correcte.
5. Fermer proprement les sections visibles, prévenir les interstices, gérer les raccords du cou et des épaules avec les autres familles. Pas de rig indépendant incompatible pour chaque membre.
6. Exporter le modèle et les pièces selon les conventions existantes. Créer leurs configurations persistantes, icônes d'inventaire, propriétés et raretés, en utilisant les systèmes de collecte et d'assemblage actuels.
7. Tester les deux créatures complètes et plusieurs hybrides réels avec des membres de Frankenstein, squelette, momie, loup-garou, démon et golem, selon les familles disponibles.
8. Tester le corps assemblé sur la table, la réanimation ainsi que l'idle, la marche, le combat et les variantes de locomotion incomplète déjà supportées. Vérifier particulièrement les jambes gauche et droite (aucun sommet étiré, point parasite, inversion ou os manquant).

Les deux familles doivent fournir au total 12 types de pièces anatomiques de base (6 chacune), avant variantes de rareté ou équipement. Toutes les pièces déblocables doivent pouvoir être réellement utilisées par le joueur selon les règles de compatibilité déjà présentes. La tête et les membres d'un Cendré doivent fonctionner avec les pièces du Garde infernal et des anciens mondes. Pas de nouveau squelette d'assemblage concurrent.

Le Diable est un boss distinct. Ne le rends pas intégralement craftable par défaut. S'il existe déjà une logique de récompense anatomique de boss, une pièce de boss spéciale peut être proposée sans rendre les deux nouvelles familles inutiles, en préservant les règles de progression.

## 10. Fouilles, loot et progression

Utiliser la boucle existante : détecter -> creuser -> collecter -> laboratoire -> assembler -> combattre -> améliorer son équipement -> progresser.

- Les plateaux comportent de vraies poches de terre volcanique excavable. Le dallage et la lave ne deviennent pas arbitrairement des zones de fouille.
- Utiliser les decals de trous fournis sur le bon terrain, avec des raccords naturels, pas de z-fighting ni impression de tache rectangulaire.
- Conserver le feedback de découverte lors de l'identification du point, retirer tout smiley de difficulté pendant l'effort si la correction précédente l'a déjà fait, et préserver le smiley de satisfaction étoilé en fin de fouille.
- Tables de loot adaptées au niveau avancé, comprenant les nouveaux membres et anciennes pièces pertinentes.
- Cendrés rencontrés sur les premiers plateaux ; Gardes infernaux introduits progressivement dans les ruines et secteurs plus avancés.
- Ajouter de vraies différences entre les combats via les systèmes d'attaque en place. Certains ennemis apparaissent naturellement près d'une formation rocheuse, d'autres patrouillent ou gardent un coffre. Pas de pop injuste sous le joueur ou en pleine fouille.
- Les ponts rendent visible l'exploration à venir et créent une sensation de progression. Chaque plateau a une raison d'être : fouilles, rencontres, coffre, repère ou accès utile. Éviter les remplissages et le farming de 10 pièces obligatoire sans contenu.
- Prévoir une récompense rapide après le premier pont, puis des raisons de débloquer les branches, pas seulement un trajet jusqu'au boss.
- Équilibrer à partir des statistiques des mondes 4 et 5 réellement présents. Ne pas inventer des seuils de puissance sans tester.

## 11. Performances mobiles, navigation et streaming

Le territoire est vaste mais découpé naturellement. Utiliser les plateaux comme unités pratiques d'activation, de préchargement et de mesure, sans imposer une nouvelle scène par plateau si l'architecture actuelle ne le nécessite pas.

- Préserver le gestionnaire de monde et de scènes déjà en place. Le joueur, l'armée et leurs états restent persistants.
- Précharger un plateau voisin assez tôt (notamment pendant l'approche ou la reconstruction du pont), mais éviter de charger simultanément toutes les IA et tous les décors détaillés.
- Ne pas décharger une scène contenant un combat en cours ou une créature persistante nécessaire.
- La lave est un matériau/texture animé léger si possible, avec UV défilantes lentes et simple émission. Pas de simulation fluide, de réflexion temps réel coûteuse, de shader lourd ni de lumière dynamique sur chaque rivière.
- Utiliser instancing/batching, atlas et textures compressées selon le pipeline existant. Les grands obstacles sont 3D, les petits décors au sol peuvent rester en 2D.
- Pouvoir limiter les VFX de lave, poussière, cristaux et combat sur les réglages mobiles.
- Limiter les meshes, sous-matériaux et animation bones additionnels. Réutiliser le pooling de pièces d'or et VFX.
- Profilage : comparer FPS, CPU/GPU, mémoire, taille du build et temps de chargement à la version récente. Viser l'objectif FPS du projet sur son appareil de référence ; ne pas prétendre avoir testé un appareil inaccessible.
- Vérifier les trajets de l'armée sur l'entrée, chaque pont intact, chaque raccord de navigation, la fuite, le retour arrière, les transitions monde 5/6 et la sortie verrouillée.

## 12. Plan d'exécution

1. Audit et mesure du monde 5.
2. Blockout des huit plateaux et des sept ponts, tracé du graphe, validation navigation sur le terrain et sur les passages.
3. Prototype d'UN pont : cassé -> paiement partiel -> sauvegarde/reprise -> 10 pièces -> reconstruction -> traversée de toute l'armée.
4. Réutilisation du prefab pour les six autres ponts, ajout des IDs et intégration de la carte.
5. Habillage du terrain avec le kit 2D, falaises, ruines et lave, conformément aux références et à la nouvelle DA.
6. Import/génération Meshy des deux familles et du boss ; adaptation Blender/rig, test des six pièces de chaque famille dans le labo.
7. Placement des ennemis, loot, récompenses, coffres et boss ; équilibrage et ajustement des branches.
8. Intégration de la transition depuis la forêt et de la sortie vers le monde 7.
9. Tests complets et profilage mobile. Corriger les défauts observés plutôt que livrer un plan théorique.

## 13. Critères d'acceptation

- [ ] World 6 accessible correctement depuis la forêt après son boss.
- [ ] Huit grandes plateformes naturelles, lave en contrebas, chemins organiques, jeu clair et lumineux sur téléphone.
- [ ] Sept ponts initialement cassés, physiquement infranchissables, prix 10 pièces chacun.
- [ ] Chaque paiement réel produit la bonne animation de pièces et décrémente le prix et le wallet exactement du même montant.
- [ ] Paiement partiel sauvegardé, même après rechargement du jeu et des scènes ; pas de double dépense ni de duplication de monnaie.
- [ ] Construction visuellement satisfaisante, collisions et navigation actives au bon moment ; tous les ponts passent l'armée maximale.
- [ ] Joueur non bloqué par manque d'or, possibilité de revenir et explorer les branches.
- [ ] Réutilisation des textures et decals fournis, raccords contrôlés, décors cohérents et pas de répétition visible excessive.
- [ ] Deux nouvelles familles et leurs douze pièces anatomiques de base récupérables, compatibles avec les six slots et les familles précédentes.
- [ ] Diable distinct, animé, combat lisible, récompense et ouverture du portail monde 7.
- [ ] Nouvelle DA claire, même style de créatures que Frankenstein, aucun défaut de rig visible.
- [ ] Anciennes sauvegardes et mondes inchangés, sauf connexions nécessaires.
- [ ] Performances mobiles et taille du build vérifiées autant que l'environnement le permet.

## 14. Livrables

Je veux un monde intégré, jouable et testé, accompagné :
- d'un tableau de chaque plateau, ses accès et ses récompenses ;
- des IDs et états des sept ponts, avec coût et validation des scénarios de paiement ;
- de la liste des modèles existants réutilisés et des assets Meshy réellement générés ou encore nécessaires ;
- de la liste des deux nouvelles familles, leurs pièces, leurs caractéristiques et leurs tests de combinaison ;
- de captures de gameplay, notamment avant/pendant/après reconstruction d'un pont, vue globale du monde, laboratoire et combat du Diable ;
- des résultats de tests et performances, en indiquant explicitement les mesures impossibles à réaliser.

N'engage pas de génération Meshy payante supplémentaire sans autorisation ou configuration déjà autorisée. Si des meshes manquent ou que Blender/Meshy n'est pas accessible, poursuis ce qui est possible avec des assets existants, signale les limites et donne précisément les tâches restantes. Ne présente pas des modèles provisoires comme des assets finaux.
