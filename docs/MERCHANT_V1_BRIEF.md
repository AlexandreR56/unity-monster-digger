# Monster Digger - Marchand et progression des équipements V1

## 0. Mission

Implémenter intégralement le marchand dans Monster Digger, depuis la génération des assets 3D jusqu'à son intégration dans la safe zone, son déblocage, son interface, ses animations, son économie et les effets réels des améliorations sur le gameplay.

Le marchand doit constituer un second moteur de progression, complémentaire à l'assemblage des monstres. Le joueur doit pouvoir gagner de l'or en explorant et en combattant, rentrer au laboratoire, améliorer son équipement, repartir plus efficacement et accéder progressivement aux zones plus difficiles.

Le résultat attendu est une fonctionnalité jouable et sauvegardée, pas une maquette UI, une simple scène de démonstration ou une série de scripts non raccordés.

Priorités : lisibilité mobile, plaisir de l'achat, progression visible, cohérence avec la DA et les systèmes existants. Ne pas modifier inutilement les zones, le laboratoire, le combat ou la carte du monde. Ne pas commencer la zone 3 dans cette itération.

## 1. Audit obligatoire avant modification

- Lire les `AGENTS.md`, README et documents techniques du projet. Respecter les conventions actuelles et préserver les modifications locales non commitées.
- Identifier le dossier `temp-dev` (ou sa variante réelle de nom), les répertoires relatifs au magasin et au marchand, et leurs éventuels sous-répertoires. Examiner leur contenu visuellement et techniquement, pas seulement les noms.
- Identifier le pipeline Meshy, Blender, rig, retargeting et import Unity déjà utilisé. Réutiliser les scripts et réglages validés ; ne pas créer un second pipeline concurrent.
- Auditer les scènes de la safe zone et de la zone 2, le terrain, les bordures, le streaming, le laboratoire, les interfaces, les prefabs du joueur, du détecteur, de la pelle, du sac, des monnaies, du coffre gardé, du loot et de l'armée.
- Identifier les sources de vérité des statistiques (détection, fouille, transport, déplacement, rareté, limite de monstres actifs), les événements de progression et le système de sauvegarde existants. Ne pas supposer que les classes ou services portent les noms de ce document.
- Relever les valeurs initiales et la distribution actuelle de l'or, ainsi que la capacité actuelle de l'armée et des sacs. Vérifier si les améliorations existent déjà sous une autre forme dans le menu Skills afin d'éviter les doublons.
- Relever l'état initial de la compilation, les tests disponibles et, si possible, les performances de référence. Noter les anomalies préexistantes séparément des régressions introduites.

Après l'audit, implémenter la fonctionnalité. Ne pas s'arrêter à un plan. Si une dépendance externe manque, poursuivre les tâches indépendantes, prévoir un fallback réversible et documenter précisément ce qui reste bloqué.

## 2. Ressources dans temp-dev et pipeline Meshy (P0)

Le game designer a préparé les références visuelles et des animations. Chercher notamment :

| Dossier indicatif | Contenu attendu / action |
|---|---|
| `temp-dev/mgasin marchant` ou `magasin marchant` | Références du magasin, et éventuelles références de PNJ présentes dans ce dossier. Inventorier et générer les modèles manquants via Meshy. |
| `temp-dev/marchant` ou `marchand` | Références du marchand gobelin (front, side, back) et fichiers d'animation à intégrer. |
| Autres fichiers de temp-dev | Référence de composition du magasin et du vendeur, éventuelles ressources d'équipement ou de signalétique. |

Ces chemins et noms sont indicatifs ; le dossier réel peut contenir des accents, espaces, variantes orthographiques ou une organisation différente. Ne pas inventer de fichiers, ni prendre une image d'ambiance pour une vue de reconstruction.

### 2.1 Références graphiques et génération

- Le marchand est un gobelin récupérateur âgé, peau verte, grandes oreilles, cheveux blancs, lunettes rondes, chapeau violet, vêtements violets et cuir, sac de voyage et silhouette cartoon. Utiliser les vues front/side/back en T-pose fournies pour obtenir **un seul personnage 3D cohérent**, pas trois personnages distincts.
- Le magasin est une échoppe gothique en bois et pierre, avec toile violette, renforts métalliques, comptoir, étagères vides et lanternes. Les références front/side sont sans marchand ni marchandises exposées ni panneau publicitaire. Les assembler en une seule intention de volume. Si les deux vues présentent des détails incompatibles (roues, toit, profondeur, décoration), privilégier la façade validée et corriger le volume dans Blender. Ne pas produire deux magasins incompatibles.
- La référence montrant ensemble le gobelin et son échoppe sert uniquement à comprendre le placement, les couleurs et la composition. Ne pas envoyer cette scène entière dans Meshy en tant que modèle unique.
- Si d'autres références de PNJ sont présentes dans le dossier du magasin, les traiter en tant qu'assets séparés ; ne pas introduire de nouveau rôle gameplay non demandé. Identifier chaque personnage, son usage et son statut dans le manifeste. Ne pas confondre le magasin statique et les personnages à rigger.
- Rechercher d'abord un modèle existant validé. Utiliser le mode multivue si le pipeline Meshy configuré le supporte ; sinon partir de la vue la plus fiable et employer les autres pour contrôler/corriger le résultat. Inspecter le véritable canal alpha ; retirer proprement les fonds résiduels si nécessaire avant l'envoi.
- Utiliser les crédits et les paramètres Meshy de manière raisonnable. Ne pas multiplier les générations non justifiées, ni exposer les clés API. Réutiliser les résultats déjà obtenus.

