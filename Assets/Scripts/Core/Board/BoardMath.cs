namespace PrismBlocks.Core
{
    /// <summary>
    /// Allocation-free bitmask operations on a raw occupancy mask.
    /// Shared by <see cref="BoardState"/> and the tray solver so both use identical rules.
    /// </summary>
    public static class BoardMath
    {
        /// <summary>Returns every row/column that is completely filled in <paramref name="occupied"/>.</summary>
        public static LineSet FindCompletedLines(ulong occupied)
        {
            int rows = 0, cols = 0;
            ulong mask = 0UL;
            for (int i = 0; i < BoardGeometry.Size; i++)
            {
                ulong rowMask = BoardGeometry.RowMask(i);
                if ((occupied & rowMask) == rowMask)
                {
                    rows |= 1 << i;
                    mask |= rowMask;
                }

                ulong colMask = BoardGeometry.ColumnMask(i);
                if ((occupied & colMask) == colMask)
                {
                    cols |= 1 << i;
                    mask |= colMask;
                }
            }
            return new LineSet(rows, cols, mask);
        }

        public static bool CanPlace(ulong occupied, ShapeDefinition shape, int row, int col) =>
            shape.FitsInBounds(row, col) && (occupied & shape.MaskAt(row, col)) == 0UL;

        public static bool CanPlaceAnywhere(ulong occupied, ShapeDefinition shape)
        {
            int maxRow = BoardGeometry.Size - shape.Height;
            int maxCol = BoardGeometry.Size - shape.Width;
            for (int r = 0; r <= maxRow; r++)
            {
                for (int c = 0; c <= maxCol; c++)
                {
                    if ((occupied & shape.MaskAt(r, c)) == 0UL) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Cells of the placement mirrored across the board's vertical center line: (r, c) → (r, 7 - c).
        /// Only meaningful when the shape fits at (row, col).
        /// </summary>
        public static ulong MirrorMask(ShapeDefinition shape, int row, int col)
        {
            ulong mask = 0UL;
            for (int i = 0; i < shape.Cells.Count; i++)
            {
                CellOffset o = shape.Cells[i];
                mask |= BoardGeometry.Bit(row + o.Row, BoardGeometry.Size - 1 - (col + o.Col));
            }
            return mask;
        }

        /// <summary>Places the shape (caller must have validated) and resolves clears. Returns the new mask.</summary>
        public static ulong PlaceAndResolve(ulong occupied, ShapeDefinition shape, int row, int col, out LineSet cleared)
        {
            ulong next = occupied | shape.MaskAt(row, col);
            cleared = FindCompletedLines(next);
            return next & ~cleared.CellMask;
        }
    }
}
