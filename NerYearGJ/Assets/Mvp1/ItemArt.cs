using System;
using System.Collections.Generic;
using UnityEngine;

namespace NewYearHustle
{
    [Serializable]
    internal struct ItemSpriteOverride
    {
        [SerializeField] private Item item;
        [SerializeField] private Sprite sprite;

        internal Item Kind => item;
        internal Sprite Sprite => sprite;
    }

    internal sealed class ItemArt
    {
        private readonly Sprite[] sprites = new Sprite[Enum.GetValues(typeof(Item)).Length];
        private readonly List<Sprite> placeholders = new List<Sprite>();

        internal ItemArt(ItemSpriteOverride[] overrides)
        {
            if (overrides != null)
            {
                foreach (ItemSpriteOverride entry in overrides)
                {
                    int index = (int)entry.Kind;
                    if (index > 0 && index < sprites.Length && entry.Sprite != null)
                        sprites[index] = entry.Sprite;
                }
            }

            for (int i = 1; i < sprites.Length; i++)
            {
                if (sprites[i] != null)
                    continue;

                sprites[i] = CreatePlaceholder((Item)i);
                placeholders.Add(sprites[i]);
            }
        }

        internal void Render(UnityEngine.UI.Image image, Item item)
        {
            image.sprite = sprites[(int)item];
            image.preserveAspect = true;
            image.enabled = image.sprite != null;
        }

        internal void Dispose()
        {
            foreach (Sprite sprite in placeholders)
            {
                UnityEngine.Object.Destroy(sprite.texture);
                UnityEngine.Object.Destroy(sprite);
            }
        }

        private static Sprite CreatePlaceholder(Item item)
        {
            var (pattern, accent) = item switch
            {
                Item.Person => ("00111100/00122100/00122100/00011000/01111110/01222210/01022010/00011000", Palette.People),
                Item.Wax => ("01111100/01222210/11222211/12222221/12222221/12222221/12222221/11111111", Palette.Material),
                Item.Glass => ("11111111/13233331/13233331/01233310/00111100/00011000/00011000/00111100", Palette.Phenomenon),
                Item.Snow => ("00300300/00100100/00011000/31111113/00111100/00011000/00100100/00300300", Palette.Phenomenon),
                Item.Fire => ("00010000/00121000/00122010/01122010/01222110/12232221/12333221/01111110", Palette.Gold),
                Item.Snowman => ("00111100/00133100/00131100/00133100/01111110/13333331/13313331/01111110", Palette.Phenomenon),
                Item.Candle => ("00010000/00121000/00010000/00111100/00133100/00133100/00133100/00111100", Palette.Gold),
                Item.Lantern => ("00111100/00100100/01111110/11222211/12233221/12233221/11222211/01111110", Palette.Gold),
                Item.Metal => ("00000000/00000000/00111100/01222210/12233321/12222221/11111111/00000000", Palette.Edge),
                Item.Plant => ("00000000/01100110/01211210/00122100/00011000/00011000/01111110/00000000", Palette.Wallpaper),
                Item.Sugar => ("00000000/00000000/00011000/00133100/01333310/13323331/11111111/00000000", Palette.Material),
                Item.MythicalCreature => ("00000000/01000010/01211210/00133100/01322310/01233210/00122100/00011000", Palette.Product),
                Item.TinSoldier => ("00011000/00122100/00033000/00111100/01222210/01222210/00011000/00010000", Palette.Warning),
                Item.SugaredCranberries => ("00000000/00011000/01123100/13222210/12223221/01322221/00111110/00000000",
                    (Color)new Color32(183, 70, 91, 255)),
                Item.FireBreathingDragon => ("00000010/10000121/12101110/12212331/01222110/00122212/00012211/00111100",
                    Palette.Wallpaper),
                _ => ("00000000/00111100/01222210/01233210/01233210/01222210/00111100/00000000", Palette.Product)
            };
            string[] rows = pattern.Split('/');
            int size = rows.Length;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = item + " placeholder",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    pixels[(size - y - 1) * size + x] = rows[y][x] switch
                    {
                        '1' => Palette.Ink,
                        '2' => accent,
                        '3' => Palette.White,
                        _ => Color.clear
                    };
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100,
                0, SpriteMeshType.FullRect);
        }
    }
}
