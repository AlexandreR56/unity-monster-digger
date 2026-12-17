using System;
using Brototo.Recording;
using Brototo.Gameplay;
using EverMakerSDK;
using UnityEngine;

namespace Brototo.Monetization
{
    /// <summary>Handles one fullscreen ad at a time for the game's offers.</summary>
    public sealed class FullscreenAds : IDisposable
    {
        private const double RewardAfterCloseSeconds = 2d;
#if UNITY_EDITOR
        private bool previewInitialized;
#else
        private AdsManager manager;
        private bool rewardReported;
#endif
        private string interstitialId, rewardedId, activeId;
        private string placement;
        private string pendingRewardRevenue, pendingInterstitialRevenue;
        private readonly Action<string, string, bool, MaxSdk.AdInfo> report;
        private bool rewarded, displayed, earned, subscribed;
        private double requestedAt;
        private double rewardDeadline;
        private Action onEarned;
        private Action<bool> onClosed;
        private readonly BackgroundPause pause;
        private readonly Action onRewardedDisplayed;
        public bool Busy => activeId != null;
        public bool RewardedReady => !Busy && SdkInitialized
            && !string.IsNullOrEmpty(rewardedId) && MaxSdk.IsRewardedAdReady(rewardedId);

        private bool SdkInitialized
        {
            get
            {
#if UNITY_EDITOR
                return previewInitialized;
#else
                return manager != null && manager.IsInitialized;
#endif
            }
        }

        public FullscreenAds(GameplayRecorder recorder, BackgroundPause pause, Action onRewardedDisplayed,
            Action<string, string, bool, MaxSdk.AdInfo> report = null)
        {
            this.report = report;
            this.pause = pause != null ? pause : throw new ArgumentNullException(nameof(pause));
            this.onRewardedDisplayed = onRewardedDisplayed;
#if UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS
#if UNITY_EDITOR
            // This is the same scene setting the recorder reads when entering Play Mode.
            if (recorder != null && recorder.RecordOnPlay) return;
            // The MAX Editor stub never needs the publisher's mobile ad units.
            interstitialId = "editor-stub-interstitial";
            rewardedId = "editor-stub-rewarded";
            MaxSdk.InvokeEventsOnUnityMainThread = true;
#else
            var publisher = EverMakerManager.Instance;
            if (publisher == null || publisher.settings == null) return;
            manager = AdsManager.Instance;
#if UNITY_ANDROID
            interstitialId = publisher.settings.androidInterstitialAdunit;
            rewardedId = publisher.settings.androidRewardedAdunit;
#else
            interstitialId = publisher.settings.iosInterstitialAdunit;
            rewardedId = publisher.settings.iosRewardedAdunit;
#endif
#endif
            MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent += InterstitialDisplayed;
            MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent += RevenuePaid;
            MaxSdkCallbacks.Interstitial.OnAdClickedEvent += AdClicked;
            MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += InterstitialHidden;
            MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += InterstitialFailed;
            MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent += RewardedDisplayed;
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += RevenuePaid;
            MaxSdkCallbacks.Rewarded.OnAdClickedEvent += AdClicked;
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += RewardedHidden;
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += RewardedFailed;
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += RewardReceived;
            subscribed = true;
#if UNITY_EDITOR
            MaxSdkCallbacks.OnSdkInitializedEvent += OnPreviewInitialized;
            MaxSdk.InitializeSdk();
#endif
#endif
        }

#if UNITY_EDITOR
        private void OnPreviewInitialized(MaxSdk.SdkConfiguration _)
        {
            MaxSdkCallbacks.OnSdkInitializedEvent -= OnPreviewInitialized;
            previewInitialized = true;
            if (!string.IsNullOrWhiteSpace(interstitialId)) MaxSdk.LoadInterstitial(interstitialId);
            if (!string.IsNullOrWhiteSpace(rewardedId)) MaxSdk.LoadRewardedAd(rewardedId);
        }
#endif

        public bool TryShowInterstitial(string location, Action<bool> closed)
        {
            if (Busy || !SdkInitialized || string.IsNullOrEmpty(interstitialId)
                || !MaxSdk.IsInterstitialReady(interstitialId))
            {
                report?.Invoke("unavailable", location, false, null);
                return false;
            }
#if !UNITY_EDITOR
            if (manager._currentInterstitialDelay > 0f)
            {
                report?.Invoke("cooldown", location, false, null);
                return false;
            }
#endif
            Begin(interstitialId, false, location, closed);
            try
            {
#if UNITY_EDITOR
                MaxSdk.ShowInterstitial(interstitialId, location);
#else
                manager.ShowInterstitial();
#endif
            }
            catch (Exception error) { Debug.LogException(error); Complete("exception"); }
            return true;
        }

        public bool TryShowRewarded(string location, Action reward, Action<bool> closed)
        {
            if (!RewardedReady)
            {
                report?.Invoke("unavailable", location, true, null);
                return false;
            }
            Begin(rewardedId, true, location, closed);
            onEarned = reward;
            try
            {
#if UNITY_EDITOR
                MaxSdk.ShowRewardedAd(rewardedId, location);
#else
                rewardReported = false;
                manager.ShowRewarded(ConfirmReward);
#endif
            }
            catch (Exception error) { Debug.LogException(error); Complete("exception"); }
            return true;
        }

        private void Begin(string id, bool isRewarded, string location, Action<bool> closed)
        {
            activeId = id;
            placement = location;
            rewarded = isRewarded;
            displayed = earned = false;
            rewardDeadline = 0d;
            requestedAt = Time.realtimeSinceStartupAsDouble;
            onClosed = closed;
            if (rewarded) pendingRewardRevenue = location;
            else pendingInterstitialRevenue = location;
            report?.Invoke("request", location, rewarded, null);
            pause.SetFullscreenAdPaused(true);
        }

