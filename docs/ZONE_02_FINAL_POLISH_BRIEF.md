# Monster Digger - World 02 Final Polish

## 1. Mission

Tu interviens dans le projet Unity Monster Digger existant. Cette itération doit finaliser le monde 2, le cimetière des squelettes, avant le développement du monde 3.

Il ne s'agit pas d'une refonte du jeu. Corriger les problèmes recensés, améliorer le dynamisme des rencontres et la lisibilité, puis valider le parcours complet. Implémenter réellement les modifications dans le projet, pas uniquement proposer des solutions ou écrire des scripts inutilisés.

Le brief fait suite à la vidéo `MonsterDigger_Main_2026-12-15_06-48-44-741_7998b6.mp4`. Si elle est disponible dans temp-dev, l'utiliser pour reproduire les symptômes. Les causes techniques restent à diagnostiquer.

### Périmètre

- P0 : ennemis squelettes et apparitions depuis le sol.
- P0 : intérieur creux des tombes et sarcophages, suppression des glitches.
- P0 : expressions du fossoyeur lors de la fouille.
- P0 : lisibilité des combats.
- P1 : occultation du joueur par les décors.
- P0 : validation complète et non-régression du monde 2.

Ne pas développer le monde 3 ni la mine de diamants dans cette itération. Ne pas modifier l'économie, le marchand, le système d'assemblage anatomique, le parcours général, les récompenses ou les statistiques sans nécessité démontrée pour corriger un bug. Conserver la caméra perspective actuelle et la DA cartoon gothique peinte à la main.

## 2. Audit et méthode de travail

Avant toute modification :

1. Lire les consignes du dépôt (AGENTS.md et documentation existante), inspecter l'état Git et préserver les modifications utilisateur.
2. Identifier les scènes, générateurs de niveaux, prefabs, ScriptableObjects et systèmes réellement responsables des ennemis, combats, interactions de fouille, expressions, tombeaux, caméra, sauvegarde et streaming des zones.
3. Examiner les assets et animations présents dans le projet et dans temp-dev. Utiliser les outils Unity et le plugin Blender existants lorsque disponibles.
4. Reproduire les bugs dans une partie de test. Capturer l'état initial et noter leurs causes lorsqu'elles sont établies.
5. Modifier les sources de génération si les scènes ou prefabs sont générés automatiquement. Une correction manuelle qui disparaît au prochain rebuild n'est pas acceptable.
6. Réutiliser les systèmes existants. Éviter les managers dupliqués, les nouvelles dépendances et les pipelines parallèles.

Ne pas écraser les meshes sources ni les fichiers d'origine. Produire des variantes corrigées lorsque nécessaire, préserver les GUID et références autant que possible. Ne pas lancer de génération Meshy payante pour cette itération sans validation explicite.

## 3. P0 - Population ennemie et apparition des squelettes

### 3.1 Objectif

Le joueur doit rencontrer régulièrement des squelettes dans le monde 2. Certains semblent morts, d'autres surgissent de terre ou patrouillent. Le cimetière doit paraître vivant et imprévisible sans devenir oppressant.

Vérifier pourquoi les ennemis ou les comportements attendus sont absents ou insuffisamment visibles. Contrôler notamment les points de spawn, les prefabs associés, les conditions d'activation, la sauvegarde, les NavMesh et les événements de chargement additif.

### 3.2 Quatre comportements

| Type | Répartition initiale indicative | Comportement |
|---|---:|---|
| Buried | 40 % | Squelette enfoui qui émerge lorsque le joueur approche |
| Dormant | 30 % | Squelette inerte au sol qui se relève à proximité |
| Patrol | 20 % | Squelette déjà vivant qui patrouille localement |
| Resting | 10 % | Squelette appuyé contre une tombe ou un arbre qui s'anime |

Ces pourcentages concernent les rencontres ennemies ordinaires, pas le boss ni les gardiens scénarisés. Ils doivent être configurables et ne constituent pas une obligation de tirage aléatoire : les premières rencontres peuvent être placées manuellement pour garantir une bonne introduction. Conserver également quelques ossements purement décoratifs qui ne se réveillent jamais.

