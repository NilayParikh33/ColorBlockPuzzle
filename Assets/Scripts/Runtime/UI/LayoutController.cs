using UnityEngine;

namespace PrismBlocks.UI
{
    /// <summary>
    /// Aspect-aware vertical layout for the game screen. Stacks header → (Prism meter) → board → tray inside
    /// the safe area and spreads spare height as gaps; on tall phones the tray grows so pieces read larger.
    /// Every element is anchored top-center (pivot top-center), and positioned in canvas units.
    /// Fixes the Phase 2 playtest finding: big empty gaps and tiny tray pieces on 20:9 screens.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class LayoutController : MonoBehaviour
    {
        [SerializeField] private RectTransform header;
        [SerializeField] private RectTransform meter;
        [SerializeField] private RectTransform board;
        [SerializeField] private RectTransform boardFx;
        [SerializeField] private RectTransform feedback;
        [SerializeField] private RectTransform tray;

        [SerializeField] private float headerHeight = 300f;
        [SerializeField] private float meterHeight = 64f;
        [SerializeField] private float boardSize = 980f;
        [SerializeField] private float baseTrayHeight = 380f;
        [SerializeField] private float maxExtraTrayHeight = 170f;
        [SerializeField] private Vector2 gapRange = new Vector2(18f, 96f);

        private RectTransform _rect;
        private Vector2 _lastSize;
        private bool _meterVisible = true;

        /// <summary>Height the tray was given in the last layout pass (tray slots scale pieces from this).</summary>
        public float TrayHeight { get; private set; }

        public event System.Action LayoutChanged;

        private void Awake() => _rect = (RectTransform)transform;

        public void SetMeterVisible(bool visible)
        {
            _meterVisible = visible;
            if (meter != null) meter.gameObject.SetActive(visible);
            Apply();
        }

        private void Update()
        {
            if (_rect.rect.size != _lastSize) Apply();
        }

        public void Apply()
        {
            if (_rect == null) _rect = (RectTransform)transform;
            Vector2 size = _rect.rect.size;
            _lastSize = size;
            if (size.y <= 0f) return;

            float width = Mathf.Min(boardSize, size.x - 60f);
            float meterH = _meterVisible ? meterHeight : 0f;
            int gaps = _meterVisible ? 4 : 3; // top-of-header, header→meter, meter→board, board→tray (+bottom margin)
            float fixedHeight = headerHeight + meterH + width + baseTrayHeight;
            float spare = Mathf.Max(0f, size.y - fixedHeight);

            float extraTray = Mathf.Min(maxExtraTrayHeight, spare * 0.3f);
            spare -= extraTray;
            float gap = Mathf.Clamp(spare / (gaps + 1), gapRange.x, gapRange.y);
            float used = fixedHeight + extraTray + gap * gaps;
            float top = Mathf.Max(0f, (size.y - used) * 0.4f); // slightly above center feels better

            float y = -top;
            Place(header, y, width, headerHeight);
            y -= headerHeight + gap;
            if (_meterVisible)
            {
                Place(meter, y, Mathf.Min(660f, width * 0.68f), meterH);
                y -= meterH + gap;
            }
            Place(board, y, width, width);
            Place(boardFx, y, width, width);
            Place(feedback, y - width * 0.5f + 160f, width, 320f);
            y -= width + gap;
            TrayHeight = baseTrayHeight + extraTray;
            Place(tray, y, Mathf.Min(size.x, width + 60f), TrayHeight);

            LayoutChanged?.Invoke();
        }

        private static void Place(RectTransform rt, float y, float width, float height)
        {
            if (rt == null) return;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(width, height);
        }
    }
}
