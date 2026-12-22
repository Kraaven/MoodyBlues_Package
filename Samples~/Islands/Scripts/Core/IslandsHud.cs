using System;
using UnityEngine;
using UnityEngine.UI;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>All screen text. The canvas is built into the scene; screen UI is not part of a replay.</summary>
    public sealed class IslandsHud : MonoBehaviour
    {
        [SerializeField] private GameObject title;
        [SerializeField] private Text prompt;
        [SerializeField] private Text banner;
        [SerializeField] private Text message;
        [SerializeField] private Text status;
        [SerializeField] private Text coins;
        [SerializeField] private Image recordDot;
        [SerializeField] private Image fade;
        [SerializeField] private GameObject dayCard;
        [SerializeField] private Text cardTitle;
        [SerializeField] private Text cardText;
        [SerializeField] private Text cardStatus;
        [SerializeField] private Button againButton;

        private float _bannerUntil, _messageUntil, _fadeTarget;
        private int _shownCoins;

        /// <summary>The Play again button on the day's card.</summary>
        public event Action AgainPressed;

        private void Awake()
        {
            againButton.onClick.AddListener(() => AgainPressed?.Invoke());
            dayCard.SetActive(false);
        }

        public void ShowTitle(bool visible) => title.SetActive(visible);

        public void SetPrompt(string text)
        {
            // Text only rebuilds when it changes, so this is safe to call every frame.
            if (text == null) text = string.Empty;
            if (prompt.text != text) prompt.text = text;
        }

        /// <summary>A large place name for three seconds.</summary>
        public void Banner(string text)
        {
            banner.text = text;
            _bannerUntil = Time.time + 3f;
        }

        public void Say(string text)
        {
            message.text = text;
            _messageUntil = Time.time + 3.5f;
        }

        public void SetRecording(bool recording, string text)
        {
            recordDot.enabled = recording;
            status.text = text;
        }

        /// <summary>Stays empty until the first coin: they are a find, not a task.</summary>
        public void SetCoins(int count)
        {
            if (count == _shownCoins) return;
            _shownCoins = count;
            coins.text = "Coins  " + count;
        }

        public void FadeTo(float alpha) => _fadeTarget = alpha;

        public void ShowCard(string heading, string text)
        {
            cardTitle.text = heading;
            cardText.text = text;
            againButton.gameObject.SetActive(false);
            dayCard.SetActive(true);
        }

        public void SetCardStatus(string text) => cardStatus.text = text;

        public void OfferAgain() => againButton.gameObject.SetActive(true);

        private void Update()
        {
            SetAlpha(banner, Mathf.Clamp01((_bannerUntil - Time.time) * 2f));
            SetAlpha(message, Mathf.Clamp01((_messageUntil - Time.time) * 2f));
            float alpha = Mathf.MoveTowards(fade.color.a, _fadeTarget, Time.deltaTime);
            SetAlpha(fade, alpha);
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            if (Mathf.Approximately(color.a, alpha)) return;
            color.a = alpha;
            graphic.color = color;
        }
    }
}