Ne pas augmenter brutalement la population totale. Si elle est actuellement insuffisante, compléter les points de rencontre par petites unités, en respectant les espaces de fouille et les zones de circulation existantes.

### 3.3 Séquence Buried

Créer une séquence de 1 à 2 secondes environ, ajustable :

- Avant activation, aucun ennemi entier visible au-dessus du sol. Une légère motte, fissure ou quelques os peuvent indiquer sa présence.
- À l'approche du joueur, agitation du sol puis projection localisée de terre et petits cailloux.
- Une main ou des os émergent, puis le squelette sort progressivement et se redresse.
- Courte pose de transition vers le combat, puis activation de son comportement ennemi normal.
- Aucun dégât infligé au joueur avant la fin de l'apparition et le retour à un état de combat valide.

Réutiliser le rig, l'Animator, les animations, particules de terre et VFX existants (JMO si approprié). Si aucune animation de sortie de terre satisfaisante n'existe, créer une transition simple combinant pose animée, décalage visuel vertical et VFX de terre, sans faire traverser de manière visible le squelette entier à travers une surface opaque. Ne pas déplacer verticalement l'agent de navigation pour simuler l'émergence : dissocier le rendu du root de gameplay. Garder la synchronisation avec les événements d'animation.

Proposer au moins deux variantes légères de timing, de pose ou de VFX. Ne pas créer de nouveaux rigs ni d'animations coûteuses si les ressources disponibles permettent un résultat convaincant.

### 3.4 Autres comportements et IA

- Dormant : pose crédible au sol, réveil et redressement avec une transition propre. Ne pas confondre avec les cadavres décoratifs.
- Patrol : parcours court, dans son secteur, sans pénétrer la safe zone.
- Resting : pose appuyée contre un arbre ou une tombe, sans intersection majeure, puis animation de redressement.
- Placer les déclencheurs sur des surfaces de terre ou zones appropriées, jamais sur le pont, dans le vide, sous une dalle intacte ou un obstacle physique.
- Garantir une position valide sur le NavMesh à la fin de chaque apparition.
- Empêcher les déclenchements multiples, les apparitions en chaîne et les attaques simultanées excessives. Utiliser les règles d'aggro et de leash existantes et un budget local configurable si nécessaire.
- Le joueur sans armée peut toujours explorer et battre en retraite. Ne pas introduire de blocage global ou de pénalité supplémentaire.
- Préserver les rencontres du boss et des gardiens de coffre existantes.
- Préserver les règles de respawn déjà prévues. Le chargement/déchargement de scène ne doit pas créer des ennemis ou des récompenses en double.

### 3.5 Critères d'acceptation

Sur une partie neuve, rencontrer au moins un squelette émergeant du sol au cours des premières rencontres du monde 2, sans devoir attendre un tirage aléatoire favorable. Observer les autres comportements en poursuivant l'exploration. Les squelettes doivent être capables de combattre, de mourir et de fournir leurs récompenses habituelles après leur réveil.

## 4. P0 - Réparation des tombes et sarcophages avec Blender

### 4.1 Diagnostic

Le symptôme rapporté est un intérieur plat ou plein après ouverture, accompagné de glitches graphiques. Examiner chaque variante concernée en état fermé, pendant l'ouverture et en état ouvert. Déterminer si le défaut vient de la géométrie, de faces coplanaires (z-fighting), de normales, d'un matériau, d'un objet dupliqué ou du terrain traversant le tombeau.

Ne pas supposer que toutes les variantes sont défectueuses. Identifier et corriger celles qui le sont, notamment les prefabs réellement utilisés dans le monde 2.

### 4.2 Correction 3D

Utiliser le plugin Blender disponible dans le workflow du projet pour retravailler les meshes existantes. Si le plugin n'est pas accessible, utiliser le pipeline Blender local déjà installé si possible. Signaler explicitement tout blocage technique ; ne pas masquer le défaut avec une fausse texture d'intérieur.

