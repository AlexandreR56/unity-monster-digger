using System;
using UnityEngine;

namespace Brototo.Recording
{
    [Serializable]
    public sealed class GameplayRecordingSettings
    {
        public const int Width = 1080;
        public const int Height = 1920;

        [Tooltip("Frames per second in the exported MP4.")]
        [Range(15, 60)] public int framesPerSecond = 30;

        [Tooltip("Relative to the project folder, or an absolute path. A new file is created for every take.")]
        public string outputFolder = "Recordings";
        public string filePrefix = "Gameplay";
        [Tooltip("Include game sound in the MP4. Unity mutes live Editor audio while recording it.")]
        public bool includeAudio = true;

        [Tooltip("Optional replacement for the included hand.")]
        public Sprite handSprite;
        [Range(80f, 400f)] public float handSize = 220f;
        [Tooltip("The fingertip position inside the hand image, measured from the bottom left.")]
        public Vector2 handHotspot = new Vector2(.35f, .85f);
    }
}