### 2.2 Préparation des modèles

Pour le magasin : corriger les proportions, les normales, les UV, le pivot au sol et l'orientation. Conserver un comptoir et des étagères lisibles, sans objets fusionnés dans le mesh. Supprimer les éventuels artefacts de fond, panneaux, accessoires accidentels, ombres ou halos générés. Les lanternes peuvent rester dans le mesh si elles sont propres ; privilégier émission et VFX séparés. Préparer les points d'attache du vendeur, des marchandises décoratives réutilisées, de la signalétique et de l'interaction. Prévoir des colliders simples autour du bâtiment et du comptoir ; le vendeur n'a pas besoin d'un NavMesh autonome s'il reste en place.

Pour le gobelin : conserver les proportions cartoon, nettoyer les déformations du visage, des doigts, des oreilles, du chapeau, du sac et des vêtements. Rig humanoïde compatible avec les animations disponibles (ou rig déjà utilisé si pertinent). Contrôler les poids de peau, la T-pose, les orientations, les pieds au sol et les intersections avec le comptoir. Pas d'animation de locomotion si inutile. Si les accessoires gênent le retargeting, les rattacher proprement aux os concernés. Aucun effet de lumière ou de particules ne doit être fusionné dans la géométrie.

Exporter selon les conventions du projet. Ranger les fichiers sources et exports dans les répertoires art-source/Unity réels. Ne pas référencer les fichiers de temp-dev dans le build final. Créer des prefabs réutilisables du magasin et du marchand. Vérifier leur rendu avec les matériaux et la caméra réels du jeu.

Produire un manifeste : référence source, identifiant de tâche Meshy si disponible, modèle, textures, rig, animations, prefab, matériaux, triangle count, état et éventuelles corrections. Si Meshy ou le pipeline d'animation est indisponible, utiliser un placeholder clairement identifié pour permettre les tests fonctionnels ; ne pas déclarer la génération achevée.

## 3. Placement et composition dans la safe zone (P0)

- Installer l'échoppe à proximité immédiate du laboratoire, idéalement visible depuis un trajet naturel de retour du pont. Chercher le meilleur emplacement dans la scène réelle, sans déplacer le laboratoire ni casser les zones de fouille, les tombes, le portail, les limites du terrain ou les autres points d'intérêt.
- Le magasin doit être reconnaissable à la caméra top view portrait, avec une silhouette compacte, une façade orientée vers le chemin du joueur et un contraste chaud/froid adapté à la safe zone. Ne pas imposer une rotation ou un emplacement si la géométrie réelle le contredit.
- Prévoir un dégagement devant le comptoir pour le joueur et plusieurs monstres. Éviter les couloirs étroits, les chevauchements de colliders, les creux du terrain et toute interaction accidentelle avec le laboratoire voisin.
- Utiliser les assets déjà présents pour enrichir l'échoppe : quelques pelles, sacs, détecteurs, caisses, outils. Ce sont des instances décoratives sans gameplay de collecte, ni collisions gênantes. Ne pas surcharger la façade.
- Ajouter une enseigne simple, séparée du bâtiment, identifiable par un pictogramme d'amélioration ou d'outil. Réutiliser une enseigne/UI du jeu si possible. Pas de grand panneau publicitaire ni de texte intégré dans une texture 3D.
- Respecter le système d'occlusion existant. Si la toiture masque le joueur, employer la solution déjà utilisée par le laboratoire (ou un traitement local de visibilité), sans modifier globalement la caméra de gameplay.
- Conserver les limites jouables et la continuité du sol : l'échoppe, ses colliders, le vendeur et les éventuels points d'interaction doivent reposer sur du terrain réellement accessible. Ne pas réintroduire le bug de terrain flottant ou invisible.

## 4. Déblocage du marchand et première visite (P0)

Le magasin est présent et repérable dès le début, mais indisponible. Le marchand ne doit pas devenir un détour obligatoire pendant le tutoriel de fabrication du premier monstre.

### 4.1 Règle de déblocage

- La condition principale est la récupération effective de l'or du premier coffre gardé de la zone 2 (coffre de la trésorerie existante). Ne pas utiliser un simple timer, le passage du pont, la seule défaite d'un ennemi ou la présence d'or dans le portefeuille comme condition pour une nouvelle partie.
- Se brancher sur l'événement confirmé de collecte/réclamation de la récompense du coffre, après paiement effectif dans le portefeuille. Le déblocage est permanent et idempotent : pas de double récompense ni de répétition de cinématique.
- Si le coffre ou son événement est incomplet, adapter le système existant sans créer un coffre concurrent. Conserver l'état du coffre dans la sauvegarde et l'identité stable de l'objectif.
- Pour les sauvegardes existantes, si le premier coffre est déjà réclamé, réconcilier automatiquement l'état du marchand sans obliger à le refaire. Si l'ancien format ne stocke pas cette information, utiliser un critère de progression fiable disponible et documenter la migration ; ne pas bloquer silencieusement les anciens joueurs.
- Ajuster la récompense du premier coffre pour qu'elle permette au moins un premier achat significatif (idéalement un choix entre deux ou trois). Aucune publicité ne doit être nécessaire pour cette première amélioration.