- Créer une cavité réelle, visible depuis la caméra de gameplay.
- Supprimer la face supérieure pleine du corps lorsqu'elle obstrue l'ouverture ; reconstruire une lèvre propre et des parois intérieures avec épaisseur.
- Ajouter un fond intérieur situé suffisamment bas, et non une surface au niveau du rebord. La profondeur doit être lisible sans exagérer les proportions.
- Vérifier les normales, la triangulation, les faces dupliquées et coplanaires, les UV et l'orientation des matériaux.
- Conserver la silhouette, le style, les dimensions générales et les textures de pierre existantes. Adapter les UV des nouvelles faces intérieures avec le matériau existant, ou une variante cohérente légèrement plus sombre si nécessaire.
- Conserver le couvercle comme mesh indépendante, son pivot, ses références et son animation d'ouverture.
- Préserver le placement du loot et le fonctionnement de l'interaction à puissance collective. Les récompenses doivent être visibles et récupérables sans flotter ni traverser les parois.
- Vérifier les colliders : pas de collider plein qui bloque une interaction ou une récupération attendue ; ne pas rendre l'intérieur traversable par le joueur si ce n'est pas prévu par le gameplay.

### 4.3 Cas particulier du sol

Si le terrain opaque traverse la cavité, corriger la relation entre le terrain et le tombeau. Privilégier un fond intérieur opaque situé au-dessus du sol lorsque cela suffit et respecte la profondeur apparente. Sinon, corriger localement la géométrie du terrain avec le système existant. Ne pas introduire de découpe globale, de trou visible sous le tombeau ou de modification de collision qui dégrade la navigation.

### 4.4 Intégration Unity

Réimporter proprement les meshes corrigées, mettre à jour les prefabs et les générateurs concernés, conserver les matériaux et paramètres existants autant que possible. Vérifier les animations et événements de loot. Ne pas attribuer automatiquement un nouveau MeshCollider complexe à tous les tombeaux.

Résultat attendu : une tombe fermée conserve son aspect actuel ; une tombe ouverte révèle un vrai volume intérieur propre, sans clignotement, face traversante ou surface plate au niveau du couvercle. Tester depuis plusieurs positions de la caméra réelle du jeu.

## 5. P0 - Expressions du fossoyeur

Réutiliser les expressions personnalisées existantes. Ne pas ajouter d'emojis standards, de nouvelles bulles de texte ou de nouvelle interface.

| Événement | Expression attendue |
|---|---|
| Découverte effective d'un emplacement valide de fouille | Surprise / enthousiasme |
| Pendant la fouille, quelle que soit sa difficulté | Aucune expression d'effort ou de difficulté |
| Fouille terminée avec succès et découverte effective | Satisfaction avec étoiles |
| Annulation, interruption ou échec | Pas de satisfaction artificielle |

### 5.1 Découverte

Afficher le smiley de découverte au moment où le détecteur identifie effectivement un emplacement valide, et non dès qu'un signal vague est détecté. Conserver le feeling existant du détecteur et ses autres feedbacks.

- Une seule expression par découverte d'un même emplacement actif.
- Ne pas redéclencher le smiley chaque frame, ni à chaque entrée/sortie rapide de sa zone.
- Réinitialiser cet état lorsqu'un emplacement distinct est découvert ou qu'un nouveau cycle de découverte valide commence.
- Respecter les situations où le sac est plein et où la fouille n'est pas disponible : ne pas générer de faux signal de réussite.

### 5.2 Fouille en cours

Supprimer spécifiquement le smiley qui représente la difficulté ou l'effort pendant la fouille, quel que soit le niveau de difficulté. Nettoyer les transitions et événements responsables pour empêcher sa réapparition sur les fouilles longues ou difficiles.

Ne pas supprimer les expressions génériques utilisées ailleurs dans le jeu. Conserver l'animation de pelle, le son, les particules, la durée de fouille, les indicateurs existants nécessaires et l'effet des améliorations du marchand.

### 5.3 Réussite

