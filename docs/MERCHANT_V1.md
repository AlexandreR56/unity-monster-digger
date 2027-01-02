# Marchand et équipements

Dans `Main`, l’échoppe fait face à l’aire de circulation à l’est du laboratoire,
sur la route du retour depuis le pont. Le gobelin accueille le joueur au sol, au centre devant
l’échoppe. Son instance utilise une échelle de 0,67, soit environ un mètre
du sol au sommet du chapeau. Le côté du comptoir reprend la couleur du
projecteur d’établi et le halo ambré du sol du laboratoire. Le projecteur
local sans ombres s’active dans le voisinage du marchand.

Sur une partie neuve, le bâtiment, le vendeur, l’éclairage, le panneau SHOP
et les collisions sont absents. LABO reste visible. Une fois la boutique
débloquée, elle s’ouvre automatiquement à 1,15 m du gobelin. Après CLOSE ou un
appui hors du panneau, il faut s’éloigner à plus de 1,40 m du vendeur
pour réarmer cette ouverture. Un appui sur le
gobelin ou l’échoppe permet de rouvrir immédiatement à proximité. De plus
loin, le même geste dirige le joueur vers le comptoir via le NavMesh.

Pendant la pause modale Brototo, la caméra principale cadre le gobelin en pied
devant sa boutique. Le champ vertical entre la grille et le portefeuille
couvre 1,82 m au niveau du vendeur. Le fossoyeur et
son escorte sont masqués pendant ce plan. Les articles restent dans la grille.
Le portefeuille d’exploration conserve ses deux compteurs au même emplacement.
Le salut du gobelin et les lanternes signalent l’ouverture en jeu.
[Demande d’origine](MERCHANT_V1_BRIEF.md)

Un contour doré signale qu’au moins une offre débloquée est abordable.
Le bouton vidéo crédite 50 pièces après confirmation de la récompense.
La boutique reprend les vignettes du sac sur deux rangées de trois.
Les cases passent de 212 à 254,4 unités. La tête du menu avec +1 indique
une place supplémentaire dans l’armée. Chaque
case indique le prix du prochain niveau en or, en rouge si le solde est
insuffisant. Command affiche les minutes restantes. Toucher une
case affiche le détail du palier. BUY achète le palier affiché. Les nombres indiquent le
niveau, la statistique, le prix et l’or manquant. Les pièces utilisent le
symbole du portefeuille, et le cadenas, la coche et l’alerte signalent les
états d’achat. Les paliers affichent Common en blanc, Rare en bleu et Epic
en violet. Le style Legendary orange doré est disponible pour un futur palier.

## Pièces après le dernier palier

Chaque case au niveau maximal propose un membre en réserve du laboratoire.
La rareté est fixée avant l’achat. Les quatre premières cases vendent des
pièces EPIC à 50 or, les deux dernières des LEGENDARY à 100 or.
BUY livre exactement la variante affichée.
Les six cases couvrent les six emplacements anatomiques. La famille proposée
change après l’achat. Les améliorations acquises restent actives.

Le portefeuille enregistre le débit, l’identifiant de commande et la pièce
dans une même écriture. La réserve enregistre la dernière commande livrée
avec le stock. Le démarrage et l’ouverture de la boutique reprennent une
livraison interrompue. La commande suivante exige la confirmation de la précédente.

## Ouverture, or et migration

Dès le départ, une dalle SHOP à Luma indique le montant restant sur les
10 pièces d’or et la carte indique son emplacement. Toucher la dalle
guide le joueur au comptoir. Un arrêt de 0,35 s lance les versements
d’une pièce toutes les 0,1 s. Bouger, ouvrir un menu ou manquer d’or
interrompt les versements. Chaque débit enregistre le niveau de
`merchant/access` dans la même sauvegarde Brototo. Le niveau 1 correspond
à zéro versement, le niveau 11 à la boutique acquise définitivement.
Le gobelin et son échoppe apparaissent au dernier versement.

Le combat du roi et les coffres sont indépendants de cet achat.
Les anciens clients conservent l’accès via le reçu `merchant/king-return`,
le salut enregistré ou une première amélioration déjà acquise.
Le coffre gardé conserve ses 75 or et son reçu `zone02/guarded-chest`.
Le coffre royal conserve son reçu, ses 38 or et sa récompense anatomique.

| Source unique | Or |
| --- | ---: |
| Squelette d’entrée | 8 |
| Squelette sauvage | 10 |
| Frankenstein corrompu | 24 |
| Hybride des tombes | 34 |
| Roi squelette | 48 |
| Garde de la trésorerie | 12 |
| Coffre gardé | 75 |
| Coffre royal | 38 |

