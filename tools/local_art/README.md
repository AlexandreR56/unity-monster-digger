# Atelier local — images, modèles et rigs

Lire sous Windows : E:\UNITY\monster-kitchen\tools\local_art\README.md.
L’atelier fonctionne sur votre PC, sans publication web ni abonnement.

## Ouvrir l’interface

```bash
~/.local/bin/local-art serve --background
```

Ouvrir **http://localhost:8765/studio** pour créer, ou **http://localhost:8765**
pour la bibliothèque. Actualisation automatique toutes les trois secondes.
Après une mise à jour de l’interface, recharger avec Ctrl+F5.

## Parcours principal : trois étapes

1. **Prompt → Image** : créer une fiche, saisir la description, puis générer avec
   FLUX.2. Jusqu’à quatre références facultatives par glisser-déposer permettent
   de guider le style ou l’apparence. Sans référence, le moteur utilise le texte.
   La préparation demande une vue de face et une T-pose stricte, bras horizontaux
   à hauteur des épaules et séparés du corps. A-pose ou pose anatomique disponibles.
   Vérifier le résultat et cliquer **Choisir**. La pose n’est pas garantie par le prompt.
2. **Image → Modèle 3D** : SPAR3D utilise directement cette seule image. Profil
   **Mobile** par défaut : cible d’environ 5 000 triangles, texture 1K, normales
   lissées à travers les coutures UV et aucune normal map. Profil **Source** :
   géométrie native et texture 2K. Les captures Blender montrent ensuite le vrai
   GLB de face, profil, dos et trois-quarts ; ce sont des aperçus du résultat,
   aucune image supplémentaire n’est nécessaire pour lancer la reconstruction.
   Examiner les volumes et le dos, puis choisir le modèle.
3. **Rig & aperçu** : choisir l’anatomie, puis créer le rig avec Blender/Auto-Rig Pro.
   Profils : bipède, fantôme flottant (bras sans jambes), quadrupède, arachnide,
   hybride huit pattes et bras, ailé ou corps simple. Sorties : GLB articulé,
   source .blend et 36 images d’une boucle de déformation lisible dans l’interface.
   Le placement automatique et le skinning sont à examiner. Animations finales différées.

Chaque bouton lance une tâche détachée. Le navigateur et le terminal peuvent être
fermés ; le PC poursuit le calcul. Chaque variante conserve sa source exacte ;
choisir une variante restaure sa filiation. Les étapes restent manuelles sauf demande
explicite A→Z. La sélection ne vaut pas approbation artistique et aucun import Unity
n’est effectué. La bibliothèque permet également de reprendre une image existante.

Les sorties sont dans **E:\UNITY\monster-kitchen\art-exports\local-art**.
Les anciens essais ont été purgés à la demande du 2026-11-09. Les concepts couleur
v02 validés restent dans art-exports/concepts/creatures-color-v02, hors de cette purge.
LocalMesh/Pixal3D et MV-Adapter restent installés comme outils expérimentaux séparés ;
le parcours principal ne les appelle plus. Voir ../local_multiview/README.md au besoin.

## Supprimer les résultats refusés

Dans le studio, chaque variante (image, modèle 3D ou rig) possède **Supprimer**,
sur sa carte et dans son aperçu. Supprimer une image retire
aussi les modèles et rigs qui en dérivent ; supprimer un modèle retire ses rigs.
Supprimer un rig seul conserve son modèle source. La confirmation annonce le
nombre de résultats dérivés avant toute suppression.
**Supprimer la fiche**, dans la colonne de gauche, retire toute la fiche avec ses
images, variantes, copies de références, modèles, rigs et fichiers de suivi.

Dans la bibliothèque, **Supprimer** est disponible sur les cartes et dans leur aperçu.
Si le résultat appartient à une fiche, les mêmes dépendances s’appliquent et les
choix devenus invalides sont retirés dans le studio. Les fichiers de la variante
sont réellement supprimés après confirmation. La suppression est définitive.
Les autres variantes et les références originales extérieures restent conservées.

Les fichiers utilisés par une génération, une chaîne ou un rendu en cours sont
protégés. Si la fiche change pendant la confirmation, recommencer celle-ci.
Les concepts v02 validés et les Assets Unity restent protégés. register accorde
uniquement l’accès en lecture : seules les racines générées de delete_roots dans
settings.json sont supprimables (initialement local-art, local-image et local-3d).

Les mêmes actions existent en CLI : delete_preview avec project/asset (ou manifest
pour la bibliothèque), puis delete avec la même cible et le token reçu. Ce jeton
fige le périmètre confirmé. Si Windows bloque l’effacement de certains fichiers,
l’UI indique leur emplacement au lieu d’annoncer un effacement complet.

## Références et stockage

