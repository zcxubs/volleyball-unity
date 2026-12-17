using UnityEngine;

namespace Volleyball.Court
{
    // Tekstur yang dibuat lewat kode, jadi tidak butuh file gambar.
    public static class ProceduralTextures
    {
        // Lantai papan kayu. Papan memanjang searah sumbu v (Z di lantai).
        public static Texture2D Planks(Color32 baseColor, int planks, int size, int seed)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color32[size * size];

            int plankWidth = size / planks;
            var rng = new System.Random(seed);
            var tone = new float[planks];
            var offset = new float[planks];
            var joint = new int[planks];
            for (int i = 0; i < planks; i++)
            {
                tone[i] = 0.90f + (float)rng.NextDouble() * 0.18f;
                offset[i] = (float)rng.NextDouble() * 100f;
                joint[i] = rng.Next(size / 4, size - size / 4);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int p = Mathf.Min(x / plankWidth, planks - 1);
                    int lx = x - p * plankWidth;

                    float grain = Mathf.PerlinNoise(lx * 0.30f + offset[p], y * 0.020f + offset[p]);
                    float fine = Mathf.PerlinNoise(lx * 1.60f + offset[p] * 0.5f, y * 0.090f);
                    float t = tone[p] * (0.92f + 0.12f * grain + 0.04f * fine);

                    if (lx < 1 || lx >= plankWidth - 1)
                        t *= 0.70f;
                    if (Mathf.Abs(y - joint[p]) < 1)
                        t *= 0.78f;

                    pixels[y * size + x] = new Color32(
                        (byte)Mathf.Clamp(baseColor.r * t, 0f, 255f),
                        (byte)Mathf.Clamp(baseColor.g * t, 0f, 255f),
                        (byte)Mathf.Clamp(baseColor.b * t, 0f, 255f),
                        255);
                }
            }

            tex.SetPixels32(pixels);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 8;
            tex.Apply(true);
            return tex;
        }

        // Bola voli: 6 panel melengkung kuning, biru, putih dengan garis jahitan.
        public static Texture2D Ball()
        {
            const int w = 512;
            const int h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            var pixels = new Color32[w * h];

            var yellow = new Color32(245, 205, 45, 255);
            var blue = new Color32(35, 85, 175, 255);
            var white = new Color32(240, 240, 240, 255);
            var seam = new Color32(40, 40, 45, 255);

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float uu = u * 6f + 0.55f * Mathf.Sin(v * Mathf.PI * 2f);
                    float frac = uu - Mathf.Floor(uu);
                    int panel = ((int)Mathf.Floor(uu) % 6 + 6) % 6;

                    Color32 c = panel % 3 == 0 ? yellow : (panel % 3 == 1 ? blue : white);
                    if (frac < 0.025f || frac > 0.975f)
                        c = seam;

                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 4;
            tex.Apply(true);
            return tex;
        }
    }
}
