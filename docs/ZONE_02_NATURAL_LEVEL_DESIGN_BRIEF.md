# Monster Digger - Zone 2 : Natural Level Design & Environmental Composition

## 1. Mission

Interviens directement dans le projet Unity Monster Digger pour améliorer la composition environnementale du cimetière abandonné (zone 2, territoire du roi des squelettes).

La zone est fonctionnelle mais son apparence générale reste artificielle. En vue de dessus, on distingue un terrain presque circulaire, des chemins de largeur régulière formant des boucles géométriques, de grandes surfaces uniformes et des objets décoratifs isolés. Le passage entre la surface jouable et le vide est trop brutal. Le contour du terrain est perceptible comme un simple polygone.

L'objectif est de transformer cette zone en un véritable cimetière gothique abandonné, conçu comme un niveau artisanal de jeu mobile, tout en préservant les fonctionnalités actuelles.

Ne te contente pas de proposer un plan ou de rédiger un rapport : réalise les modifications dans Unity, contrôle leur résultat et corrige les problèmes constatés.

## 2. Périmètre et contraintes non négociables

- Conserver la caméra de gameplay actuelle, sa perspective, son zoom et ses contrôles.
- Conserver la direction artistique de Monster Digger : cartoon gothique, textures peintes à la main, formes stylisées, contraste maîtrisé, détails lisibles sur téléphone.
- Conserver les dimensions générales et la surface jouable cible de la zone 2 (environ 2 à 3 fois celle de la safe zone), sans agrandir le niveau pour masquer les défauts de composition.
- Conserver les deux connexions : pont d'entrée depuis la safe zone et sortie du mausolée vers la future zone 3.
- Préserver le nouveau mausolée royal, ses entrées, ses portails, son verrou crâne, ses chaînes et leur séquence d'ouverture.
- Conserver les règles de combat, les caractéristiques des ennemis, les récompenses, les coûts, les monnaies, les règles de fouille et les capacités des monstres. Ne pas rééquilibrer le gameplay dans cette tâche.
- Conserver le marchand, le laboratoire, le tutoriel, la carte du monde et les autres systèmes existants.
- Ne pas modifier le streaming des scènes sauf correction strictement nécessaire à la cohérence du terrain et de la navigation.
- Ne pas introduire de nouvelle dépendance, de nouveau pipeline de rendu ou de nouveau système procédural complexe.
- Ne pas générer de nouveaux assets avec Meshy tant que les ressources existantes permettent de réaliser le résultat. Cette itération concerne principalement leur assemblage.
- Ne pas modifier globalement les prefabs ou matériaux partagés si cela risque d'altérer la safe zone ou d'autres territoires. Créer des variantes locales lorsque nécessaire.

## 3. Audit préalable obligatoire

Avant toute modification :

1. Lire les instructions du dépôt (AGENTS.md et documentation pertinente).
2. Identifier les scènes, prefabs, scripts Editor, générateurs de terrain, données de zone et outils de placement réellement utilisés.
3. Déterminer comment sont actuellement construits le contour du terrain, les chemins, les collisions, les zones de fouille, la navigation et les points d'intérêt.
4. Inventorier les modèles 3D, textures, sprites, decals et VFX existants dans le projet, dans art-source et dans temp-dev si nécessaire. Les noms exacts des fichiers et composants doivent être découverts dans le dépôt, pas inventés.
5. Vérifier les dépendances des points de gameplay : apparition des ennemis, sarcophages, coffre gardé, boss, déclencheurs, portails, ponts, téléportation, tutoriel et sauvegarde.
6. Capturer l'état initial : une vue globale plongeante et plusieurs vues à la caméra normale du joueur (entrée, centre, bordure, mausolée).
7. Établir un état initial de référence des performances et de la surface navigable, si les outils locaux le permettent.

Si la scène est générée par un outil Editor, modifier la source de génération et les données de placement plutôt que d'appliquer uniquement des retouches manuelles qui disparaîtront à la prochaine reconstruction. Préserver les modifications manuelles légitimes et les identifiants persistants. Ne pas écraser le travail existant.

## 4. Nouvelle logique de level design (P0)

### 4.1. Construire les lieux avant les chemins

