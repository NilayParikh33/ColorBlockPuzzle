using System.Collections;
using UnityEngine;

namespace PrismBlocks.UI
{
    /// <summary>
    /// Base for full-screen panels: fades a CanvasGroup in/out and blocks input while hidden.
    /// The GameObject stays active (invisible when hidden) so references and coroutines always work.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class UIScreen : MonoBehaviour
    {
        [SerializeField] private float fadeDuration = 0.2f;

        private CanvasGroup _group;
        private Coroutine _fade;

        public bool IsVisible { get; private set; }

        protected CanvasGroup Group => _group != null ? _group : (_group = GetComponent<CanvasGroup>());

        public void Show(bool instant = false) => SetVisible(true, instant);

        public void Hide(bool instant = false) => SetVisible(false, instant);

        private void SetVisible(bool visible, bool instant)
        {
            IsVisible = visible;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (_fade != null) StopCoroutine(_fade);
            _fade = null;
            Group.blocksRaycasts = visible;
            Group.interactable = false;

            if (visible) OnShown();
            if (instant || !isActiveAndEnabled)
            {
                Group.alpha = visible ? 1f : 0f;
                Group.interactable = visible;
                return;
            }
            _fade = StartCoroutine(Fade(visible ? 1f : 0f, visible));
        }

        protected virtual void OnShown() { }

        private IEnumerator Fade(float target, bool interactableAtEnd)
        {
            float start = Group.alpha;
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                Group.alpha = Mathf.Lerp(start, target, t / fadeDuration);
                yield return null;
            }
            Group.alpha = target;
            Group.interactable = interactableAtEnd;
            _fade = null;
        }
    }
}
