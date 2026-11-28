using UnityEngine;


namespace EverMakerSDK {
    [DefaultExecutionOrder(-40)]
    public class MmpManager : Singleton<MmpManager> {

        private BaseTenjin _mmp;
        private bool _initialized;
        private bool _consented;
        private bool _subscribed;

        private void OnApplicationPause(bool pauseStatus) {
            if (!pauseStatus && _initialized && _consented) {
                _mmp.Connect();
            }
        }

        public void Init() {
            _initialized = true;
            RefreshConsent();
        }

        public void SuspendForPrivacySettings() {
            _consented = false;
            if (_mmp != null) _mmp.OptOut();
        }

        public void RefreshConsent() {
            if (!_initialized) return;
            if (!MaxSdk.CmpService.HasSupportedCmp || string.IsNullOrEmpty(GetKey())) {
                _consented = false;
                if (_mmp != null) _mmp.OptOut();
                return;
            }
            if (_mmp == null) _mmp = Tenjin.getInstance(GetKey());
            // Tenjin reads the CMP choice before any connection or impression tracking.
            _consented = _mmp.OptInOutUsingCMP();
            if (!_consented) return;
            _mmp.OptIn();
#if UNITY_ANDROID
            _mmp.SetAppStoreType(AppStoreType.googleplay);
#elif UNITY_IOS
            _mmp.SetAppStoreType(AppStoreType.other);
#endif
            _mmp.Connect();
            if (!_subscribed) {
                _mmp.SubscribeAppLovinImpressions();
                _subscribed = true;
            }
        }

        private string GetKey() {
#if UNITY_ANDROID
            return EverMakerManager.Instance.settings.androidMmpKey;
#elif UNITY_IOS
            return EverMakerManager.Instance.settings.iosMmpKey;
#else
            return "";
#endif
        }

        public void SendCustomEvent(string name) {
            if (_consented) _mmp.SendEvent(name);
        }
        public void SendCustomEventWithValue(string name, string value) {
            if (_consented) _mmp.SendEvent(name, value);
        }
    }
}