Ne plus partir d'un cercle de chemins, d'un anneau périphérique ou d'une grille. Le cimetière doit être structuré autour de lieux qui ont une fonction et une identité.

Positionner d'abord les points d'intérêt, leurs emprises, leurs entrées, les espaces de combat, les surfaces de fouille et leurs connexions. Tracer ensuite les circulations utiles entre ces lieux. Les chemins doivent donner l'impression d'avoir été empruntés pendant des années, puis partiellement abandonnés.

Conserver un parcours principal immédiatement compréhensible depuis le pont jusqu'au mausolée. Les branches secondaires doivent avoir une raison d'exister : accéder à un coffre, à des tombes, à un sarcophage, à une zone de fouille ou à un raccourci utile. Ne pas conserver une boucle uniquement parce qu'elle remplit de la surface.

Le joueur doit pouvoir explorer librement et revenir à la safe zone quand il le souhaite. Les chemins ne sont pas des rails : il doit pouvoir marcher sur la terre, dans les allées entre les tombes et dans les espaces ouverts prévus pour le gameplay.

### 4.2. Composition indicative des secteurs

Utiliser les sept secteurs ci-dessous comme intentions de composition. Leur emplacement exact doit être adapté à la géométrie actuelle et aux points de gameplay existants. Ne pas créer sept nouvelles mécaniques ni sept zones de chargement.

| Secteur | Composition visuelle | Fonction existante à préserver |
|---|---|---|
| Entrée du territoire | Pont, ancrages rocheux, arbre mort, tombes inclinées, ossements | Découverte du premier ennemi |
| Cimetière inférieur | Petites rangées irrégulières de tombes, terre meuble, allées interrompues | Fouilles et squelettes communs |
| Place funéraire | Statue monumentale, dalles plus larges, braseros, petits murets | Combats et repère central |
| Cimetière des guerriers | Tombes plus imposantes, armes ou ossements décoratifs disponibles, ruines | Rencontres avec les squelettes équipés |
| Crypte / secteur funéraire | Sarcophages, bougies, fragments de murs | Interactions de puissance collective existantes |
| Trésorerie | Enclos partiellement effondré, entrée identifiable, coffre visible | Coffre protégé et récompense en or |
| Mausolée royal | Allée solennelle, éléments symétriques près de l'entrée, espace dégagé | Roi squelette et accès à la zone 3 |

Le mausolée reste l'objectif visuel majeur. La statue constitue un repère intermédiaire. Les autres secteurs doivent être reconnaissables depuis la caméra de gameplay par leur silhouette, leur sol ou leur composition, sans nécessiter un panneau ou une nouvelle UI.

### 4.3. Densité et respiration

Alterner des compositions denses avec des espaces de respiration. Un espace ouvert n'est pas nécessairement vide : il peut servir de zone de combat, de fouille ou de transition. Ne pas saturer chaque mètre carré de décor.

Placer un repère, une variation de terrain ou un point de curiosité au cours des déplacements ordinaires. Éviter les longs trajets sans changement visuel ou intention de gameplay. Préserver la visibilité du joueur, de ses monstres, des ennemis et des récompenses.

## 5. Refonte des chemins (P0)

### 5.1. Allée principale

- Relier clairement le pont d'entrée, les secteurs intermédiaires et le mausolée royal.
- Conserver une largeur suffisante pour le déplacement du joueur et de plusieurs créatures côte à côte.
- Éviter une ligne droite parfaite sur toute la carte. Introduire de légères inflexions motivées par un lieu, un arbre, une ruine ou la forme du terrain.
- Créer des élargissements près des places et des entrées importantes.
- L'approche finale du mausolée peut être plus rectiligne et solennelle pour contraster avec le reste du cimetière.
- Garantir une jonction naturelle avec le tablier du pont et avec l'entrée du mausolée, sans marche artificielle ni espace vide.

### 5.2. Chemins secondaires

- Plus étroits, irréguliers et moins entretenus que l'allée principale, mais jamais au détriment de la navigation nécessaire.
- Tracés motivés par la destination et les obstacles naturels, avec des courbes et des intersections organiques.
- Certaines branches peuvent être constituées de dalles discontinues, de terre tassée ou de pierres à moitié enfouies.
- Les embranchements doivent se fondre dans les surfaces voisines plutôt que former des angles en T mécaniques et des anneaux réguliers.
- Supprimer les portions redondantes et les boucles décoratives inutiles. Conserver un raccourci ou une boucle lorsqu'ils servent réellement le retour au laboratoire ou l'exploration.

