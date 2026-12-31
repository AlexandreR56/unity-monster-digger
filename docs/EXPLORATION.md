# Détection et excavation

Dans [Main.unity](../Assets/MonsterDigger/Scenes/Main.unity), partir de l’allée
avec le joystick ou les flèches. Le détecteur pulse automatiquement et accélère
à proximité d’une trouvaille. Son rayon maximal est de 1,93 unité. L’onde
révèle un losange clair au sol. S’arrêter
dessus déclenche la fouille au bout d’un court temps d’immobilité. Un mouvement
interrompt et réinitialise la fouille. La trouvaille reste disponible.

La fouille dure trois secondes. La main gauche rejoint le manche, puis le
fossoyeur plante la pelle, la ressort et projette la terre devant lui à
chaque coup. L’arc au sol, les projections de terre et le léger rapprochement
de la caméra accompagnent le geste. À la fin, l’objet jaillit avec des étincelles, puis rejoint
automatiquement le sac si le joueur est encore proche. Une trouvaille non
récupérée reste visible près du trou. Le sac contient dix objets au départ,
puis 14, 18 ou 22 avec les améliorations. Le compteur plein pulse en rouge
jusqu’à 142 % de sa taille. Le sac affiche quatre cases par ligne et défile
verticalement quand la place manque. Les commandes de réanimation restent
en dehors de la zone de défilement.

**Du sac au laboratoire**

Sous la grille du sac, **CLOSE** à gauche ferme le menu. **CRAFT** à droite
reprend le cadre vert à tête de mort du laboratoire (`ReviveFace.png`).
**CLOSE** mesure 135 unités de haut et **CRAFT** 216. Le texte de CLOSE est
centré dans son bouton et aligné avec CRAFT, en taille 68.
Le compteur **X/6 PARTS** compte unecompte une
fois chaque emplacement anatomique disponible dans le sac ou en réserve au
labo. Il se recalcule après chaque abandon de pièce.

En zone sûre hors combat, dès la première pièce disponible, **CRAFT** ferme
le sac et lance le même aller-retour caméra de 2,85 s que le tutoriel. Le
joueur reste sur place. Au retour, la flèche vers le laboratoire rebondit
pendant 0,48 s puis reprend sa pulsation. Le guidage demandé se termine à
l’entrée du labo ou à la sortie de la zone sûre. Un aperçu avant 6/6 laisse
disponible le tutoriel automatique du premier ensemble complet.

Pour le funnel ByteBrew, `lab_preview` indique l’origine (`source=bag` ou
`source=tutorial`) et le nombre d’emplacements distincts (`parts`).
L’entrée effective en assemblage déclenche `screen_open` avec `page=laboratory`.

**Sac plein et emplacement vidéo**

Quand le sac est plein, **FULL** apparaît sur la pièce à portée lors d’une
tentative de ramassage et disparaît en s’éloignant. À chaque entrée, la pièce
fait un seul petit aller-retour latéral de 0,18 s avec le son du sac plein.
Toucher le cartouche noir à 54 % d’opacité ouvre le sac en bas de la grille.
Les cartouches se décalent en cas de superposition. Une pièce jetée à la main
attend toujours que le joueur quitte sa portée avant de redevenir récupérable.

La case **FREE SLOT**, avec la caméra centrée sous le texte, suit les cases utilisables, sur une nouvelle
rangée si nécessaire. Elle affiche **NO AD** tant que l’offre est indisponible.
Une vidéo récompensée confirmée accorde une place permanente. La case vidéo
avance alors d’un cran. Fermer sans récompense conserve la capacité actuelle.
À la reprise, une pièce à portée entre dans le sac dès qu’une place se libère.
Avec deux pièces et une place libre, la seconde conserve **FULL**.

Le champ `rewardedBagSlots` de la sauvegarde d’exploration compte les places
acquises par vidéo. Il vaut zéro pour les anciennes sauvegardes. Seule la
réinitialisation de la progression efface ce bonus. Voir le [marchand](MERCHANT_V1.md)
pour le cumul avec les achats.

