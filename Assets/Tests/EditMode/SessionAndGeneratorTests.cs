using System.Collections.Generic;
using NUnit.Framework;
using PrismBlocks.Core;
using static PrismBlocks.Tests.TestBoards;

namespace PrismBlocks.Tests
{
    public class SessionAndGeneratorTests
    {
        private static readonly ShapeLibrary Library = ShapeLibrary.CreateDefault();

        private static int[] EmptyCells() => new int[64];

        [Test]
        public void NewGame_DealsThreePieces_WithDistinctColors()
        {
            var s = GameSession.NewGame(GameRules.CreateDefault(), Library, 1);
            Assert.IsFalse(s.IsGameOver);
            Assert.AreEqual(0, s.Score);
            var colors = new HashSet<int>();
            for (int i = 0; i < 3; i++)
            {
                Assert.IsNotNull(s.Tray[i]);
                Assert.IsTrue(colors.Add(s.Tray[i].ColorIndex));
                Assert.That(s.Tray[i].ColorIndex, Is.InRange(1, 7));
            }
        }

        [Test]
        public void SameSeed_ProducesSameGame()
        {
            var a = GameSession.NewGame(GameRules.CreateDefault(), Library, 99);
            var b = GameSession.NewGame(GameRules.CreateDefault(), Library, 99);
            for (int i = 0; i < 3; i++) Assert.AreEqual(a.Tray[i].Shape.Id, b.Tray[i].Shape.Id);
        }

        [Test]
        public void TryPlace_InvalidMove_ReturnsNull_AndChangesNothing()
        {
            var s = GameSession.FromSnapshot(Snapshot(EmptyCells(), "line5_h", "mono", "mono"), GameRules.CreateDefault(), Library);
            Assert.IsNull(s.TryPlace(0, 0, 4), "out of bounds");
            Assert.IsNull(s.TryPlace(5, 0, 0), "bad slot");
            Assert.IsNull(s.TryPlace(-1, 0, 0), "bad slot");
            Assert.AreEqual(0, s.Score);
            Assert.AreEqual(0, s.MovesMade);
            Assert.IsNotNull(s.Tray[0]);
        }

        [Test]
        public void TryPlace_ScoresPlacement_AndEmptiesSlot()
        {
            var s = GameSession.FromSnapshot(Snapshot(EmptyCells(), "square2", "mono", "mono"), GameRules.CreateDefault(), Library);
            MoveResult r = s.TryPlace(0, 0, 0);
            Assert.IsNotNull(r);
            Assert.AreEqual(4, r.PointsGained);
            Assert.AreEqual(4, s.Score);
            Assert.IsNull(s.Tray[0]);
            Assert.IsNull(s.TryPlace(0, 4, 4), "slot already used");
            Assert.IsFalse(r.TrayRefilled);
        }

        [Test]
        public void Tray_RefillsOnlyAfterAllThreePlaced()
        {
            var s = GameSession.FromSnapshot(Snapshot(EmptyCells(), "mono", "mono", "mono"), GameRules.CreateDefault(), Library);
            Assert.IsFalse(s.TryPlace(0, 0, 0).TrayRefilled);
            Assert.IsFalse(s.TryPlace(1, 0, 2).TrayRefilled);
            MoveResult last = s.TryPlace(2, 0, 4);
            Assert.IsTrue(last.TrayRefilled);
            for (int i = 0; i < 3; i++) Assert.IsNotNull(s.Tray[i]);
        }

        [Test]
        public void ComboChain_MultipliesClearPoints_AcrossMoves()
        {
            var cells = Cells(
                "........",
                "........",
                "........",
                "........",
                "........",
                "........",
                "#######.",
                "#######.");
            var s = GameSession.FromSnapshot(Snapshot(cells, "mono", "mono", "line5_h"), GameRules.CreateDefault(), Library);

            MoveResult first = s.TryPlace(0, 6, 7);
            Assert.AreEqual(1, first.LinesCleared);
            Assert.AreEqual(1, first.ComboStreak);
            Assert.AreEqual(1 + 80, first.PointsGained);

            MoveResult second = s.TryPlace(1, 7, 7);
            Assert.AreEqual(1, second.LinesCleared);
            Assert.AreEqual(2, second.ComboStreak);
            Assert.IsTrue(second.PerfectClear);
            Assert.AreEqual(1 + 160 + 2000, second.PointsGained, "2x combo + perfect clear");
            Assert.AreEqual(81 + 2161, s.Score);
            Assert.AreEqual(2, s.TotalLinesCleared);
        }