        public void Tick()
        {
            if (!Busy) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (rewardDeadline > 0d)
            {
                if (now >= rewardDeadline) Complete();
            }
            else if (!displayed && now - requestedAt > 10d) Complete("timeout");
        }

        // MAX may report revenue before display or after close. Consume it once per unit.
        private void RevenuePaid(string id, MaxSdk.AdInfo info)
        {
            if (info == null || info.Revenue < 0 || (id != rewardedId && id != interstitialId)) return;
            bool isReward = id == rewardedId;
            string location = isReward ? pendingRewardRevenue : pendingInterstitialRevenue;
            if (location == null || (!string.IsNullOrEmpty(info.Placement) && info.Placement != location)) return;
            if (isReward) pendingRewardRevenue = null;
            else pendingInterstitialRevenue = null;
            report?.Invoke("revenue", location, isReward, info);
        }

        private void AdClicked(string id, MaxSdk.AdInfo info)
        {
            if (Matches(id, rewarded, info)) report?.Invoke("click", placement, rewarded, info);
        }

        private bool Matches(string id, bool isRewarded, MaxSdk.AdInfo info) => Busy && rewarded == isRewarded
            && activeId == id && (string.IsNullOrEmpty(info?.Placement) || placement == info.Placement);
        private void InterstitialDisplayed(string id, MaxSdk.AdInfo info) { if (Matches(id, false, info)) MarkDisplayed(); }
        private void InterstitialHidden(string id, MaxSdk.AdInfo info) { if (Matches(id, false, info)) Complete(); }
        private void InterstitialFailed(string id, MaxSdk.ErrorInfo _, MaxSdk.AdInfo info) { if (Matches(id, false, info)) Complete("display_failed"); }
        private void RewardedDisplayed(string id, MaxSdk.AdInfo info) { if (Matches(id, true, info)) MarkDisplayed(); }
        private void RewardedHidden(string id, MaxSdk.AdInfo info)
        {
            if (!Matches(id, true, info)) return;
            MarkDisplayed();
            if (earned) Complete();
            // Some networks can confirm the reward after the ad closes. Keep the original offer open briefly.
            else if (rewardDeadline == 0d) rewardDeadline = Time.realtimeSinceStartupAsDouble + RewardAfterCloseSeconds;
        }
        private void RewardedFailed(string id, MaxSdk.ErrorInfo _, MaxSdk.AdInfo info) { if (Matches(id, true, info)) Complete("display_failed"); }

        private void RewardReceived(string id, MaxSdk.Reward _, MaxSdk.AdInfo info)
        {
            if (!Matches(id, true, info) || earned) return;
#if !UNITY_EDITOR
            // EverMaker calls ConfirmReward on close. A late MAX confirmation can arrive after it.
            rewardReported = true;
            if (rewardDeadline == 0d) return;
#endif
            ConfirmReward();
        }

        private void ConfirmReward()
        {
#if !UNITY_EDITOR
            if (!rewardReported) return;
#endif
            if (!Busy || !rewarded || earned) return;
            MarkDisplayed();
            earned = true;
            report?.Invoke("reward_confirmed", placement, true, null);
            try { onEarned?.Invoke(); }
            finally { if (rewardDeadline > 0d) Complete(); }
        }

        private void MarkDisplayed()
        {
            if (displayed) return;
            displayed = true;
            report?.Invoke("impression", placement, rewarded, null);
            if (rewarded) onRewardedDisplayed?.Invoke();
        }

        private void Complete(string failure = null)
        {
            if (!Busy) return;
            if (failure != null)
            {
                if (rewarded) pendingRewardRevenue = null;
                else pendingInterstitialRevenue = null;
            }
            report?.Invoke(failure ?? "closed", placement, rewarded, null);
            var closed = onClosed;
            bool succeeded = rewarded ? earned : displayed && failure == null;
#if UNITY_EDITOR
            string idToReload = activeId;
#endif
            activeId = null;
            placement = null;
            onClosed = null;
            onEarned = null;
            pause.SetFullscreenAdPaused(false);
#if UNITY_EDITOR
            // EverMaker handles reloading on devices. The Editor preview uses MAX directly.
            if (previewInitialized && idToReload != null)
            {
                if (rewarded) MaxSdk.LoadRewardedAd(idToReload);
                else MaxSdk.LoadInterstitial(idToReload);
            }
#endif
            closed?.Invoke(succeeded);
        }

        public void Dispose()
        {
            if (subscribed)
            {
                MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent -= InterstitialDisplayed;
                MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent -= RevenuePaid;
                MaxSdkCallbacks.Interstitial.OnAdClickedEvent -= AdClicked;
                MaxSdkCallbacks.Interstitial.OnAdHiddenEvent -= InterstitialHidden;
                MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent -= InterstitialFailed;
                MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent -= RewardedDisplayed;
                MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent -= RevenuePaid;
                MaxSdkCallbacks.Rewarded.OnAdClickedEvent -= AdClicked;
                MaxSdkCallbacks.Rewarded.OnAdHiddenEvent -= RewardedHidden;
                MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent -= RewardedFailed;
                MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent -= RewardReceived;
#if UNITY_EDITOR
                MaxSdkCallbacks.OnSdkInitializedEvent -= OnPreviewInitialized;
                previewInitialized = false;
#endif
                subscribed = false;
            }
            if (Busy) pause.SetFullscreenAdPaused(false);
            activeId = null;
            onEarned = null;
            onClosed = null;
        }
    }
}
