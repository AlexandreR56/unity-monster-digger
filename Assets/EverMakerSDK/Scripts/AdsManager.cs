using System;
using UnityEngine;

namespace EverMakerSDK {
    public class AdsManager : Singleton<AdsManager> {

        private int _interstitialRetryAttempts;
        private int _rewardedRetryAttempts;

        public float _currentInterstitialDelay;

        private bool _canGiveRewardedReward;
        private Action _rewardedRewardAction;
        public bool IsInitialized { get; private set; }

        private enum AdType {
            Banner,
            Interstitial,
            Rewarded
        }

        protected override void Awake() {
            base.Awake();

            if (GetAdunit(AdType.Banner) != "" || GetAdunit(AdType.Interstitial) != "" || GetAdunit(AdType.Rewarded) != "") {
                Init();
            }
        }

        private void Update() {
            if (_currentInterstitialDelay > 0) { 
                _currentInterstitialDelay -= Time.deltaTime;
            }
        }

        private void Init() {
            MaxSdkCallbacks.OnSdkInitializedEvent += OnSdkInitialized;
            MaxSdk.InitializeSdk();
        }

        private void OnSdkInitialized(MaxSdk.SdkConfiguration sdkConfiguration) {
            IsInitialized = true;
            MmpManager.Instance.Init();

            if (EverMakerManager.Instance.settings.useBanners) {
                InitializeBanners();
            }
            InitializeInterstitials();
            InitializeRewardeds();
        }

        public void ShowMediationDebugger() {
            MaxSdk.ShowMediationDebugger();
        }

        public void ShowPrivacySettings() {
            if (!IsInitialized || !MaxSdk.CmpService.HasSupportedCmp) {
                Application.OpenURL(EverMakerManager.PrivacyPolicyLink);
                return;
            }
            MaxCmpService cmpService = MaxSdk.CmpService;
            if (MmpManager.Instance != null) MmpManager.Instance.SuspendForPrivacySettings();
            cmpService.ShowCmpForExistingUser(error =>
            {
                if (MmpManager.Instance != null) MmpManager.Instance.RefreshConsent();
                if (error != null) {
                    Application.OpenURL(EverMakerManager.PrivacyPolicyLink);
                }
            });
        }

        private void OnAdRevenuePaidEvent(string adUnitId, MaxSdk.AdInfo adInfo) {
            double revenue = adInfo.Revenue;
            string countryCode = MaxSdk.GetSdkConfiguration().CountryCode; // "US" for the United States, etc - Note: Do not confuse this with currency code which is "USD"
            string networkName = adInfo.NetworkName; // Display name of the network that showed the ad
            string adUnitIdentifier = adInfo.AdUnitIdentifier; // The MAX Ad Unit ID
            string placement = adInfo.Placement; // The placement this ad's postbacks are tied to
            string networkPlacement = adInfo.NetworkPlacement; // The placement ID from the network that showed the ad

            if (revenue > 0) {

            }
        }

        private void InitializeBanners() {
            var adViewConfiguration = new MaxSdk.AdViewConfiguration(MaxSdk.AdViewPosition.BottomCenter);
            MaxSdk.CreateBanner(GetAdunit(AdType.Banner), adViewConfiguration);
            MaxSdk.SetBannerBackgroundColor(GetAdunit(AdType.Banner), Color.white);

            MaxSdkCallbacks.Banner.OnAdLoadedEvent += (adUnitId, adInfo) => {
                //AnalyticsManager.Instance.BannerAdShown(adUnitId);
            };
            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += (adUnitId, errorInfo) => { };
            MaxSdkCallbacks.Banner.OnAdClickedEvent += (adUnitId, adInfo) => {
                //AnalyticsManager.Instance.BannerAdClicked(adUnitId);
            };
            MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent += (adUnitId, adInfo) => {
                OnAdRevenuePaidEvent(adUnitId, adInfo);
            };
            MaxSdkCallbacks.Banner.OnAdExpandedEvent += (adUnitId, adInfo) => { };
            MaxSdkCallbacks.Banner.OnAdCollapsedEvent += (adUnitId, adInfo) => { };

            ShowBanner(true);
        }

        public void ShowBanner(bool show) {
            if (show) {
                MaxSdk.ShowBanner(GetAdunit(AdType.Banner));
            } else {
                MaxSdk.HideBanner(GetAdunit(AdType.Banner));
            }
        }

