# Lot gothique du 3 décembre

La [planche d’origine](asset-board.png) réunit le ciel, les nuages, la brume,
les trois surfaces de terrain et les références de falaise et de clôture.

| Asset | Références de production |
| --- | --- |
| Falaise rocheuse | [Planche](rocky-cliffs/modules.png), [section droite](rocky-cliffs/straight.png), [angle extérieur](rocky-cliffs/corner.png), [terminaison](rocky-cliffs/end-cap.png) |
| Clôture gothique brisée | [Planche](broken-gothic-fences/modules.png), [pilier](broken-gothic-fences/stone-post.png), [travée endommagée](broken-gothic-fences/damaged-span.png), [fragment effondré](broken-gothic-fences/collapsed-span.png) |
| Guerrier squelette violet | [Planche et vues d’origine](../../characters/violet-skeleton-warrior/turnaround/), [T-pose](../../characters/violet-skeleton-warrior/turnaround/t-pose/) |
| Pirate squelette | [Planche et vues d’origine](../../characters/skeleton-pirate/turnaround/), [T-pose](../../characters/skeleton-pirate/turnaround/t-pose/) |
| Passerelle gothique | [Planche](../cemetery/3d-references/architecture/gothic-footbridge/source-sheet.png), [assemblage](../cemetery/3d-references/architecture/gothic-footbridge/assembled.png), [platelage isolé](../cemetery/3d-references/architecture/gothic-footbridge/deck-reference.png) |

Les vues d’origine gardent les accessoires tenus en main. Les versions
T-pose dégagent les mains pour la modélisation et le rig, tout en conservant
les asymétries de costume du pirate. Les six modules de décor sont des
références PNG sur fond transparent. Les raccords et les dimensions
seront vérifiés sur les futurs modèles.

## Passerelle 3D

Meshy a généré le [maillage source](../../../art-exports/meshy/gothic-footbridge-mesh/character-source.glb)
sans texture pour 5 crédits. La coupe Blender suit la jonction entre le
platelage et la culée. Les deux pièces partagent la même origine au raccord.

- [Scène Blender modifiable](../../../art-exports/meshy/gothic-footbridge-mesh/footbridge-modules.blend)
- [Tablier GLB](../../../art-exports/meshy/gothic-footbridge-mesh/deck.glb), 2 030 triangles
- [Culée et arche GLB](../../../art-exports/meshy/gothic-footbridge-mesh/landing-and-arch.glb), 3 544 triangles

Après recharge, Meshy a produit l’albédo 2K pour 10 crédits. Le modèle a été
remis à l’échelle de la source avant la coupe dans Blender 5.1.2. Les exports
texturés conservent le pivot, les UV, le nombre de triangles et les deux
arêtes ouvertes de chaque pièce au raccord. Le contrôle de l’albédo seul
a montré des flammes roses. Leur rendu surnaturel vert reste à traiter lors
de l’intégration visuelle.

- [Scène Blender texturée](../../../art-exports/meshy/gothic-footbridge-textured/footbridge-modules.blend)
- [Tablier texturé](../../../art-exports/meshy/gothic-footbridge-textured/deck.glb)
- [Culée et arche texturées](../../../art-exports/meshy/gothic-footbridge-textured/landing-and-arch.glb)

## Squelettes 3D et rig

Le [lot Meshy des deux squelettes](../../../tools/meshy/gothic-world-intake.json)
a consommé 30 crédits. Le guerrier et le pirate disposent chacun d’une
source texturée de 5 000 triangles. Le rig commun de Monster Digger a servi
à l’alignement et à la découpe des six pièces de chaque personnage dans
Blender avec Auto-Rig Pro. Les exports d’origine sont conservés. Les douze pièces sont intégrées au
[projet Unity](../../../docs/ZONE_02_BLOCKOUT.md) sur le rig anatomique commun.

- [Source du guerrier](../../../art-exports/meshy/violet-skeleton-warrior/character-source.glb)
- [Source du pirate](../../../art-exports/meshy/skeleton-pirate/character-source.glb)
- [Rig Blender](../../../art-exports/meshy/gothic-skeletons/rig/character-rigged.blend)
- [Douze pièces dans un FBX Humanoid](../../../art-exports/meshy/gothic-skeletons/rig/GothicSkeletonSkins.fbx)

## Compléments intégrés

La scène additive utilise le [mausolée](mausoleum/ruined-mausoleum.png),
ainsi que la [référence d’équipement](skeleton-equipment/source-sheet.png)
découpée en [épée](skeleton-equipment/short-sword.png),
[pistolet fantasy](skeleton-equipment/fantasy-pistol.png) et
[dague](skeleton-equipment/dagger.png). Meshy a produit ces quatre modèles
pour 60 crédits. Les GLB et leurs reçus sont archivés dans
`art-exports/meshy/zone02-*`. Les FBX Unity utilisent des pivots de poignée.
Le tablier du pont a été redressé dans Blender pour suivre le sol praticable.

