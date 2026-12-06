using System.Collections;
using PrismBlocks.Core;
using TMPro;
using UnityEngine;

namespace PrismBlocks.UI
{
    /// <summary>Score, best score and the praise/combo banner shown over the board.</summary>
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text bestText;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private float scoreRollDuration = 0.35f;
        [SerializeField] private float feedbackDuration = 0.95f;

        private int _shownScore;
        private int _targetScore;
        private float _rollFrom;
        private float _rollTimer;
        private Coroutine _feedback;
        private RectTransform _scoreRect;

        private void Awake()
        {
            _scoreRect = scoreText.rectTransform;
            if (feedbackText != null) feedbackText.gameObject.SetActive(false);
        }

        public void SetScore(int score, bool animate)
        {
            _targetScore = score;
            if (!animate)
            {
                _shownScore = score;
                _rollTimer = scoreRollDuration;
                scoreText.SetText("{0}", score);
                return;
            }
            _rollFrom = _shownScore;
            _rollTimer = 0f;
        }

        public void SetBest(int best) => bestText.SetText("{0}", best);

        /// <summary>
        /// Praise scales with the move. Prism Mode adds Refraction and Spectrum callouts; the sub-line
        /// carries secondary info (combo, spectrum, meter charged). Mirrors the browser playtest exactly.
        /// </summary>
        public void ShowMoveFeedback(MoveResult move)
        {
            if (feedbackText == null) return;
            int lines = move.LinesCleared, spectrum = move.SpectrumLines;
            string message = null;
            if (move.PerfectClear) message = "Prism Perfect!";
            else if (move.Refracted) message = "Refraction!";
            else if (spectrum > 0) message = spectrum > 1 ? "Double Spectrum!" : "Spectrum!";
            else if (lines >= 4) message = "Spectacular!";
            else if (lines == 3) message = "Excellent!";
            else if (lines == 2) message = "Great!";
            else if (lines == 1 && move.ComboStreak >= 2) message = "Nice!";

            _sub.Clear();
            if (spectrum > 0 && message != null && !message.Contains("Spectrum")) _sub.Append("Spectrum");
            if (move.ComboStreak >= 2) AppendSub($"Combo x{move.ComboStreak}");
            if (move.PrismBecameCharged)
            {
                if (message == null) message = "Prism Charged!";
                else AppendSub("Prism charged");
            }
            if (message == null) return;

            if (_sub.Length > 0) message += $"\n<size=60%>{_sub}</size>";
            if (_feedback != null) StopCoroutine(_feedback);
            _feedback = StartCoroutine(FeedbackRoutine(message));
        }

        public void HideFeedback()
        {
            if (_feedback != null) StopCoroutine(_feedback);
            _feedback = null;
            if (feedbackText != null) feedbackText.gameObject.SetActive(false);
        }

        private readonly System.Text.StringBuilder _sub = new System.Text.StringBuilder(48);

        private void AppendSub(string part)
        {
            if (_sub.Length > 0) _sub.Append("  |  ");
            _sub.Append(part);
        }

        private void Update()
        {
            if (_rollTimer >= scoreRollDuration) return;
            _rollTimer += Time.deltaTime;
            float k = Mathf.Clamp01(_rollTimer / scoreRollDuration);
            float eased = 1f - (1f - k) * (1f - k);
            int value = Mathf.RoundToInt(Mathf.Lerp(_rollFrom, _targetScore, eased));
            if (value != _shownScore)
            {
                _shownScore = value;
                scoreText.SetText("{0}", value);
            }
            float pulse = 1f + 0.08f * Mathf.Sin(k * Mathf.PI);
            _scoreRect.localScale = new Vector3(pulse, pulse, 1f);
        }

        private IEnumerator FeedbackRoutine(string message)
        {
            feedbackText.text = message;
            feedbackText.gameObject.SetActive(true);
            RectTransform rect = feedbackText.rectTransform;
            float t = 0f;
            while (t < feedbackDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / feedbackDuration);
                float scale = k < 0.18f ? Mathf.Lerp(0.6f, 1.12f, k / 0.18f) : k < 0.3f ? Mathf.Lerp(1.12f, 1f, (k - 0.18f) / 0.12f) : 1f;
                rect.localScale = new Vector3(scale, scale, 1f);
                feedbackText.alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
                yield return null;
            }
            feedbackText.gameObject.SetActive(false);
            _feedback = null;
        }
    }
}
