using PrismBlocks.Core;

namespace PrismBlocks.Tests
{
    /// <summary>Helpers to build boards from 8-line ASCII art ('#' filled, '.' empty).</summary>
    internal static class TestBoards
    {
        public static int[] Cells(params string[] rows)
        {
            var cells = new int[BoardGeometry.CellCount];
            for (int r = 0; r < BoardGeometry.Size; r++)
            {
                for (int c = 0; c < BoardGeometry.Size; c++)
                {
                    cells[BoardGeometry.Index(r, c)] = rows[r][c] == '#' ? 1 : 0;
                }
            }
            return cells;
        }

        public static BoardState Board(params string[] rows)
        {
            var board = new BoardState();
            if (!board.TryLoad(Cells(rows), 7)) throw new System.InvalidOperationException("Invalid test board.");
            return board;
        }

        public static ShapeDefinition Shape(string id) =>
            ShapeLibrary.CreateDefault().TryGet(id, out ShapeDefinition s) ? s : throw new System.ArgumentException(id);

        public static GameSnapshot Snapshot(int[] cells, string a, string b, string c, int score = 0)
        {
            return new GameSnapshot
            {
                Cells = cells,
                TrayShapeIds = new[] { a, b, c },
                TrayColors = new[] { a == "" ? 0 : 1, b == "" ? 0 : 2, c == "" ? 0 : 3 },
                Score = score,
                RngState = new PrismRandom(42).SerializeState(),
            };
        }
    }
}
