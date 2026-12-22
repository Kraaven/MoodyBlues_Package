using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// The screen: title panel with the seed, hearts and coins, one prompt line, the recording dot and
    /// the end card. Text is rewritten only when its value changes.
    /// </summary>
    public sealed class DungeonHud : MonoBehaviour
    {
        [Header("Title")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private InputField seedField;
        [SerializeField] private Button diceButton;

        [Header("In a run")]
        [SerializeField] private GameObject runPanel;
        [SerializeField] private Text hearts;
        [SerializeField] private Text coins;
        [SerializeField] private Text time;
        [SerializeField] private Image hurtFlash;

        [Header("Always")]
        [SerializeField] private Text prompt;
        [SerializeField] private Text notice;
        [SerializeField] private GameObject recordingIndicator;
        [SerializeField] private Text recordingStatus;

        [Header("End card")]
        [SerializeField] private GameObject endPanel;
        [SerializeField] private Text endTitle;
        [SerializeField] private Text endValues;
        [SerializeField] private Text endNote;

        private int _shownHearts = -1;
        private int _shownCoins = -1;
        private int _shownSecond = -1;
        private bool _typedLastFrame;
        private bool? _recording;

        /// <summary>
        /// True while the seed field has focus. It also covers the frame in which focus is dropped, so
        /// that the key which closed the field is not read as a game key.
        /// </summary>
        public bool IsTypingSeed => titlePanel.activeSelf && (seedField.isFocused || _typedLastFrame);

        public string Seed
        {
            get => seedField.text;
            set => seedField.text = value;
        }

        private void Awake()
        {
            diceButton.onClick.AddListener(() =>
            {
                Seed = SeedText.Random(System.Environment.TickCount);
                // A selected button would react to Enter and Space afterwards.
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            });
        }

        private void LateUpdate()
        {
            _typedLastFrame = seedField.isFocused;

            Color flash = hurtFlash.color;
            if (flash.a <= 0f) return;
            flash.a = Mathf.Max(0f, flash.a - Time.deltaTime);
            hurtFlash.color = flash;
        }

        public void ShowTitle(string seed)
        {
            Seed = seed;
            titlePanel.SetActive(true);
            runPanel.SetActive(false);
            endPanel.SetActive(false);
            SetRecording(false);
        }

        public void ShowRun()
        {
            seedField.DeactivateInputField();
            titlePanel.SetActive(false);
            endPanel.SetActive(false);
            runPanel.SetActive(true);
            _shownHearts = _shownCoins = _shownSecond = -1;
        }

        public void ShowEnd(string title, string values, string note)
        {
            runPanel.SetActive(false);
            endPanel.SetActive(true);
            endTitle.text = title;
            endValues.text = values;
            endNote.text = note;
            SetPrompt(string.Empty);
        }

        public void HideEnd() => endPanel.SetActive(false);

        public void SetStats(int heartCount, int maxHearts, int coinCount, float seconds)
        {
            if (heartCount != _shownHearts)
            {
                _shownHearts = heartCount;
                hearts.text = new string('♥', heartCount) + "<color=#55445588>" + new string('♥', maxHearts - heartCount) + "</color>";
            }
            if (coinCount != _shownCoins)
            {
                _shownCoins = coinCount;
                coins.text = coinCount.ToString();
            }
            if ((int)seconds != _shownSecond)
            {
                _shownSecond = (int)seconds;
                time.text = RunStats.Clock(seconds);
            }
        }

        public void SetPrompt(string text)
        {
            if (!ReferenceEquals(prompt.text, text)) prompt.text = text;
        }

        public void SetNotice(string text) => notice.text = text;

        public void SetRecording(bool live)
        {
            if (_recording == live) return;
            _recording = live;
            recordingIndicator.SetActive(live);
            recordingStatus.text = live ? "Recording" : "Not recording";
        }

        public void FlashHurt()
        {
            Color flash = hurtFlash.color;
            flash.a = 0.45f;
            hurtFlash.color = flash;
        }
    }
}