### 4.2 Mise en scène

État fermé : échoppe visible, éclairage réduit ou enseigne discrète avec petit cadenas et indication simple de l'objectif (coffre gardé dans le cimetière). Aucun popup répétitif. Le gobelin peut être absent ou en attente selon les ressources et la mise en scène retenues ; ne pas lui faire saluer le joueur comme si le magasin était accessible.

Au déblocage : conserver le contrôle du joueur et le loot du coffre comme feedback prioritaire. Afficher une notification brève « Marchand débloqué » avec icône et éventuellement un repère de retour au laboratoire. Ne pas forcer une téléportation ni interrompre un combat. Si la safe zone est déchargée, mémoriser le déblocage et jouer la présentation à la prochaine arrivée effective du joueur devant le magasin, pas hors caméra.

Première approche : échoppe éclairée, salut du gobelin, courte mise en valeur du point d'interaction. Si nécessaire, tutoriel contextuel minimal : montrer le bouton/zone d'accès puis laisser le joueur choisir son achat. Une visite guidée ne doit pas bloquer le joueur qui souhaite repartir ou fermer l'interface. Après la première visite, accès libre à tout moment depuis la safe zone.

## 5. Animations du marchand (P0)

Le répertoire du marchand contient une animation de salut et deux animations idle, dont une nommée ou identifiable comme `dwarf`. Ouvrir les fichiers et identifier leur contenu réel, leur durée, leurs pistes et leur rig avant de les associer. Ne pas supposer les noms de clips exacts. Si le format est FBX, GLB ou autre, passer par le pipeline existant. Retargeter si nécessaire sur le rig du gobelin, vérifier les éventuels défauts de pieds, mains, épaules et accessoires.

Créer un Animator dédié, sans dépendance au rig des monstres assemblables si cela n'est pas nécessaire. Utiliser des clips et transitions existants si possible :

| Etat | Usage | Règles |
|---|---|---|
| Idle principal | Etat par défaut du marchand disponible | Boucle propre, posture naturelle, aucun déplacement |
| Greeting / Hello | Salut | Animation ponctuelle, retour automatique vers Idle principal |
| Idle alternatif / Dwarf | Animation de vie ponctuelle | Déclenchement occasionnel, une seule lecture puis retour vers Idle principal ; respecter le mouvement fourni |

### 5.1 Salut et présence du joueur

- Jouer le salut lors de la première présentation du marchand disponible, seulement si le joueur peut réellement le voir.
- Par la suite, lorsqu'il entre dans la zone de visibilité/proximité, le marchand peut le saluer de temps à autre. Eviter de déclencher au moindre déplacement dans la zone. Point de départ configurable : probabilité de 25 à 35 % par nouvelle entrée, cooldown de 25 à 45 secondes, réarmement après sortie effective de la zone (hystérésis).
- Déterminer la visibilité avec la caméra réelle (ou le volume de visibilité existant), la distance et l'état de la scène, pas uniquement un `OnBecameVisible` si plusieurs caméras sont actives. Un marchand hors écran ne doit pas consommer son premier salut.
- Si le joueur ouvre l'interface pendant le salut, finir ou interrompre proprement l'animation avec transition courte. Ne jamais bloquer les achats en attendant la fin d'un clip.
- L'orientation peut s'ajuster légèrement vers le joueur si le comptoir et le rig le permettent ; ne pas tourner le marchand à 360 degrés de façon absurde.

### 5.2 Idle alternatif

- Déclencher le clip `dwarf` occasionnellement, par exemple après 12 à 25 secondes aléatoires d'Idle principal visible. Ces valeurs sont des réglages initiaux, pas des exigences du clip.
- Ne pas enchaîner les variantes immédiatement, ne pas relancer le même clip pendant sa lecture et ne pas interrompre un salut avec un idle secondaire.
- La priorité est : présentation/salut, puis idle alternatif, puis idle normal. Les transitions doivent être fluides et sans saut de pose.
- Désactiver le root motion si le marchand reste derrière son comptoir. Corriger le déplacement résiduel au niveau du clip si nécessaire. Eviter le glissement, les traversées de comptoir, les pieds flottants et les clips coupés brutalement.
- Hors écran ou scène déchargée, suspendre les mises à jour non nécessaires. Reprendre proprement sans saluts en rafale, sans coroutine orpheline et sans duplication du PNJ après un aller-retour.

## 6. Catalogue d'améliorations et périmètre V1 (P0)

Les six catégories suivantes constituent le catalogue cible. Trois catégories principales sont immédiatement compréhensibles (détecteur, pelle, sac) ; débloquer progressivement les autres selon la progression existante, afin de ne pas présenter six choix complexes lors de la toute première visite.

