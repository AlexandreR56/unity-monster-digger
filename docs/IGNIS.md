# Ignis · Terres infernales

Le [cahier des charges du monde 6](ZONE_06_BRIEF.md) est intégré à `Main`. La scène additive `Zone06_InfernalLands` se charge à l’approche du portail de Sylva après Varko. La carte permet ensuite de revenir au sud du plateau A. Azrak ouvre la porte des Ruines des titans. La barrière au bout du passage protège la fin du contenu jouable.

## Essai dans Main

1. Ouvrir `Assets/MonsterDigger/Scenes/Main.unity`. Avec la victoire sur Varko, traverser la porte nord de Sylva ou choisir Ignis sur la carte. Pour un accès direct dans l’éditeur, cocher **GameManager → Gravedigger Exploration → World Testing → Unlock All Gates**. Ce réglage ouvre aussi la sortie d’Azrak. Le laisser désactivé pour vérifier les verrous.
2. Chercher le coffre libre à gauche de l’arrivée. Suivre la piste vers le nord et traverser les ponts 02 et 05 gratuitement.
3. S’arrêter sur la dalle du pont 07, interrompre le paiement, puis revenir le finir pour atteindre Azrak. Les trajets latéraux mènent aux deux plus gros coffres. Un retour à pied ou par la carte reste possible.
4. Rapportées au labo, les pièces du Cendré et du Garde infernal se combinent avec les anciennes familles. Essayer un torse de Garde, des jambes de Cendré et une tête déjà en réserve.

## Plateaux et récompenses

Les fouilles du tableau indiquent le tirage local. Chaque fouille conserve son emplacement anatomique. Les gardes protègent l’approche des coffres, qui s’ouvrent à proximité selon la règle commune. Chaque gain en or du tableau ne peut être encaissé qu’une fois.

| Plateau | Accès et sorties | Fouilles locales | Rencontres et gains en or |
|---|---|---|---|
| A · Lisière des cendres | Sylva, 01, 02 | Cendré, tête et torse | Éclaireur 20, coffre libre 20 |
| B · Carrière de soufre | 01, 03 | Cendré, bras gauche | Mineur et banni 20 chacun, coffre 30 |
| C · Plaine du basalte | 02, 04, 05 | Cendré, bras droit et jambe droite | Coureur et guetteur 20 chacun, coffre 20 |
| D · Ruines des arches | 04, 06 | Garde, tête et torse | Garde de l’arche 26 |
| E · Vallon des cendres | 03 | Cendré, jambe gauche et Garde, bras gauche | Gardien cendré 20, coffre 75 |
| F · Sanctuaire infernal | 05, 07 | Garde, bras droit | Sentinelle et prêtre 26 chacun, coffre 35 |
| G · Belvédère du cratère | 06 | Garde, deux jambes | Geôlier et brute 26 chacun, coffre 100 |
| H · Arène du Diable | 07, portail nord | Aucune | Azrak 92, deux escortes à 22, tête légendaire de Garde et ouverture du portail |

## Ponts et sauvegarde

Les ponts 01 à 06 sont ouverts dès le chargement. Seul le pont 07 entre le
sanctuaire F et l’arène H compte comme objectif de construction sur la carte.
Les sept tabliers sont relevés de 3,5 cm au-dessus des sols aux raccords,
sans déplacer les colliders de marche.

La dalle de paiement est à 4,95 m du centre du pont côté F. Elle mesure 72 %
de sa taille initiale. À moins de 90 cm du centre de la dalle, le joueur paie
une pièce toutes les 0,1 s jusqu’à **50 pièces**. La pile représente au maximum
dix pièces et le chiffre indique le solde exact. Les cinq blocs remontent en
1,2 s avant le retrait de l’obstacle. Chaque débit utilise une transaction
`TryPurchaseCoinUpgrade` sur `ignis/bridge-07/50`. Un ancien pont entièrement
payé à 10 reste ouvert. Une ancienne avance de 1 à 9 pièces est déduite des 50.

Une flaque par plateau de A à G reprend le matériau animé du lac. Le contact
enflamme le joueur pendant cinq secondes de jeu, même après avoir quitté la
flaque. Chaque seconde enlève 2 PV. Le soin est suspendu, les effets ne se
cumulent pas et un joueur toujours dans la lave reprend feu à la fin du cycle.