### 5.3. Traitement visuel

- Éviter les bandes de texture de largeur constante, aux bords parfaitement parallèles.
- Varier progressivement la largeur, l'espacement des pierres et la présence de terre ou de végétation morte.
- Utiliser des masques organiques, le mélange de textures ou les mécanismes de decals déjà disponibles dans le projet.
- Ajouter localement des dalles cassées, des fissures, des petits fragments de pierre et de la mousse.
- Éviter le z-fighting, les superpositions visibles et les raccords abrupts entre matériaux.
- Préférer une solution simple et économique sur mobile. Ne pas créer un GameObject et un collider pour chaque dalle si une texture ou un decal suffit.

Critère : les chemins ne doivent plus ressembler à un dessin géométrique plaqué sur un disque, même en vue globale.

## 6. Refonte du contour et des bordures (P0)

### 6.1. Contour organique

Le terrain doit conserver sa nature de territoire bordé par le vide. Ne pas ajouter un grand plan rectangulaire sous la zone pour cacher les limites.

Remplacer l'aspect de polygone circulaire uniforme par un contour légèrement irrégulier : avancées rocheuses, petits renfoncements, variations locales de largeur et changements de direction naturels. Éviter un bruit aléatoire excessif sur la silhouette. Conserver une géométrie simple et compatible avec la surface réellement jouable.

Les modules de bordure existants doivent être placés suivant la tangente locale du contour, avec une orientation correcte, un sommet raccordé au terrain et des jonctions sans trous apparents. Utiliser des variantes et des chevauchements maîtrisés plutôt qu'une succession de copies manifestement identiques.

### 6.2. Construire une transition en quatre couches

1. **Bordure intérieure :** terre irrégulière, herbes mortes, mousse, petits cailloux, fragments de dalles, racines et ossements. Cette couche amorce visuellement la transition avant la limite physique.
2. **Barrière naturelle et construite :** rochers volumineux, pierres dressées, portions de clôtures gothiques brisées, murets effondrés et racines épaisses. Composer des groupes cohérents plutôt qu'un mur continu. Les obstacles visibles doivent expliquer où le déplacement s'arrête.
3. **Falaise extérieure :** modules rocheux descendant sous le niveau du sol, raccordés à la surface, avec des masses de pierre de tailles et de formes variées. Les parois ne doivent ni flotter ni masquer les zones de jeu. Aucun bord nu ressemblant à la tranche d'un plan Unity ne doit rester visible depuis les angles accessibles au joueur.
4. **Vide :** conserver le fond abyssal violet et les couches de nuages/brume déjà mises en place. Vérifier leur profondeur et leur parallaxe. Pas d'horizon, de lune ou de paysage frontal incohérent avec la caméra plongeante. Ne pas rendre le fond plus lumineux que les objets interactifs.

### 6.3. Variations le long du périmètre

Alterner notamment :

- Bord rocheux avec quelques herbes sèches.
- Portion de clôture brisée adossée à des rochers.
- Racines d'arbre mort accrochant la roche.
- Petit muret funéraire effondré et fragments de pierre.
- Rebord dégagé mais clairement marqué par un relief rocheux infranchissable.

Ne pas construire une enceinte identique tout autour du territoire. Ne pas remplacer un contour polygonal par une couronne régulière de gros rochers. Ne pas placer les éléments de façon à donner l'impression que le joueur peut marcher au-delà du bord.

### 6.4. Collisions, sécurité et cohérence

- Faire correspondre la limite de la surface jouable, les obstacles visibles, les colliders et le système de navigation réellement utilisé.
- Prévoir une sécurité continue et discrète contre les chutes, y compris entre deux éléments de décor ou à l'extrémité d'une clôture brisée. Le joueur ne doit jamais pouvoir marcher dans le vide.
- Éviter les murs invisibles éloignés de tout obstacle perceptible et les collisions bloquantes dans des espaces visuellement accessibles.
- Ne pas sacrifier la largeur des passages existants pour poser les bordures. Mesurer l'emprise du joueur et des monstres.
- Empêcher la génération de points de fouille, de loot et d'ennemis sur les surfaces hors navigation ou sous le terrain.
- Conserver des jonctions pont/terrain propres aux deux extrémités, avec des ancrages rocheux et des sols au même niveau de circulation.
- Conserver la barrière temporaire ou la logique de destination indisponible de la future zone 3 si sa scène n'est pas encore jouable.

