# Dossier technique

## Monde 6

[Ignis](IGNIS.md) prolonge le chargement additif de Sylva dans `CemeteryTerritoryStreaming.Ignis`. Le portail de Varko reste propriétaire du raccord. `InfernalLands` lie les rencontres, le passage de sortie et les sept instances de `StoneBridge`. Chaque pièce achetée par `InfernalBridge` incrémente un palier Brototo dans la même sauvegarde que le débit. Le montant payé pilote la restauration du tablier et de son obstacle de navigation.

## Point de départ

La copie de Monster Kitchen contenait le projet Unity 6000.5.3f1, URP 17.5.0,
Input System 1.19.0 et uGUI 2.5.0. Deux scènes de jeu structuraient l’ancien
projet. Main composait le monde, le joueur, les stocks et chaudrons, les clients,
le combat et la progression. PlayerMovement, initialement conçue pour le
contrôle, avait reçu des éléments de cuisine en cours de développement. Les deux
scènes héritées ont été retirées du projet actif, ainsi que leurs outils
d’auteur et leurs dépendances métier.

La sauvegarde Monster Kitchen liait la position, les achats, les recettes et les
résultats du combat. Le code de dépense et de crédit était dans `ArenaCombat`,
le calendrier dans `PlayerProgression` et le cadrage du joueur dans un composant
qui pilotait aussi l’arène et la cuisine. Les outils d’auteur utilisaient les
chemins et GUID des recettes. Cette cartographie a guidé le transfert.

## Structure de Monster Digger

| Emplacement | Responsabilité |
| --- | --- |
| `Assets/Brototo/Movement` | Capture d’un doigt, moteur avec CharacterController, animation de locomotion, suivi horizontal et prefab du joystick |
| `Assets/Brototo/Gameplay` | Portefeuille, calendrier, stockage atomique, survol et paiement en pièces, effet de stock, feedback UI, pause modale, mélange audio et contours |
| `Assets/Brototo/Monetization` | Adaptateur d’interstitiel et de Rewarded, suivi du cycle d’affichage et démarrage automatique d’EverMaker sur mobile |
| `Assets/EverMakerSDK` | SDK du publisher, unités pub, cache MAX, consentement et attribution Tenjin |
| `Assets/MaxSdk`, `Assets/Tenjin`, `Assets/Plugins`, `Assets/ExternalDependencyManager` | Fournisseurs et intégration native de monétisation |
| `Assets/Brototo/ProjectTools`, `Assets/Brototo/GameplayRecorder`, `Assets/ByteBrewSDK` | Build, export, versionnement explicite, capture de jeu et instrumentation optionnelle |
| `Assets/MonsterDigger` | Scène principale et sol du cimetière, scène de validation, personnage, contrôles de test et outils éditoriaux |
| `Assets/Settings`, `ProjectSettings`, `Packages` | URP, portrait, configuration Input System et verrou UPM |
| `tools/meshy`, `tools/rigging`, `tools/unity` | Génération autorisée, import/export 3D, orchestration d’auteur |
| `tools/local_3d`, `tools/local_image`, `tools/local_multiview`, `tools/local_art` | Outils locaux hérités, réservés à une demande dédiée |

Les kits fournisseurs (Layer Lab, TextMesh Pro, QuickOutline, Cartoon FX,
props, environnements, collectibles) restent importés avec leurs métadonnées.
Les clips Humanoid Idle/Walk/Run et le feedback de transformation reprennent des
ressources existantes. Leur présence permet de choisir et réutiliser les assets
approuvés pendant des interventions futures. La scène technique affiche le nouveau fossoyeur sur le prefab joueur existant.
Les clips Humanoid et le moteur servent de base à sa locomotion.
Voir [la production du personnage](../art-exports/meshy/gravedigger/README.md).