| ID logique | Catégorie | Effet réel | Disponibilité proposée |
|---|---|---|---|
| detector_range | Détecteur | Rayon effectif de détection | Ouverture |
| shovel_speed | Pelle | Durée effective de fouille | Ouverture |
| bag_capacity | Sac | Nombre maximum de membres transportés | Ouverture |
| move_speed | Bottes | Vitesse de déplacement de base | Après un premier achat |
| detector_quality | Détection rare | Qualité du loot de fouille, sans contourner les tables de zone | Après un premier achat |
| army_capacity | Commandement | Nombre maximum de monstres actifs | Après découverte du besoin d'une armée plus forte, via progression réelle |

Les identifiants sont indicatifs. Réutiliser ceux du projet s'ils existent. Si le commandement ou les skills ont déjà un système d'amélioration, centraliser les effets au lieu d'introduire une deuxième progression concurrente. Le marchand n'est pas un second laboratoire et ne permet pas de fabriquer directement des créatures.

Le marchand ne remplace pas l'inventaire des membres. Les équipements achetés sont permanents et automatiquement équipés ; aucun menu d'équipement supplémentaire n'est nécessaire dans cette V1. Le joueur ne doit pas avoir à choisir manuellement entre la pelle rouillée et la pelle dorée.

## 7. Progression visuelle des équipements (P0)

Exigence du game designer : réutiliser les meshes, UV et skins des équipements existants. Varier principalement les textures et matériaux pour rendre l'évolution immédiatement visible. **Ne pas lancer Meshy pour générer une nouvelle pelle, un nouveau détecteur ou un nouveau sac à chaque niveau.**

### 7.1 Trois niveaux visuels et statistiques pour les équipements principaux

| Equipement | Niveau 1 (existant) | Niveau 2 | Niveau 3 |
|---|---|---|---|
| Pelle | Fer rouillé, manche usé | Métal argenté/acier propre, manche renforcé par texture | Métal doré vieilli, accents bronze/or, finition prestigieuse |
| Détecteur | Aspect actuel, cuivre/fer usé, détails ternes | Boîtier argenté, bobine plus nette, accents lumineux discrets | Boîtier/cerclage doré, détails de couleur plus riches et émission contrôlée |
| Sac | Cuir brun usé, coutures simples | Cuir renforcé plus sombre, boucles argentées | Cuir violet/brun riche, boucles et coutures dorées, motifs discrets |
| Bottes | Aspect existant | Cuir et boucles renforcées argentées | Accents dorés et finition supérieure |

Pour la pelle, suivre strictement la progression rouillé -> argenté -> or. Pour le détecteur, évolution équivalente et visible en vue de gameplay. Les niveaux 2 et 3 sont des améliorations réelles, pas seulement des skins cosmétiques. Le détecteur rare améliore une autre statistique ; son niveau ne doit pas écraser le skin du rayon. Si un feedback visuel distinct est utile, utiliser une petite variation de l'émission ou de l'interface du détecteur, sans imposer de nouveaux modèles.

Trois niveaux sont livrés pour chaque équipement principal dans cette V1. Prévoir un catalogue extensible à davantage de niveaux via les données, sans inventer des dizaines d'étapes visuelles. Les niveaux supplémentaires éventuels pourront réutiliser un palier visuel ou en définir un nouveau. Ne pas afficher un niveau MAX trompeur si des niveaux existent réellement après le troisième.

### 7.2 Fabrication des variantes

- Localiser les textures sources et identifier les zones métalliques, bois, cuir, tissu, bobines, poignées et écrans. Ne pas teinter uniformément la texture complète. Conserver le manche de la pelle naturel et ses détails peints, le métal seul évolue principalement.
- Réutiliser les masques de matériau existants si disponibles. Sinon créer des masques propres via l'UV ou éditer des copies de textures dans le pipeline artistique existant. Vérifier les coutures UV et la cohérence des maps de roughness/metallic si le shader les emploie.
- Préserver la DA hand-painted, les aplats doux et la palette du jeu. L'argent doit être identifiable sans devenir blanc surexposé. L'or doit être chaud, légèrement vieilli, non chromé et non fluorescent. Ne pas changer le shader global pour obtenir un reflet.
- Utiliser des matériaux partagés, des variantes de texture ou `MaterialPropertyBlock` uniquement si compatible avec le pipeline de rendu/batching réel. Eviter les instanciations de matériaux et textures à chaque achat ou frame. Ne pas modifier les matériaux partagés d'autres objets par erreur.
- Respecter les pivots, attaches et animations actuelles. La pelle doit rester dans la main au moment de creuser, le détecteur doit conserver son orientation et son affichage, le sac doit rester accroché au bon os. Aucun changement de collider ou de rig nécessaire pour un simple changement de texture.
- Si la texture est intégrée à un atlas du joueur, ne pas recolorer le personnage entier. Créer une solution ciblée compatible avec l'atlas (masque, variante ou séparation existante), en évitant la duplication coûteuse de toute la texture du personnage pour chaque combinaison possible.
- Les références du shop exposant les outils sont des inspirations de couleurs, pas une obligation de générer leurs géométries.