## 7. Compositions environnementales (P0)

Réutiliser les ressources existantes pour composer de petits ensembles visuels qui racontent quelque chose. Ne pas simplement augmenter une densité aléatoire de props.

Exemples de compositions à adapter aux assets disponibles :

| Ensemble | Éléments |
|---|---|
| Arbre funéraire | Grand arbre mort, 2 à 4 tombes, racines, feuilles mortes, quelques os |
| Tombes abandonnées | Tombes de tailles variées, terre nue, fragments de pierre, bougie |
| Clôture effondrée | Piliers, sections brisées, rochers, mousse, quelques débris |
| Place de la statue | Statue monumentale, dalles, braseros, espace libre autour du socle |
| Enclos du coffre | Ruines, accès lisible, coffre, espace suffisant pour ses gardiens |
| Bord de falaise | Rochers imbriqués, muret partiel, végétation morte, paroi extérieure |
| Accès royal | Allée plus large, lanternes ou braseros, entrée du mausolée dégagée |

Utiliser des rotations, des tailles raisonnablement différentes et des compositions asymétriques. Ne pas changer l'échelle des objets interactifs au hasard. Ancrer les objets au sol sans flottement ni pénétration excessive. Ajouter des ombres de contact légères lorsque le pipeline le permet.

Éviter les éléments hauts au premier plan qui masquent durablement le joueur ou les combats. Réutiliser le système d'occlusion existant s'il y en a un. Tester particulièrement l'arbre monumental, la statue et les murs du mausolée.

## 8. Traitement du sol et direction artistique (P1)

Les références de DA sont les textures et modèles déjà utilisés dans le jeu, pas des textures photoréalistes ou une illustration dark fantasy plus détaillée.

Rechercher notamment les équivalents de `dark-dirt.webp`, `dirt.webp`, `dirt-and-grass.webp`, `grass.webp`, `stone-and-grass.webp`, `decoration-sheet.webp` et `ground-composition-reference.webp` dans les ressources du projet. Si ces noms ne correspondent pas aux fichiers importés, retrouver les textures réellement utilisées.

Conserver les aplats de peinture, les formes larges, les contours doux, la granularité maîtrisée et les proportions existantes. Utiliser une palette froide et mystérieuse, mais éviter de teinter toutes les surfaces en violet.

