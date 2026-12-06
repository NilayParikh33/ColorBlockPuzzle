using System;

namespace PrismBlocks.Core
{
    /// <summary>
    /// Tunable scoring parameters. Public fields so Unity can serialize them inside a ScriptableObject
    /// (and later be overridden by Remote Config) without a duplicate data class.
    /// </summary>
    [Serializable]
    public sealed class ScoringRules
    {
        /// <summary>Points for each block cell placed.</summary>
        public int PointsPerCell = 1;

        /// <summary>
        /// Clearing n lines in one move scores LineClearBase * n * (n + 1) / 2 → 80, 240, 480, 800…
        /// 80 per line = 10 per cleared block, matching genre leaders (Block Blast); multi-line = 1×, 3×, 6×, 10×.
        /// </summary>
        public int LineClearBase = 80;

        /// <summary>Each consecutive clearing move adds this many percent to the clear multiplier.</summary>
        public int ComboStepPercent = 100;

        /// <summary>Upper bound of the combo multiplier, in percent (1000 = 10x). Streak n → n× until the cap.</summary>
        public int MaxComboMultiplierPercent = 1000;

        /// <summary>Combo resets after this many consecutive placements without a clear.</summary>
        public int ComboBreakAfterMisses = 3;

        /// <summary>Flat bonus when a move leaves the board completely empty.</summary>
        public int PerfectClearBonus = 2000;

        public void Validate()
        {
            if (PointsPerCell < 0) PointsPerCell = 0;
            if (LineClearBase < 0) LineClearBase = 0;
            if (ComboStepPercent < 0) ComboStepPercent = 0;
            if (MaxComboMultiplierPercent < 100) MaxComboMultiplierPercent = 100;
            if (ComboBreakAfterMisses < 1) ComboBreakAfterMisses = 1;
            if (PerfectClearBonus < 0) PerfectClearBonus = 0;
        }
    }
}
