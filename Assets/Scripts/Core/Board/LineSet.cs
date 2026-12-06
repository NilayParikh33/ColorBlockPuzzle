namespace PrismBlocks.Core
{
    /// <summary>
    /// Immutable set of completed rows/columns. Rows and columns are stored as 8-bit flags,
    /// plus the union mask of every cell they cover (cells on an intersection are counted once).
    /// </summary>
    public readonly struct LineSet
    {
        public static readonly LineSet None = new LineSet(0, 0, 0UL);

        public readonly int RowBits;
        public readonly int ColumnBits;
        public readonly ulong CellMask;

        public LineSet(int rowBits, int columnBits, ulong cellMask)
        {
            RowBits = rowBits;
            ColumnBits = columnBits;
            CellMask = cellMask;
        }

        public int RowCount => BoardGeometry.PopCount(RowBits);
        public int ColumnCount => BoardGeometry.PopCount(ColumnBits);
        public int Count => RowCount + ColumnCount;
        public bool IsEmpty => RowBits == 0 && ColumnBits == 0;
        public int CellCount => BoardGeometry.PopCount(CellMask);

        public bool HasRow(int row) => (RowBits & (1 << row)) != 0;
        public bool HasColumn(int col) => (ColumnBits & (1 << col)) != 0;
        public bool ContainsCell(int row, int col) => (CellMask & BoardGeometry.Bit(row, col)) != 0;

        public override string ToString() => $"LineSet(rows=0x{RowBits:X2}, cols=0x{ColumnBits:X2})";
    }
}
