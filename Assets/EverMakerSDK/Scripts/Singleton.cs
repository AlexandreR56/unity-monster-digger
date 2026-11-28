using UnityEngine;

namespace EverMakerSDK {

    public class Singleton<T> : MonoBehaviour where T : Object {
        protected static T _instance;
        public static T Instance => _instance;

        protected virtual void Awake() {
            if (_instance != null) {
                Destroy(this);
            } else {
                _instance = this as T;
            }

        }
    }

}