# Génération 3D multivue locale

**Outil expérimental séparé.** L’atelier principal est revenu à SPAR3D mono-image
le 2026-11-09 à la demande de l’utilisateur. Son UI et sa commande A→Z n’appellent
plus ce moteur ni MV-Adapter. Les installations et poids restent disponibles pour
une utilisation explicite en CLI ; les sorties d’essai ont été purgées.

LocalMesh Engine 1.2.0 utilise les poids multivues Pixal3D/TRELLIS.2 et quatre
images séparées : face, côté gauche, côté droit, dos. Une planche composite n’est
pas acceptée comme quatre vues.

Lire ce fichier sous Windows : E:\UNITY\monster-kitchen\tools\local_multiview\README.md.

## Installation

```bash
bash tools/local_multiview/install.sh
```

Installation partagée sous ~/.local/share/local-multiview, Python 3.12, PyTorch 2.8.0
CUDA 12.8. Compilation CuMesh/FlexGEMM/O-Voxel pour RTX 3060 (8.6), deux tâches CPU maximum.
NATTEN 0.21.1 utilise le binaire Linux officiel pour PyTorch 2.8/CUDA 12.8 (cp312),
ce qui évite une compilation inutile de cette dernière dépendance.
L’environnement de FLUX.2 et celui de SPAR3D restent indépendants. Aucun essai de
génération ni test automatique n’est exécuté par l’installation.
Le statut install.json et bootstrap/install.log sont affichables pendant l’installation.
Les sources natives sont figées dans versions.json ; les révisions des poids sont figées
dans weights.json et conservées dans model-revisions.json de l’installation. Les locks Python/Conda sont
écrits dans app après installation. Pas de poids ou de jeton dans le dépôt du jeu.

**Accès DINOv3 obligatoire et distinct de SPAR3D** :
https://huggingface.co/facebook/dinov3-vitl16-pretrain-lvd1689m
Meta approuve manuellement la demande. Le compte Hugging Face déjà connecté localement
est réutilisé via HF_TOKEN_PATH ; le jeton n’est ni affiché ni copié dans ce projet.
L’accès peut rester en attente après acceptation du formulaire. Après l’accord :

```bash
~/.local/bin/local-multiview fetch
```

