#if BROTOTO_ENABLE_EVERMAKER && !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
using EverMakerSDK;
using UnityEngine;

namespace Brototo.Monetization
{
    internal static class EverMakerStartup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (EverMakerManager.Instance != null) return;
            var prefab = Resources.Load<GameObject>("EverMakerSDK");
            if (prefab == null || !prefab.TryGetComponent<EverMakerManager>(out var publisher) || publisher.settings == null) return;

            // Use the same startup phase as the publisher bootstrapper in Idle Egg Tycoon.
            // The game's ad callbacks can update scene objects and write the session.
            MaxSdk.InvokeEventsOnUnityMainThread = true;
            Object.DontDestroyOnLoad(Object.Instantiate(prefab));
        }
    }
}
#endif