Git LFS a laissé des pointeurs dans la copie. Les 5 003 ressources conservées
concernées ont été rematérialisées à partir de la source locale avec contrôle
SHA-256. Les previews MAX ont été reliées aux composants uGUI actuels. Des
modèles et décorations fournisseurs ont retrouvé leurs références de maillage,
texture ou sprite. Les démos héritées incomplètes et leurs profils de rendu
obsolètes sont consultables dans la source Monster Kitchen. Le scan de GUID
sur les assets sérialisés complète la validation Unity des références de la
scène et des prefabs du socle.

Les contenus sortis du projet actif comprennent les recettes et stocks de
cuisine, les clients et leurs commandes, la file d’attente, la présentation du
village et de l’arène, le combat spécifique, le Monstodex, les offers et le
reporting liés aux recettes, les modèles et exports des créatures de cuisine,
la progression et le format de sauvegarde de Monster Kitchen, son identité
d’application, sa fiche Store et ses instructions d’auteur. La copie locale
d’origine reste disponible dans le projet frère. Le socle conserve les pièces
et mécanismes de présentation qui avaient une utilité indépendante.

## Déplacement Brototo

La surface transparente de FloatingJoystick reste derrière les contrôles UI.
Le module Input System transmet à OnScreenStick les événements du premier doigt.
Le joystick montre sa base au point de contact et lit la valeur analogique sans
traitement intermédiaire. PlayerMovement applique la zone morte, la courbe à
deux vitesses, l’accélération, le freinage et le pivot. CharacterController
calcule le contact et la vitesse réelle utilisée par PlayerAnimation. Par défaut,
la caméra garde son angle et suit au sol avec le lissage hérité.

Dans `Main`, les paramètres de `ExplorationHud` réutilisent le panneau et
le curseur GUI-TheStone. Les préférences locales `MonsterDigger.Camera.FirstPerson`
et `MonsterDigger.Camera.Distance` conservent le mode et la distance TPS de 0 à 1.
En TPS, le curseur couvre la moitié éloignée du trajet de caméra initial.
L’inclinaison descend de 48° à 30,5° et le champ vertical passe de 36° à 51°.
L’orientation horizontale de la scène reste fixe et le joystick fonctionne
sur toute la surface de jeu, quelle que soit la distance.

En FPS, la vue se place à 1,08 m avec un champ de 76°. Le pouce gauche
dirige le mouvement relatif à la caméra et un glissement à droite pivote
la vue dans les deux axes. Une pression brève garde le déplacement au toucher.
La caméra FPS suit la fouille pendant l’extraction. Le corps et les objets portés
sont masqués en FPS. Les séquences du laboratoire, des boss et des portails
retrouvent le cadrage de scène avant de restituer le réglage choisi.

`Press → capture → lecture analogique → déplacement/rotation → animation → relâchement`

Les vitesses, le seuil, la rotation, la gravité, le rayon du joystick et le
lissage s’éditent dans l’Inspector. La scène active PlayerMovement et la
commande clavier de l’éditeur. Un jeu qui désactive le moteur conserve son
CharacterController et son prefab. Le moteur possède le joystick qu’il
référence et le désactive en même temps. Les fenêtres modales prennent la pause
et interrompent le geste actif, qui peut reprendre avec une nouvelle pression.

Dans `Main`, **Cemetery Tap Movement** sur **GameManager** récupère les taps
du joystick via l’EventSystem et les projette sur le plan du cimetière.
Le module intégré **AI** de Unity calcule la surface navigable en arrière-plan
à partir du sol plat et des collisions. Un changement d’état des grilles
déclenche son recalcul à la prochaine demande de trajet. Seuls les chemins
complets sont transmis à **PlayerMovement**, qui suit leurs points avec le
même **CharacterController** et les mêmes animations que le joystick.
Le glissement, le clavier, les pauses et les transitions qui bloquent
les commandes annulent la destination.

## Économie, fenêtres et persistance du socle

`Action → validation → écriture du snapshot → changement publié → animation`

