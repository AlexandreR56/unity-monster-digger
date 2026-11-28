using System;
using ByteBrewSDK;
using UnityEngine;

namespace Brototo.ProjectTools
{
    internal static class ByteBrewStartup
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            var settings = Resources.Load<ByteBrewSettings>("ByteBrewSettings");
            if (settings == null || !settings.androidEnabled ||
                string.IsNullOrWhiteSpace(settings.androidGameID) ||
                string.IsNullOrWhiteSpace(settings.androidSDKKey)) return;

            try
            {
                // The native initialization callback targets a GameObject named ByteBrew.
                if (ByteBrew.Instance == null) new GameObject(nameof(ByteBrew)).AddComponent<ByteBrew>();
                ByteBrew.InitializeByteBrew();
            }
            catch (Exception)
            {
                Debug.LogWarning("[Brototo ByteBrew] Could not initialize analytics.");
            }
        }
#endif
    }
}
