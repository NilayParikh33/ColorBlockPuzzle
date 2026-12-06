using System.IO;
using UnityEditor;
using UnityEngine;

namespace PrismBlocks.EditorTools
{
    /// <summary>
    /// Generates PRISM BLOCKS' original placeholder art as real PNG sprite assets:
    /// a grayscale beveled block (tinted per color at runtime), a rounded cell and a 9-sliced panel.
    /// Artists can later replace the PNGs in place — references in the BoardTheme stay valid.
    /// </summary>
    public static class ProceduralSpriteGenerator
    {
        public static Sprite CreateBlockSprite(string assetPath, int size = 128)
        {
            float radius = size * 0.16f;
            float bevel = size * 0.13f;
            Vector2 light = new Vector2(-0.6f, 0.8f).normalized; // from the top-left

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f);
                    float depth = -RoundedRectDistance(p, size * 0.5f, radius);
                    float alpha = Mathf.Clamp01(depth + 0.5f);

                    float shade;
                    if (depth < bevel)
                    {
                        // Gradient of the depth field points inward; lit edges face the light.
                        Vector2 g = new Vector2(
                            -RoundedRectDistance(p + Vector2.right, size * 0.5f, radius) + RoundedRectDistance(p - Vector2.right, size * 0.5f, radius),
                            -RoundedRectDistance(p + Vector2.up, size * 0.5f, radius) + RoundedRectDistance(p - Vector2.up, size * 0.5f, radius));
                        if (g.sqrMagnitude > 1e-6f) g.Normalize();
                        float facing = -Vector2.Dot(g, light);
                        float edge = 1f - Mathf.Clamp01(depth / bevel);
                        shade = 0.90f + facing * 0.34f * Mathf.SmoothStep(0f, 1f, 0.35f + edge * 0.65f);
                        if (depth < 1.6f) shade *= 0.88f; // crisp dark rim
                    }
                    else
                    {
                        // Face: soft vertical gradient plus a gentle gloss band near the top.
                        float v = (float)y / size;
                        shade = Mathf.Lerp(0.87f, 0.97f, v);
                        float gloss = Mathf.Exp(-Mathf.Pow((v - 0.74f) / 0.09f, 2f)) * 0.05f;
                        shade += gloss;
                    }

                    byte s = (byte)Mathf.RoundToInt(Mathf.Clamp01(shade) * 255f);
                    pixels[y * size + x] = new Color32(s, s, s, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            return WriteSprite(assetPath, size, pixels, Vector4.zero);
        }

        /// <summary>White rounded rectangle. Use border > 0 for a 9-sliced panel.</summary>
        public static Sprite CreateRoundedSprite(string assetPath, int size, float radius, int border)
        {
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f);
                    float alpha = Mathf.Clamp01(-RoundedRectDistance(p, size * 0.5f, radius) + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            return WriteSprite(assetPath, size, pixels, new Vector4(border, border, border, border));
        }

        /// <summary>Soft glow: a rounded rect whose alpha falls off smoothly outside its edge. 9-sliced.</summary>
        public static Sprite CreateGlowSprite(string assetPath, int size = 128, float radius = 30f, float falloff = 30f, int border = 60)
        {
            var pixels = new Color32[size * size];
            float half = size * 0.5f - falloff;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f);
                    float d = RoundedRectDistance(p, half, radius);
                    float a = d <= 0f ? 1f : Mathf.Exp(-(d * d) / (falloff * falloff * 0.25f));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            }
            return WriteSprite(assetPath, size, pixels, new Vector4(border, border, border, border));
        }

        /// <summary>Horizontal soft beam: white center fading to transparent left/right. Stretch it vertically.</summary>
        public static Sprite CreateBeamSprite(string assetPath, int width = 128, int height = 8)
        {
            var pixels = new Color32[width * height];
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width * 2f - 1f;
                byte a = (byte)Mathf.RoundToInt(Mathf.Exp(-u * u * 4f) * 255f);
                for (int y = 0; y < height; y++) pixels[y * width + x] = new Color32(255, 255, 255, a);
            }
            return WriteSprite(assetPath, width, height, pixels, Vector4.zero);
        }

        /// <summary>Horizontal gradient through the given colors (the Prism meter fill).</summary>
        public static Sprite CreateGradientSprite(string assetPath, Color[] colors, int width = 256, int height = 16)
        {
            var pixels = new Color32[width * height];
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)(width - 1) * (colors.Length - 1);
                int i = Mathf.Min(colors.Length - 2, Mathf.FloorToInt(u));
                Color c = Color.Lerp(colors[i], colors[i + 1], u - i);
                for (int y = 0; y < height; y++) pixels[y * width + x] = c;
            }
            return WriteSprite(assetPath, width, height, pixels, Vector4.zero);
        }

        /// <summary>Signed distance to a square rounded rect centered at the origin (negative = inside).</summary>
        private static float RoundedRectDistance(Vector2 p, float halfExtent, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - new Vector2(halfExtent - radius, halfExtent - radius);
            Vector2 outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
            return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        private static Sprite WriteSprite(string assetPath, int size, Color32[] pixels, Vector4 border) =>
            WriteSprite(assetPath, size, size, pixels, border);

        private static Sprite WriteSprite(string assetPath, int width, int height, Color32[] pixels, Vector4 border)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spriteBorder = border;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }
    }
}
