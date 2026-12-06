namespace PrismBlocks.Core
{
    public readonly struct ScoreBreakdown
    {
        public readonly int PlacementPoints;
        /// <summary>All line points after the combo multiplier, including the Spectrum bonus.</summary>
        public readonly int LinePoints;
        public readonly int ComboMultiplierPercent;
        public readonly int PerfectClearPoints;
        /// <summary>The part of <see cref="LinePoints"/> that came from Spectrum lines (for UI only).</summary>
        public readonly int SpectrumPoints;

        public ScoreBreakdown(int placementPoints, int linePoints, int comboMultiplierPercent, int perfectClearPoints, int spectrumPoints = 0)
        {
            PlacementPoints = placementPoints;
            LinePoints = linePoints;
            ComboMultiplierPercent = comboMultiplierPercent;
            PerfectClearPoints = perfectClearPoints;
            SpectrumPoints = spectrumPoints;
        }

        public int Total => PlacementPoints + LinePoints + PerfectClearPoints;
    }

    /// <summary>Pure scoring formulas. All integer math so results are identical on every platform.</summary>
    public static class ScoreCalculator
    {
        public static int BaseLinePoints(ScoringRules rules, int linesCleared)
        {
            if (linesCleared <= 0) return 0;
            return rules.LineClearBase * linesCleared * (linesCleared + 1) / 2;
        }

        public static int ComboMultiplierPercent(ScoringRules rules, int streak)
        {
            if (streak <= 1) return 100;
            int pct = 100 + (streak - 1) * rules.ComboStepPercent;
            return pct > rules.MaxComboMultiplierPercent ? rules.MaxComboMultiplierPercent : pct;
        }

        public static ScoreBreakdown Calculate(ScoringRules rules, int cellsPlaced, int linesCleared, int streak, bool perfectClear) =>
            Calculate(rules, cellsPlaced, linesCleared, streak, perfectClear, 0, 0);

        /// <summary>
        /// Spectrum bonus = base line points × (spectrumLines / linesCleared) × spectrumBonusPercent / 100,
        /// added before the combo multiplier. One Spectrum line on its own therefore scores triple at 200%.
        /// </summary>
        public static ScoreBreakdown Calculate(ScoringRules rules, int cellsPlaced, int linesCleared, int streak, bool perfectClear,
            int spectrumLines, int spectrumBonusPercent)
        {
            int placement = cellsPlaced * rules.PointsPerCell;
            int multiplier = linesCleared > 0 ? ComboMultiplierPercent(rules, streak) : 100;
            int basePoints = BaseLinePoints(rules, linesCleared);
            int spectrumBase = linesCleared > 0 && spectrumLines > 0
                ? basePoints * spectrumLines * spectrumBonusPercent / (linesCleared * 100)
                : 0;
            int plainLinePoints = basePoints * multiplier / 100;
            int linePoints = (basePoints + spectrumBase) * multiplier / 100;
            int perfect = perfectClear && linesCleared > 0 ? rules.PerfectClearBonus : 0;
            return new ScoreBreakdown(placement, linePoints, multiplier, perfect, linePoints - plainLinePoints);
        }
    }
}
