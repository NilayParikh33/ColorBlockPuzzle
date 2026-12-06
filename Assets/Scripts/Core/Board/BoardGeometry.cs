namespace PrismBlocks.Core
{
    /// <summary>
    /// Fixed 8x8 board geometry. Cells are addressed (row, col) with row 0 at the TOP
    /// and col 0 at the LEFT. Bit index = row * 8 + col inside a 64-bit occupancy mask.
    /// </summary>
    public static class BoardGeometry
    {
        public const int Size = 8;
        public const int CellCount = Size * Size;

        private static readonly ulong[] RowMasks = new ulong[Size];
        private static readonly ulong[] ColumnMasks = new ulong[Size];

        static BoardGeometry()
        {
            for (int i = 0; i < Size; i++)
            {
                RowMasks[i] = 0xFFUL << (i * Size);
                ColumnMasks[i] = 0x0101010101010101UL << i;
            }
        }

        public static int Index(int row, int col) => row * Size + col;

        public static ulong Bit(int row, int col) => 1UL << Index(row, col);

        public static bool InBounds(int row, int col) =>
            row >= 0 && row < Size && col >= 0 && col < Size;

        public static ulong RowMask(int row) => RowMasks[row];

        public static ulong ColumnMask(int col) => ColumnMasks[col];

        /// <summary>Population count (SWAR). BitOperations is not available in .NET Standard 2.1.</summary>
        public static int PopCount(ulong v)
        {
            v -= (v >> 1) & 0x5555555555555555UL;
            v = (v & 0x3333333333333333UL) + ((v >> 2) & 0x3333333333333333UL);
            v = (v + (v >> 4)) & 0x0F0F0F0F0F0F0F0FUL;
            return (int)((v * 0x0101010101010101UL) >> 56);
        }

        public static int PopCount(int v) => PopCount((ulong)(uint)v);
    }
}
