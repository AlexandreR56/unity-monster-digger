using Brototo.Gameplay;
using Brototo.Movement;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MonsterDigger.Exploration
{
    public sealed class ExplorationHud : MonoBehaviour
    {
        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] private EconomyState economy;
        [SerializeField] private BackgroundPause pause;
        [SerializeField] private FloatingJoystick joystick;
        [SerializeField] private GameObject modal;
        [SerializeField] private GameObject[] pages;
        [SerializeField] private Button[] shortcuts;
        [SerializeField] private Button[] closers;
        [SerializeField] private RectTransform footer;
        [SerializeField] private TMP_Text gold, bag, bones, skulls, rareSkulls, questCarried, questStored;
        [SerializeField] private Slider sound, music;

        private bool preferencesChanged;
        private float footerHeight;
        private float bottomInset = -1f;
        private int lastCarried;
        private ButtonPressBounce bagPulse;
        private Vector2 footerCanvasSize;

        private void Awake()
        {
            for (int i = 0; i < shortcuts.Length; i++)
            {
                int page = i;
                shortcuts[i].onClick.AddListener(() => Open(page));
            }
            foreach (Button close in closers)
                close.onClick.AddListener(Close);
            BindVolume(sound, GameAudioMix.Channel.SoundEffects);
            BindVolume(music, GameAudioMix.Channel.Music);
            footerHeight = footer.sizeDelta.y;
            bagPulse = shortcuts[0].GetComponent<ButtonPressBounce>();
        }

        private void OnEnable()
        {
            economy.Changed += RefreshGold;
            exploration.InventoryChanged += RefreshInventory;
        }

        private void Start()
        {
            RefreshGold();
            RefreshInventory();
        }

        private void Update()
        {
            ExtendFooterUnderSafeArea();
            if (modal.activeSelf && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                Close();
        }

        private void ExtendFooterUnderSafeArea()
        {
            if (Screen.height <= 0)
                return;
            float inset = Screen.safeArea.yMin / Screen.height;
            var canvasSize = ((RectTransform)footer.parent).rect.size;
            if (inset == bottomInset && canvasSize == footerCanvasSize)
                return;
            bottomInset = inset;
            footerCanvasSize = canvasSize;
            footer.sizeDelta = new Vector2(0f, footerHeight + inset * canvasSize.y);
        }

        private void Open(int page)
        {
            if (!pause.TryOpenMenu(this))
                return;
            joystick.CancelInput();
            for (int i = 0; i < pages.Length; i++)
                pages[i].SetActive(i == page);
            modal.SetActive(true);
        }

        private void Close()
        {
            if (!modal.activeSelf)
                return;
            modal.SetActive(false);
            SaveAudio();
            pause.CloseMenu(this);
        }

        private void RefreshGold() => gold.text = economy.Coins.ToString("N0");

        private void RefreshInventory()
        {
            var findings = exploration.Inventory();
            bag.text = $"{exploration.CarriedCount}/{exploration.BagCapacity}";
            if (exploration.CarriedCount > lastCarried && bagPulse != null)
                bagPulse.PlayGuidance();
            lastCarried = exploration.CarriedCount;
            bones.text = findings.Bones.ToString();
            skulls.text = findings.Skulls.ToString();
            rareSkulls.text = findings.RareSkulls.ToString();
            questCarried.text = bag.text;
            questStored.text = findings.Stored.ToString();
        }

        private void BindVolume(Slider slider, GameAudioMix.Channel channel)
        {
            slider.SetValueWithoutNotify(GameAudioMix.Level(channel));
            slider.onValueChanged.AddListener(value =>
            {
                GameAudioMix.SetLevel(channel, Mathf.RoundToInt(value));
                preferencesChanged = true;
            });
        }

        private void SaveAudio()
        {
            if (!preferencesChanged)
                return;
            PlayerPrefs.Save();
            preferencesChanged = false;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveAudio();
        }

        private void OnDisable()
        {
            Close();
            economy.Changed -= RefreshGold;
            exploration.InventoryChanged -= RefreshInventory;
        }
    }
}