## Prompts ImageGen

Les quatre planches ci-dessous ont été générées avec l’outil ImageGen intégré.
Les vues et modules individuels ont ensuite été extraits des planches.

### Falaises rocheuses

Generate a production PNG for Monster Digger, a modular rocky CLIFF KIT only. Input 1 bottom-left rocky cliff is the subject and material reference. Input 2 is the game's visual direction. Three disconnected complete game modules laid out one row, separated by wide transparent gutters with nothing touching: left is a straight repeatable cliff face with left and right matching flat connection faces, middle is a 90 degree convex corner with matching connection faces, right is a tapered left-end cliff cap (the opposite end will be mirrored). Common height, visual scale and top platform elevation, readable surfaces in the same three-quarter orthographic view. Stylized chunky angular lavender slate, sparse olive moss and subdued desaturated teal grass, hand-painted cartoon gothic cemetery. In this concept art the silhouettes come from geometry. Never add any black ink stroke, painted contour, baked ground shadow, or glow. No platforms floating below, no connector tabs, no other environment, labels, grid or decorations unrelated to the modules. Transparent background, full silhouettes with margins.

### Clôtures gothiques brisées

Generate a production PNG for Monster Digger, a modular BROKEN GOTHIC FENCE KIT only. Input 1 bottom-right is the fence design reference, input 2 is the visual direction. Three disconnected complete game modules laid out left to right with generous transparent gutters: left a stand-alone squat beveled violet stone gothic pillar with pointed cap and recessed arch, middle a repeatable distinct straight iron fence span with a few missing or bent spear-tipped bars and two usable horizontal rail connection ends, right a low collapsed fence fragment with broken bent rails and snapped pickets. Common proportions, iron cross-sections and finishes, camera mild three-quarter orthographic, enough space between bars with genuine transparency, no plinth strip or continuous ground plane. Cartoon gothic cemetery, cool violet-black forged iron, lavender stone, small patches of olive moss. Silhouette separation through modeled edges. No painted black contour lines, no baked shadows or glow, no text, no ground or scenery. Transparent background and full silhouettes.

### T-pose du guerrier

Prepare a clean model-generation reference for this exact Monster Digger armored skeleton warrior. The provided image is the approved design to preserve. Create one production model sheet on true transparent background with exactly three isolated full-height depictions of that SAME character in a true neutral T-pose. Strict FRONT at left, true right-facing PROFILE at center, strict BACK at right. Same orthographic scale, foot baselines, skull and boot heights, generous gutter and no labels, landscape aspect. Arms perfectly straight horizontal, perpendicular to torso at shoulder level in front and back views, true side projected down the arms, shoulders connected, both armpits and legs visibly separate. Open empty gloved hands, move the handheld items completely off the sheet so the torso and skeleton can be rigged. Preserve the source's skull, violet eyes in front and profile, one face only, exact outfit colors and its signature two shoulder plates, violet scarf, skull belt buckle and armor; keep that same design consistently in all views. Keep the anatomy bilaterally symmetric, preserve intended costume asymmetry. Painted cartoon gothic material like the source; diffuse material colors without any painted ink outlines, heavy dark contour border, hard ground shadow or glow bloom. No cropping of hands or feet.

### T-pose du pirate

Prepare a clean model-generation reference for this exact Monster Digger skeleton pirate. The provided image is the approved design to preserve. Create one production model sheet on true transparent background with exactly three isolated full-height depictions of that SAME character in a true neutral T-pose. Strict FRONT at left, true right-facing PROFILE at center, strict BACK at right. Same orthographic scale, foot baselines, skull and boot heights, generous gutter and no labels, landscape aspect. Arms perfectly straight horizontal, perpendicular to torso at shoulder level in front and back views, true side projected down the arms, shoulders connected, both armpits and legs visibly separate. Open empty gloved hands, move the handheld items completely off the sheet so the torso and skeleton can be rigged. Preserve the source's skull, violet eyes in front and profile, one face only, exact outfit colors and its signature single asymmetrical shoulder plate on the same anatomical shoulder, burgundy scarf, chest strap, exposed ribs and belt pouch; keep that same design consistently in all views. Keep the anatomy bilaterally symmetric, preserve intended costume asymmetry. Painted cartoon gothic material like the source; diffuse material colors without any painted ink outlines, heavy dark contour border, hard ground shadow or glow bloom. No cropping of hands or feet.

