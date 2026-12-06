using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PrismBlocks.UI
{
    /// <summary>Home screen: logo, mode select (Prism / Classic) with best scores, and settings.</summary>
    public sealed class MainMenuView : UIScreen
    {
        [SerializeField] private Button prismButton;
        [SerializeField] private TMP_Text prismButtonLabel;
        [SerializeField] private TMP_Text prismBestText;
        [SerializeField] private Button classicButton;
        [SerializeField] private TMP_Text classicButtonLabel;
        [SerializeField] private TMP_Text classicBestText;
        [SerializeField] private Button settingsButton;
        [Tooltip("Decorative prism blocks that gently bob.")]
        [SerializeField] private RectTransform[] decorBlocks = new RectTransform[0];

        private Vector2[] _decorBase;
        private float _time;

        public event Action PrismRequested;
        public event Action ClassicRequested;
        public event Action SettingsRequested;

        private void Awake()
        {
            prismButton.onClick.AddListener(() => PrismRequested?.Invoke());
            classicButton.onClick.AddListener(() => ClassicRequested?.Invoke());
            settingsButton.onClick.AddListener(() => SettingsRequested?.Invoke());
            _decorBase = new Vector2[decorBlocks.Length];
            for (int i = 0; i < decorBlocks.Length; i++) _decorBase[i] = decorBlocks[i].anchoredPosition;
        }

        private void OnDestroy()
        {
            prismButton.onClick.RemoveAllListeners();
            classicButton.onClick.RemoveAllListeners();
            settingsButton.onClick.RemoveAllListeners();
        }

        public void Refresh(int prismBest, bool prismHasSave, int classicBest, bool classicHasSave)
        {
            prismButtonLabel.text = prismHasSave ? "CONTINUE PRISM" : "PLAY PRISM";
            classicButtonLabel.text = classicHasSave ? "CONTINUE CLASSIC" : "CLASSIC";
            prismBestText.SetText("Best {0}", prismBest);
            classicBestText.SetText("Best {0}", classicBest);
        }

        private void Update()
        {
            if (!IsVisible || _decorBase == null) return;
            _time += Time.deltaTime;
            for (int i = 0; i < decorBlocks.Length; i++)
            {
                float y = Mathf.Sin(_time * 2.2f + i * 0.7f) * 14f;
                decorBlocks[i].anchoredPosition = _decorBase[i] + new Vector2(0f, y);
            }
        }
    }
}
