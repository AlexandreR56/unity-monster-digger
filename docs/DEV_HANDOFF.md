# Reprise et recette du socle

## Sol de la scène principale

Ouvrir [Main.unity](../Assets/MonsterDigger/Scenes/Main.unity) et régler la fenêtre
Game en portrait (9:16). Le cadrage montre l’arrivée pavée, la clairière de terre
et les bordures d’herbe. Cette scène est ouverte séparément de la recette
Foundation et sera inscrite au build lorsqu’elle accueillera la boucle jouable.
[La carte du cimetière](CEMETERY_MAP.md) décrit les trois secteurs, les grilles
de prévisualisation et la mesure des traversées.
[Détection et excavation](EXPLORATION.md) décrit le parcours de jeu et les réglages.
Le [blockout de la zone 02](ZONE_02_BLOCKOUT.md) décrit le pont, le chargement
additif et la recette de traversée depuis le portail nord.

Le fossoyeur démarre près de l’arrivée pavée. En Play Mode, cliquer ou
toucher brièvement le sol fixe une destination. Le repère doré confirme
la cible et une croix rouge signale un point inaccessible. Un nouveau
tap change la destination. Maintenir et glisser dans la vue Game reprend
la main avec le joystick flottant. Les flèches et WASD font de même dans
l’éditeur. La caméra suit le fossoyeur sur le plan horizontal.

Pour la recette tactile, viser un point derrière une tombe puis de l’autre
côté de la grille nord verrouillée. Le premier trajet contourne la tombe
et le second affiche une croix. Après ouverture, viser à nouveau au-delà
de la grille. Pendant un trajet, déplacer le joystick ou ouvrir un menu,
puis vérifier que la destination est annulée. À l’arrivée près d’une fouille
ou du laboratoire, les interactions suivent les règles de proximité habituelles.

Sélectionner **Cemetery Ground**, puis **Paint Terrain → Paint Texture** pour
déplacer les lisières, prolonger le pavage ou reprendre une tache de terre.
Les cinq `TerrainLayer` règlent l’échelle et le décalage des textures. Le relief
reste plat et la composition est enregistrée dans `ExpandedCemeteryGround.asset`.
Les retouches se font directement dans Unity, et le jeu charge les couches
peintes depuis l’asset.

## Ouvrir le projet

1. Depuis le répertoire du projet, ouvrir la copie Monster Digger dans Unity Hub
   avec l’éditeur **6000.5.3f1**. Après un futur clonage, installer Git LFS pour
   matérialiser les binaires et attendre la résolution UPM.
2. Ouvrir `Assets/MonsterDigger/Scenes/Foundation.unity`. Cette scène est inscrite
   dans la liste de build. Passer la fenêtre Game en portrait (9:16).
3. Lancer Play. Appuyer et glisser dans une zone libre. Vérifier la marche près
   du centre, la course plus loin, le retour à l’arrêt au relâchement et le suivi
   caméra. Dans l’éditeur, WASD et les flèches contrôlent le même moteur.
4. Cliquer **Collect +5**. Les pièces rejoignent le compteur, qui affiche ensuite
   le total. **Spend 3** débite le solde et envoie une pièce vers le cube. Un débit
   avec un solde inférieur à 3 doit rester indisponible.
5. Ouvrir les réglages via l’engrenage. Modifier Sound FX et Music, fermer puis
   rouvrir. Le joueur s’immobilise tant que la fenêtre est ouverte. Échap ferme
   les fenêtres dans l’éditeur.
6. Ouvrir le cadeau et réclamer la récompense du jour. Elle doit fermer le
   calendrier et créditer la somme une seule fois. Relancer Play pour vérifier
   la reprise du solde, des réglages et de la réclamation.

Dans la scène, le fossoyeur utilise le nouveau visuel Humanoid sur le prefab
**ReferenceHumanoid**, avec la locomotion existante. Pour réemployer le module dans un autre
projet, importer `Assets/Brototo/Movement` avec ses `.meta`, les deux sprites
Layer Lab référencés par le prefab ou des visuels de remplacement, uGUI et
Input System. Installer le prefab flottant dans un Canvas avec GraphicRaycaster
et un EventSystem avec InputSystemUIInputModule. Assigner le joystick et la
caméra au `PlayerMovement` d’un CharacterController. `PlayerAnimation` est
optionnel et attend un Animator configuré avec les états documentés dans le
composant. La case d’activation du moteur commande également le joystick associé.

