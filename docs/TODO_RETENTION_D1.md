# Creatures Digger · Plan de travail pour le retour à J+1

**Lots 0 à 3 validés le 31 décembre 2026.** La mesure locale et le parcours
de jeu sont intégrés dans Unity. Les cases ouvertes recensent notamment les
vérifications qui exigent un appareil ou des données réelles. Le calendrier du
lot 4 reste désactivé et le lot 5 reste en attente.

## État de la livraison

- Dans Main, GravediggerExploration expose First Journey et Control Percent.
  RareDig, réglage par défaut, inclut les lots 1 à 3. Par défaut toutes les
  nouvelles installations reçoivent ce parcours. Pour isoler le lot 1 lors
  d’une expérimentation, sélectionner Protected et régler le pourcentage de
  témoins avant la première ouverture. Les installations déjà affectées gardent
  leur groupe. Une comparaison avant/après de la version complète ne permet pas
  d’attribuer une évolution à une seule fonctionnalité.
- Le retour à J+1 est ancré au premier assemblage pour la récompense et au
  premier lancement observé pour la mesure. L’heure de référence est minuit UTC.
  Un joueur qui crée son monstre à J+2 débloque la fouille à J+3.
- En Play Mode isolé, le premier assemblage de quatre pièces a créé une promesse
  de torse Rare. La fouille s’est révélée à Luma le jour simulé suivant. Avec
  une seule place déjà occupée, la pièce déterrée est restée au sol avec FULL.
  Après relecture, une extension du sac a permis le ramassage automatique puis
  une nouvelle relecture a confirmé la présence dans le sac.
- Deux pertes totales consécutives ont rendu les quatre sources de départ
  réutilisables. Le second assemblage a utilisé le même sol sans publicité
  ni achat. Après un recul d’horloge puis un retour simulé à J+4 sans terrain
  consommé, le retrait de secours près du labo a résisté à une nouvelle
  demande puis au rechargement. Le contrôle a aussi vérifié l’absence
  de protection et d’aide supplémentaire dans le groupe témoin.
- Les contrôles de délai ont exercé 299, 300 et 301 secondes, l’absence de
  victoire, une victoire simulée et une pause de 31 minutes. Pas de publicité
  réseau réelle dans ces contrôles.
- Rendus portrait de contrôle en 540 × 960 dans `Temp-dev/Retention-D1`.
  La reprise simulée à J+1 a produit app_resume puis un seul play_day pour
  deux actions successives. Ces observations concernent le journal Unity.
- Données de production encore requises pour le lot 0. Le tableau de mesure
  ci-dessous reste volontairement vide en attendant les exports. Aucun accès
  au compte AppLovin ni au compte ByteBrew n’était disponible dans la session.

| Jour UTC | Version et groupe | Installations éligibles | Retours J+1 | D1 | Action à J+1 | Premier CRAFT | Première victoire | Pertes avant sortie |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| À renseigner | Android | — | — | — | — | — | — | — |

Dans ByteBrew, isoler la version et la variante avec `cohort=new`. Comparer les
joueurs uniques du premier lancement à ceux revenus le jour suivant. Pour la
mesure jouable, rechercher `play_day` avec `day_index=1`. Une session qui traverse
minuit produit potentiellement une action sans réouverture. Segmenter ensuite
`expedition_preview`, `expedition_ready`, `expedition_dug` et
`expedition_collected`. La récupération de secours près du labo saute l’étape
de fouille et porte `source=lab` sur l’événement de disponibilité.

## Hypothèses de départ

Je recommande de commencer par la mesure et la protection du premier compagnon,
puis de tester une découverte qui attend le joueur le lendemain. Pouvoir jouer
avec sa première création avant toute interruption et savoir quelle pièce
retrouver demain sont les deux hypothèses prioritaires.

Le D1 de 0 % est le signal rapporté par le propriétaire. L’extrait précédent
montrait 26 installations de Creatures Digger et un revenu par installation de
0,047 $ à J+1. Ce montant ne donne pas le pourcentage de retours. Le 13,4 %
de l’en-tête agrège plusieurs applications. Les dates, filtres et effectifs
du nouveau 0 % restent à confirmer. Si 26 installations étaient toutes éligibles,
un seul retour représenterait 3,85 points. Aucun de ces chiffres ne permet
d’attribuer les départs aux publicités ou à la difficulté.

