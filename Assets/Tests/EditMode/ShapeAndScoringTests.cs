using System;
using System.Collections.Generic;
using NUnit.Framework;
using PrismBlocks.Core;

namespace PrismBlocks.Tests
{
    public class ShapeAndScoringTests
    {
        [Test]
        public void DefaultLibrary_IsValid_AndUnique()
        {
            var lib = ShapeLibrary.CreateDefault();
            Assert.AreEqual(41, lib.All.Count);
            var masks = new HashSet<ulong>();
            foreach (var s in lib.All)
            {
                Assert.Greater(s.Weight, 0, s.Id);
                Assert.AreEqual(s.CellCount, BoardGeometry.PopCount(s.BaseMask), s.Id);
                Assert.IsTrue(masks.Add(s.BaseMask), $"duplicate geometry: {s.Id}");
                Assert.IsTrue(s.FitsInBounds(0, 0));
                Assert.IsTrue(s.FitsInBounds(8 - s.Height, 8 - s.Width));
                Assert.IsFalse(s.FitsInBounds(9 - s.Height, 0));
            }
            Assert.Greater(lib.GetTierWeight(ShapeTier.Easy), 0);
            Assert.Greater(lib.GetTierWeight(ShapeTier.Medium), 0);
            Assert.Greater(lib.GetTierWeight(ShapeTier.Hard), 0);
        }

        [Test]
        public void Pattern_Parsing_RejectsBadInput()
        {
            Assert.Throws<ArgumentException>(() => ShapeDefinition.FromPattern("a", "XX|X", ShapeTier.Easy, 1), "ragged");
            Assert.Throws<ArgumentException>(() => ShapeDefinition.FromPattern("b", "X.|..", ShapeTier.Easy, 1), "not tight");
            Assert.Throws<ArgumentException>(() => ShapeDefinition.FromPattern("c", "XXXXXX", ShapeTier.Easy, 1), "too wide");
            Assert.Throws<ArgumentException>(() => ShapeDefinition.FromPattern("d", "X?", ShapeTier.Easy, 1), "bad char");
            Assert.Throws<ArgumentException>(() => new ShapeLibrary(new[]
            {
                ShapeDefinition.FromPattern("dup", "X", ShapeTier.Easy, 1),
                ShapeDefinition.FromPattern("dup", "XX", ShapeTier.Easy, 1),
            }));
        }

        [Test]
        public void Pattern_ProducesExpectedCells()
        {
            var t = ShapeDefinition.FromPattern("t", ".X.|XXX", ShapeTier.Medium, 1);
            Assert.AreEqual(3, t.Width);
            Assert.AreEqual(2, t.Height);
            Assert.IsTrue(t.HasCell(0, 1));
            Assert.IsFalse(t.HasCell(0, 0));
            Assert.IsTrue(t.HasCell(1, 0) && t.HasCell(1, 1) && t.HasCell(1, 2));
        }

        [TestCase(0, 0)]
        [TestCase(1, 80)]
        [TestCase(2, 240)]
        [TestCase(3, 480)]
        [TestCase(4, 800)]
        [TestCase(5, 1200)]
        [TestCase(6, 1680)]
        public void LinePoints_FollowTriangularScale(int lines, int expected)
        {
            Assert.AreEqual(expected, ScoreCalculator.BaseLinePoints(new ScoringRules(), lines));
        }

        [Test]
        public void ComboMultiplier_StepsAndCaps()
        {
            var r = new ScoringRules();
            Assert.AreEqual(100, ScoreCalculator.ComboMultiplierPercent(r, 0));
            Assert.AreEqual(100, ScoreCalculator.ComboMultiplierPercent(r, 1));
            Assert.AreEqual(200, ScoreCalculator.ComboMultiplierPercent(r, 2));
            Assert.AreEqual(500, ScoreCalculator.ComboMultiplierPercent(r, 5));
            Assert.AreEqual(900, ScoreCalculator.ComboMultiplierPercent(r, 9));
            Assert.AreEqual(1000, ScoreCalculator.ComboMultiplierPercent(r, 50));
        }

        [Test]
        public void Calculate_CombinesPlacementLinesComboAndPerfectClear()
        {
            var r = new ScoringRules();
            var none = ScoreCalculator.Calculate(r, 4, 0, 0, false);
            Assert.AreEqual(4, none.Total);

            var twoLinesStreak3 = ScoreCalculator.Calculate(r, 3, 2, 3, false);
            Assert.AreEqual(3 + 240 * 300 / 100, twoLinesStreak3.Total);

            var perfect = ScoreCalculator.Calculate(r, 1, 2, 1, true);
            Assert.AreEqual(1 + 240 + 2000, perfect.Total);

            var perfectWithoutLines = ScoreCalculator.Calculate(r, 1, 0, 0, true);
            Assert.AreEqual(1, perfectWithoutLines.Total, "empty board without a clear is not a perfect clear");
        }

        [Test]
        public void ComboTracker_SurvivesTwoMisses_BreaksOnThird()
        {
            var t = new ComboTracker(3);
            Assert.AreEqual(1, t.Register(true));
            t.Register(false);
            t.Register(false);
            Assert.AreEqual(2, t.Register(true), "two misses keep the chain");
            t.Register(false);
            t.Register(false);
            t.Register(false);
            Assert.AreEqual(0, t.Streak);
            Assert.AreEqual(1, t.Register(true), "chain restarts");
        }

        [Test]
        public void Random_IsDeterministic_AndInRange()
        {
            var a = new PrismRandom(123);
            var b = new PrismRandom(123);
            for (int i = 0; i < 1000; i++)
            {
                int x = a.Next(7);
                Assert.AreEqual(x, b.Next(7));
                Assert.That(x, Is.InRange(0, 6));
            }
            Assert.IsTrue(PrismRandom.TryParseState(a.SerializeState(), out ulong s));
            Assert.AreEqual(a.State, s);
        }

        [Test]
        public void Random_IsRoughlyUniform()
        {
            var rng = new PrismRandom(7);
            var counts = new int[7];
            for (int i = 0; i < 70000; i++) counts[rng.Next(7)]++;
            foreach (int c in counts) Assert.That(c, Is.InRange(9400, 10600));
        }
    }
}
