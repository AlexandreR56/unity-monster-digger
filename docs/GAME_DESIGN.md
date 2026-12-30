# Spécifications fonctionnelles et techniques — Monster Digger

## Orientation après le Polish V5

Le cimetière de départ est une zone sûre. Le joueur y collecte ses premières
pièces anatomiques et assemble ses premiers monstres. Le groupe accompagne le
joueur dans les secteurs dangereux et le protège pendant l’exploration. Ces
secteurs donnent accès à de meilleures pièces, puis à des monstres plus
puissants et à un groupe plus nombreux.

Cette orientation remplace la séparation systématique entre exploration et
combat de la spécification initiale. La boucle Army V1 couvrant le laboratoire
et le cimetière abandonné est décrite dans [le bilan Army V1](ARMY_V1.md).
Les passages historiques sur l’arène documentent la version initiale.


> Orientation validée au Polish V4. Le secteur de départ sert de zone sûre. Le
> fossoyeur y collecte les pièces de ses premiers monstres. Son armée l’accompagne
> ensuite en exploration et le protège dans des secteurs plus dangereux, où il
> trouve des pièces plus intéressantes. La spécification du combat et de la
> progression des vingt premières minutes reste à définir. Les passages ci-dessous
> décrivant l’arène distincte documentent la boucle historique.
>
> Référence maîtresse fournie pour les futurs lots. Pendant l'intervention d'initialisation,
> les demandes de démarrage du lot 1 des sections 0.2, 9 et 11 sont différées jusqu'à
> l’autorisation explicite du développeur. Les décisions fonctionnelles restent la référence.
>
> La [direction artistique validée](ART_DIRECTION.md) et le
> [brief du laboratoire](../art-source/environments/laboratory/source-brief.txt)
> complètent cette spécification pour le rendu, le cadrage et la transition
> dans la même scène. La charte recense les écarts visuels à arbitrer.

PROMPT CODEX - Prototype Unity hypercasual : fossoyeur / nécro-bricoleur
0. Mission
Tu es responsable de l'implémentation technique d'un nouveau jeu mobile hypercasual sous Unity. Ce document est la référence fonctionnelle du projet. Il définit les mécaniques validées, leur progression et les critères de recette. Il doit rester dans le dépôt et être maintenu à jour si une décision est ultérieurement validée par le développeur.

Le joueur incarne un fossoyeur qui explore un cimetière avec un détecteur, déterre des parties de monstres, les transporte jusqu'à son laboratoire, assemble librement une créature sur une table, lui donne vie grâce à une décharge électrique et l'envoie combattre. Il constitue progressivement une armée persistante, répare ses créatures et débloque de nouvelles parties du cimetière avec des pièces d'or à tête de mort.

Le jeu doit être immédiatement compréhensible, jouable à une main, satisfaisant visuellement et sans friction inutile. L'assemblage anatomique libre, y compris les créatures volontairement incomplètes, est le principal élément différenciant du jeu. L'exploration et le combat doivent servir cette mécanique, et non l'éclipser.

Objectif de cette mission : produire un prototype fonctionnel sur téléphone couvrant progressivement les 20 premières minutes, avec une nouveauté de gameplay à chaque boucle complétée. Ne cherche pas à réaliser un jeu finalisé graphiquement.
0.1. Périmètre et priorités
- Unity 3D, mobile, portrait, caméra top-down inclinée de type MOBA, contrôles tactiles à un doigt. Vue suffisamment rapprochée pour lire les objets et les créatures.
- Cible de conception : première découverte en moins de 10 secondes, première réanimation en moins de 60 secondes, combats généralement de 5 à 15 secondes. Ce sont des objectifs à tester, pas des délais imposés par des timers de progression.
- Le jeu doit fonctionner sans serveur ni connexion obligatoire pour ce prototype.
- Pas de direction artistique finale à ce stade. Utiliser des placeholders simples, cohérents, différenciables, avec des couleurs, silhouettes et effets temporaires lisibles. Pas de génération massive d'assets, d'achat d'assets, de changement de pipeline graphique ou de travail de polish artistique prématuré.
- Le cimetière, le laboratoire, les tombes et les fantômes errants font partie de l'univers. Le fantôme de Luma offre deux pièces à l’approche et réapparaît après une minute dans une zone déverrouillée. Les fantômes périphériques restent décoratifs.
- Le protagoniste possède un seul visage, à l’avant. Le dos reprend la coiffure, le chapeau et le sac du turnaround validé.
- Aucun système publicitaire, IAP, multijoueur, classement, gacha payant, énergie, attente réelle, compte utilisateur ou service tiers à implémenter dans cette mission. Ne pas ajouter de fonctionnalités non demandées.
- Le nom du jeu n'est pas arrêté. Utiliser un identifiant technique neutre si nécessaire, sans décider du nom commercial.
0.2. Méthode de travail obligatoire
1. Inspecter le dépôt, les fichiers AGENTS.md existants, la version Unity (ProjectSettings/ProjectVersion.txt), les packages, scènes, prefabs, conventions, systèmes existants et l'état Git. Ne pas écraser le travail présent. Si le projet n'existe pas encore, créer un prototype minimal avec les outils Unity réellement disponibles ; ne pas prétendre avoir créé un projet Unity fonctionnel si l'éditeur n'est pas accessible.
2. Établir un état initial : ce qui existe, ce qui peut être réutilisé, ce qui manque et les risques techniques, notamment concernant les rigs et les animations des membres manquants.
3. Créer ou mettre à jour les documents de suivi décrits en section 10. Les décisions fonctionnelles validées ci-dessous priment sur les exemples de paramètres d'équilibrage. Respecter les consignes existantes du dépôt ; signaler tout conflit plutôt que le masquer.
4. Développer en lots verticaux, dans l'ordre de la section 9. Chaque lot doit aboutir à une version jouable, observable et testable. Ne pas développer des systèmes futurs complets au détriment de la boucle initiale.
5. Dans cette première exécution, mettre en oeuvre le lot 1 après l'audit et la préparation minimale des fondations. Ne pas s'arrêter à un plan théorique. S'arrêter ensuite au point de validation du lot 1, avec un bilan, pour que le développeur puisse tester et valider avant le lot 2. Le reste de ce document constitue la feuille de route à suivre lors des demandes suivantes.
6. Si un outil, une licence, une animation, un asset ou l'éditeur Unity manque, le signaler précisément. Implémenter et vérifier ce qui est réellement possible, avec placeholders si nécessaire. Ne jamais annoncer une compilation, une exécution ou un test téléphone non effectué.
7. Code et identifiants en anglais, documentation de conception et comptes rendus en français, sauf convention existante contraire. Éviter les surarchitectures, les changements globaux non nécessaires et les dépendances externes injustifiées. Ne pas modifier des systèmes étrangers au périmètre.
1. Boucle principale et organisation de la scène
1.1. Core loop
1. Se déplacer librement dans le cimetière.
2. Détecter un objet enfoui grâce au radar.
3. S'arrêter à son emplacement pour l'excaver automatiquement.
4. Récupérer l'objet, qui s'empile visuellement sur le dos du joueur.
5. Retourner au laboratoire pour déposer les trouvailles.
6. Assembler une créature en 3D par glisser-déposer.
7. Mettre la machine électrique sous tension, attendre sa charge, déclencher la décharge.
8. Observer la créature prendre vie et rejoindre la zone de rassemblement.
9. Lancer un combat automatique avec les créatures disponibles.
10. Recevoir les récompenses, gérer les survivants et les créatures tombées, débloquer de nouvelles possibilités, recommencer.
Le jeu doit donner envie de recommencer pour découvrir ce qui peut être déterré, créer un monstre différent et plus performant, puis ouvrir de nouvelles zones. La progression ne se limite pas à une augmentation de chiffres.
1.2. Level design fonctionnel (graybox)
Construire un hub unique et compact contenant : une zone de départ avec quelques découvertes proches, des tombes et chemins, le laboratoire et sa table, la réserve de parties, la zone de rassemblement de l'armée, une arène, des passages verrouillés vers les secteurs suivants. Le recyclage et la réparation sont des extensions du laboratoire, pas de nouveaux écrans éloignés.