Conserver le smiley avec les étoiles une fois la fouille terminée avec succès. Le synchroniser avec la révélation du membre ou de la récompense, une seule fois par fouille. Ne pas le déclencher si la fouille est interrompue, si la récompense n'est pas attribuée ou sur un ancien événement réémis lors du chargement d'une scène.

Garantir qu'une ancienne expression ne reste pas bloquée à l'écran en cas de déplacement, de combat, d'ouverture d'interface ou de transition de scène. Utiliser le système de priorité et de durée existant si disponible.

## 6. P0 - Lisibilité des combats

Le combat automatique et la constitution d'une armée sont à conserver. Le problème est la superposition des créatures, des effets lumineux et des âmes de monstres éliminés. Il ne faut pas transformer le jeu en combat manuel ou ajouter une nouvelle HUD permanente.

### 6.1 Positionnement des créatures

- Examiner le suivi de groupe, les positions d'attaque et l'évitement local.
- Répartir les combattants de mêlée autour de leur cible avec des positions disponibles, et laisser les attaques à distance utiliser une distance adaptée à leur comportement existant.
- Réduire les superpositions persistantes sans provoquer de tremblements, de congestion ou de séparation excessive de l'armée.
- Réserver assez de place pour le fossoyeur, les accès étroits, les ponts et l'arène du roi squelette.
- Conserver la possibilité de battre en retraite et les règles existantes de rappel/désengagement des monstres.

Adapter les rayons d'agents, positions d'attaque ou paramètres de séparation sur la base de mesures. Ne pas modifier les colliders ou le NavMesh global de manière arbitraire.

### 6.2 Effets et feedbacks

- Réduire les effets de combat qui masquent plusieurs combattants, notamment les flashes et halos trop grands. Conserver un impact visible au contact.
- Respecter les effets spécifiques des membres, armes et attaques existants.
- Conserver la distinction alliés/ennemis. Si nécessaire, renforcer légèrement les indicateurs au sol déjà utilisés ; ne pas ajouter de surcharge d'icônes.
- Les âmes des monstres vaincus doivent rester reconnaissables et conserver leurs fonctionnalités, mais ne pas masquer durablement le combat. Adapter uniquement leur présentation ou taille visuelle si nécessaire, sans changer leur logique de résurrection.
- Préserver la lisibilité des attaques importantes du boss, en particulier leurs signaux de préparation.
- Conserver les barres de vie et valeurs existantes utiles. Éviter une avalanche de textes flottants.

Ne pas modifier les dégâts, les PV, les taux de loot ou la difficulté globale pour masquer un problème de lisibilité. Toute correction d'équilibrage réellement indispensable doit être justifiée dans le rapport final, avec comparaison avant/après.

### 6.3 Validation

Tester avec une créature, puis trois et enfin le nombre maximal actuellement autorisé par le système de commandement. Inclure au moins une rencontre ordinaire, un combat contre plusieurs ennemis et le boss. Vérifier notamment que l'armée ne se bloque pas dans les passages et que les attaques continuent à toucher correctement.

## 7. P1 - Transparence des décors qui occultent le joueur

Mettre en place ou compléter un système réutilisable permettant de voir le fossoyeur quand un élément de décor se trouve entre la caméra perspective et lui. Le système doit pouvoir être réutilisé dans les futurs mondes sans refonte de la caméra.

### 7.1 Décors concernés

- Grands arbres, branches et végétation haute.
- Statues monumentales.
- Portions hautes des murs du mausolée et arches.
- Autres décors identifiés comme réellement occultants.

Ne pas rendre transparents le sol, le pont, les ennemis, les effets de combat, les limites du vide ou l'ensemble d'un secteur. La détection doit cibler les renderers explicitement autorisés via une couche, un composant ou le mécanisme existant.

### 7.2 Comportement

