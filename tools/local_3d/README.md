# Génération 3D locale — SPAR3D

Installation partagée pour Linux/WSL2 et GPU NVIDIA, indépendante du jeu. Sources
conservées ici ; copie autonome sous ~/.local/share/local-3d/app pour tous les projets.
Ni service payant ni appel Meshy. Les images de référence sont fournies séparément.
La qualité artistique et les déformations ne sont pas garanties par l’installation.

Sur ce PC, installation et téléchargement terminés le 2026-11-09 : composants CUDA
compilés, poids SPAR3D et auxiliaires récupérés, provenance et empreintes enregistrées.
Aucune reconstruction ni recette Unity exécutée dans cette étape ; premier résultat à juger.
Premier lancement utilisateur : blocage d’import Flet corrigé par la version 0.23.2
et ses dépendances compatibles. Double dino niveau 2 ensuite généré par l’utilisateur
(35 160 triangles, texture 2K) ; retour utilisateur : densité excessive et rendu irrégulier.
Profil hypercasual ensuite **validé par l’utilisateur** : dino à 4 544 triangles/1K.
Méthode retenue : lancer les lots en arrière-plan, rendre la main, puis laisser
l’utilisateur choisir les modèles à conserver. Rig Auto-Rig Pro ensuite ; animations différées.

## Commencer seul sur ce PC

Lire ce guide sous Windows : `E:\UNITY\monster-kitchen\tools\local_3d\README.md`.
Ouvrir le fichier avec VS Code ou un éditeur de texte ; le guide existe aussi dans
`\\wsl.localhost\Ubuntu\home\alexandre\.local\share\local-3d\app\README.md`
si la distribution s’appelle Ubuntu. La copie du projet fait référence pour les mises à jour.

1. Ouvrir **Ubuntu** dans le menu Démarrer, ou Windows Terminal puis un onglet Ubuntu.
   Les commandes ci-dessous s’exécutent dans ce terminal WSL, pas dans PowerShell.
2. Choisir une image PNG/JPG. Un chemin Windows `E:\Images\monstre.png` devient
   /mnt/e/Images/monstre.png. Garder les guillemets si un dossier contient des espaces.
3. Lancer une première génération ; cet exemple utilise le double dinosaure validé :

```bash
~/.local/bin/local-3d generate \
  "/mnt/e/UNITY/monster-kitchen/art-exports/concepts/creatures-color-v02/double-dinosaur-dinosaur.png" \
  --output "$HOME/3d-output/monstre-v01" \
  --profile hypercasual --seed 56 --variants 1
```

4. Attendre « Génération terminée ». Le fichier à importer dans Blender est
   ~/3d-output/monstre-v01/seed-56/mesh.glb. Pour ouvrir le dossier dans Windows :

```bash
explorer.exe "$(wslpath -w "$HOME/3d-output")"
```

Dans Blender, importer mesh.glb avec l’import glTF 2.0, puis examiner le dos et les
appendices avant toute optimisation ou rig. Le GLB contient les textures et matériaux.
Pour un autre essai, changer monstre-v01 en monstre-v02 : un dossier existant est protégé.
Pour trois candidats, utiliser --variants 3 ; ils seront dans seed-56, seed-57 et seed-58.
Pour un autre projet, changer simplement l’image et le dossier --output ; aucune
réinstallation n’est nécessaire sur ce PC.

## En cas de problème

| Message / symptôme | Action |
| --- | --- |
| local-3d introuvable | Utiliser le chemin complet ~/.local/bin/local-3d dans Ubuntu/WSL. |
| Poids absents | Exécuter ~/.local/bin/local-3d login puis ~/.local/bin/local-3d fetch. |
| Refus 403 | Compléter le formulaire du modèle sur Hugging Face avec le même compte que le token. |
| ImportError sur ElevatedButton / flet | transparent-background 1.3.3 utilise l’API Flet 0.23. Conserver flet==0.23.2 et les dépendances figées ; ne pas le mettre à jour seul. |
| Dossier déjà existant | Choisir un nouveau nom de sortie, par exemple monstre-v02. |
| Mémoire CUDA insuffisante | Fermer les applications qui occupent le GPU ; conserver --memory low et --variants 1. La VRAM libre compte aussi. |
| Patte/antenne absente ou fond devenu géométrie | Examiner input-rgba.png et la référence ; corriger le détourage avant de relancer. |
| Formes correctes de face, dos incorrect | Reprendre la géométrie dans Blender ou choisir un autre seed. Une image unique ne montre pas le dos. |

