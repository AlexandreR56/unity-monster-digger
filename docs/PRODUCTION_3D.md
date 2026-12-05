# Pipeline de production 3D

Les références validées de Monster Digger sont dans `art-source/`. Consulter
[la direction artistique](ART_DIRECTION.md) avant de préparer une requête
pour le fossoyeur, ses outils, les tombes ou les accessoires du laboratoire.

## Meshy

Le CLI `tools/meshy/image_to_3d.py` utilise Python 3 et le service Meshy. La clé
se trouve dans `MESHY_API_KEY`, `~/.config/meshy/api-key` ou la variable
utilisateur Windows. Vérifier l’accès depuis la racine avec
`python3 tools/meshy/image_to_3d.py balance`, lecture gratuite qui confirme la
réponse. Les réponses de tâche avec URL signée restent dans
`task-result.local.json`, ignoré par Git.

Pour les futurs assets :

1. Faire valider la référence, préparer une T-pose pour un bipède et identifier
   le profil de génération. Garder une source en haute définition.
2. Placer la requête dans `request.json` et noter le coût annoncé, l’approbation
   du dessin et l’autorisation de soumission dans `manifest.json`. Le CLI
   réserve la requête avant envoi pour éviter une double facturation.
3. Utiliser `submit <dossier>`, puis `status <dossier>` et
   `download <dossier>` avec la même commande. Une soumission dont le résultat
   est incertain se vérifie avant toute tentative.
4. Garder la source GLB/FBX et sa texture. Préparer une copie mobile après
   approbation du maillage. Cibles héritées : 5 000 triangles environ,
   diffuse 1K dans Unity, normales lissées. Réserver les traits de contour au
   maillage et à son rendu. Demander à Meshy un albédo sans encrage de contour,
   puis contrôler l’albédo seul et le rendu final séparément.

Le contrôle a utilisé un solde authentifié, un historique de générations
image et multivue et la lecture d’une tâche terminée. L’URL historique de
l’essai à image unique a renvoyé HTTP 403. Le GLB complet d’une tâche multivue historique a été téléchargé et sa taille a été vérifiée à partir de l’en-tête glTF. Une nouvelle soumission serait une opération
facturée, à déclencher pendant une intervention de production.