Les portes de secteurs fermés sont visibles depuis le secteur de départ ou depuis un chemin naturellement emprunté. Afficher leur prix avec l'icône de pièce d'or à tête de mort et la progression du paiement. Un secteur ne doit pas rendre les anciens secteurs inutilisables.

Éviter les temps morts de déplacement. Pour la première boucle, les découvertes doivent être à quelques secondes de marche les unes des autres et du laboratoire. Le laboratoire doit être immédiatement identifiable. Construire des points d'excavation et des secteurs paramétrables, non une carte définitive en dur.

L'arène est distincte de la zone d'exploration pour éviter que les ennemis gênent la collecte. Un aperçu caméra pendant le combat suffit ; ne pas créer un deuxième système de déplacement pour l'arène.
2. Déplacement, radar, excavation, collecte
2.1. Déplacement et détection
- Joystick dynamique tactile : apparaît au point de contact et se recentre au relâchement. Support clavier/souris dans l'éditeur pour faciliter les tests. Un seul système de déplacement faisant autorité.
- Un tap sur le sol fixe une destination que le fossoyeur rejoint en contournant les obstacles. Un repère doré confirme la cible et une croix rouge signale un point inaccessible. Un nouveau tap change la cible. Le joystick et le clavier reprennent la main.
- Caméra inclinée suivant le joueur avec amortissement léger. Aucun contrôle manuel de caméra requis.
- Le détecteur fonctionne automatiquement, sans bouton à maintenir. Une onde circulaire matérialise les pulsations. Plus le joueur est proche d'un objet enfoui détectable, plus les pulsations sont rapides. La portée et la fréquence sont configurables.
- Une onde atteignant un point d'excavation révèle un indice visuel localisé au sol. L'indice est lisible même si le joueur ne distingue pas les couleurs. L'indication n'affiche pas nécessairement la nature exacte de l'objet avant sa découverte.
- Le joueur reste libre de s'éloigner ou de choisir une autre découverte. Ne pas le déplacer automatiquement vers un objet.
- Le radar ne doit pas révéler les objets situés dans les secteurs encore verrouillés ni ceux qui dépassent ses capacités de détection.
- Pas de balayage global de tous les objets chaque frame : utiliser une solution simple et adaptée au volume du prototype (registre local, trigger ou requête périodique).
2.2. Excavation
- Lorsque le joueur est à portée d'un point révélé et s'immobilise, commencer automatiquement l'excavation.
- Montrer une animation de creusage temporaire et un feedback de progression directement dans le monde. Proposer initialement environ 0,7 à 1,2 seconde de creusage par découverte ; paramètre à ajuster.
- Si le joueur quitte la zone avant la fin, interrompre proprement l'action. Pas de consommation du loot, pas de récompense partielle ; le point reste disponible. Réinitialiser la progression, sans pénalité.
- À la fin, l'objet jaillit du sol avec un feedback visuel et sonore. Échelle des effets selon la rareté. Collecte automatique si la capacité le permet.
- Un point ne peut pas produire deux fois le même loot via un double trigger ou une interruption au mauvais moment.
- Si le sac est plein, ne pas détruire une trouvaille : laisser l'objet récupérable et donner un feedback clair invitant à retourner au laboratoire. Ne pas refaire inutilement l'animation de creusage.
2.3. Collecte et transport
- Chaque partie anatomique, arme ou relique est une unité d'inventaire. Les pièces d'or à tête de mort rejoignent directement le portefeuille ; elles ne prennent pas de place sur le dos.
- Montrer les trouvailles empilées sur le dos du fossoyeur, avec un affichage limité et optimisé si la capacité augmente. Aucun inventaire complexe pendant l'exploration.
- Capacité initiale proposée : 6 éléments, permettant de transporter un monstre complet. La capacité future et la vitesse d'excavation peuvent évoluer par amélioration, mais ne doivent pas introduire une boucle supplémentaire avant les fonctionnalités planifiées.
- À l'entrée dans la zone de dépôt du laboratoire, transfert automatique de la pile vers la réserve, un élément après l'autre avec un effet rapide. Le transfert doit être idempotent et interrompable sans perte ni duplication.
- Le dépôt se déclenche à l’ouverture effective du laboratoire. À la sortie, les pièces de terrain libres reviennent dans le sac dans la limite de sa capacité. Un monstre consomme uniquement les pièces choisies pour le fabriquer. Les pièces toujours sur la table restent réservées. Une pièce au sol attend qu’une place se libère, même à proximité du laboratoire.
- Ne pas mettre automatiquement les parties sur la table en dehors de l'assistance explicitement prévue pour la première boucle. Le choix de l'assemblage appartient au joueur.
2.4. Disponibilité des découvertes
Prévoir des tables de loot par secteur et des découvertes garanties pilotées par les étapes de progression. Après la phase guidée, le hasard devient progressivement dominant, mais doit rester contrôlé : assurer qu'un joueur puisse obtenir les éléments nécessaires à une nouvelle créature sans blocage prolongé.

Les points épuisés peuvent se régénérer hors de la zone immédiate du joueur, sans attente réelle imposée, via une règle configurable de réapprovisionnement liée à la progression, au retour au laboratoire ou au nombre de points disponibles. Ne pas remplir tout le cimetière d'objets visibles en permanence. Une découverte déjà excavée et non collectée doit rester récupérable.
3. Parties anatomiques, rareté, inventaire et Codex
3.1. Structure d'une créature
Six emplacements anatomiques indépendants, accessibles dès le départ :
Slot	Quantité	Rôle principal
Head	1	Identité, attaque spéciale, précision
Torso	1	Structure obligatoire, santé, résistance
LeftArm	1	Attaque ou défense
RightArm	1	Attaque ou défense
LeftLeg	1	Locomotion, équilibre, attaque de secours
RightLeg	1	Locomotion, équilibre, attaque de secours


Il n'existe aucun emplacement dorsal. Ne pas implémenter d'ailes, de carapaces dorsales ou de slots supplémentaires non validés. Un slot Weapon et un slot Relic, facultatifs, seront débloqués respectivement aux boucles 8 et 11. Ils ne comptent jamais dans le minimum anatomique requis.

