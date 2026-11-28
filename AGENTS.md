# Monster Digger — consignes de travail

## Mission et périmètre

Développer progressivement Monster Digger, un jeu mobile hypercasual Unity. Utiliser
[la référence fonctionnelle](docs/GAME_DESIGN.md) et [l’état actuel](memory/state.md).
Le lot 1 attend une autorisation explicite. Monster Kitchen, dans
`../monster-kitchen`, sert de référence en lecture seule.

## Reprendre une session sans gaspiller de contexte

1. Lire ce fichier puis [memory/state.md](memory/state.md).
2. Identifier le résultat demandé et les fichiers concernés. Pour un simple échange,
   ne pas explorer le projet inutilement.
3. Utiliser [la documentation de reprise](docs/DEV_HANDOFF.md) pour ouvrir uniquement les notes utiles.
   Lire la [roadmap](docs/ROADMAP.md) pour la priorité et le [dossier technique](docs/TECHNICAL_DESIGN.md) pour un changement structurel,
   l'inventaire avant un choix de package. Ne pas tout relire systématiquement.
4. Chercher avec `rg` dans le périmètre concerné ; lire des sections ciblées. Éviter les
   dumps de répertoires, de scènes ou de documents volumineux et les sorties tronquées.
5. Travailler avec un seul agent. Regrouper les lectures indépendantes ; ne pas répéter
   une recherche ou un contrôle réussi sans nouvelle raison.

La mémoire guide la recherche ; elle ne remplace pas l'inspection du code actuel.
Ne pas annoncer un nombre de tokens économisés sans mesure disponible.

## Avant de modifier un fichier

- Vérifier l'état local et préserver les changements de l'utilisateur. Si Git n'est
  pas initialisé, le signaler sans prétendre avoir contrôlé un diff Git.
- Relire le comportement concerné, ses appelants, sa configuration et ses tests utiles.
  Lire le fichier entier s'il est court ; pour un gros fichier, cartographier ses
  responsabilités puis lire les méthodes et interactions affectées.
- Chercher d'abord une solution dans les packages installés, les outils Unity et les
  composants existants. Consulter [memory/packages.md](memory/packages.md).
- Choisir entre adapter l'existant, remplacer une portion devenue incohérente ou ajouter
  un composant. Ne pas empiler un correctif, un drapeau ou un manager par réflexe.
- Préférer le plus petit ensemble **cohérent**, pas forcément le moins de lignes changées.
  Retirer les branches rendues obsolètes dans le périmètre traité ; éviter une refonte voisine.
- Si une ressource manque, préciser laquelle, son utilité et le travail qui en dépend.
  Avancer sur le reste ; ne pas fabriquer un SDK, un asset final ou des identifiants fictifs.

## Règles durables d'implémentation (pour les étapes futures)

- Références et responsabilités explicites ; noms métier clairs ; code et API en anglais,
  documentation de travail en français. Commenter les raisons non évidentes.
- Sons existants : consulter `memory/audio.md` et réutiliser spontanément les effets
  appropriés aux nouvelles interactions, comme demandé par l'utilisateur.
- Interface du jeu : utiliser **Layer Lab GUI Pro-FantasyRPG**, fourni dans ce projet,
  pour les contrôles génériques hérités. Composer avec ses ressources sans recréer
  un kit graphique ; inventaire et dépendances dans `memory/packages.md`.
- Réutiliser les packages choisis de manière cohérente. Pas de second système parallèle
  de tween, audio, sauvegarde ou publicité sans besoin démontré.
- Préserver les assets fournisseur ; intégrer via composition, prefabs/variantes ou
  adaptateurs minces. Vérifier dépendances, versions et conditions de réutilisation.
- Préserver `.meta`, GUID et références sérialisées. Préférer les outils Unity pour les
  scènes/prefabs ; éviter les manipulations YAML complexes et les migrations implicites.
- Éviter les managers universels, le bus global et les interfaces sans consommateur réel.
  Extraire une responsabilité quand cela simplifie le code, pas selon un quota de lignes.
- Ne pas créer un framework pour un futur jeu hypothétique. Isoler ce qui est réutilisable
  et l'extraire en package lorsque son usage concret le justifie.
- Gérer désabonnements, annulation des animations, reset du pool, pause et reprise.
  Une animation interrompue ne doit perdre ni doubler une transaction validée.
- Choisir les optimisations selon la fréquence et les mesures : pas de recherche globale,
  allocation ou création répétée inutile dans les chemins fréquents.

## Direction artistique et production de créatures