        public void InitializeInterstitials() {
            // Attach callback
            MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += (adUnitId, adInfo) => {
                _interstitialRetryAttempts = 0;
            };
            MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += (adUnitId, adInfo) => {
                _interstitialRetryAttempts++;
                double retryDelay = Mathf.Pow(2, Mathf.Min(6, _interstitialRetryAttempts));
                Invoke("LoadInterstitial", (float)retryDelay);
            };
            MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent += (adUnitId, adInfo) => {
                //AnalyticsManager.Instance.InterstitialAdShown(adUnitId);
            };
            MaxSdkCallbacks.Interstitial.OnAdClickedEvent += (adUnitId, adInfo) => {
                //AnalyticsManager.Instance.InterstitialAdClicked(adUnitId);
            };
            MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += (adUnitId, adInfo) => {
                LoadInterstitial();
                ResetInterstitialDelay();
            };
            MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += (adUnitId, errorInfo, adInfo) => {
                LoadInterstitial();
            };

            // Load the first interstitial
            LoadInterstitial();
            ResetInterstitialDelay();
        }

        private void LoadInterstitial() {
            MaxSdk.LoadInterstitial(GetAdunit(AdType.Interstitial));
        }

        public void ResetInterstitialDelay() {
            _currentInterstitialDelay = EverMakerManager.Instance.settings.interstitialDelay;
        }

        public void ShowInterstitial(bool ignoreDelay = false) {
            if (ignoreDelay || _currentInterstitialDelay <= 0) {
                if (MaxSdk.IsInterstitialReady(GetAdunit(AdType.Interstitial))) {
                    MaxSdk.ShowInterstitial(GetAdunit(AdType.Interstitial));
                }
            }
        }

        public void InitializeRewardeds() {
            // Attach callback
            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += (adUnitId, adInfo) => {
                _rewardedRetryAttempts = 0;
            };
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += (adUnitId, adInfo) => {
                _rewardedRetryAttempts++;
                double retryDelay = Mathf.Pow(2, Mathf.Min(6, _rewardedRetryAttempts));
                Invoke("LoadRewardedAd", (float)retryDelay);
            };
            MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent += (adUnitId, adInfo) => {
                //AnalyticsManager.Instance.RewardedAdShown(adUnitId);
            };
            MaxSdkCallbacks.Rewarded.OnAdClickedEvent += (adUnitId, adInfo) => {
                //AnalyticsManager.Instance.RewardedAdClicked(adUnitId);
            };
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += (adUnitId, adInfo) => {
                OnAdRevenuePaidEvent(adUnitId, adInfo);
            };
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += (adUnitId, adInfo) => {
                LoadRewardedAd();
                if (_canGiveRewardedReward) {
                    _rewardedRewardAction?.Invoke();
                    _canGiveRewardedReward = false;
                }
                ResetInterstitialDelay();
            };
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += (adUnitId, errorInfo, adInfo) => {
                LoadRewardedAd();
                _canGiveRewardedReward = false;
            };
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += (adUnitId, reward,  adInfo) => {
                _canGiveRewardedReward = true;
            };

            // Load the first rewarded ad
            LoadRewardedAd();
        }

        private void LoadRewardedAd() {
            MaxSdk.LoadRewardedAd(GetAdunit(AdType.Rewarded));
        }

        public bool IsRewardedAdReady() {
            return MaxSdk.IsRewardedAdReady(GetAdunit(AdType.Rewarded));
        }

        public void ShowRewarded(Action rewardAction) {
            if (IsRewardedAdReady()) {
                MaxSdk.ShowRewardedAd(GetAdunit(AdType.Rewarded));
                _rewardedRewardAction = rewardAction;
            }
        }

        private string GetAdunit(AdType adType) {
#if UNITY_ANDROID
            switch (adType) {
                case AdType.Banner:
                    return EverMakerManager.Instance.settings.androidBannerAdunit;
                case AdType.Interstitial:
                    return EverMakerManager.Instance.settings.androidInterstitialAdunit;
                case AdType.Rewarded:
                    return EverMakerManager.Instance.settings.androidRewardedAdunit;
            }
#elif UNITY_IOS
            switch (adType) {
                case AdType.Banner:
                    return EverMakerManager.Instance.settings.iosBannerAdunit;
                case AdType.Interstitial:
                    return EverMakerManager.Instance.settings.iosInterstitialAdunit;
                case AdType.Rewarded:
                    return EverMakerManager.Instance.settings.iosRewardedAdunit;
            }
#endif
            return "";
        }
    }
}