## Lancer le contrôle automatisé

Dans l’éditeur, utiliser **Tools / Monster Digger / Validate foundation**.
La recette ouvre une copie temporaire de la scène technique pour isoler les
données. Elle restaure les réglages qu’elle modifie.

Depuis WSL, lorsque l'éditeur du projet est fermé :

```bash
mkdir -p Logs
unity='/mnt/c/Program Files/Unity/Hub/Editor/6000.5.3f1/Editor/Unity.exe'
"$unity" -batchmode -projectPath "$(wslpath -w "$PWD")" \
  -executeMethod MonsterDigger.Foundation.FoundationValidation.RunBatch \
  -logFile "$(wslpath -w "$PWD/Logs/foundation-playmode.log")"
```

La réussite est indiquée par `[Foundation validation] PASS` et le code de
sortie zéro. Pour contrôler les scripts compilés du Player Android, remplacer
la méthode par `MonsterDigger.Foundation.FoundationValidation.CheckAndroidPlayerScripts`
et ajouter `-quit -buildTarget Android`. Le contrôle de production 3D est
indépendant. Voir la [procédure 3D](PRODUCTION_3D.md).

## Vérifications locales

- Unity 6000.5.3f1 a compilé la cible Editor et les scripts Player Android.
  Les deux configurations Android, par défaut et avec
  `BROTOTO_ENABLE_EVERMAKER`, ont réussi. Les SDK tiers émettent encore des
  avertissements de compilation.
- Unity a chargé la scène et les prefabs contrôlés du socle sans référence
  sérialisée manquante. Le scan de 2 081 fichiers sérialisés n’a trouvé aucun
  GUID externe introuvable.
- Play Mode réussi. Gestes tactiles synthétiques via Input System, deuxième
  doigt ignoré, clavier, désactivation du moteur, suivi caméra et animation.
- Play Mode réussi pour la collecte, le débit, les fonds insuffisants, les
  réglages, la pause, le calendrier, le refus d’une deuxième réclamation
  et la récupération du snapshot de secours. Aperçus MAX interstitiel et
  Rewarded validés par le stub local.
- Bind et export Auto-Rig Pro, puis réimport FBX Humanoid vérifié par Unity.
- La recette sur appareil, l’APK et les appels publicitaires réels restent à
  vérifier. Aucun téléphone prêt n’apparaissait dans ADB.

## Remettre la démo à zéro

Quitter le Play Mode et déplacer les fichiers nommés `foundation-economy.json`
et suffixes associés (`.bak`, `.tmp`, `.recovery-*`) dans le dossier
`Brototo` de `Application.persistentDataPath`. Dans cet éditeur Windows,
il se trouve sous `%USERPROFILE%/AppData/LocalLow/BROTOTO/Monster Digger`.
Les deux réglages audio vivent dans les clés PlayerPrefs
`Brototo.Audio.SoundEffectsVolume` et `Brototo.Audio.MusicVolume` du projet.

## Versionnement et reprise

Le dépôt local `main` et son remote Monster Digger sont prêts pour
l’initialisation de l’historique. Les fichiers `.meta`, la scène de départ,
le manifeste et le verrou UPM forment une seule livraison. Les fichiers LFS
désignés dans `.gitattributes` sont matérialisés localement. Les caches Unity,
journaux, réponses Meshy et identifiants locaux sont ignorés. Le CLI Brototo
reste disponible pour la demande future de commit/push et le build Android.

La recette sur un téléphone doit encore confirmer le confort tactile, la
lisibilité portrait et le comportement sous Android ou iOS. Les clés MAX,
Tenjin et ByteBrew sont propres à une intégration de production à décider
ultérieurement. L’adaptateur Google a été retiré de la résolution automatique
pour que le socle local reste indépendant d’un identifiant AdMob. Sa déclaration
reste disponible dans `tools/monetization/max-google.dependencies.xml`.

L’étape suivante est le lot 1 du [game design](GAME_DESIGN.md), après accord du
développeur. Les objectifs de rythme et le rendu des membres modulaires seront
mesurés à ce moment.
