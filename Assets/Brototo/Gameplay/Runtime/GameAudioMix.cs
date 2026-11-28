using System.Linq;
using UnityEngine;
using UnityEngine.Audio;

namespace Brototo.Gameplay
{
    /// <summary>Applies the persisted player levels to the two gameplay mixer groups.</summary>
    internal static class GameAudioMix
    {
        internal enum Channel { SoundEffects, Music }
        internal const int Midpoint = 5;
        internal const int Maximum = 10;
        private const float BaseGain = .02f;
        private const string PreferencePrefix = "Brototo.Audio.";
        private static AudioMixer mixer;
        private static AudioMixerGroup soundEffects, music;

        private static AudioMixer Mixer => mixer != null ? mixer : (mixer = Resources.Load<AudioMixer>("GameAudio"));
        internal static AudioMixerGroup SoundEffectsOutput => soundEffects != null ? soundEffects : (soundEffects = FindGroup("Sound FX"));
        internal static AudioMixerGroup MusicOutput => music != null ? music : (music = FindGroup("Music"));

        private static AudioMixerGroup FindGroup(string name) => Mixer?.FindMatchingGroups(name).FirstOrDefault();

        internal static int Level(Channel channel) => Mathf.Clamp(PlayerPrefs.GetInt(Key(channel), Midpoint), 0, Maximum);

        internal static void ApplySavedLevels()
        {
            Apply(Channel.SoundEffects, Level(Channel.SoundEffects));
            Apply(Channel.Music, Level(Channel.Music));
        }

        internal static void SetLevel(Channel channel, int level)
        {
            level = Mathf.Clamp(level, 0, Maximum);
            PlayerPrefs.SetInt(Key(channel), level);
            Apply(channel, level);
        }

        private static string Key(Channel channel) => PreferencePrefix + Parameter(channel);
        private static string Parameter(Channel channel) => channel == Channel.Music ? "MusicVolume" : "SoundEffectsVolume";

        private static void Apply(Channel channel, int level)
        {
            float multiplier = level <= Midpoint ? level / (float)Midpoint : Mathf.Lerp(1f, 4f, (level - Midpoint) / (float)Midpoint);
            float gain = BaseGain * multiplier;
            Mixer?.SetFloat(Parameter(channel), gain > 0f ? 20f * Mathf.Log10(gain) : -80f);
        }
    }
}
