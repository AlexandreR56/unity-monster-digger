# MONSTER DIGGER - ZONE 02 : CIMETIERE ABANDONNE

## 1. Mission

Transformer la deuxième zone actuellement présente dans Monster Digger en un véritable territoire jouable, cohérent avec la carte du monde, visuellement distinct de la safe zone et adapté à un jeu mobile hypercasual / casual.

La priorité est de construire un level design complet, pas simplement d'ajouter des ennemis et des décorations sur une grande surface de terrain.

La boucle de gameplay reste : explorer, détecter, creuser, collecter, assembler des monstres, constituer une armée, combattre, récupérer de meilleures parties anatomiques, vaincre un boss et accéder au territoire suivant.

Ne pas développer le marchand dans cette intervention. Préparer son économie à travers les récompenses en pièces d'or, notamment le premier coffre gardé.

## 2. Analyse préalable obligatoire

Avant toute modification :

- Lire les fichiers de documentation et les instructions de développement du projet.
- Examiner la scène Main, la safe zone, la zone 2 actuelle, les portails, la caméra, le système d'armée, le combat, l'inventaire, la sauvegarde et la carte du monde.
- Examiner la vidéo `MonsterDigger_Main_2026-12-03_20-56-35-615_96b373.mp4` si elle est disponible dans les ressources du projet. Vers 37 secondes, la carte du monde montre la safe zone et le cimetière abandonné reliés par une passerelle. Vers 45 secondes, l'exploration montre au contraire une grande surface herbeuse et terreuse peu aménagée. Ce décalage doit être corrigé.
- Examiner les frameworks Brototo et Evermaker ainsi que les VFX JMO disponibles.
- Recenser tous les assets 3D Meshy, les textures, les sprites et les références artistiques déjà générés, notamment dans `art-source`.
- Identifier les modèles du roi des squelettes, des squelettes existants, des arbres, des tombes, des lanternes, des coffres, des sarcophages, des portails et des cadenas.
- Vérifier les fonctionnalités déjà implémentées avant d'en créer de nouvelles.

Réutiliser activement les ressources existantes, même si elles ne sont pas encore importées ou présentes dans Main. Ne pas régénérer un asset équivalent sans justification. Préserver la direction artistique et les acquis des précédentes phases de polish.

## 3. Vision du monde

Les territoires sont des plateaux de terrain ordinaires, praticables et délimités, séparés par un vide visible. Ils ne doivent pas ressembler à des rectangles de sol s'étendant indéfiniment.

La carte du monde constitue une représentation miniature de cet univers. Les vignettes sont des évocations artistiques, pas des plans à reproduire au mètre près. En revanche, la topologie des connexions doit être fidèle : safe zone, passerelle, cimetière abandonné, passerelle suivante vers le marais putride.

Le joueur doit avoir l'impression de parcourir physiquement le monde qu'il voit sur la carte, sans écran de chargement systématique et sans téléportation visible pendant une traversée normale.

Conserver le portail existant au nord de la safe zone. Ne pas imposer une correspondance absolue entre l'orientation de la caméra en jeu et l'orientation graphique des îlots sur la carte. Assurer en priorité la cohérence des connexions et de la progression.

## 4. Architecture Unity et streaming des territoires - P0

### 4.1. Architecture cible

Privilégier des scènes additives chargées et déchargées dynamiquement plutôt qu'une scène unique contenant à terme tous les territoires.

Organisation indicative, à adapter aux conventions du projet :

```text
Bootstrap / Persistent
    GameManager et services existants
    Joueur et armée active
    Caméra et contrôles
    UI, audio, sauvegarde, inventaire
    WorldStreamingController
    WorldState / progression

Zone_01_SafeCemetery
    Terrain, laboratoire, décor et points d'intérêt

Zone_02_AbandonedCemetery
    Terrain, décor, ennemis, fouilles, coffre, boss

Zone_03_PutridSwamp
    Future zone, non développée dans cette intervention

Connection_01_02
    Passerelle et signalétique

Connection_02_03
    Portail verrouillé, amorce de passerelle et décor distant
```

Les connexions peuvent être des scènes additives légères ou des prefabs gérés par le système de streaming. Choisir la solution la plus simple compatible avec l'architecture actuelle. Une connexion ne doit jamais être déchargée alors que le joueur ou un monstre actif l'utilise.

Ne pas créer plusieurs GameManager, EventSystem, AudioListener, caméras principales ou services de sauvegarde. Le joueur et son armée ne doivent pas appartenir à une scène de territoire susceptible d'être déchargée.

Migrer progressivement l'existant. Ne pas casser les références du laboratoire, des frameworks, des sauvegardes ou du Gameplay Recorder en déplaçant les objets de Main.

### 4.2. Chargement naturel par les passerelles

- Lorsque le joueur approche d'un portail accessible, commencer à précharger le territoire adjacent de manière asynchrone.
- Lorsque le joueur marche sur la passerelle, terminer le chargement, l'activation des objets nécessaires et la préparation de la navigation du territoire de destination.
- Ne pas attendre le milieu de la passerelle pour démarrer systématiquement le chargement.
- Garder le terrain et les colliders de destination disponibles avant d'autoriser l'accès physique.
- Si le chargement n'est pas terminé, utiliser une attente très courte à un point sûr de la passerelle ou une transition visuelle discrète et justifiée. Ne jamais laisser le joueur marcher dans le vide faute de sol chargé.
- Conserver la caméra, le joystick, l'armée et leurs états pendant la traversée.
- Permettre le retour dans la safe zone à tout moment par le même pont.

Utiliser les API de chargement asynchrone compatibles avec la version Unity du projet. Introduire Addressables uniquement si cela apporte un bénéfice démontré ou si le projet les utilise déjà. Ne pas changer de pipeline ni de stratégie de distribution sans nécessité.

### 4.3. Politique de résidence mémoire