La [FAQ Meta](https://huggingface.co/facebook/dinov3-vitl16-pretrain-lvd1689m/discussions/1)
annonce une revue pouvant prendre quelques jours et un email lors de l’approbation.

Ou bouton Reprendre les téléchargements dans l’atelier. Les téléchargements publics
continuent même si DINOv3 est encore inaccessible. Les poids représentent environ 15 Go,
en plus de l’environnement et du cache ; le volume exact dépend des sources téléchargées.

## Générer depuis quatre références

### Préparer les quatre vues depuis une image

Le CLI references utilise **MV-Adapter I2MV SDXL**, un modèle dédié aux rotations,
avec attention entre vues et contrôle numérique des caméras. FLUX.2 reste le moteur
du design initial. Les anciennes éditions FLUX indépendantes pouvaient tourner la
tête en gardant le torse frontal ou effacer le visage pour simuler un dos ; elles
ont été retirées de cette étape.

Pour compléter une installation existante :

```bash
bash tools/local_multiview/install_views.sh
```

L’installation principale appelle aussi ce script. L’environnement views-env hérite
des binaires CUDA/PyTorch de l’environnement 3D, avec ses propres versions Diffusers
0.32.2, Transformers 4.48.3 et Accelerate 1.3.0. Les versions de LocalMesh restent
inchangées. Code et trois dépôts de poids sont figés dans views-models.json ; état
dans views-state.json, fichiers sous models/views, lock Python écrit dans app.
Le téléchargement ne lance aucune génération. Après installation, local-multiview
fetch reprend également ces poids. Aucun abonnement ni appel à une IA distante.

```bash
~/.local/bin/local-multiview references \
  --image "$HOME/references/creature-front.png" \
  --prompt-file "$HOME/references/pose.txt" \
  --output "$HOME/references/creature-views-v01" --seed 56
```

Lancer explicitement cette commande pour expérimenter. Quatre vues **calculées
conjointement**, et non une planche découpée : front=0°, left=90°, back=180°,
right=270°, élévation nulle, projection orthographique. 768², 50 étapes, CFG 3,
référence de conditionnement 1. Le détourage réutilise le BiRefNet_HR déjà téléchargé,
puis recentre le sujet sur gris avec marge de 10 %. Les modèles sont déchargés entre
le détourage et la diffusion ; verrou GPU commun, encodeurs texte renvoyés sur CPU
après encodage, VAE décodé par vue. Le UNet reste résident : le hook Accelerate de
ce composant copiait le dictionnaire mutable du cache de référence et provoquait
un KeyError au premier pas. Le passage séparé des encodeurs garde le vrai cache et
toutes les attentions de référence/multivue, sans désactiver le conditionnement.
Les poids SDXL sont FP16, sans quantification supplémentaire ni baisse automatique
de résolution/étapes. Le GPU et la RAM restent à observer sur cette machine.

Le prompt CLIP doit être bref et décrire la pose/l’aspect, sans imposer une caméra de
face à toutes les sorties. Les contrôles caméra suivent la recette officielle
scripts/inference_i2mv_sdxl.py et geometry.py, sans importer son renderer optionnel.
Source, SHA256, caméras, poids, réglages et erreurs sont conservés dans manifest.json.
Le progrès de diffusion apparaît dans l’atelier. Vérifier rotation du **corps entier**,
profil réellement étroit avec membres occultés, dos sans traits avant et conservation
de l’identité. Le conditionnement améliore le contrôle ; il ne garantit pas la qualité
anatomique. Une série rejetée ne doit pas être validée comme référence finale.

MV-Adapter/code et poids : Apache-2.0 ; SDXL Base : CreativeML Open RAIL++-M ;
VAE fp16-fix : MIT. Notices et modèles restent hors du dépôt du jeu.
[Sources officielles MV-Adapter](https://github.com/huanngzh/MV-Adapter).

### Reconstruire le maillage

```bash
~/.local/bin/local-multiview generate \
  --front "$HOME/references/front.png" \
  --left "$HOME/references/left.png" \
  --right "$HOME/references/right.png" \
  --back "$HOME/references/back.png" \
  --output "$HOME/3d-output/creature-v01" \
  --tier high --triangles 5000 --seed 56
```

Le dossier doit être nouveau. Pour lancer sans attendre, passer par local-art run ou
l’interface /studio, qui conserve le suivi et la file de tâches. Pour une tâche mesh :

```json
{"tasks":[{"kind":"mesh","views":{"front":"/images/front.png","left":"/images/left.png","right":"/images/right.png","back":"/images/back.png"},"output":"/resultats/creature-v01","seed":56,"tier":"high","triangles":5000}]}
```

Défauts hypercasual : géométrie détaillée puis budget cible de 5 000 triangles, texture
1024, matériau opaque, normales géométriques exportées, pas de normal map générée.
Le budget est une cible. La symétrie et la séparation des membres dépendent des références ;
aucune option ne garantit une reconstruction parfaitement symétrique ou déjà prête au rig.
Le profil high et le mode mémoire économe sont utilisés ; standard peut réduire le coût.
Le moteur peut réduire son palier si son budget mémoire est dépassé : ses notes réelles
restent dans result.json/manifest.json, sans promesse de qualité équivalente.

Le GPU est verrouillé avec FLUX.2 et Blender. Le processus de génération se ferme
avant les quatre captures Blender, ce qui libère son contexte CUDA. Sorties : GLB,
références, manifest.json, result.json, progress.json et engine.log. Les captures
servent le vrai maillage, sans modifier la source. Aucun rig implicite.

Compatibilité O-Voxel : compat.py est chargé avant le décodeur. Le paquet upstream
installé n’expose pas tiled_flexible_dual_grid_to_mesh, importé par LocalMesh même
quand son ancien extracteur n’est pas utilisé. L’adaptateur expose l’implémentation
tuilée corrigée déjà fournie par LocalMesh, en conservant l’extracteur CUDA installé.
Pas de modification du fournisseur, de changement de moteur ou de passage mono-image.
Le chemin legacy LUMENGEN_FIX_TILED_MESH=0 reste indisponible sur ce build.

Compatibilité CuMesh Linux : le même adaptateur utilise le contourage dual natif
`remesh_narrow_band_dc` pour le nettoyage demandé par LocalMesh sous un ancien nom
de wheel. Sortie triangulée uniquement, conforme au profil de cet atelier ; aucun
export quad n’est annoncé. Le filtrage des parois internes se fait par distance signée
sur le BVH d’origine, avant projection, par blocs pour limiter la mémoire. Nettoyage,
décimation et textures restent exécutés ; aucune étape n’est sautée.
Les erreurs du moteur sont remontées dans le manifest et dans la fiche de l’atelier.

## Conditions et limites

LocalMesh : Apache-2.0 ; TRELLIS.2/Pixal3D : MIT ; DINOv3 conserve son accord Meta.
L’atelier affiche « Built with DINOv3 ». Les composants et poids tiers conservent
leurs notices ; installer uniquement ce moteur ne rend pas tous les dépôts tiers libres.
L’intégration utilise BiRefNet_HR, pas les poids RMBG non commerciaux du pipeline d’origine.
Les sources et notices fournisseur restent dans vendor/localmesh-engine hors projet.

Le mainteneur annonce 8 Go sur une RTX 4060 Laptop Windows. Notre installation cible
une RTX 3060 12 Go sous WSL ; sa qualité, ses temps et sa consommation restent à mesurer
par l’utilisateur. Aucun résultat de génération de ce moteur n’est encore validé ici.

- [LocalMesh Engine](https://github.com/Quentincls/localmesh-engine)
- [Pixal3D](https://github.com/TencentARC/Pixal3D)
- [Poids et accès](https://github.com/Quentincls/localmesh-engine/blob/main/docs/WEIGHTS.md)
