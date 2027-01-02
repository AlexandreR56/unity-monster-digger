# État courant

- 2 janvier 2027. [Réouverture des tombeaux](../docs/ARMY_V1.md#réouverture-des-tombeaux) après collecte intégrale, délai de 1 à 3 minutes sauvegardé, puissance et probabilité de promotion croissantes. Interstitiel à l’ouverture sous le délai partagé de 180 s. À vérifier en jeu avec sac plein, double butin, reprise et vidéo récompensée récente.

- 2 janvier 2027. [Marchand de Luma](../docs/MERCHANT_V1.md#ouverture-or-et-migration) accessible dès le départ pour 10 or sur la dalle SHOP. Versements sauvegardés, anciens clients conservés, fin du déblocage au retour du roi. Recette éditeur adaptée, relecture statique uniquement.

- 1er janvier 2027. [Retours et revanches](../docs/ARMY_V1.md#retour-des-adversaires-et-revanches) après 339a16ab. Ennemis ordinaires partiels après 4 à 9 minutes, hors champ. Dalle gratuite Respawn Boss et cinématique. TPS fixe avec moitié du zoom, rotation libre en FPS. Relecture statique seulement. À vérifier en jeu sur sauvegarde existante, retour après pause, changements de monde, interruption avant versement et visibilité FPS/TPS.

- 1er janvier 2027. [Bonds sur une jambe et poses hors combat](../docs/CREATURE_ASSEMBLY.md#appuis-et-gestes-hors-combat), poussée des cercueils, arrivée du labo, cage et chute. [FPS et distance TPS](../docs/TECHNICAL_DESIGN.md#déplacement-brototo) dans les paramètres de Main. TPS éloignée par défaut. Relecture statique uniquement. À vérifier en jeu sur les deux jambes isolées, un cercueil, les fouilles, les séquences caméra et le tactile à deux doigts.

- 1er janvier 2027. [Lecture des impacts](../docs/ARMY_V1.md#lecture-des-impacts). Frappe calée sur les dégâts, réaction directionnelle du buste, son au départ du tir et perte de PV en doré. [Gestes de combat](../docs/ARMY_V1.md#gestes-des-combattants) selon les bras équipés, alternance, appuis bipèdes, tir et traces orientées. Relecture statique uniquement. Rendu, compilation et performances sur téléphone à confirmer.

- [Sols et tracés après e7ab68ae](../docs/CONTROLE_CAMPAGNE.md#sols-et-tracés-après-e7ab68ae). Ossia, Murka, Khepra, Sylva et Titanor. Reprise des chemins avec les matériaux existants, sans déplacement des obstacles. Comparatif local dans `Temp-dev/Level-design/Sols/index.html`.

- 31 décembre 2026. [Démarrage, offre légendaire et journal](../docs/CONTROLE_CAMPAGNE.md#démarrage-offre-légendaire-et-journal). Intro retirée, seule la première fouille de départ est fléchée. Premier squelette avant les cages à Ossia. Jauge vidéo de deux secondes, reprise et sac plein contrôlés avec MAX éditeur. Trois onglets et deux familles par page. Vidéo sur Android à valider.

- 31 décembre 2026. [Suivi, retours et calendrier](../docs/CONTROLE_CAMPAGNE.md#corrections-du-suivi-des-retours-et-du-calendrier). Play Mode isolé, compagnons regroupés à moins de 2,7 m après quatre secondes sur 20 parcours. Pic de 4,8 m entre Luma et Khepra sans combat. Sur 735 retours imposés, les blocages passent de 24 à zéro. Calendrier contrôlé sur trois formats dans `Temp-dev/Recette-campagne/Journal.html`. À vérifier sur Android et en campagne continue avec combats.

- 31 décembre 2026. [Contrôle de campagne](../docs/CONTROLE_CAMPAGNE.md). Quatre emplacements complémentaires, premier combat allégé, noms et niveaux, retour gratuit des compagnons après 15 minutes. Sur données neuves en Play Mode isolé, premier assemblage à 38,9 s et victoire à 64,9 s avec trajet piloté. Mesure sur appareil et rétention réelle en attente.
- Titanor après Azrak. Scène additive `Zone07_TitanRuins`, terrain et modèles existants, 12 fouilles, trois coffres, neuf adversaires puis Koro. Arrivée et chemins contrôlés en éditeur. Voyage en Play Mode avec portails de test et présence de Koro confirmés. Progression économique sans renforts, équilibrage du boss et reprise sur appareil à vérifier.

- [Rétention D1](../docs/TODO_RETENTION_D1.md), lots 0 à 3 validés le 31 décembre. First Journey = RareDig, témoins à 0 % par défaut. Interstitiels après 300 s actives et une victoire ordinaire, guidage à quatre pièces dont un torse, fouille Rare gratuite à Luma à partir du lendemain UTC du premier assemblage. Journal après le portail avec calendrier UTC à 5 pièces par jour de rang, missions et bestiaire. [Fonctionnement](../docs/TECHNICAL_DESIGN.md#première-expédition). Play Mode isolé avec dates et inventaire simulés, fouille sac plein, relecture, deux pertes totales et retrait de secours à J+4 contrôlés. Restent les tests Android réels et l’analyse des cohortes AppLovin et ByteBrew.

- [Difficulté de campagne](../docs/ARMY_V1.md#difficulté-de-campagne). Ossia à Ignis, 40 rencontres principales et 32 escortes, boss de 180 à 1 050 PV, puissance conseillée de 36 à 160. Fin des plafonds de dégâts et des durées minimales de combat. Ondes offensives, malus dans l’eau à Murka, brûlure d’Azrak. Les nouvelles pièces de terrain gagnent des statistiques selon leur monde dès Murka, avec identifiants persistants. Anciennes pièces conservées. En Play Mode isolé, contrôle des rencontres et relecture des cinq récompenses de boss. Trois squelettes communs battent Ossor mais perdent dans les quatre arènes suivantes. Campagne continue et téléphone à valider.

- Circulation des mondes 2 à 5. Conserver Luma sans obstacle supplémentaire et laisser Ignis intacte. Obstacles et collisions implantés dans les scènes additives avec `RouteAuthoring`. Captures Unity dans `Temp-dev/Level-design/Comparaison-Unity.html`. Plans avant/après dans `Temp-dev/Level-design/Plans-zones-02-05.html` et PNG locaux, hors Git. Deux gués à Murka, cours décalées à Khepra et double boucle forestière à Sylva. Sur les scènes sauvegardées, contrôle NavMesh isolé de 85 destinations et des quatre axes directs bloqués. Voir [le relevé](../docs/CONTROLE_CAMPAGNE.md).

- [Ignis](../docs/IGNIS.md) après Varko. Huit plateaux, six ponts libres, dernier pont à 50 pièces vers Azrak et sept flaques de lave. Douze fouilles, six coffres, Cendré et Garde infernal au labo, sortie vers le monde 7. [Brief](../docs/ZONE_06_BRIEF.md) et [originaux](../art-source/environments/infernal-lands/) archivés. Quatre générations Meshy ont consommé 120 crédits. En Play Mode isolé, reprise après cinq pièces, ouverture à 50, cinq ticks de brûlure et plafonds de soin contrôlés. Les deux résultats du ciblage ont été forcés pour vérifier le choix de cible. Équilibrage et téléphone à confirmer.

- [Combat](../docs/ARMY_V1.md). Avec des compagnons aptes au combat, chaque ennemi a 25 % de chances de cibler le joueur au premier coup de pelle réussi contre lui, une fois par engagement.

- **1.0.5 (code 7)** du 30 décembre. APK et AAB de publication générés via `python3 tools/build_android.py --build both --version 1.0.5`. Signatures vérifiées avec le même certificat. Rapport `Builds/Android/Monster-Digger-1.0.5-build7-20261230-025252-81899073/build-report.json`. Test sur appareil et publication par le propriétaire.

- Les nouvelles [pièces vidéo EPIC du labo](../docs/CREATURE_ASSEMBLY.md) rejoignent le sac à la fermeture de la table si elles restent libres. Si le sac est plein en comptant les pièces libres sur la table, la carte indique **+1 SLOT** et offre une place permanente. Les anciennes récompenses restent dans la réserve.

- Après plus de 30 minutes sans jouer, le [délai des interstitiels](../docs/TECHNICAL_DESIGN.md#monétisation-et-identité) repart de la reprise. Ponts et CRAFT après plus de 60 s, fouille et boss après 180 s. Une relance rapide conserve le délai, même avant la première publicité. Seuils et sauvegarde vérifiés dans Unity avec des horaires simulés.

- Dans Main, traverser la dalle **LEGENDARY** révèle la parcelle même avec le détecteur coupé. Avec le sac plein, la pièce reste au sol et affiche **FULL**. À portée, la case **FREE SLOT** annonce **LEGENDARY**. Une seule confirmation ajoute la place et y range la pièce dans le sac avant le dépôt au labo. En Play Mode, l’échec n’a rien accordé et la double confirmation n’a crédité qu’une place et une pièce. Vidéo réelle à vérifier sur appareil. [Fouille Legendary](../docs/EXPLORATION.md)

- [Sac et laboratoire](../docs/EXPLORATION.md#vérifications). Dépôt à l’entrée réelle au labo. Les pièces de terrain libres reviennent à la sortie et à la reprise des anciennes réserves. Dans Main isolée en Play Mode, sac 10/10 et tête laissée au sol près du labo, puis 4/10 après CRAFT à six pièces et 5/10 en prenant la tête. Avec quatre pièces, 6/10 puis 7/10. Reprise, achat des trois paliers avec deux places vidéo, puis fouille et collecte à 8/24 vérifiés.

- **FULL** apparaît au contact avec le sac plein et ouvre le sac au toucher. Une seule secousse de 0,18 s et un son par passage sur la pièce. La case vidéo affiche **FREE** puis **SLOT** sur deux lignes et une caméra centrée en dessous. En simulation, affichage raté sans gain et double confirmation pour une seule place. Le bonus persiste à la reprise. Vidéo réelle, rendu et tactile à valider sur téléphone. Inclus dans la 1.0.5.

- Après la 1.0.4, [ramassage des pièces de combat](../docs/ARMY_V1.md) près des cages EPIC. Ciblage tactile du pied de la pièce, portée de 1,50 m, placement sur zone praticable et signal FULL. À valider dans Main à droite d’une cage avec deux pièces proches, deux puis une place libre, dépôt et rechargement d’une sauvegarde 1.0.4. Inclus dans la 1.0.5.

- **1.0.4 (code 6)** du 29 décembre. APK et AAB signés générés avec succès via `python3 tools/build_android.py --build both --version 1.0.4`, rapport `Builds/Android/Monster-Digger-1.0.4-build6-20261229-201701-2fcd1ee9/build-report.json`. La production confirmée sur Google Play est la **1.0.3 (code 5)** du 26 décembre. Test sur appareil et publication par le propriétaire.

- Dans le sac et le labo, **CLOSE** à gauche (hauteur 135, texte centré) est aligné avec **CRAFT** à droite (216, tête de mort). Taille 68 pour les deux libellés. Au labo, CRAFT lance la réanimation et CLOSE ferme le montage. À vérifier dans Main avec la main du tutoriel, la pulsation et les deux rangées de cartes.

- Dans le [sac de Main](../docs/EXPLORATION.md#du-sac-au-laboratoire), **CLOSE** à gauche et **CRAFT** vert à droite sous le compteur de pièces distinctes. Dès la première pièce en zone sûre, CRAFT montre le labo et ramène la caméra au joueur. La flèche rebondit puis pointe vers le labo. ByteBrew reçoit `lab_preview` avec `source` et `parts`. À valider en jeu avec doublons, abandon, aperçu avant 6/6, tuto à 6/6 et arrivée au labo.

- Au nord-est de la tente du laboratoire dans Main, la [fouille LEGENDARY](../docs/EXPLORATION.md) propose une pièce aléatoire du catalogue à chaque nouvelle offre. La dalle **STAND TO DIG** reprend le fond violet, le cadre doré et l’icône vidéo des cages. À l’arrêt près de la parcelle, la fouille démarre sans appui. Avec une place libre et une vidéo prête, **STAY FOR VIDEO** déclenche une jauge de deux secondes avant la fouille. **WATCH VIDEO** permet une nouvelle tentative. En Play Mode, les 50 pièces du catalogue ont été atteintes par le tirage en Legendary. Le déplacement et l’arrêt sans appui sur l’offre ont déclenché la fouille, puis la sauvegarde isolée a restauré la même jambe de golem déterrée. L’attribution après une vraie vidéo reste à vérifier sur appareil.

- Boss enragés sous 25 % : rouge pulsé et attaques accélérées de 25 %. Les losanges de jauge alliés/ennemis sont retirés ; celui du joueur garde un contour noir. Modifications code et docs prêtes pour validation Unity. Aucun APK/AAB généré ; le build n’a pas été relancé.

- Dans Main, [fouille et sarcophage](../docs/EXPLORATION.md) partagent une file de présentation. Les [compagnons affectés au tombeau](../docs/ARMY_V1.md) peuvent rejoindre leur place sans se repousser. Le [laboratoire](../docs/CREATURE_ASSEMBLY.md) remet les pièces disponibles en tête après chaque pose ou retrait. À vérifier en Play Mode avec des gains simultanés, un sac plein, un départ en cours de présentation et un retour de pièce depuis la table.

- Dans le [laboratoire](../docs/CREATURE_ASSEMBLY.md), la croix et sa zone tactile ont doublé de taille. Le bouton se place en haut à droite de la zone sûre. Espacement avec le titre à vérifier dans Main.

- Le [HUD du laboratoire](../docs/CREATURE_ASSEMBLY.md) affiche huit cartes par page sur deux rangées de quatre. Aux pieds du monstre, le cadre de puissance sur fond noir à 50 % rebondit pendant 0,24 s à chaque changement de valeur. La main du premier montage suit tête → torse → bras → jambe → CRAFT. Rendu, rebond, glisser-déposer de la deuxième rangée et guidage à vérifier dans Main.

- La [jauge du fossoyeur](../docs/ARMY_V1.md#soin-et-réanimation) apparaît après une blessure et clignote dès 15 PV ou moins dans Main. Récupération hors combat de 3 PV/s jusqu’à 45 PV, ou 60 PV en zone sûre. Seuil, retour au combat et lisibilité sur appareil à vérifier.

- La [mini-carte de Luma](../docs/WORLD_MAP.md#boussole-et-trésors) affiche **SHOP** en doré, taille 30 avec contour noir de 0,50, dès que l’échoppe apparaît. Lisibilité à vérifier sur téléphone dans les deux tailles de la carte.

- Dans [Army](../docs/ARMY_V1.md#soin-et-réanimation), une fiche sous les vivants permet de parcourir les dix derniers morts. Le bandeau DEAD X/X chevauche le haut du portrait. Épée et puissance agrandies, bouton REVIVE vert élargi. Affichage et retour de vidéo à vérifier en jeu.

- Les [quatre arènes](../docs/ARMY_V1.md#fonctionnement) affichent la puissance de l’armée et la cible au format X / Y, avec EASY, NORMAL, HARD ou VERY HARD en dessous. Lisibilité à vérifier sur téléphone.

- Les [interstitiels](../docs/TECHNICAL_DESIGN.md#monétisation-et-identité) peuvent se déclencher après une fouille terminée ou un combat de boss (victoire, défaite ou retraite après engagement) dès 180 s sans pub plein écran. Avant la première pub, ce délai part du début de session. Les cinq ponts dans les deux sens et l’escorte après CRAFT exigent toujours plus de 60 s. Fermer une vidéo récompensée ou un interstitiel relance les deux délais. Seuils et retour de vidéo à valider sur appareil.

- Dans Main, les deux citrouilles à droite de la tente du laboratoire ont leurs halos dans `Halo tile -1 0` et leurs ombres de contact dans `Safe Ground -1 0`. Après déplacement, recaler les deux maillages séparément. Alignement contrôlé dans les données, rendu à vérifier en jeu.

- Le [fossoyeur](../docs/ARMY_V1.md#fonctionnement) frappe automatiquement à la pelle devant lui, même en mouvement. Portée 1,5 m, intervalle 2 s, dégâts de base 3, sans recul. Une cible à portée interrompt la fouille et la bloque entre les coups. Animation, impact et reprise des fouilles à vérifier en jeu.

- Les [quatre boss](../docs/ARMY_V1.md) donnent chacun une pièce **Legendary** à la victoire, y compris la couronne de Setek. Ramassage et reprise à vérifier en jeu.

- [Carte du monde](../docs/WORLD_MAP.md) dans Main. Les appuis sur la croix, CLOSE et TELEPORT sont isolés du glissement de la carte. Le bouton affiche IN COMBAT quand le combat bloque le voyage. Recette tactile à faire devant Frankenstein.

- Préparation **1.0.2 (code 4)** du 25 décembre avec la correction tactile de la carte. APK et AAB signés lancés avec `python3 tools/build_android.py --build both --version 1.0.2`. Suivre avec `python3 tools/build_android.py --resume`. Les fichiers de signature, EverMaker, MAX et ByteBrew ont été rapatriés via Git. La clé d’envoi et sa configuration sont suivies dans le dépôt.

- Google Play le 25 décembre 2026. Le propriétaire confirme que la **1.0.0 (code 2)** de nuit est en production dans 178 pays et régions. La mise à jour de jour vise **1.0.1 (code 3)**. [Captures Google Play de jour](../temp-dev/GooglePlay-1.0.1/) hors Git, 18 vues distinctes réparties en 30 JPEG, quatre aperçus et ZIP vérifié. Rendus en Play Mode dans GroundQA avec sauvegardes isolées, cadrages adaptés et quelques prises sans HUD. Sources dans `Temp-agent/Store101`. Le propriétaire réalise les tests sur téléphone et la publication.

- Reproduction publicitaire V2 dans la DA actuelle. Montage final de 27,30 s, version gameplay de 24,30 s, rushes et recette dans `temp-dev/MonsterDigger_UA_V2_NewDA/`. Tournage isolé dans `Temp-agent/UAV2NewDA` et la copie GroundQA. Deux fouilles et zoom du labo en prise continue, même hybride vérifié au combat, caméra sans vibration dans la capture et écran PLAY NOW recréé.


- [Mixage et vidéo](audio.md) mis à jour. Musique à −20 dB et autres sons à −10 dB par rapport aux réglages de départ, avec les curseurs existants. Nouvelle vidéo portrait de 27,3 s dans `temp-dev/V3.mp4`, montée sur le modèle de V2 avec des prises Unity de jour.


- [Jour fantastique et caméra](../docs/LIGHTING.md) dans Main et les quatre territoires additifs. Le profil Brototo conserve son chemin historique `CemeteryNight.asset`. Caméra en perspective à 48° et FOV 36°, couleurs renforcées sur les huit familles et contour à 1,8 en noir pour les compagnons et en rouge pour les ennemis. Les décors sont adoucis à l’import par `WorldTexturePalette`, avec des tons moyens éclaircis et des couleurs ravivées. La saturation des créatures reste légèrement réduite. Captures comparées et vidéo de la refonte dans `temp-dev/Daylight/` hors Git. Les anciens APK, AAB et visuels de boutique précèdent cette refonte. Recette sur téléphone en attente.

- Captures Google Play du 20 décembre 2026 dans `temp-dev/GooglePlay/` hors Git. Le ZIP contient 18 vues distinctes réparties en 30 JPEG numérotés (8 téléphone, 6 pliables, 8 par taille de tablette). Rendus Unity en Play Mode dans `Temp-agent/GroundQA`, avec sauvegardes isolées, cadrages adaptés et quelques prises sans HUD. Sources de capture dans `Temp-agent/Store`. Dimensions, poids et archive vérifiés. Aucune mise en ligne.

- [Sol Android](../docs/ZONE_02_BLOCKOUT.md) corrigé avec **Terrain Holes** dans Mobile_RPAsset. Sur téléphone, 12 vues fixes avec les cinq scènes chargées montrent les rives et les ponts sans débordement de la zone sûre. Captures dans `Temp-agent/GroundQA/photos/grid.jpg`. APK de contrôle séparé sans publicité, version 1.0.0 (code 2). Test joueur en attente. Les anciens APK et AAB signés du 17 décembre précèdent cette correction.

- [ByteBrew Android](../docs/TECHNICAL_DESIGN.md#suivi-bytebrew) suit exploration, laboratoire, combats, économie, pauses et pubs MAX. Guide local dans `temp-dev/ByteBrew.md`. Réception sur téléphone à vérifier. Icône fournie intégrée aux réglages Android. [Clé d’envoi chiffrée et deuxième poste](../docs/TECHNICAL_DESIGN.md#signature-android-sur-un-deuxième-poste). APK et AAB signés 1.0.0 (code 2) générés avec succès. Test téléphone à réaliser par le propriétaire. Les prises publicitaires et captures Play Store utilisent une copie de Main isolée sous Temp-agent et restent dans `temp-dev`, hors Git.

- Les [aperçus MAX](../docs/TECHNICAL_DESIGN.md#monétisation-et-identité) sont actifs en Play Mode hors enregistrement automatique.

- Dans Main, [Effacer la progression](../docs/EXPLORATION.md#réinitialiser-la-progression) réinitialise également l’économie. La commande arrête le Play Mode si la session est en cours.

- Le [marchand](../docs/MERCHANT_V1.md) signale les offres abordables en doré et vend directement les variantes affichées. Une vidéo rapporte 50 or. Les offres du [laboratoire](../docs/CREATURE_ASSEMBLY.md) sont EPIC et le montage reprend après deux secondes sur place après création.
- Deux [cellules EPIC](../docs/ARMY_V1.md#cellules-aux-entrées) par entrée des zones 2 à 5 proposent des compagnons contre vidéo. La dalle se remplit en deux secondes sans décompte chiffré. Recette effectuée avec les aperçus MAX de l’éditeur. Diffusion sur appareil à vérifier.

- EverMaker démarre automatiquement sur mobile. Les clés Android sont hors Git. Voir le [dossier technique](../docs/TECHNICAL_DESIGN.md#monétisation-et-identité). Les [boss](../docs/ARMY_V1.md) ont une jauge fixe dans le HUD et leur victoire déclenche la caméra de la porte. Les deux tombes de [Murka](../docs/MURKA.md) ont été déplacées avec leurs marqueurs.

- Les menus du bas se déploient depuis leur bouton et s’y replient. Le [sac](../docs/EXPLORATION.md) affiche quatre colonnes de pièces détourées et son compteur plein pulse à 142 %. Au [laboratoire](../docs/CREATURE_ASSEMBLY.md), la jambe opposée apparaît en gris clair sur les cartes disponibles et CRAFT a un contour noir. La [carte](../docs/WORLD_MAP.md) affiche le nom suivi du pourcentage et un bouton vert TELEPORT.

- Les [tombes collectives](../docs/ARMY_V1.md) prêtes à ouvrir brillent en doré à proximité. Le laboratoire, les compagnons, les tombes et les arènes utilisent la même épée pour la puissance. La silhouette de collecte est agrandie de 15 % avec une pulsation plus légère du membre sélectionné.

- La pièce ramassée et sa rareté sont centrées horizontalement. La rareté utilise une taille maximale de 165 et un contour noir de même épaisseur visuelle que précédemment. Les [repères des cartes](../docs/WORLD_MAP.md) ont grandi de 25 %. Le contour noir de l’alerte ennemie est réglé à 0,42.

- [Fouilles et rives](../docs/WORLD_POLISH.md) dans Main et les quatre scènes additives. Après régénération, relancer **Tools / Monster Digger / Bake trail finds and rocky shores**. Les 95 sites incluent 22 fouilles en forêt.

- La flèche jaune au sol pointe vers le laboratoire ou la première porte à 70 % d’opacité. Sa base se situe à 1,18 m du joueur et sa longueur varie de 0,80 à 0,98 m en pleine pulsation. La main du tutoriel utilise un contour noir commun au labo et à la carte. Les alertes de détection ont également un contour noir. Au labo, toucher une carte pose ou remplace la pièce. Le glisser-déposer reste disponible et toucher un membre sur le lit le rend à la réserve.

- Dans Main, **GameManager → Gravedigger Exploration → World Testing → Unlock All Gates** permet de tester les cinq passages et les voyages dans l’éditeur. Voir [carte](../docs/WORLD_MAP.md). Le [fantôme de Luma](../docs/WORLD_POLISH.md) donne deux pièces avec une minute de délai enregistrée dans le portefeuille. Les deux flèches du laboratoire utilisent des rectangles de 114 unités, indépendants du rebond tactile.

- [Laboratoire](../docs/CREATURE_ASSEMBLY.md) en vue rapprochée, cartes de rareté du sac, main de tutoriel et deux offres vidéo individuelles au maximum. Chaque carte donne le membre choisi et a son propre délai de dix minutes. Le [marchand](../docs/MERCHANT_V1.md) propose des membres épiques à 50 pièces et légendaires à 100 sur les cases au niveau maximal. La rareté apparaît sous le membre à la collecte. Le [menu Army](../docs/ARMY_V1.md#soin-et-réanimation) passe par FullscreenAds. Les unités Android sont configurées localement. Les unités iOS restent vides. Les soins à Luma rendent 100 % des PV maximaux en 120 s de jeu. Les [coffres](../docs/WORLD_MAP.md) sont solides et accessibles en solo.

- Les [quatre arènes](../docs/ARMY_V1.md) utilisent la présentation commune de LaboratoryController et les attaques de BossPulse. Le bouton de carte garde le voyage. La boussole en haut à gauche s’agrandit au toucher. Les découvertes passent par les identifiants persistants de carte.
- Chaque zone jouable contient trois coffres. Sept cercueils latéraux utilisent MonumentalTomb. Les nouveaux reçus commencent par `trails/`. Dans Unity, `ArenaAuthoring.Bake` réapplique les panneaux, le matériau des coffres, la cour de Murka et le catalogue Command puis appelle `TreasureAuthoring.Bake` pour les récompenses et les repères. Ces outils réécrivent les scènes enregistrées, à exécuter hors Play Mode sur des scènes sauvegardées.

- Main guide la première collecte vers six emplacements distincts, puis montre la table pendant 2,85 s. La silhouette de récolte indique la pièce et la rareté. Le laboratoire masque les monnaies et éclaire les électrodes quand la création est prête. Voir [armée et réanimation](../docs/ARMY_V1.md) et [boutique](../docs/MERCHANT_V1.md) pour les pouvoirs, le sac de 10 à 22 places et le plafond de 3 à 8 compagnons.

- [Fouilles et progression](../todo.md#rareté-des-fouilles). Les taux des douze mondes sont définis, les cinq premiers sont jouables. La zone sûre suit le monde 1 et garantit une rare ou mieux parmi les six premières fouilles terminées. Le marchand augmente le poids des rares avant le choix de famille. La priorité aux emplacements manquants préserve la rareté. Les variantes, y compris les peu communes, sont recréées à la lecture de la sauvegarde. Les paliers à partir de rare ajoutent chacun 1 de puissance et 2 PV. Taux et garantie après relance à valider dans Main.
- Ossor est entièrement squelette et inflige 9 dégâts. Murka ajoute trois patrouilleurs.

- HUD de Main avec quatre raccourcis en bas et paramètres TheStone à droite dans le menu du bas. Les zones 3 à 5 reprennent le panneau et le portrait de la zone 2 avec leur propre boss. Le reliquaire de Sylva utilise un matériau chêne sur le socle et le couvercle. Khepra reçoit 30 jarres 3D et 151 éléments de grès en bordure.

- `ArmyCombat.Spawn` partage une variante rouge de `CreatureOutline` entre les ennemis et les boss. Les 50 pièces et leurs accessoires emploient le masque `CreatureMask` pour séparer les silhouettes du décor, y compris sur le pont.

- Reprise de Sylva depuis eb203023. Scène et carte régénérées avec les deux atlas recréés. GUID de build corrigé. Contrôle Unity des panneaux, des références et du NavMesh, ratio 3,991×. Vidéo Play Mode avec trois compagnons dans Temp-agent/Sylva. Détail et distinction des essais antérieurs dans [SYLVA](../docs/SYLVA.md).

- [Sylva](../docs/SYLVA.md), cinquième territoire après Setek. NavMesh accessible de 7 578,31 m² contre 1 841,43 m² en Égypte (4,115× après ajout des rochers). Arbres et accessoires reconstruits, six fouilles à dominante Werewolf, dix rencontres, reliquaire, deux coffres et sortie de Varko vers le pont sécurisé. Traversées Play Mode avec 1, 3 et 6 compagnons, reprise après victoire et compilation des scripts Android vérifiées. Profilage appareil et validation humaine en attente.

- [Khepra](../docs/KHEPRA.md), quatrième territoire de 2 288 m², se rejoint depuis la porte en ruine de Murka. Six fouilles, huit rencontres, coffre, tombeau, oasis et Setek. Le couvercle seul utilise la texture Pharaoh Lid, dédiée à Khepra. Testé en Play Mode avec sauvegardes isolées. Mesures appareil et durée de jeu humaine en attente.

- Murka, le monde 3, prolonge le pont royal par une scène additive de
  1 790 m². Le reçu du Roi squelette ouvre le passage et la carte.
  Six nappes d’eau basse sont praticables par le joueur et les compagnons,
  avec ondulations, bulles et éclaboussures réduites. La première découverte de la porte de Khepra nécessite maintenant la victoire sur Frankenstein. Les sauvegardes ayant découvert la porte gardent leur accès. Six fouilles sèches, le boss et trois
  lieux de carte réutilisent les systèmes existants. La sauvegarde reprend
  à l’arrivée du marais. Les textures du sol ont un motif carré de 3,4 m.
  [Intégration et recette](../docs/MURKA.md)

- La finalisation du monde 2 utilise quatre comportements pour les rencontres
  ordinaires, un réveil depuis la terre et des positions de mêlée réparties
  autour des ennemis. Le crâne d’un ennemi est placé à gauche de sa barre de
  vie. Le remplissage part du bord gauche et découvre le fond gris à mesure
  que la vie baisse. Les deux sarcophages partagent le corps corrigé dans
  Blender avec un fond sous le rebord. La fouille conserve la surprise à la
  découverte et les étoiles à la réussite. Le fondu du décor réutilise le
  système d’occultation du cimetière. L’écriteau ZONE 2 est au-dessus de
  l’arche du pont. La suite de la recette en jeu est reprise par l’utilisateur.
  [Intégration et recette](../docs/ZONE_02_FINAL_POLISH.md)

- Les fouilles ne font plus surgir de ver, en zone sûre comme en combat.
  Les ressources 3D sont conservées. [Army V1](../docs/ARMY_V1.md)

- Interface du jeu exclusivement en anglais, quelle que soit la langue du
  téléphone. Utiliser CLOSE pour fermer et No creature pour la liste vide.

- La [carte](../docs/WORLD_MAP.md) affiche des noms propres communs aux langues,
  le bouton TRAVEL et les pourcentages en 62 et 56 avec contour noir.
  La fiche aligne le titre en taille 86 sur la barre de progression, indique
  « Safe Zone » pour Luma et masque les noms des boss.
  Les portraits de créatures restent en couleur dans le cadre AnatomyFrame
  du laboratoire, sur les îles et dans la fiche. Chaque boss a son dégradé
  réglable via Portrait Glow dans Resources/MonsterDigger/WorldMap.asset.
  Luma conserve son paysage sans cadre.
  Le bouton de recentrage en haut à gauche est retiré.
  Les étoiles des coffres et du tombeau sont retirées sans modifier les objectifs.
  Construire la carte active pour initialiser les CanvasRenderer TMP avant
  les contours des pourcentages, puis la masquer.
  Les prefabs sont vérifiés avant la mise en pause et une ouverture
  interrompue libère la pause. Recette Unity à faire.

- Main enregistre directement les icônes du sac, du filtre Tête
  (CategoryHead.png) et de la carte (Art/UI/WorldMap/ui/map.png).
  Les outils éditeur conservent les tailles de 115 et 108 pour les
  compagnons et la carte. Play conserve les sprites de la scène.
- Les compteurs du sac et des compagnons sont alignés en bas à droite,
  en blanc taille 36 avec un contour noir de 0,42, sans fond orange.
  La liste vide indique « No creature » dans toutes les langues.
  Les créatures actives sont listées avec leur portrait, leurs PV restants
  et maximum, Force et Speed. Les portraits sont agrandis de 30 % et les
  statistiques ont été réduites de 30 % après leur agrandissement. La fenêtre
  occupe 90 % de la hauteur sûre, fermeture comprise. La liste défile
  selon la place disponible. Total Force additionne la force des
  compagnons actifs, blessés compris. Un appui hors des fenêtres du HUD
  ou du catalogue ferme le menu. La carte reste en plein écran.
  Les fenêtres du HUD, la carte et la boutique conservent leur croix et
  ajoutent un bouton de fermeture en bas. Recette sur mobile à faire.
- Sac dans Main. L’icône Backpack est commune au HUD, aux quêtes et au
  marchand. BagView affiche les illustrations existantes à 133 % de leur
  taille précédente, sur des cases blanches ou gris clair. Les liserés sont
  épais de 12 unités UI et reflètent la rareté des définitions de pièce.
  Ils sont gris neutre pour Common, verts pour Uncommon, bleus pour Rare
  et violets pour Epic.
  Chaque pièce conserve sa corbeille TheStone.
  Le schéma 7 de cemetery-finds conserve la position et le temps de jeu
  restant sur 120 s. Seules les 30 dernières secondes sont affichées
  au-dessus des pièces jetées. Sortir du rayon de ramassage puis revenir avec une
  place libre. Une pièce expirée ne régénère pas sa fouille ou sa récompense.
  Recette Unity à faire sur les capacités 6, 8 et 10, les doublons, la pause,
  la reprise et l’expiration.

- Dans Main sur mobile, ConnectionPopup vérifie la connexion à brototo.fr
  au lancement, à la reprise, au changement de réseau et toutes les 30 s.
  Deux échecs déclenchent la pause et la fenêtre GUI-TheStone. Réessayer
  ou revenir dans l’application relance le contrôle. Recette mobile à faire,
  y compris en laboratoire et avec une boutique ouverte.
- Projet Monster Digger sous Unity 6000.5.3f1, URP et portrait.
- La zone 2 utilise le nouveau mausolée Meshy et une composition naturelle.
  La mort validée du Roi ouvre durablement le portail à deux battants via
  le reçu de combat existant. La barrière au bout du pont vers Murka reste
  en place pendant le chargement du marais et disparaît quand le sol est prêt.
  La recomposition du cimetière dessine une allée principale, quatre branches
  vers des lieux précis et une falaise irrégulière sur un plateau de 1 988,14 u².
  Les deux raccords de pont et les emplacements de gameplay sont conservés.
  Les cinq braseros ont une flamme violette animée en une passe URP
  transparente, validée par l’utilisateur.
  Les quads des flammes sont placés hors des hiérarchies QuickOutline.
  Le bundle du prefab compile pour Android OpenGLES3.
  Les statues ont des orientations fixes. Le guerrier de la place funéraire
  est à 182°. L’ange de la zone sûre a été ajusté par l’utilisateur.
  La pose de garde et la frappe du Roi gardent ses avant-bras devant lui
  en orientant les segments du rig dans le repère du corps.
  [Mausolée](../docs/ROYAL_MAUSOLEUM.md) ·
  [Composition et recette](../docs/ZONE_02_NATURAL_LEVEL_DESIGN.md)
- Le coffre gardé de la zone 2 est indépendant de l’arrivée du marchand. Le coffre
  fournit 75 or. Détecteur, pelle, sac, bottes et rareté utilisent les niveaux
  du portefeuille Brototo au schéma 4. Le commandement attend une sélection
  d’armée active. L’échoppe reprend la palette du laboratoire et le gobelin
  utilise le rig Auto-Rig Pro et les trois prises Mixamo fournies. Le vendeur
  se tient devant l’échoppe à l’échelle 0,67, éclairé par un point chaud local.
  Les panneaux dorés SHOP et LABO font face à la caméra. LABO est placé juste au-dessus du toit.
  Toucher SHOP a le même effet que toucher l’échoppe.
  La boutique s’ouvre à 1,15 m du gobelin. Après CLOSE, toucher le vendeur ou
  l’échoppe la rouvre. De loin, le toucher dirige le joueur au comptoir.
  Le cadrage couvre 3,06 m de hauteur pour montrer l’échoppe
  et le gobelin en pied au-dessus de la grille du sac (3 × 2),
  sans objets 3D ni croix. L’or et les diamants restent en place, avec des
  chiffres de la taille du compteur du sac. Prix par article et achat via BUY
  après déblocage. Cette révision reste à valider en jeu.
  Avant cette révision, la recette Play Mode et la compilation des scripts Android
  standard et EverMaker sont passées. La recette sur téléphone reste ouverte.
  Les 17 fichiers source du marchand ont été archivés et vérifiés par SHA-256.
  Les exports Meshy d’origine sont classés avec les manifestes de
  [l’échoppe](../art-exports/meshy/merchant-stall/manifest.json) et du
  [gobelin](../art-exports/meshy/merchant-goblin/manifest.json).
  [Production et recette du marchand](../docs/MERCHANT_V1.md)
- Hotfix du sol de la zone sûre. La découpe du Terrain utilise une grille
  de 1 024 cellules par axe et le contour commun à la falaise et au support
  physique. Le rebord soutient les clôtures existantes. Le pont conserve
  son tablier texturé, avec un fond de platelage et des rives jointives.
  Les décors du pont nord et de l’amorce du marais utilisent chacun une
  échelle uniforme dérivée de leur longueur existante.
  Les fouilles excluent le tablier et le vide. Des pierres irrégulières
  habillent le rebord extérieur de la zone sûre, avec le matériau des
  rochers existants et sans collider. [Diagnostic et recette](../docs/CEMETERY_GROUND_HOTFIX.md)
- L’itération 02 du cimetière organise sept secteurs et ajoute l’arène royale
  ouverte, la statue, les braseros et l’arbre. Le lot Meshy a utilisé
  50 crédits. L’entrée attribue 8 pièces dès la première victoire.
  Le coffre royal accorde 38 pièces et un crâne couronné sur le rig commun.
  Le nouveau schéma 6 restaure le territoire au point d’arrivée après
  préchargement. Le mausolée utilise une échelle uniforme, avec un accès
  sans marches et une arène dégagée. Trois créatures équipées ont vaincu le Roi et ouvert le tombeau massif à 40 de puissance.
  [Cahier des charges](../docs/ZONE_02_ITERATION_02_BRIEF.md) · [Bilan Unity](../docs/ZONE_02_ITERATION_02.md)
- Le cimetière abandonné occupe un plateau additif de 1 982,5 unités².
  Main conserve le laboratoire et les services. Le préchargement commence
  à 13 unités de la rive. Le pont nord a un tablier Meshy texturé, au-dessus
  d’un fond violet à deux couches de parallaxe. Les ouvertures est, ouest
  et sud de la zone sûre sont des murets avec grille.
- La zone 02 contient six rencontres, le coffre gardé à 24 pièces d’or,
  les fouilles équipées, le tombeau collectif déplacé, le mausolée et le
  parvis du Roi. Les guerriers et brigands utilisent douze pièces sur le
  Humanoid Auto-Rig Pro commun. Les modèles du mausolée et de trois
  accessoires complémentaires ont consommé 60 crédits Meshy.
- Play Mode avec une sauvegarde isolée de schéma 4. Deux compagnons ont
  traversé et sont revenus par le pont. Le coffre s’est rouvert sur son
  reçu après rechargement, sans recréditer l’or. Trois prises de Gameplay
  Recorder documentent la traversée au tap, le premier combat et le
  mausolée. L’APK Android de test mesure 95,69 Mo. La recette sur téléphone,
  les compositions du boss et le parcours complet restent à valider.
  [Cahier des charges](../docs/ZONE_02_BRIEF.md) · [Plan et recette](../docs/ZONE_02_BLOCKOUT.md)
- Dans `Main`, toucher brièvement le sol fixe une destination pour le
  fossoyeur. Le NavMesh Unity utilise les collisions du cimetière et l’état
  des grilles. Un repère doré confirme la cible et une croix rouge signale
  un point inaccessible. Le joystick et le clavier reprennent la main.
  La recette tactile reste à faire. [Commandes et recette](../docs/DEV_HANDOFF.md#sol-de-la-scène-principale)
- La carte du monde de Main assemble huit miniatures, sept liaisons et
  des brouillards indépendants. Le portail nord commande l’ouverture du
  cimetière abandonné et son animation dans la carte. Les découvertes et
  récompenses utilisent la sauvegarde Brototo au schéma 6. Les sources
  de la carte sont classées dans [art-source/interface/world-map](../art-source/interface/world-map/).
  [Carte du monde](../docs/WORLD_MAP.md)
- Les 12 FBX reçus sont classés dans `Assets/MonsterDigger/Art/Creatures/Animations`.
  L’escorte sélectionne sa démarche selon les jambes et le torse, sa
  locomotion basse selon ses appuis et sa réaction d’arrivée selon la tête.
  [Démarche des créatures](../docs/CREATURE_ASSEMBLY.md#démarche-des-créatures-assemblées)
- Le guidage du tutoriel utilise la nouvelle flèche dorée à crâne, archivée
  dans `art-source/environments/cemetery/2d/world-polish/`.
- À l’extraction, la pièce anatomique monte dans le tiers supérieur de
  l’écran et atteint trois fois sa taille de révélation précédente. Elle
  reste présentée deux secondes devant un bandeau noir à 50 % qui entre
  par la gauche et sort par la droite. Repartir ferme la présentation et
  ramasse immédiatement la pièce si elle est à portée et que le sac a de la place.
- Le Polish V5 suit les obstacles du cimetière depuis la caméra jusqu’au
  fossoyeur, au trou et à la pièce en mouvement. Il simplifie le laboratoire,
  signale la première livraison avec une flèche dorée et réutilise l’atlas de
  sol pour les bordures. La scène conserve les 33 positions de fouille.
  Le parcours vierge enregistré atteint le premier objet à 5,75 s et
  l’exploration accompagnée à 62,75 s. Le rechargement du compagnon,
  la compilation Android et les charges fixes dans l’éditeur sont vérifiés.
  La recette sur téléphone reste ouverte. [Bilan V5](../docs/POLISH_V5.md)
- Les sources 2D reçues dans `temp-dev` sont classées dans les dossiers
  [interface du laboratoire](../art-source/environments/laboratory/interface/polish-v5/),
  [cadrages](../art-source/environments/laboratory/framing/) et
  [sol du cimetière](../art-source/environments/cemetery/2d/world-polish/).
  Les deux vues de l’arbre étaient identiques aux références
  [déjà classées](../art-source/environments/cemetery/props/decorated-tree/).
- Army V1 raccorde l’armée anatomique, le portail nord et le combat de terrain
  dans les deux premiers secteurs. Les huit icônes de remplacement sont dans
  [art-source/interface/army-v1](../art-source/interface/army-v1/).
  La couronne et le ver sont sortis de Meshy, puis passés dans Blender.
  Les quatre références 3D restantes sont classées avec le lot Meshy. Les
  contrôles Unity couvrent le premier combat, deux créations, la récupération
  gratuite et la reprise. Au demi-tour du test à 20 créatures, 17 ont franchi
  le portail. La recette tactile et les performances sur mobile restent ouvertes.
  [Bilan Army V1](../docs/ARMY_V1.md)
- Le Polish V4 corrige l’émission des lanternes et rééquilibre la directionnelle
  nocturne. La réanimation passe par une pose basse et une descente visible,
  puis le dernier monstre accompagne le fossoyeur. Le stock illimité de
  développement est désactivé dans `Main`. L’audit et les résultats de recette
  figurent dans [Polish V4](../docs/POLISH_V4.md).
- La Momie, le Golem, le Démon et le Loup-garou à deux yeux sont assemblables
  dans `Main`. Le catalogue compte 36 pièces et les 24 nouvelles fouilles
  sont dans le secteur de départ. La marche de sortie limite la rotation
  horizontale des pieds après retargeting. [Assemblage des créatures](../docs/CREATURE_ASSEMBLY.md#quatre-familles-supplémentaires)
- Le Polish V3 reprend la réanimation en six phases, les décharges JMO des
  grandes bobines vers le torse, la révélation anatomique cadrée et le
  liquide animé du laboratoire. `Main` utilise des compositions modulaires
  pour l’arbre hanté, la tombe monumentale, l’enclos et les abords de
  l’entrée. Le bilan décrit les assets, les captures et le périmètre des
  mesures. [Polish V3](../docs/POLISH_V3.md)
- La finition V2 de `Main` comprend la ponctuelle chaude du fossoyeur,
  les silhouettes d’arbres atténuées seulement en cas d’occlusion,
  la variation des pavés et les amas de terre synchronisés. Le laboratoire
  utilise les cadres peints fournis, une lumière chaude de table et le
  piédestal de réanimation. La validation consomme les réservations et
  enregistre la créature dans le snapshot avant les VFX. Les sauvegardes
  de version 1 et 2 restent lisibles. [Finition V2](../docs/POLISH_V2.md)
- La finition du cimetière ajoute des compositions modulaires, des ombres de
  contact peintes, des halos resserrés et trois fantômes décoratifs. La boucle
  d’excavation utilise un marqueur doré peint, trois états de terrain synchronisés
  avec la pelle et la vraie pièce anatomique à la révélation. Le dépôt après
  déplacement et sept excavations successives ont été contrôlés en Play Mode.
  Le comparatif, la vidéo Brototo et les journaux sont dans `Temp-agent/WorldPolish`.
  [Finition du cimetière et mesures](../docs/WORLD_POLISH.md)
- Le prefab **Revival Control** contient un piédestal et un capuchon distinct
  avec un éclair en relief. L’arc fixe entre les sphères a été retiré dans
  Blender. La source du Loup-garou à deux yeux est sous
  `art-exports/meshy/werewolf-two-eyes`.
  JMO Cartoon FX Remaster est disponible dans le projet.
- `Main` est la scène de démarrage du build. Son HUD d’exploration utilise
  les prefabs natifs GUI-TheStone avec quêtes, compteurs d’or et de diamants
  superposés, réglages et quatre raccourcis ronds imagés sur une barre
  plein écran à 50 % d’opacité. Le joystick reprend
  aussi le prefab natif du kit, avec sa base à 40 % d’opacité et son repère
  doré à 100 %. L’inventaire affiche les os, crânes
  et crânes rares collectés. Les pages monstres, combat et compétences
  indiquent un verrou tant que leurs systèmes ne sont pas raccordés.
  Le HUD gère ses menus. Son instance de Popup_Settings retire le
  contrôleur de démonstration PanelTheStone pour éviter les références vides.
- Deux musiques alternent dans `Main` via le mixer Brototo. Le recorder
  est configuré sur `GameManager` avec audio et main de toucher. La
  boucle d’exploration a été enregistrée en Play Mode. L’export MP4
  contient les pistes vidéo et audio. [Audio et enregistrement](audio.md)
- La scène `Assets/MonsterDigger/Scenes/Foundation.unity` exerce le socle réutilisé.
- La scène `Assets/MonsterDigger/Scenes/Main.unity` contient la carte du
  cimetière en trois secteurs. Le départ est compact, les deux extensions
  sont fermées par leurs groupes de grilles. Le calcul des traversées sur la
  carte ouverte donne environ 60 à 61 secondes en sprint. Le fossoyeur utilise
  le joystick Brototo, les commandes clavier d’éditeur et le suivi caméra.
  Le déplacement reste sur un plan horizontal, gravité désactivée.
  Le suivi utilise l’offset de `Main Camera` au démarrage. Le champ de
  vision réglé reste la base du zoom de creusage. Le bouton **Keep framing
  after Play** dans **Player Camera Follow** reporte les réglages du test
  en mode édition pour pouvoir les enregistrer dans la scène.
  Les enceintes, leurs neuf ouvertures, les poteaux et les murets décoratifs
  ont été réimplantés à partir des gabarits resserrés par l’utilisateur.
  Les neuf portails ont chacun deux vantaux Meshy en miroir autour de
  charnières indépendantes et un cadenas à crâne Meshy au centre.
  [Carte du cimetière](../docs/CEMETERY_MAP.md) ·
  [Reprise du sol](../docs/DEV_HANDOFF.md#sol-de-la-scène-principale) ·
  [Référence de composition](../art-source/environments/cemetery/2d/ground-composition-reference.png)
- `Main` contient la détection automatique, 33 sites d’excavation, les
  deux outils Meshy, le sac de six objets et le dépôt à la terrasse du
  laboratoire. Cinq réactions du fossoyeur accompagnent les événements,
  avec des pictogrammes agrandis à 2,5 fois leur taille précédente et
  légèrement rehaussés au-dessus de sa tête.
  Les états des trouvailles sont sauvegardés avec Brototo. Les contrôles
  de la boucle ont été réalisés en mode édition.
  Les trous utilisent les cinq sprites selon la couche dominante du sol.
  Le radar porte à 1,93 unité. Le menu du composant **Gravedigger Exploration**
  sur **GameManager** efface cette progression.
  En mode édition, `Main` affiche la pose de prise de la pelle réglée par
  l’utilisateur. En jeu, elle sert de départ à trois coups d’une seconde,
  avec prise à deux mains, impact et projection de terre vers l’avant.
  [Détection et excavation](../docs/EXPLORATION.md)
- Le laboratoire jouable remplace le cube de repère sur la terrasse de `Main`.
  Le pavillon Meshy contient 14 408 triangles. La table inclinée validée, la
  capsule et la bobine Tesla sont partagées par l’exploration et la caméra
  de prévisualisation `Assembly View`. L’auvent se masque à l’intérieur.
  Les trois vues source sont classées dans
  [la structure du laboratoire](../art-source/environments/laboratory/structure).
  [Production du laboratoire](../docs/PRODUCTION_3D.md#laboratoire-dexploration)
- La première pierre tombale classique est placée dans `Main`, sur la lisière
  droite de l’allée. Maillage Meshy décimé à 1 200 triangles, albédo Unity 1K,
  QuickOutline à `1.5` et collision latérale.
  [Production de la pierre tombale](../art-exports/meshy/classic-tombstone/README.md)
- Les 14 accessoires du lot Meshy du cimetière sont intégrés sous
  `Assets/MonsterDigger/Art/Cemetery/Props/`, avec albédo 1K, QuickOutline à
  `1.5` et 1 200 triangles au plus. La grille utilise le
  [panneau corrigé](../art-exports/meshy/iron-fence-panel/README.md).
  Les sources Meshy et les résultats du lot restent dans `art-exports/meshy/`.
  [Procédure du lot](../docs/PRODUCTION_3D.md#lot-séquentiel-du-cimetière)
- Brototo héberge le joystick, la locomotion, les animations, le portefeuille,
  les réglages, le Daily Reward et l’adaptateur de publicités existant.
- Voir la [configuration Android locale](../docs/TECHNICAL_DESIGN.md#monétisation-et-identité) pour EverMaker.
- La [recette](../docs/DEV_HANDOFF.md), le [pipeline 3D](../docs/PRODUCTION_3D.md)
  et l’[inventaire du transfert](../docs/TECHNICAL_DESIGN.md) décrivent la base.
- Compilation Unity et Android Player réussie. Recette Play Mode réussie pour
  l’entrée, le moteur, les fenêtres, le portefeuille, la sauvegarde et MAX local.
- Pipeline ARP → FBX → Avatar Humanoid validé sur un modèle historique. Accès
  Meshy et téléchargement multivue confirmés. Contrôle physique sur mobile à faire.
- Direction artistique validée. Cartoon gothique de jour, contours sombres,
  textures peintes, électricité violette et énergie surnaturelle verte.
  Les 39 images et les deux briefs d’origine sont classés dans `art-source/`.
  Les contours noirs proviennent du maillage ou de son rendu. La texture de
  couleur reste sans contours. Le fossoyeur a un seul visage, à l’avant.
  Les quinze références ajoutées décrivent des modèles distincts du cimetière.
  La [charte](../docs/ART_DIRECTION.md) fixe aussi les règles du laboratoire
  en vue exploration et assemblage. Les vues divergentes sont à harmoniser
  avant une production multivue.
- Le fossoyeur Meshy/Auto-Rig Pro est intégré au prefab joueur de Foundation.
  Le sourire et les crocs sont encrés sur un sous-maillage skinné. QuickOutline
  trace la silhouette à partir du modèle avec une épaisseur de `1.5`, référence
  du fossoyeur et des décors. Le rendu mobile reste à valider.
  [Production du fossoyeur](../art-exports/meshy/gravedigger/README.md)
- Le prefab du fossoyeur corrige le pivot horizontal des bottes à la marche
  et à la course après le retargeting Humanoid. La correction a été vérifiée
  sur 216 poses de marche, de course et de mélange dans Unity.
- Le volet créatures du lot 1 a démarré. Les sources Meshy **Skeleton** et
  **Frankenstein** sont validées par l’utilisateur. Les douze pièces, leurs
  définitions et leurs icônes sont importées sur le rig Humanoid commun
  dans `Assets/MonsterDigger/Art/Creatures`. L’import vérifie les matrices,
  les poids et cinq compositions sur un clip de marche.
  Le laboratoire dans `Main` dépose l’anatomie du sac, approche la caméra
  et monte les pièces sur le lit avec l’interface GUI-TheStone. Le brouillon
  se restaure depuis la sauvegarde du cimetière au schéma 2. La case
  **Unlimited Assembly Parts** sur **GameManager > Gravedigger Exploration**
  donne accès à tout le catalogue dans un brouillon de test temporaire.
  Six silhouettes en perspective sur la table guident les onglets, le dépôt
  et le remplacement, avec un atlas et un matériau Unlit partagés. La boucle
  d’assemblage a été vérifiée en Play Mode en portrait. La réanimation et
  la capture de la boucle complète sont détaillées dans les bilans de
  polish. La recette tactile sur téléphone reste à faire.
  [Assemblage et réanimation](../docs/CREATURE_ASSEMBLY.md)
- Les influences Auto-Rig Pro hors chaîne sont filtrées après découpe pour
  les familles modulaires. La jambe de Frankenstein avait des poids de
  pouce avant la découpe. Unity vérifie les palettes, bind poses et arêtes
  déformées. Le laboratoire reprend les cadres GUI-TheStone violets,
  des catégories illustrées, des jauges segmentées et un éclairage
  émissif local. Le bouton CRAFT annonce une composition valide.