## Installation

Depuis WSL : bash tools/local_3d/install.sh. Plusieurs Go sont téléchargés.
Les compilations CUDA des composants fournisseur font partie de l’installation.
Python système, pilote NVIDIA et installation Blender existante restent préservés.
Le script n’exécute ni tests, ni build Unity, ni génération de créature.

- Emplacement : ~/.local/share/local-3d, modifiable avec LOCAL_3D_ROOT.
- Commande : ~/.local/bin/local-3d, utilisable depuis n’importe quel projet.
- Python 3.10, PyTorch 2.5.1/CUDA 12.4 ; sources et poids figés dans versions.json.
- Compilation pour RTX 3060 (architecture 8.6). Sur un autre GPU, définir
  LOCAL_3D_CUDA_ARCH_LIST à l’architecture correspondante avant réinstallation.
- Le mode mémoire réduite reste le défaut ; il conserve le modèle et échange de la
  vitesse contre moins de VRAM. Une seule génération est autorisée à la fois.
- environment-pip.lock.txt et environment-conda.lock.txt dans l’installation
  enregistrent les versions effectivement résolues. Les copies portables
  requirements.lock.txt et environment-conda.lock.txt accompagnent les sources ;
  install.sh les utilise pour reproduire l’environnement, hors recompilation locale.

## Accès au modèle

1. Compte gratuit sur https://huggingface.co/stabilityai/stable-point-aware-3d ;
   accepter les conditions d’accès dans le navigateur.
2. Créer un token de lecture sur https://huggingface.co/settings/tokens.
3. Dans le terminal WSL : ~/.local/bin/local-3d login. Coller le token dans cette
   invite uniquement, jamais dans le chat, une commande ou un fichier du jeu.
   Cette commande n’ajoute pas le token aux identifiants Git.
4. ~/.local/bin/local-3d fetch télécharge SPAR3D et les modèles auxiliaires,
   vérifie leurs empreintes connues et consigne leur provenance.

Les identifiants restent dans le cache Hugging Face local, hors Git. Les modèles
auxiliaires (détourage, DINOv2, CLIP) sont mis en cache par fetch ; --aux-only permet
de préparer ces fichiers publics avant la connexion. Après téléchargement complet,
l’inférence utilise les fichiers locaux avec Hugging Face/Transformers en mode hors ligne.
Pas de calcul cloud. Un refus 403 sur SPAR3D nécessite de finaliser le formulaire
d’accès du modèle avec le même compte que le token ; une simple connexion ne suffit pas.
La licence Community est gratuite sous conditions commerciales ; inscription Stability
requise pour l’usage commercial, licence Enterprise au-delà du seuil prévu.
Référence contractuelle : fichier LICENSE.md conservé avec les poids téléchargés.

## Usage et qualité hypercasual

Exemple depuis n’importe quel dossier WSL :

```bash
~/.local/bin/local-3d generate /chemin/creature.png \
  --output /chemin/projet/art-exports/local-3d/creature-v01 \
  --profile hypercasual --seed 56 --variants 3
```

Le profil **hypercasual** est le défaut : remesh natif SPAR3D visant environ 5 000
triangles, texture 1K, normales de sommets lissées à travers les coutures UV et normal
map générée désactivée. Le nombre réel de triangles est enregistré ; la cible reste
approximative. Ces réglages visent à limiter les reprises manuelles sur chaque asset.
Ils ne garantissent pas une géométrie parfaite ni une retopologie adaptée à l’animation.

Le profil **source** conserve la géométrie native et la texture 2K pour les cas où
plus de détail est nécessaire. Les textures exportées sont en PNG sans perte,
y compris la normal map lorsque le profil la conserve : le fournisseur utilisait du JPEG.
Les profils sont éditables dans app/profiles.json. Les seeds sont enregistrés et les
candidats sont produits successivement pour limiter la VRAM. Un même seed permet des
reprises comparables sur la même installation, sans garantie d’identité entre GPU.

Pour une bonne référence : personnage entier en trois-quarts, pieds visibles,
membres séparés du torse, ailes et appendices détachés, aucune particule ni décor.
La silhouette et les couleurs de famille passent avant les détails fins. La source
2K améliore la texture de sortie ; l’encodeur du modèle reste limité à son entrée 512².
Une image unique ne décrit pas les zones cachées : dos, doigts et pattes restent à revoir.

