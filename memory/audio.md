# Audio

Le mixer `Assets/Brototo/Gameplay/Resources/GameAudio.mixer` définit `Sound FX`
et `Music`. Le panneau de paramètres enregistre leurs niveaux dans PlayerPrefs.
Les feedbacks réutilisables déplacés vers `Assets/Brototo/Gameplay/Audio` sont
CoinCollect, CollectPop, Discovery, MagicCombine, StarChime et StarChimeFinish.
Les morceaux attachés à la mise en scène de Monster Kitchen restent dans le
projet de référence.

Dans `Main`, `GameManager/Exploration Music` joue `background-2.mp3`
en boucle sur le groupe `Music`. Ce morceau est assigné au tableau `tracks`
dans la scène. Les sources MP3 sont dans `Assets/MonsterDigger/Art/Audio/Music`.
Le réglage de musique existant agit sur cette sortie.

Pour une prise, cocher **Record On Play** sur **Gameplay Recorder** dans
`Main > GameManager`. La capture inclut l’audio stéréo et la main de
toucher du recorder. Arrêter Play pour finaliser le MP4 dans `Recordings/`.
L’enregistrement est désactivé par défaut.
