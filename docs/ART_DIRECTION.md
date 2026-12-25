# Direction artistique de Monster Digger

La [planche maîtresse](../art-source/style/da-guideline.png) est la référence
visuelle validée. Elle fixe le langage du personnage, des accessoires et du
monde. Les fichiers de [production source](../art-source/) sont conservés hors
d’Unity. Les versions importées seront préparées pendant la production des
assets correspondants.

## Style, couleurs et lisibilité

- Cartoon gothique fantastique de jour, silhouettes courtes et exagérées, formes simples,
  contours sombres prononcés, textures peintes et grain discret.
- Les tracés noirs de silhouette et de séparation des volumes sont rendus
  à partir du maillage. La texture de couleur ne contient aucun trait de
  contour. Transmettre cette contrainte dans chaque requête Meshy et
  contrôler le modèle avec le rendu de contours activé puis désactivé.
  Le fossoyeur et les décors gardent QuickOutline à `1.5`. Les créatures
  assemblées emploient un contour de `1.8` sur leur silhouette et leur équipement.
  Le trait noir des compagnons et le rouge des adversaires entourent des
  couleurs plus vives dans les tons moyens. Garder les os ivoire et des accents
  francs sur les peaux, les fourrures et les vêtements.
- Le [jour voilé](LIGHTING.md) associe un soleil doux et chaud à un ciel frais.
  Les lointains et les ombres gardent des reflets bleus et violets. Les
  lanternes, bougies et reflets orange localisent les zones habitées et les
  points d’intérêt. L’électricité est violette. Le vert acide signalise
  l’énergie surnaturelle, dont l’impulsion du détecteur et le liquide lumineux.
- L’or chaud distingue les pièces à tête de mort et certains éléments
  d’interaction. En portrait sur mobile, maintenir le contraste des silhouettes
  et des commandes, particulièrement dans les zones sombres.
- Nuancier indicatif échantillonné sur la planche : prune `#3F1E50`, mauve
  `#792F65`, peau `#EDBC92`, cuir `#934E38`, rouge `#DD503A`,
  or `#F4A21A`, vert acide `#82DA06`. Les planches nocturnes restent des
  références de formes et de matières. En jeu, conserver les détails dans les
  ombres, les contours noirs des compagnons et le signal rouge des ennemis.

## Fossoyeur

La silhouette fait environ deux têtes et demie. Elle se lit de loin par le haut
chapeau rapiécé, les lunettes en laiton aux verres verts, les oreilles pointues,
les grosses bottes et la redingote violette bordée d’or. Le foulard rouge, la
cicatrice cousue, les crocs et la boucle crâne complètent le personnage. Le sac
de cuir et sa fiole verte assurent la lecture de dos.

- Les poses [face](../art-source/characters/gravedigger/turnaround/t-pose-front.png),
  [profil](../art-source/characters/gravedigger/turnaround/t-pose-side.png) et
  [dos](../art-source/characters/gravedigger/turnaround/t-pose-back.png)
  servent à préparer le personnage en T-pose dans Meshy. Le rig sera fait
  dans Blender avec Auto-Rig Pro selon le pipeline existant. Le sac est prévu
  comme modèle séparé dans la planche maîtresse, bien qu’il soit représenté
  porté sur les poses.
- La [planche d’expressions](../art-source/characters/gravedigger/expressions/expression-sheet.png)
  fournit douze vignettes avec transparence. La note de production précise
  leur usage : apparition douce au-dessus de la tête, apparition et légère
  vibration pour la colère. L’animation s’adapte à l’émotion. La grille
  est une source de sprites à préparer en production.
- Le [détecteur](../art-source/characters/gravedigger/accessories/detector-views.png)
  et la [pelle](../art-source/characters/gravedigger/accessories/shovel-views.png)
  sont des modèles distincts. Les planches montrent face, profil et dos :
  tête carrée en laiton et disque émissif vert pour le détecteur, poignée
  en bois, ligatures et fer terreux gravé d’un crâne pour la pelle. Extraire
  les vues séparément si le flux multivue le demande.
- Un seul visage, à l’avant. Le dos montre le chapeau, les cheveux et le sac.
  Le turnaround est la référence du personnage.
  [Notes d’origine](../art-source/characters/gravedigger/source-notes.txt)

Le [fossoyeur intégré](../art-exports/meshy/gravedigger/README.md) utilise
le contour de silhouette sur son maillage skinné et un sous-maillage sombre
pour le sourire et les crocs. Le bind Humanoid réutilise la locomotion existante.

## Cimetière

Le cimetière combine un sol peint, des silhouettes de pierre violette, de la
végétation en touffes et des touches chaudes près des lieux d’interaction.
La [référence de composition du sol](../art-source/environments/cemetery/2d/ground-composition-reference.png)
montre une allée de terre irrégulière, des bordures végétales et des tronçons de
pavés violets qui laissent le centre dégagé.
La [vue d’ensemble du cimetière](../art-source/environments/cemetery/2d/cemetery-overview-reference.png)
situe l’entrée au sud, le laboratoire au fond du premier enclos et une grille
latérale. La [carte Unity](CEMETERY_MAP.md) reprend cette organisation.

- Les cinq sources de terrain sont l’[herbe](../art-source/environments/cemetery/2d/grass.png),
  la [terre](../art-source/environments/cemetery/2d/dirt.png), la [terre sombre](../art-source/environments/cemetery/2d/dark-dirt.png),
  la [transition terre-herbe](../art-source/environments/cemetery/2d/dirt-and-grass.png)
  et le [pavage violet avec mousse](../art-source/environments/cemetery/2d/stone-and-grass.png).
  Ces cinq textures sont intégrées en couches peintes dans la scène `Main`.