Les bras peuvent être différents l'un de l'autre. Les jambes aussi. Les familles anatomiques doivent être compatibles entre elles sans restriction de combinaison. Pour les données d'une partie générique de bras ou de jambe, prévoir une compatibilité gauche/droite et des variantes visuelles ou un miroir maîtrisé ; une unité ne peut jamais remplir deux slots simultanément.
3.2. Familles et raretés
Familles initialement prévues : squelette (rapidité), zombie (régénération), chevalier (défense), dragon (dégâts), démon (magie), golem (résistance), loup-garou (vitesse d'attaque) et ogre (force brute). Un ensemble réduit de placeholders suffit pour le lot 1. Ajouter les familles au fil des boucles, sans produire immédiatement toutes les combinaisons.

Raretés : Common (gris), Uncommon (vert), Rare (bleu), Epic (violet), Legendary (or). Utiliser un traitement temporaire clair et une représentation non exclusivement colorée (bordure, symbole, intensité de découverte). La rareté doit être lisible dans le monde, dans la réserve et dans le Codex. Les niveaux de puissance, probabilités et tables de loot sont pilotés par des données, non par des conditions codées en dur.

Une partie possède au minimum : identifiant stable de définition, slot compatible, famille, rareté, contribution aux statistiques, capacité éventuelle, référence visuelle, valeur de recyclage. Séparer la définition immuable de l'instance possédée ; prévoir un identifiant d'instance stable pour la sauvegarde et les transferts.
3.3. Consommation et Codex
Le choix validé est : pièces consommables, découverte permanente dans le Codex.
- Une découverte ajoutée au sac déverrouille définitivement son entrée dans le Codex, même si la pièce est ensuite utilisée, perdue ou recyclée.
- Déverrouiller une entrée ne donne pas une quantité illimitée de la pièce.
- La partie n'est consommée de la réserve qu'au déclenchement réussi de la réanimation. Avant cela, une partie posée sur la table est réservée ; le joueur peut la remplacer ou l'enlever sans perte.
- Une partie consommée devient un élément équipé de la créature : elle n'existe plus dans l'inventaire libre. Si elle est récupérée ultérieurement, transférer la même unité de propriété, sans la recréer par duplication.
- Les doublons sont utiles pour assembler d'autres créatures, réparer ou recycler.
- Le Codex indique les découvertes acquises et les silhouettes des éléments inconnus lorsque cela est pertinent ; ne pas montrer un catalogue énorme dès la première seconde.
- Ne pas ouvrir automatiquement un menu Codex à chaque découverte ; préférer un feedback discret pour les nouvelles entrées.
Invariant métier : une instance ne se trouve que dans un seul état de propriété à la fois (sol, sac, réserve, équipée, récupérable, recyclée/perdue). Une réservation sur la table ne constitue pas un deuxième exemplaire.
4. Assemblage anatomique et réanimation
4.1. Table d'expérimentation
- Le joueur accède à la table en s'approchant du laboratoire et en interagissant avec son point d'assemblage clairement identifiable.
- Ouvrir une vue dédiée montrant la créature en 3D, les six emplacements et les pièces de la réserve. Conserver une interface minimale, compatible portrait. La création doit occuper une place majeure de l'écran.
- Glisser-déposer une pièce depuis la réserve vers un emplacement compatible. Les parties s'aimantent automatiquement au bon emplacement. Une cible invalide rend la pièce à la réserve sans modifier l'assemblage.
- Afficher en direct l'apparence de la créature et sa puissance estimée ; permettre de retirer/remplacer une pièce. Les emplacements absents restent réellement vides, sans ajout automatique d'ossements gratuits.
- Présenter en priorité les éléments compatibles avec le slot sélectionné, sans imposer de naviguer dans des sous-menus complexes. La première boucle guide les actions par surbrillance, sans remplir toute la créature à la place du joueur.
- Annuler ou quitter la table conserve le brouillon ou libère ses réservations de façon déterministe ; choisir et documenter la conservation du brouillon pour le prototype. Les pièces ne sont jamais perdues en quittant l'écran.
4.2. Règle des créatures incomplètes (décision validée, non négociable)
Une créature peut être réanimée si et seulement si :
- son torse est présent ;
- au moins quatre des six emplacements anatomiques sont remplis ;
- les pièces sont réellement disponibles et non réservées ailleurs.
Il peut donc manquer au maximum deux parties parmi la tête, les deux bras et les deux jambes. Toute partie manquante entraîne systématiquement un handicap. Pas de remplacement automatique par des ossements gratuits. Une créature incomplète reste capable de se déplacer et de combattre.

La première boucle guide vers une créature complète. La deuxième boucle introduit explicitement la possibilité d'une créature incomplète. Ne pas imposer artificiellement un torse ou des membres fictifs à un assemblage valide.
4.3. Comportements selon les membres présents
Anatomie	Locomotion et comportement	Attaque
Deux jambes	Marche/course normale	Selon les parties présentes
Une jambe	Sautille, perd légèrement l'équilibre	Attaque disponible, mobilité diminuée
Aucune jambe	Rampe à l'aide de ses deux bras	Attaque adaptée, mobilité réduite
Un bras	Conserve sa locomotion déterminée par les jambes	Attaque avec le bras restant
Aucun bras	Conserve sa locomotion	Coup de tête ou de pied, selon les capacités disponibles
Aucune tête	Titube, semble désorientée	Attaque moins précise, aucune capacité de tête


Les comportements se composent. Exemples : sans tête et sans jambe gauche, sautiller avec une couche de désorientation ; sans bras et avec une seule jambe n'est pas possible, car trois parties manqueraient. Sans tête et sans bras gauche, conserver l'attaque du bras droit et appliquer la désorientation.

Implémenter des pénalités explicites et cumulables pour les membres manquants, avec des coefficients réglables. Une partie rare peut atténuer un handicap, par exemple des bras puissants améliorant le déplacement d'une créature rampante, sans supprimer la règle de pénalité par rapport à une configuration équivalente complète. Ne pas confondre puissance globale d'une excellente créature incomplète et absence de handicap.
4.4. Stratégie technique des animations
- Utiliser un squelette/rig universel ou une structure modulaire commune, avec points d'attache standardisés, meshes interchangeables, dimensions compatibles et conventions d'orientation documentées.
- Le masque des six slots est la source de vérité pour sélectionner les comportements. Les meshes absents doivent être masqués/absents, y compris les collisions et points d'attaque associés. Ne pas supprimer arbitrairement les bones nécessaires au rig.
- Séparer la locomotion (bipède, saut unijambiste gauche/droite, reptation) de la stratégie d'attaque et des couches secondaires de désorientation. Utiliser IK et variantes miroir si compatibles avec le rig et le projet, sans imposer un package payant.
- Ne pas produire une animation et un rig différents pour chaque combinaison anatomique. Une créature peut avoir une tête de dragon et un bras de golem sur le même rig.
- Pour les premiers lots, des animations procédurales simples et temporaires sur les placeholders sont acceptables si les comportements sont visibles. Ne pas les présenter comme des animations finales. La DA et la production d'animations finales seront traitées ultérieurement.
- Prévoir des points d'émission des attaques stables ; une attaque de tête désactivée ne doit jamais partir d'un os invisible.
Il existe 16 masques anatomiques valides (aucun manque, 5 possibilités avec un manque, 10 avec deux manques parmi les cinq slots non obligatoires). Tous doivent être testables. Les 48 autres masques sur 64 sont invalides. Ces masques n'incluent pas les armes et reliques.
4.5. Séquence de réanimation (ordre validé)
1. L'assemblage atteint la condition de validité (torse + au moins trois autres slots).
2. Le bouton de mise sous tension devient disponible.
3. Le joueur active la machine ; les bobines électriques se chargent progressivement. Afficher cette montée en tension dans le monde, pas uniquement via une barre UI.
4. Une fois la charge terminée, le bouton de déclenchement de la décharge devient disponible. Ne jamais déclencher automatiquement la décharge à la fin de la charge.
5. Le joueur appuie sur le bouton de décharge.
6. La caméra se rapproche de la créature.
7. Une puissante décharge électrique traverse son corps.
8. La créature s'anime : ouvre les yeux si elle possède une tête, se redresse si possible, pousse un cri ou émet un bruit adapté à son anatomie. Sans jambes, elle prend une pose de reptation ; sans tête, aucun effet d'ouverture d'yeux n'est attendu.
9. Sa puissance finale apparaît avec un feedback lisible.
10. Elle quitte la table et rejoint automatiquement la zone de rassemblement.
11. La caméra et les contrôles reviennent à l'état d'exploration, la table est disponible pour une nouvelle création.
Cible provisoire : charge de 1 à 2 secondes, révélation d'environ 3 secondes. Les durées sont paramétrables. Le joueur choisit lui-même quand déclencher la décharge.

Verrouiller le brouillon pendant la charge et la décharge. Avant la décharge, une annulation explicite peut décharger la machine et rendre les modifications possibles. Aucun objet ne doit être consommé sur simple mise sous tension. Au déclenchement valide, réaliser une transaction unique : retirer les pièces réservées de la réserve, créer la créature équipée, persister le résultat et lancer la présentation. Désactiver les doubles clics. L'animation ne doit jamais être la seule source de vérité pour la création.

Si le jeu est fermé pendant la séquence, restaurer soit un brouillon non consommé, soit une créature effectivement créée et disponible dans l'armée ; jamais un mélange des deux. Ne pas dupliquer une créature en rejouant son animation.
5. Combat automatique, armée, réparation et récupération
5.1. Armée persistante et lancement du combat
- Toute créature réanimée rejoint la zone de rassemblement. La liste des créatures et leurs équipements sont persistants.
- Dès qu'au moins une créature valide est disponible, le bouton FIGHT est utilisable. Ne jamais obliger le joueur à remplir toute sa capacité d'armée pour combattre.
- La première boucle permet un 1 contre 1. Le rassemblement de plusieurs créatures pour un même combat est introduit à la boucle 5. Avant cette étape, ne pas perdre les créatures excédentaires : elles restent en réserve. La limite initiale de déploiement est de 1, puis 3 à la boucle 5 (valeurs de départ ajustables).
- Le joueur lance volontairement le combat. Aucune sélection tactique complexe, aucune commande manuelle des attaques.
- Montrer le lancement, les comportements et le résultat. Utiliser une caméra d'arène suffisamment lisible, sans modifier définitivement la caméra de déplacement. Après le combat, permettre un retour immédiat à l'exploration. Ne pas imposer de fenêtre de défaite bloquante ou de publicité.
- Pendant un combat, interdire un deuxième lancement et les modifications des créatures engagées. Pour le prototype, mettre l'exploration en pause le temps du combat (courte durée). La concurrence exploration/combat n'est pas nécessaire au lot 1.
- Les unités se déplacent vers des cibles valides, choisissent une attaque compatible avec leur anatomie et exécutent leurs capacités. Utiliser un ciblage simple, déterministe et sans microgestion.
- Un combat se termine par élimination d'un camp ou atteinte d'une limite de sécurité configurable. Si la durée maximale est atteinte, considérer l'essai comme non gagné, expliquer visuellement son résultat, appliquer les dégâts réellement subis et permettre un nouvel essai. Ne pas inventer une victoire automatique.
- Les combats initiaux sont calibrés pour durer environ 5 à 15 secondes avec des configurations raisonnables. Une créature rampante doit pouvoir atteindre une cible ; l'arène ne doit pas introduire des obstacles qui la rendent inutilisable.
5.2. Statistiques et comportements
Afficher seulement trois statistiques principales lorsque le contexte s'y prête : POWER (attaque), HEALTH (vie), SPEED (vitesse de déplacement et cadence d'attaque). Les créatures montrent une puissance globale estimée lors de l'assemblage et finale après la réanimation. Distinguer cette puissance globale du seul attribut POWER dans les données et le code.

