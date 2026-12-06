using System.Collections;
using PrismBlocks.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PrismBlocks.Gameplay
{
    /// <summary>
    /// One of the three tray positions. Owns the PieceView, its tray presentation and the
    /// return-home animation; forwards touch input to the <see cref="PieceDragController"/>.
    /// The GameObject needs a raycast-target Graphic (a transparent Image) as its touch area.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class TraySlot : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private int slotIndex;
        [Tooltip("Max scale of a piece in the tray relative to its on-board size.")]
        [Range(0.3f, 1f)] [SerializeField] private float trayScale = 0.56f;
        [Tooltip("Fraction of the slot width a piece may occupy.")]
        [Range(0.5f, 1f)] [SerializeField] private float maxWidthFraction = 0.92f;
        [Tooltip("Upper bound for the piece scale when the tray is taller than its design height (tall phones).")]
        [Range(0.3f, 1f)] [SerializeField] private float maxTallScreenScale = 0.72f;
        [Tooltip("Slot height the base tray scale was designed for.")]
        [SerializeField] private float designHeight = 360f;

        private const float PopInDuration = 0.18f;

        private RectTransform _rect;
        private PieceView _piece;
        private PieceDragController _drag;
        private TrayPiece _current;
        private Coroutine _motion;
        private float _localTrayScale = 1f;

        public int SlotIndex => slotIndex;
        public RectTransform Rect => _rect;
        public PieceView Piece => _piece;
        public bool HasPiece => _current != null;
        public float LocalTrayScale => _localTrayScale;

        public void Init(PieceDragController drag, Sprite blockSprite)
        {
            _rect = (RectTransform)transform;
            _drag = drag;

            var go = new GameObject("Piece", typeof(RectTransform), typeof(CanvasGroup), typeof(PieceView));
            var pieceRect = (RectTransform)go.transform;
            pieceRect.SetParent(_rect, false);
            pieceRect.anchorMin = pieceRect.anchorMax = new Vector2(0.5f, 0.5f);
            _piece = go.GetComponent<PieceView>();
            _piece.Init(blockSprite);
            _piece.Hide();
        }

        /// <summary>
        /// Shows (or hides, when null) the tray piece. Rebuilds only when the piece instance changes,
        /// so running animations are not restarted by routine refreshes.
        /// </summary>
        public void SetPiece(TrayPiece piece, Color color, float boardPitch, float boardCellSize, float boardToSlotScale, bool fits, bool animate)
        {
            if (!ReferenceEquals(piece, _current))
            {
                _current = piece;
                StopMotion();
                if (piece == null)
                {
                    _piece.Hide();
                    return;
                }

                _piece.Show(piece.Shape, color, boardPitch, boardCellSize);
                _boardPitch = boardPitch;
                _boardToSlot = boardToSlotScale;
                ComputeScale();

                SnapHome();
                if (animate) _motion = StartCoroutine(PopInRoutine());
            }

            if (_current != null) _piece.SetAlpha(fits ? 1f : _drag.UnplaceableAlpha);
        }

        private float _boardPitch;
        private float _boardToSlot = 1f;

        /// <summary>Re-fits the current piece after a layout change (e.g. rotation, safe-area change).</summary>
        public void Relayout(float boardToSlotScale)
        {
            if (_current == null) return;
            _boardToSlot = boardToSlotScale;
            ComputeScale();
            if (_motion == null && _piece.Rect.parent == _rect) SnapHome();
        }

        private void ComputeScale()
        {
            ShapeDefinition shape = _current.Shape;
            float cap = Mathf.Clamp(trayScale * _rect.rect.height / designHeight, trayScale, maxTallScreenScale);
            float widthLimit = _rect.rect.width * maxWidthFraction / (shape.Width * _boardPitch * _boardToSlot);
            float heightLimit = _rect.rect.height * maxWidthFraction / (shape.Height * _boardPitch * _boardToSlot);
            _localTrayScale = Mathf.Min(cap, widthLimit, heightLimit) * _boardToSlot;
        }

        public void SnapHome()
        {
            StopMotion();
            RectTransform p = _piece.Rect;
            p.SetParent(_rect, false);
            p.anchoredPosition = Vector2.zero;
            p.localScale = new Vector3(_localTrayScale, _localTrayScale, 1f);
        }

        public void BeginLift(RectTransform dragLayer)
        {
            StopMotion();
            _piece.Rect.SetParent(dragLayer, true);
            _piece.SetAlpha(1f);
        }

        public void ReturnHome(float duration, float alphaWhenHome)
        {
            StopMotion();
            _motion = StartCoroutine(ReturnRoutine(duration, alphaWhenHome));
        }

        private void StopMotion()
        {
            if (_motion != null)
            {
                StopCoroutine(_motion);
                _motion = null;
            }
        }

        private IEnumerator PopInRoutine()
        {
            RectTransform p = _piece.Rect;
            float t = 0f;
            while (t < PopInDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / PopInDuration);
                float s = _localTrayScale * EaseOutBack(k);
                p.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            p.localScale = new Vector3(_localTrayScale, _localTrayScale, 1f);
            _motion = null;
        }

        private IEnumerator ReturnRoutine(float duration, float alphaWhenHome)
        {
            RectTransform p = _piece.Rect;
            Vector3 startPos = p.position;
            Vector3 startScale = p.lossyScale;
            float targetLossy = _localTrayScale * _rect.lossyScale.x;
            float t = 0f;

            while (t < duration)
            {
                t += Time.deltaTime;
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / duration), 3f);
                p.position = Vector3.Lerp(startPos, _rect.position, k);
                float lossy = Mathf.Lerp(startScale.x, targetLossy, k);
                float parentScale = p.parent != null ? p.parent.lossyScale.x : 1f;
                float local = lossy / parentScale;
                p.localScale = new Vector3(local, local, 1f);
                yield return null;
            }

            _motion = null;
            SnapHome();
            _piece.SetAlpha(alphaWhenHome);
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float m = x - 1f;
            return 1f + c3 * m * m * m + c1 * m * m;
        }

        public void OnPointerDown(PointerEventData eventData) => _drag.OnSlotPointerDown(this, eventData);
        public void OnDrag(PointerEventData eventData) => _drag.OnSlotDrag(this, eventData);
        public void OnPointerUp(PointerEventData eventData) => _drag.OnSlotPointerUp(this, eventData);
    }
}
