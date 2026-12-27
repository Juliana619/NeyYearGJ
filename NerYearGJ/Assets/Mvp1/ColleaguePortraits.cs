using System;
using UnityEngine;

namespace NewYearHustle
{
    internal readonly struct PortraitArt
    {
        internal PortraitArt(Texture2D texture, Rect uv)
        {
            Texture = texture;
            Uv = uv;
        }

        internal Texture2D Texture { get; }
        internal Rect Uv { get; }
    }

    internal sealed class ColleaguePortraits : IDisposable
    {
        private const int Columns = 4;
        private const int Rows = 3;
        private const int IconPixels = 12;
        private static readonly string[] Names =
        {
            "Семён", "Нина", "Даша", "Марина", "Тамара", "Анна", "Глеб", "Павел", "Ирина", "Вера", "Ася", "Марта"
        };

        private readonly Texture2D lena = Resources.Load<Texture2D>("Puddle/Lena");
        private readonly Texture2D sasha = Resources.Load<Texture2D>("Puddle/Sasha");
        private readonly Texture2D atlas = Resources.Load<Texture2D>("Puddle/Colleagues");
        private readonly Texture2D compactAtlas;

        internal ColleaguePortraits()
        {
            if (atlas == null)
                return;

            int width = Columns * IconPixels;
            int height = Rows * IconPixels;
            compactAtlas = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Nasana portraits",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = atlas.GetPixelBilinear((x + 0.5f) / width, (y + 0.5f) / height);
            compactAtlas.SetPixels(pixels);
            compactAtlas.Apply(false, true);
        }

        internal PortraitArt For(string name, bool compact = false)
        {
            if (name == "Лена" || name == "Саша")
                return new PortraitArt(name == "Лена" ? lena : sasha, new Rect(0, 0, 1, 1));

            int index = Array.IndexOf(Names, name);
            if (index < 0)
                return default;

            var uv = new Rect(index % Columns / (float)Columns, (Rows - 1 - index / Columns) / (float)Rows,
                1f / Columns, 1f / Rows);
            return new PortraitArt(compact ? compactAtlas : atlas, uv);
        }

        public void Dispose() => UnityEngine.Object.Destroy(compactAtlas);
    }
}
