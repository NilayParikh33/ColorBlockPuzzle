using UnityEngine;
using UnityEngine.UI;

namespace PrismBlocks.UI
{
    /// <summary>
    /// Effects drawn over the board: the mirror axis while Refraction is armed, and the light beam when it fires.
    /// Lives on its own rect above the board so runtime-created cells never cover it.
    /// </summary>
    public sealed class BoardFxView : MonoBehaviour
    {
        [SerializeField] private Image axis;
        [SerializeField] private Image beam;
        [SerializeField] private float beamDuration = 0.45f;

        private bool _axisVisible;
        private float _axisPulse;
        private float _beamTime = -1f;

        private void Awake()
        {
            axis.enabled = false;
            beam.enabled = false;
        }

        public void SetAxisVisible(bool visible)
        {
            _axisVisible = visible;
            axis.enabled = visible;
        }

        public void PlayBeam()
        {
            _beamTime = 0f;
            beam.enabled = true;
        }

        public void ResetFx()
        {
            SetAxisVisible(false);
            _beamTime = -1f;
            beam.enabled = false;
        }

        private void Update()
        {
            if (_axisVisible)
            {
                _axisPulse += Time.deltaTime * 4f;
                Color c = Color.white;
                c.a = 0.35f + 0.25f * Mathf.Sin(_axisPulse);
                axis.color = c;
            }

            if (_beamTime >= 0f)
            {
                _beamTime += Time.deltaTime;
                float k = Mathf.Clamp01(_beamTime / beamDuration);
                RectTransform r = beam.rectTransform;
                r.sizeDelta = new Vector2(Mathf.Lerp(60f, 360f, k), r.sizeDelta.y);
                Color c = Color.white;
                c.a = (1f - k) * 0.9f;
                beam.color = c;
                if (k >= 1f)
                {
                    _beamTime = -1f;
                    beam.enabled = false;
                }
            }
        }
    }
}