Le solde est géré par EconomyState. Les crédits et paiements refusent les
montants invalides et les dépassements. Les effets de pièces partent de la
valeur déjà engagée. Le calendrier local utilise la journée UTC et enregistre
ensemble le solde et la date de réclamation. Le septième jour reste visible
jusqu’au jour UTC suivant. Le calendrier demeure consultable après réclamation.
Chaque jeu décide quand autoriser ce système via `SetDailyRewardsEnabled`.

La pause modale appartient au composant qui ouvre la fenêtre. La fermeture
rend la main à l’exploration. Le mixage persiste séparément dans PlayerPrefs.
Le portefeuille de démonstration utilise `Brototo/foundation-economy.json`
dans `Application.persistentDataPath`. Le snapshot contient version, séquence,
solde, nombre de réclamations et jour UTC. L’enveloppe JSON ajoute un checksum.
L’écriture transite par `.tmp` et conserve le snapshot précédent sous `.bak`.
Un fichier incompatible ou irrécupérable reste disponible pour diagnostic et
suspend les écritures. Le cycle quotidien suit l’horloge locale de l’appareil.

Le snapshot du futur jeu et ses transactions d’inventaire, de réanimation,
d’achat et de combat relèvent du lot 1 et des lots suivants. La référence
fonctionnelle détaille les invariants et les transitions. La séparation des
meshes et de l’armature commune permettra de laisser un slot vide tout en
gardant les os nécessaires. Les cas à mesurer sont les coutures entre familles,
les variantes gauche/droite, le poids des meshes et les animations indépendantes
de locomotion, d’attaque et de désorientation. Le FBX historique du contrôle de
production prouve l’import d’un Humanoid complet. La convention modulaire et
les tests des 16 masques valides restent à établir au premier lot.

## Monétisation et identité

EverMaker démarre avant la première scène sur mobile. L’application Android
`com.brototo.monsterdigger` charge les unités publicitaires et la clé MMP de
`Assets/BrototoLocal/Resources/Android/EverMakerSettings.asset`. Ce fichier
local reprend le modèle `Assets/EverMakerSDK/Resources/EverMakerSettings.asset`.
Le modèle reste vierge. En Play Mode, FullscreenAds utilise les deux unités
simulées du SDK MAX sans modifier les ressources mobiles. Le démarrage
automatique du Gameplay Recorder désactive les aperçus pendant la capture. Aucun identifiant iOS n’a été fourni.

Sur chaque machine de build Android, restaurer cette ressource et
`.signing/evermaker-android.json` depuis le stockage privé de l’équipe.
Le JSON contient `sdkKey` et `adMobAndroidAppId`. Ces deux fichiers sont
ignorés par Git. Les valeurs client sont nécessairement incluses dans
l’application distribuée. `EverMakerAndroidBuild` contrôle les champs puis
alimente les processeurs MAX avant la génération du manifeste et des
réglages Android. L’adaptateur Google est dans `MaxSdk/Mediation/Google`.
Le flux de consentement MAX utilise la politique du SDK EverMaker.
Tenjin conserve son contrôle du consentement avant connexion.

Les appels plein écran passent par `AdsManager` sur mobile. Le suivi MAX
conserve la pause, les échecs et les confirmations tardives. Les récompenses
restent volontaires. Les bannières conservent leur réglage désactivé.
Dans le sac, le placement vidéo volontaire `bag_slot` utilise le circuit commun
des récompenses. L’offre enregistre sa disponibilité à l’ouverture du sac.
La confirmation ajoute une place et déclenche `bag_slot_claimed` avec
`capacity` et `rewarded_slots`. La fermeture actualise la grille. Le sac garde
la pause pendant la vidéo et jusqu’à sa fermeture par le joueur.

Le réglage First Journey de GravediggerExploration sélectionne le parcours.
RareDig est le réglage initial avec 0 % de témoins. Control conserve le parcours
de référence, Protected ajoute le délai initial, Guided ajoute le guidage et
RareDig inclut aussi la fouille à J+1. L’affectation est conservée dans
`MonsterDigger.FirstJourney.v1` dans PlayerPrefs, y compris si la progression
est effacée. Régler la proportion de témoins avant la première ouverture pour
les essais comparatifs. Le calendrier de pièces reste désactivé.

