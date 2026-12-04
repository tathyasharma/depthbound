using UnityEngine;

namespace Depthbound
{
    /// <summary>Runtime generated sprites (1 world unit each), so the project ships with no art files.</summary>
    public static class Shapes
    {
        const int Size = 32;
        static Sprite square, circle, diamond;

        public static Sprite Square => square != null ? square : (square = Make((u, v) => Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) <= 0.94f ? 1f : 0f));
        public static Sprite Circle => circle != null ? circle : (circle = Make((u, v) => Smooth(0.9f - Mathf.Sqrt(u * u + v * v))));
        public static Sprite Diamond => diamond != null ? diamond : (diamond = Make((u, v) => Smooth(0.9f - (Mathf.Abs(u) + Mathf.Abs(v)))));

        static float Smooth(float inside) => Mathf.Clamp01(inside * Size * 0.5f + 0.5f);

        static Sprite Make(System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = (x + 0.5f) / Size * 2f - 1f;
                    float v = (y + 0.5f) / Size * 2f - 1f;
                    px[y * Size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(u, v)) * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }
    }
}
