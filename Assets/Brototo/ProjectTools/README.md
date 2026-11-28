# Brototo Project Tools — v1

Package réutilisable pour les projets Unity. Il permet d'enregistrer le gameplay, de générer
des APK et AAB, de publier les changements Git et d'activer les métriques Android de ByteBrew.
Le point d'entrée des agents IA est ce README. Le recorder existant reste autonome, avec ses GUID et ses réglages conservés.

## À disposition

| Outil | Accès | Résultat |
| --- | --- | --- |
| Gameplay Recorder | `GameObject → Brototo → Gameplay Recorder` | MP4 H.264, portrait 1080 × 1920 à 30 i/s par défaut, audio et main au clic |
| Push en arrière-plan | `Editor/CLI/git_push.py start -m "…"` | `git add -A`, commit si nécessaire, puis push de la branche courante |
| Suivi du push | `Editor/CLI/git_push.py status` | État, phase, commit, erreur éventuelle et chemin du journal |
| Génération Android | `Editor/CLI/build_android.py` | APK de test par défaut, APK ou AAB signés sur demande |
| ByteBrew Android | `Tools → Brototo → Project Tools → Configure ByteBrew` | Installations, sessions, temps de jeu et rétention |
| Export complet | `Tools → Brototo → Project Tools → Export Unity package` | Un seul `.unitypackage` avec les outils et leur documentation |
| Export sans Unity | `Editor/CLI/export_package.py` | Même périmètre, sans ouvrir Unity, compiler ou lancer le jeu |

## Installation et export

Importer `Brototo.ProjectTools.unitypackage` dans Unity 6. Conserver les dossiers
`Assets/Brototo/ProjectTools/`, `Assets/Brototo/GameplayRecorder/` et `Assets/ByteBrewSDK/` avec tous leurs `.meta`.
L'import dans un projet possédant déjà le recorder met à jour les assets correspondants par GUID ; ne pas créer de deuxième copie.

Le recorder utilise Unity 6 et uGUI. Les scripts utilisent **Python 3.9+**.
Git et son authentification servent à la publication du dépôt. Les prérequis du build Android
sont détaillés ci-dessous.
Le push fonctionne depuis Windows, Linux, macOS ou WSL avec les exécutables et l'authentification de cet environnement.

L'export Unity natif écrit `art-exports/packages/Brototo.ProjectTools.unitypackage` à la racine du projet.
L'export CLI écrit au même endroit. Les deux exporteurs conservent les GUID et incluent
les trois dossiers indiqués plus haut. Les réglages ByteBrew du projet restent locaux.

```bash
python3 Assets/Brototo/ProjectTools/Editor/CLI/export_package.py
```

Sous Windows, utiliser `py -3` à la place de `python3` si nécessaire.
Ajouter `/Recordings/` et `/art-exports/packages/*.unitypackage` au `.gitignore` du projet hôte si ces sorties doivent rester locales.
Les journaux de push sont rangés dans le répertoire Git interne ; ils ne font pas partie des exports.

## Configurer ByteBrew sur Android

1. Créer une app Android dans ByteBrew avec l'identifiant exact configuré dans les Player Settings Unity.
2. Dans Unity, ouvrir **Tools → Brototo → Project Tools → Configure ByteBrew**. Activer Android,
   puis renseigner le Game ID et la SDK Key de cette app.
3. Si le projet hôte n'a pas **External Dependency Manager for Unity**, l'installer.
   Passer sur la cible Android et relancer **Assets → External Dependency Manager → Android Resolver → Force Resolve**.
   Quand le résolveur utilise les modèles Gradle personnalisés, vérifier qu'ils sont activés
   dans les Player Settings du projet.
4. Sur l'app Android, jouer une session en ligne et vérifier **Analytics → Engagement** dans ByteBrew.

Le menu crée le réglage dans `Assets/BrototoLocal/Resources/ByteBrewSettings.asset` et ajoute
le dossier local au `.gitignore`. Le module initialise ByteBrew au démarrage du joueur Android
quand cet asset est renseigné. La scène peut démarrer directement avec ses composants habituels.
Les exports écartent aussi l'ancien emplacement `Assets/ByteBrewSDK/Resources/`.