Consigne par défaut pour les références de production : géométrie et pose aussi
symétriques que possible, sauf asymétrie intentionnelle ou instruction contraire.
Humanoïdes : privilégier une T-pose, ou une A-pose assez ouverte selon la morphologie.
Les bras sont écartés du torse et restent attachés aux épaules ; garder des espaces
visibles aux aisselles, entre les jambes, les mains et les appendices.
Les créatures à plusieurs pattes/ailes utilisent une pose neutre adaptée à leur anatomie.
Auto-Rig Pro Smart accepte les bipèdes en T-pose ou A-pose ; ses autres rigs demandent
une configuration adaptée. [FAQ officielle](https://www.lucky3d.fr/auto-rig-pro/doc/faq.html).

Ces consignes s’appliquent d’abord à l’image envoyée : SPAR3D ne reçoit pas de prompt
textuel pour changer la pose et n’expose pas de contrainte de symétrie exacte dans ce flux.
Une image bras collés au corps peut produire des membres fusionnés malgré le profil
hypercasual. Préparer une référence adaptée avant le lancement évite une reprise par asset.
Le lot couleur v02 déjà produit n’a pas été re-posé ou symétrisé rétroactivement.

Une image avec alpha est utilisée telle quelle ; sinon le détourage du fournisseur
s’exécute sur CPU pour laisser la VRAM à la reconstruction. Examiner input-rgba.png
avant de retenir un résultat : une patte perdue dans le masque doit être corrigée.
Chaque dossier conserve référence, entrée détourée, GLB avec matériaux, nuage de points
et manifest.json (seed, réglages, versions, empreintes, compte de triangles et durée).
Le sous-dossier runtime-model contient une configuration locale et un lien vers les poids
partagés ; il ne doit pas être versionné ou empaqueté avec les assets du jeu.
Les sorties existantes ne sont jamais écrasées. En cas d’échec, le manifest le signale
et les candidats déjà terminés restent disponibles. Aucun repli automatique vers le cloud.

Si local-art est installé, chaque génération terminée libère la mémoire de reconstruction
puis déclenche les quatre captures dans Blender en arrière-plan. Elles apparaissent sur
http://localhost:8765 avec actualisation. --no-preview permet de différer cette étape.
Un échec du rendu ne transforme pas un GLB déjà produit en échec de génération.
Le verrou GPU est partagé avec le moteur local-image et les rendus, afin de traiter les
calculs successivement ; une commande attend ce verrou lorsqu’un calcul est déjà actif.

## Blender puis Unity

Importer le GLB dans Blender, examiner tous les côtés, séparer/corriger les membres,
puis préparer la géométrie de déformation. Conserver un .blend source avant optimisation.
Réutiliser Auto-Rig Pro déjà installé, selon une morphologie humaine ou personnalisée.
Viser initialement environ 5 000 triangles et une texture 1K pour le modèle mobile,
à ajuster selon la silhouette et les observations sur appareil. Garder les UV/textures
ou refaire leur bake si la retopologie les change. Les matériaux de SPAR3D ne dispensent
pas d’adapter le rendu à URP et à la DA du jeu.

Exporter le FBX et ses textures après choix utilisateur. Dans Unity, composer avec
les prefabs existants et conserver leurs GUID ; aucune importation automatique dans
Assets ni modification de scène n’est déclenchée par cet outil. Rig, animations,
déformations et performances sur appareil restent à valider séparément.

## Sources

- https://github.com/Stability-AI/stable-point-aware-3d
- https://huggingface.co/stabilityai/stable-point-aware-3d
- https://pytorch.org/get-started/previous-versions/
- https://mamba.readthedocs.io/en/latest/installation/micromamba-installation.html

Les dépendances fournisseur gardent leurs licences. Le script adapte l’installation
et les paramètres de lancement, sans modifier le code de reconstruction fournisseur.
Piège CUDA sous WSL : texture_baker lie libcudart_static et inclut cusparse/cublas ;
le toolkit doit inclure cuda-cudart-static et les chemins des headers des wheels NVIDIA.
L’installateur le configure sans dupliquer les bibliothèques ni changer le pilote Windows.