La reprise des victoires utilise les reçus de combat existants pour traiter
les récompenses introduites à partir des défaites déjà sauvegardées. Une
partie neuve commence à zéro. Le coffre et ses deux gardes fournissent
97 or, auxquels s’ajoutent les gains des autres rencontres. Les 249 or
uniques de la zone laissent choisir des spécialisations. Aucun achat ou
bonus publicitaire ne conditionne la suite du jeu.

## Catalogue dans l’Inspector

Les valeurs de base restent sur les composants fouille, radar, sac et moteur.
Le catalogue sérialisé est sur `Main > GameManager > Merchant Upgrades`.
Les prix ont été réduits pour la zone 2, où chaque victoire et coffre
est réclamable une fois.

| Catégorie | Niveau 1 | Niveau 2 | Niveau 3 | Prix N2 / N3 |
| --- | --- | --- | --- | --- |
| Détecteur | 1,93 m | 2,32 m | 2,90 m | 35 / 85 |
| Pelle | 3,00 s | 2,55 s | 2,10 s | 35 / 85 |
| Sac | 10 membres | 14 membres | 18 membres | 45 / 105 |
| Bottes | 100 % | 108 % | 116 % | 55 / 125 |
| Fouilles rares | ×1,00 | ×1,20 | ×1,45 | 50 / 115 |
| Commandement | 3 compagnons | 4 compagnons | 5 compagnons | 45 / 70 |