Prévoir une politique configurable : zone courante toujours chargée, zone précédente conservée tant qu'elle est proche ou nécessaire, zone suivante préchargée à l'approche si elle est accessible et si le budget mémoire le permet.

Le joueur ne doit pas entraîner le chargement simultané de toutes les zones. A terme, viser un maximum usuel de trois territoires détaillés résidents, et moins lorsque les mesures de mémoire l'exigent. Ce nombre n'est pas une obligation de charger trois scènes en permanence.

Une zone éloignée peut être représentée par un proxy visuel très léger si elle doit rester visible depuis un pont ou le bord d'un plateau.

Prévoir une hystérésis entre les distances de chargement et de déchargement pour éviter les chargements répétés lorsque le joueur hésite ou fait demi-tour.

Une zone verrouillée ne nécessite pas le chargement de sa scène complète. Un décor distant suffit pour annoncer le territoire suivant.

### 4.4. Persistance et navigation

- Conserver les états métier indépendamment des GameObjects des scènes.
- Utiliser des identifiants stables pour les territoires, portails, coffres uniques, boss, points de fouille et points d'intérêt.
- Préserver les données de l'inventaire et de l'armée pendant toutes les transitions.
- Sauvegarder l'état utile d'un territoire avant son déchargement et le restaurer lors de son rechargement.
- Ne pas régénérer un coffre unique ou un boss déjà vaincu par simple aller-retour entre deux scènes.
- Conserver les monstres actifs, leurs membres, leur santé et leurs caractéristiques.
- Garantir une navigation continue entre les NavMesh des territoires et des ponts, avec des liens ou une solution équivalente si nécessaire.
- Ne pas recalculer la totalité de la navigation à chaque traversée.
- Tester le demi-tour sur un pont et les demandes de chargement concurrentes.
- En cas d'échec de chargement, conserver une zone sûre et permettre une nouvelle tentative.

La carte du monde, les portails et le streaming doivent exploiter la même source de vérité concernant les territoires et leurs connexions.

## 5. Matérialisation du vide et des limites - P0

### 5.1. Géométrie des plateaux

Le terrain doit réellement s'arrêter aux limites de chaque territoire. Un simple plan infini caché par une clôture ne suffit pas.

Créer un contour organique, avec :

- Des rebords rocheux et des falaises stylisées.
- Des variations naturelles de hauteur sur les faces extérieures.
- Quelques racines et pierres visibles sur les bords.
- Des clôtures et murets lorsque cela est cohérent avec le cimetière.
- Des ouvertures visuelles vers le vide, sans rendre les limites dangereuses pour le joueur.

Privilégier des modules réutilisables ou une géométrie légère générée dans Unity, avec des matériaux partagés. Ne pas faire générer une île entière par Meshy : le terrain jouable, ses dimensions et sa navigation doivent rester maîtrisables.

Appliquer ce principe également aux abords de la safe zone, au minimum autour de son portail de sortie, sans refaire inutilement son level design validé.

### 5.2. Fond 2D et parallaxe

Sous les plateaux, représenter le vide par un fond illustré compatible avec la DA du territoire : nuages sombres, brume violette, profondeur nocturne et rares silhouettes rocheuses distantes.

Prévoir plusieurs couches légères :

- Fond lointain bleu-violet, faiblement mobile.
- Couche de nuages intermédiaire, avec un décalage modéré lors des mouvements de caméra.
- Quelques nappes de brume plus proches des falaises.

Utiliser de préférence des textures répétables ou des couches suffisamment étendues pour ne jamais montrer leurs limites à l'écran. Eviter les motifs de nuages facilement reconnaissables et les raccords visibles.

Les coefficients de parallaxe doivent être configurables et ajustés au rendu réel de la caméra. Préserver une illusion de profondeur sans provoquer de mouvement excessif ou de gêne visuelle.

Ne pas utiliser de brouillard volumétrique, de simulation de nuages 3D ou de post-traitement lourd. Limiter les superpositions alpha, notamment sur les grandes surfaces.

Prévoir une transition colorimétrique naturelle lorsque le joueur passe de la safe zone au territoire squelette. Les futurs biomes devront pouvoir utiliser leurs propres fonds sans modifier le système.

### 5.3. Sécurité des bords

Aucune chute punitive. Le joueur et les monstres ne peuvent pas tomber dans le vide lors d'un déplacement normal.

Combiner des limites de navigation, des colliders simples et des éléments visuels cohérents. Eviter les murs invisibles placés au milieu du terrain ou trop loin de son contour apparent.

Les ennemis, les effets de recul et les formations de l'armée ne doivent jamais projeter une créature dans le vide. Prévoir un mécanisme de récupération de position uniquement en cas d'erreur technique.

## 6. Passerelle d'entrée et signalétique - P0

Après le portail existant de la safe zone, construire une véritable passerelle suspendue, courte et symbolique, en bois vieilli et cordages ou chaînes, avec des ancrages gothiques en pierre.

Le joueur doit voir le vide de part et d'autre pendant la traversée. Avec la caméra actuelle, vérifier que les deux rives sont clairement distinctes et que le pont ne ressemble pas à un simple chemin posé sur l'herbe.

Dimensionnement indicatif : traversée de 3 à 5 secondes à vitesse normale, largeur suffisante pour le joueur et plusieurs monstres, au moins trois largeurs de personnage comme point de départ. Ajuster selon la taille réelle des agents et les résultats des tests de navigation.

Prévoir des garde-corps stylisés ou cordages visibles. Pas de balancement physique du sol ; une animation décorative discrète des cordes est acceptable si elle est peu coûteuse.

Ajouter à l'arrivée un panneau gothique portant `ZONE 2` et un emblème du roi des squelettes. Utiliser une enseigne 3D sans texte intégré dans le modèle, un portrait ou une icône existante, et du texte dynamique localisable.

Ne pas interrompre le déplacement avec un écran de présentation. Une brève apparition du nom de la zone est acceptable si elle reste discrète.

## 7. Level design complet de la zone 2 - P0

