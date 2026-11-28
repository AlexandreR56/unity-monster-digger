using UnityEngine;

namespace EverMakerSDK {
    [DefaultExecutionOrder(-50)]
    public class EverMakerManager : Singleton<EverMakerManager> {

        public static readonly string PrivacyPolicyLink = "https://brototo.fr/privacy/";

        public EverMakerSettings settings;

        protected override void Awake() {
            base.Awake();
        }
    }
}
