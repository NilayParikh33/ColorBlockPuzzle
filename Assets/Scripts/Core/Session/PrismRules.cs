using System;

namespace PrismBlocks.Core
{
    /// <summary>
    /// Prism Mode mechanics. Both features are OFF by default, so Classic stays the pure genre game.
    ///
    /// Spectrum Lines: a completed row/column holding at least <see cref="SpectrumMinColors"/> distinct
    /// block colors earns a bonus on top of normal line points (before the combo multiplier).
    ///
    /// Refraction: clearing lines charges the Prism meter. When full, the player may arm it; the next
    /// placement also drops a mirrored copy on the opposite half of the board (mirrored across the
    /// vertical center line). Both copies resolve line clears together. If the mirror cannot fit, the piece
    /// is placed normally and Refraction stays armed — the player never loses the charge to a bad mirror.
    /// </summary>
    [Serializable]
    public sealed class PrismRules
    {
        public bool SpectrumEnabled;
        public int SpectrumMinColors = 6;
        /// <summary>Each Spectrum line adds this percentage of its share of the line points.</summary>
        public int SpectrumBonusPercent = 200;

        public bool RefractionEnabled;
        public int MeterMax = 100;
        public int ChargePerLine = 10;
        /// <summary>Extra charge per Spectrum line (on top of ChargePerLine).</summary>
        public int ChargePerSpectrumLine = 15;

        public void Validate(int colorCount)
        {
            if (SpectrumMinColors < 2) SpectrumMinColors = 2;
            if (SpectrumMinColors > BoardGeometry.Size) SpectrumMinColors = BoardGeometry.Size;
            if (SpectrumMinColors > colorCount) SpectrumMinColors = colorCount;
            if (SpectrumBonusPercent < 0) SpectrumBonusPercent = 0;
            if (MeterMax < 1) MeterMax = 1;
            if (ChargePerLine < 0) ChargePerLine = 0;
            if (ChargePerSpectrumLine < 0) ChargePerSpectrumLine = 0;
        }
    }
}
