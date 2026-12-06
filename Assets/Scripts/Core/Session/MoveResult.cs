namespace PrismBlocks.Core
{
    /// <summary>Everything the presentation layer needs to animate and report a single move.</summary>
    public sealed class MoveResult
    {
        public int Slot { get; internal set; }
        public int Row { get; internal set; }
        public int Col { get; internal set; }
        public ShapeDefinition Shape { get; internal set; }
        public byte ColorIndex { get; internal set; }

        public ulong PlacedMask { get; internal set; }
        /// <summary>Cells of the mirrored copy (Prism Mode Refraction). 0 when the move did not refract.</summary>
        public ulong MirrorMask { get; internal set; }
        public bool Refracted => MirrorMask != 0UL;
        public LineSet Cleared { get; internal set; }
        public int LinesCleared => Cleared.Count;
        /// <summary>Cleared lines that qualified as Spectrum lines (Prism Mode).</summary>
        public LineSet Spectrum { get; internal set; }
        public int SpectrumLines => Spectrum.Count;
        public bool PerfectClear { get; internal set; }

        public ScoreBreakdown Score { get; internal set; }
        public int PointsGained => Score.Total;
        public int ScoreAfter { get; internal set; }

        /// <summary>Combo streak after this move (0 when the move cleared nothing).</summary>
        public int ComboStreak { get; internal set; }

        public int PrismChargeAfter { get; internal set; }
        /// <summary>True when this move filled the Prism meter.</summary>
        public bool PrismBecameCharged { get; internal set; }

        public bool TrayRefilled { get; internal set; }
        public bool CausedGameOver { get; internal set; }
    }
}