Hors témoin, aucun interstitiel avant 300 secondes actives cumulées et une
première victoire ordinaire. Le reçu de combat est sauvegardé avant que la
victoire soit comptée. Les vidéos volontaires restent accessibles. Le premier
CRAFT avant l’ouverture du portail et la fouille gratuite à J+1 sont exemptés.
Les délais ci-dessous restent applicables en plus de ces conditions.

Le début de l’escorte après CRAFT au laboratoire et chaque traversée à pied
d’un pont, dans les deux sens, peuvent déclencher un interstitiel. Le pont
du cimetière et les quatre ponts de boss utilisent les mêmes règles. Il faut
atteindre les deux extrémités du tablier. Les demi-tours à mi-chemin et les
téléportations sont exclus. Les anciens reçus de passage restent lisibles.
Le premier lancement et le retour après plus de 30 minutes sans jouer font
repartir les délais des interstitiels, même avant toute publicité. Une relance
rapide conserve l’horodatage du délai en cours. La fermeture d’une publicité
plein écran, vidéo récompensée comprise, relance aussi ce délai. Les ponts et
CRAFT exigent plus de 60 secondes écoulées.

Après **180 secondes**, la fin d’une fouille, la fin d’un combat de boss
ou l’ouverture d’un tombeau peut déclencher un interstitiel. Le tombeau
attend la sauvegarde de toutes les pièces du lot avant cet appel. La fouille doit
atteindre 100 % et la vidéo récompensée déjà choisie pour LEGENDARY a priorité.
Le combat compte dès le premier coup porté ou reçu par le boss et se termine
par une victoire, une défaite ou une retraite. Une tentative publicitaire
échouée laisse le délai en cours.
Les délais propres à EverMaker restent prioritaires.
Le site développeur attendu dans Google Play Console est https://evmkapps.com.
ByteBrew conserve sa configuration locale indépendante.

## Première expédition

Le joueur commence directement à Luma. Le parcours Guided révèle une
première fouille et fixe sa flèche sur cette parcelle. La première fouille
ordinaire terminée à Luma incrémente le compteur sauvegardé `starterProgress`
et supprime les flèches de fouille du tutoriel. Les objectifs textuels, la
direction du laboratoire et le guidage du premier combat restent actifs.
Le squelette d’Ossia surgit sur l’axe du pont en (0, 26,6), avant les cages.
Le retour au laboratoire est proposé dès quatre emplacements distincts dont
le torse. Le calcul inclut le sac, la réserve et le brouillon. La première
défaite totale conserve le secours de la carte. La proximité d’une arène
permet de comparer la puissance vivante à la recommandation de GroundPower.

Le parcours RareDig ajoute `rareDay` et `rareDefinition` au snapshot de la
première création avant le portail. Les sauvegardes déjà avancées ne reçoivent
pas d’offre rétroactive. La définition est sélectionnée dans la famille
Skeleton, en qualité Rare, selon les emplacements encore disponibles après
le montage. Si le torse manque, il est prioritaire. La date UTC est celle
du jour suivant la création, sans date de fin.

Dans Luma, le NavMesh doit être prêt. La recherche d’un emplacement voisin
d’une fouille consommée préserve les fouilles d’origine. Le site temporaire
ne contribue pas aux objectifs anatomiques de la carte. Si aucun emplacement
ne convient, la pièce apparaît au point de retour près du labo. Le même
identifiant `luma/first-expedition` persiste dans les deux cas, de la découverte
jusqu’à la consommation, y compris si le sac est plein. Une erreur d’écriture
avant la présentation rétablit la fouille. Le cycle vidéo Legendary reste séparé.

### Journal et compagnons