## Lot 0 · Établir la mesure et chercher les blocages

**Priorité immédiate.** Faire cette passe avant de comparer deux versions.

- [x] Instrumenter le premier jour joué, le groupe, la version, le temps du
  lancement, la première victoire et les blocages réseau. Voir le
  [détail technique](TECHNICAL_DESIGN.md#suivi-bytebrew).

- [ ] Exporter les cohortes Android de Creatures Digger et isoler la version
  publiée, le pays et la source d’acquisition quand ils sont disponibles.
  Noter pour chaque jour les installations éligibles, les retours, la définition
  du jour et le fuseau. Écarter les jours incomplets et les appareils de recette.
  Ne pas mélanger le rééquilibrage local avec les données de la version déjà publiée.
- [ ] Vérifier sur Android, données neuves, que le premier lancement puis une
  reprise le lendemain remontent. Tester une reprise en mémoire et une relance
  après arrêt du processus. Contrôler séparément le tableau AppLovin et les
  événements ByteBrew, en respectant les choix de consentement. Un retour de
  vidéo et une deuxième ouverture le même jour ne constituent pas un D1.
- [ ] Pour la mesure interne, compter les installations distinctes avec activité
  à J+1 UTC parmi les installations de J dont J+1 est terminé. Suivre en parallèle
  le retour avec action jouable (déplacement, fouille ou assemblage). Utiliser
  les cohortes de l’outil et agréger les effectifs avant de calculer le taux.
  Documenter les différences si le tableau externe utilise une autre fenêtre.
- [ ] Reconstituer le parcours dans GameplayAnalytics avec les événements existants.
  Calculer les joueurs uniques ayant atteint chaque étape, le temps médian et le
  90e percentile parmi ceux qui l’atteignent. Distinguer une première visite du
  retour sur les lieux. `active_s` est cumulatif et plafonné à 10 800 secondes.
  Pour la durée de session, ajouter un compteur distinct si nécessaire.
- [ ] Vérifier en priorité les crashs, blocages au lancement et reprises après
  vidéo. ConnectionPopup suspend les commandes après deux échecs de connexion
  à un même serveur. Tester Wi-Fi instable, changement Wi-Fi/4G, serveur
  inaccessible et rétablissement du réseau. Mesurer l’apparition du blocage,
  sa durée et les reprises avant de proposer un changement de politique réseau.

| Étape | Événements actuels | Investigation si les joueurs décrochent |
|---|---|---|
| Prise en main | game_start, movement_started | Chargement, connexion, joystick, pause |
| Première pièce | dig_complete, part_collected | Portée de détection, attente, ramassage |
| Premier corps | lab_preview, assembly_changed, monster_created | Torse manquant, glisser-déposer, bouton CRAFT |
| Première victoire | zone_enter, combat_start, combat_end | Portail, puissance, perte du premier compagnon |
| Après une publicité | ad_offer, ad_closed, ad_followup, app_resume | Placement, reprise du contrôle, récompense |
| Après une perte | monster_lost, player_defeated, monster_recovered | Retour au labo et possibilité de reconstruire |

- [ ] Contrôler les noms réellement envoyés, notamment les étapes dynamiques
  des annonces. Ajouter seulement les événements manquants, avec version,
  variante et zone, sans identifiant personnel. Une absence de `ad_followup`
  signifie que les dix secondes au premier plan n’ont pas été observées.
  Elle ne prouve pas une désinstallation.

**Livrable** — tableau de départ avec effectifs, version, D1, premier compagnon,
première victoire, départs après pub et après perte. Si un blocage est reproduit,
le traiter avant de lancer une expérience de rétention.

## Lot 1 · Laisser le joueur utiliser sa première créature

**Hypothèse** — l’interruption la plus coûteuse pourrait arriver au moment où
le joueur attend de voir ce qu’il vient de fabriquer.

- [ ] Comparer la version témoin à une variante qui protège le premier CRAFT,
  le premier franchissement et le premier combat. Supprimer toute demande
  d’interstitiel avant la première victoire ordinaire et les cinq premières
  minutes actives cumulées. Les deux conditions doivent être satisfaites.
- [x] Centraliser cette décision dans la chaîne de LaboratoryController et
  GravediggerExploration. Aujourd’hui ReceiveArrival propose une publicité
  avant le délai de 2,45 s du premier portail. Les ponts et CRAFT sont
  éligibles après 60 s et les fouilles et fins de combat de boss après 180 s.
- [x] Conserver le délai après une pause de plus de 30 minutes. Ne jamais
  mettre en attente une annonce refusée pour la rejouer au déverrouillage.
  Garder les vidéos volontaires disponibles. Ne pas déclencher deux formats
  sur la même interaction.
- [x] Déduire la première victoire des reçus existants et la mémoriser si
  nécessaire. Vérifier les anciennes sauvegardes, les nouvelles installations,
  une fermeture après CRAFT, une vidéo annulée et un SDK indisponible.
- [ ] Contrôler les limites à 299, 300 et 301 secondes, avant et après victoire.
  Vérifier la réouverture du portail, le premier combat et la reprise du joystick.

**Mesure** — part des nouveaux joueurs qui passent de la création à la victoire,
D1, revenu publicitaire cumulé par installation à J+3, puis J+7. Contrôler
aussi les impressions par joueur et la part de vidéos volontaires.

## Lot 2 · Relier chaque action au prochain objectif

**Hypothèse** — un joueur qui sait quoi faire après une fouille ou une défaite
a davantage de chances de terminer sa première boucle.

- [x] Réutiliser WorldMapProgress, les aides de retour à Luma et les cartes du
  laboratoire. Un seul objectif visible. Priorité au secours, puis au sac plein,
  au torse manquant, au premier assemblage et à la première victoire.
- [x] Adapter le texte aux règles réelles. Un torse et quatre pièces au total
  suffisent à la réanimation. Vérifier le brouillon, les pièces libres et celles
  transportées. Ne pas présenter six pièces comme une obligation.
- [x] Après le premier CRAFT, indiquer le chemin vers l’adversaire d’entrée
  d’Ossia. Avant le boss, montrer la puissance actuelle et un moyen gratuit
  d’améliorer l’équipe. Utiliser uniquement des objectifs encore accessibles.
- [ ] Après une perte totale, vérifier que les fouilles renouvelées permettent
  de remonter une équipe. Tester une deuxième perte, sans pièce d’or, sans
  vidéo et sac plein. En cas de blocage réel, proposer un secours ciblé avant
  de créer une nouvelle source permanente de pièces.
- [x] Recalculer l’aide après relance depuis la progression sauvegardée. Masquer
  pendant les combats, le labo, les annonces et les transitions de caméra.
  Aucun nouvel obstacle ou bâtiment à Luma.

**Mesure** — temps jusqu’à la réanimation, première victoire, part des joueurs
qui reconstruisent après une perte et D1. Si la principale chute précède la
première découverte, traiter ce lot avant l’expérience publicitaire.

## Lot 3 · Une fouille spéciale à retrouver demain

**Hypothèse** — une récompense utile et prévisible donne une raison de revenir
même au joueur qui n’a pas encore battu Ossor.

- [x] Au premier assemblage, choisir un emplacement anatomique utile pour le
  prochain corps. Montrer une silhouette et le texte « Demain, le labo aura
  localisé un bras rare ». Adapter le membre et la langue. Aucune fenêtre
  bloquante et aucune annonce nécessaire.
- [x] À partir du jour UTC suivant, proposer une courte fouille sur un site
  accessible de Luma. Réutiliser le détecteur et la présentation des pièces.
  Préserver la zone légendaire vidéo et les fouilles du tutoriel. Si aucun
  site libre ne convient, proposer le retrait au laboratoire.
- [x] Pour le premier essai, offrir une seule pièce Rare, sans bonus de monde
  avancé. Ne jamais promettre une pièce qui sera retirée si le joueur saute
  une journée. Tester le retour à J+1 et à J+4.
- [x] Sauvegarder la définition choisie, le jour d’éligibilité et un reçu
  unique avec le snapshot des trouvailles. Réutiliser les principes de
  CreateCombatDrop. Un sac plein laisse la pièce au sol avec FULL. Sauvegarder
  avant l’animation et reprendre le même objet après fermeture.
- [ ] Couvrir minuit pendant la partie, horloge reculée, double interaction,
  coupure pendant l’apparition, sauvegarde ancienne, sac plein puis libéré,
  paiement publicitaire sans rapport et retour après plusieurs jours.

**Mesure** — exposition à la promesse le premier jour, D1 de tous les joueurs
affectés, retrait effectif, nouvelle réanimation après retrait, D3. Une hausse
des retraits seule ne valide pas l’expérience.

## Lot 4 · Alternative plus légère, calendrier gratuit

- [ ] Tester séparément du lot 3. Dans Main, `dailyRewardsEnabled` vaut 0.
  EconomyState et DailyRewardPanel existent déjà. Vérifier le branchement,
  la date UTC et l’intégration graphique GUI-TheStone avant activation.
- [ ] Prévoir une icône discrète après la première réanimation, consultable
  librement, avec aperçu du prochain gain. Aucune remise à zéro après un jour
  manqué, aucun affichage plein écran au lancement.
- [ ] Simuler le portefeuille à J+1 et J+7. La base actuelle de 20 donne
  20 puis 40 pièces, soit 560 sur sept retraits, contre 565 pour les cinq
  achats de Command. Tester d’abord une base de 5, soit 140 sur sept retraits.
  Les prix des ponts et les délais de Command restent inchangés.
- [ ] Vérifier deux clics, relance, minuit, jour sauté, cycle après le septième
  retrait et restauration de sauvegarde. Réutiliser la transaction du portefeuille.

**Mesure** — D1, D3, D7, solde avant chaque achat, progression et retour au jeu
après retrait. Choisir entre calendrier et fouille avant tout cumul.

## Lot 5 · Reprendre là où le joueur s’est arrêté

- [ ] Au retour après une longue pause, afficher brièvement un objectif lié au
  dernier état valide. Exemples possibles, « Ton torse est prêt au labo » ou
  « Encore 8 de puissance conseillée pour Setek ». Recalculer le chiffre réel.
- [ ] Utiliser le guidage existant et laisser le joueur ignorer la suggestion.
  Ne pas téléporter automatiquement, ouvrir une boutique ou lancer une vidéo.
- [ ] Vérifier une reprise avec sac plein, un boss déjà battu, des compagnons
  blessés et une zone en chargement. Aucune action vers un objectif disparu.

**Mesure** — délai avant la première action à la reprise, deuxième combat ou
assemblage et D3. Cette aide intervient après le retour et vise surtout à
éviter un départ immédiat.

## Protocole de décision

- [ ] Avant diffusion, fixer les paramètres de l’expérience. Conserver un témoin,
  une variante à la fois et une affectation stable par installation. À faible
  volume, commencer par observer quelques premières parties consenties et
  corriger les blocages reproductibles.
- [ ] Fixer avant le test l’amélioration minimale utile, la perte de revenu
  acceptable et la taille d’échantillon à partir du taux de référence mesuré.
  Ne pas arrêter au premier jour favorable. Comparer les mêmes jours de semaine
  et sources d’acquisition. Si les effectifs sont faibles, publier les nombres
  bruts et l’incertitude, sans annoncer de gagnant.
- [ ] Examiner la progression, les pertes, les crashs et le revenu cumulé avec
  le D1. Retirer la variante si elle provoque un blocage, un double gain ou une
  perte de sauvegarde. Préserver les récompenses déjà promises.
- [ ] Consigner version, dates, effectifs, résultats, limites et décision dans
  ce fichier après chaque expérience. Aucune notification, nouvelle monnaie
  ou modification des probabilités de butin dans cette première série.