La précision, la régénération, la portée, la cadence et la résistance restent internes. Les caractéristiques effectives résultent des pièces présentes, des pénalités anatomiques, puis des équipements et synergies déverrouillés. L'estimation sur la table et les valeurs utilisées réellement par le combat proviennent de la même fonction de calcul.

Quelques comportements cibles à introduire progressivement :
Partie	Comportement
Tête de dragon	Souffle de feu
Tête de démon	Attaque magique
Bras de golem	Frappe lourde
Bras de squelette	Attaque rapide
Bras de démon	Attaque magique
Torse de zombie	Régénération
Torse de chevalier	Résistance
Jambes de loup-garou	Déplacement rapide
Jambes d'ogre	Déplacement plus lent, attaque de secours puissante


Ces comportements doivent être visibles et avoir un effet réel en jeu, pas seulement une icône décorative. Ne pas rendre une famille systématiquement supérieure aux autres. La rareté peut donner un avantage, mais les capacités et les combinaisons doivent conserver un intérêt.

Priorité d'attaque proposée : capacité disponible et adaptée à la situation, attaque de bras disponible, puis attaque de secours de tête ou de jambe selon l'anatomie. Le choix exact est piloté par des données simples (portée, recharge, dégâts). Une attaque impossible ne doit jamais être sélectionnée. L'absence de tête désactive ses capacités et réduit la précision ; l'absence de bras n'empêche pas une attaque de secours.

Un premier modèle de calcul simple suffit. Éviter les multiplicateurs qui explosent avec les combinaisons rares. Prévoir des bornes positives pour la vitesse et les dégâts minimaux des configurations valides, et une simulation déterministe injectable pour les tests. Les courbes de difficulté doivent suivre les encounters franchis, pas le temps passé dans le jeu ni une adaptation invisible à chaque créature fabriquée. Ne pas annuler systématiquement les gains du joueur en renforçant automatiquement tous les ennemis lorsqu'il gagne en puissance.
5.3. Conséquences du combat
Décision validée : les survivants restent dans l'armée, les créatures tombées peuvent être réparées, et certaines pièces peuvent être récupérées.

Après le combat :
- Un survivant retourne au rassemblement et conserve ses pièces. Pour limiter les frictions du prototype, sa santé est restaurée gratuitement entre les combats. Cette règle d'équilibrage est configurable, elle ne signifie pas que les morts sont réparés gratuitement.
- Une créature tombée retourne sous forme de carcasse/résultat endommagé au laboratoire ; elle n'est plus déployable.
- Certaines pièces équipées restent intactes et récupérables, les autres sont détruites. Montrer clairement les pièces conservées et les emplacements perdus.
- L'état de la carcasse reste persistant jusqu'à sa réparation ou son démantèlement. Une défaite n'efface jamais le Codex, les pièces en réserve, la monnaie ou les secteurs acquis.
- Les récompenses d'un combat sont résolues et créditées une seule fois. La victoire débloque la progression prévue ; la défaite ne déclenche pas la boucle suivante.
Règle provisoire de récupération pour le prototype : conserver 50 % des parties anatomiques équipées au moment de la mort, arrondi à l'entier supérieur, avec le torse parmi les parties conservées. Sélectionner les autres parties via un tirage déterministe enregistré avec le résultat du combat. Ainsi, une créature complète conserve trois pièces ; une créature à quatre ou cinq pièces en conserve deux ou trois. Ce sont des paramètres de départ, pas des valeurs d'équilibrage définitivement validées. Les équipements futurs peuvent suivre leur propre règle de récupération, définie au moment de leur introduction.
5.4. Réparer, améliorer ou recycler
Depuis le laboratoire, le joueur choisit entre :
1. Réparer une créature tombée : retrouver son torse et ses pièces conservées, compléter les slots nécessaires avec les parties de la réserve, modifier éventuellement sa composition, puis la réanimer avec la séquence électrique. Appliquer la même règle anatomique que pour une nouvelle créature. Conserver son identifiant et son historique. La carcasse n'est pas déployable avant la fin de la réparation.
2. Démanteler une carcasse : récupérer les pièces intactes dans la réserve. Les pièces détruites restent perdues. La créature est définitivement retirée de l'armée. Afficher un aperçu du résultat et demander une confirmation simple avant cette action irréversible.
3. Améliorer une créature vivante : modifier ses parties depuis la table. Les anciennes pièces intactes retirées retournent à la réserve ; les nouvelles pièces sont équipées en étant consommées de la réserve. Ne pas créer de doublons. Ne pas permettre la modification d'une unité engagée en combat.
4. Recycler des pièces inutilisées de la réserve : les détruire contre des pièces d'or à tête de mort. Prévisualiser la valeur, utiliser une confirmation pour les raretés élevées, éviter les suppressions accidentelles.
Les pièces conservées sur une carcasse ne sont pas simultanément disponibles dans la réserve. Un démantèlement ou un transfert explicite est requis. Pour faciliter les premières boucles, introduire l'interface complète de réparation/démantèlement à la boucle 6 ; les carcasses existent cependant dès le premier combat et doivent être gérées par un flux de secours si le joueur perd avant ce déblocage. Ne pas forcer une défaite pour démontrer la réparation. La boucle 6 peut s'appuyer sur une amélioration volontaire d'un survivant ou une réparation si une carcasse existe. Afficher alors le recyclage et la récupération des pièces sans inventer une perte injustifiée.
5.5. Protection contre les blocages
Même après plusieurs défaites et sans monnaie, il doit toujours rester possible de fabriquer une créature viable dans un secteur déjà ouvert. Maintenir une source gratuite de découvertes basiques incluant, selon les besoins, un torse et les slots manquants nécessaires à une création valide. Le joueur doit encore les déterrer ; ne pas remplir automatiquement les slots de la table.