        [Test]
        public void GameOver_WhenRemainingPiecesCannotFit()
        {
            // Checkerboard-ish board: only single cells fit. Tray: mono + two 2x2.
            var cells = Cells(
                "#.#.#.#.",
                ".#.#.#.#",
                "#.#.#.#.",
                ".#.#.#.#",
                "#.#.#.#.",
                ".#.#.#.#",
                "#.#.#.#.",
                ".#.#.#..");
            var s = GameSession.FromSnapshot(Snapshot(cells, "mono", "square2", "square2"), GameRules.CreateDefault(), Library);
            Assert.IsFalse(s.IsGameOver, "the mono still fits");

            bool gameOverRaised = false;
            s.GameOver += _ => gameOverRaised = true;

            MoveResult r = s.TryPlace(0, 0, 1);
            Assert.IsNotNull(r);
            Assert.IsTrue(r.CausedGameOver);
            Assert.IsTrue(s.IsGameOver);
            Assert.IsTrue(gameOverRaised);
            Assert.IsNull(s.TryPlace(1, 7, 6), "no moves after game over");
        }

        [Test]
        public void GameOver_NotTriggered_WhenAPieceStillFits()
        {
            var cells = Cells(
                "#.#.#.#.",
                ".#.#.#.#",
                "#.#.#.#.",
                ".#.#.#.#",
                "#.#.#.#.",
                ".#.#.#.#",
                "#.#.#.#.",
                ".#.#.#..");
            var s = GameSession.FromSnapshot(Snapshot(cells, "mono", "mono", "square2"), GameRules.CreateDefault(), Library);
            MoveResult r = s.TryPlace(0, 0, 1);
            Assert.IsFalse(r.CausedGameOver);
            Assert.IsFalse(s.IsGameOver);
        }

        [Test]
        public void Snapshot_RoundTrip_PreservesState_AndFutureDeals()
        {
            var a = GameSession.NewGame(GameRules.CreateDefault(), Library, 2024);
            PlayGreedy(a, 10);
            GameSnapshot snap = a.CreateSnapshot();
            var b = GameSession.FromSnapshot(snap, GameRules.CreateDefault(), Library);

            Assert.IsNotNull(b);
            Assert.AreEqual(a.Score, b.Score);
            Assert.AreEqual(a.Board.Occupied, b.Board.Occupied);
            Assert.AreEqual(a.ComboStreak, b.ComboStreak);
            Assert.AreEqual(a.MovesMade, b.MovesMade);
            for (int i = 0; i < 3; i++) Assert.AreEqual(a.Tray[i]?.Shape.Id, b.Tray[i]?.Shape.Id);

            // Both sessions must continue identically (RNG state persisted).
            PlayGreedy(a, 30);
            PlayGreedy(b, 30);
            Assert.AreEqual(a.Score, b.Score);
            Assert.AreEqual(a.Board.Occupied, b.Board.Occupied);
        }

        [Test]
        public void Snapshot_Corrupt_ReturnsNull()
        {
            var rules = GameRules.CreateDefault();
            Assert.IsNull(GameSession.FromSnapshot(null, rules, Library));
            Assert.IsNull(GameSession.FromSnapshot(Snapshot(EmptyCells(), "nope", "mono", "mono"), rules, Library));
            Assert.IsNull(GameSession.FromSnapshot(Snapshot(EmptyCells(), "", "", ""), rules, Library));
            var badRng = Snapshot(EmptyCells(), "mono", "mono", "mono");
            badRng.RngState = "zz";
            Assert.IsNull(GameSession.FromSnapshot(badRng, rules, Library));
            var badVersion = Snapshot(EmptyCells(), "mono", "mono", "mono");
            badVersion.Version = 999;
            Assert.IsNull(GameSession.FromSnapshot(badVersion, rules, Library));
        }

        [Test]
        public void Generator_EarlyGame_AlwaysDealsFullyPlaceableTrays()
        {
            var rules = GameRules.CreateDefault();
            rules.Validate();
            var shapes = new ShapeDefinition[3];
            for (int seed = 0; seed < 200; seed++)
            {
                var rng = new PrismRandom((ulong)seed);
                var gen = new PieceGenerator(Library, rules.Generator, rng);
                var board = RandomBoard(rng, 30);
                TrayPiece[] tray = gen.DealTray(board, 0);
                for (int i = 0; i < 3; i++) shapes[i] = tray[i].Shape;
                Assert.IsTrue(TraySolver.AnyFits(board.Occupied, shapes), $"seed {seed}");
            }
        }

