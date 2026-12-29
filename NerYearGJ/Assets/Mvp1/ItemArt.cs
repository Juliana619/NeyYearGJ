using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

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

    internal enum BoardIcon
    {
        Draw,
        Merge,
        Energy,
        Mood,
        Time
    }

    internal sealed class ItemArt
    {
        private const int TileSize = 24;
        private const int Columns = 8;
        private readonly Dictionary<Item, Sprite> sprites = new();
        private readonly Dictionary<BoardIcon, Sprite> boardIcons = new();
        private readonly List<Sprite> atlasSprites = new();

        internal ItemArt(ItemSpriteOverride[] overrides)
        {
            if (overrides != null)
            {
                foreach (ItemSpriteOverride entry in overrides)
                {
                    if (entry.Kind != Item.Empty && Enum.IsDefined(typeof(Item), entry.Kind) && entry.Sprite != null)
                        sprites[entry.Kind] = entry.Sprite;
                }
            }

            Texture2D items = Resources.Load<Texture2D>("Items/ItemIcons");
            if (items != null)
            {
                foreach (Item item in Enum.GetValues(typeof(Item)))
                {
                    if (item != Item.Empty && !sprites.ContainsKey(item))
                        sprites.Add(item, Slice(items, (int)item, item.ToString()));
                }
            }

            Texture2D board = Resources.Load<Texture2D>("Items/BoardIcons");
            if (board != null)
            {
                foreach (BoardIcon icon in Enum.GetValues(typeof(BoardIcon)))
                    boardIcons.Add(icon, Slice(board, (int)icon, icon.ToString()));
            }
        }

        internal Sprite Icon(BoardIcon icon)
        {
            boardIcons.TryGetValue(icon, out Sprite sprite);
            return sprite;
        }

        internal void Render(Image image, Item item)
        {
            sprites.TryGetValue(item, out Sprite sprite);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.enabled = sprite != null;
        }

        internal void Dispose()
        {
            foreach (Sprite sprite in atlasSprites)
                UnityEngine.Object.Destroy(sprite);
        }

        private Sprite Slice(Texture2D atlas, int index, string name)
        {
            int x = index % Columns * TileSize;
            int y = atlas.height - (index / Columns + 1) * TileSize;
            var sprite = Sprite.Create(atlas, new Rect(x, y, TileSize, TileSize), new Vector2(.5f, .5f),
                100, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            atlasSprites.Add(sprite);
            return sprite;
        }
    }
}