Si le joueur ne dispose plus d'aucune créature déployable, rendre accessible une solution de récupération ou de création immédiatement, sans paiement réel, publicité obligatoire, minuterie longue ni reset de progression. Si une carcasse doit être réparée mais que le joueur n'a aucune pièce adéquate, ses découvertes de secours doivent être utilisables pour cela.
6. Économie et ouverture du cimetière
6.1. Monnaie unique
La monnaie du prototype est la pièce d'or à tête de mort (SkullCoin). Elle est obtenue par victoire, découvertes de trésors et recyclage des parties. Le portefeuille est persistant et visible de manière minimaliste.

L'usage prioritaire de cette monnaie est l'ouverture physique de nouvelles parties du cimetière. Chaque ouverture élargit la surface explorable, apporte de nouvelles tombes, des familles anatomiques ou une table de loot différente. Ne pas utiliser un simple changement de couleur comme unique contenu d'un secteur.

Les améliorations de détecteur peuvent également coûter des pièces d'or lorsque cette mécanique est introduite. Ne pas créer de monnaie secondaire. Les premiers accès essentiels restent abordables grâce aux gains garantis ; ne pas forcer le joueur à recycler une pièce qu'il souhaite conserver.
6.2. Paiement et secteurs
- Un secteur fermé possède un identifiant, un prix, un point d'accès, des points d'excavation, une table de loot et d'éventuelles conditions de progression.
- Le joueur voit le prix avant de payer et décide volontairement d'ouvrir l'accès. Pas de débit immédiat par simple passage à proximité. Un bouton d'interaction contextuel explicite convient au prototype.
- Le débit et le déblocage sont atomiques. Vérifier la monnaie disponible, ne jamais autoriser un solde négatif, empêcher un double achat. La porte reste ouverte après redémarrage.
- Les secteurs initiaux doivent rester accessibles. Les dépenses facultatives ne doivent pas empêcher définitivement l'accès à la suite.
- L'ouverture du secteur est une récompense physique : ouverture de grille/portail, révélation du terrain, accès à des types de découvertes auparavant indisponibles.
- Le secteur 1 est gratuit. Le secteur 2 introduit le premier agrandissement dans les premières minutes (boucle 4). Un secteur suivant devient accessible après le premier boss (boucle 10), moyennant son prix en pièces d'or à tête de mort.
6.3. Valeurs initiales de test, non définitives
Utiliser des données centralisées et facilement modifiables. Exemple de départ à ajuster après simulation : premières victoires 25 à 40 pièces, secteur 2 à 80 pièces, détecteur amélioré à 70 pièces, secteur 3 à 180 pièces, récompense de boss 100 pièces. Valeurs de recyclage proposées par rareté : 3, 5, 10, 20, 40 pièces. Les récompenses garanties des étapes doivent couvrir les dépenses obligatoires sans dépendre de tirages aléatoires ni d'un recyclage forcé. Si la somme n'est pas suffisante avec les encounters réellement implémentés, ajuster les récompenses ou les coûts, et documenter le changement.

Une défaite peut fournir un petit gain de consolation réglable en fonction des ennemis effectivement vaincus ; éviter une exploitation de gains par abandon/répétition de combats sans progression. Les combats déjà franchis peuvent être rejoués pour obtenir des récompenses réduites et récupérer la possibilité d'ouvrir un secteur. Ne jamais permettre un état sans issue économique.
7. Progression des 20 premières minutes
Les temps ci-dessous sont des objectifs de rythme cumulé, jamais les conditions de déblocage. Les déblocages se basent sur des événements réels (découverte, création, victoire, achat, amélioration) et sont enregistrés une seule fois. Une boucle correspond à une séquence de création/gestion, combat et récompense ; une défaite est un essai à recommencer dans la même boucle, pas une remise à zéro.

