using System;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal static class Palette
    {
        internal static readonly Color Ink = new Color32(23, 45, 37, 255);
        internal static readonly Color Pine = new Color32(26, 58, 46, 255);
        internal static readonly Color PineLight = new Color32(45, 81, 65, 255);
        internal static readonly Color Desktop = new Color32(220, 232, 223, 255);
        internal static readonly Color Paper = new Color32(248, 248, 239, 255);
        internal static readonly Color White = new Color32(255, 255, 250, 255);
        internal static readonly Color Line = new Color32(211, 224, 214, 255);
        internal static readonly Color Empty = new Color32(234, 241, 232, 255);
        internal static readonly Color Muted = new Color32(70, 93, 82, 255);
        internal static readonly Color SoftText = new Color32(192, 213, 198, 255);
        internal static readonly Color Gold = new Color32(251, 199, 110, 255);
        internal static readonly Color Warm = new Color32(254, 226, 190, 255);
        internal static readonly Color Warning = new Color32(136, 58, 32, 255);
        internal static readonly Color Overdue = new Color32(248, 219, 211, 255);
        internal static readonly Color People = new Color32(208, 232, 195, 255);
        internal static readonly Color Material = new Color32(248, 227, 181, 255);
        internal static readonly Color Phenomenon = new Color32(207, 231, 240, 255);
        internal static readonly Color Product = new Color32(230, 222, 243, 255);
        internal static readonly Color Scrim = new Color32(16, 36, 29, 215);

        internal static Color ItemColor(Item item) => item switch
        {
            Item.Empty => Empty,
            Item.Person => People,
            Item.Wax or Item.Glass => Material,
            Item.Snow or Item.Fire => Phenomenon,
            _ => Product
        };
    }

    internal sealed class DesktopUi
    {
        private readonly TMP_FontAsset font;
        private readonly Texture2D shape;
        private readonly Sprite rounded;

        internal DesktopUi(TMP_FontAsset font)
        {
            this.font = font;
            const int size = 32;
            const int radius = 10;

            shape = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Rounded desktop panel",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - radius));
                    float dy = Mathf.Max(0, Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - radius));
                    byte alpha = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(dx * dx + dy * dy)));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            shape.SetPixels32(pixels);
            shape.Apply(false, true);
            rounded = Sprite.Create(shape, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100,
                0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        internal static RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        internal UnityEngine.UI.Image Panel(RectTransform rect, Color color, bool input = false, bool corners = true)
        {
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = input;
            if (corners)
            {
                image.sprite = rounded;
                image.type = UnityEngine.UI.Image.Type.Sliced;
            }

            return image;
        }

        internal TextMeshProUGUI Label(Transform parent, string name, string text, Rect bounds, float size,
            Color color, bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            RectTransform rect = Box(parent, name, bounds.x, bounds.y, bounds.width, bounds.height);
            rect.gameObject.SetActive(false);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.richText = false;
            label.raycastTarget = false;
            label.text = text;
            rect.gameObject.SetActive(true);
            return label;
        }

        internal UnityEngine.UI.Button Button(RectTransform rect, Color color, Action pressed, out UnityEngine.UI.Image image)
        {
            image = Panel(rect, color, true);
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color32(240, 248, 242, 255);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color32(216, 228, 219, 255);
            colors.disabledColor = new Color32(205, 215, 210, 255);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(() => pressed());
            return button;
        }

        internal void Dispose()
        {
            UnityEngine.Object.Destroy(rounded);
            UnityEngine.Object.Destroy(shape);
        }
    }
}