- Détecter les éléments réellement situés entre la caméra et le corps du joueur, en utilisant quelques points de test si nécessaire.
- Appliquer une transition douce vers une transparence suffisante pour rendre le joueur lisible, sans faire disparaître complètement la structure.
- Revenir progressivement à l'opacité normale lorsque le joueur n'est plus occulté.
- Valeurs de départ configurables : opacité visuelle résiduelle 25 à 40 %, fondu de 0,15 à 0,30 seconde. Adapter aux shaders et au rendu réel.
- Éviter les clignotements lorsque le joueur longe les limites de détection ; prévoir une petite hystérésis si nécessaire.
- Si un bâtiment entier est fusionné dans une seule mesh, ne pas faire disparaître tout le bâtiment avec son sol. Séparer ou cibler uniquement les parties hautes occultantes si nécessaire, via Blender et le pipeline existant.
- Restaurer tous les renderers concernés au changement de scène, à la fermeture d'une vue spéciale ou à la désactivation du système.
- Ne jamais modifier les collisions, la navigation ou les interactions pour obtenir la transparence.

### 7.3 Contraintes de performance

Inspecter le shader et le pipeline de rendu utilisés avant de choisir la solution. Privilégier un fondu dither compatible si le shader le permet, ou une variante de matériau partagée adaptée. Un MaterialPropertyBlock peut piloter un paramètre par renderer si le shader le supporte ; mesurer son effet sur le batching. Ne pas instancier de nouveaux matériaux à chaque frame ni modifier un sharedMaterial globalement. Limiter les requêtes physiques avec un masque dédié et des buffers réutilisables.

Vérifier que le fondu ne crée pas de problèmes de tri, de profondeur, d'ombres ou de halos, notamment autour des murs du mausolée. Conserver la caméra actuelle, y compris les transitions vers le laboratoire et le marchand.

## 8. P0 - Non-régression et sauvegarde

Préserver intégralement :

- Safe zone, laboratoire, marchand et améliorations achetées.
- Inventaire, pièces anatomiques et armée active.
- Carte du monde, téléportations existantes et progression des territoires.
- Ponts, limites physiques et chargement/déchargement des scènes.
- Coffres, sarcophages, puissance collective et récompenses déjà obtenues.
- Roi squelette, sa défaite et la séquence d'ouverture du portail arrière.
- Sauvegardes des joueurs existants.

Le pont vers le monde 3 doit conserver son état prévu et son extrémité sécurisée tant que la zone suivante n'est pas développée. Ne pas ouvrir un accès au vide. Ne pas réinitialiser une sauvegarde réelle pour faciliter les tests ; utiliser des profils de test dédiés. Si une migration de sauvegarde est nécessaire, la rendre rétrocompatible.

## 9. Performance mobile

Objectif existant : viser 60 FPS sur un téléphone milieu de gamme, sans garantie avant mesure sur appareil réel.

- Réutiliser les pools de particules et d'ennemis si présents.
- Limiter les VFX actifs simultanément ; ne pas mettre à jour toutes les IA inactives chaque frame.
- Conserver les textures et matériaux partagés, les budgets de géométrie et les méthodes de navigation du projet.
- Éviter les allocations GC récurrentes et les recherches globales dans Update.
- Contrôler les pics de chargement, l'occupation mémoire et les coûts CPU/GPU lors des traversées de pont et des combats de groupe.
- Vérifier l'absence d'accumulation d'ennemis, d'âmes, de matériaux ou de particules après plusieurs allers-retours entre les deux zones.

Comparer avant/après dans des conditions reproductibles via Unity Profiler et, si disponible, sur un build Android exécuté sur appareil. Si la mesure mobile est impossible, préciser que les performances sur téléphone restent non vérifiées. Ne pas inventer de résultats.

## 10. Checklist de recette