Principe : une seule nouveauté majeure par boucle, montrée par une action concrète. Les nouveaux contenus, récompenses et variations d'ennemis soutiennent cette nouveauté. Ne pas afficher un écran de tutoriel long. Garder les anciennes mécaniques accessibles. Montrer discrètement la prochaine possibilité, sans noyer le joueur sous les informations.
Boucle 1 - 0 à 1 minute : créer et animer un premier monstre
Objectif : comprendre immédiatement le jeu et vivre le moment de réanimation.
- Le joueur apparaît avec un détecteur actif et une première découverte proche. Première révélation/excavation en moins de 10 secondes visées.
- Préparer des découvertes scénarisées proches contenant au total six parties complémentaires, sans hasard défavorable. Pour tenir le rythme, deux ou trois points peuvent donner plusieurs parties. Le sac peut transporter ces six unités.
- Le chemin vers le laboratoire est court. Le dépôt se fait automatiquement. Les slots sont montrés progressivement par surbrillance, le joueur les remplit en glisser-déposer. Les six parties permettent une créature complète ; guider vers cette configuration sans introduire encore la règle des membres manquants.
- Mise sous tension, charge, décharge volontaire, animation de révélation, affichage de la puissance et rassemblement.
- FIGHT devient disponible. Combat 1 contre 1 facile, mais réellement simulé. La configuration complète garantie doit être suffisamment forte pour une première victoire dans le scénario de référence. Ne pas coder une fausse victoire.
- Récompense en pièces d'or à tête de mort. Le joueur voit la prochaine découverte ou la prochaine possibilité.
- Condition de fin : première créature créée et première victoire enregistrée.
- Recette : la boucle peut être accomplie sur téléphone sans lire de texte long ni comprendre des statistiques avancées ; le budget d'une minute pour la première réanimation est mesuré depuis le début de jeu.
Boucle 2 - 1 à 2 minutes : créer un monstre incomplet
- Une série de découvertes garantit un torse et au moins trois autres éléments. Prévoir par exemple une créature avec une seule jambe ou deux jambes manquantes, afin de rendre immédiatement observable la locomotion alternative.
- Lorsque le minimum est atteint, montrer que la machine peut fonctionner malgré les slots vides. Ne pas générer d'os gratuits. Le joueur peut continuer à chercher les pièces manquantes s'il préfère une créature complète.
- Réanimation avec animation comique et handicap systématique. Le combat est adapté pour qu'une créature incomplète raisonnable reste viable. Le joueur choisit la créature déployée dans la limite de 1, via une interaction simple.
- La nouveauté est la possibilité de créer incomplet, pas une obligation de se pénaliser pour progresser.
- Condition de fin : nouvelle création et victoire après présentation de la possibilité d'assemblage incomplet. Ne pas bloquer la progression si le joueur choisit un monstre complet.
- Recette : tester aussi une création à quatre parties, sans torse, et avec trois parties manquantes ; seule la première est valide.
Boucle 3 - 2 à 3 minutes : hybridation et asymétrie
- Introduire clairement une deuxième ou troisième famille anatomique, avec des silhouettes distinctes et au moins deux comportements d'attaque différents.
- Fournir suffisamment de pièces compatibles pour construire une créature mélangeant des familles et portant deux bras différents. Les jambes peuvent également être asymétriques.
- Le joueur constate l'évolution des statistiques et les différences de comportement en combat. Aucun bonus de famille complexe n'est encore affiché.
- L'entrée du Codex correspondant à chaque nouvelle découverte est acquise. Le Codex devient consultable sans interruption obligatoire.
- Condition de fin : création et victoire après introduction de ces parties, sans exiger une recette précise.
- Recette : deux bras différents sont visibles et leur contribution est effectivement utilisée par le calcul et les attaques.
Boucle 4 - 3 à 4 minutes : rareté et première extension du cimetière
- Montrer une porte achetable avec les pièces d'or à tête de mort accumulées. La première extension constitue le support de la découverte rare, pas un deuxième tutoriel complexe.
- Garantir une découverte Rare dans le nouveau secteur lors de sa première exploration. Effet de déterrage distinct et contribution réelle aux statistiques.
- Le joueur peut utiliser cette pièce immédiatement ou la conserver pour plus tard ; ne pas lui imposer sa consommation.
- Les nouvelles tombes offrent un mix différent de familles et de raretés. Le secteur de départ reste disponible.
- Condition de fin : secteur 2 ouvert, découverte rare présentée et encounter de la boucle remporté. Si le joueur choisit de ne pas équiper la pièce rare, il peut tout de même progresser.
- Recette : achat unique, persistance du secteur, indice radar absent derrière la porte avant déblocage, loot rare garanti une seule fois.
Boucle 5 - 4 à 5 minutes : déployer une armée
- Augmenter la limite de déploiement à 3 (paramètre initial). Montrer les créatures déjà produites au rassemblement, permettre de compléter les places libres par de nouvelles créations.
- Le bouton FIGHT reste accessible avec une seule créature ; ne pas exiger une armée pleine. Si le joueur n'a plus de survivants, fournir les découvertes de secours prévues.
- Combat avec plusieurs alliés, et selon l'encounter, plusieurs ennemis ; la nouveauté principale est la coopération de l'armée.
- Condition de fin : victoire après introduction de la capacité multi-unités. Récompenser le joueur qui utilise plusieurs créatures sans rendre ce choix obligatoire.
- Recette : un combat à 1, 2 et 3 alliés est possible ; aucune créature supplémentaire n'est perdue si elle reste en réserve.
Boucle 6 - 5 à 7 minutes : entretien et amélioration des créatures
- Débloquer l'interface de gestion du laboratoire : survivants, carcasses, pièces à récupérer et recyclage.
- Si une carcasse existe, guider vers la réparation ou le démantèlement. Si aucune créature n'est tombée, présenter le remplacement volontaire d'une partie d'un survivant. Ne pas provoquer une mort artificielle.
- Donner une pièce utile à l'amélioration et montrer le retour d'une ancienne pièce intacte dans la réserve. Le recyclage des doublons permet de récupérer de la monnaie.
- Les joueurs ne doivent pas être obligés de sacrifier leurs meilleures pièces pour franchir cette étape.
- Condition de fin : une action de gestion présentée et réalisée (réparation, amélioration ou recyclage selon le contexte), puis victoire. Prévoir une action gratuite réalisable si l'inventaire est pauvre.
- Recette : réparation conforme aux quatre slots minimum, récupération partielle sans duplication, démantèlement confirmé, portefeuille correct après recyclage.
Boucle 7 - 7 à 8 minutes : améliorer le détecteur
- Débloquer une amélioration accessible avec les pièces d'or à tête de mort. L'amélioration augmente réellement la portée et/ou révèle des points plus profondément enfouis. Ne pas introduire plusieurs arbres de progression.
- Montrer immédiatement une découverte auparavant inaccessible à proximité d'une zone déjà connue. Les avantages du détecteur sont lisibles par son comportement, pas uniquement par une statistique.
- Les gains disponibles doivent permettre l'achat même après des dépenses facultatives raisonnables ; les combats rejouables offrent une solution de secours.
- Condition de fin : amélioration obtenue, nouvelle découverte détectée et victoire.
- Recette : la même découverte profonde est indétectable avant, détectable après ; l'amélioration persiste après chargement.
Boucle 8 - 8 à 10 minutes : armes
- Débloquer le slot Weapon, facultatif. Introduire une première arme garantie (par exemple une hache ou une épée), puis des variations.
- Une arme compatible peut être équipée si la créature possède au moins un bras. En cas de perte du dernier bras, l'arme est inutilisable jusqu'à remplacement d'un bras ou retrait de l'arme. Ne jamais générer de bras de substitution. Une créature sans bras reste valide sans arme.
- L'arme modifie visuellement la créature, le comportement d'attaque et les dégâts réellement calculés. Ne pas modifier le minimum anatomique requis.
- Condition de fin : slot débloqué, possibilité d'équiper une arme présentée, puis victoire. L'arme reste optionnelle.
- Recette : arme équipée visible et utilisée, comportement de secours sans arme, retrait propre et récupération selon les règles de propriété.
Boucle 9 - 10 à 12 minutes : tombes spéciales
- Introduire des tombes spéciales, distinguables dans le monde et par le radar. L'excavation peut durer légèrement plus longtemps, avec un feedback renforcé, sans nouveau contrôle à apprendre.
- Garantir une première tombe spéciale contenant une pièce Rare ou supérieure et/ou un trésor significatif en pièces d'or à tête de mort. Ne pas faire dépendre la progression d'un tirage légendaire.
- Ces tombes sont moins fréquentes que les points ordinaires et enrichissent l'exploration ; leur distribution est configurable par secteur.
- Condition de fin : première tombe spéciale excavée, puis victoire.
- Recette : type spécial distinct, loot conforme, feedback compréhensible, pas de réutilisation infinie du premier loot garanti.
Boucle 10 - 12 à 14 minutes : premier boss et nouvelle zone
- Introduire un ennemi boss de silhouette plus imposante et doté d'une attaque identifiable (exemple : frappe chargée de zone). Il s'agit toujours d'un combat automatique.
- Le boss teste l'armée, sans exiger une combinaison anatomique unique. Il doit être battable grâce aux possibilités déjà introduites, avec des résultats différents selon la composition.
- La victoire attribue une récompense significative et rend disponible l'achat d'un nouveau secteur. L'accès physique reste payant en pièces d'or à tête de mort, conformément à la règle économique validée. Calibrer la récompense du boss pour rendre le paiement atteignable.
- Le nouveau secteur révèle des tombes et découvertes inédites, avec un indice sur la prochaine mécanique.
- Condition de fin : boss vaincu et secteur 3 acheté. En cas d'échec, retour au laboratoire avec les règles de récupération habituelles ; nouvelle tentative possible.
- Recette : boss réellement simulé, porte conditionnée par victoire et monnaie, victoire enregistrée une seule fois, possibilité de réparer et recommencer.
Boucle 11 - 14 à 17 minutes : reliques et pouvoirs
- Débloquer le slot Relic, facultatif et indépendant du slot Weapon. Donner une première relique garantie.
- Une relique peut fournir un pouvoir simple à effet réel (exemple : bouclier temporaire ou explosion magique périodique). Elle est représentée comme un petit objet attaché au torse ou intégré à la table puis à la créature, sans créer de slot dorsal.
- Ne pas confondre les attaques propres aux parties anatomiques, disponibles auparavant, et les effets spécifiques des reliques.
- Limiter le nombre d'effets initiaux ; prévoir un système réutilisable de capacités avec déclencheur et recharge paramétrables.
- Condition de fin : relic slot débloqué, première relique découverte et possibilité d'équipement présentée, puis victoire.
- Recette : activation observable de l'effet, effet réellement pris en compte, emplacement optionnel, retrait et récupération corrects.
Boucle 12 - 17 à 20 minutes : synergies anatomiques
- Introduire des synergies entre certaines parties, basées sur des familles ou tags de capacité. Par exemple, plusieurs parties de dragon peuvent renforcer un souffle ; une association chevalier/golem peut améliorer la résistance.
- Montrer un feedback immédiat sur la table lorsqu'une synergie s'active ou se désactive. Limiter l'UI à une indication claire et une courte description de l'effet.
- Les synergies ne doivent pas rendre l'hybridation inutile : prévoir des synergies inter-familles, pas uniquement des bonus d'ensemble complet.
- Réutiliser la réserve existante ou des découvertes garanties pour permettre au joueur d'expérimenter. Ne pas exiger une combinaison rare unique pour finir cette boucle.
- Condition de fin : mécanique présentée et victoire sur un encounter final représentatif. La progression post-tutorielle reste ouverte, le joueur peut créer, réparer, recycler, acheter, explorer et combattre librement.
- Recette : activation et désactivation des bonus, calcul cohérent entre table et combat, pas de cumul accidentel, absence de soft-lock lorsque toutes les étapes sont terminées.
8. Architecture technique et persistance
8.1. Principes
S'appuyer sur les conventions déjà présentes dans le projet. Si aucun système n'existe, utiliser des composants Unity simples, des services métier C# testables et des ScriptableObjects pour les définitions de contenu. Ne pas transformer le prototype en framework générique. Éviter les singletons globaux incontrôlés, la logique métier dans les boutons, les recherches globales par frame et les dépendances circulaires.

