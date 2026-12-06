using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PrismBlocks.UI
{
    /// <summary>Brand splash: logo pops in, holds briefly, then fades to the menu. Tap skips.</summary>
    public sealed class SplashView : UIScreen
    {
        [SerializeField] private RectTransform logo;
        [SerializeField] private float holdSeconds = 1.1f;
        [Tooltip("Full-screen invisible button: tap to skip.")]
        [SerializeField] private Button skipButton;

        public event Action Finished;

        private bool _done;

        private void Awake()
        {
            if (skipButton != null) skipButton.onClick.AddListener(Skip);
        }

        private void OnDestroy()
        {
            if (skipButton != null) skipButton.onClick.RemoveListener(Skip);
        }

        public void Play()
        {
            _done = false;
            Show(true);
            StartCoroutine(Run());
        }

        /// <summary>Hooked to a full-screen invisible button so impatient players can skip.</summary>
        public void Skip() => Finish();

        private IEnumerator Run()
        {
            float t = 0f;
            while (t < 0.45f && !_done)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.45f);
                float s = Mathf.Lerp(0.7f, 1f, 1f - (1f - k) * (1f - k) * (1f - k));
                logo.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            float hold = holdSeconds;
            while (hold > 0f && !_done)
            {
                hold -= Time.unscaledDeltaTime;
                yield return null;
            }
            Finish();
        }

        private void Finish()
        {
            if (_done) return;
            _done = true;
            logo.localScale = Vector3.one;
            Hide();
            Finished?.Invoke();
        }
    }
}
