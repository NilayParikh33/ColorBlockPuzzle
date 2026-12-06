using UnityEngine;

namespace PrismBlocks.Configuration
{
    /// <summary>
    /// Visual skin: sprites + colors. Every cosmetic theme (a future IAP / coin unlock) is just another
    /// BoardTheme asset, so themes can ship without touching gameplay code.
    /// </summary>
    [CreateAssetMenu(fileName = "BoardTheme", menuName = "Prism Blocks/Board Theme")]
    public sealed class BoardTheme : ScriptableObject
    {
        [Header("Sprites")]
        [SerializeField] private Sprite blockSprite;
        [SerializeField] private Sprite cellSprite;
        [SerializeField] private Sprite panelSprite;
        [Tooltip("Soft 9-sliced glow used behind the Prism meter.")]
        [SerializeField] private Sprite glowSprite;
        [Tooltip("Horizontal soft beam used for the Refraction flash.")]
        [SerializeField] private Sprite beamSprite;
        [Tooltip("Horizontal 7-color gradient used for the Prism meter fill.")]
        [SerializeField] private Sprite rainbowSprite;
        [Tooltip("Small square used by UI particles.")]
        [SerializeField] private Sprite particleSprite;

        [Header("Surfaces")]
        [SerializeField] private Color backgroundColor = new Color32(0xE9, 0xEC, 0xF2, 0xFF);
        [SerializeField] private Color boardColor = new Color32(0x25, 0x29, 0x34, 0xFF);
        [SerializeField] private Color emptyCellColor = new Color32(0x31, 0x36, 0x44, 0xFF);
        [SerializeField] private Color textColor = new Color32(0x2A, 0x2E, 0x3A, 0xFF);
        [SerializeField] private Color subtleTextColor = new Color32(0x7A, 0x80, 0x90, 0xFF);
        [SerializeField] private Color accentColor = new Color32(0x6C, 0x5C, 0xE7, 0xFF);
        [SerializeField] private Color pillColor = new Color32(0xDC, 0xE0, 0xE8, 0xFF);

        [Header("Blocks (palette index 1..N)")]
        [Tooltip("The seven 'prism' colors. Index 0 in this array is palette color 1.")]
        [SerializeField] private Color[] blockColors =
        {
            new Color32(0xF2, 0x4E, 0x5E, 0xFF), // Ruby
            new Color32(0xFF, 0x96, 0x2E, 0xFF), // Amber
            new Color32(0xFF, 0xCE, 0x3A, 0xFF), // Sun
            new Color32(0x4C, 0xCB, 0x6A, 0xFF), // Lime
            new Color32(0x22, 0xC1, 0xC3, 0xFF), // Teal
            new Color32(0x3B, 0x82, 0xF6, 0xFF), // Sky
            new Color32(0x9B, 0x5D, 0xE5, 0xFF), // Violet
        };

        [Header("Feedback")]
        [Range(0f, 1f)] [SerializeField] private float ghostAlpha = 0.42f;
        [Range(0f, 1f)] [SerializeField] private float unplaceablePieceAlpha = 0.35f;

        public Sprite BlockSprite => blockSprite;
        public Sprite CellSprite => cellSprite;
        public Sprite PanelSprite => panelSprite;
        public Sprite GlowSprite => glowSprite;
        public Sprite BeamSprite => beamSprite;
        public Sprite RainbowSprite => rainbowSprite;
        public Sprite ParticleSprite => particleSprite != null ? particleSprite : blockSprite;
        public Color BackgroundColor => backgroundColor;
        public Color BoardColor => boardColor;
        public Color EmptyCellColor => emptyCellColor;
        public Color TextColor => textColor;
        public Color SubtleTextColor => subtleTextColor;
        public Color AccentColor => accentColor;
        public Color PillColor => pillColor;
        public float GhostAlpha => ghostAlpha;
        public float UnplaceablePieceAlpha => unplaceablePieceAlpha;
        public int BlockColorCount => blockColors?.Length ?? 0;

        /// <summary>Palette lookup with 1-based index (0 is "empty" in the board model).</summary>
        public Color GetBlockColor(int paletteIndex)
        {
            if (blockColors == null || blockColors.Length == 0) return Color.white;
            int i = Mathf.Clamp(paletteIndex - 1, 0, blockColors.Length - 1);
            return blockColors[i];
        }

        /// <summary>Rainbow color for a board position, used by Spectrum line effects.</summary>
        public Color GetRainbowColor(int row, int col)
        {
            if (blockColors == null || blockColors.Length == 0) return Color.white;
            return blockColors[(row + col) % blockColors.Length];
        }

        public bool HasAllSprites =>
            blockSprite != null && cellSprite != null && panelSprite != null && glowSprite != null &&
            beamSprite != null && rainbowSprite != null && particleSprite != null;

        /// <summary>Used by the editor scene builder to assign generated sprites.</summary>
        public void SetSprites(Sprite block, Sprite cell, Sprite panel, Sprite glow, Sprite beam, Sprite rainbow, Sprite particle)
        {
            blockSprite = block;
            cellSprite = cell;
            panelSprite = panel;
            glowSprite = glow;
            beamSprite = beam;
            rainbowSprite = rainbow;
            particleSprite = particle;
        }
    }
}
