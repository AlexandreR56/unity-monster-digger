# Éclairage nocturne de Monster Digger

## Réglages dans Unity

- Dans `Assets/MonsterDigger/Art/Lighting`, sélectionner **CemeteryNight** pour régler l’ambiance, la lune, la force des ombres et la qualité. En édition, le menu du composant **Ambient Lighting Controller** sur **Cemetery Lighting** permet d’appliquer les réglages à la scène.
- Dans **Main > Gravedigger > Player Light Controller**, régler **Color**, **Intensity** et **Radius**. Le rayon de départ est de 2,50 unités. Le halo est lié au déplacement du personnage. Une variante de son matériau donne aux surfaces un léger éclairage de lecture à partir de l’albédo existant.
- Dans **Main > Cemetery Lighting > Detector Light Controller**, régler la couleur et les intensités proche et lointaine. Le halo vert suit l’impulsion du radar et augmente avec la proximité existante. La zone chaude du joueur reste visible.
- Les portails utilisent **Point Of Interest Light Controller**. Rouge en état **Locked**, doré en **Available**, éteint en **Open**. `SetState` permet au futur système d’achat d’appliquer l’état correspondant. Les portails actuels démarrent en **Locked**. Le halo doré des fouilles suit les états révélé et déterré des sites accessibles.

| Qualité | Rendu |
| --- | --- |
| Low | Ambiance, émissions et halos. Variation de flamme désactivée. Les impulsions du radar restent actives. |
| Medium | Même palette et variation de flamme légère au sommet des quads. C’est le profil de la scène. |
| High | Même base que Medium. **Allow High Player Light** autorise une ponctuelle expérimentale sans ombre autour du joueur en jeu. L’option est désactivée dans le profil livré. |

## Rendu et réutilisation

`Main` utilise URP 17.5, le profil `Mobile_RPAsset`, le rendu Forward et le SRP Batcher. Le HDR est désactivé et la résolution est à l’échelle 1. Aucun effet de post-traitement ni passe de rendu supplémentaire n’est nécessaire. Les six anciennes ponctuelles ont été désactivées. La directionnelle existante passe d’une intensité de 1 à 0,40 et d’une force d’ombre de 1 à 0,24. L’ambiance plate devient bleu-violet.

Les composants réutilisables sont dans `Assets/Brototo/Lighting`. Pour un nouveau prefab, placer un enfant avec **Fake Light Source**, lui affecter le profil, puis régler son rayon, sa teinte et son intensité. Le mode **Billboard** sert à un halo autour d’une flamme. Les lanternes existantes combinent un halo orange au sol et un halo autour du verre, dont l’émission est localisée par deux masques mutualisés de 256 px. Le laboratoire combine l’orange de l’entrée et le violet de la table et des bobines. L’arène reçoit une lueur orange rouge.

Le matériau de halo partage une texture radiale linéaire de 128 px. Sa passe additive sans ombre lit la texture une fois par fragment. Les halos au sol sont relevés par rapport au sol et les effets mobiles proches utilisent des hauteurs distinctes. Les halos des 48 lampadaires, des deux lanternes suspendues et des repères statiques sont regroupés dans 17 maillages de zone. Le culling de la caméra écarte les zones hors champ. Il n’y a pas de script de scintillement à exécuter par lampe. Le menu **Tools > Monster Digger > Install cemetery night lighting** et son code d’édition produisent cette implantation dans une scène Main dépourvue du groupe **Cemetery Lighting**.

## Comparaison en édition

Cinq cadrages identiques ont été capturés à 567 × 1008 avec un clone de la caméra de la scène, à FOV 40. L’impulsion verte proche a également été capturée séparément par appel à son contrôleur en édition.

| Cadrage | Avant, médiane en ms | Après, médiane en ms | Renderers de halo potentiellement visibles après |
| --- | ---: | ---: | ---: |
| Départ | 5,35 | 4,69 | 4 |
| Allée | 7,71 | 5,53 | 3 |
| Laboratoire | 7,91 | 6,28 | 3 |
| Portail | 6,41 | 5,80 | 6 |
| Arène | 7,56 | 5,63 | 2 |

Le chronométrage couvre `Camera.Render` puis `ReadPixels`, sur huit échantillons après deux passages de chauffe. La synchronisation et la lecture du rendu font partie de ce temps. Les comptages sont fondés sur l’intersection des bounds avec le frustum. Les captures et le fichier `Comparaison.jpg` se trouvent localement sous `Temp-agent/CemeteryLighting`.

## Mesures à réaliser sur téléphone

Comparer la révision de référence `884e62e` et la scène nocturne avec la même version de Unity, le même profil URP, la même résolution, le même appareil et les mêmes options de build. Répéter le trajet départ, allée, portail et laboratoire, en ajoutant une séquence de détection et une découverte. Stabiliser la température du téléphone et répéter la mesure sur plusieurs passages. Relever FPS, temps CPU et GPU par image, Draw Calls, SetPass Calls, overdraw et mémoire. Le budget visé est de 16,67 ms par image à 60 FPS, avec moins de 1 ms GPU supplémentaire pour l’éclairage. Les valeurs en édition documentent les captures comparatives. Les métriques sur appareil restent à relever.
