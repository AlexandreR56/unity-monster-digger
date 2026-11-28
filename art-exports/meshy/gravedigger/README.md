# Fossoyeur

Personnage principal installé sur le prefab joueur de `Main` et `Foundation`.
La [planche de direction artistique](../../../docs/ART_DIRECTION.md) donne
les références des trois vues et la règle d’encrage.

## Sources et préparation

- Meshy 7.1 Ultra, T-pose multivue face/profil/dos, couleur de base 2K, 35 crédits.
  La requête demande des couleurs peintes sans contours. Le GLB brut et ses
  textures restent archivés à côté de la requête et du reçu.
- Blender et Auto-Rig Pro ont préparé la réduction, les repères d’articulations,
  le bind et l’export Humanoid. Quatre influences maximum par sommet.
- Le nettoyage de la bouche retire de la couleur de base les traits projetés
  par Meshy. Le sourire et l’encrage des crocs sont des bandes géométriques
  solidaires de l’os de la tête avec un matériau sombre indépendant. Unity
  dessine le contour de silhouette sur le maillage skinné avec QuickOutline.
- Le modèle issu de Meshy porte le sac. Le détecteur et la pelle ont leurs
  références de production séparées.
- Le prefab calibre l’axe des semelles dans la pose de référence. À la marche
  et à la course, `GravediggerFootAlignment` limite le pivot horizontal des
  bottes après le retargeting Humanoid. La flexion verticale et l’animation
  de repos sont conservées. L’outil d’import recalcule cette calibration lors
  d’un remplacement du visuel.

## Reproduire l’export local

Depuis la racine, reconstruire le rig depuis ses repères, appliquer le nettoyage
de l’encrage, puis exporter les fichiers Unity.

```bash
python3 tools/rigging/build_creature.py art-exports/meshy/gravedigger/rig/rig.json
blender --background --disable-autoexec --python-exit-code 1 \
  --python art-exports/meshy/gravedigger/rig/refine_face.py
python3 tools/rigging/build_creature.py art-exports/meshy/gravedigger/rig/rig.json --stage export --unity
```

Sur ce poste, utiliser l’exécutable Blender Windows et convertir le chemin du
script en chemin Windows depuis WSL. Dans Unity, **Tools → Monster Digger →
Import gravedigger** remplace le visuel du prefab joueur en conservant son
CharacterController, son moteur et le contrôleur d’animations existant. Le
matériau Unity limite la couleur de base à 1K et affecte un matériau distinct
au sous-maillage d’encrage.

[Aperçu Blender](rig/icon.png) · [Prefab joueur](../../../Assets/MonsterDigger/Prefabs/ReferenceHumanoid.prefab)