Le SDK fourni est ByteBrew Unity 0.2.4. Son AAR retire la lecture de l'identifiant publicitaire
et l'override de sauvegarde Android. Il embarque sa règle R8 pour les appels natifs Unity.
Pour régénérer cet AAR depuis la version fournisseur, copier
`Editor/CLI/ByteBrewAnalyticsAarPatch.java.txt` sous le nom `ByteBrewAnalyticsAarPatch.java`,
puis utiliser le JDK d'Unity avec les options indiquées en tête du fichier.

## Enregistrer

1. Ajouter le composant via `GameObject → Brototo → Gameplay Recorder`, sauf s'il existe déjà dans la scène.
2. Régler **Record On Play** et **Settings** dans l'Inspector.
3. L'utilisateur lance Play et joue ; arrêter Play finalise la prise dans `Recordings/`.
4. Ouvrir les prises avec `Tools → Brototo → Gameplay Recorder → Open recordings folder`.

[Documentation complète du recorder](../GameplayRecorder/README.md) : intégration dans un manager,
résolution, audio, main, finalisation et limites. Le code d'encodage reste dans `Editor/`.
La main fournie provient de Layer Lab GUI Pro-CasualGame ; ses conditions de réutilisation restent applicables.

## Générer un APK ou un AAB

Ouvrir un terminal à la racine du projet Unity.

```bash
# APK de test, signé automatiquement avec la clé de test Unity
python3 Assets/Brototo/ProjectTools/Editor/CLI/build_android.py

# AAB de publication
python3 Assets/Brototo/ProjectTools/Editor/CLI/build_android.py --build aab

# APK et AAB avec la même signature de publication et la nouvelle version
python3 Assets/Brototo/ProjectTools/Editor/CLI/build_android.py --build both --version 1.2.0

# APK seul avec la clé de publication
python3 Assets/Brototo/ProjectTools/Editor/CLI/build_android.py --release
```

Sous Windows, remplacer `python3` par `py -3` si nécessaire. Installer le module
**Android Build Support**, son SDK/NDK et son OpenJDK dans Unity Hub pour la version indiquée
dans `ProjectSettings/ProjectVersion.txt`. Si l'éditeur est installé ailleurs, définir
`UNITY_EDITOR` sur son exécutable.

Les scènes activées dans Unity servent au build. Pour choisir une seule scène, ajouter
`--scene Assets/Chemin/MaScene.unity`. L'identifiant Android et les autres réglages de
production viennent du projet hôte.

`--version X.Y.Z` fixe la version affichée et augmente le code Android une seule fois
pour la demande. Les deux formats partagent ce code. Les nouvelles valeurs sont enregistrées
dans les Player Settings une fois tous les formats demandés générés avec succès.
Sans `--version`, la version affichée et le code existants sont réutilisés.

Sur Windows et WSL, le lanceur utilise l'éditeur ouvert sur ce projet s'il le trouve.
Unity arrête alors Play Mode, sauvegarde les scènes modifiées déjà nommées et active Android.
S'il est fermé, le lanceur démarre Unity en batch. Sur macOS et Linux natifs, fermer l'éditeur
du projet avant le lancement batch.

Chaque demande écrit dans un dossier distinct sous `Builds/Android/`. Le terminal
affiche les fichiers générés et le chemin du rapport `build-report.json`.
Après interruption ou expiration du délai de suivi, reprendre la même demande avec :

```bash
python3 Assets/Brototo/ProjectTools/Editor/CLI/build_android.py --resume
```

Les états et les logs batch se trouvent dans `Library/BrototoAndroidBuild/`.
Une erreur de compilation ou de signature est détaillée dans le log Unity.

### Signature de publication

Pour `--build aab`, `--build both` et `--release`, créer
`.signing/android/signing.json` avec les valeurs de la clé de publication du projet.
Le chemin du keystore est relatif à la racine du projet ou absolu sur la machine qui lance Unity.

```json
{
  "keystorePath": ".signing/android/upload.keystore",
  "keyAlias": "alias-de-la-cle",
  "storePassword": "mot-de-passe-du-keystore",
  "keyPassword": "mot-de-passe-de-la-cle"
}
```