`ExpeditionJournal` utilise le modal de l’interface d’exploration. Trois
onglets séparent les cadeaux, les missions et le bestiaire. Les deux portraits
par page indiquent la famille et son état. Les animations utilisent le temps
non ralenti pendant la pause. Le calendrier utilise les dates, les reçus et
la transaction de `EconomyState`. Les objectifs
journaliers changent au prochain jour UTC. Les gains en pièces emploient des
identifiants de mission datés et des identifiants permanents pour le bestiaire.
La mission de création ajoute une pièce Rare au sac, avec un emplacement si
nécessaire. Le reçu et la pièce sont enregistrés dans le même snapshot.
La famille dominante du montage entre dans le bestiaire. Les anciennes équipes
et les compagnons tombés alimentent aussi cette collection.

Le butin de combat, le compteur quotidien et les victoires des compagnons
vivants sont sauvegardés ensemble. Tous les trois succès jusqu’au niveau 5,
un compagnon gagne 1 en puissance et 3 PV maximum. Son nom, ses victoires
et ses statistiques sont repris à la récupération. Le délai de 15 minutes
est une date UTC. Les décès antérieurs sans date permettent un retour gratuit.

## Suivi ByteBrew

Dans Main, GravediggerExploration crée GameplayAnalytics après restauration.
L’éditeur journalise les événements sous `[MD Analytics]`. Android les transmet
au SDK démarré par ByteBrewStartup. Les créations suivent la validation du
laboratoire. Les libérations et les récupérations ont leurs propres événements.
Le compteur de créations et le dernier contexte sont conservés dans PlayerPrefs
et effacés avec la progression. Le point de reprise est enregistré au lancement,
à la création, à la pause, à la reprise et toutes les 30 secondes.

Chaque événement reçoit la variante, la version, la cohorte et `launch_s`,
temps au premier plan pendant ce lancement, hors pause et publicité. Le champ
`active_s` reste cumulatif. `play_day` identifie une première action par jour UTC
(mouvement, fouille ou assemblage). `day_index` est relatif au premier lancement
observé. Filtrer `cohort=new` pour séparer les anciens points de reprise.
Un changement de jour pendant une session continue peut produire une action
à J+1. Vérifier également l’ouverture ou la reprise pour mesurer un retour. Les événements game_start et app_resume portent aussi day_index.
Les événements `connection_blocked` et `connection_restored` encadrent la
fenêtre réseau. `first_victory` marque la première victoire hors boss.

FullscreenAds distingue l’impression, la confirmation et la fermeture.
Seul le callback de revenu MAX alimente TrackAdEvent, une fois par demande
et par unité. Un revenu arrivé après la fermeture reste attribuable jusqu’à
la demande suivante sur cette unité. Les pauses pendant la publicité sont
marquées. Le guide de configuration local se trouve dans `temp-dev/ByteBrew.md`.

## Signature Android sur un deuxième poste

La clé d’envoi dédiée à Monster Digger et sa configuration sont archivées
ensemble dans `tools/monetization/monster-digger-upload.tar.gpg`. Sauvegarder
séparément la phrase secrète de `.signing/android-transfer.txt` dans le coffre
privé de l’équipe, puis la transmettre au deuxième poste hors Git.
Depuis la racine du dépôt sous WSL avec GnuPG, saisir cette phrase à l’invite.
L’option `-k` préserve les fichiers déjà présents.

```bash
set -o pipefail
gpg --decrypt tools/monetization/monster-digger-upload.tar.gpg | tar -xkf -
```

Le résultat attendu est `.signing/android/monster-digger.keystore` avec
`.signing/android/signing.json`. Restaurer aussi les ressources privées
EverMaker et MAX décrites plus haut ainsi que
`Assets/BrototoLocal/Resources/ByteBrewSettings.asset` et son .meta.
Les APK et AAB restent hors Git. Pour suivre la demande Unity en cours
sur le poste qui l’a lancée, utiliser `python3 tools/build_android.py --resume`.
