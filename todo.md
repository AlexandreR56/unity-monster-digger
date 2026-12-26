# Progression et fouilles

| Monde | Butin des fouilles | Fin du parcours | Temps actif visé |
|---|---|---|---|
| 1 | Squelette, Frankenstein ou loup-garou à parts égales | Première résurrection et portail | 5–10 min |
| 2 | 80 % squelette | Ossor couronné | 15–20 min |
| 3 | 80 % Frankenstein | Frankenstein couronné | 25–30 min |
| 4 | 80 % momie | Setek, pharaon | 35–40 min |
| 5 | 80 % loup-garou | Varko couronné | 45–60 min |

- Les 20 % restants proviennent des autres familles complètes éligibles pour le même emplacement anatomique. Les têtes exclusives restent réservées à leurs récompenses.
- [ ] Chronométrer chaque territoire sur des parties normales en séparant exploration, assemblage, combats et retours. Ajuster les paramètres après mesure, sans minuterie bloquante.

## Rareté des fouilles

Taux de base en pourcentage, avant amélioration du marchand et garantie de départ.
Les mondes 1 à 5 sont jouables. Les lignes 6 à 12 sont prêtes pour les futurs sites.

| Monde | Commune | Peu commune | Rare | Épique | Légendaire |
|---|---:|---:|---:|---:|---:|
| 1 et zone sûre | 76 | 18 | 5 | 1 | 0 |
| 2 | 70 | 21 | 7 | 2 | 0 |
| 3 | 64 | 24 | 9 | 2,8 | 0,2 |
| 4 | 58 | 26 | 12 | 3,6 | 0,4 |
| 5 | 52 | 28 | 15 | 4,4 | 0,6 |
| 6 | 46 | 30 | 18 | 5,2 | 0,8 |
| 7 | 40 | 31 | 21 | 7 | 1 |
| 8 | 35 | 31 | 24 | 8,5 | 1,5 |
| 9 | 30 | 30 | 28 | 10 | 2 |
| 10 | 25 | 29 | 31 | 12 | 3 |
| 11 | 20 | 28 | 34 | 14 | 4 |
| 12 | 15 | 26 | 37 | 17 | 5 |

Le détecteur tire la rareté avant la famille. Les pièces peuvent monter en
rareté en gardant leur modèle. La priorité aux emplacements manquants au début
de la fouille conserve la rareté. Le [marchand](docs/MERCHANT_V1.md) agit sur
le poids des rares. Les boss garantissent une pièce légendaire.

En zone sûre, si aucune pièce rare ou mieux n’est sortie lors des cinq premières
fouilles terminées, la sixième donne au minimum une rare. Les détections, les
interruptions et les butins de combat ne comptent pas. La progression se conserve
après relance ou perte de l’armée et repart de zéro à la réinitialisation de la partie.

## Contrôles Unity

En Play Mode, les traces `[Progression]` mesurent le temps de jeu depuis le début de la session ou le dernier jalon. Pour chronométrer une campagne, partir d’une sauvegarde neuve et conserver la session. Une relance remet ce chronomètre à zéro.

- [ ] Vérifier dans Main les taux des cinq mondes avec les trois niveaux du marchand, la part locale de 80 % et la conservation des emplacements.
- [ ] Interrompre une fouille, relancer après cinq fouilles sûres sans rare et vérifier la sixième. Vérifier aussi la restauration des variantes peu communes et la remise à zéro de la garantie sur une nouvelle partie.
- [x] Restauration d’un torse légendaire après suppression du cache de variantes, un exemplaire et un contour or. Refus du deuxième reçu de victoire de Frankenstein.
- [ ] Valider les combats et la visibilité sur téléphone. Les jalons déclenchés par le test automatisé ne mesurent pas la durée réelle du jeu.

## Première création, équipement et combats

- [x] Vérifier en Play Mode les six emplacements, le survol de la table et le retour des commandes.
- [x] Acheter les trois extensions du sac et vérifier les limites de Command avec une horloge simulée.
- [x] Vérifier une mort définitive avec deux pièces et relecture de la sauvegarde.
- [ ] Mesurer trois heures de progression normale, les fonds disponibles pour finir le magasin et la durée des duels famille par famille.
- [ ] Contrôler en portrait sur téléphone la lisibilité des tapis, les effets de rareté, les attaques et le bouton du laboratoire.

## Arènes, carte et trésors

- [x] Vérifier les cinq paliers de Command avec une horloge de test et un portefeuille alimenté.
- [x] Contrôler les chemins vers les dix nouveaux coffres et sept nouveaux cercueils avec le NavMesh chargé.
- [x] Vérifier le gain unique du premier coffre, le verrou du marchand et le premier cercueil collectif.
- [x] Contrôler le retour guidé de Sylva à Luma après perte de trois compagnons.
- [ ] Jouer les quatre arènes avec des équipes de progression normale puis maximales sur Android.
- [ ] Reprendre une ancienne partie avec Command acheté, tester les coupures réseau et relancer après chaque type de trésor.
