using UnityEngine;

namespace EverMakerSDK {

    [CreateAssetMenu()]
    public class EverMakerSettings : ScriptableObject {
        [Header("Ads --------------")]
        public bool useBanners;
        public float interstitialDelay;
        [Space]
        public string androidBannerAdunit;
        public string androidInterstitialAdunit;
        public string androidRewardedAdunit;
        [Space]
        public string iosBannerAdunit;
        public string iosInterstitialAdunit;
        public string iosRewardedAdunit;

        //[Header("Analytics --------------")]
        //[SerializeField, TextArea] private string analyticsNotes;

        [Header("MMP --------------")]
        public string androidMmpKey;
        public string iosMmpKey;
    }
}