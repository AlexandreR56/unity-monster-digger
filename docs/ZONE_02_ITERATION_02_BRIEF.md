# Monster Digger - Zone 2 - Itération 02

## Mission

Reprendre la zone 2, Cimetière abandonné, dans son état actuel et réaliser une grosse itération de level design, direction artistique, combat et progression. Ne pas repartir de zéro : la traversée du pont, le suivi des monstres, la fouille, la carte du monde, le combat automatique et les interactions existantes constituent le socle à préserver.

L'objectif est de passer d'un prototype fonctionnel à un territoire cohérent, mémorable et agréable à explorer sur mobile. Le joueur doit comprendre pourquoi il a besoin de revenir au laboratoire, fabriquer des monstres plus puissants et repartir explorer. La zone doit proposer environ 15 à 20 minutes de progression lors d'une première découverte, sans délai artificiel ni obligation de grind. Cette durée est une hypothèse de design à valider en jeu.

Ne pas développer le marchand ni la zone 3 dans cette itération. Préparer uniquement leur continuité : l'or gagné sera utilisable plus tard chez le marchand et la victoire sur le boss débloquera la sortie vers la zone 3.

## 1. Audit obligatoire avant modification

- Lire AGENTS.md, les README, les fichiers Markdown de suivi et les documents techniques du projet. Identifier les conventions et le pipeline Meshy/Blender/Unity existants.
- Inspecter la scène de la safe zone, celle de la zone 2, les prefabs, les données de combat, les systèmes de loot, de sauvegarde, de carte du monde, de navigation et de streaming. Identifier ce qui existe réellement plutôt que de présumer de son fonctionnement.
- Examiner les modifications locales et préserver le travail non commité. Ne pas réinitialiser le dépôt, ni supprimer des ressources utilisées par d'autres zones.
- Si la vidéo `MonsterDigger_Main_2026-12-04_09-11-35-938_eadae7.mp4` est disponible, l'utiliser comme référence avant/après. Le compte rendu ci-dessous permet d'avancer même si la vidéo est absente.
- Relever les performances et la taille du build existant si les outils le permettent, pour établir un point de comparaison.
- Identifier précisément le dossier nommé Temp Dev (ou sa variante réelle de nom dans le projet ou l'espace de travail) et inventorier ses fichiers image. Ne pas supposer que le nom ou le chemin est identique sur chaque machine.

## 2. Génération des quatre nouveaux assets via Meshy (P0)

Les images de référence ont déjà été générées par le game designer. Elles se trouvent dans Temp Dev. Les retrouver, les ouvrir et identifier leur contenu avant de les envoyer à Meshy. Réutiliser les scripts, l'API, les réglages et le pipeline d'import Meshy déjà opérationnels dans le projet. Ne pas demander une génération manuelle si ce pipeline est disponible.

| Asset | Référence à rechercher (nom indicatif) | Usage |
|---|---|---|
| Mausolée royal en ruines | `mausolée_royal_gothique_en_ruines.png` | Arène finale ouverte, sans toiture |
| Statue monumentale de guerrier squelette | `statue_gothique_du_guerrier_squelette*.png` | Landmark de la place funéraire |
| Brasero gothique éteint | `brasier_gothique_violet_au_crâne_sculpté.png` | Éclairage et mise en scène, flamme VFX séparée |
| Grand arbre mort tortueux | `arbre_mort_tortueux_au_clair_de_mousse.png` | Première rencontre et composition du cimetière |

Les noms peuvent avoir été modifiés. Se fier au contenu visuel, pas seulement au nom. En particulier, ne pas utiliser la première version du mausolée avec toit. Utiliser la version ouverte, effondrée, vue plongeante 3/4, présentant une grande surface intérieure.

### 2.1 Pipeline de production

1. Vérifier si un modèle correspondant existe déjà et est validé. Ne pas relancer une génération inutilement.
2. Pour chaque asset manquant, lancer une génération image-to-3D via le pipeline Meshy existant. Utiliser les PNG originaux, avec leur transparence, sans ajouter de décor ou de texte. Éviter les dépenses et tentatives répétitives non justifiées. Ne pas exposer les clés API dans les logs, scripts ou fichiers versionnés.
3. Contrôler le résultat 3D sous plusieurs angles, en particulier le dessous, les ouvertures et les surfaces arrière. Ne pas accepter aveuglément le premier résultat.
4. Utiliser Blender via le pipeline existant si nécessaire pour nettoyer la géométrie, séparer les éléments, corriger pivots, UV, normales et échelle, supprimer les artefacts et réduire le nombre de triangles et matériaux.
5. Exporter dans le format déjà employé dans le projet. Ranger les sources et exports dans les répertoires art-source et Unity correspondants, selon les conventions réelles du dépôt. Ne pas référencer les fichiers temporaires depuis une scène livrée.
6. Créer les prefabs Unity réutilisables, leurs colliders simplifiés, leurs matériaux, leurs points d'attache VFX et les données de navigation nécessaires. Tester chaque prefab à la caméra de gameplay avant intégration.
7. Conserver un manifeste : image source, tâche Meshy, modèle obtenu, chemin du prefab, triangle count, textures, matériaux, statut et corrections effectuées. Si Meshy est indisponible, poursuivre le blockout et les tâches indépendantes avec des placeholders explicitement identifiés. Ne pas prétendre avoir généré les modèles si ce n'est pas le cas.

### 2.2 Contraintes propres aux assets

**Mausolée royal**

- Architecture gothique royale en pierre violette, murs partiellement effondrés, sans toiture ni plafond. Conserver l'identité de la référence et l'emblème du roi squelette.
- L'intérieur est une véritable arène accessible, pas une miniature décorative. Dimensionner la surface selon les tailles réelles du joueur, des créatures et du boss. Prévoir une entrée large, un sol plat praticable et un espace central permettant au joueur de manœuvrer avec plusieurs créatures sans goulot d'étranglement.
- Si le mesh généré présente un sol irrégulier, un passage bouché, des escaliers impraticables ou un intérieur plein, corriger le mesh ou recomposer le bâtiment avec des éléments modulaires. Ne pas se contenter d'agrandir uniformément une maquette si cela donne des murs disproportionnés.
- Dissocier au besoin le sol, les murs, l'arc d'entrée, le sarcophage, les éléments décoratifs et les points d'attache des braseros. Le sarcophage royal ne doit pas faire obstacle au combat.
- La caméra doit pouvoir voir l'intérieur et les personnages. Réduire les murs côté caméra si nécessaire ou exploiter le système d'occlusion déjà présent. Ne jamais masquer durablement le joueur ou le boss.
- Ne pas conserver une flamme, un nuage ou une aura magique sous forme de géométrie générée. Recréer ces effets dans Unity.

**Statue monumentale** : pierre sculptée, silhouette lisible de guerrier squelette avec épée et bouclier. Pas de rig, pas d'animation. Socle stable. Installer dans une composition identifiable, sans bloquer la caméra ou la navigation.

**Brasero** : conserver la cuve vide, supprimer tout résidu de flamme ou de fumée du modèle. Créer un point d'attache au centre de la cuve. Ajouter une flamme violette via les VFX existants (JMO si disponible) et une lueur maîtrisée. Préférer une émission simple aux nombreuses lumières dynamiques coûteuses.

**Arbre mort** : tronc tortueux, branches nues, racines, silhouette cartoon. Collider principalement autour du tronc et des obstacles au sol, pas sur l'intégralité de la couronne. Placer un squelette inerte à son pied pour la première rencontre.

## 3. Pont, falaises et vide (P0)

Constat vidéo : entre 00:04 et 00:11, le pont remplit sa fonction, mais les sols s'arrêtent brutalement et le vide ressemble à un espace non texturé.

- Conserver le portail, la passerelle courte et suspendue, la signalétique Zone 2 avec la tête du roi squelette et le déplacement continu du joueur et de son armée.
- Refaire les ancrages aux deux extrémités, avec des raccords propres et sans trous ni marches bloquantes. La passerelle doit rester assez large pour l'armée active.
- Utiliser les modules de falaise et de bordure existants, en les adaptant à la DA si nécessaire. Construire un contour organique avec ruptures de roche, racines et clôtures partielles. Éliminer l'impression de deux rectangles de terrain posés dans le vide.
- Traiter les bordures visibles des deux zones, sans refaire inutilement toute la safe zone. Aucune chute punitive : colliders et navigation empêchent le franchissement du bord. Les clôtures cassées ne doivent pas créer de faux passages.
- Mettre en place trois couches en contrebas : fond abyssal violet sombre, nuages diffus, brumes plus proches. Utiliser les assets 2D existants ou ceux identifiés dans Temp Dev, avec une texture adaptée à la vue plongeante. Pas de paysage à horizon, lune ou château frontal sous les pieds du joueur.
- Créer une parallaxe discrète et stable : les couches lointaines se déplacent moins que les couches proches avec la caméra. Valeurs initiales indicatives 0,10 / 0,25 / 0,45 du déplacement horizontal caméra, à adapter à la projection réelle. Aucun glissement des falaises ou du sol jouable. Éviter les coutures et les bandes noires aux extrémités du fond.
- Garder la caméra actuelle. Les effets ne doivent ni recouvrir le terrain ni gêner la lecture des bords. Vérifier la transition aller-retour et la navigation des créatures.

## 4. Recomposition du level design (P0)

Conserver une surface jouable d'environ 2 à 3 fois celle de la safe zone, sauf si l'audit révèle un besoin de correction documenté. La densité doit varier : zones de respiration, lieux de combat ouverts et zones de fouille plus riches. Ne pas remplir la carte par dispersion aléatoire de props. Composer sept secteurs reconnaissables, reliés par une voie principale, quelques embranchements et des boucles courtes.

| Secteur | Composition | Fonction |
|---|---|---|
| 1. Entrée | Pont, arbre mort, ossements, petit dégagement | Premier squelette facile, activation scénarisée |
| 2. Cimetière inférieur | Tombes rapprochées par groupes, terre meuble, allées brisées | Fouilles, ennemis communs, premières récompenses |
| 3. Place funéraire | Statue monumentale, dalles, braseros, espace ouvert | Repère spatial et combats intermédiaires |
| 4. Cimetière des guerriers | Armes abandonnées, tombes militaires, enclos en ruine | Squelettes équipés, membres intéressants |
| 5. Crypte | Sarcophages, bougies, alcôves, terre et pierres | Obstacles à puissance collective, loot rare |
| 6. Trésorerie | Enclos identifiable, coffre visible, accès lisible | Combat gardé et gain d'or |
| 7. Mausolée royal | Grande arène à ciel ouvert, emblème royal, braseros | Boss, coffre royal et sortie verrouillée vers la zone 3 |

### Organisation spatiale proposée

- Depuis le pont, la première rencontre est immédiatement perceptible. Le joueur peut ensuite atteindre le cimetière inférieur puis la place funéraire.
- La place sert de carrefour. Des branches mènent à la trésorerie et à la crypte, avec un chemin de retour court. Le cimetière des guerriers mène vers le mausolée.
- Le boss peut être aperçu ou signalé en amont, mais sa zone d'agression reste contenue dans le mausolée. Aucune rencontre accidentelle depuis la voie principale, aucune obligation de combattre le boss pour rentrer au laboratoire.
- La crypte et la trésorerie peuvent être visitées dans l'ordre choisi par le joueur. Pas de succession rigide de quêtes ou de popups.
- La sortie vers la zone 3 est visible près du mausolée, avec cadenas tête de mort et logique de verrouillage existante.
- Éviter les longues marches à vide. Depuis un point d'intérêt, faire percevoir le suivant par le chemin, un éclairage, une silhouette ou un obstacle visible. Vérifier la lisibilité à la caméra portrait, pas uniquement dans la Scene View.
- Prévoir des chemins assez larges, aucun cul-de-sac involontaire, des zones de retournement, un trajet de retour direct vers le pont et un placement des tombes qui ne gêne pas les combats. Tester avec différentes tailles d'armée, dont 1, 3, 5 et la capacité active maximale réellement disponible.

Commencer par un blockout complet testable, puis placer les assets finaux. Une carte décorée mais non jouable n'est pas une livraison acceptable.

## 5. Direction artistique et composition (P1, à engager dès le blockout)

Le cimetière doit appartenir à la même famille graphique que la safe zone. Style cartoon gothique peint à la main, aplats texturés, volumes simples, contraste doux. La zone 2 est plus froide et mystérieuse, mais ne doit pas devenir un filtre violet uniforme.

| Usage | Couleur indicative |
|---|---|
| Terre froide | #51434C |
| Pierre funéraire | #797087 |
| Végétation morte | #777B51 |
| Ossements | #C6B89C |
| Lanternes | #E3A354 |
| Magie du boss | #9D52DC |
| Vide abyssal | #19132F |

- Prendre comme référence les véritables textures du jeu (`dark-dirt.webp`, `dirt.webp`, `dirt-and-grass.webp`, `grass.webp`, `stone-and-grass.webp`, `decoration-sheet.webp`, `ground-composition-reference.webp` si disponibles).
- Réutiliser les textures et decals existants : crânes, ossements, racines, pierres, feuilles mortes, fissures, mousses, herbes sèches. Ne pas convertir arbitrairement chaque decal en mesh 3D.
- Sol : dalles funéraires fissurées et zones de terre froide, avec transitions naturelles. Ne pas recouvrir toutes les surfaces de violet, de relief marqué ou de bruit visuel.
- Répartir les accents lumineux selon le rôle des lieux : lanternes chaudes pour guider, braseros violets pour signaler le mausolée ou les lieux magiques. Laisser des secteurs plus calmes.
- Grouper les objets en petites compositions asymétriques crédibles. Éviter les répétitions identiques et les alignements systématiques de lanternes, arbres et tombes.
- Les ennemis, alliés, objets de loot, zones de fouille et interactions doivent rester clairement visibles.
- Réutiliser les matériaux et atlas partagés. Préférer les textures de sol et decals légers aux surfaces détaillées en géométrie.

## 6. Premier combat et variété des rencontres (P0/P1)

Conserver le combat automatique et le contrôle du fossoyeur. Le joueur ne doit pas devoir manipuler une nouvelle interface de combat.

### Rencontre d'introduction (P0)

- Placer un squelette inerte assis ou adossé au grand arbre mort, visible dès l'arrivée dans la zone.
- Au premier passage dans une zone de déclenchement raisonnable, le squelette bouge, se redresse, puis s'approche pour combattre. Marquer une courte anticipation visuelle/sonore. Pas d'attaque instantanée invisible.
- Cette rencontre doit normalement être gagnable avec un premier monstre complet de qualité de base. Tester des compositions hybrides et tenir compte des pénalités anatomiques déjà existantes.
- Donner une récompense immédiate et clairement visible : or et/ou une pièce anatomique exploitable. Pour l'introduction, garantir au moins un gain d'or et une pièce utile sur cette première victoire, sans dupliquer le gain lors d'un rechargement de scène.

### Rencontres suivantes (P1)

- Alterner squelettes inertes décoratifs, squelettes qui s'animent à proximité, squelettes surgissant du sol (terre, poussière, os), ennemis déjà actifs qui détectent le joueur. Utiliser quelques variantes et non le même effet à chaque rencontre.
- Les squelettes surgissant du sol doivent apparaître sur des zones de terre identifiables, pas au travers des dalles intactes.
- Prévenir visuellement l'activation d'un ennemi avant les dégâts. Ne pas générer d'ennemi directement sous le joueur ou au milieu d'une armée engagée ailleurs.
- Réutiliser les squelettes et variantes équipées déjà intégrés. Les pièces récupérées doivent être reliées aux vrais éléments anatomiques et au système existant de rareté, de rig et d'assemblage. Pas de nouvelle famille ni nouveau rig dans cette itération.
- Prévoir des zones d'aggro et distances de poursuite configurables. Pas de poursuite jusqu'à la safe zone. Les squelettes inertes décoratifs restent inertes.

## 7. Combat, puissance et difficulté (P0)

Constat vidéo : le boss élimine deux monstres rapidement vers 00:35, puis un squelette élimine le dernier vers 00:50. La première sortie se conclut sans gain d'or visible. Corriger la progression de difficulté avant d'ajouter davantage de contenu.

- Hiérarchiser les ennemis : introduction facile, squelettes communs, variantes équipées, groupes intermédiaires, puis boss. Introduire les combats plus difficiles après des occasions de victoire et d'amélioration.
- Un premier monstre doit pouvoir remporter les premières rencontres. Après 1 à 2 combats, les groupes et variantes plus fortes doivent inciter naturellement à revenir avec 2 ou 3 créatures, ou des membres plus rares. Ne pas imposer un nombre de monstres si un hybride puissant peut réussir.
- Déduire les valeurs initiales de la vraie distribution des POWER / HP / SPEED, des capacités et des statistiques des pièces existantes. Ne pas équilibrer à partir de chiffres arbitraires sans inspecter les données. Ne pas faire évoluer artificiellement la puissance de chaque ennemi en permanence avec celle du joueur.
- Rendre les dégâts compréhensibles : anticipation, animation de frappe, impacts courts, feedback de blessure, éventuelle barre de vie discrète pendant le combat. Limiter les textes flottants et l'encombrement visuel.
- Lorsque le joueur s'éloigne, les alliés doivent pouvoir interrompre leur combat et le rejoindre. Mettre une règle de rappel et d'hystérésis cohérente avec l'IA existante, pour éviter les oscillations combat/repli. Les ennemis reviennent dans leur territoire.
- Si le joueur perd toute son armée, il peut continuer à explorer à ses risques et revenir à la safe zone librement. Respecter les règles existantes de défaite, conservation des pièces, âmes et réanimation. Pas de perte définitive ni de publicité imposée pour poursuivre.
- Les récompenses doivent se matérialiser dans le monde et être ramassables. Si le sac est plein, conserver les pièces dans le monde ou via le mécanisme de réserve existant, sans perte silencieuse.
- Les gains d'or doivent alimenter la monnaie existante et son compteur HUD. Le marchand sera développé plus tard. Ne pas substituer des diamants à l'or pour ce coffre.

## 8. Trésorerie et obstacles à puissance collective (P0/P1)

Préserver la mécanique existante du sarcophage affichant la puissance disponible et la puissance requise (10 / 24 dans la vidéo). Elle constitue un objectif naturel à court terme.

| Interaction | Condition initiale indicative | Récompense |
|---|---|---|
| Coffre gardé de la trésorerie | Vaincre les gardiens | Or, utilisable chez le futur marchand |
| Petit sarcophage | 24 POWER | Membre rare |
| Tombeau massif | 40 POWER | Plusieurs pièces anatomiques |
| Porte funéraire | 60 POWER | Accès à un passage secret |
| Coffre royal | Victoire contre le roi squelette | Pièce anatomique exclusive et récompense en or |

Ces seuils sont des valeurs de départ, à confronter à la progression réelle et à la capacité de l'armée. Aucun obstacle ne doit être impossible à ouvrir avec les systèmes et ressources disponibles. Si une porte secrète n'est pas faisable en P1, la reporter en P2, sans faux passage interactif.

- Afficher la puissance des créatures actives capables de participer et actualiser la progression en temps réel avec le système existant.
- Au franchissement du seuil, déclencher un effort collectif visuellement compréhensible, puis l'ouverture et le gain. Empêcher la double attribution en cas d'interruption ou de rechargement.
- Le coffre gardé ne doit pas nécessiter la victoire sur le boss. Le joueur doit pouvoir obtenir de l'or avant sa confrontation finale. Conserver la progression des gardiens et des ouvertures selon les règles de sauvegarde du projet.
- Les obstacles collectifs servent de projection et de récompense optionnelle, pas de murs artificiels de grind sur tous les chemins.

## 9. Mausolée et roi des squelettes (P0/P1)

Créer un lieu de boss reconnaissable et navigable, à l'intérieur du mausolée royal ouvert. Réutiliser le roi squelette existant et ses capacités plutôt que de générer un nouveau modèle.

### Découverte

- Lors de la première arrivée à un point de découverte sûr, effectuer un reveal caméra court (environ 2 à 3 secondes), montrant le mausolée, le boss et son objectif. Revenir proprement à la caméra de gameplay. Une seule fois par sauvegarde, ne pas interrompre un combat, ne pas provoquer de perte de contrôle dangereuse.
- Signaler la puissance recommandée avant engagement, uniquement à proximité. La calculer ou la calibrer à partir des données réelles de combat ; la présenter comme une recommandation, pas une garantie de victoire ni un verrou.
- Le joueur doit pouvoir se retirer avant ou pendant l'engagement. Le boss reste dans son territoire et ne traverse pas le cimetière à la poursuite du joueur.

### Combat

- Augmenter légèrement l'échelle du boss si nécessaire pour rendre son statut évident. Ajuster colliders, navigation, portée des attaques et animations en conséquence.
- Introduire une animation d'intimidation à l'engagement et une anticipation visible des attaques dangereuses. Par exemple, charge suivie d'un impact signalé au sol. Respecter l'autonomie de combat des créatures : prévoir un moyen cohérent de se retirer et éviter les attaques qui les éliminent sans possibilité de réaction.
- Utiliser la difficulté du boss pour rendre utiles les améliorations anatomiques et l'agrandissement de l'armée, pas pour forcer un achat ou une publicité.
- Définir clairement le comportement du boss au repli et à la reprise du combat (par exemple récupération de vie hors combat si cohérent avec les systèmes existants). Éviter les exploits de dégâts gratuits tout en préservant une retraite sans frustration.

### Victoire

- Mettre en scène la défaite du roi et le gain d'une pièce exclusive exploitable au laboratoire. Réutiliser le système de loot anatomique. Ne pas inventer une pièce qui n'est pas assemblable.
- Débloquer le coffre royal et ouvrir le portail vers la zone 3 via la logique de cadenas/tête de mort existante. Sauvegarder la victoire, la récompense et le déverrouillage de manière persistante.
- Actualiser la carte du monde et la progression du secteur conformément aux objectifs réels. Ne pas annoncer une zone 3 jouable si elle n'existe pas. Si nécessaire, matérialiser sa direction et l'état débloqué sans permettre une marche dans le vide.

## 10. Rythme de progression cible

| Temps indicatif depuis l'entrée en zone 2 | Expérience souhaitée |
|---|---|
| 0 à 30 s | Pont et premier squelette facile |
| 30 s à 2 min | Premières victoires, or et membres |
| 2 à 4 min | Découverte du coffre gardé et du sarcophage |
| 4 à 6 min | Retour volontaire au laboratoire, amélioration de l'armée |
| 6 à 10 min | Exploration des secteurs plus dangereux |
| 10 à 15 min | Tombeaux et récupération de pièces rares |
| 15 à 20 min | Confrontation avec le roi des squelettes |
| Vers 20 min | Victoire, récompense et sortie débloquée |

Ces durées sont des repères pour un nouveau joueur, non des conditions codées en dur. Un joueur expérimenté ou disposant d'une meilleure armée doit pouvoir aller plus vite. Ne pas gonfler les distances, les PV ou les temps de fouille pour atteindre artificiellement la durée cible.

Créer une motivation visible à court terme (prochain loot, coffre, sarcophage) et à moyen terme (mausolée, roi, prochaine zone), sans surcharge de textes ou de tutoriels. Conserver le plaisir de fouiller et fabriquer, ne pas transformer le jeu en pur auto-battler.

## 11. Architecture des scènes et performances (P0)

- Auditer le streaming déjà implémenté. Conserver le modèle de scènes additives si opérationnel : scène persistante pour le joueur, caméra, UI, gestionnaires et armée ; scènes de territoire pour le contenu local. Adapter aux conventions réelles, ne pas dupliquer les gestionnaires ou refaire un système fonctionnel.
- Précharger la zone voisine avant la traversée du pont, et assurer la continuité du sol et de la navigation pendant l'activation. Ne jamais décharger une scène contenant encore le joueur, un allié actif en transit ou un élément indispensable au rendu du pont.
- Garder au maximum les zones voisines nécessaires en mémoire, avec hystérésis pour éviter des chargements/déchargements incessants. Décharger les zones éloignées quand cela est sûr. Préparer le mécanisme pour la zone 3 sans l'implémenter.
- Tester les NavMesh ou le système de navigation réellement utilisé, les liaisons inter-scènes, le franchissement du pont, les collisions et la formation de l'armée. Si la navigation n'est pas basée sur NavMesh, ne pas introduire NavMesh uniquement pour suivre ce document.
- Persister le territoire courant, les monstres actifs et leur état, le contenu de l'inventaire, les pièces, l'or, les découvertes, les coffres, le boss et les portes. Ne pas réinitialiser une sauvegarde existante sans justification ni migration. Vérifier aussi une partie neuve.
- Optimiser les nouveaux meshes, limiter les matériaux, réutiliser les textures, éviter les lumières temps réel multiples, limiter l'overdraw des nuages/brumes, utiliser le pooling existant pour VFX, ennemis et loot quand pertinent. Ajouter LOD ou culling uniquement s'ils apportent un bénéfice mesurable.
- Viser une expérience fluide sur mobile, idéalement 60 FPS sur un appareil intermédiaire si compatible avec la configuration du jeu. Mesurer CPU/GPU, mémoire, GC et pics lors des traversées et combats. Ne pas déclarer la cible atteinte sans mesure réelle sur appareil.
- Comparer la taille du build Android avant/après, si réalisable. Le streaming réduit potentiellement la mémoire résidente, pas automatiquement la taille du jeu installé.

## 12. Ordre de réalisation et priorités

P0 : audit, inventaire Temp Dev, lancement des générations Meshy nécessaires, blockout des sept secteurs, correction pont/falaises/vide, navigation, premières victoires, difficulté progressive, coffre d'or, boss et sortie, persistance.

P1 : intégration finale des quatre modèles, composition graphique, decals, variantes d'apparition, feedback combat, obstacles collectifs supplémentaires, reveal du mausolée et vérifications visuelles. Les quatre nouveaux assets constituent la cible de cette itération, pas des éléments à reporter systématiquement. La génération peut être lancée avant le blockout pour travailler sur les tâches indépendantes pendant son exécution.

P2 : raccourcis et secrets supplémentaires, animations environnementales discrètes, ajustements non indispensables. Ne pas consacrer de temps à ces éléments tant que les P0 et P1 ne sont pas stables.

## 13. Plan de recette obligatoire

| Test | Critère d'acceptation |
|---|---|
| Partie neuve | Boucle safe zone intacte, première création et accès zone 2 corrects |
| Pont aller-retour | Pas de chute, trou, blocage, chargement visible évitable ou disparition d'alliés |
| Vide | Falaises lisibles, profondeur perçue, parallaxe correcte, aucune couture visible |
| Première rencontre | Squelette inerte puis actif, victoire normalement accessible, loot et or visibles |
| Difficulté | Progression graduelle avec armée faible, moyenne et forte ; boss clairement plus dangereux |
| Exploration | Sept secteurs distincts et reconnaissables, absence de longues zones sans intérêt |
| Retour laboratoire | Trajet possible à tout moment, y compris sans armée ; création et retour en zone 2 |
| Navigation | 1, 3, 5 et capacité maximale d'alliés ; pont, arbre, place et mausolée sans blocage |
| Coffres/loot | Récompenses réelles, monnaie créditée, sac plein géré, aucune duplication |
| Obstacles collectifs | Seuil lisible, ouverture fonctionnelle, récompense unique et persistante |
| Boss | Reveal une seule fois, anticipation des attaques, repli possible, victoire et récompense |
| Zone 3 | Verrou avant la victoire, déverrouillage après, aucun accès dans un espace non implémenté |
| Sauvegarde/rechargement | État stable après changement de scène et redémarrage, sans doublons |
| DA | Cohérence avec les textures originales et silhouettes lisibles en portrait |
| Performances | Mesures avant/après, streaming, combat et mémoire ; limites documentées |

Effectuer une partie complète de découverte depuis l'entrée de la zone 2 jusqu'à la victoire du boss, en passant par le laboratoire. Si des outils de test existants permettent d'accélérer certaines vérifications, les utiliser en complément, mais ne pas substituer une scène artificielle au vrai parcours jouable. Tester aussi le cas où le joueur perd tous ses monstres avant le boss.

## 14. Livrables attendus

- Les scènes et prefabs Unity réellement modifiés, pas seulement un document de recommandations.
- Les quatre modèles Meshy intégrés et optimisés, ou une liste exacte des éventuels blocages avec les placeholders explicitement identifiés.
- Le level design complet, le traitement du vide, le combat progressif, les récompenses, le mausolée et le déverrouillage persistants.
- Les valeurs d'équilibrage centralisées dans le système de données existant, avec les changements et leur justification.
- Un compte rendu Markdown dans le répertoire de documentation du projet : changements, chemins des fichiers, sources Meshy, décisions, résultats des tests, métriques réellement mesurées, problèmes restants.
- Si possible avec les outils disponibles, captures avant/après et une vidéo de gameplay du pont, de la première victoire, de la place funéraire et du boss.

Ne pas annoncer une fonctionnalité comme terminée si elle n'est pas implémentée et vérifiée. En cas de blocage sur un outil, continuer les travaux indépendants et documenter précisément les éléments restant à faire.

Le critère final n'est pas le nombre de props ajoutés. C'est la capacité du joueur à explorer un territoire mémorable, comprendre le danger, remporter de petites victoires, améliorer ses créations et avoir envie de revenir plus fort pour vaincre le roi des squelettes.
