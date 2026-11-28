# Images locales — outil distinct de SPAR3D

Le moteur stable-diffusion.cpp est installé sous ~/.local/share/local-image, avec
son propre Python/CUDA. Aucun package de l’environnement SPAR3D n’est modifié.
Commandes à lancer dans Ubuntu/WSL ; génération locale, sans abonnement ni API payante.

## Utilisation

Le fonctionnement par défaut est texte → image : aucune image d’entrée n’est nécessaire.
Écrire un prompt dans un fichier texte, puis :

```bash
~/.local/bin/local-image generate --model flux2-base \
  --prompt-file "$HOME/prompts/creature.txt" \
  --output "$HOME/3d-output/image-v01" --seed 56
```

FLUX.2 Klein Base 4B Q8 génère depuis du texte. Par défaut : 1024², 50 étapes,
CFG 4, Euler. Décrire le résultat complet et la pose souhaitée. Pour une retouche
explicitement demandée, ajouter --reference "/chemin/creature.png" permet aussi
de fournir un design existant ; cela ne garantit pas une fidélité parfaite.

Z-Image Turbo Q8 génère également depuis du texte : --model z-turbo.
Il utilise 8 étapes et CFG 1 et n’accepte pas --reference dans cet outil.
Pour comparer la génération depuis un prompt seul, ne fournir de référence à aucun moteur.
La galerie indique le modèle et les éventuelles références utilisées.

Le moteur adapte le placement mémoire au GPU disponible et garde une marge de 1 Gio.
Les transferts vers la RAM et le calcul segmenté peuvent ralentir la génération.
Le profil 1024² et Q8 privilégie la qualité ; la consommation réelle reste à observer.
Éviter de cumuler avec d’autres calculs GPU lourds. Le verrou est partagé avec SPAR3D
et les rendus de l’atelier local, à l’exception de commandes fournisseur lancées directement.

Sorties : image.png, prompt.txt, éventuelles références, manifest.json et engine.log.
Chaque dossier de sortie doit être nouveau ; un résultat existant n’est pas écrasé.
Le manifest conserve modèle, révisions, prompt, seed, paramètres et statut réel.
Choisir l’image dans [l’atelier](../local_art/README.md), puis lancer SPAR3D directement
depuis cette seule image et examiner les captures du maillage avant le rig.

## Installation et réutilisation

bash tools/local_image/install.sh installe/compile le moteur pour RTX 3060 (CUDA 8.6).
~/.local/bin/local-image fetch récupère les six fichiers de poids figés dans models.json.
Les poids sont publics ; aucun token ni nouvelle acceptation de dépôt gated n’est requis
pour ces dépôts sélectionnés. Conserver les notices des modèles et encoders utilisés.
Sources : FLUX.2 Klein Base 4B et Z-Image-Turbo sous Apache 2.0 ; les conversions gardent
les conditions de leurs sources. Les cartes officielles restent la référence de licence.

L’installation est partagée entre projets. Adapter le prompt et --output suffit.
Utiliser local-art register pour ajouter un dossier à la galerie, ou les plans de lot
local-art run qui l’enregistrent automatiquement et rendent la main en mode --background.

## Références

- https://github.com/leejet/stable-diffusion.cpp
- https://huggingface.co/black-forest-labs/FLUX.2-klein-base-4B
- https://huggingface.co/Tongyi-MAI/Z-Image-Turbo

Aucune qualité de sortie n’est considérée comme validée avant le retour utilisateur.
