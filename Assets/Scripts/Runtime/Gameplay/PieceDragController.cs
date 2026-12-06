using PrismBlocks.Configuration;
using PrismBlocks.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PrismBlocks.Gameplay
{
    /// <summary>
    /// Touch → piece movement → board cell → preview → drop. The piece is lifted on touch-down
    /// (no drag threshold), scaled to board size, and held above the finger so it is never hidden
    /// under the player's thumb. Snapping uses the piece's FINAL geometry, not the animated one,
    /// so the preview never lags behind what will actually be placed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PieceDragController : MonoBehaviour
    {
        [SerializeField] private BoardView board;
        [Tooltip("Full-screen rect above the gameplay UI that dragged pieces are parented to.")]
        [SerializeField] private RectTransform dragLayer;
        [Tooltip("Touch: gap between the finger and the bottom of the dragged piece, in board cells (keeps it visible above the thumb).")]
        [SerializeField] private float fingerOffsetCells = 1.2f;
        [Tooltip("Mouse: the piece is centered on the cursor (no thumb to avoid), so the player drops where they point.")]
        [SerializeField] private bool centerOnMouse = true;
        [Tooltip("Snap assist: if the exact cell is blocked, the nearest valid spot within this many cells is used.")]
        [SerializeField] private float snapRadiusCells = 0.95f;
        [Tooltip("Seconds for the piece to grow from tray size to board size.")]
        [SerializeField] private float liftDuration = 0.09f;
        [Tooltip("Seconds for a rejected piece to fly back to its slot.")]
        [SerializeField] private float returnDuration = 0.16f;
        [Tooltip("Higher = the piece follows the finger more tightly.")]
        [SerializeField] private float followSharpness = 40f;

        private IPlacementHandler _handler;
        private BoardTheme _theme;
        private TraySlot _active;
        private int _pointerId;
        private Vector2 _targetLocal;
        private float _liftTimer;
        private float _startScale;
        private bool _isMouse;
        private int _previewRow = int.MinValue;
        private int _previewCol = int.MinValue;
        private bool _previewValid;

        public bool InputEnabled { get; set; } = true;

        /// <summary>Raised when a piece is lifted from the tray (audio/haptics hook).</summary>
        public event System.Action PiecePickedUp;
        /// <summary>Raised when a drop is rejected and the piece flies back.</summary>
        public event System.Action DropRejected;
        public bool IsDragging => _active != null;
        public float UnplaceableAlpha => _theme != null ? _theme.UnplaceablePieceAlpha : 0.35f;

        public void Bind(IPlacementHandler handler, BoardTheme theme)
        {
            _handler = handler;
            _theme = theme;
        }

        /// <summary>Scale that makes a child of <paramref name="parent"/> match the board's on-screen cell size.</summary>
        public float BoardScaleFor(Transform parent) => board.CellRoot.lossyScale.x / parent.lossyScale.x;

        /// <summary>Drops any in-flight drag (new game, game over, app pause).</summary>
        public void CancelDrag()
        {
            if (_active == null) return;
            board.ClearPreview();
            _active.SnapHome();
            _active = null;
        }

        public void OnSlotPointerDown(TraySlot slot, PointerEventData e)
        {
            if (!InputEnabled || _active != null || _handler == null || !slot.HasPiece) return;

            _active = slot;
            _pointerId = e.pointerId;
            // uGUI reports mouse buttons as negative pointer ids, touches as 0..n.
            _isMouse = e.pointerId < 0;
            _previewRow = _previewCol = int.MinValue;
            _previewValid = false;

            slot.BeginLift(dragLayer);
            _startScale = slot.Piece.Rect.localScale.x;
            _liftTimer = 0f;
            UpdateTarget(e.position, e.pressEventCamera);
            slot.Piece.Rect.localPosition = _targetLocal;
            UpdatePreview();
            PiecePickedUp?.Invoke();
        }

        public void OnSlotDrag(TraySlot slot, PointerEventData e)
        {
            if (slot != _active || e.pointerId != _pointerId) return;
            UpdateTarget(e.position, e.pressEventCamera);
            UpdatePreview();
        }

        public void OnSlotPointerUp(TraySlot slot, PointerEventData e)
        {
            if (slot != _active || e.pointerId != _pointerId) return;

            UpdateTarget(e.position, e.pressEventCamera);
            ComputeAnchorCell(out int row, out int col);
            board.ClearPreview();
            _active = null;

            int index = slot.SlotIndex;
            if (InputEnabled && _handler.CanPlace(index, row, col))
            {
                // Snap first so the slot is back in its resting state before the tray refresh runs.
                slot.SnapHome();
                _handler.TryPlace(index, row, col);
            }
            else
            {
                float alpha = _handler.CanPlaceAnywhere(index) ? 1f : UnplaceableAlpha;
                slot.ReturnHome(returnDuration, alpha);
                DropRejected?.Invoke();
            }
        }

        private void Update()
        {
            if (_active == null) return;

            RectTransform piece = _active.Piece.Rect;
            float targetScale = BoardScaleFor(dragLayer);

            _liftTimer += Time.deltaTime;
            float k = liftDuration <= 0f ? 1f : Mathf.Clamp01(_liftTimer / liftDuration);
            float s = Mathf.Lerp(_startScale, targetScale, 1f - (1f - k) * (1f - k));
            piece.localScale = new Vector3(s, s, 1f);

            float follow = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            // localPosition is relative to the drag layer's pivot — the same space ScreenPointToLocalPointInRectangle returns.
            piece.localPosition = Vector2.Lerp(piece.localPosition, _targetLocal, follow);
        }

        private void UpdateTarget(Vector2 screenPosition, Camera eventCamera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, screenPosition, eventCamera, out Vector2 local);
            ShapeDefinition shape = _active.Piece.Shape;
            float pitchInLayer = board.Pitch * BoardScaleFor(dragLayer);
            float lift = _isMouse && centerOnMouse ? 0f : (fingerOffsetCells + shape.Height * 0.5f) * pitchInLayer;
            _targetLocal = local + new Vector2(0f, lift);
        }

        /// <summary>
        /// Anchor (top-left of the piece's bounding box) for the current drag position. Uses the cell under the
        /// piece when it fits; otherwise the nearest position where it fits within <see cref="snapRadiusCells"/>.
        /// Genre leaders are similarly forgiving: a drop that is "almost right" lands instead of bouncing back.
        /// </summary>
        private void ComputeAnchorCell(out int row, out int col)
        {
            float scale = BoardScaleFor(dragLayer);
            Vector2 topLeftInLayer = _targetLocal + _active.Piece.TopLeftCellLocal * scale;
            Vector3 world = dragLayer.TransformPoint(topLeftInLayer);
            Vector2 f = board.WorldToCellFloat(world); // continuous position of the top-left cell's center
            row = Mathf.FloorToInt(f.y);
            col = Mathf.FloorToInt(f.x);

            int slot = _active.SlotIndex;
            if (_handler.CanPlace(slot, row, col) || snapRadiusCells <= 0f) return;

            float bestDist = snapRadiusCells * snapRadiusCells;
            int bestRow = row, bestCol = col;
            bool found = false;
            for (int dr = -1; dr <= 1; dr++)
            {
                for (int dc = -1; dc <= 1; dc++)
                {
                    int r = row + dr, c = col + dc;
                    if (!_handler.CanPlace(slot, r, c)) continue;
                    float dy = r + 0.5f - f.y, dx = c + 0.5f - f.x;
                    float d = dx * dx + dy * dy;
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestRow = r;
                        bestCol = c;
                        found = true;
                    }
                }
            }
            if (found)
            {
                row = bestRow;
                col = bestCol;
            }
        }

        private void UpdatePreview()
        {
            ComputeAnchorCell(out int row, out int col);
            if (row == _previewRow && col == _previewCol) return;
            _previewRow = row;
            _previewCol = col;

            int index = _active.SlotIndex;
            if (_handler.CanPlace(index, row, col))
            {
                TrayPiece piece = _handler.GetTrayPiece(index);
                board.ShowPreview(piece.Shape, row, col, _handler.GetPieceColor(piece), _handler.PreviewPlacement(index, row, col));
                _previewValid = true;
            }
            else if (_previewValid)
            {
                board.ClearPreview();
                _previewValid = false;
            }
        }

        /// <summary>Forces the preview to be recomputed (e.g. after Refraction is armed mid-drag).</summary>
        public void RefreshPreview()
        {
            if (_active == null) return;
            _previewRow = _previewCol = int.MinValue;
            UpdatePreview();
        }

        private void OnDisable() => CancelDrag();
    }
}
