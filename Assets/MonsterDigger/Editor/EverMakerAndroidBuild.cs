#if UNITY_ANDROID
using System.IO;
using AppLovinMax.Scripts.IntegrationManager.Editor;
using EverMakerSDK;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MonsterDigger.Editor
{
    // Supply local credentials to the installed MAX processors without serializing them into Git.
    internal sealed class EverMakerAndroidBuild : IPreprocessBuildWithReport, IPostGenerateGradleAndroidProject
    {
        private const string Credentials = ".signing/evermaker-android.json";
        private const string Settings = "Assets/BrototoLocal/Resources/Android/EverMakerSettings.asset";

        [System.Serializable]
        private sealed class MaxSettings
        {
            public string sdkKey = "";
            public string adMobAndroidAppId = "";
        }

        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            var settings = AssetDatabase.LoadAssetAtPath<EverMakerSettings>(Settings);
            if (settings == null || string.IsNullOrWhiteSpace(settings.androidMmpKey) ||
                string.IsNullOrWhiteSpace(settings.androidBannerAdunit) ||
                string.IsNullOrWhiteSpace(settings.androidRewardedAdunit) ||
                string.IsNullOrWhiteSpace(settings.androidInterstitialAdunit))
                throw new BuildFailedException("Missing Android EverMaker configuration in " + Settings);
            ReadCredentials();
            ConfigureConsent();
        }

        private static MaxSettings ReadCredentials()
        {
            var keys = File.Exists(Credentials) ? JsonUtility.FromJson<MaxSettings>(File.ReadAllText(Credentials)) : null;
            if (keys == null || string.IsNullOrWhiteSpace(keys.sdkKey) || string.IsNullOrWhiteSpace(keys.adMobAndroidAppId))
                throw new BuildFailedException("Missing MAX and AdMob configuration in " + Credentials);
            return keys;
        }

        private static void ConfigureConsent()
        {
            AppLovinInternalSettings.Instance.ConsentFlowEnabled = true;
            AppLovinInternalSettings.Instance.ConsentFlowPrivacyPolicyUrl = EverMakerManager.PrivacyPolicyLink;
        }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var keys = ReadCredentials();
            ConfigureConsent();
            AppLovinSettings.Instance.SdkKey = keys.sdkKey;
            AppLovinSettings.Instance.AdMobAndroidAppId = keys.adMobAndroidAppId;
        }
    }
}
#endif
