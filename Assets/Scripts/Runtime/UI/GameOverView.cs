using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PrismBlocks.UI
{
    /// <summary>
    /// End-of-run card. The "Continue with ad" button slots in here in Phase 5 —
    /// deliberately not stubbed now so there is no dead UI in the build.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class GameOverView : MonoBehaviour
    {
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text bestText;
        [SerializeField] private GameObject newBestBadge;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private RectTransform card;
        [SerializeField] private float fadeDuration = 0.25f;

        private CanvasGroup _group;
        private Coroutine _fade;

        public event Action PlayAgainRequested;
        public event Action HomeRequested;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            playAgainButton.onClick.AddListener(OnPlayAgain);
            if (homeButton != null) homeButton.onClick.AddListener(OnHome);
            HideImmediate();
        }

        private void OnDestroy()
        {
            playAgainButton.onClick.RemoveListener(OnPlayAgain);
            if (homeButton != null) homeButton.onClick.RemoveListener(OnHome);
        }

        private void OnHome()
        {
            if (!_group.interactable) return;
            _group.interactable = false;
            HomeRequested?.Invoke();
        }

        /// <summary>Shows the mode in the title, e.g. "PRISM MODE".</summary>
        public void SetModeName(string modeName)
        {
            if (titleText != null) titleText.text = string.IsNullOrEmpty(modeName) ? "NO MORE MOVES" : modeName.ToUpperInvariant() + "  -  NO MORE MOVES";
        }

        public void Show(int score, int best, bool isNewBest)
        {
            scoreText.SetText("{0}", score);
            bestText.SetText("BEST {0}", best);
            if (newBestBadge != null) newBestBadge.SetActive(isNewBest);
            if (!gameObject.activeSelf) gameObject.SetActive(true); // Awake runs here if it never did
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(FadeIn());
        }

        public void HideImmediate()
        {
            if (_fade != null) StopCoroutine(_fade);
            _fade = null;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
            // Stays active (invisible) so Awake/coroutines always work; CanvasGroup hides it.
        }

        private void OnPlayAgain()
        {
            if (!_group.interactable) return; // guards double taps during the fade
            _group.interactable = false;
            PlayAgainRequested?.Invoke();
        }

        private IEnumerator FadeIn()
        {
            _group.blocksRaycasts = true;
            _group.interactable = false;
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / fadeDuration);
                _group.alpha = k;
                if (card != null)
                {
                    float s = Mathf.Lerp(0.88f, 1f, 1f - (1f - k) * (1f - k));
                    card.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }
            _group.alpha = 1f;
            if (card != null) card.localScale = Vector3.one;
            _group.interactable = true;
            _fade = null;
        }
    }
}