        [Test]
        public void Generator_FallbackGuaranteesAFit_OnHostileBoard()
        {
            var rules = GameRules.CreateDefault();
            rules.Generator.MaxDealAttempts = 1;
            rules.Generator.Stages = new List<DifficultyStage> { new DifficultyStage(0, 0, 0, 100) };
            rules.Validate();
            var board = Board(
                "#.#.#.#.",
                ".#.#.#.#",
                "#.#.#.#.",
                ".#.#.#.#",
                "#.#.#.#.",
                ".#.#.#.#",
                "#.#.#.#.",
                ".#.#.#.#");
            var shapes = new ShapeDefinition[3];
            for (int seed = 0; seed < 50; seed++)
            {
                var gen = new PieceGenerator(Library, rules.Generator, new PrismRandom((ulong)seed));
                TrayPiece[] tray = gen.DealTray(board, 50000);
                for (int i = 0; i < 3; i++) shapes[i] = tray[i].Shape;
                Assert.IsTrue(TraySolver.AnyFits(board.Occupied, shapes), $"seed {seed}");
            }
        }

        [Test]
        public void Difficulty_StageSelection_FollowsScore()
        {
            var g = GeneratorRules.CreateDefault();
            g.Validate();
            Assert.AreEqual(0, g.StageForScore(0).MinScore);
            Assert.AreEqual(0, g.StageForScore(9999).MinScore);
            Assert.AreEqual(10000, g.StageForScore(10000).MinScore);
            Assert.AreEqual(120000, g.StageForScore(1000000).MinScore);
        }

        [Test]
        public void TraySolver_RespectsOrderAndClears()
        {
            // The 3x3 only fits after line5 completes (and clears) row 7.
            var board = Board(
                "#.#.#.#.",
                ".#.#.#.#",
                "#.#.#.#.",
                ".#.#.#.#",
                "#.#.#.#.",
                "...#####",
                "...#####",
                "###.....");
            var shapes = new[] { Shape("square3"), Shape("line5_h"), null };
            Assert.IsFalse(BoardMath.CanPlaceAnywhere(board.Occupied, shapes[0]));
            Assert.IsTrue(TraySolver.CanPlaceAll(board.Occupied, shapes, 100000), "line5 first, then square3");

            var impossible = new[] { Shape("square3"), Shape("mono"), null };
            Assert.IsFalse(TraySolver.CanPlaceAll(board.Occupied, impossible, 100000));
        }

        [Test]
        public void Simulation_ThousandsOfMoves_KeepInvariants()
        {
            var rules = GameRules.CreateDefault();
            long totalMoves = 0;
            for (int seed = 1; seed <= 150; seed++)
            {
                var s = GameSession.NewGame(rules, Library, (ulong)seed);
                int lastScore = 0;
                int guard = 0;
                while (!s.IsGameOver && guard++ < 2000)
                {
                    MoveResult r = PlayOneRandomLegalMove(s, new PrismRandom((ulong)(seed * 7919 + guard)));
                    Assert.IsNotNull(r, "a legal move must exist while not game over");
                    Assert.GreaterOrEqual(s.Score, lastScore);
                    Assert.AreEqual(s.Score, r.ScoreAfter);
                    Assert.IsTrue(BoardMath.FindCompletedLines(s.Board.Occupied).IsEmpty, "no full line may persist");
                    lastScore = s.Score;
                    totalMoves++;
                }
                Assert.IsTrue(s.IsGameOver || guard >= 2000);
                if (s.IsGameOver)
                {
                    for (int i = 0; i < 3; i++) Assert.IsFalse(s.CanPlaceAnywhere(i), "game over must be real");
                }
            }
            Assert.Greater(totalMoves, 1000);
        }

        // ---- helpers ----

        private static BoardState RandomBoard(PrismRandom rng, int fillPercent)
        {
            var cells = new int[64];
            for (int i = 0; i < 64; i++) cells[i] = rng.Next(100) < fillPercent ? 1 : 0;
            // Break any accidental full lines.
            for (int r = 0; r < 8; r++) cells[r * 8 + rng.Next(8)] = 0;
            for (int c = 0; c < 8; c++) cells[rng.Next(8) * 8 + c] = 0;
            var board = new BoardState();
            Assert.IsTrue(board.TryLoad(cells, 7));
            return board;
        }

        private static MoveResult PlayOneRandomLegalMove(GameSession s, PrismRandom rng)
        {
            var moves = new List<(int slot, int r, int c)>();
            for (int slot = 0; slot < 3; slot++)
                for (int r = 0; r < 8; r++)
                    for (int c = 0; c < 8; c++)
                        if (s.CanPlace(slot, r, c)) moves.Add((slot, r, c));
            if (moves.Count == 0) return null;
            var m = moves[rng.Next(moves.Count)];
            return s.TryPlace(m.slot, m.r, m.c);
        }

        private static void PlayGreedy(GameSession s, int moves)
        {
            for (int n = 0; n < moves && !s.IsGameOver; n++)
            {
                bool placed = false;
                for (int slot = 0; slot < 3 && !placed; slot++)
                    for (int r = 0; r < 8 && !placed; r++)
                        for (int c = 0; c < 8 && !placed; c++)
                            if (s.CanPlace(slot, r, c)) placed = s.TryPlace(slot, r, c) != null;
            }
        }
    }
}