Palette indicative (à ajuster sous l'éclairage Unity existant) :

| Usage | Couleur indicative |
|---|---|
| Terre froide | #51434C |
| Pierre funéraire | #797087 |
| Végétation morte et mousse | #777B51 |
| Ossements | #C6B89C |
| Lanternes | #E3A354 |
| Magie et VFX du boss | #9D52DC |
| Vide abyssal | #19132F |

Utiliser plusieurs matériaux ou masques de sol : terre froide dominante, pavés funéraires, zones de mousse et de végétation morte, zones rocheuses et ruines. Une répartition de départ indicative est 45 % terre, 25 % dalles, 15 % végétation et 15 % compositions rocheuses. Il ne s'agit pas de quotas à imposer ni de surfaces nécessairement exclusives : ajuster selon la lisibilité et la topologie.

Enrichir localement le sol avec les sprites existants : crânes, os, fissures, racines, cailloux, feuilles mortes, herbe sèche. Ne pas confondre ces décorations avec des objets récupérables : les récompenses doivent conserver leur signal visuel distinct.

Ne pas assombrir la zone à un niveau qui empêche de distinguer les personnages, les ennemis, les points de fouille et les chemins sur un écran de téléphone.

## 9. Intégration du mausolée et des ponts (P0)

Conserver le mausolée royal récemment intégré, sans le remplacer par un nouveau modèle. Il constitue l'aboutissement du chemin principal.

- Créer une approche naturelle et lisible vers son entrée.
- Conserver l'intérieur dégagé pour le combat, sans rajouter d'arches, de tombes ou de socles au centre de l'arène.
- Préserver les positions et le fonctionnement du boss, des portails et du verrou crâne.
- Si un déplacement local est indispensable pour le raccordement des chemins, déplacer aussi les colliders, triggers, points de spawn et références associés, sans modifier les règles du boss.
- Préserver le pont de sortie vers la zone 3, son ancrage et le vide visible autour.
- Vérifier le retour libre vers la safe zone par le pont d'entrée.

## 10. Préservation du gameplay et des données (P0)

La réorganisation peut déplacer localement des objets ou rencontres pour les intégrer aux nouveaux lieux, mais elle ne doit pas introduire une nouvelle progression ou supprimer des interactions existantes.

- Préserver le nombre et les types de rencontres existants, leurs statistiques et leurs conditions d'activation, sauf correction de placement nécessaire.
- Conserver les distances de sécurité, zones de leash et dégagements permettant la retraite.
- Préserver les surfaces et conditions de fouille ainsi que les tables de loot.
- Préserver les conditions d'ouverture des sarcophages, du coffre et du portail royal.
- Conserver les identifiants stables des points d'intérêt et des objets sauvegardés ; ne pas réinitialiser une récompense déjà récupérée ou un boss déjà vaincu.
- Recalculer les données de navigation concernées après modification de la géométrie.
- Vérifier les éventuels repères de la carte du monde et leurs positions ; ne modifier que les données devenues incohérentes.
- Vérifier la compatibilité des anciennes sauvegardes. Si une ancienne position devient inaccessible à cause de la nouvelle bordure, utiliser un point navigable proche ou le mécanisme de récupération existant, sans perte d'inventaire ni de progression.

## 11. Performances mobiles (P0)

Le résultat doit être compatible avec l'objectif de 60 FPS sur mobile milieu de gamme, à confirmer sur appareil réel. Ne pas sacrifier la lisibilité ou le budget de rendu pour obtenir une jolie vue globale dans l'éditeur.

- Réutiliser meshes, textures et matériaux partagés. Préférer des variantes de prefab légères et des atlases existants.
- Utiliser le batching et/ou l'instanciation compatibles avec le pipeline réel du projet. Éviter les instances de matériaux créées inutilement.
- Privilégier des colliders simples pour les éléments statiques et aucun collider pour les petits decals purement décoratifs.
- Utiliser les techniques existantes de culling, LOD, désactivation par zone ou pooling si elles sont pertinentes. Ne pas multiplier les scripts Update sur les props.
- Limiter les lumières temps réel et les ombres coûteuses ; utiliser les VFX existants, contrôler l'overdraw de la brume.
- Ne pas dupliquer les assets dans le build ou garder des copies de textures haute résolution inutilisées.
- Vérifier la consommation mémoire lors de traversées répétées entre scènes.
- Comparer avant/après les draw calls, triangles, temps CPU/GPU, mémoire et taille du build lorsque les outils le permettent, dans des conditions comparables. Signaler les mesures non réalisables au lieu d'inventer des résultats.

## 12. Ordre de réalisation

1. Audit et captures de référence.
2. Blockout des lieux et de leurs dégagements, puis nouveau tracé des chemins.
3. Reconstruction du contour, des falaises et des barrières naturelles.
4. Validation de la surface jouable, des ponts, des collisions et de la navigation, avant décoration détaillée.
5. Composition des secteurs avec les assets existants.
6. Travail des textures, des transitions, des decals et de l'éclairage local.
7. Vérification des interactions, de l'occlusion et du streaming.
8. Tests de non-régression, comparaison visuelle et contrôle des performances.
9. Corrections finales puis rapport de livraison.

Ne pas valider le blockout uniquement depuis une vue orthographique de l'éditeur. Contrôler régulièrement le résultat depuis la caméra portrait réelle.

## 13. Critères d'acceptation et tests

| ID | Test | Résultat attendu |
|---|---|---|
| T01 | Vue globale du territoire | Les chemins ne forment plus un anneau régulier ou un réseau géométrique artificiel ; les lieux structurent le niveau. |
| T02 | Vue globale du contour | Silhouette organique, sans tranche de plan nue dominante ni répétition évidente de modules. |
| T03 | Traversée depuis la safe zone | Raccord continu au pont, aucun trou, flottement, collision parasite ou changement brutal de niveau. |
| T04 | Entrée de la zone 2 | Premier repère et direction principale lisibles à la caméra réelle. |
| T05 | Exploration libre | Toutes les surfaces visuellement accessibles sont praticables selon les règles existantes. |
| T06 | Tour complet des bordures | Le joueur ne peut ni tomber, ni marcher sur le vide, ni se bloquer entre des rochers. Les limites sont compréhensibles. |
| T07 | Navigation d'une armée | Traverser tous les passages avec 1, 3 et jusqu'au maximum d'alliés permis par le jeu, sans blocage ou perte de suivi. |
| T08 | Demi-tour en combat | Retraite possible par les chemins existants, comportement des alliés et ennemis préservé. |
| T09 | Détection et fouille | Aucun point généré hors terrain, sous un obstacle incompatible ou dans le vide. |
| T10 | Récompenses | Loot et objets interactifs visibles et accessibles ; aucun changement non demandé des valeurs ou règles. |
| T11 | Points d'intérêt | Sarcophages, coffre et rencontres restent fonctionnels et reconnaissables. |
| T12 | Mausolée | Accès dégagé, espace de combat suffisant, boss et sortie fonctionnels. |
| T13 | Portail royal | Fermé avant la victoire, ouverture correcte après victoire, état préservé après rechargement. |
| T14 | Sortie vers zone 3 | Aucun accès au vide ou à une scène non prête ; connexion existante préservée. |
| T15 | Retour à la safe zone | Laboratoire, marchand et premier portail fonctionnent sans régression. |
| T16 | Ancienne sauvegarde | Inventaire, armée, or, découvertes, coffre et boss conservent leurs états. |
| T17 | Régénération du niveau | Si un générateur existe, la reconstruction ne supprime pas les corrections et ne duplique pas les objets. |
| T18 | Caméra portrait | Personnage, armée et interactions lisibles près des arbres, statues, ruines, bordures et mausolée. |
| T19 | Streaming répété | Traversées aller-retour sans perte d'état, doublon de scènes ou fuite mémoire manifeste. |
| T20 | Qualité visuelle | Pas d'objet flottant, z-fighting, raccord de texture brutal, répétition mécanique ou prop mal orienté. |
| T21 | Performances | Mesures comparatives documentées ; toute régression notable est corrigée ou explicitement justifiée. |
| T22 | Compilation | Aucun nouvel échec de compilation ou erreur runtime imputable à cette intervention. |

Les tests manuels qui nécessitent un appareil réel ou un outil indisponible doivent être explicitement indiqués comme non exécutés. Ne pas déclarer un test réussi sans l'avoir réalisé.

## 14. Livrables attendus

- Scènes, données et éventuels scripts de génération modifiés et fonctionnels.
- Prefabs ou variantes locales nécessaires, organisés selon les conventions existantes.
- Captures avant/après prises depuis des angles comparables : vue globale, pont d'entrée, place centrale, secteur dense, bordure rocheuse, approche du mausolée et vue de gameplay au bord du vide.
- Liste des fichiers modifiés et des ressources réutilisées.
- Rapport concis des tests exécutés, résultats, éventuels problèmes restants et mesures de performances disponibles.
- Si un asset réellement indispensable manque, expliquer son rôle exact et la raison pour laquelle aucun asset existant ne convient. Ne pas bloquer toute l'itération pour un élément décoratif secondaire.

## 15. Résultat visé

Le joueur doit avoir l'impression de parcourir un cimetière ancien et abandonné, avec des lieux reconnaissables, des allées qui ont une histoire et des limites naturelles qui rendent crédible la présence du vide.

La vue globale doit montrer une composition cohérente, mais la qualité doit avant tout être perceptible pendant le gameplay normal : déplacement naturel, curiosité, lisibilité du danger, circulation fluide de l'armée et approche claire du mausolée.

Cette itération ne doit pas chercher à ajouter du contenu fonctionnel. Elle doit rendre le contenu existant beaucoup plus crédible, agréable à parcourir et visuellement abouti.