### 7.1. Dimensions et philosophie

Viser une surface jouable d'environ 2 à 3 fois celle de la safe zone, et non des dimensions linéaires multipliées par trois. Commencer par mesurer la surface utile actuelle de la safe zone.

La zone doit être semi-ouverte : un chemin principal facilement identifiable, deux branches facultatives et des raccourcis naturels permettant de revenir vers l'entrée.

Ne pas construire un couloir rectiligne, un labyrinthe complexe ou une grande plaine vide. Alterner espaces de respiration, lieux de combat, zones de fouille, compositions décoratives et points d'intérêt.

La progression doit rester compréhensible sans minimap permanente ni longues instructions.

### 7.2. Plan fonctionnel indicatif

```text
                     NORD
                       |
        Portail verrouille vers le marais
                       |
          Mausolee + esplanade du boss
                 /             \
       Fouilles rares       Tombeau collectif
                 \             /
             Carrefour funeraire
                 /             \
          Fosses de terre     Coffre garde
                 \             /
              Allee d'introduction
              Arbre + squelette inerte
                       |
              Panneau ZONE 2
                       |
              Passerelle suspendue
                       |
                 SAFE ZONE
```

Ce plan représente les relations entre les lieux, pas une grille de placement obligatoire. Adapter les formes, les distances, les orientations et les compositions pour obtenir une circulation naturelle. Les branches doivent reconnecter le parcours lorsque cela est pertinent ; ne pas multiplier les impasses.

### 7.3. Espaces à construire

| Espace | Fonction | Composition |
|---|---|---|
| Entrée et passerelle | Transition, orientation | Ancrages, vide, panneau, lanternes |
| Allée d'introduction | Premier combat naturel | Arbre mort, squelette inerte, quelques tombes |
| Carrefour funéraire | Orientation et choix | Dalles fissurées, monument ou sarcophage, branches visibles |
| Fosses de terre | Fouilles et surprises | Terre meuble, ossements, squelettes émergents |
| Coffre gardé | Premier objectif économique | Enclos ouvert, ennemis, coffre visible |
| Tombeau collectif | Utilité non combattante de l'armée | Sarcophage ouvrable, espace de regroupement |
| Fouilles rares | Récompenses de progression | Sol distinct, ruines, lueurs magiques discrètes |
| Mausolée | Repère majeur et découverte | Chapelle gothique en ruine, accès violet, parvis |
| Esplanade du boss | Combat final et récompense | Espace dégagé, décor périphérique, sortie de secours |
| Sortie nord | Projection vers la zone 3 | Portail verrouillé, cadenas crâne, amorce de pont |

### 7.4. Lisibilité et densité

- Conserver les espaces ouverts pour le déplacement de l'armée, les combats et les fouilles.
- Rendre les espaces ouverts visuellement intéressants avec les textures, decals et variations de terrain, sans ajouter des obstacles partout.
- Regrouper les tombes et les ossements en compositions naturelles.
- Utiliser les points d'intérêt comme repères visuels.
- Prévoir des chemins secondaires permettant de contourner certains ennemis.
- Garantir un accès libre vers la safe zone.
- Ne pas placer les points de fouille derrière des monuments ou sous des branches susceptibles de masquer les interactions.
- Prévoir des zones suffisamment larges pour les formations et les affrontements de plusieurs monstres.

Construire d'abord un blockout complet avec les dimensions de gameplay. Valider le parcours, la durée de déplacement, la navigation et la caméra avant d'investir dans les détails artistiques.

## 8. Premier combat : le squelette sous l'arbre - P0

Le premier ennemi doit introduire le combat automatique sans tutoriel textuel envahissant.

Mise en scène :

1. A quelques secondes de l'arrivée, le joueur aperçoit un squelette inerte, appuyé contre un arbre mort ou assis à son pied.
2. A l'approche du joueur, une légère lumière apparaît dans ses orbites et ses os se mettent à bouger.
3. Le squelette se redresse progressivement, avec un son et quelques particules.
4. Il se dirige vers le fossoyeur.
5. Le monstre du joueur réagit automatiquement et l'intercepte.
6. Le combat est court et lisible.
7. Le squelette vaincu laisse une récompense en pièces d'or et/ou une partie anatomique, selon la configuration de cette rencontre.
8. Les commandes du joueur restent disponibles.

Cette rencontre doit être normalement gagnable avec un premier monstre complet issu de la progression initiale. Vérifier également les configurations faibles et incomplètes ; ne pas garantir artificiellement la victoire à toutes les compositions.

Si le joueur arrive sans monstre ou avec une armée inactive, il peut éviter l'ennemi ou faire demi-tour. Le squelette ne doit pas bloquer l'unique passage vers la safe zone. Ne pas rendre la première rencontre obligatoire pour quitter la zone.

Réutiliser un squelette existant et un arbre mort déjà généré. Ne créer un nouveau modèle d'arbre que si les assets disponibles ne permettent réellement pas cette composition.

## 9. Population et apparitions des ennemis - P0

Le thème dominant est le squelette. Utiliser les familles anatomiques existantes et les nouvelles variantes décrites plus loin.

Varier les comportements et les présentations :

- Squelette inerte contre un arbre ou une tombe, qui s'anime au passage.
- Squelette allongé au sol, qui se recompose et se redresse.
- Squelette surgissant progressivement d'une fosse de terre avec poussière et fragments.
- Squelette déjà vivant, qui détecte le joueur à proximité ou dans son champ de perception.
- Squelette décoratif réellement inerte, qui ne se transforme jamais en ennemi.

Distinguer les squelettes décoratifs des récompenses récupérables. Ne pas faire disparaître artificiellement les ennemis devant le joueur.

Les émergences doivent être annoncées visuellement pendant un court instant et utiliser plusieurs variantes d'animation ou de timing. Utiliser les VFX JMO, les particules de terre et les textures de trous existantes.

