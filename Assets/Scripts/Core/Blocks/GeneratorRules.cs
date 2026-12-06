using System;
using System.Collections.Generic;

namespace PrismBlocks.Core
{
    /// <summary>Tier weights that apply from <see cref="MinScore"/> upward.</summary>
    [Serializable]
    public sealed class DifficultyStage
    {
        public int MinScore;
        public int EasyWeight;
        public int MediumWeight;
        public int HardWeight;

        public DifficultyStage() { }

        public DifficultyStage(int minScore, int easy, int medium, int hard)
        {
            MinScore = minScore;
            EasyWeight = easy;
            MediumWeight = medium;
            HardWeight = hard;
        }
    }

    [Serializable]
    public sealed class GeneratorRules
    {
        /// <summary>Progressive difficulty. Must be sorted by MinScore ascending (Validate sorts it).</summary>
        public List<DifficultyStage> Stages = new List<DifficultyStage>();

        /// <summary>How many random trays to try before falling back to a guaranteed-playable tray.</summary>
        public int MaxDealAttempts = 24;

        /// <summary>
        /// Below this score every tray is checked to be fully placeable in some order — protects
        /// new players from unfair early game-overs (Day-1 retention). Above it, only one piece must fit.
        /// </summary>
        public int GuaranteeSolvableTrayUntilScore = 15000;

        /// <summary>Upper bound on solver work per tray so a pathological board can never stall a frame.</summary>
        public int SolverNodeBudget = 20000;

        /// <summary>When the board is at least this full (percent), hard/medium weights are reduced.</summary>
        public int CrowdedBoardFillPercent = 60;

        /// <summary>Percentage of hard weight kept on a crowded board (medium keeps the midpoint).</summary>
        public int CrowdedHardWeightPercent = 40;

        /// <summary>Number of distinct block colors in use (palette indices 1..ColorCount).</summary>
        public int ColorCount = 7;

        public static GeneratorRules CreateDefault()
        {
            return new GeneratorRules
            {
                Stages = new List<DifficultyStage>
                {
                    new DifficultyStage(0, 62, 33, 5),
                    // Thresholds are ×10 the original tuning because scoring is ~10× richer (sim-calibrated).
                    new DifficultyStage(10000, 48, 40, 12),
                    new DifficultyStage(30000, 38, 42, 20),
                    new DifficultyStage(60000, 30, 42, 28),
                    new DifficultyStage(120000, 25, 40, 35),
                }
            };
        }

        public void Validate()
        {
            if (Stages == null) Stages = new List<DifficultyStage>();
            if (Stages.Count == 0) Stages.Add(new DifficultyStage(0, 60, 35, 5));
            Stages.Sort((a, b) => a.MinScore.CompareTo(b.MinScore));
            if (MaxDealAttempts < 1) MaxDealAttempts = 1;
            if (SolverNodeBudget < 100) SolverNodeBudget = 100;
            if (CrowdedHardWeightPercent < 0) CrowdedHardWeightPercent = 0;
            if (ColorCount < 3) ColorCount = 3;
            if (ColorCount > 30) ColorCount = 30;
        }

        public DifficultyStage StageForScore(int score)
        {
            DifficultyStage current = Stages[0];
            for (int i = 1; i < Stages.Count; i++)
            {
                if (score >= Stages[i].MinScore) current = Stages[i];
                else break;
            }
            return current;
        }
    }
}