Séparer les règles de gameplay de leur présentation. Les composants Unity gèrent l'input, les animations, les effets et la représentation des états ; la logique métier gère l'inventaire, la création, le calcul de puissance, le combat, les transactions et la progression. Une animation interrompue ne doit pas empêcher une opération déjà validée de terminer correctement.
8.2. Responsabilités suggérées (adapter les noms au dépôt)
Domaine	Responsabilité
PlayerMovement	Joystick et déplacement
Detection / Excavation	Portée, révélation, progression et consommation des points
Loot / Inventory	Définitions, instances, sac, réserve, transferts et récupération
Codex	Historique des découvertes
CreatureAssembly	Brouillon, compatibilité, réservations, validité anatomique
CreatureStats	Calcul pur des statistiques, pénalités et synergies
CreaturePresentation	Squelette commun, meshes, animation et capacités visuelles
Reanimation	Machine à états, transaction de création ou réparation, caméra
Army	Créatures disponibles, engagées, tombées, retrait et sélection
Combat	Encounters, ciblage, attaques, dégâts, résultat unique
LaboratoryManagement	Réparation, amélioration, démantèlement, recyclage
Wallet / SectorUnlock	Monnaie, achats et accès aux secteurs
Progression	Étapes et conditions, loot garanti, déblocages, guidage
Save	Snapshot versionné, validation, restauration, migration


Les ScriptableObjects de définition ne doivent jamais être modifiés comme inventaire persistant en runtime. Utiliser des identifiants stables, pas des indices d'array ou des références de scène sérialisées comme identifiants de sauvegarde. Séparer les données statiques des instances runtime et des données persistantes.
8.3. États et événements
Définir des transitions explicites et valides. Exemples : point d'excavation Hidden -> Revealed -> Digging -> Excavated -> Collected ; machine Empty/Invalid -> Ready -> Charging -> Charged -> Discharging -> Completed ; créature Draft -> Alive/Ready -> InCombat -> Alive/Ready ou Fallen -> Repaired/Ready ou Dismantled. Les noms et les états exacts peuvent être adaptés.

Prévoir des événements typés, limités aux domaines utiles : ItemRevealed, ItemExcavated, ItemCollected, InventoryDeposited, CreatureCreated, CreatureRepaired, CombatStarted, CombatResolved, CoinsChanged, SectorUnlocked, ProgressionStepCompleted, FeatureUnlocked. Les événements servent à la présentation, à la progression et au diagnostic ; ils ne doivent pas réexécuter une transaction déjà appliquée. Éviter un bus d'événements complexe si des interfaces ou événements C# locaux suffisent.

La progression doit être data-driven : identifiant stable de l'étape, conditions, contenus garantis, fonctionnalités débloquées, encounter cible. Les états et événements réels déterminent l'étape suivante. Ne pas disperser des tests du type if (level == 7) dans chaque composant.
8.4. Sauvegarde
Sauvegarde locale versionnée et restaurable. Persister au minimum : monnaie, secteurs, amélioration du détecteur, étape et fonctionnalités débloquées, loot garanti déjà distribué, points d'excavation pertinents, items en attente au sol et dans le sac, réserve, Codex, brouillon d'assemblage et réservations, armée, carcasses, résultats de combat déjà crédités, identifiants nécessaires à l'intégrité.

Sauvegarder aux transitions importantes (collecte, dépôt, création, résolution de combat, achat, réparation, recyclage, déblocage) et lors de la mise en pause de l'application. Éviter une écriture disque à chaque frame. Prévoir écriture temporaire puis remplacement/validation, ainsi qu'un fallback simple en cas de sauvegarde corrompue.

Si l'application ferme pendant un combat non résolu, revenir à l'état antérieur au combat sans récompense et sans résultat partiel (politique provisoire du prototype). Si le résultat a déjà été validé, restaurer le résultat sans le recréditer. Même logique de reprise pour la réanimation. Les transactions sont idempotentes, y compris au rechargement. Une sauvegarde ancienne ne doit pas silencieusement effacer la progression ; traiter sa version explicitement.
8.5. Contraintes mobile et UI
- Orientation portrait, safe area respectée, zones de toucher confortables et aucune interaction obligatoire avec deux doigts. Gestion des conflits entre joystick, drag and drop et boutons.
- Caméra et UI cohérentes selon les états Exploration, Assembly, Reanimation, Combat, Management. Le joueur ne doit pas se déplacer derrière une UI modale. Retour explicite vers l'exploration.
- Préférer les indications du monde, silhouettes, icônes et animations. Textes courts uniquement là où ils sont nécessaires. Pas de menu envahissant au démarrage.
- Budget graphique provisoire adapté au mobile : limiter effets et lumières temps réel, pooling des objets récurrents (loot, effets, projectiles si utile), éviter allocations par frame, adapter le nombre de créatures et fantômes visibles. Ne pas imposer 60 FPS sans profilage ; viser une expérience fluide avec 60 FPS sur appareil de référence si possible et un plancher cible de 30 FPS sur appareil modeste.
- Tester sur plusieurs résolutions portrait, avec safe areas. Les objectifs de taille et de performances doivent être mesurés sur appareil lorsqu'un appareil est disponible.
- Les réglages de caméra, portées, vitesses, prix, probabilités, durées et limites doivent être modifiables sans réécrire la logique métier.
8.6. Instrumentation de test et équilibrage
Prévoir des traces locales et des événements exploitables plus tard par un SDK analytics, sans intégrer de service tiers maintenant. Événements minimum : début de partie, première détection, première excavation, dépôt, entrée à la table, création (avec masque anatomique et familles), déclenchement de décharge, combat lancé/résolu, carcasse créée, réparation, recyclage, achat de secteur, étape franchie. Inclure l'identifiant de l'étape, la durée de session et les données gameplay non personnelles utiles. Éviter de logger chaque frame.

Permettre de démarrer une partie neuve, d'inspecter l'état et de réinitialiser les données en environnement de développement uniquement. Prévoir des scénarios de test déterministes des découvertes et combats. Une possibilité de sauter à une étape pour recette est acceptable dans un outil de debug séparé, jamais dans l'expérience joueur de production.

Mesurer les temps première découverte, première réanimation, premier combat et déblocages successifs ; nombre de retours au laboratoire, taux de défaite, assemblages incomplets, utilisation des différentes familles, difficultés de collecte et éventuels blocages économiques. Ne pas inventer de métriques de rétention réelles avant les tests avec des joueurs.
9. Lots de développement et critères de recette
Lot 1 - Boucle verticale jouable (à implémenter maintenant)
Périmètre : boucle 1 et fondations strictement nécessaires. Cimetière graybox, joueur et joystick, caméra, radar, excavation, collecte, dépôt, réserve, Codex minimal, assemblage des six slots, validation anatomique générique, réanimation en deux actions, armée minimale, combat 1 contre 1 réellement simulé, récompense, conséquences d'une défaite et sauvegarde des états essentiels.

Prévoir le modèle de données des membres absents et la règle de validité dès ce lot. Pour les masques incomplets acceptés avant leur présentation à la boucle 2, fournir au minimum une locomotion et une attaque de secours fonctionnelles, même sommaires. Le lot 2 améliorera leurs animations et leur présentation. Ne pas implémenter les armes, reliques, synergies, boss ou nouveaux secteurs complets maintenant. Prévoir les points d'extension sans anticiper leurs UI ou leur contenu.