Ne pas déclencher des combats sur chaque excavation. Ne pas faire surgir un groupe directement sous le joueur ou derrière lui sans signal.

### 9.1. Densité et difficulté

Combat modéré, plus fréquent que dans la safe zone, mais avec des moments de respiration pour la collecte et l'exploration.

Point de départ d'équilibrage :

| Etape | Rencontre indicative | Objectif |
|---|---|---|
| Arrivée | 1 squelette simple | Comprendre le combat |
| Première branche | 1 à 2 ennemis simples | Confirmer l'utilité de son monstre |
| Carrefour | Petits groupes espacés | Encourager une armée de 2 à 3 monstres |
| Coffre et fouilles rares | Groupes incluant des variantes équipées | Valoriser les parties améliorées |
| Mausolée | Roi des squelettes | Premier objectif majeur |

Ces quantités sont des hypothèses à ajuster aux statistiques existantes. Ne pas coder ces valeurs en dur. Prévoir des configurations de rencontre, des budgets d'ennemis actifs et des distances d'activation.

Le joueur peut commencer avec un seul monstre. Après une ou deux rencontres, il doit comprendre l'intérêt de renforcer son armée. Une créature exceptionnelle peut permettre d'aller plus loin seule : ne pas imposer un nombre minimal arbitraire de monstres pour les combats ordinaires.

Eviter le scaling permanent des ennemis sur la puissance du joueur : le joueur doit ressentir les bénéfices de sa progression.

Les ennemis ne poursuivent jamais le joueur dans la safe zone. Définir une limite claire de poursuite et un retour naturel à leur zone d'origine. Conserver les règles de retraite et de récupération des monstres précédemment validées.

## 10. Deux nouvelles variantes anatomiques de squelette - P0 / P1

Le roi des squelettes existe déjà. Nous souhaitons limiter les nouvelles générations de personnages à deux modèles complets, réutilisables par le pipeline anatomique actuel.

### 10.1. Squelette guerrier

Silhouette cartoon gothique, proportions compatibles avec les squelettes existants.

- Une tête reconnaissable avec casque de fer simple ou protection frontale.
- Un torse protégé par un plastron grossier, usé, de type métal récupéré.
- Un bras portant une épée courte.
- Un bras portant un bouclier rond ou légèrement gothique.
- Deux jambes osseuses avec protections simples, éventuellement asymétriques.

### 10.2. Squelette brigand / tireur

Silhouette complémentaire, plus légère et mobile.

- Une tête de squelette avec coiffe ou capuche déchirée.
- Un torse léger avec ceinture et protection artisanale.
- Un bras portant un pistolet fantasy ancien et stylisé, cohérent avec l'univers et non réaliste.
- Un autre bras libre, ou équipé d'une petite dague / protection légère.
- Deux jambes osseuses avec accessoires simples.

Les armes doivent rester immédiatement identifiables depuis la vue top. Ne pas ajouter de détails minuscules ni de multiples accessoires mobiles inutiles.

### 10.3. Intégration dans le système anatomique existant

Exploiter le pipeline Blender / Rig Pro / Unity déjà utilisé pour les autres familles :

- Une armature commune compatible avec le système existant.
- Six parties anatomiques interchangeables : tête, torse, bras droit, bras gauche, jambe droite, jambe gauche.
- Conservation des poids, bind poses et points d'attache.
- Découpage des meshes et validation de chaque partie isolée.
- Miniatures d'inventaire lisibles et cohérentes.
- Conservation de l'identité anatomique pendant l'assemblage, la réanimation, le combat et la sauvegarde.

Les équipements doivent rester associés à leur partie anatomique, idéalement via un mesh ou un attachement enfant de l'os approprié. Ne pas déformer une épée, un bouclier ou un pistolet par un skinning inadapté.

Ne pas créer un inventaire d'armes séparé pour cette intervention. Le joueur récupère le bras équipé, le torse protégé ou la tête casquée et les utilise directement dans ses futures créations. L'équipement devient ainsi une conséquence visible de l'assemblage.

### 10.4. Effets des parties équipées

| Partie | Effet attendu |
|---|---|
| Bras avec épée | Attaque de mêlée plus efficace |
| Bras avec bouclier | Réduction configurable de certains dégâts reçus |
| Bras avec pistolet | Attaque à distance, portée et cadence distinctes |
| Torse avec plastron | Protection ou points de vie supplémentaires |
| Tête casquée | Bonus défensif simple |
| Bras léger avec dague | Attaque rapide de mêlée |

Ne pas inventer un système de combat complexe. Utiliser les caractéristiques actuelles et ajouter les données strictement nécessaires pour les comportements d'attaque à distance et de protection.

Une créature hybride doit pouvoir bénéficier de ces propriétés. Si elle possède une épée et un pistolet, utiliser une règle simple et déterministe de sélection d'attaque suivant la distance. Eviter les doubles dégâts non prévus.

Le pistolet fantasy peut utiliser un projectile stylisé ou une simulation légère d'impact, avec un signal visuel clair, sans physique coûteuse. Respecter les membres réellement présents : pas d'attaque provenant d'un bras absent.

Configurer les caractéristiques, raretés et capacités dans les données existantes plutôt que dans les prefabs ou animations en dur.

## 11. Fouilles, rareté et récompenses - P0

La safe zone fournit principalement des pièces de base communes. La zone 2 doit proposer une meilleure qualité moyenne de découvertes, avec des pièces communes améliorées, peu communes si cette rareté existe, et rares.

Conserver les familles et niveaux de rareté existants. Si une nouvelle catégorie est nécessaire, la définir de manière compatible avec les données actuelles. Ne pas renommer ou rééquilibrer globalement les anciennes parties sans justification.

Répartir les fouilles selon le risque :

- Près de l'entrée : ressources accessibles et principalement communes.
- Dans les branches et zones de combat : meilleure probabilité de pièces équipées et de rareté supérieure.
- Vers les fouilles rares et le mausolée : récompenses plus convoitées, sans les rendre systématiquement garanties.

