using System;
using System.Collections.Generic;

namespace PrismBlocks.Core
{
    /// <summary>Registry of all shapes available to the generator, grouped by tier.</summary>
    public sealed class ShapeLibrary
    {
        private readonly List<ShapeDefinition> _all = new List<ShapeDefinition>();
        private readonly Dictionary<string, ShapeDefinition> _byId = new Dictionary<string, ShapeDefinition>(StringComparer.Ordinal);
        private readonly List<ShapeDefinition>[] _byTier = { new List<ShapeDefinition>(), new List<ShapeDefinition>(), new List<ShapeDefinition>() };
        private readonly int[] _tierWeightTotals = new int[3];

        public IReadOnlyList<ShapeDefinition> All => _all;

        public ShapeLibrary(IEnumerable<ShapeDefinition> shapes)
        {
            if (shapes == null) throw new ArgumentNullException(nameof(shapes));
            foreach (ShapeDefinition s in shapes)
            {
                if (_byId.ContainsKey(s.Id)) throw new ArgumentException($"Duplicate shape id '{s.Id}'.");
                _all.Add(s);
                _byId.Add(s.Id, s);
                int tier = (int)s.Tier;
                _byTier[tier].Add(s);
                _tierWeightTotals[tier] += s.Weight;
            }
            if (_all.Count == 0) throw new ArgumentException("Shape library cannot be empty.");
        }

        public bool TryGet(string id, out ShapeDefinition shape)
        {
            if (id == null)
            {
                shape = null;
                return false;
            }
            return _byId.TryGetValue(id, out shape);
        }

        public IReadOnlyList<ShapeDefinition> GetTier(ShapeTier tier) => _byTier[(int)tier];

        public int GetTierWeight(ShapeTier tier) => _tierWeightTotals[(int)tier];

        /// <summary>Weighted pick inside a tier. Returns null if the tier has no weighted shapes.</summary>
        public ShapeDefinition PickFromTier(ShapeTier tier, PrismRandom rng)
        {
            int total = _tierWeightTotals[(int)tier];
            if (total <= 0) return null;
            int roll = rng.Next(total);
            List<ShapeDefinition> list = _byTier[(int)tier];
            for (int i = 0; i < list.Count; i++)
            {
                roll -= list[i].Weight;
                if (roll < 0) return list[i];
            }
            return list[list.Count - 1];
        }

        /// <summary>
        /// Default Classic set: 41 shapes. Orientation weights are chosen so each family
        /// (e.g. "all L-tetrominoes") has a sensible share regardless of how many rotations it has.
        /// </summary>
        public static ShapeLibrary CreateDefault()
        {
            var e = ShapeTier.Easy;
            var m = ShapeTier.Medium;
            var h = ShapeTier.Hard;

            return new ShapeLibrary(new[]
            {
                // ---- Easy ----
                ShapeDefinition.FromPattern("mono", "X", e, 2),
                ShapeDefinition.FromPattern("domino_h", "XX", e, 3),
                ShapeDefinition.FromPattern("domino_v", "X|X", e, 3),
                ShapeDefinition.FromPattern("line3_h", "XXX", e, 3),
                ShapeDefinition.FromPattern("line3_v", "X|X|X", e, 3),
                ShapeDefinition.FromPattern("square2", "XX|XX", e, 5),
                ShapeDefinition.FromPattern("corner3_a", "XX|X.", e, 2),
                ShapeDefinition.FromPattern("corner3_b", "XX|.X", e, 2),
                ShapeDefinition.FromPattern("corner3_c", "X.|XX", e, 2),
                ShapeDefinition.FromPattern("corner3_d", ".X|XX", e, 2),

                // ---- Medium ----
                ShapeDefinition.FromPattern("line4_h", "XXXX", m, 3),
                ShapeDefinition.FromPattern("line4_v", "X|X|X|X", m, 3),
                ShapeDefinition.FromPattern("l4_a", "X.|X.|XX", m, 1),
                ShapeDefinition.FromPattern("l4_b", ".X|.X|XX", m, 1),
                ShapeDefinition.FromPattern("l4_c", "XX|X.|X.", m, 1),
                ShapeDefinition.FromPattern("l4_d", "XX|.X|.X", m, 1),
                ShapeDefinition.FromPattern("l4_e", "XXX|X..", m, 1),
                ShapeDefinition.FromPattern("l4_f", "XXX|..X", m, 1),
                ShapeDefinition.FromPattern("l4_g", "X..|XXX", m, 1),
                ShapeDefinition.FromPattern("l4_h", "..X|XXX", m, 1),
                ShapeDefinition.FromPattern("t4_up", ".X.|XXX", m, 1),
                ShapeDefinition.FromPattern("t4_down", "XXX|.X.", m, 1),
                ShapeDefinition.FromPattern("t4_left", ".X|XX|.X", m, 1),
                ShapeDefinition.FromPattern("t4_right", "X.|XX|X.", m, 1),
                ShapeDefinition.FromPattern("s4_h", ".XX|XX.", m, 1),
                ShapeDefinition.FromPattern("z4_h", "XX.|.XX", m, 1),
                ShapeDefinition.FromPattern("s4_v", "X.|XX|.X", m, 1),
                ShapeDefinition.FromPattern("z4_v", ".X|XX|X.", m, 1),
                ShapeDefinition.FromPattern("rect2x3", "XXX|XXX", m, 2),
                ShapeDefinition.FromPattern("rect3x2", "XX|XX|XX", m, 2),

                // ---- Hard ----
                ShapeDefinition.FromPattern("line5_h", "XXXXX", h, 3),
                ShapeDefinition.FromPattern("line5_v", "X|X|X|X|X", h, 3),
                ShapeDefinition.FromPattern("square3", "XXX|XXX|XXX", h, 4),
                ShapeDefinition.FromPattern("corner5_a", "XXX|X..|X..", h, 1),
                ShapeDefinition.FromPattern("corner5_b", "XXX|..X|..X", h, 1),
                ShapeDefinition.FromPattern("corner5_c", "X..|X..|XXX", h, 1),
                ShapeDefinition.FromPattern("corner5_d", "..X|..X|XXX", h, 1),
                ShapeDefinition.FromPattern("t5_up", ".X.|.X.|XXX", h, 1),
                ShapeDefinition.FromPattern("t5_down", "XXX|.X.|.X.", h, 1),
                ShapeDefinition.FromPattern("t5_left", "X..|XXX|X..", h, 1),
                ShapeDefinition.FromPattern("t5_right", "..X|XXX|..X", h, 1),
            });
        }
    }
}