Critères obligatoires :
- Une nouvelle partie commence immédiatement dans le cimetière. Première découverte proche et garantie.
- Les six pièces requises peuvent être obtenues, déposées et assemblées sur la table dans une seule boucle.
- La machine ne peut pas se déclencher avec une configuration invalide. La charge ne déclenche pas automatiquement la décharge. Le déclenchement crée exactement une créature et consomme exactement les pièces sélectionnées.
- La première créature est visible sur la table, lors de sa réanimation et au rassemblement, avec un modèle réellement modulaire. Un remplacement de partie modifie son apparence et ses caractéristiques.
- Un combat peut être lancé avec une seule créature et est résolu en appliquant réellement les dégâts. Récompense unique en pièces d'or à tête de mort ; survivant conservé ; défaite non bloquante.
- Le joueur peut revenir au cimetière, collecter de nouveau, créer une nouvelle créature, et rejouer un combat. Ne pas rendre le lot 1 uniquement jouable via un chemin de tutoriel à usage unique.
- Les sauvegardes et reprises ne dupliquent ni la créature, ni les parties, ni la récompense. Les carcasses minimales sont conservées et une solution de secours existe dès ce lot.
- La boucle est jouable depuis une scène de départ documentée, sans dépendance manquante ni manipulation de l'Inspector pendant le jeu. Si Unity est disponible, exécuter les tests et au moins une validation Play Mode. Si un téléphone/build est disponible, mesurer le rythme réel ; sinon marquer ces cibles comme non vérifiées.
Lot 2 - Créatures incomplètes, hybridation, première extension (boucles 2 à 4)
Comportements des 16 masques valides, locomotions et attaques alternatives, asymétrie réellement visible, plusieurs familles, raretés, Codex consultable, secteur 2 achetable et loot rare garanti. Valider tous les masques, la reprise après paiement, la conservation de la réserve et la progression après chaque encounter. L'ordre des événements de déblocage doit correspondre à la section 7.
Lot 3 - Armée et entretien (boucles 5 et 6)
Combat multi-unités, sélection minimale, capacités de déploiement, retour des survivants, gestion des carcasses, récupération partielle, réparation, amélioration et recyclage. Tester plusieurs morts simultanées, défaite totale, récupération puis création, réparation d'une carcasse incomplète et retrait d'un équipement intact. Aucune duplication possible ; aucune perte non prévue du Codex ou de la monnaie.
Lot 4 - Exploration enrichie et armes (boucles 7 à 9)
Amélioration du détecteur, points profonds, armes optionnelles, nouvelles tombes spéciales, nouvelles récompenses. Tester la détection avant/après amélioration, l'arme avec/sans bras, l'intégrité des loot garantis, la possibilité de financer les dépenses nécessaires par le gameplay gratuit.
Lot 5 - Boss, reliques, synergies (boucles 10 à 12)
Boss simulé, achat du secteur 3 après victoire, pouvoirs des reliques, synergies, rencontre finale, boucle libre au-delà des 20 premières minutes. Tester que la progression reste jouable sans configuration unique et que les pouvoirs influencent réellement les résultats. Effectuer un parcours complet de la première minute à la fin de la boucle 12. Relever les temps et les écarts par rapport aux objectifs. Ajuster les paramètres, pas les règles validées, sans accord du développeur.
Tests transversaux à maintenir au fil des lots
1. Les 64 masques anatomiques sont évalués : 16 valides et 48 invalides. Une arme/relique n'influence pas ce résultat. Tester les variantes gauche/droite et les combinaisons de handicaps.
2. Une instance ne peut jamais être consommée deux fois, réservée par deux assemblages, récupérée deux fois ou recyclée après avoir été équipée. Le Codex reste déverrouillé après utilisation ou perte.
3. Interrompre le creusage, remplir le sac, quitter la table, appuyer deux fois sur les boutons, annuler la charge, fermer/recharger pendant la décharge : vérifier l'intégrité de l'état.
4. Aucun combat ne peut utiliser une créature tombée, sans anatomie valide ou déjà engagée. Les attaques nécessitant un membre absent ne sont jamais exécutées. Le résultat et la monnaie sont crédités une seule fois.
5. Tester une défaite totale, un portefeuille à zéro, une réserve vide, une carcasse avec trop peu de pièces pour être réanimée : le joueur peut toujours repartir explorer et revenir à un état jouable.
6. Tester achats valides, fonds insuffisants, doubles clics, accès prématuré, ouverture persistante et découverte interdite dans un secteur fermé.
7. Vérifier que les étapes ne dépendent pas du temps passé, que les récompenses uniques ne se répètent pas et que le passage à l'étape suivante ne peut pas être déclenché plusieurs fois.
8. Utiliser des tests unitaires pour les règles métier et, lorsque possible, des tests Play Mode pour les transitions, scènes, UI et interactions. Les résultats doivent être réellement exécutés et rapportés avec leur statut.
10. Documents et livraison attendue
Conserver le présent document comme référence maîtresse, par exemple docs/GAME_DESIGN.md ou à l'emplacement déjà utilisé par le projet. Éviter de dupliquer intégralement la conception dans plusieurs fichiers contradictoires. Créer ou adapter :
- AGENTS.md : consignes spécifiques de développement, architecture et méthode de test, sans écraser d'éventuelles instructions existantes.
- docs/PROGRESSION.md : matrice des 12 boucles, conditions, contenus garantis, valeurs et état d'implémentation, synchronisée avec la référence maîtresse.
- docs/TECHNICAL_DESIGN.md : architecture réelle, décisions techniques, diagramme textuel des transitions, conventions des rigs, schéma de sauvegarde, limites identifiées.
- docs/BALANCING.md : paramètres modifiables et valeurs initiales réellement implémentées, coûts/récompenses, hypothèses de rythme et cas de secours.
- docs/ROADMAP.md : lots, critères de recette et dépendances, avec distinction Not started / In progress / Implemented / Tested / Validated. Ne pas confondre implémenté et testé.
- docs/ART_DIRECTION.md : simple placeholder indiquant que la direction artistique est à définir ultérieurement ; ne pas inventer de charte finale ni de références supplémentaires.
- docs/DEV_HANDOFF.md : procédure de lancement, scène de départ, contrôles, chemin de reset des données de test, commandes de tests disponibles, travail effectué, limites et prochain lot.
À la fin de chaque lot, fournir un compte rendu concis contenant :
- les fonctionnalités effectivement implémentées et les fichiers principaux concernés ;
- les décisions techniques et d'équilibrage prises, clairement distinguées des décisions validées par le développeur ;
- les résultats des tests exécutés et les tests non exécutés avec leur raison ;
- les instructions exactes permettant de reproduire le parcours de recette ;
- les défauts connus, limitations des placeholders et risques restants ;
- la mise à jour de la roadmap, avec le prochain lot à valider.
Ne pas effectuer de commit, push, publication sur store ou modification irréversible du dépôt sans consigne explicite. Ne pas installer de dépendance payante ni modifier la version Unity sans justification et accord. Ne pas masquer les erreurs. Si une règle de conception est ambiguë mais non bloquante, prendre la décision minimale, la rendre configurable et la documenter. Si elle contredit une décision validée, ne pas la changer silencieusement.
11. Ordre d'exécution immédiat
Commencer maintenant par l'audit du projet, puis construire le lot 1 jouable. Priorité absolue : faire fonctionner une boucle complète de l'exploration jusqu'au résultat du premier combat, avec des placeholders, une logique fiable et une base réutilisable pour les lots suivants. Ne pas s'arrêter à la rédaction de fichiers Markdown, ni passer du temps à peaufiner la DA. S'arrêter ensuite à la recette du lot 1 et présenter au développeur les résultats réels, le parcours de test et les points nécessitant sa validation.
