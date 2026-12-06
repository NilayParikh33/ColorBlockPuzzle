using System;
using NUnit.Framework;
using PrismBlocks.Core;
using static PrismBlocks.Tests.TestBoards;

namespace PrismBlocks.Tests
{
    public class BoardTests
    {
        [Test]
        public void Geometry_RowAndColumnMasks_CoverEightCellsEach()
        {
            for (int i = 0; i < BoardGeometry.Size; i++)
            {
                Assert.AreEqual(8, BoardGeometry.PopCount(BoardGeometry.RowMask(i)));
                Assert.AreEqual(8, BoardGeometry.PopCount(BoardGeometry.ColumnMask(i)));
            }
            Assert.AreEqual(ulong.MaxValue, Enumerable8(i => BoardGeometry.RowMask(i)));
            Assert.AreEqual(ulong.MaxValue, Enumerable8(i => BoardGeometry.ColumnMask(i)));
        }

        private static ulong Enumerable8(Func<int, ulong> f)
        {
            ulong m = 0;
            for (int i = 0; i < 8; i++) m |= f(i);
            return m;
        }

        [Test]
        public void Placement_RejectsOutOfBounds_AtEveryEdge()
        {
            var board = new BoardState();
            var line5 = Shape("line5_h");
            Assert.IsTrue(board.CanPlace(line5, 0, 3));
            Assert.IsFalse(board.CanPlace(line5, 0, 4), "would wrap into next row");
            Assert.IsFalse(board.CanPlace(line5, -1, 0));
            Assert.IsFalse(board.CanPlace(line5, 8, 0));
            Assert.IsFalse(board.CanPlace(line5, 0, -1));

            var v5 = Shape("line5_v");
            Assert.IsTrue(board.CanPlace(v5, 3, 7));
            Assert.IsFalse(board.CanPlace(v5, 4, 7));
        }

        [Test]
        public void Placement_RejectsOverlap_ButAllowsInterlocking()
        {
            var board = new BoardState();
            board.Place(Shape("corner3_a"), 0, 0, 1);     // XX / X.
            Assert.IsFalse(board.CanPlace(Shape("mono"), 0, 0));
            Assert.IsFalse(board.CanPlace(Shape("mono"), 1, 0));
            Assert.IsTrue(board.CanPlace(Shape("mono"), 1, 1), "empty notch of the L");
            Assert.IsFalse(board.CanPlace(Shape("corner3_d"), 0, 0), ".X|XX at (0,0) overlaps (0,1) and (1,0)");
            Assert.IsTrue(board.CanPlace(Shape("corner3_d"), 1, 0), ".X|XX at (1,0) interlocks below the L");
        }

        [Test]
        public void Place_InvalidMove_Throws_AndLeavesBoardUntouched()
        {
            var board = new BoardState();
            board.Place(Shape("mono"), 3, 3, 1);
            ulong before = board.Occupied;
            Assert.Throws<InvalidOperationException>(() => board.Place(Shape("square2"), 2, 2, 2));
            Assert.AreEqual(before, board.Occupied);
            Assert.AreEqual(1, board.GetColor(3, 3));
            Assert.AreEqual(0, board.GetColor(2, 2));
        }

        [Test]
        public void SingleRow_Clears()
        {
            var board = Board(
                "........",
                "........",
                "........",
                "........",
                "........",
                "........",
                "........",
                "#####...");
            PlacementOutcome o = board.Place(Shape("line3_h"), 7, 5, 2);
            Assert.AreEqual(1, o.Cleared.Count);
            Assert.IsTrue(o.Cleared.HasRow(7));
            Assert.IsTrue(board.IsEmpty);
            Assert.IsTrue(o.BoardEmptyAfter);
            for (int c = 0; c < 8; c++) Assert.AreEqual(0, board.GetColor(7, c));
        }

