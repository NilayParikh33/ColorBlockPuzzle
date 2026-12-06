using System.Collections.Generic;
using PrismBlocks.Configuration;
using PrismBlocks.Core;
using PrismBlocks.Feedback;
using UnityEngine;
using UnityEngine.UI;

namespace PrismBlocks.Gameplay
{
    /// <summary>
    /// Renders the 8x8 board and converts world positions to cells. Builds its 64 cells at runtime
    /// so there is no cell prefab to keep in sync. Read-only view: never mutates game state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BoardView : MonoBehaviour
    {
        [Tooltip("Rect the cells are laid out in. Its size defines the board size.")]
        [SerializeField] private RectTransform cellRoot;
        [Tooltip("Inner margin between the board edge and the outer cells (canvas units).")]
        [SerializeField] private float padding = 18f;
        [Tooltip("Gap between neighbouring cells (canvas units).")]
        [SerializeField] private float cellGap = 6f;
        [Tooltip("Seconds between clear-wave steps (Manhattan distance from the placed piece).")]
        [SerializeField] private float clearWaveStep = 0.028f;

        private const float MirrorDelay = 0.08f;

        private readonly CellView[] _cells = new CellView[BoardGeometry.CellCount];
        private readonly byte[] _displayed = new byte[BoardGeometry.CellCount];
        private readonly List<int> _previewCells = new List<int>(BoardGeometry.CellCount);
        private BoardTheme _theme;
        private UIParticleBurst _particles;
        private float _pitch;
        private float _innerSize;
        private bool _built;

        public RectTransform CellRoot => cellRoot;
        public float Pitch => _pitch;
        public float CellSize => _pitch - cellGap;

        public void Build(BoardTheme theme)
        {
            if (_built) return;
            _theme = theme;
            if (cellRoot == null) cellRoot = (RectTransform)transform;

            _innerSize = cellRoot.rect.width - padding * 2f;
            _pitch = _innerSize / BoardGeometry.Size;
            float size = CellSize;

            for (int r = 0; r < BoardGeometry.Size; r++)
            {
                for (int c = 0; c < BoardGeometry.Size; c++)
                {
                    var cellGo = new GameObject($"Cell {r},{c}", typeof(RectTransform), typeof(Image), typeof(CellView));
                    var cellRect = (RectTransform)cellGo.transform;
                    cellRect.SetParent(cellRoot, false);
                    cellRect.anchorMin = cellRect.anchorMax = new Vector2(0.5f, 0.5f);
                    cellRect.sizeDelta = new Vector2(size, size);
                    cellRect.anchoredPosition = CellCenterLocal(r, c);

                    var blockGo = new GameObject("Block", typeof(RectTransform), typeof(Image));
                    var blockRect = (RectTransform)blockGo.transform;
                    blockRect.SetParent(cellRect, false);
                    blockRect.anchorMin = Vector2.zero;
                    blockRect.anchorMax = Vector2.one;
                    blockRect.offsetMin = blockRect.offsetMax = Vector2.zero;

                    var cell = cellGo.GetComponent<CellView>();
                    cell.Init(cellGo.GetComponent<Image>(), blockGo.GetComponent<Image>(), theme.CellSprite, theme.BlockSprite, theme.EmptyCellColor);
                    _cells[BoardGeometry.Index(r, c)] = cell;
                }
            }
            _built = true;
        }

        /// <summary>
        /// Re-fits the 64 cells to the board's current size. The layout controller can resize the board after
        /// it was built (safe area, window resize, rotation); without this the drawn cells and the touch mapping
        /// drift apart from the board graphic.
        /// </summary>
        public bool RefreshLayout()
        {
            if (!_built) return false;
            float inner = cellRoot.rect.width - padding * 2f;
            if (inner <= 0f || Mathf.Abs(inner - _innerSize) < 0.5f) return false;
            _innerSize = inner;
            _pitch = _innerSize / BoardGeometry.Size;
            float size = CellSize;
            for (int r = 0; r < BoardGeometry.Size; r++)
            {
                for (int c = 0; c < BoardGeometry.Size; c++)
                {
                    var rt = (RectTransform)_cells[BoardGeometry.Index(r, c)].transform;
                    rt.sizeDelta = new Vector2(size, size);
                    rt.anchoredPosition = CellCenterLocal(r, c);
                }
            }
            return true;
        }

        /// <summary>
        /// Continuous board coordinates of a world point, in cells (col 0.5 = center of column 0).
        /// </summary>
        public Vector2 WorldToCellFloat(Vector3 worldPoint)
        {
            Vector3 local = cellRoot.InverseTransformPoint(worldPoint);
            float half = _innerSize * 0.5f;
            return new Vector2((local.x + half) / _pitch, (half - local.y) / _pitch); // x = col, y = row
        }

        /// <summary>Optional particle layer for line-clear bursts.</summary>
        public void SetParticles(UIParticleBurst particles) => _particles = particles;

        /// <summary>Center of a cell in <see cref="CellRoot"/> local space (row 0 = top).</summary>
        public Vector2 CellCenterLocal(int row, int col)
        {
            float half = _innerSize * 0.5f;
            return new Vector2(-half + _pitch * (col + 0.5f), half - _pitch * (row + 0.5f));
        }

        /// <summary>Cell under a world point. Values may be outside 0..7 (caller validates via the session).</summary>
        public void WorldToCellUnclamped(Vector3 worldPoint, out int row, out int col)
        {
            Vector3 local = cellRoot.InverseTransformPoint(worldPoint);
            float half = _innerSize * 0.5f;
            col = Mathf.FloorToInt((local.x + half) / _pitch);
            row = Mathf.FloorToInt((half - local.y) / _pitch);
        }

        /// <summary>Hard sync with the model (new game, resume). Cancels running animations.</summary>
        public void Render(BoardState board)
        {
            _previewCells.Clear();
            for (int r = 0; r < BoardGeometry.Size; r++)
            {
                for (int c = 0; c < BoardGeometry.Size; c++)
                {
                    int i = BoardGeometry.Index(r, c);
                    _displayed[i] = board.GetColor(r, c);
                    ApplyDisplayed(i);
                }
            }
        }

        /// <summary>
        /// Ghost of the dragged piece (and its mirror when Refraction is armed), plus a recolor of every line it
        /// would complete: piece color for normal lines, a rainbow for Spectrum lines.
        /// </summary>
        public void ShowPreview(ShapeDefinition shape, int row, int col, Color color, PlacementPreview preview)
        {
            ClearPreview();
            LineSet lines = preview.Lines;

            if (!lines.IsEmpty)
            {
                for (int i = 0; i < BoardGeometry.CellCount; i++)
                {
                    if ((lines.CellMask & (1UL << i)) == 0UL) continue;
                    bool spectrum = (preview.Spectrum.CellMask & (1UL << i)) != 0UL;
                    _cells[i].ShowBlock(spectrum ? _theme.GetRainbowColor(i / BoardGeometry.Size, i % BoardGeometry.Size) : color);
                    _previewCells.Add(i);
                }
            }

            ulong pieceMask = shape.MaskAt(row, col) | preview.MirrorMask;
            for (int i = 0; i < BoardGeometry.CellCount; i++)
            {
                ulong bit = 1UL << i;
                if ((pieceMask & bit) == 0UL || (lines.CellMask & bit) != 0UL) continue;
                _cells[i].ShowGhost(color, _theme.GhostAlpha);
                _previewCells.Add(i);
            }
        }

        public void ClearPreview()
        {
            for (int k = 0; k < _previewCells.Count; k++) ApplyDisplayed(_previewCells[k]);
            _previewCells.Clear();
        }

        /// <summary>Animates a completed move: settle the placed cells, then a clear wave outward from the piece.</summary>
        public void AnimateMove(MoveResult move, BoardState boardAfter)
        {
            ClearPreview();
            Color pieceColor = _theme.GetBlockColor(move.ColorIndex);
            float centerRow = move.Row + (move.Shape.Height - 1) * 0.5f;
            float centerCol = move.Col + (move.Shape.Width - 1) * 0.5f;

            for (int r = 0; r < BoardGeometry.Size; r++)
            {
                for (int c = 0; c < BoardGeometry.Size; c++)
                {
                    int i = BoardGeometry.Index(r, c);
                    ulong bit = 1UL << i;
                    bool placed = (move.PlacedMask & bit) != 0UL;
                    bool mirrored = (move.MirrorMask & bit) != 0UL;
                    bool cleared = (move.Cleared.CellMask & bit) != 0UL;

                    if (cleared)
                    {
                        bool spectrum = (move.Spectrum.CellMask & bit) != 0UL;
                        Color from = spectrum ? _theme.GetRainbowColor(r, c)
                            : placed || mirrored ? pieceColor
                            : _theme.GetBlockColor(_displayed[i]);
                        float distance = Mathf.Abs(r - centerRow) + Mathf.Abs(c - centerCol);
                        float delay = distance * clearWaveStep + (mirrored ? MirrorDelay : 0f);
                        _cells[i].PlayClear(from, delay);
                        if (_particles != null)
                        {
                            Vector3 world = cellRoot.TransformPoint(CellCenterLocal(r, c));
                            _particles.Burst(world, from, spectrum ? 4 : 2, delay + 0.06f);
                        }
                    }
                    else if (placed)
                    {
                        _cells[i].PlayPlace(pieceColor);
                    }
                    else if (mirrored)
                    {
                        _cells[i].PlayPlace(pieceColor, MirrorDelay, true);
                    }

                    _displayed[i] = boardAfter.GetColor(r, c);
                }
            }
        }

        private void ApplyDisplayed(int index)
        {
            byte color = _displayed[index];
            if (color == BoardState.EmptyColor) _cells[index].ShowEmpty();
            else _cells[index].ShowBlock(_theme.GetBlockColor(color));
        }
    }
}