Les ennemis peuvent laisser une partie anatomique réellement présente sur leur corps. Le joueur doit pouvoir convoiter une épée, un bouclier ou un plastron qu'il voit sur un adversaire.

Prévoir des tables de récompenses configurables, sans dupliquer les systèmes existants. Les probabilités et quantités définitives seront ajustées après les tests.

Réutiliser le système de révélation 3D des parties anatomiques, les contours, les animations de récupération, le sac et les retours haptiques existants.

Si le sac est plein, conserver les récompenses importantes récupérables via le mécanisme prévu dans le projet. Empêcher la duplication et la perte injustifiée d'un objet unique lors d'un changement de scène.

## 12. Coffre gardé et première économie - P0

Créer un coffre gothique visible depuis un chemin secondaire, protégé par un petit groupe d'ennemis.

Le joueur doit comprendre visuellement que les ennemis protègent le coffre. Utiliser un verrou, un halo discret ou une indication d'engagement, sans texte permanent.

- Le coffre s'ouvre après la défaite du groupe associé.
- Son couvercle s'anime naturellement.
- Les pièces d'or jaillissent et rejoignent le compteur existant avec un feedback visuel et sonore.
- Le premier coffre est une récompense unique, enregistrée dans la sauvegarde.
- Configurer le montant en données, sans définir définitivement les prix du futur marchand.
- Ne pas imposer de publicité pour ouvrir ou récupérer le coffre.

La monnaie du premier coffre est l'or, conformément à la décision actuelle. Les diamants existants restent une monnaie distincte et ne sont pas modifiés dans cette intervention.

Préparer un événement métier unique permettant au futur marchand de réagir à la première ouverture du coffre ou à l'obtention de sa monnaie. Ne pas implémenter le vendeur, ses achats ou sa progression maintenant.

## 13. Tombeau collectif - P1

Intégrer un sarcophage ouvrable dans une branche facultative, si le système d'armée et les animations disponibles le permettent.

Les monstres actifs se positionnent autour du couvercle et le déplacent ensemble lorsque leur puissance collective atteint un seuil configurable.

- Le joueur déclenche l'interaction naturellement en s'approchant.
- L'interaction laisse suffisamment d'espace au fossoyeur et à l'armée.
- Les créatures rejoignent leur formation après l'ouverture.
- Une récompense anatomique ou économique apparaît.
- L'ouverture unique persiste dans la sauvegarde.
- Si la puissance est insuffisante, fournir un feedback simple par icône et valeur, sans bloquer la progression principale.
- Si le joueur quitte l'interaction, les monstres peuvent revenir vers lui sans rester bloqués.

Réutiliser le sarcophage existant et séparer son couvercle si nécessaire. Ne pas développer une simulation physique complexe.

## 14. Mausolée et roi des squelettes - P0

### 14.1. Mausolée

Créer le principal repère artistique de la zone : une chapelle funéraire gothique partiellement en ruine, en pierres violettes et grises, avec une grande ouverture magique violette, inspirée de la vignette du cimetière abandonné sur la carte du monde.

Le mausolée est un véritable modèle 3D, mais son intérieur n'est pas nécessaire pour cette phase. Le combat se déroule sur un parvis extérieur lisible et accessible. Préférer une silhouette forte à des détails coûteux.

L'architecture doit être visible depuis au moins une partie du chemin principal, afin de donner un objectif spatial au joueur.

Ne pas placer l'entrée, les fouilles ou le boss derrière la masse du bâtiment depuis la caméra habituelle.

### 14.2. Reveal de découverte

Lors de la première arrivée à un point permettant de bien voir le mausolée :

- Si le joueur n'est ni en combat ni en excavation, effectuer un léger mouvement de caméra vers le monument.
- Valoriser l'ouverture violette, le parvis et la silhouette du roi des squelettes.
- Revenir naturellement vers le joueur.
- Viser une durée totale de 2 à 3 secondes.
- Ne pas changer durablement les réglages de la caméra d'exploration.
- Ne pas rejouer ce reveal à chaque passage.
- En cas de danger, de déplacement volontaire ou d'autre interaction prioritaire, reporter, interrompre ou raccourcir la séquence de manière sûre.

### 14.3. Boss

Réutiliser le roi des squelettes déjà généré. Vérifier son modèle, son rig, ses animations et ses accessoires. Ne pas le régénérer sans nécessité.

Le boss doit être visible avant l'engagement. Il doit donner envie au joueur de revenir avec une armée plus puissante.

Prévoir une attaque de mêlée normale et éventuellement une attaque lourde annoncée clairement. Réutiliser les comportements et VFX existants. Ne pas développer une arène indépendante, un système de phase complexe ou une nouvelle interface de combat.

Le joueur peut battre en retraite. La sortie du parvis vers les zones précédentes reste accessible.

Les récompenses de la première victoire doivent inclure une partie anatomique distinctive correspondant au boss et/ou de l'or, suivant les données disponibles. Prévoir une récompense unique persistante ; ne pas laisser la scène se recharger avec un boss réapparu par erreur.

Le seuil de difficulté, les points de vie et les dégâts sont configurables. Tester plusieurs compositions d'armée, notamment 1, 2, 3 et 5 monstres. Ne pas exiger une composition spécifique si une autre stratégie fonctionne.

## 15. Portail vers le marais putride - P0

A l'extrémité nord du territoire, construire une sortie vers la future zone 3, avec le portail et le cadenas crâne déjà disponibles.

- Avant la victoire contre le roi des squelettes, le portail reste fermé et physiquement infranchissable.
- Montrer une amorce de passerelle suspendue et, si pertinent, une représentation lointaine très légère du marais.
- Le joueur doit comprendre que le boss constitue la condition de déblocage, par une icône de couronne / tête du boss et une indication simple.
- La victoire contre le roi des squelettes enregistre définitivement la condition métier permettant l'ouverture.
- Réutiliser la séquence de cadenas, chaînes et battants du premier portail, lorsque la destination devient jouable.
- Mettre à jour la carte du monde depuis la même donnée de progression.