Ajouter `/.signing/` et `/Builds/` au `.gitignore` du projet hôte.
`BROTOTO_ANDROID_SIGNING_CONFIG` permet de choisir un fichier local ailleurs.
L'APK de test par défaut utilise la signature de test de Unity automatiquement.

## Push rapide

Depuis un terminal à la racine du projet, après une demande explicite de publication :

```bash
python3 Assets/Brototo/ProjectTools/Editor/CLI/git_push.py start -m "[FEAT] Add new gameplay"
```

Le lanceur rend la main après avoir démarré un processus détaché. Il affiche un JSON avec
l'identifiant de tâche, le PID, le fichier d'état et le journal. **`queued` signifie lancé, pas poussé.**
Le processus continue même après fermeture du terminal de l'agent, tant que la machine/l'environnement reste actif.

Le travailleur :

1. Prend **tous les changements** du dépôt : ajouts, modifications, suppressions et fichiers déjà préparés, via `git add -A`.
2. Crée le commit avec le message fourni, s'il existe des changements.
3. Pousse le commit vers la branche distante suivie, ou la branche de même nom sur `origin` sans suivi configuré.
4. Conserve un état final `succeeded` ou `failed` avec le journal Git.

Le `.gitignore` est respecté selon les règles de Git : un fichier **déjà suivi** reste suivi même si une règle l'ignore ensuite.
Le script n'utilise pas `--force`, ne force pas l'ajout des fichiers ignorés, ne change pas de branche,
ne lance ni stash, rebase, merge, tests, lint, compilation ou build. Les hooks Git du dépôt restent exécutés normalement ;
leur contenu appartient au projet hôte. Le dépôt doit déjà avoir au moins un commit et un remote configuré.
Les réglages, accès réseau, Git LFS et authentification restent ceux du dépôt/environnement appelant.
Utiliser `--remote nom` pour choisir un autre remote configuré.

Pour connaître le résultat, sans nouvelle opération réseau :

```bash
python3 Assets/Brototo/ProjectTools/Editor/CLI/git_push.py status
python3 Assets/Brototo/ProjectTools/Editor/CLI/git_push.py status --job IDENTIFIANT_RETOURNE
```

Ne pas modifier la branche ou l'index Git tant que la tâche est en cours.
Un verrou empêche deux tâches du script de publier simultanément dans le même worktree.
Un échec conserve les commits et les fichiers préparés ; il n'annule pas les changements.
Si le processus est interrompu brutalement, lire son état/journal puis libérer sa réservation :

```bash
python3 Assets/Brototo/ProjectTools/Editor/CLI/git_push.py unlock
```

`unlock` refuse de supprimer le verrou si son processus propriétaire est encore actif.
Corriger la cause de l'échec avant une nouvelle demande ; un rejet distant n'autorise pas un push forcé.

## Consignes pour les agents IA

- Lire les consignes du projet hôte en premier. Ce package fournit des capacités, pas une autorisation permanente de les lancer.
- « Push » autorise ce parcours complet : tous les fichiers non ignorés, commit et push. Respecter le format de commit du projet.
- Préférer **une seule invocation `start`**, puis rendre la main avec l'identifiant et la commande `status`.
  Ne pas attendre activement ni répéter des contrôles si l'utilisateur demande un retour rapide.
- Annoncer « push lancé » tant que l'état final n'a pas été lu. Annoncer « poussé » uniquement après `succeeded`.
- Ne pas lancer de tests/build/Play Mode du seul fait d'un push ou d'un export. Ils demandent leur propre autorisation selon le projet hôte.
- Ne pas retoucher les réglages du recorder, les scènes ou les autres outils pour effectuer un push.
- Ne pas recopier des identifiants Git, chemins machine, secrets ou réglages propres au jeu d'origine dans un projet importateur.
- L'export cible ProjectTools, GameplayRecorder et le SDK ByteBrew. Conserver la configuration
  propre au projet dans BrototoLocal.

## État de cette version

Fonctionnalités à vérifier par l'utilisateur après import dans un second projet.
Enregistrement, publication Git, génération d'un APK de test et d'un AAB signé, puis reprise du suivi.
Un export ne constitue pas une validation d'import ou d'exécution.