La progression de la carte utilise les mêmes identifiants. Le chargement additif conserve Sylva tant qu’Ignis est chargé. Le retour attend la fin des combats et le retour des compagnons. Les petits décors sont activés autour du joueur dans un rayon de 52 m.

## Créatures et laboratoire

| Famille | Tête | Torse | Bras gauche et droit, chacun | Jambe gauche et droite, chacune |
|---|---|---|---|---|
| Cendré · Ashborn | 3 PV | 16 PV | 4 puissance, 3 PV | 6 vitesse, 3 PV |
| Garde infernal · InfernalGuard | 5 PV | 24 PV | 7 puissance, 5 PV | 3 vitesse, 5 PV |

Les autres valeurs de base valent 1, avant rareté et équipement. Le [bonus de provenance](ARMY_V1.md#difficulté-de-campagne) d’Ignis ajoute 20 de puissance et 56 PV sur six pièces. Le tirage des fouilles vise la famille locale dans 80 % des cas. Le reste puise dans les autres familles compatibles. La table du monde 6 donne 46 % commun, 30 % peu commun, 18 % rare, 5,2 % épique et 0,8 % légendaire avant bonus. Les fouilles des mondes 1 à 5 excluent les deux nouvelles familles.

| Adversaire | PV | Dégâts configurés | Intervalle | Anticipation | Vitesse |
|---|---:|---:|---:|---:|---:|
| Cendré en patrouille | 290 | 10 | 1,28 s | 0 s | 2,55 |
| Garde posté | 420 | 15 | 1,80 s | 0,26 s | 2 |
| Azrak | 1 050 | 17 | 1,75 s | 0,74 s | 2 |

L’onde d’Azrak brûle le joueur touché. Ses six parties servent au combat uniquement. Le reçu `encounter/ignis-azrak` déclenche le passage. La tête légendaire accordée appartient à la famille du Garde. La puissance recommandée est de 160. Une campagne sans aides reste nécessaire pour la calibrer.

## Production

Les [références originales](../art-source/environments/infernal-lands/) et le brief ont été archivés avant de vider le dépôt temporaire. Les dix vues séparées, les demandes, les résultats téléchargés et leurs empreintes sont conservés. Le coût total est de **120 crédits Meshy**.

| Génération | Crédits | Source | Intégration |
|---|---:|---:|---|
| [Cendré](../art-exports/meshy/ignis-ashborn/manifest.json) | 30 | 5 000 triangles | 6 pièces, 6 738 triangles après découpe |
| [Garde](../art-exports/meshy/ignis-infernal-guard/manifest.json) | 30 | 5 000 triangles | 6 pièces, 6 456 triangles après découpe |
| [Azrak](../art-exports/meshy/ignis-devil/manifest.json) | 30 | 5 000 triangles | 6 pièces, 6 790 triangles après découpe |
| [Pont de pierre](../art-exports/meshy/ignis-stone-bridge/manifest.json) | 30 | 5 000 triangles | 2 culées et 5 blocs issus du même modèle |

Blender 5.1.2 et Auto-Rig Pro ont produit [les 18 parties](../art-exports/meshy/ignis/rig/production.json) sur le squelette commun. Le profil de coupe des épaules préserve les plaques d’armure. Les couleurs de base ont été inspectées seules. Les textures sont plafonnées à 1 024 pixels à l’import, sans normal map. Le rendu des contours des créatures reste commun au jeu.

Le décor réemploie le générateur de falaises de Murka, les grands rochers, l’arche de pierre, les statues et les braseros du cimetière, les colonnes de Khepra et le portail de Sylva. Les quatre textures fournies ont été examinées en répétition 2 × 2 et 4 × 4. Le dallage répété évite le motif symétrique visible en miroir. Les cendres, le basalte et la lave utilisent des coordonnées déformées et un raccord miroir. Deux atlas fournissent les petits décors, le soufre et les transitions. La lave est animée à deux mètres sous le sol. Aucun modèle supplémentaire n’est requis pour jouer. Le trident, le volcan lointain et un grand cristal en relief restent facultatifs.

Le menu **Tools → Monster Digger → Install Ignis** régénère la scène, le prefab, les références de Main et le raccord de Sylva. Il est réservé à la production. Ouvrir Main suffit pour jouer.

## Recette initiale du 30 décembre 2026 (sept ponts payants)

Les tests ont utilisé Unity 6000.5.3f1 en Play Mode dans **Main** et des sauvegardes isolées. Le point de départ était une partie de test de Sylva au schéma 7 avec le reçu de Varko. L’équipe a été portée à huit compagnons avec cinq hybrides et le sac agrandi. Les parcours ciblés utilisent des repositionnements entre les points de test et des crédits contrôlés. Les traversées utilisent les déplacements du joueur et des compagnons. Le test de la table utilise le stock illimité de l’éditeur.

| Contrôle | Résultat observé |
|---|---|
| Arrivée et retour | Marche depuis Sylva jusqu’à Z 300,72. Reprise dans Ignis après fermeture de Unity. Voyage vers Sylva et retour par la carte. |
| Ancien portefeuille | Sept ponts fermés, chemins bloqués. Sortie d’Azrak verrouillée. |
| Paiement partiel | Avec quatre pièces, solde à zéro et six affichées. Après redémarrage de Unity, encore six à payer. Départ en cours de dépôt sans débit supplémentaire. |
| Interruption et double demande | Le tablier reste fermé pendant la remontée. Achat avec ancien niveau refusé. Relecture du portefeuille après le dernier débit et restauration du tablier sans second paiement. |
| Paiement complet | Quatre pièces puis 66 supplémentaires. Après paiement des sept dalles, solde nul et routes ouvertes dans les deux sens. Les sept ponts restent ouverts après déchargement, rechargement et redémarrage. |
| Armée | Les huit compagnons ont dépassé le bord opposé de chaque pont. Environ 7,1 à 7,4 s de jeu sur les six premiers. Sur le dernier, sept au repère après 10 s lors du premier passage. Avec une cible plus loin, le huitième a franchi le repère à 10,25 s. |
| Exploration | Chemin complet depuis A jusqu’aux douze fouilles et aux douze rencontres. Tête de Cendré déterrée. Coffre A à 20 pièces, toujours 20 après retour. |
| Squelette | 67 contrôles de poses de liaison et de poids, 496 échantillons de déformation sur la marche. Un Avatar et un Animator. Rotation maximale des pieds de 82,3° avant correction et 12° après. |
| Combinaisons | Deux familles complètes et deux hybrides alternés, mélanges avec squelette, Frankenstein, golem, démon, loup-garou et momie, variante sans jambes. Un hybride Cendré et Garde de puissance 15 assemblé et réanimé à la table. |
| Boss | Combat gagné, 22 pièces par escorte puis 92 pour Azrak, récompense anatomique au sol. Après l’animation, collision retirée, chemin complet à travers la porte et barrière de fin maintenue. |
| Android | Compilation des scripts joueur réussie avec `FoundationValidation.CheckAndroidPlayerScripts`. Aucun APK ni AAB produit. |

### Mesures et limites

- La projection horizontale des triangles de NavMesh accessibles dont le centre tombe sur les plateaux donne **7 686,85 m²** après ouverture des ponts, contre **7 571,78 m²** pour Sylva, soit environ 1,5 % de plus. La lave et les tabliers hors plateaux sont exclus.
- La surface d’Ignis était disponible en 0,17 à 0,20 s après l’approche en éditeur. Les ressources étaient déjà importées. Un échantillon de la dernière session indiquait 242 appels de rendu, 229 611 triangles et 830 Mio alloués dans Unity, projet et éditeur compris. Les nouveaux fichiers Unity représentent environ 41 Mio sur disque, avant construction du lecteur.
- Aucun appareil connecté à ADB. Les FPS, les temps CPU et GPU, la mémoire sur appareil, la taille installée, les performances à froid et les publicités en conditions réelles restent à mesurer. La recette ne couvre pas une campagne continue, chaque combinaison possible de membres ou tous les scénarios de fuite et de retour.
- Les [20 captures locales](../Temp-agent/Ignis/Ignis-captures.zip) incluent la [vue d’ensemble](../Temp-agent/Ignis/overview.png), le pont [avant](../Temp-agent/Ignis/before.png), [pendant le paiement](../Temp-agent/Ignis/during.png), [en construction](../Temp-agent/Ignis/building.png) et [après](../Temp-agent/Ignis/after.png), le [combat](../Temp-agent/Ignis/battle.png), la [table](../Temp-agent/Ignis/hybrid.png) et la [réanimation](../Temp-agent/Ignis/revival.png). La vue d’ensemble est une caméra de contrôle. Les vues de terrain montrent le rendu de la caméra de jeu sans surimpression du HUD. Le dossier de captures reste hors Git.
