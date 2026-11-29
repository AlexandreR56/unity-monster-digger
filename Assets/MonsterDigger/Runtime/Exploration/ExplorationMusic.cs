using UnityEngine;

namespace MonsterDigger.Exploration
{
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class ExplorationMusic : MonoBehaviour
    {
        [SerializeField] private AudioClip[] tracks;

        private AudioSource source;
        private int trackIndex;

        private void Awake() => source = GetComponent<AudioSource>();

        private void Update()
        {
            if (tracks == null || tracks.Length == 0 || AudioListener.pause || source.isPlaying)
                return;

            source.clip = tracks[trackIndex];
            trackIndex = (trackIndex + 1) % tracks.Length;
            source.Play();
        }

        private void OnDisable() => source.Stop();
    }
}