### 7.3 Validation visuelle

Produire des captures comparatives des trois niveaux de pelle, détecteur et sac, avec la même lumière et la même caméra. Tester au minimum dans le magasin et en vue de gameplay. Les différences doivent être discernables sur téléphone sans zoomer. Vérifier les situations de marche, détection, fouille, retour laboratoire et changement de scène.

## 8. Equilibrage initial et données configurables (P0)

Les statistiques ci-dessous sont une proposition de départ à calibrer sur les valeurs réelles du jeu. Ne pas écraser les valeurs de base déjà validées. Utiliser des valeurs absolues calculées à partir de la base, et non des multiplicateurs empilés à chaque chargement.

| Catégorie | Niveau 1 | Niveau 2 | Niveau 3 | Prix N2 / N3 (or) |
|---|---|---|---|---|
| Rayon détecteur | 100 % | 120 % | 150 % | 50 / 150 |
| Durée de fouille | 100 % | 85 % | 70 % | 50 / 150 |
| Sac | Capacité existante (6 si inchangée) | Base + 2 | Base + 4 | 60 / 180 |
| Vitesse | 100 % | 108 % | 116 % | 80 / 240 |
| Détection rare | Poids existants | Poids rares x 1,20 | Poids rares x 1,45 | 100 / 300 |
| Commandement | Limite actuelle | Base + 1 | Base + 2 | 120 / 360 |

Pour la rareté, renormaliser les poids de tirage dans les tables éligibles de fouille, sans garantir artificiellement un objet rare à chaque action, ni introduire un membre absent de la zone. Préserver la logique de rareté, la disponibilité des pièces et les drops du boss. Ne pas permettre au joueur de trouver des pièces exclusives au boss avec un simple bonus de détecteur.

Pour la capacité d'armée, appliquer la limite au système réel de monstres actifs, pas au nombre de monstres possédés. Si le jeu n'a pas encore de gestion stable de cette limite, implémenter une limite non destructive et un mécanisme compatible avec la collection, ou garder l'offre non achetable tant que son effet n'est pas raccordé. Ne jamais supprimer des créatures existantes pour respecter un nouveau cap. Ne pas augmenter le nombre d'unités actives au-delà de ce que la navigation et les performances supportent.

Pour la vitesse, vérifier les animations, la caméra, le suivi des monstres, les collisions et les traversées du pont. Pour la pelle, modifier la durée réelle de l'action et synchroniser le feedback/animation. Pour le détecteur, synchroniser rayon affiché et rayon réel, y compris les détections en bordure de zone. Pour le sac, adapter tous les affichages et les règles de collecte sans perdre les objets existants.

## 9. Economie et boucle de retour (P0)

- Or = monnaie principale des améliorations permanentes du marchand. Utiliser le portefeuille existant. Les diamants restent une monnaie distincte ; pas de conversion automatique ni de boutique premium dans cette V1.
- Le premier coffre doit permettre une première amélioration dès la première visite. Proposition initiale si les valeurs actuelles sont incompatibles : 75 à 100 or pour le coffre, et quelques gains réguliers sur les premières victoires. Adapter les montants à la distribution réelle, sans accorder deux fois les gains existants.
- Vérifier que les combats, coffres et autres sources d'or existantes attribuent effectivement leur récompense. Ne pas dupliquer les drops. Le joueur doit comprendre d'où vient son or et pouvoir gagner de quoi revenir acheter une amélioration sans grind excessif.
- Le premier achat doit être utile quel que soit le choix entre rayon, vitesse de fouille et capacité. Les niveaux supérieurs doivent correspondre à un effort progressif, jamais à une obligation de regarder une publicité. Ne pas indexer les prix sur la puissance du joueur de manière cachée.
- Pour le calibrage, relever le gain d'or moyen par minute/rencontre, le nombre de retours au labo et le délai jusqu'à la deuxième amélioration. Cibles indicatives à tester : premier achat dès le retour du coffre, deuxième amélioration après quelques rencontres ou une nouvelle exploration, possibilité de choisir une autre catégorie plutôt que d'attendre un prix exponentiel.
- Une fois le marchand ouvert, le joueur conserve toujours l'accès au laboratoire, à la fouille et à l'assemblage sans achat obligatoire. Pas de péage de progression artificiel.

## 10. Interface et expérience d'achat (P0)

L'interface doit reprendre la DA et les composants UI du laboratoire : cadres gothiques, pierre violette, or, icônes lisibles et transitions fluides. Ne pas reproduire une boutique e-commerce ni un tableau de statistiques surchargé.

### 10.1 Entrée dans le magasin

Utiliser la convention d'interaction existante du laboratoire : approche du comptoir, indicateur contextuel et ouverture volontaire (si le laboratoire s'ouvre automatiquement, adapter au même langage UX avec un déclenchement distinct et éviter les réouvertures en boucle). L'ouverture ne doit pas se produire quand le joueur traverse simplement la zone pour aller au laboratoire. Exclure les interactions simultanées ; empêcher les conflits avec la carte, l'inventaire ou les écrans de combat.

