using System.Collections;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Brototo.Gameplay
{
    /// <summary>Reuses Idle Egg's press feedback while keeping the touch rectangle fixed.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Button))]
    public sealed class ButtonPressBounce : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, ISubmitHandler
    {
        [SerializeField, Min(0.05f)] private float duration = 0.24f;
        [SerializeField, Range(0.5f, 1f)] private float pressedScale = 0.88f;
        [SerializeField, Range(1f, 1.25f)] private float reboundScale = 1.08f;

        private Button button;
        private RectTransform visual;
        private AudioSource pressSound;
        private Vector3 restingScale;
        private Coroutine animation;
        private Coroutine priceAnimation;
        private Text priceLabel;
        private Func<bool> insufficientFunds;
        private Vector3 priceScale;
        private Color priceColor;

        internal void ConfigurePressSound(AudioSource sound) => pressSound = sound;

        public void ConfigureUnavailableFeedback(Text price, Func<bool> isInsufficient)
        {
            priceLabel = price;
            insufficientFunds = isInsufficient;
        }

        private void Awake()
        {
            button = GetComponent<Button>();
            visual = button.targetGraphic != null ? button.targetGraphic.rectTransform : null;
            if (visual != null)
                restingScale = visual.localScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                Play();
        }

        public void OnSubmit(BaseEventData eventData) => Play();

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && !button.IsInteractable() &&
                insufficientFunds != null && insufficientFunds())
            {
                PlayPriceFeedback();
            }
        }

        public void PlayPriceFeedback()
        {
            if (!isActiveAndEnabled || priceLabel == null || !priceLabel.gameObject.activeInHierarchy) return;
            if (priceAnimation != null)
            {
                StopCoroutine(priceAnimation);
                priceLabel.rectTransform.localScale = priceScale;
                priceLabel.color = priceColor;
            }
            priceScale = priceLabel.rectTransform.localScale;
            priceColor = priceLabel.color;
            priceAnimation = StartCoroutine(AnimatePrice());
        }

        private IEnumerator AnimatePrice()
        {
            float elapsed = 0f;
            priceLabel.rectTransform.localScale = priceScale * 1.18f;
            priceLabel.color = new Color(1f, .42f, .32f, priceColor.a);
            while (elapsed < .32f)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / .32f);
                float pulse = Mathf.Exp(-5f * t) * Mathf.Cos(3f * Mathf.PI * t);
                priceLabel.rectTransform.localScale = priceScale * (1f + .18f * pulse);
                priceLabel.color = Color.Lerp(priceColor, new Color(1f, .42f, .32f, priceColor.a), 1f - t);
            }
            priceLabel.rectTransform.localScale = priceScale;
            priceLabel.color = priceColor;
            priceAnimation = null;
        }

        public void PlayGuidance() => Play(true);

        private void Play(bool guidance = false)
        {
            if (!isActiveAndEnabled || visual == null || (!guidance && !button.IsInteractable()))
                return;

            if (!guidance && pressSound != null && pressSound.clip != null) pressSound.Play();
            if (animation != null)
                StopCoroutine(animation);
            animation = StartCoroutine(Animate());
        }

        private IEnumerator Animate()
        {
            float elapsed = 0f;
            visual.localScale = restingScale * pressedScale;
            while (elapsed < duration)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float scale = progress < 0.5f
                    ? Mathf.Lerp(pressedScale, reboundScale, Mathf.SmoothStep(0f, 1f, progress * 2f))
                    : Mathf.Lerp(reboundScale, 1f, Mathf.SmoothStep(0f, 1f, (progress - 0.5f) * 2f));
                visual.localScale = restingScale * scale;
            }

            visual.localScale = restingScale;
            animation = null;
        }

        private void OnDisable() => ResetAnimations();
        private void OnApplicationPause(bool paused) { if (paused) ResetAnimations(); }
        private void OnApplicationFocus(bool focused) { if (!focused) ResetAnimations(); }

        private void ResetAnimations()
        {
            if (animation != null)
                StopCoroutine(animation);
            animation = null;
            if (visual != null)
                visual.localScale = restingScale;
            if (priceAnimation != null)
            {
                StopCoroutine(priceAnimation);
                priceAnimation = null;
                if (priceLabel != null)
                {
                    priceLabel.rectTransform.localScale = priceScale;
                    priceLabel.color = priceColor;
                }
            }
        }
    }
}
