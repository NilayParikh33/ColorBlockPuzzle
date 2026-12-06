using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PrismBlocks.Gameplay
{
    /// <summary>
    /// One board cell: a static empty-slot background plus a block image on top.
    /// Two layers keep uGUI batching to ~2 draw calls (all backgrounds, then all blocks).
    /// </summary>
    public sealed class CellView : MonoBehaviour
    {
        private const float PlaceDuration = 0.16f;
        private const float ClearFlashDuration = 0.07f;
        private const float ClearShrinkDuration = 0.22f;

        private Image _block;
        private RectTransform _blockRect;
        private Coroutine _animation;

        public void Init(Image background, Image block, Sprite cellSprite, Sprite blockSprite, Color emptyColor)
        {
            background.sprite = cellSprite;
            background.color = emptyColor;
            background.raycastTarget = false;

            _block = block;
            _block.sprite = blockSprite;
            _block.raycastTarget = false;
            _blockRect = block.rectTransform;
            ShowEmpty();
        }

        public void ShowEmpty()
        {
            StopAnimation();
            _block.enabled = false;
        }

        public void ShowBlock(Color color)
        {
            StopAnimation();
            _block.enabled = true;
            _block.color = color;
        }

        public void ShowGhost(Color color, float alpha)
        {
            StopAnimation();
            color.a = alpha;
            _block.enabled = true;
            _block.color = color;
        }

        public void PlayPlace(Color color) => PlayPlace(color, 0f, false);

        /// <summary>Settle animation; <paramref name="delay"/> hides the block first (Refraction "light travel").</summary>
        public void PlayPlace(Color color, float delay, bool flash)
        {
            ShowBlock(color);
            _animation = StartCoroutine(PlaceRoutine(color, delay, flash));
        }

        public void PlayClear(Color color, float delay)
        {
            ShowBlock(color);
            _animation = StartCoroutine(ClearRoutine(color, delay));
        }

        private void StopAnimation()
        {
            if (_animation != null)
            {
                StopCoroutine(_animation);
                _animation = null;
            }
            if (_blockRect != null) _blockRect.localScale = Vector3.one;
        }

        private IEnumerator PlaceRoutine(Color color, float delay, bool flash)
        {
            if (delay > 0f)
            {
                _blockRect.localScale = Vector3.zero;
                while (delay > 0f)
                {
                    delay -= Time.deltaTime;
                    yield return null;
                }
            }

            Color bright = Color.Lerp(color, Color.white, 0.7f);
            float t = 0f;
            while (t < PlaceDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / PlaceDuration);
                // Quick overshoot "settle": 0.82 -> 1.06 -> 1.0
                float s = k < 0.6f ? Mathf.Lerp(0.82f, 1.06f, k / 0.6f) : Mathf.Lerp(1.06f, 1f, (k - 0.6f) / 0.4f);
                _blockRect.localScale = new Vector3(s, s, 1f);
                if (flash) _block.color = Color.Lerp(bright, color, k);
                yield return null;
            }
            _blockRect.localScale = Vector3.one;
            _block.color = color;
            _animation = null;
        }

        private IEnumerator ClearRoutine(Color color, float delay)
        {
            // Manual wait instead of WaitForSeconds: avoids one allocation per cleared cell.
            while (delay > 0f)
            {
                delay -= Time.deltaTime;
                yield return null;
            }

            Color flash = Color.Lerp(color, Color.white, 0.65f);
            float t = 0f;
            while (t < ClearFlashDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / ClearFlashDuration);
                _block.color = Color.Lerp(color, flash, k);
                float s = Mathf.Lerp(1f, 1.12f, k);
                _blockRect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            t = 0f;
            while (t < ClearShrinkDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / ClearShrinkDuration);
                float eased = k * k;
                float s = Mathf.Lerp(1.12f, 0f, eased);
                _blockRect.localScale = new Vector3(s, s, 1f);
                Color c = flash;
                c.a = 1f - eased;
                _block.color = c;
                yield return null;
            }

            _animation = null;
            _blockRect.localScale = Vector3.one;
            _block.enabled = false;
        }
    }
}
