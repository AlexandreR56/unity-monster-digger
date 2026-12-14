using UnityEngine;

namespace Brototo.Gameplay
{
    /// <summary>Suspends scaled gameplay time while the application is in the background.</summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class BackgroundPause : MonoBehaviour
    {
        private bool applicationPaused, focused = true, ownsPause;
        private MonoBehaviour menuOwner;
        private bool fullscreenAdPaused, connectionPaused;
        public bool IsApplicationActive => !applicationPaused && focused;
        public bool CanOpenMenu => isActiveAndEnabled && IsApplicationActive && !ownsPause && Time.timeScale > 0f;

        public bool TryOpenMenu(MonoBehaviour owner)
        {
            if (owner == null || !CanOpenMenu) return false;
            menuOwner = owner;
            Refresh();
            return true;
        }

        public void CloseMenu(MonoBehaviour owner)
        {
            if (menuOwner != owner) return;
            menuOwner = null;
            Refresh();
        }

        public void SetFullscreenAdPaused(bool paused) { fullscreenAdPaused = paused; Refresh(); }
        public void SetConnectionPaused(bool paused) { connectionPaused = paused; Refresh(); }
        private float previousScale;

        private void OnEnable()
        {
            focused = Application.isFocused;
            Refresh();
        }
        private void OnApplicationPause(bool paused) { applicationPaused = paused; Refresh(); }
        private void OnApplicationFocus(bool value) { focused = value; Refresh(); }
        private void Refresh()
        {
            if (!Application.isPlaying) return;
            bool shouldPause = !IsApplicationActive || menuOwner != null || fullscreenAdPaused || connectionPaused;
            if (shouldPause == ownsPause) return;
            if (shouldPause)
            {
                previousScale = Time.timeScale;
                Time.timeScale = 0f;
                ownsPause = true;
            }
            else Release();
        }
        private void Release()
        {
            // Respect another explicit time-scale change instead of overwriting it on resume.
            if (ownsPause && Mathf.Approximately(Time.timeScale, 0f)) Time.timeScale = previousScale;
            ownsPause = false;
        }
        private void OnDisable()
        {
            menuOwner = null;
            fullscreenAdPaused = connectionPaused = false;
            Release();
        }
    }
}
