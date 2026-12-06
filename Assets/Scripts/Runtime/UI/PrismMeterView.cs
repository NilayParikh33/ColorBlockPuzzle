using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PrismBlocks.UI
{
    /// <summary>
    /// Prism Mode meter. Fills with a rainbow as lines clear; when full it glows and becomes a button that
    /// arms Refraction. Tapping again while armed cancels. Purely a view: the session owns the charge.
    /// </summary>
    public sealed class PrismMeterView : MonoBehaviour
    {
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image glow;
        [SerializeField] private Image armedOutline;
        [SerializeField] private Button button;
        [SerializeField] private Color idleLabelColor = new Color32(0x7A, 0x80, 0x90, 0xFF);
        [SerializeField] private float fillSpeed = 2.5f;

        private float _shown;
        private float _target;
        private bool _charged;
        private bool _armed;
        private float _pulse;

        public event Action Tapped;

        private void Awake()
        {
            button.onClick.AddListener(OnClick);
            ApplyVisuals();
        }

        private void OnDestroy() => button.onClick.RemoveListener(OnClick);

        public void SetState(int charge, int max, bool charged, bool armed, bool instant)
        {
            _target = max > 0 ? Mathf.Clamp01((float)charge / max) : 0f;
            if (instant) _shown = _target;
            _charged = charged;
            _armed = armed;
            ApplyVisuals();
        }

        private void OnClick()
        {
            if (_charged) Tapped?.Invoke();
        }

        private void Update()
        {
            if (!Mathf.Approximately(_shown, _target))
            {
                _shown = Mathf.MoveTowards(_shown, _target, fillSpeed * Time.deltaTime);
                fill.fillAmount = _shown;
                if (!_charged) label.SetText("PRISM {0}%", Mathf.RoundToInt(_shown * 100f));
            }

            if (_charged)
            {
                _pulse += Time.deltaTime * (_armed ? 9f : 5f);
                float k = 0.5f + 0.5f * Mathf.Sin(_pulse);
                Color g = _armed ? new Color(0.55f, 0.47f, 1f, 1f) : new Color(1f, 0.8f, 0.35f, 1f);
                g.a = 0.35f + 0.55f * k;
                glow.color = g;
                float s = 1f + (_armed ? 0.025f : 0.015f) * k;
                transform.localScale = new Vector3(s, s, 1f);
            }
        }

        private void ApplyVisuals()
        {
            fill.fillAmount = _shown;
            glow.enabled = _charged;
            armedOutline.enabled = _armed;
            button.interactable = _charged;
            if (!_charged) transform.localScale = Vector3.one;

            if (_armed) label.text = "REFRACTION ARMED - TAP TO CANCEL";
            else if (_charged) label.text = "PRISM FULL - TAP TO REFRACT";
            else label.SetText("PRISM {0}%", Mathf.RoundToInt(_shown * 100f));
            label.color = _charged || _shown > 0.5f ? Color.white : idleLabelColor;
        }
    }
}