Le sac possède un quatrième niveau de 22 places pour 145 pièces.
Les paliers 10, 14, 18 et 22 s’additionnent au nombre de places déjà obtenues
par vidéo dans le [sac](EXPLORATION.md#du-sac-au-laboratoire). La boutique
affiche le total actuel et le total après achat. Exemple avec deux vidéos
confirmées, le premier achat fait passer la capacité de 12 à 16, puis les
paliers suivants donnent 20 et 24 places. Le tarif de chaque palier est fixe.

Détecteur, pelle et sac sont disponibles à l’ouverture. Le premier achat
déverrouille les bottes et les fouilles rares. Les bottes accélèrent la marche.
Dans toutes les fouilles, zone sûre comprise, Fouilles rares multiplie le
poids des rares parmi les communes, peu communes et rares. Les taux d’épiques
et de légendaires restent fixes. La famille est tirée ensuite, avec 80 % de
pièces locales dans les mondes 2 à 5. Voir la [grille de base](../todo.md#rareté-des-fouilles).

### Command

| Capacité | Minutes actives nécessaires | Prix en pièces |
|---|---|---|
| 3 | 0 | Départ |
| 4 | 15 | 45 |
| 5 | 35 | 70 |
| 6 | 65 | 105 |
| 7 | 110 | 145 |
| 8 | 180 | 200 |

Le compteur exclut la pause, le temps en arrière-plan et l’inactivité au-delà
de 45 secondes. Le temps donne le droit d’acheter le niveau. Il faut aussi
payer le prix. Les cinq achats coûtent 565 pièces. Le menu indique l’effectif
et le plafond. Les anciennes améliorations payées de 7 ou 8 places sont
créditées à la lecture de `army_capacity`. Seuls les nouveaux achats utilisent
`army_slots`. Les équipes existantes au-dessus de la limite peuvent continuer
à jouer. Le plafond s’applique aux nouvelles résurrections.

Le portefeuille Brototo au schéma 4 écrit le débit et le niveau dans le
même instantané. Le niveau précédent doit correspondre à celui affiché.
Le changement publié côté jeu et le retour sonore suivent l’écriture.
Un échec de sauvegarde arrête les transactions locales jusqu’au redémarrage
et le stockage existant reprend le dernier instantané complet.

## Modèles et animation

| Élément | Source et traitement | Unity |
| --- | --- | --- |
| Échoppe | Export web fourni, 5 759 triangles. Deux triangles parasites retirés devant le comptoir. Albédo ramené à 1K, toile, bois et pierre harmonisés à partir de la palette du pavillon. | `Merchant Stall.prefab`, 5 757 triangles, matériau URP, QuickOutline 1,5, collision rectangulaire et obstacle NavMesh. |
| Gobelin | Export web fourni, 2 173 610 triangles. Réduction à environ 5 200 triangles, reprojection de l’albédo et rig Humanoid Auto-Rig Pro dans Blender. | `Merchant Goblin.prefab`, albédo 1K, matériau URP, QuickOutline 1,5. |
| Animations du vendeur | Trois FBX Mixamo, un squelette de 65 os et une prise chacun. Neutral Idle ≈ 8,77 s, Waving ≈ 3,17 s, Dwarf Idle ≈ 2,00 s à 30 i/s. | Contrôleur dédié. Boucle idle, salut et idle alternatif ponctuels, root motion désactivé. |
| Pelle et détecteur | Meshes, UV et attaches du fossoyeur. Variantes argent puis or ciblées sur le métal. | Matériaux appliqués aux outils du joueur. |
| Sac et bottes | UV existants du joueur. Deux variantes 1K communes aux deux emplacements. | Deux emplacements de matériau supplémentaires sur le corps, avec conservation du skin et des autres matériaux. |

La pondération des épaules, des bras et des mains est limitée au volume
des manches et des bras. Dans l’échantillon Blender du bas du manteau,
337 sommets sur 554 avaient auparavant une influence du bras. Les 554
sommets suivent désormais le corps et les jambes, tandis que les mains
conservent leurs poids. Le sac suit le haut du torse.

Les références et les prises sources sont archivées hors du build.
L’appel API préparé pour chaque asset a été arrêté faute de crédits.
Les sources utilisées proviennent des générations lancées par le
développeur dans Meshy 3D Agent web. Aucun identifiant de tâche ni montant
débité du côté web n’a été communiqué.
[Sources échoppe](../art-exports/meshy/merchant-stall/) ·
[Sources gobelin et rig](../art-exports/meshy/merchant-goblin/) ·
[Animations sources](../art-source/characters/merchant/animations/)

## Recette et suite

Ouvrir `Main` et lancer **Tools / Monster Digger / Validate Merchant V1**.
La recette utilise une copie temporaire de la scène et un portefeuille isolé.
Elle vérifie le coffre réel dans la scène additive sans vaincre
les gardes, la dalle dès le départ, le paiement partiel et sa reprise, le salut à la première visite, les prix et les niveaux,
le double clic, le solde insuffisant, la fermeture, la réouverture tactile, le schéma 3 et le
refus d’une transaction quand le fichier temporaire n’est pas accessible.
Les injections servent à couvrir les paliers. Le rythme économique
complet reste à mesurer sur une partie neuve sans aide.
La compilation des scripts Player Android couvre les variantes standard
et EverMaker. Les mesures de FPS, de mémoire et de taille d’APK restent ouvertes.

ByteBrew est déjà présent dans le projet. Les événements réservés au
marchand sont `merchant_unlocked`, `merchant_opened`, `upgrade_viewed`,
`upgrade_purchased`, `upgrade_purchase_failed`, `merchant_closed` et,
si un emplacement publicitaire est activé, `merchant_rewarded_completed`.
Les relevés de rétention, l’activation Rewarded et les mesures sur un
téléphone physique attendent la validation du rythme économique.

[Vue du marchand](../art-exports/meshy/merchant-stall/checks/marchand.jpg) ·
[Comparatif en boutique](../art-exports/meshy/merchant-stall/checks/comparatif-boutique.jpg) ·
[Vue en jeu](../art-exports/meshy/merchant-stall/checks/en-jeu.jpg)

Les captures de la boutique ci-dessus précèdent le cadrage sur le vendeur. Les photos
comparatives des trois paliers pendant une vraie fouille restent à compléter
sur téléphone.

## Fichiers d’intégration

- `Assets/MonsterDigger/Scenes/Main.unity` pour l’échoppe, le gobelin,
  le catalogue et l’interface. `Zone02_AbandonedCemetery.unity` pour le coffre.
- `Assets/MonsterDigger/Art/Merchant/` pour les prefabs, le contrôleur, les clips
  et les variantes de matériaux.
- `MerchantShop.cs`, `MerchantUpgrades.cs` et leurs raccordements dans
  `GravediggerExploration.cs`, `GravediggerToolPose.cs`, `ExcavationSite.cs`,
  `CemeteryTapMovement.cs`, `ExplorationHud.cs`, `ExplorationEffects.cs`, `GuardedCemeteryChest.cs` et `LaboratoryController.cs`.
- `EconomyState.cs`, `PlayerMovement.cs` et `ArmySector.cs` pour le portefeuille,
  le moteur de déplacement, les victoires et les tables de fouille.
- `MerchantAuthoring.cs`, `MerchantVendorAuthoring.cs`,
  `MerchantPlayerEquipmentAuthoring.cs`, `MerchantValidation.cs` et les
  outils existants d’import des animations, d’éclairage et d’auteur de zone.
- `tools/rigging/humanoid_creature.py` et les sources archivées sous
  `art-source/` et `art-exports/meshy/`.
