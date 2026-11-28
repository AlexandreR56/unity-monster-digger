# Production de rigs dans Blender

`build_creature.py` est le point d’entrée pour les configurations de rig par asset.
Voir la [procédure de production 3D](../../docs/PRODUCTION_3D.md) pour les étapes, les
prérequis et le contrôle effectué avec Auto-Rig Pro.

Les profils hérités couvrent le rig Humanoid, un export Generic et des géométries
atypiques. `studio_creature.py` fournit un ajustement initial pour un GLB de travail
et exporte un aperçu de skinning. Les repères anatomiques se règlent par modèle.
Pour réutiliser un ancien exemple complet de `rig.json`, consulter en lecture
`../monster-kitchen/art-exports/meshy/creatures-color-v02/DinosaurHumanoid/rig/`
depuis la racine du projet. Adapter les chemins et les repères avant usage.