- La [direction artistique validée](docs/ART_DIRECTION.md) et les références
  originales de `art-source/` guident toutes les futures productions visuelles.
  Les notes du laboratoire détaillent ses deux cadrages dans la même scène.
  Le game design fait autorité sur les mécaniques et l’ordre des déblocages.
- Appliquer tous les contours artistiques sur le maillage ou dans son rendu.
  Les traits de contour sont exclus des textures. Préciser cette contrainte
  à Meshy et vérifier la couleur de base seule avant intégration.
  Utiliser une épaisseur de silhouette de `1.5` dans QuickOutline pour
  tous les modèles de Monster Digger.

- Images : génération par l’agent avec son outil de génération d’images.
- Modèles 3D : Meshy par défaut, à partir des références retenues par l’utilisateur.
  Annoncer les crédits prévus avant les appels, selon [la procédure 3D](docs/PRODUCTION_3D.md).
  Cible hypercasual : environ 5 000 triangles, texture 1K, normales lissées, sans normal map.
- Moteurs locaux d’images et de 3D en pause : FLUX.2, Z-Image, SPAR3D,
  LocalMesh/Pixal3D et leurs parcours locaux uniquement sur demande explicite de
  l’utilisateur. Une demande générale d’image ou de modèle 3D ne les autorise pas.
  Conserver les outils et ressources existants ; aucun repli local automatique.
- Rechercher une forte symétrie bilatérale de la géométrie et de la pose, sauf consigne
  contraire ou asymétrie intentionnelle du design. Préparer la référence en pose neutre :
  pour chaque humanoïde, fournir à Meshy une référence en T-pose avant génération
  et demander `pose_mode: "t-pose"`. A-pose uniquement si choisie explicitement pour
  un cas particulier ; pose propre à la morphologie pour les autres. Bras écartés du torse, aisselles dégagées, mains/jambes
  et appendices séparés visuellement ; les bras restent reliés aux épaules.
  Ces exigences concernent d’abord les références et ne sont
  pas des options garantissant automatiquement une symétrie exacte ou une pose différente.
- Rig ensuite avec Blender/Auto-Rig Pro pour les modèles retenus ; animations dans un second temps.
  Le rig via ce plugin Blender reste le workflow courant malgré la pause des moteurs
  de génération locaux ; pas de rig Meshy facturé par défaut.
- L’utilisateur contrôle les images et les maillages avant le rig. Chaque étape attend
  un déclenchement explicite ; pas de retouches manuelles systématiques.

## Git et publication

- Dépôt Monster Digger : `git@github.com:AlexandreR56/unity-monster-digger.git`.
- Conserver les fichiers `.meta` et utiliser Git LFS pour les types définis
  dans `.gitattributes`. Garder les caches et secrets locaux hors Git.
- Un commit, un push ou une publication exige une demande explicite. Préserver
  l’historique distant et les travaux existants. Pour un push demandé, le CLI
  Brototo prend en charge le versionnement et le suivi. Voir
  [Project Tools](Assets/Brototo/ProjectTools/README.md).
- Messages de commit courts en anglais, préfixés par `[FEAT]`, `[FIX]` ou `[WIP]`.
- Pour un APK ou AAB demandé, utiliser `python3 tools/build_android.py`.

## Tests

- L’utilisateur réalise les tests sauf délégation explicite. La recette demandée
  pour l’initialisation couvre la compilation, les références, le Play Mode des
  fonctions génériques et la chaîne 3D.
- Rapporter uniquement les contrôles effectués, distinguer test d’éditeur, mesure
  sur téléphone et validation utilisateur. Reproduire depuis la scène de départ
  documentée, idéalement depuis des données neuves.
- Travailler avec un seul agent. Pour l’économie et les sauvegardes, couvrir les
  doubles actions, l’interruption, la reprise et l’insuffisance de fonds.

## Qualité du jeu

- Travailler par boucles jouables. Exposer dans Unity les réglages utiles à
  l’itération et définir le résultat observable de chaque action.
- Préserver un feedback lisible sur petit écran et une progression qui se
  restaure après interruption. Distinguer les hypothèses des métriques mesurées.
- Concevoir les flux de production Rewarded et interstitiels avec la
  rétention de première session et de long terme. Toute récompense
  publicitaire doit être volontaire, annoncée et attribuée une seule fois.

## Suivi

- Tenir [l’état courant](memory/state.md) à jour. Consigner l’architecture, les
  choix de progression et les paramètres dans leurs documents dédiés.
- Référencer la DA future et les assets approuvés. Garder les secrets et les logs
  bruts hors dépôt.