        [Test]
        public void SingleColumn_Clears()
        {
            var board = Board(
                "#.......",
                "#.......",
                "#.......",
                "#.......",
                "#......#",
                "........",
                "........",
                "........");
            PlacementOutcome o = board.Place(Shape("line3_v"), 5, 0, 2);
            Assert.AreEqual(1, o.Cleared.Count);
            Assert.IsTrue(o.Cleared.HasColumn(0));
            Assert.AreEqual(1, board.FilledCount, "only the stray cell at (4,7) remains");
            Assert.IsTrue(board.IsOccupied(4, 7));
        }

        [Test]
        public void RowAndColumn_ClearSimultaneously_IntersectionCountedOnce()
        {
            // Row 3 missing (3,3); column 3 missing (3,3). One mono at (3,3) completes both.
            var board = Board(
                "...#....",
                "...#....",
                "...#....",
                "###.####",
                "...#....",
                "...#....",
                "...#....",
                "...#....");
            PlacementOutcome o = board.Place(Shape("mono"), 3, 3, 1);
            Assert.AreEqual(2, o.Cleared.Count);
            Assert.IsTrue(o.Cleared.HasRow(3));
            Assert.IsTrue(o.Cleared.HasColumn(3));
            Assert.AreEqual(15, o.Cleared.CellCount, "8 + 8 - 1 shared cell");
            Assert.IsTrue(board.IsEmpty);
        }

        [Test]
        public void MultipleRows_ClearTogether_AndUnrelatedCellsStay()
        {
            var board = Board(
                "#.......",
                "........",
                "........",
                "........",
                "........",
                "........",
                "######..",
                "######..");
            PlacementOutcome o = board.Place(Shape("square2"), 6, 6, 3);
            Assert.AreEqual(2, o.Cleared.Count);
            Assert.IsTrue(o.Cleared.HasRow(6) && o.Cleared.HasRow(7));
            Assert.AreEqual(1, board.FilledCount);
            Assert.IsTrue(board.IsOccupied(0, 0));
            Assert.IsFalse(o.BoardEmptyAfter);
        }

        [Test]
        public void PredictClears_MatchesPlace_AndDoesNotMutate()
        {
            var board = Board(
                "........",
                "........",
                "........",
                "........",
                "........",
                "........",
                "........",
                "######..");
            ulong before = board.Occupied;
            LineSet predicted = board.PredictClears(Shape("domino_h"), 7, 6);
            Assert.AreEqual(before, board.Occupied);
            Assert.IsTrue(predicted.HasRow(7));
            Assert.IsTrue(board.PredictClears(Shape("domino_h"), 7, 5).IsEmpty, "invalid placement → no prediction");
            PlacementOutcome o = board.Place(Shape("domino_h"), 7, 6, 1);
            Assert.AreEqual(predicted.CellMask, o.Cleared.CellMask);
        }

        [Test]
        public void TryLoad_RejectsCorruptData()
        {
            var board = new BoardState();
            Assert.IsFalse(board.TryLoad(null, 7));
            Assert.IsFalse(board.TryLoad(new int[10], 7));
            var bad = new int[64];
            bad[5] = 99;
            Assert.IsFalse(board.TryLoad(bad, 7), "color out of range");
            var fullRow = new int[64];
            for (int c = 0; c < 8; c++) fullRow[c] = 1;
            Assert.IsFalse(board.TryLoad(fullRow, 7), "a full line can never persist");
            Assert.IsTrue(board.IsEmpty);
        }

        [Test]
        public void CanPlaceAnywhere_DetectsNoSpace()
        {
            var board = Board(
                "#.#.#.#.",
                ".#.#.#.#",
                "#.#.#.#.",
                ".#.#.#.#",
                "#.#.#.#.",
                ".#.#.#.#",
                "#.#.#.#.",
                ".#.#.#.#");
            Assert.IsTrue(board.CanPlaceAnywhere(Shape("mono")));
            Assert.IsFalse(board.CanPlaceAnywhere(Shape("domino_h")));
            Assert.IsFalse(board.CanPlaceAnywhere(Shape("domino_v")));
            Assert.IsFalse(board.CanPlaceAnywhere(Shape("square2")));
        }
    }
}