Transition courte de caméra vers le comptoir/zone de présentation, si le système existant le permet. Conserver la caméra de gameplay intacte après fermeture. Utiliser une zone de présentation réelle ou le système de preview déjà disponible, sans rendre une deuxième scène complète en permanence. Les monstres attendent à proximité, sans changer de composition ni de stats ; empêcher leur IA de gêner l'interface, restaurer leur état à la fermeture.

### 10.2 Structure portrait

- Haut : titre localisé du marchand, solde d'or visible, bouton de fermeture selon les conventions actuelles.
- Zone haute/centrale : le gobelin et son comptoir restent visibles si possible ; l'équipement sélectionné doit être l'élément visuel principal. Montrer le véritable mesh avec le skin correspondant, pas une représentation générique.
- Zone basse : trois catégories principales en icônes (détecteur, pelle, sac) ; les catégories avancées apparaissent au fil des déblocages ou via un onglet secondaire simple. Eviter six grosses cartes et six boutons d'achat concurrents sur le même écran.
- Pour la catégorie sélectionnée : nom, niveau actuel, comparaison de la statistique actuelle avec la suivante, aperçu du skin suivant. Exemples : `6 -> 8`, `1,5 s -> 1,3 s`, `+20 % de portée`. Afficher des valeurs issues des données réelles, avec arrondis cohérents.
- Un seul CTA d'achat principal, prix en or, état disponible/insuffisant/MAX. Au niveau maximum, montrer clairement que l'amélioration est terminée, sans bouton trompeur. Si une catégorie est verrouillée, expliquer brièvement la condition réelle.
- Prévisualiser le niveau suivant sans modifier le personnage réel avant achat. Montrer clairement la distinction entre actuel et prochain. Si la preview tourne, préférer une rotation lente et limitée, pas un effet qui cache le design.
- Respecter les safe areas, résolutions portrait, taille tactile, localisation FR/EN existante, et l'accessibilité des états (ne pas utiliser seulement rouge/vert). Pas de texte directement peint dans les textures d'interface.

### 10.3 Achat et satisfaction

Au clic : valider disponibilité, coût et niveau attendu, débiter l'or et enregistrer le nouveau niveau dans une transaction cohérente, appliquer immédiatement l'effet et le skin, rafraîchir le portefeuille et la fiche. Bloquer les doubles clics/réentrances pendant la transaction, sans bloquer toute l'interface inutilement.

Feedback : animation courte de pièces, lueur sur l'objet, son d'achat, petit effet de transformation du rouillé vers l'argenté puis de l'argenté vers l'or, mise à jour des chiffres. Si le joueur est visible, lui montrer l'équipement désormais équipé. Le marchand peut réagir avec un mouvement disponible si cela s'intègre sans créer de nouveau clip ; ne pas détourner le salut systématiquement pour chaque achat. Durée indicative 0,5 à 1 seconde, sans attente imposée entre deux achats.

Si l'or est insuffisant, afficher le manque exact et une indication courte de la source d'or (combats/coffres). Pas de débit, pas de niveau gagné, pas de popup punitive. Fermer librement le magasin, y compris si aucun achat n'est réalisé. La sortie restaure correctement la caméra, l'UI du monde, le contrôle du joueur et les états des interactions.

## 11. Architecture des données et intégration (P0)

S'appuyer sur les services existants. Les noms suivants décrivent des responsabilités, pas des classes à créer systématiquement :

- Catalogue (ScriptableObjects ou données existantes) : ID stable, nom localisé, icône, conditions d'accès, niveaux, prix, valeur/modificateur, référence du palier visuel. Validation des IDs uniques, des prix non négatifs et des limites.
- Etat persistant : marchand ouvert, première présentation effectuée, première visite si nécessaire, niveau acheté par ID et version de données. Le cooldown de salut peut rester un état de session ; ne pas le rendre obligatoire dans la sauvegarde.
- Service d'amélioration : expose le niveau actuel, le prochain niveau, son coût, `CanPurchase`, `TryPurchase` et les stats effectives (noms indicatifs). Centralise la validation et la transaction avec le portefeuille. L'UI ne doit pas écrire directement dans les stats ou le portefeuille.
- Equipements visuels : résout les matériaux/skins à partir des niveaux, applique au joueur et à la preview via la même configuration. Ne pas enregistrer des références runtime de matériaux dans la sauvegarde.
- Contrôleur du magasin : état fermé/ouvert, interactions, animations, affichage, événement de déblocage, camera/UI lifecycle. Eviter les dépendances directes fragiles entre les scènes additives.

### 11.1 Sauvegarde et robustesse