Important : la zone 3 n'est pas développée dans cette intervention. Distinguer la condition de déblocage satisfaite et la disponibilité réelle du contenu. Ne jamais ouvrir un accès physique vers le vide, une scène absente ou une destination non jouable. En attendant que le marais soit prêt, conserver une fermeture cohérente et une indication de contenu à venir si nécessaire. Tester la séquence complète avec une destination de test uniquement en mode développement.

## 16. Carte du monde et voyage rapide

Réutiliser la carte interactive actuelle, ses illustrations et ses marqueurs.

- La connexion entre la safe zone et le cimetière abandonné doit correspondre à la passerelle réellement traversable.
- Le marqueur du joueur doit changer de territoire au franchissement de la limite définie pour la connexion.
- La progression du territoire doit être calculée à partir des objectifs réellement effectués, sans faux pourcentages ni complétion de debug en production.
- Le coffre unique, le tombeau si implémenté et le boss doivent contribuer selon les règles de complétion existantes.
- Conserver les états de verrouillage et les brouillards sur les futurs territoires.
- Ne pas activer un voyage rapide vers une scène non disponible.

Si le voyage rapide est déjà opérationnel, le faire passer par le même système de streaming et de sauvegarde. Interdire son utilisation pendant un combat actif conformément aux règles précédemment validées. Le retour physique par le pont doit toujours rester possible.

## 17. Direction artistique - P0

La zone 2 doit immédiatement se distinguer de la safe zone tout en appartenant au même univers.

### Palette et ambiance

- Pierre funéraire violette et gris lavande.
- Terre désaturée, brune et légèrement froide.
- Brume et magie violettes localisées.
- Lanternes chaudes jaune-orange pour les points d'orientation.
- Ossements ivoire, lisibles sur le terrain sombre.
- Ambiance mystérieuse plutôt qu'horrifique.

Conserver le style cartoon gothique, les textures peintes, les formes généreuses, le léger grain et la lisibilité mobile. Ne pas dériver vers du photoréalisme, du gore ou un low-poly générique pour les décors 3D.

### Sol

Mélanger des allées de dalles funéraires fissurées et des poches de terre meuble, particulièrement autour des zones d'émergence des squelettes. Utiliser les textures existantes lorsque leur palette et leur densité de détails conviennent. Prévoir des transitions organiques et éviter les contours rectangulaires ou répétitifs.

### Décors

Utiliser les arbres morts, crânes, ossements, tombes, lanternes, sarcophages, statues, rochers, clôtures et murets déjà produits. Regrouper les objets en compositions naturelles. Ajouter les détails secondaires via des sprites et decals au sol sans collider.

Les principaux nouveaux repères sont la passerelle, le mausolée et le parvis du boss. Le roi des squelettes est déjà disponible. Limiter les nouvelles générations aux assets listés dans l'annexe.

## 18. Caméra, interface et game feel

- Conserver la même caméra perspective plongeante et le même comportement de suivi que dans la safe zone.
- Ne pas augmenter arbitrairement la distance de caméra pour montrer toute l'île. Le vide doit être perceptible depuis le cadrage normal, notamment sur les ponts et les chemins de bordure.
- Conserver les commandes tactiles existantes et le combat automatique.
- Afficher la santé des ennemis lorsqu'elle apporte une information utile, surtout pendant un combat.
- Distinguer naturellement alliés et ennemis par des indicateurs discrets, sans multiplier les jauges permanentes.
- Conserver le compteur de monstres actifs et les informations existantes si elles sont lisibles.
- Afficher la puissance collective uniquement lorsqu'elle est utile, notamment pour le tombeau ou un danger important.
- Ne pas imposer de bouton supplémentaire pour les actions ordinaires.
- Conserver les feedbacks sonores et haptiques, les animations d'impact et les révélations anatomiques existantes.

## 19. Performances mobiles et taille du jeu - P0

La cible reste 60 FPS sur des téléphones Android de milieu de gamme, à confirmer sur matériel réel. Prévoir également une configuration graphique réduite si nécessaire.

### Géométrie et textures

- Réutiliser les matériaux et textures des assets Meshy existants.
- Auditer les triangles, matériaux, textures, rig et colliders des nouveaux modèles avant intégration.
- Limiter les textures uniques et utiliser des résolutions adaptées à la taille apparente à l'écran.
- Utiliser les formats de compression adaptés à la cible Android, notamment ASTC lorsque supporté et ETC2 si nécessaire selon la configuration de build.
- Eviter les colliders sur les petites décorations et les MeshColliders complexes lorsque des primitives suffisent.
- Utiliser le batching ou l'instancing lorsque réellement compatible avec les matériaux et le pipeline.
- Ne pas dupliquer physiquement les mêmes textures ou modèles dans plusieurs groupes de chargement.

### Eclairage et fond du vide

- Réutiliser l'approche d'éclairage optimisée existante.
- Matériaux émissifs et faux halos pour les lanternes et la magie.
- Limiter les lumières dynamiques et les ombres coûteuses.
- Limiter les couches de nuages translucides et leur overdraw.
- Ne pas introduire de brouillard volumétrique ni de réflexion temps réel.

### IA et animations

- Activer les ennemis et leurs calculs à une distance pertinente.
- Ne pas exécuter des recherches globales de cibles à chaque frame.
- Echelonner les mises à jour de navigation et de perception.
- Utiliser des pools lorsque cela est pertinent pour les ennemis, projectiles et VFX.
- Conserver une armature et un Animator par créature.
- Limiter les coûts d'animation et de rendu hors caméra, sans casser les états métier.

### Mesures

Mesurer avant/après, dans des conditions comparables : FPS, temps CPU/GPU, mémoire résidente et pic de mémoire pendant une traversée, allocations GC, draw calls, SetPass, overdraw et durée du chargement.

