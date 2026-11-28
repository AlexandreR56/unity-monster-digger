# Paramètres et équilibrage

## Réglages du socle

| Élément | Valeur | Où modifier |
| --- | --- | --- |
| Joystick | Amplitude 75, base 180 × 180, poignée 90 × 90 à 1080 × 1920 | Prefab Brototo `FloatingJoystick` |
| Déplacement | Zone morte 0,12, seuil de marche 0,60, marche 1,5 m/s, course 3 m/s | Composant `PlayerMovement` |
| Temps de réaction | Accélération 12, freinage 18 m/s², rotation 720 °/s, gravité −20 m/s² | Composant `PlayerMovement` |
| Lissage caméra | 0,18 s, inclinaison 45° et champ de vision 34° dans la scène | Caméra et `PlayerCameraFollow` |
| Portefeuille de test | Départ 0, crédit 5, débit 3 | `EconomyState` et `FoundationWalletPanel` |
| Daily Reward de test | 20 × numéro du jour, sur 7 réclamations, réclamation suivante au jour UTC suivant | `EconomyState` |
| Audio | 0 à 10, valeurs initiales 5, deux groupes du mixer | `GameAudioMix` |

## Hypothèses des futurs lots

Cibles à mesurer sur téléphone : premier indice en moins de 10 s, première
réanimation en moins de 60 s, combats généralement de 5 à 15 s. Les plages initiales
sont de 0,7 à 1,2 s pour le creusage, 1 à 2 s pour la charge et environ 3 s pour
la révélation. Le sac débute à 6 éléments et le déploiement à 1, puis 3 à la boucle 5.

Exemples à simuler : premières victoires 25–40 SkullCoins, secteur 2 à 80, détecteur
à 70, secteur 3 à 180 et boss à 100. Recyclage par rareté de 3, 5, 10, 20 et 40.
Le torse et la moitié arrondie au supérieur des pièces, torse compris, sont
conservés sur une carcasse selon la règle provisoire.

Les découvertes gratuites fournissent un torse et une combinaison viable même
avec un portefeuille vide ou après des défaites. Les rencontres rejouables et les
récompenses garanties doivent financer les accès obligatoires. Voir les sections 5
et 6 du [game design](GAME_DESIGN.md).