PNG/JPEG/WebP, quatre fichiers maximum, 20 Mo et 25 millions de pixels par fichier.
Le décodage CPU réutilise Pillow dans l’environnement SPAR3D ; image_python est
configuré dans ~/.local/share/local-art/settings.json. Les entrées sont converties
en PNG avec orientation EXIF et figées par variante. Retirer une référence la désactive
pour les prochaines générations ; les anciennes variantes conservent leurs entrées.

**Aucune base de données** : fiches et choix dans project.json, résultats et provenance
dans manifest.json, avancement dans status.json et journaux locaux. Configuration,
requêtes et historique des tâches dans ~/.local/share/local-art. Images, GLB et .blend
restent des fichiers dans les dossiers de sorties. Poids IA et identifiants restent
hors du dépôt du jeu et hors des dossiers servis par l’interface.

## Moteur 3D

Le panneau affiche l’installation SPAR3D et la présence des poids locaux. Le bouton
**Reprendre les téléchargements** appelle local-3d fetch. Si l’accès est refusé,
accepter les conditions SPAR3D sur Hugging Face, puis se connecter dans WSL :

```bash
~/.local/bin/local-3d login
~/.local/bin/local-3d fetch
```

[Guide SPAR3D](../local_3d/README.md). Une seule tâche utilise le GPU à la fois,
avec un verrou partagé entre images, SPAR3D et captures. L’installation de l’atelier
se met à jour avec python3 tools/local_art/install.py ; elle conserve les réglages.

## CLI : mêmes actions

```bash
~/.local/bin/local-art create --name "Fantôme" --prompt-file "$HOME/prompts/ghost.txt"
~/.local/bin/local-art attach IDENTIFIANT "/mnt/e/Images/style.png"
~/.local/bin/local-art action "$HOME/prompts/action.json"
```

Exemple action.json :

```json
{"action":"image","project":"IDENTIFIANT","prompt":"Your creature description","seed":56}
```

Actions suivantes : select avec asset = identifiant retenu, mesh, select, rig.
Pour mesh, mesh_profile = hypercasual (défaut) ou source ; la source est l’image choisie.
Pour rig, profile = biped/floating/quadruped/arachnid/arachnid-biped/winged/body.
Pour image, pose_mode = t_pose/a_pose/anatomical et pose_prompt = précisions facultatives.
reference_images peut préciser les identifiants des références ou [] pour le texte seul.
request_id permet une reprise idempotente d’une action. Le CLI le complète si absent.

### Demande explicite A→Z

```bash
~/.local/bin/local-art pipeline --name "Fantôme ectoplasme" \
  --prompt-file "$HOME/prompts/ectoplasme.txt" \
  --reference "/chemin/style.png" --profile floating --seed 56 --background
```

La chaîne produit image FLUX.2 → GLB SPAR3D/captures → rig/aperçu animé, avec le
profil hypercasual. Sélections provisoires du premier résultat, contrôle artistique
humain, arrêt au premier échec. FINI.txt ou ERREUR.txt est écrit à la fin ; suivi
A→Z dans la fiche et pipeline/status.json. Les attentes s’exécutent sur le PC.
Pour reprendre sans nouvelle image : pipeline --project IDENTIFIANT --image ASSET
--profile floating --background. --from-asset accepte une image ou un maillage ;
ce dernier reprend au rig. Sans source indiquée, une nouvelle image est générée.
--until mesh arrête la chaîne après l’image, le GLB et les captures, sans lancer le rig.
La correction automatique de couleurs a été retirée à la demande de l’utilisateur ;
les couleurs générées par SPAR3D sont conservées.

### Lots et captures

```json
{"tasks":[{"kind":"mesh","image":"/images/creature.png","profile":"hypercasual","output":"/resultats/creature-v01","seed":56}]}
```

```bash
~/.local/bin/local-art run "/chemin/plan.json" --background
~/.local/bin/local-art preview "/chemin/resultats" --background
```

Une tâche image accepte model, prompt_file, output, seed et references facultatives.
Une tâche mesh utilise SPAR3D avec image et profile. Chaque dossier de génération doit
être nouveau. Les rendus d’aperçu sont faits par Blender en arrière-plan, sans modifier
le GLB ; un aperçu complet du même maillage est réutilisé. Les erreurs restent dans
les journaux et la fiche, sans faire passer un maillage absent pour un résultat terminé.

Ajouter les sorties d’un autre projet : local-art register /chemin/art-exports.
Le serveur écoute uniquement sur 127.0.0.1 et sert les racines de sorties enregistrées.
Pour l’arrêter : local-art stop. L’arrêt du serveur ne coupe pas les tâches détachées.
L’arrêt de Windows/WSL interrompt les calculs locaux.