| ID | Scénario | Résultat attendu |
|---|---|---|
| T01 | Nouvelle partie, accès au monde 2 | Parcours normal, premier combat accessible |
| T02 | Approche d'un squelette enfoui | Sortie de terre visible, transition cohérente vers le combat |
| T03 | Quitter/revenir dans le déclencheur pendant l'apparition | Pas de duplication ni de redémarrage incohérent |
| T04 | Squelette dormant | Réveil, redressement et attaque fonctionnels |
| T05 | Squelette adossé au décor | Animation sans intersection majeure |
| T06 | Squelette patrouilleur | Déplacement valide et respect des limites |
| T07 | Éloignement du joueur | Désengagement selon les règles existantes |
| T08 | Exploration sans armée | Joueur libre de se déplacer et de revenir |
| T09 | Ouverture de chaque variante de tombe concernée | Cavité réelle, couvercle animé, aucun glitch visible |
| T10 | Observation d'une tombe ouverte en déplacement | Pas de z-fighting ni de terrain traversant l'intérieur |
| T11 | Tombe ouverte et loot | Récompense récupérable, attribution unique |
| T12 | Détection d'une fouille valide | Smiley de découverte une seule fois |
| T13 | Fouille facile et difficile | Aucun smiley de difficulté ; feedbacks de fouille préservés |
| T14 | Fouille réussie | Smiley étoilé synchronisé avec la découverte |
| T15 | Fouille interrompue ou sac plein | Pas de faux smiley de réussite ni de duplication |
| T16 | Combats avec 1, 3 et armée maximale | Moins de superpositions, attaques fonctionnelles |
| T17 | Mort d'une créature alliée | Âme lisible et système de résurrection préservé |
| T18 | Passage derrière arbre, statue et mur | Fondu local puis restauration de l'opacité |
| T19 | Déplacement près d'une limite d'occultation | Pas de scintillement gênant |
| T20 | Accès au laboratoire ou au marchand après un fondu | Caméra et matériaux restaurés, interfaces normales |
| T21 | Allers-retours safe zone / monde 2 | Pas de duplication, disparition de sol ou fuite mémoire manifeste |
| T22 | Défaite puis retour au laboratoire | Progression et inventaire préservés selon les règles du jeu |
| T23 | Victoire contre le roi squelette | Récompense unique, portail arrière ouvert normalement |
| T24 | Chargement d'une ancienne sauvegarde | Progression, achats et déblocages conservés |
| T25 | Relance et retour au boss déjà vaincu | Aucun reset involontaire ni récompense supplémentaire |
| T26 | Tentative d'accès au monde 3 non développé | Extrémité du pont sécurisée |
| T27 | Régénération des scènes/prefabs via le pipeline existant | Corrections conservées |
| T28 | Profilage et compilation | Pas de nouvelle erreur de compilation ni de régression mesurable non expliquée |

Exécuter les tests automatisés existants pertinents, ajouter des tests ciblés si le projet dispose déjà d'une infrastructure adaptée, et compléter par les contrôles visuels en Play Mode. Indiquer clairement les tests effectivement exécutés, réussis, échoués ou non réalisables.

## 11. Livrables attendus

- Modifications fonctionnelles et assets corrigés intégrés dans Unity.
- Liste précise des fichiers, prefabs, scènes et configurations modifiés.
- Causes identifiées pour les bugs d'ennemis, de tombes et d'expressions.
- Captures avant/après des tombes ouvertes, de la sortie de terre et d'une occultation corrigée, si les outils de capture sont disponibles.
- Courte vidéo de validation si le pipeline d'enregistrement du projet le permet.
- Résultats de la checklist, de la compilation et du profilage, avec distinction entre mesures réelles et objectifs.
- Liste des éventuels blocages, compromis techniques et points restant à valider sur téléphone.

## 12. Définition de fin d'itération

Le monde 2 est prêt à être considéré comme finalisé lorsque les squelettes apparaissent et combattent correctement, les tombeaux ouverts présentent un intérieur réellement creux sans glitch, les expressions suivent exactement les trois étapes de fouille demandées, le combat est lisible et le joueur reste visible derrière les grands décors. Le parcours complet jusqu'à la défaite du roi et l'ouverture du portail doit rester fonctionnel.

Traiter les P0 avant les P1. Ne pas profiter de cette intervention pour étendre le périmètre. Si une amélioration facultative menace la stabilité du build, la laisser documentée plutôt que d'introduire une régression. Ne pas déclarer le monde 2 finalisé tant qu'un P0 demeure non résolu ou non vérifié.

La mine de diamants et le monde 3 feront l'objet de briefs séparés.
