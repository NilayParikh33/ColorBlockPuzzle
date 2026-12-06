namespace PrismBlocks.Core
{
    /// <summary>
    /// Tracks the combo chain. A clearing move extends the streak; the streak survives up to
    /// (ComboBreakAfterMisses - 1) non-clearing placements in between.
    /// </summary>
    public sealed class ComboTracker
    {
        private readonly int _breakAfterMisses;

        public int Streak { get; private set; }
        public int MissesSinceClear { get; private set; }

        public ComboTracker(int breakAfterMisses)
        {
            _breakAfterMisses = breakAfterMisses < 1 ? 1 : breakAfterMisses;
        }

        /// <summary>Registers a placement and returns the streak after it (0 if no clear).</summary>
        public int Register(bool clearedLines)
        {
            if (clearedLines)
            {
                Streak++;
                MissesSinceClear = 0;
                return Streak;
            }

            MissesSinceClear++;
            if (MissesSinceClear >= _breakAfterMisses) Streak = 0;
            return 0;
        }

        public void Restore(int streak, int missesSinceClear)
        {
            Streak = streak < 0 ? 0 : streak;
            MissesSinceClear = missesSinceClear < 0 ? 0 : missesSinceClear;
        }

        public void Reset() => Restore(0, 0);
    }
}
