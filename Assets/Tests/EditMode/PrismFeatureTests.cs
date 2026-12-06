using NUnit.Framework;
using PrismBlocks.Core;

namespace PrismBlocks.Tests
{
    public class PrismFeatureTests
    {
        private static readonly ShapeLibrary Library = ShapeLibrary.CreateDefault();

        /// <summary>Rows of '.' (empty) or '1'..'7' (palette color).</summary>
        private static int[] Colored(params string[] rows)
        {
            var cells = new int[64];
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                    cells[r * 8 + c] = rows[r][c] == '.' ? 0 : rows[r][c] - '0';
            return cells;
        }

        private static GameSession Session(GameRules rules, int[] cells, string a, string b, string c, int charge = 0, bool armed = false)
        {
            GameSnapshot snap = TestBoards.Snapshot(cells, a, b, c);
            snap.PrismCharge = charge;
            snap.RefractionArmed = armed;
            GameSession s = GameSession.FromSnapshot(snap, rules, Library);
            Assert.IsNotNull(s, "snapshot should load");
            return s;
        }

        private static readonly string[] EmptyRows = { "........", "........", "........", "........", "........", "........", "........", "........" };

        // ---------------- Refraction ----------------

        [Test]
        public void MirrorMask_ReflectsAcrossVerticalCenter()
        {
            ShapeDefinition mono = TestBoards.Shape("mono");
            Assert.AreEqual(BoardGeometry.Bit(0, 7), BoardMath.MirrorMask(mono, 0, 0));
            ShapeDefinition l = TestBoards.Shape("corner3_a"); // XX / X.
            ulong m = BoardMath.MirrorMask(l, 2, 1);           // cells (2,1)(2,2)(3,1) → (2,6)(2,5)(3,6)
            Assert.AreEqual(BoardGeometry.Bit(2, 6) | BoardGeometry.Bit(2, 5) | BoardGeometry.Bit(3, 6), m);
        }

        [Test]
        public void Refraction_PlacesBothCopies_AndClearsTogether()
        {
            var cells = Colored(
                ".123456.", "........", "........", "........", "........", "........", "........", "........");
            GameSession s = Session(GameRules.CreatePrismMode(), cells, "mono", "mono", "mono", charge: 100, armed: true);

            MoveResult r = s.TryPlace(0, 0, 0);
            Assert.IsTrue(r.Refracted);
            Assert.AreEqual(BoardGeometry.Bit(0, 7), r.MirrorMask);
            Assert.AreEqual(1, r.LinesCleared, "mono + its mirror complete row 0");
            Assert.IsTrue(s.Board.IsEmpty);
            Assert.IsFalse(s.RefractionArmed);
            Assert.AreEqual(0, s.PrismCharge, "refraction consumes the meter and does not recharge");
        }

        [Test]
        public void Refraction_InvalidMirror_PlacesNormally_AndStaysArmed()
        {
            // Domino at cols 3-4 mirrors onto itself → no mirror; charge must be kept.
            GameSession s = Session(GameRules.CreatePrismMode(), Colored(EmptyRows), "domino_h", "mono", "mono", charge: 100, armed: true);
            Assert.IsFalse(s.Board.CanRefract(TestBoards.Shape("domino_h"), 0, 3));
            Assert.AreEqual(0UL, s.PreviewPlacement(0, 0, 3).MirrorMask, "preview shows no mirror");
            MoveResult r = s.TryPlace(0, 0, 3);
            Assert.IsFalse(r.Refracted);
            Assert.AreEqual(2, s.Board.FilledCount);
            Assert.IsTrue(s.RefractionArmed);
            Assert.AreEqual(100, s.PrismCharge);
        }

        [Test]
        public void Refraction_BlockedMirrorCell_PlacesNormally()
        {
            var cells = Colored("3.......", "........", "........", "........", "........", "........", "........", "........");
            GameSession s = Session(GameRules.CreatePrismMode(), cells, "mono", "mono", "mono", charge: 100, armed: true);
            MoveResult r = s.TryPlace(0, 0, 7); // mirror would land on occupied (0,0)
            Assert.IsFalse(r.Refracted);
            Assert.IsTrue(s.RefractionArmed);
        }

        [Test]
        public void Arming_RequiresFullMeter_AndPrismMode()
        {
            GameSession s = Session(GameRules.CreatePrismMode(), Colored(EmptyRows), "mono", "mono", "mono", charge: 90);
            Assert.IsFalse(s.SetRefractionArmed(true));
            Assert.IsFalse(s.RefractionArmed);

            GameSession classic = Session(GameRules.CreateDefault(), Colored(EmptyRows), "mono", "mono", "mono", charge: 100, armed: true);
            Assert.AreEqual(0, classic.PrismCharge, "Classic ignores saved charge");
            Assert.IsFalse(classic.SetRefractionArmed(true));
        }

        [Test]
        public void Meter_ChargesPerLine_AndCaps()
        {
            var cells = Colored(
                "........", "........", "........", "........", "........", "........", "1111111.", "1111111.");
            GameSession s = Session(GameRules.CreatePrismMode(), cells, "domino_v", "mono", "mono", charge: 85);
            MoveResult r = s.TryPlace(0, 6, 7);
            Assert.AreEqual(2, r.LinesCleared);
            Assert.AreEqual(100, s.PrismCharge, "85 + 2×10 capped at 100");
            Assert.IsTrue(r.PrismBecameCharged);
            Assert.IsTrue(s.SetRefractionArmed(true));
            Assert.IsTrue(s.SetRefractionArmed(false), "can disarm");
        }