- Conserver la sauvegarde actuelle et migrer les anciennes données sans supprimer l'or, les monstres, les membres, les découvertes ou les accès de zones.
- Un nouveau joueur commence avec les valeurs actuelles et les skins de base, aucun achat forcé. Une sauvegarde ancienne récupère les valeurs correspondant à sa progression existante, sans appliquer deux fois un bonus.
- La monnaie et le niveau acheté doivent être persistés ensemble selon le mécanisme de transaction/sauvegarde existant. En cas d'échec, ne pas afficher un succès trompeur ; éviter perte d'or ou upgrade gratuit. Si une atomicité complète est impossible, documenter et implémenter une récupération idempotente adaptée à la sauvegarde locale.
- Réappliquer les valeurs et skins au chargement du joueur, au respawn et après retour de scène, à partir de l'état persistant. Ne pas multiplier la vitesse ou le rayon à chaque chargement.
- Nettoyer les abonnements aux événements, timers, previews, caméras, coroutines et références à l'ouverture/fermeture/déchargement. Un seul magasin et un seul vendeur actifs dans la safe zone.
- Ne pas déplacer le portefeuille ou la progression dans la scène du marchand ; les données doivent rester disponibles lorsque la safe zone est déchargée.

## 12. Publicités récompensées (P1, après validation de l'économie)

Prévoir une intégration légère avec le service rewarded existant, sans ajouter un nouveau SDK. Ne pas conditionner la livraison du marchand à la disponibilité d'un réseau publicitaire. Les deux placements les plus naturels sont :

- Doubler l'or d'un coffre éligible si le système existant le permet (récompense de base toujours disponible, une seule bonification par coffre, traitement du premier déblocage sur la récompense de base).
- Boost temporaire d'efficacité de fouille ou de détection, par exemple 5 minutes de temps de jeu actif, sans changer le niveau permanent ni son skin. Limiter à un boost pertinent pour la V1 ; ne pas saturer le magasin de boutons pub.

Les upgrades permanents restent achetables avec l'or. Pas d'amélioration permanente gratuite contre publicité dans la V1 afin de préserver la valeur de l'or. Pas de bouton rewarded fonctionnel si le service n'est pas raccordé ou disponible. En cas de fermeture, échec réseau ou callback absent, aucun bonus ne doit être attribué ; en cas de callback répété, attribuer une seule fois. Clarifier dans l'UI l'effet, la durée et les conditions du boost ; respecter les règles de consentement et d'âge déjà gérées par le jeu.

## 13. Direction artistique, son et performance mobile (P0)

- Conserver la DA originale hand-painted cartoon gothique : bois brun, pierre violette désaturée, toile violette, cuir, dorures, lumières chaudes. Ne pas basculer dans le photoréalisme ni les halos néon excessifs.
- Réutiliser les textures, meshes, shaders, VFX (JMO si présent) et sons existants. Garder les modèles générés raisonnables en complexité, textures et matériaux en fonction des budgets existants. Pas de nouveau pack volumineux pour quatre équipements recolorés.
- Choisir une résolution de texture adaptée à la taille écran, importer avec compression et mipmaps appropriés aux assets 3D, vérifier le rendu Android et les éventuelles variantes de matériaux. Partager les textures quand possible.
- Réduire les lumières dynamiques, particules, transparences et overdraw. Le gobelin peut être animé uniquement quand utile ; le magasin est statique. Utiliser des colliders simples et éviter les mises à jour coûteuses par frame.
- Objectif de 60 FPS sur téléphone milieu de gamme si réaliste pour le projet ; comparer aux performances avant l'itération dans les mêmes conditions. La consommation mémoire du streaming et la taille installée du jeu sont deux sujets distincts : mesurer les deux si possible.
- Tester safe zone, retour depuis la zone 2, menu fermé/ouvert, plusieurs achats et plusieurs monstres actifs. Noter FPS/frame time, draw calls, mémoire, taille de build et anomalies, si les outils/environnements le permettent. Ne pas présenter un test Editor comme un test sur téléphone.

## 14. Télémétrie (P1)

Réutiliser exclusivement le SDK analytics et les conventions déjà intégrés. Si aucune collecte n'est disponible, fournir une abstraction cohérente ou documenter les événements prévus, sans ajouter de dépendance externe non demandée. Ne pas envoyer de données personnelles.

| Evénement indicatif | Paramètres utiles |
|---|---|
| merchant_unlocked | zone, source de déblocage, temps de jeu, solde or |
| merchant_opened | première visite, temps de jeu, solde |
| upgrade_viewed | catégorie, niveau actuel, niveau proposé, prix |
| upgrade_purchased | catégorie, ancien/nouveau niveau, prix, solde après achat |
| upgrade_purchase_failed | catégorie, niveau, raison (or insuffisant, max, indisponible) |
| merchant_closed | durée de visite, nombre d'achats |
| merchant_rewarded_completed | placement, récompense attribuée (uniquement si implémenté) |

Eviter le spam d'événements à chaque frame ou rafraîchissement UI. Dédupliquer les achats et le déblocage. Les indicateurs clés sont le taux de première visite après déblocage, le taux de premier achat, les catégories choisies, les retours au marchand et le délai entre deux achats. La rétention et les rewarded ads par jour devront être mesurés sur des joueurs réels, pas déduits d'un test local.

## 15. Plan d'exécution

### Phase A - Audit et assets

Inventorier les références et animations de temp-dev. Générer/réutiliser les modèles Meshy, nettoyer les meshes, préparer rig et clips, créer les prefabs et les variantes de matériaux. Poursuivre les systèmes de jeu en parallèle des étapes bloquées par les assets.

