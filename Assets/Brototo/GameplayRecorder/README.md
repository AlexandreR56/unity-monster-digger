# Brototo Gameplay Recorder

Capture manuelle dans l’éditeur Unity 6 : **MP4 H.264, 1080 × 1920, 30 i/s par défaut, audio stéréo et main au clic**.

## Dans Idle Egg Tycoon

1. Sélectionner le **GameManager** dans la scène.
2. Cocher **Record Mode**. Les options sont dans **Recording Settings**.
3. Lancer **Play**, puis jouer dans la fenêtre **Game**.
4. Arrêter Play, désactiver l’objet du GameManager ou quitter sa scène : la prise est sauvegardée automatiquement.

Les fichiers sont créés dans **`Recordings/` à la racine du projet**, hors d’Assets. Chaque prise a un nom unique avec date, scène et suffixe. La Console affiche le chemin ; **Tools → Brototo → Gameplay Recorder → Open recordings folder** ouvre le dossier. Le fichier `.recording.mp4` devient le MP4 définitif lors de l’arrêt ; le JSON voisin contient ses dimensions, sa durée et le motif de l’arrêt.

Dans un autre dépôt, ajouter `/Recordings/` au `.gitignore` pour éviter de versionner les prises par accident.

## Dans un autre projet

1. Importer **Brototo.GameplayRecorder.unitypackage**, ou copier entièrement ce dossier en conservant les `.meta`.
2. Choisir **GameObject → Brototo → Gameplay Recorder**, puis laisser **Record On Play** coché.
3. Lancer la scène et jouer. Aucun GameManager particulier n’est requis.

Si le manager d’un autre projet appartient à un `.asmdef`, ajouter **Brototo.GameplayRecorder** à ses références d’assembly. L’assembly du composant ne dépend que de Unity ; le code éditeur prend en charge le système d’entrée installé sans imposer Input System aux projets qui utilisent encore l’ancien système.

Pour intégrer une case dans un manager existant :

```csharp
[SerializeField] bool recordMode;
[SerializeField] Brototo.Recording.GameplayRecordingSettings recordingSettings = new();

void Start()
{
#if UNITY_EDITOR
    if (recordMode)
        Brototo.Recording.GameplayRecorder.Begin(this, recordingSettings);
#endif
    // Initialisation habituelle du jeu.
}
```

Exporter de nouveau le module : **Tools → Brototo → Gameplay Recorder → Export Unity package**. Le résultat est écrit dans `art-exports/packages/Brototo.GameplayRecorder.unitypackage`. Le package contient uniquement cet outil, sa documentation et la main ; aucune scène, économie, publicité ou analytics du jeu n’est incluse.

## Comportement et limites

- Capture de la fenêtre Game, UI comprise, sans les bordures ni les barres de l’éditeur.
- La main est droite et suit la vraie position du pointeur. Elle réagit à l’appui sans intercepter les interactions UI. Les deux systèmes d’entrée Unity sont pris en charge, selon la configuration du projet.
- Résolution, curseur, capture du temps, limite de fréquence, VSync et exécution en arrière-plan sont rétablis à la fin. Le module ne modifie ni la sauvegarde ni le gameplay.
- La simulation est à fréquence fixe, avec une cadence limitée pour le jeu manuel. Si l’ordinateur ne peut pas encoder à la fréquence choisie, la capture peut ralentir le jeu ; essayer 30 i/s plutôt que 60.
- Avec **Include Audio**, le son du jeu est enregistré. [Unity coupe la sortie audio en direct pendant cette capture](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/audiorenderer/start). Désactiver l’option pour entendre le jeu en direct et produire une vidéo sans audio.
- Une seule capture à la fois. Garder la fenêtre Game visible pendant la prise : `WaitForEndOfFrame` dépend de son rendu. Une pause de l’éditeur suspend la prise ; un arrêt normal, un changement de scène ou un rechargement des scripts la finalise. Un arrêt brutal du processus ne peut pas garantir un MP4 finalisé.
- Outil pour l’éditeur, sans SDK ni service externe ; la capture n’est pas incluse dans les builds Android/iOS. Nécessite Unity 6 et Unity UI (`com.unity.ugui`). Le backend isole l’accès interne au rendu de Game view ; sa compatibilité doit être revérifiée lors d’un changement majeur de Unity.

La main par défaut reprend `Pictoicon_Tap` du pack Layer Lab GUI Pro-CasualGame déjà présent dans le projet. Les conditions de licence de cet asset restent applicables ; **Hand Sprite** permet d’utiliser un autre visuel.
