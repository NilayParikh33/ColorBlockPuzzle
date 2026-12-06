using System;

namespace PrismBlocks.Core
{
    /// <summary>A piece waiting in the tray: a shape plus the palette color it will be drawn with.</summary>
    public sealed class TrayPiece
    {
        public ShapeDefinition Shape { get; }
        public byte ColorIndex { get; }

        public TrayPiece(ShapeDefinition shape, byte colorIndex)
        {
            Shape = shape ?? throw new ArgumentNullException(nameof(shape));
            ColorIndex = colorIndex;
        }
    }

    /// <summary>
    /// Deals trays of three pieces with progressive difficulty and fairness rules:
    /// 1. Tier weights follow the score-based difficulty stage, softened on a crowded board.
    /// 2. Early game (below GuaranteeSolvableTrayUntilScore): the whole tray must be placeable.
    /// 3. Always: at least one piece must fit, so a fresh deal never causes an instant game over.
    /// </summary>
    public sealed class PieceGenerator
    {
        public const int TraySize = 3;

        private readonly ShapeLibrary _library;
        private readonly GeneratorRules _rules;
        private readonly PrismRandom _rng;
        private readonly ShapeDefinition[] _candidate = new ShapeDefinition[TraySize];

        public PieceGenerator(ShapeLibrary library, GeneratorRules rules, PrismRandom rng)
        {
            _library = library ?? throw new ArgumentNullException(nameof(library));
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
        }

        public TrayPiece[] DealTray(BoardState board, int score)
        {
            ulong occupied = board.Occupied;
            bool requireSolvable = score < _rules.GuaranteeSolvableTrayUntilScore;
            ComputeTierWeights(board.FilledCount, score, out int easy, out int medium, out int hard);

            bool accepted = false;
            for (int attempt = 0; attempt < _rules.MaxDealAttempts && !accepted; attempt++)
            {
                for (int i = 0; i < TraySize; i++) _candidate[i] = PickShape(easy, medium, hard);

                accepted = requireSolvable
                    ? TraySolver.CanPlaceAll(occupied, _candidate, _rules.SolverNodeBudget)
                    : TraySolver.AnyFits(occupied, _candidate);
            }

            if (!accepted) ApplyFallback(occupied);

            return AssignColors(_candidate);
        }

        /// <summary>
        /// Guarantees at least one fitting piece by swapping slot 0 for the largest Easy shape that fits.
        /// A 1x1 always fits because a fully occupied board is impossible (full lines clear immediately).
        /// </summary>
        private void ApplyFallback(ulong occupied)
        {
            if (TraySolver.AnyFits(occupied, _candidate)) return;

            ShapeDefinition best = null;
            var easyShapes = _library.GetTier(ShapeTier.Easy);
            for (int i = 0; i < easyShapes.Count; i++)
            {
                ShapeDefinition s = easyShapes[i];
                if (!BoardMath.CanPlaceAnywhere(occupied, s)) continue;
                if (best == null || s.CellCount > best.CellCount) best = s;
            }

            if (best == null)
            {
                // Defensive: should be unreachable with the default library (mono always fits).
                foreach (ShapeDefinition s in _library.All)
                {
                    if (BoardMath.CanPlaceAnywhere(occupied, s) && (best == null || s.CellCount < best.CellCount)) best = s;
                }
            }

            if (best != null) _candidate[_rng.Next(TraySize)] = best;
        }

        private void ComputeTierWeights(int filledCells, int score, out int easy, out int medium, out int hard)
        {
            DifficultyStage stage = _rules.StageForScore(score);
            easy = Math.Max(0, stage.EasyWeight);
            medium = Math.Max(0, stage.MediumWeight);
            hard = Math.Max(0, stage.HardWeight);

            int fillPercent = filledCells * 100 / BoardGeometry.CellCount;
            if (fillPercent >= _rules.CrowdedBoardFillPercent)
            {
                int keep = _rules.CrowdedHardWeightPercent;
                hard = hard * keep / 100;
                medium = medium * (100 + keep) / 200;
            }

            if (_library.GetTierWeight(ShapeTier.Easy) == 0) easy = 0;
            if (_library.GetTierWeight(ShapeTier.Medium) == 0) medium = 0;
            if (_library.GetTierWeight(ShapeTier.Hard) == 0) hard = 0;

            if (easy + medium + hard == 0)
            {
                // Degenerate config: fall back to whichever tier has shapes.
                if (_library.GetTierWeight(ShapeTier.Easy) > 0) easy = 1;
                else if (_library.GetTierWeight(ShapeTier.Medium) > 0) medium = 1;
                else hard = 1;
            }
        }

        private ShapeDefinition PickShape(int easy, int medium, int hard)
        {
            int roll = _rng.Next(easy + medium + hard);
            ShapeTier tier = roll < easy ? ShapeTier.Easy : roll < easy + medium ? ShapeTier.Medium : ShapeTier.Hard;
            return _library.PickFromTier(tier, _rng);
        }

        /// <summary>Three distinct colors per tray (when the palette allows) for clearer readability.</summary>
        private TrayPiece[] AssignColors(ShapeDefinition[] shapes)
        {
            int colorCount = _rules.ColorCount;
            var result = new TrayPiece[TraySize];
            int usedColors = 0;
            for (int i = 0; i < TraySize; i++)
            {
                int color;
                int guard = 0;
                do
                {
                    color = 1 + _rng.Next(colorCount);
                } while ((usedColors & (1 << color)) != 0 && colorCount >= TraySize && ++guard < 32);

                usedColors |= 1 << color;
                result[i] = new TrayPiece(shapes[i], (byte)color);
            }
            return result;
        }
    }
}