Au nord-est de la tente du laboratoire, la dalle **LEGENDARY** reprend le fond
violet, le cadre doré et l’icône vidéo des cages. Le repère **Legendary Dig Point**
dans **Laboratory Terrace** fixe l’emplacement. Dès que le fossoyeur monte sur
la dalle, le marqueur doré révèle la parcelle, même avec le détecteur coupé.
Avec une vidéo disponible et une place libre, **STAY FOR VIDEO** annonce
la récompense. Rester deux secondes près de la parcelle remplit la jauge.
Partir avant son terme annule la demande. Toucher la dalle ou la parcelle
permet d’approcher puis de creuser sans attendre la jauge. La vidéo est
demandée après la présentation de la pièce. Aucun interstitiel de fin de
fouille ne s’applique à cette parcelle.

Sans vidéo disponible ou avec un sac plein, la fouille reste possible après
0,45 s à l’arrêt. La pièce reste au sol. **NO AD** indique l’indisponibilité.
**WATCH VIDEO** permet de réessayer en touchant la pièce ou la dalle.
Sac plein, **FULL** ouvre le sac et **FREE SLOT** y annonce **LEGENDARY**.
Toucher directement la dalle **FREE SLOT + ITEM** ou la pièce à portée
utilise la même offre. Une seule confirmation ajoute la place et la pièce.
La pièce rejoint la réserve à l’entrée au labo. Le tirage aléatoire du
catalogue reste en rareté **Legendary** pour chaque nouvelle offre.
La pièce déterrée est conservée après fermeture sans récompense ou relance du
jeu. L’offre se réarme après une sortie de la zone sûre suivie d’un retour.

Les présentations de fouille et de combat passent à l’écran dans l’ordre
d’arrivée. Si un sarcophage s’ouvre pendant une fouille, la seconde pièce
attend son tour sans être visible ni ramassable. Chacune rejoint le sac
si le joueur est à portée et dispose d’une place. Sinon, elle reste au
point de découverte. La sauvegarde enregistre les pièces en attente comme
déterrées pour les retrouver sur place après une relance.

Les fenêtres du bandeau inférieur s’ouvrent depuis le bouton sélectionné
en 0,23 seconde et s’y replient en 0,18 seconde. La transition utilise
le temps réel pour se poursuivre pendant la pause du jeu.

Le transfert du sac commence à l’entrée effective dans le laboratoire.
Passer à côté du bâtiment, consulter l’aperçu ou rester sur une pièce avec
le sac plein conserve le contenu et le compteur. Une fois la table fermée,
les pièces physiques libres rejoignent le sac. Les emplacements réservés sur
la table et les sources équipées restent associés à leur montage. La reprise
rend aussi les pièces physiques libres des anciennes parties dans la limite
de la capacité du sac. Le surplus reste disponible en réserve.
Le trou final reprend l’illustration de la couche de Terrain dominante au
point de fouille, avec une variante pour chacune des cinq tuiles.

Le HUD utilise GUI-TheStone. Les quantités de l’inventaire et des quêtes
proviennent de la collecte et de la réserve sauvegardées. Les compteurs
natifs du kit sont superposés en haut à droite. La police et les proportions
suivent la [référence du kit](../art-source/ui/references/stone-counter-layout.png).
Les fonds sont à 50 % d’opacité. L’or lit le portefeuille Brototo et les
diamants démarrent à 0. Les écrans de créatures, combat
et compétences affichent un verrou.
Les contrôles audio agissent sur le mixer avec les réglages Brototo.

Le départ contient sept points. Deux points supplémentaires suivent l’état
des grilles des secteurs 2 et 3. Les objets sont des os et crânes de travail
issus du kit **Adorable 3D Items**. La réserve enregistre le dépôt et gardera ces
objets pour le futur assemblage.

