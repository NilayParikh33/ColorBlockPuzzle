using System;

namespace PrismBlocks.Core
{
    /// <summary>Result of a successful placement on the board (before scoring).</summary>
    public readonly struct PlacementOutcome
    {
        public readonly ulong PlacedMask;
        /// <summary>Cells of the refracted (mirrored) copy; 0 when the move did not refract.</summary>
        public readonly ulong MirrorMask;
        public readonly LineSet Cleared;
        /// <summary>Subset of <see cref="Cleared"/> that qualified as Spectrum lines.</summary>
        public readonly LineSet Spectrum;
        public readonly bool BoardEmptyAfter;

        public PlacementOutcome(ulong placedMask, ulong mirrorMask, LineSet cleared, LineSet spectrum, bool boardEmptyAfter)
        {
            PlacedMask = placedMask;
            MirrorMask = mirrorMask;
            Cleared = cleared;
            Spectrum = spectrum;
            BoardEmptyAfter = boardEmptyAfter;
        }

        public bool Refracted => MirrorMask != 0UL;
    }

    /// <summary>What a placement WOULD do, for drag previews. Never mutates the board.</summary>
    public readonly struct PlacementPreview
    {
        public static readonly PlacementPreview Invalid = new PlacementPreview(false, LineSet.None, 0UL, LineSet.None);

        public readonly bool IsValid;
        public readonly LineSet Lines;
        public readonly ulong MirrorMask;
        public readonly LineSet Spectrum;

        public PlacementPreview(bool isValid, LineSet lines, ulong mirrorMask, LineSet spectrum)
        {
            IsValid = isValid;
            Lines = lines;
            MirrorMask = mirrorMask;
            Spectrum = spectrum;
        }
    }

    /// <summary>
    /// Authoritative 8x8 board model. Occupancy is a 64-bit mask; colors are stored per cell
    /// (0 = empty, 1..N = palette index). No Unity dependencies.
    /// </summary>
    public sealed class BoardState
    {
        public const byte EmptyColor = 0;

        private readonly byte[] _colors = new byte[BoardGeometry.CellCount];
        private ulong _occupied;

        public ulong Occupied => _occupied;
        public int FilledCount => BoardGeometry.PopCount(_occupied);
        public bool IsEmpty => _occupied == 0UL;

        public bool IsOccupied(int row, int col) => (_occupied & BoardGeometry.Bit(row, col)) != 0UL;

        public byte GetColor(int row, int col) => _colors[BoardGeometry.Index(row, col)];

        public bool CanPlace(ShapeDefinition shape, int row, int col) =>
            BoardMath.CanPlace(_occupied, shape, row, col);

        public bool CanPlaceAnywhere(ShapeDefinition shape) =>
            BoardMath.CanPlaceAnywhere(_occupied, shape);

        /// <summary>True if the shape fits AND its mirrored copy fits without touching the board or the original.</summary>
        public bool CanRefract(ShapeDefinition shape, int row, int col)
        {
            if (!CanPlace(shape, row, col)) return false;
            ulong placed = shape.MaskAt(row, col);
            ulong mirror = BoardMath.MirrorMask(shape, row, col);
            return (mirror & (_occupied | placed)) == 0UL;
        }

        /// <summary>Lines that WOULD clear if the shape were placed here. Empty when placement is invalid.</summary>
        public LineSet PredictClears(ShapeDefinition shape, int row, int col)
        {
            if (!CanPlace(shape, row, col)) return LineSet.None;
            return BoardMath.FindCompletedLines(_occupied | shape.MaskAt(row, col));
        }

        /// <summary>Full preview: clears, mirror cells (if refracting and the mirror fits) and Spectrum lines.</summary>
        public PlacementPreview Predict(ShapeDefinition shape, int row, int col, byte color, bool refract, int spectrumMinColors)
        {
            if (!CanPlace(shape, row, col)) return PlacementPreview.Invalid;
            ulong placed = shape.MaskAt(row, col);
            ulong mirror = refract && CanRefract(shape, row, col) ? BoardMath.MirrorMask(shape, row, col) : 0UL;
            LineSet lines = BoardMath.FindCompletedLines(_occupied | placed | mirror);
            LineSet spectrum = FindSpectrum(lines, placed | mirror, color, spectrumMinColors);
            return new PlacementPreview(true, lines, mirror, spectrum);
        }

        /// <summary>Places a shape and clears every completed row and column simultaneously.</summary>
        public PlacementOutcome Place(ShapeDefinition shape, int row, int col, byte color) =>
            Place(shape, row, col, color, false, 0);

