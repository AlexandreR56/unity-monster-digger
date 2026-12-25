# Audio

Le mixer `Assets/Brototo/Gameplay/Resources/GameAudio.mixer` définit `Sound FX`
et `Music`. Le panneau de paramètres enregistre leurs niveaux dans PlayerPrefs.
Les feedbacks réutilisables déplacés vers `Assets/Brototo/Gameplay/Audio` sont
CoinCollect, CollectPop, Discovery, MagicCombine, StarChime et StarChimeFinish.
Les morceaux attachés à la mise en scène de Monster Kitchen restent dans le
projet de référence.

Dans `Main`, `GameManager/Exploration Music` joue `background-2` en
boucle sur le groupe `Music`. Les deux morceaux disponibles sont dans
`Assets/MonsterDigger/Art/Audio/Music`. Le volume global du projet est à
0,31622776 (−10 dB), et la source musicale applique 0,31622776 en plus
(−20 dB cumulés). Les curseurs Brototo agissent sur les deux groupes
et continuent de lire les préférences enregistrées.

Pour une prise, cocher **Record On Play** sur **Gameplay Recorder** dans
`Main > GameManager`. La capture inclut l’audio stéréo et la main de
toucher du recorder. Arrêter Play pour finaliser le MP4 dans `Recordings/`.
L’enregistrement est désactivé par défaut.