Sources : [solde Meshy](https://docs.meshy.ai/en/api/balance),
[Image to 3D](https://docs.meshy.ai/en/api/image-to-3d).

### Lot séquentiel du cimetière

La [liste de production](../tools/meshy/cemetery-props.json) contient les
14 accessoires du cimetière qui disposent chacun d’une référence isolée. Tout
nouveau modèle vise 1 200 triangles avec Meshy T2.5 et un albédo source 2K.
Les 14 nouvelles tâches coûtent 210 crédits, au tarif de 15 crédits par modèle.
La tombe classique est déjà intégrée. La tombe à crâne requiert une
harmonisation de ses vues. Le sarcophage et les autres éléments de la planche
de groupe demandent une référence isolée avant production. Les accessoires du
laboratoire feront l’objet d’un autre lot. [Tarifs Meshy](https://docs.meshy.ai/en/api/pricing)

Depuis WSL, afficher d’abord l’estimation, puis indiquer le budget approuvé à
la commande de lancement.

```bash
python3 tools/meshy/batch.py estimate
python3 tools/meshy/batch.py start --approve-credits 210
python3 tools/meshy/batch.py status
```

Le lanceur rend la main avec le PID et le chemin du journal. Le processus
attend la fin de chaque tâche et télécharge ses fichiers dans
`art-exports/meshy/<asset>/` avant de passer à la suivante. Une reprise
retrouve les tâches enregistrées et les téléchargements terminés. Une
soumission incertaine bloque la reprise afin d’éviter une double facturation.
Les tâches en échec restent disponibles pour examen. L’intégration Unity
se fait lors d’une intervention séparée après contrôle du maillage et de
l’albédo.

### Laboratoire d’exploration

La structure a été générée en multivue depuis les trois références classées
dans [structure](../art-source/environments/laboratory/structure). Elle
respecte le plafond de 15 000 triangles avec 14 408 triangles dans Unity.
Le [lit incliné](../art-exports/meshy/laboratory-inclined-experiment-bed)
validé remplace la première version, qui ajoutait une pièce en bout de
plateau. La [capsule](../art-exports/meshy/laboratory-liquid-capsule) et la
[bobine Tesla](../art-exports/meshy/laboratory-tesla-coil) complètent
l’installation. Meshy a débité 105 crédits au total, première table incluse.

Le prefab [Laboratory](../Assets/MonsterDigger/Art/Laboratory/Laboratory.prefab)
réutilise une seule installation en exploration et dans le cadrage
`Assembly View`. L’auvent est séparé du reste du maillage pour dégager la vue
sur le personnage quand il entre. Les quatre albédos Unity sont en 1K et
QuickOutline conserve une épaisseur de 1,5.

### Portails verrouillés des secteurs

Les [références de production](../art-source/environments/cemetery/props/sector-gate)
contiennent le demi-portail et les deux générations de vues de cadenas.
Le [vantail retenu](../art-exports/meshy/sector-gate-leaf-open-bars) compte
1 779 triangles et conserve le vide entre les barreaux en bas à droite.
Le [cadenas retenu](../art-exports/meshy/sector-gate-skull-padlock) compte
3 310 triangles. Le moulage à crâne, l’anse et les maillons reprennent les
nouvelles vues. Meshy a consommé 100 crédits au total avec les deux reprises.
Les neuf portails utilisent le même vantail en miroir et conservent leurs
colliders verrouillés. Chaque vantail possède un pivot à sa charnière.

### Passerelle et squelettes du lot gothique

La passerelle a été générée pour 5 crédits et texturée pour 10 crédits.
Le tablier et la culée avec arche sont séparés dans Blender et partagent
leur pivot. Le [lot des squelettes](../tools/meshy/gothic-world-intake.json)
a généré le guerrier violet et le pirate texturés pour 30 crédits.
Les 12 pièces anatomiques ont été exportées avec le rig Humanoid commun
dans Blender et Auto-Rig Pro.
[Sources et suivi du lot](../art-source/environments/gothic-world/README.md)

## Blender, Auto-Rig Pro et Unity

Le pipeline utilise Blender 5.1.2 (Windows) et Auto-Rig Pro 3.79.14 activé dans
les préférences Blender. Le plugin et sa licence restent sur le poste. La
convention d’entrée de l’outil suit Blender, Z haut, face vers −Y, origine au
sol. Vérifier l’orientation et l’échelle de l’export dans Unity, qui utilise Y
haut. Conserver les références du rig et ajuster les repères anatomiques avant
le bind. Les utilitaires existent pour les profils Humanoid, Generic,
arachnides et certains appendices.

```sh
python3 tools/rigging/build_creature.py <dossier>/rig.json --stage refs
python3 tools/rigging/build_creature.py <dossier>/rig.json --stage build
python3 tools/rigging/build_creature.py <dossier>/rig.json --stage export --unity
```

`--blender` ou `BLENDER_EXECUTABLE` peut désigner une autre installation locale.
Le build utilise `references.blend` ou crée les références si besoin. Après
retouches, `export` réutilise le `.blend` éditable. Avec `--unity`, préciser
`unity.model` sous `Assets` et, si nécessaire, les paires
`unity.source_texture` / `unity.texture`, `unity.source_icon` / `unity.icon`.
Les métadonnées d’un asset déjà importé sont conservées. Un projet peut
configurer son propre menu d’auteur via `unity.menu` et `unity.execute_method`.
Dans Unity, vérifier matériau, taille, Avatar, skin et retargeting. Utiliser
Humanoid pour un bipède compatible et Generic pour une morphologie atypique.

Pour la recette, un modèle Meshy historique et ses repères ont été copiés dans
un dossier local. Blender a ajusté le rig, lié le maillage et produit un FBX de
5 000 triangles. L’option `--unity` a copié le FBX. Unity a ensuite créé un
Avatar Humanoid valide avec 82 os dans le skin. Le modèle d’essai reste local.
Le profil `modular-humanoid` partage une armature de référence et exporte
ses parties avec une palette osseuse vérifiée par Unity. Voir la
[production modulaire](CREATURE_ASSEMBLY.md).

Source : [documentation Auto-Rig Pro](https://www.lucky3d.fr/auto-rig-pro/doc/auto_rig.html).