        /// <summary>
        /// Places a shape (plus its mirrored copy when <paramref name="refract"/> is true) and clears every
        /// completed row and column simultaneously. Spectrum lines are detected before the clear.
        /// </summary>
        public PlacementOutcome Place(ShapeDefinition shape, int row, int col, byte color, bool refract, int spectrumMinColors)
        {
            if (shape == null) throw new ArgumentNullException(nameof(shape));
            if (color == EmptyColor) throw new ArgumentOutOfRangeException(nameof(color), "Color 0 is reserved for empty cells.");
            if (!CanPlace(shape, row, col))
                throw new InvalidOperationException($"Cannot place '{shape.Id}' at ({row},{col}).");
            if (refract && !CanRefract(shape, row, col))
                throw new InvalidOperationException($"Cannot refract '{shape.Id}' at ({row},{col}).");

            ulong placedMask = shape.MaskAt(row, col);
            ulong mirrorMask = refract ? BoardMath.MirrorMask(shape, row, col) : 0UL;
            ulong newCells = placedMask | mirrorMask;

            LineSet cleared = BoardMath.FindCompletedLines(_occupied | newCells);
            LineSet spectrum = FindSpectrum(cleared, newCells, color, spectrumMinColors);

            for (int i = 0; i < BoardGeometry.CellCount; i++)
            {
                if ((newCells & (1UL << i)) != 0UL) _colors[i] = color;
            }

            _occupied = (_occupied | newCells) & ~cleared.CellMask;

            if (!cleared.IsEmpty)
            {
                for (int i = 0; i < BoardGeometry.CellCount; i++)
                {
                    if ((cleared.CellMask & (1UL << i)) != 0UL) _colors[i] = EmptyColor;
                }
            }

            return new PlacementOutcome(placedMask, mirrorMask, cleared, spectrum, _occupied == 0UL);
        }

        /// <summary>
        /// Completed lines that contain at least <paramref name="minColors"/> distinct colors, treating
        /// <paramref name="newCells"/> as painted with <paramref name="newColor"/>. Returns None when disabled (minColors ≤ 0).
        /// </summary>
        private LineSet FindSpectrum(LineSet lines, ulong newCells, byte newColor, int minColors)
        {
            if (minColors <= 0 || lines.IsEmpty) return LineSet.None;

            int rows = 0, cols = 0;
            ulong mask = 0UL;
            for (int i = 0; i < BoardGeometry.Size; i++)
            {
                if (lines.HasRow(i) && DistinctColors(newCells, newColor, i, true) >= minColors)
                {
                    rows |= 1 << i;
                    mask |= BoardGeometry.RowMask(i);
                }
                if (lines.HasColumn(i) && DistinctColors(newCells, newColor, i, false) >= minColors)
                {
                    cols |= 1 << i;
                    mask |= BoardGeometry.ColumnMask(i);
                }
            }
            return new LineSet(rows, cols, mask);
        }

        private int DistinctColors(ulong newCells, byte newColor, int line, bool isRow)
        {
            int bits = 0;
            for (int k = 0; k < BoardGeometry.Size; k++)
            {
                int index = isRow ? BoardGeometry.Index(line, k) : BoardGeometry.Index(k, line);
                int color = (newCells & (1UL << index)) != 0UL ? newColor : _colors[index];
                if (color != EmptyColor) bits |= 1 << color;
            }
            return BoardGeometry.PopCount(bits);
        }

        public void Reset()
        {
            _occupied = 0UL;
            Array.Clear(_colors, 0, _colors.Length);
        }

        /// <summary>Copies cell colors into <paramref name="destination"/> (length 64).</summary>
        public void CopyColors(int[] destination)
        {
            if (destination == null || destination.Length != BoardGeometry.CellCount)
                throw new ArgumentException("Destination must have 64 entries.", nameof(destination));
            for (int i = 0; i < BoardGeometry.CellCount; i++) destination[i] = _colors[i];
        }

        /// <summary>
        /// Loads a board from 64 color values. Returns false (and leaves the board empty) if the data is
        /// invalid: wrong length, out-of-range colors, or completed lines that should already have cleared.
        /// </summary>
        public bool TryLoad(int[] colors, int maxColorIndex)
        {
            Reset();
            if (colors == null || colors.Length != BoardGeometry.CellCount) return false;

            ulong occupied = 0UL;
            for (int i = 0; i < BoardGeometry.CellCount; i++)
            {
                int c = colors[i];
                if (c < 0 || c > maxColorIndex) return false;
                if (c != EmptyColor) occupied |= 1UL << i;
            }

            if (!BoardMath.FindCompletedLines(occupied).IsEmpty) return false;

            for (int i = 0; i < BoardGeometry.CellCount; i++) _colors[i] = (byte)colors[i];
            _occupied = occupied;
            return true;
        }
    }
}