Comparer également la taille du build Android avant/après et identifier les principaux assets responsables de l'augmentation. Le streaming des scènes réduit principalement le coût de résidence mémoire et le nombre d'objets actifs ; il ne réduit pas automatiquement la taille du téléchargement ou de l'installation. Ne pas mettre en place une distribution distante des biomes sans besoin mesuré.

Tester avec une, trois, cinq, dix et vingt créatures lorsque possible. Ces valeurs sont des scénarios techniques et non des limites de gameplay validées.

Ne pas appeler systématiquement un déchargement global des assets inutilisés ni un GC forcé au milieu d'une traversée. Mesurer les coûts et choisir un moment approprié si une telle opération est nécessaire.

## 20. Paramètres à rendre configurables

| Paramètre | Valeur de départ / règle |
|---|---|
| Surface zone 2 | 2 à 3 fois la surface jouable de la safe zone |
| Durée du pont | Environ 3 à 5 secondes de marche |
| Distance de préchargement | Suffisante pour terminer avant l'arrivée, à mesurer |
| Distance de déchargement | Supérieure à la distance de chargement, avec hystérésis |
| Nombre de zones détaillées résidentes | Courante + voisines nécessaires, selon mémoire |
| Densité des rencontres | Modérée, avec espaces de respiration |
| Première rencontre | Un squelette simple |
| Armée visée après les premiers combats | 2 à 3 monstres, sans contrainte stricte |
| Rareté et loot | Tables propres au secteur et aux ennemis |
| Récompense du coffre | Or, montant à équilibrer ultérieurement |
| Reveal mausolée | Une fois, environ 2 à 3 secondes |
| Déblocage zone 3 | Roi des squelettes vaincu et destination disponible |

Ne pas traiter les valeurs indicatives comme un équilibrage commercial définitif. Les ajuster selon les mesures de gameplay et les ressources existantes.

## 21. Ordre impératif de réalisation

### Phase A - Fondations et blockout

1. Auditer l'architecture et les assets existants.
2. Mesurer la safe zone et définir le plan de la zone 2.
3. Séparer proprement la zone 2 en scène additive et préserver les services persistants.
4. Mettre en place le chargement des territoires et les connexions.
5. Construire le contour des plateaux, le vide et la passerelle provisoire.
6. Tester la traversée aller-retour, la navigation de l'armée et la sauvegarde.
7. Construire tous les espaces du plan avec des placeholders si nécessaire.

Ne pas investir dans le polish d'une topologie qui n'a pas été validée en jeu.

### Phase B - Boucle de gameplay

1. Premier squelette sous l'arbre.
2. Rencontres et variantes d'apparition.
3. Fouilles et tables de récompenses du territoire.
4. Coffre gardé et monnaie d'or.
5. Boss et condition de sortie.
6. Mise à jour de la carte du monde.
7. Intégration des deux nouvelles variantes anatomiques lorsque leurs modèles sont disponibles.
8. Tombeau collectif P1, si les fondations sont stables.

### Phase C - Art et intégration des assets

1. Passerelle définitive et rebords rocheux.
2. Fond du vide et parallaxe.
3. Sols et transitions.
4. Compositions environnementales à partir des assets existants.
5. Mausolée, parvis et reveal caméra.
6. Signalétique, éclairage, effets et son.

### Phase D - Validation

1. Tests d'exploration, combat, retraite, sauvegarde et streaming.
2. Tests des nouveaux membres anatomiques et hybridations.
3. Profilage des performances et taille du build.
4. Corrections des problèmes constatés.
5. Enregistrement de la nouvelle vidéo de gameplay.

Si un asset manque, utiliser un placeholder clairement identifié pour poursuivre les travaux techniques. Ne pas considérer le rendu artistique final comme validé tant que le placeholder n'a pas été remplacé.

## 22. Critères d'acceptation et tests de non-régression

- Le passage entre les deux zones ressemble à une véritable traversée au-dessus du vide.
- La passerelle est cohérente avec la carte du monde et visible dans le cadrage habituel.
- Le vide est thématique, lisible, sans raccord manifeste ni risque de chute punitive.
- Le chargement n'introduit ni disparition de terrain, ni téléportation visible, ni duplication des services.
- Le joueur peut faire demi-tour sur le pont, même pendant le préchargement.
- L'armée traverse la passerelle et retrouve sa formation.
- La safe zone reste fonctionnelle après plusieurs allers-retours.
- La zone 2 est distincte artistiquement et possède un chemin principal, des branches et des repères.
- Le premier squelette sous l'arbre s'anime de façon convaincante et introduit le combat automatique.
- Les apparitions des ennemis sont variées et annoncées.
- Les ennemis ne bloquent pas le retour à la safe zone.
- Le joueur sans armée peut battre en retraite et reprendre sa progression.
- Les fouilles sont accessibles et les découvertes de meilleure qualité moyenne que dans la safe zone.
- Les pièces d'or du coffre sont créditées une seule fois.
- Les nouveaux membres équipés sont utilisables au laboratoire et leurs propriétés sont effectives en combat.
- Le mausolée est identifiable, sa découverte est mise en scène une seule fois et le boss est visible.
- La victoire contre le roi des squelettes est sauvegardée et synchronisée avec la carte.
- La sortie vers le marais ne permet pas de pénétrer dans un contenu absent.
- Les états du coffre, du tombeau, du boss, des portails et de l'armée survivent à la fermeture du jeu.
- Les performances et la taille du build ont été mesurées ou les limites des tests sont explicitement documentées.

Tester notamment : sauvegarde vierge, sauvegarde existante, aller-retour répété, fermeture du jeu pendant une traversée, sac plein après un combat, armée entièrement vaincue, interruption du reveal, victoire contre le boss, rechargement du territoire et voyage rapide si déjà disponible.

## 23. Livrables attendus