        [Test]
        public void Refraction_DoublesPlacementPoints()
        {
            GameSession s = Session(GameRules.CreatePrismMode(), Colored(EmptyRows), "square2", "mono", "mono", charge: 100, armed: true);
            MoveResult r = s.TryPlace(0, 0, 0);
            Assert.IsTrue(r.Refracted);
            Assert.AreEqual(8, r.PointsGained);
            Assert.AreEqual(8, s.Board.FilledCount);
        }

        // ---------------- Spectrum ----------------

        [Test]
        public void Spectrum_LineWithEnoughColors_ScoresTriple()
        {
            var cells = Colored( // stray block at (0,0) prevents a perfect clear
                "5.......", "........", "........", "........", "........", "........", "........", "1234567.");
            GameSession s = Session(GameRules.CreatePrismMode(), cells, "mono", "mono", "mono");
            PlacementPreview p = s.PreviewPlacement(0, 7, 7);
            Assert.IsTrue(p.Spectrum.HasRow(7), "preview flags the Spectrum row");

            MoveResult r = s.TryPlace(0, 7, 7);
            Assert.AreEqual(1, r.SpectrumLines);
            Assert.AreEqual(1 + 240, r.PointsGained, "80 base + 160 spectrum bonus + 1 cell");
            Assert.AreEqual(160, r.Score.SpectrumPoints);
            Assert.AreEqual(10 + 15, s.PrismCharge, "line charge + spectrum charge");
        }

        [Test]
        public void Spectrum_TooFewColors_IsNormalClear()
        {
            var cells = Colored( // stray block at (0,0) prevents a perfect clear
                "5.......", "........", "........", "........", "........", "........", "........", "1122334.");
            GameSession s = Session(GameRules.CreatePrismMode(), cells, "mono", "mono", "mono");
            MoveResult r = s.TryPlace(0, 7, 7); // tray color 1 → colors {1,2,3,4} = 4 < 6
            Assert.AreEqual(0, r.SpectrumLines);
            Assert.AreEqual(81, r.PointsGained);
        }

        [Test]
        public void Spectrum_Disabled_InClassic()
        {
            var cells = Colored( // stray block at (0,0) prevents a perfect clear
                "5.......", "........", "........", "........", "........", "........", "........", "1234567.");
            GameSession s = Session(GameRules.CreateDefault(), cells, "mono", "mono", "mono");
            MoveResult r = s.TryPlace(0, 7, 7);
            Assert.AreEqual(0, r.SpectrumLines);
            Assert.AreEqual(81, r.PointsGained);
            Assert.AreEqual(0, s.PrismCharge);
        }

        [Test]
        public void Spectrum_WithCombo_IsMultiplied()
        {
            var r = ScoreCalculator.Calculate(new ScoringRules(), 1, 2, 3, false, 1, 200);
            // base 240, spectrum share 240*1*200/(2*100)=240 → 480 × 3.0 combo (streak 3) = 1440
            Assert.AreEqual(1 + 1440, r.Total);
            Assert.AreEqual(720, r.SpectrumPoints);
        }

        [Test]
        public void Snapshot_PreservesPrismState()
        {
            GameSession a = Session(GameRules.CreatePrismMode(), Colored(EmptyRows), "mono", "mono", "mono", charge: 100, armed: true);
            GameSession b = GameSession.FromSnapshot(a.CreateSnapshot(), GameRules.CreatePrismMode(), Library);
            Assert.AreEqual(100, b.PrismCharge);
            Assert.IsTrue(b.RefractionArmed);

            GameSnapshot bad = a.CreateSnapshot();
            bad.PrismCharge = -5;
            Assert.IsNull(GameSession.FromSnapshot(bad, GameRules.CreatePrismMode(), Library));
        }

        [Test]
        public void PrismMode_Simulation_KeepsInvariants()
        {
            int refractions = 0, spectrums = 0;
            for (int seed = 1; seed <= 120; seed++)
            {
                GameSession s = GameSession.NewGame(GameRules.CreatePrismMode(), Library, (ulong)seed);
                int guard = 0;
                while (!s.IsGameOver && guard++ < 2000)
                {
                    if (s.IsPrismCharged) s.SetRefractionArmed(true);
                    MoveResult r = null;
                    for (int slot = 0; slot < 3 && r == null; slot++)
                        for (int row = 0; row < 8 && r == null; row++)
                            for (int col = 0; col < 8 && r == null; col++)
                                if (s.CanPlace(slot, row, col)) r = s.TryPlace(slot, row, col);
                    Assert.IsNotNull(r);
                    Assert.IsTrue(BoardMath.FindCompletedLines(s.Board.Occupied).IsEmpty);
                    Assert.That(s.PrismCharge, Is.InRange(0, 100));
                    if (r.Refracted) refractions++;
                    spectrums += r.SpectrumLines;
                }
            }
            Assert.Greater(refractions, 0, "refraction must actually occur in normal play");
            Assert.Greater(spectrums, 0, "spectrum lines must actually occur in normal play");
        }
    }
}
