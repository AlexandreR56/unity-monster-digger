# Progression et fouilles

| Monde | Butin des fouilles | Fin du parcours | Temps actif visé |
|---|---|---|---|
| 1 | Squelette, Frankenstein, loup-garou, base commune | Première résurrection et portail | 5–10 min |
| 2 | 80 % squelette | Ossor couronné | 15–20 min |
| 3 | 80 % Frankenstein | Frankenstein couronné | 25–30 min |
| 4 | 80 % momie | Setek, pharaon | 35–40 min |
| 5 | 80 % loup-garou | Varko couronné | 45–60 min |

- Les 20 % restants proviennent des autres familles complètes pour le même emplacement anatomique. Les têtes exclusives restent réservées à leurs récompenses.
- Dans la Safe Zone du premier monde, appliquer aux pièces communes une chance de promotion de 20 % rare bleu, 10 % épique violet et 5 % légendaire or avec étincelles. Les 65 % restants sont blancs.
- Accorder indicateur, contour du membre, sac et laboratoire.
- [ ] Chronométrer chaque territoire sur des parties normales en séparant exploration, assemblage, combats et retours. Ajuster les paramètres après mesure, sans minuterie bloquante.

## Contrôles Unity

En Play Mode, les traces `[Progression]` mesurent le temps de jeu depuis le début de la session ou le dernier jalon. Pour chronométrer une campagne, partir d’une sauvegarde neuve et conserver la session. Une relance remet ce chronomètre à zéro.

- [x] Sur 20 000 tirages par monde, 15 997 squelettes, 16 021 Frankenstein, 15 963 momies et 15 988 loups-garous. Les huit familles apparaissent et les emplacements sont conservés.
- [x] Sur 10 000 valeurs régulièrement espacées, les seuils de la Safe Zone donnent 6 500 communs, 2 000 rares, 1 000 épiques et 500 légendaires.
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