### Phase B - Fonctionnalités P0

Placer le magasin, raccorder le coffre, créer le déblocage persistant, les animations, les données, l'économie, l'interface et les achats. Raccorder tous les effets au gameplay réel. Valider chaque catégorie indépendamment avant de poursuivre.

### Phase C - Polish et P1

Affiner les transitions, le feedback d'achat, la visibilité en gameplay, les animations de vie, les sons et l'équilibrage. Ajouter les événements analytics et les rewarded optionnels uniquement si le socle est stable et le service publicitaire disponible.

### Phase D - Validation et livraison

Compiler, lancer les tests disponibles, tester le parcours complet depuis une nouvelle partie et une sauvegarde existante. Corriger les régressions causées par cette itération. Mettre à jour la documentation et fournir le rapport final détaillé. Ne pas masquer les erreurs, ni déclarer des tests effectués s'ils ne l'ont pas été.

## 16. Critères d'acceptation et tests

| ID | Scénario | Résultat attendu |
|---|---|---|
| M01 | Nouvelle partie avant le premier coffre | Magasin visible, fermé, aucun achat possible, tutoriel du labo intact |
| M02 | Premier combat / entrée zone 2 sans coffre | Marchand toujours fermé |
| M03 | Réclamer le premier coffre gardé | Or ajouté une fois, ouverture persistante, notification courte |
| M04 | Safe zone déchargée lors du déblocage | Au retour, magasin ouvert, premier salut joué seulement en vue |
| M05 | Recharger une ancienne sauvegarde avec coffre déjà réclamé | Accès réconcilié sans refaire le coffre ni doubler l'or |
| M06 | Approcher puis repartir du marchand à répétition | Salut occasionnel, pas de spam ni de mouvement hors du comptoir |
| M07 | Rester à proximité | Idle normal et variante dwarf s'enchaînent proprement |
| M08 | Marcher devant le laboratoire et le magasin | Pas de conflit d'ouverture, armée libre de circuler |
| M09 | Premier achat avec l'or du coffre | Choix réel, débit exact, upgrade et feedback immédiats |
| M10 | Solde insuffisant / double clic / achat au niveau max | Aucun débit ou gain erroné, message adapté |
| M11 | Pelle niveaux 1, 2, 3 | Rouillé, argenté, or distincts ; temps de fouille réellement réduit |
| M12 | Détecteur niveaux 1, 2, 3 | Skin distinct, rayon visuel et logique alignés |
| M13 | Sac amélioré avec inventaire non vide | Capacité et UI augmentées, aucun membre perdu |
| M14 | Vitesse / qualité de loot / commandement | Effets réels et plafonds respectés, pas de duplication ni de dépassement involontaire |
| M15 | Fermer la boutique et utiliser le labo | Caméra, contrôle, inventaire et assemblage restaurés correctement |
| M16 | Aller-retour zone 1/2, sauvegarde/rechargement | Or, niveaux, skins et stats stables ; aucun vendeur dupliqué |
| M17 | Absence réseau / Meshy / SDK pub | Aucun faux succès ; fallback fonctionnel et limitations documentées |
| M18 | Achat avec crash/échec de sauvegarde simulé si faisable | Cohérence du portefeuille et du niveau, récupération idempotente |
| M19 | Petit écran portrait et plusieurs monstres actifs | UI lisible, aucun masquage gênant ni blocage de navigation |
| M20 | Build Android ou test équivalent disponible | Compilation, absence de régression mesurable, rapport réel des tests |

Ajouter des tests automatisés de progression, prix, transaction, calcul des stats et migration lorsque le framework existant le permet. Faire des tests manuels de la mise en scène et des animations. Ne pas utiliser des cheats de debug comme preuve que la boucle économique fonctionne ; une partie normale doit permettre de débloquer et d'acheter au marchand.

## 17. Livrables

- Magasin et marchand intégrés dans la safe zone, prefabs et animations fonctionnels, références Meshy et exports rangés.
- Catalogue configurable, système d'achat persistant, effets réels sur les six catégories ou état explicite des dépendances bloquées.
- Variantes de textures des équipements, notamment les trois niveaux rouillé/argenté/or de la pelle et progression équivalente du détecteur ; captures comparatives en magasin et en jeu.
- Interface finalisée et feedback d'achat, déblocage permanent relié au premier coffre, sauvegarde compatible avec les parties existantes.
- Manifeste des assets générés et rapport de tests, liste des fichiers modifiés, réglages économiques finaux et raisons des écarts par rapport aux valeurs proposées.
- Bilan de performance et taille de build si mesurés, avec distinction entre mesures réelles et objectifs. Lister les blockers éventuels, placeholders, animations manquantes, tâches Meshy échouées et opérations manuelles restantes.

Le critère final est l'expérience vécue : le joueur revient avec son or, rencontre un vendeur vivant et identifiable, choisit une amélioration compréhensible, voit son équipement évoluer et ressent immédiatement son bénéfice en retournant explorer. Ne pas considérer le travail terminé si le magasin est uniquement joli mais que l'amélioration n'a pas d'effet réel sur le gameplay.
