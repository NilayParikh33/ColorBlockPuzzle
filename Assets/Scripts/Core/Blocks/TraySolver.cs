using System.Collections.Generic;

namespace PrismBlocks.Core
{
    /// <summary>
    /// Answers "can these pieces all be placed in some order?" with a bounded depth-first search over
    /// bitmasks, including line clears between placements. Used only for tray fairness, never for hints.
    /// </summary>
    public static class TraySolver
    {
        public static bool AnyFits(ulong occupied, IReadOnlyList<ShapeDefinition> shapes)
        {
            for (int i = 0; i < shapes.Count; i++)
            {
                if (shapes[i] != null && BoardMath.CanPlaceAnywhere(occupied, shapes[i])) return true;
            }
            return false;
        }

        /// <summary>
        /// True if every non-null shape can be placed sequentially in at least one order.
        /// If the node budget runs out the answer is "true" (benefit of the doubt) — this keeps the
        /// worst case bounded; the generator still requires that at least one piece fits.
        /// </summary>
        public static bool CanPlaceAll(ulong occupied, IReadOnlyList<ShapeDefinition> shapes, int nodeBudget)
        {
            int usedMask = 0;
            for (int i = 0; i < shapes.Count; i++)
            {
                if (shapes[i] == null) usedMask |= 1 << i;
            }
            int budget = nodeBudget;
            return Search(occupied, shapes, usedMask, (1 << shapes.Count) - 1, ref budget);
        }

        private static bool Search(ulong occupied, IReadOnlyList<ShapeDefinition> shapes, int usedMask, int allMask, ref int budget)
        {
            if (usedMask == allMask) return true;
            if (budget <= 0) return true;

            for (int i = 0; i < shapes.Count; i++)
            {
                if ((usedMask & (1 << i)) != 0) continue;
                ShapeDefinition shape = shapes[i];
                int maxRow = BoardGeometry.Size - shape.Height;
                int maxCol = BoardGeometry.Size - shape.Width;

                for (int r = 0; r <= maxRow; r++)
                {
                    for (int c = 0; c <= maxCol; c++)
                    {
                        if ((occupied & shape.MaskAt(r, c)) != 0UL) continue;
                        if (--budget <= 0) return true;
                        ulong next = BoardMath.PlaceAndResolve(occupied, shape, r, c, out _);
                        if (Search(next, shapes, usedMask | (1 << i), allMask, ref budget)) return true;
                    }
                }
            }
            return false;
        }
    }
}