- Un document de synthèse avec les changements réalisés, les décisions techniques et les limitations.
- Le plan réel du level design et les dimensions retenues.
- La structure des scènes et les règles de chargement/déchargement.
- La liste des assets 2D et 3D réellement utilisés, manquants ou remplacés par des placeholders.
- Les paramètres d'équilibrage et les résultats des tests.
- Les mesures de performances et de taille de build avant/après.
- Les problèmes restant à traiter.

Utiliser le Gameplay Recorder existant avec son et interactions tactiles. Enregistrer un parcours représentatif montrant : sortie de la safe zone, passerelle et vide, animation du premier squelette, combat, fouilles, coffre, retour au laboratoire, nouvelle créature équipée, exploration avec plusieurs monstres, découverte du mausolée, boss et sortie verrouillée. Si nécessaire, fournir plusieurs séquences plutôt qu'une seule vidéo accélérée.

Ne pas présenter une mesure faite uniquement dans Unity Editor comme une validation des performances sur téléphone.

## ANNEXE A - Nouveaux assets 3D à préparer avec Meshy

Le budget cible est de dix nouveaux éléments maximum, monstres compris. Les modèles déjà disponibles ne doivent pas être régénérés. Vérifier les ressources avant chaque génération. Les modules de pont et les personnages sont comptés individuellement dans le budget ci-dessous.

| N° | Asset | Priorité | Spécification |
|---|---|---|---|
| 1 | Module droit de passerelle suspendue | P0 | Bois vieilli, cordes/chaînes latérales, extrémités raccordables, surface plane praticable |
| 2 | Ancrage de passerelle | P0 | Poteaux et socle gothique en pierre, utilisable aux deux extrémités |
| 3 | Mausolée gothique en ruine | P0 | Silhouette de la carte, ouverture magique à gérer dans Unity, pas d'intérieur complexe |
| 4 | Squelette guerrier | P0 | T-pose, épée, bouclier, plastron de métal récupéré, casque simple |
| 5 | Squelette brigand / tireur | P1 | T-pose, pistolet fantasy, dague ou bras protégé, torse léger |
| 6 | Module de falaise rocheuse | P0 | Rebords stylisés, raccordable, réutilisable dans les autres territoires ; géométrie Unity possible à la place |
| 7 | Clôture gothique brisée | P1 | Réutilisable, alternative à la clôture existante |
| 8 | Enseigne de territoire | P1 | Panneau sans texte, surface adaptée à une icône et au numéro dynamique |
| 9 | Coffre gothique ouvrable | P0 conditionnel | Seulement si absent ; base et couvercle séparables, pivot de charnière |
| 10 | Sarcophage ouvrable | P1 conditionnel | Seulement si l'existant n'est pas exploitable ; base et couvercle séparables |

Si le coffre ou le sarcophage existe et peut être adapté, supprimer sa génération de la liste. Si un asset ouvrable doit finalement être créé en deux modèles indépendants, comptabiliser les deux modèles dans le plafond de dix et supprimer des éléments facultatifs en conséquence.

Pas de nouvelle génération du roi des squelettes, du portail, du cadenas, des arbres morts, des lanternes, des tombes, des rochers décoratifs ou des ossements si les assets existants conviennent. Le ver souterrain peut être intégré s'il est déjà prêt, mais n'est pas nécessaire pour valider cette zone.

### Contraintes pour les références Meshy

- PNG sur fond réellement transparent, objet entièrement visible, marges suffisantes.
- DA cartoon gothique existante, matériaux peints, formes lisibles en vue plongeante.
- Pour les personnages : trois images indépendantes front, side et back, T-pose strictement cohérente, mêmes proportions, équipements fixés aux mêmes parties, sans ombre au sol.
- Pour les modules : vues utiles et cohérentes, surfaces de raccord explicites, échelle et dimensions définies lors de l'intégration Unity.
- Les armes, accessoires rigides, couvercles et éléments animés doivent rester séparables. Si la génération les fusionne de manière inexploitable, les retravailler dans Blender ou demander des références distinctes plutôt que dégrader le rig.
- Aucun effet électrique, magique, particule, halo ou texte incrusté nécessitant une animation ultérieure.

## ANNEXE B - Assets 2D à préparer

| Asset | Format cible indicatif | Priorité |
|---|---|---|
| Fond lointain du vide nocturne violet | 2048 x 2048, répétable ou étendu | P0 |
| Couche de nuages intermédiaire | 1024 x 1024, PNG alpha, répétable | P0 |
| Nappes de brume de premier plan | 1024 x 512, PNG alpha | P1 |
| Dalles funéraires violettes fissurées | 1024 x 1024, texture répétable | P0 si l'existant est insuffisant |
| Terre meuble froide du cimetière | 1024 x 1024, texture répétable | P0 si l'existant est insuffisant |
| Transition organique dalle/terre | 512 x 512, masque ou decals alpha | P1 |
| Variations de fissures et ossements au sol | Planche 512 x 512, PNG alpha | P1 si manquant |
| Emblème du roi des squelettes | 256 x 256, PNG alpha | Réutiliser portrait ou icône existante |
| Ombres de contact et particules de terre | Assets existants | Réutiliser |

Les résolutions de production ne sont pas des obligations d'import. Adapter la compression et la taille dans Unity selon la distance de caméra, la mémoire et le profilage. Conserver les fichiers sources.

## ANNEXE C - Hors périmètre de cette intervention

- Marchand et économie complète des améliorations.
- Développement intégral du marais et des autres territoires.
- Refonte générale du laboratoire et de son UI.
- Nouvelles familles anatomiques complètes au-delà des deux variantes de squelette.
- Nouvelle architecture réseau ou services distants sans besoin démontré.
- Refonte complète de la monétisation.

L'objectif est de livrer une deuxième zone réellement intéressante à parcourir et une architecture extensible, tout en réutilisant au maximum le travail déjà réalisé. Le joueur doit comprendre qu'il explore un monde continu, avoir envie de renforcer son armée et pouvoir se projeter vers le marais après le premier boss.
