using System;
using System.Collections.Generic;

namespace PrismBlocks.Core
{
    public readonly struct CellOffset
    {
        public readonly int Row;
        public readonly int Col;

        public CellOffset(int row, int col)
        {
            Row = row;
            Col = col;
        }
    }

    /// <summary>Difficulty tier used by the piece generator.</summary>
    public enum ShapeTier
    {
        Easy = 0,
        Medium = 1,
        Hard = 2
    }

    /// <summary>
    /// Immutable block shape. Cells are offsets from the top-left of a tight bounding box.
    /// The precomputed <see cref="BaseMask"/> is the shape placed at (0,0); shifting it by
    /// row*8+col is valid because <see cref="FitsInBounds"/> prevents column wrap-around.
    /// </summary>
    public sealed class ShapeDefinition
    {
        public const int MaxExtent = 5;

        public string Id { get; }
        public int Width { get; }
        public int Height { get; }
        public ShapeTier Tier { get; }
        public int Weight { get; }
        public IReadOnlyList<CellOffset> Cells { get; }
        public int CellCount => Cells.Count;
        public ulong BaseMask { get; }

        private ShapeDefinition(string id, int width, int height, ShapeTier tier, int weight, CellOffset[] cells)
        {
            Id = id;
            Width = width;
            Height = height;
            Tier = tier;
            Weight = weight;
            Cells = Array.AsReadOnly(cells);

            ulong mask = 0UL;
            foreach (CellOffset c in cells) mask |= BoardGeometry.Bit(c.Row, c.Col);
            BaseMask = mask;
        }

        public bool FitsInBounds(int row, int col) =>
            row >= 0 && col >= 0 && row + Height <= BoardGeometry.Size && col + Width <= BoardGeometry.Size;

        /// <summary>Mask of the shape at (row, col). Only meaningful when <see cref="FitsInBounds"/> is true.</summary>
        public ulong MaskAt(int row, int col) => BaseMask << BoardGeometry.Index(row, col);

        public bool HasCell(int row, int col)
        {
            if (row < 0 || col < 0 || row >= Height || col >= Width) return false;
            return (BaseMask & BoardGeometry.Bit(row, col)) != 0UL;
        }

        /// <summary>
        /// Builds a shape from a pattern such as "XX|X." (rows separated by '|', 'X' = filled, '.' = empty).
        /// The pattern must be a tight bounding box (no fully empty edge rows/columns).
        /// </summary>
        public static ShapeDefinition FromPattern(string id, string pattern, ShapeTier tier, int weight)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Shape id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(pattern)) throw new ArgumentException("Pattern is required.", nameof(pattern));
            if (weight < 0) throw new ArgumentOutOfRangeException(nameof(weight));

            string[] rows = pattern.Split('|');
            int height = rows.Length;
            int width = rows[0].Length;
            if (height > MaxExtent || width > MaxExtent || width == 0)
                throw new ArgumentException($"Shape '{id}' exceeds {MaxExtent}x{MaxExtent} or is empty.");

            var cells = new List<CellOffset>();
            bool[] rowUsed = new bool[height];
            bool[] colUsed = new bool[width];

            for (int r = 0; r < height; r++)
            {
                if (rows[r].Length != width) throw new ArgumentException($"Shape '{id}' has ragged rows.");
                for (int c = 0; c < width; c++)
                {
                    char ch = rows[r][c];
                    if (ch == 'X' || ch == 'x' || ch == '#')
                    {
                        cells.Add(new CellOffset(r, c));
                        rowUsed[r] = true;
                        colUsed[c] = true;
                    }
                    else if (ch != '.')
                    {
                        throw new ArgumentException($"Shape '{id}' has invalid character '{ch}'.");
                    }
                }
            }

            if (cells.Count == 0) throw new ArgumentException($"Shape '{id}' has no cells.");
            foreach (bool used in rowUsed) if (!used) throw new ArgumentException($"Shape '{id}' is not a tight bounding box.");
            foreach (bool used in colUsed) if (!used) throw new ArgumentException($"Shape '{id}' is not a tight bounding box.");

            return new ShapeDefinition(id, width, height, tier, weight, cells.ToArray());
        }

        public override string ToString() => $"{Id} ({Width}x{Height}, {CellCount} cells, {Tier})";
    }
}