- La [planche de décor 2D](../art-source/environments/cemetery/2d/decoration-sheet.png)
  regroupe touffes, fissures, mousse, cailloux, os, feuilles, branches,
  champignons et toiles. Elle sert aux petits détails statiques au sol.
- Le [kit 3D](../art-source/environments/cemetery/3d-references/cemetery-kit.png)
  couvre les pierres tombales, le sarcophage, les murs, grilles et portails,
  les arbres morts, la roche, les lumières, la citrouille, le fantôme et la
  pièce crâne. Les quatre états d’excavation sont terre intacte, fouille
  partielle, trou creusé et terre remuée. Ce sont des repères visuels à
  appliquer aux états décrits dans le game design.
- Les références de tombe montrent un [front](../art-source/environments/cemetery/3d-references/tomb-front.png)
  à croix et crâne, une [vue latérale de trois quarts](../art-source/environments/cemetery/3d-references/tomb-side.png)
  et un [dos](../art-source/environments/cemetery/3d-references/tomb-back.png).
  La croix et le sommet diffèrent selon la vue. Harmoniser la silhouette
  avant d’utiliser la série comme entrée multivue.

- Trois nouvelles tombes correspondent à des variantes distinctes, chacune
  avec sa référence de face. La classique a une corniche droite, l’arrondie
  un arc et la brisée un sommet éclaté.
  [Classique](../art-source/environments/cemetery/3d-references/tombs/classic-front.png) ·
  [Arrondie](../art-source/environments/cemetery/3d-references/tombs/rounded-front.png) ·
  [Brisée](../art-source/environments/cemetery/3d-references/tombs/broken-front.png)
- Le nouveau lot 3D comprend aussi deux arbres morts, trois tailles de roche,
  un mur, un pilier, un panneau de grille, des vantaux et une arche de portail
  en pièces distinctes, un lampadaire et une lanterne murale. Chaque image
  montre un modèle à produire séparément.
  [Végétation](../art-source/environments/cemetery/3d-references/vegetation/) ·
  [Roches](../art-source/environments/cemetery/3d-references/rocks/) ·
  [Architecture](../art-source/environments/cemetery/3d-references/architecture/) ·
  [Éclairage](../art-source/environments/cemetery/3d-references/lighting/)

## Laboratoire

Les deux images montrent la **même installation physique**. En
[exploration](../art-source/environments/laboratory/framing/exploration.png),
le laboratoire s’identifie dans le cimetière par son auvent violet, ses
lumières orange, la table et les bobines. En
[assemblage](../art-source/environments/laboratory/framing/assembly.png),
la vraie table et la créature dominent le cadrage en portrait.
Les [trois vues du pavillon d’exploration](../art-source/environments/laboratory/structure)
fixent la structure ouverte, le toit en toile et le rideau arrière. Le lit
d’expérience a un plateau incliné qui descend de la tête de lit jusqu’au
bout ouvert côté pieds, à fleur du plateau.

- À l’approche de la zone, laisser le déplacement se terminer naturellement
  puis suspendre les contrôles. Rapprocher la caméra par interpolation avec
  easing de la position, de la rotation et du champ de vision. La cible de
  départ est de 0,7 à 1 s, configurable. L’interface et les détails 2D
  apparaissent progressivement à l’approche du cadrage final. Le retour suit
  la transition inverse et restitue le contrôle à la position de départ.
- Prévoir la structure principale, la table, le monstre, les parties, les
  bobines, le générateur, le levier, le bouton de décharge et les câbles
  principaux en 3D. Conserver leurs positions dans les deux cadrages.
  Les étagères secondaires, livres, fioles décoratives, croquis, tissus et
  lointains peuvent être peints sur des plans ou des couches de parallaxe
  légère. Vérifier les raccords de perspective et l’absence de doublons avec
  les modèles.
- Les planches de [bobine Tesla](../art-source/environments/laboratory/props/tesla-coil.png),
  de [capsule avant](../art-source/environments/laboratory/props/liquid-capsule-front.png)
  et [arrière](../art-source/environments/laboratory/props/liquid-capsule-back.png),
  ainsi que de [table avant](../art-source/environments/laboratory/props/experiment-table-front.png)
  et [latérale](../art-source/environments/laboratory/props/experiment-table-side.png),
  précisent les volumes et matériaux. La table de côté portait le nom
  « back » dans le dépôt temporaire. Les vues de capsule diffèrent au
  raccord inférieur. Valider la géométrie commune au moment du modèle.
- L’interface d’assemblage montre les quantités, catégories, statistiques et
  emplacements compatibles. Le glisser-déposer aimante les parties. La mise
  sous tension et la décharge restent deux actions. Le game design fait
  autorité sur les six emplacements, la monnaie unique, la consommation
  des parties et l’ordre des déblocages. Le HUD illustré sert de référence
  de composition.
- Les arcs électriques, halos, vibrations et variations d’éclairage sont des
  effets Unity dynamiques. Le brief cible 60 FPS sur mobile de milieu de
  gamme avec géométrie simple, matériaux mutualisés et peu de lumières temps
  réel. Cette cible se valide par profilage. La [spécification d’origine](../art-source/environments/laboratory/source-brief.txt)
  conserve le détail des transitions, de l’assemblage, de la réanimation
  et des critères de recette.