Les deux outils ont été générés par Meshy T2.5 à partir des
[vues de face isolées](../art-source/characters/gravedigger/accessories/fronts).
Le coût réel est de 30 crédits. Les copies Unity ont un albédo 1K et
QuickOutline à 1,5. Le détecteur compte 1 199 triangles et la pelle 1 197.
Les fichiers Meshy originaux restent dans les deux dossiers
`art-exports/meshy/gravedigger-detector` et `art-exports/meshy/gravedigger-shovel`.

Les expressions proviennent de la planche du fossoyeur. Surprise à la
révélation, concentration puis effort au creusage, joie au déterrage et au
dépôt, frustration quand le sac empêche de récupérer un objet. Les sprites
regardent la caméra. Les poses des mains utilisent l’IK Humanoid du contrôleur
existant. La pose du détecteur se règle dans `Exploration Equipment` dans la
scène. Les mains visent ses poignées sans modifier la position, la rotation
ou l’échelle de l’outil. La pelle reprend la pose initiale et l’échelle réglées
dans `Main`. Les deux mains suivent le manche par IK pendant les coups.
Les sons de découverte, collecte et dépôt passent par le mixer
Brototo. Un bip et un impact courts accompagnent le détecteur et la pelle.

## Réinitialiser la progression

Dans la hiérarchie de `Main`, sélectionner **GameManager**. Dans l’Inspector,
faire un clic droit sur l’en-tête du composant **Gravedigger Exploration**,
puis choisir **Effacer la progression**. La commande supprime la sauvegarde
d’exploration et le portefeuille configuré sur le même GameManager, avec
leurs fichiers temporaires et copies de secours. Les trouvailles, créatures,
découvertes, victoires, coffres, délais, achats et soldes repartent de zéro.
Les réglages audio et les autres profils restent intacts.

En Play Mode, la commande arrête la session. Relancer Play pour repartir dans
la zone sûre. Pour reproduire une première partie, laisser les options de test
`Unlock All Gates` et `Unlimited Assembly Parts` désactivées.

## Vérifications

Dans une copie isolée de `Main`, Play Mode a validé le cas d’un sac à 10/10
à 1,35 m du point de dépôt, devant une tête déterrée. Plusieurs contrôles
consécutifs laissent la tête au sol et le compteur à 10/10. L’action **FULL**
ouvre le sac. Après une réanimation avec six pièces, le HUD indique 4/10
puis 5/10 pour un ramassage unique de la tête. Avec quatre pièces montées,
le même parcours donne 6/10 puis 7/10. Les identifiants des doublons ont été
comparés. Après rechargement, les sept objets libres ont été retrouvés et
une vraie fouille de tête a fait passer le compteur de 7/24 à 8/24.

En simulation dans l’éditeur, l’échec vidéo a laissé la capacité à 10 et la
double confirmation a ajouté une seule place. Deux places vidéo ont persisté
après reprise et les trois achats du marchand ont fait passer la capacité de
12 à 16, 20 puis 24. À 24/24 après relance, le raycast de l’interface touche
**FULL** avant le joystick. Un clic simulé ouvre le sac, la récompense vidéo
simulée affiche 24/25 puis la fermeture permet de prendre la tête une seule
fois à 25/25. Le réseau publicitaire réel, les gestes physiques et la lisibilité
sur écran mobile restent à contrôler sur téléphone.

Dans l’éditeur, la scène a été rouverte et la boucle simulée avec un fichier
de sauvegarde isolé. Le contrôle couvre la cadence, les grilles, la reprise
après une fouille interrompue, la collecte unique, le sac plein, le dépôt et
la restauration d’un objet stocké et d’un objet laissé au sol. Les cinq
variantes de trous et la commande de reset ont été contrôlées sur une
sauvegarde isolée. Le mouvement
continu et le ressenti tactile restent à valider en Play Mode et sur mobile.
