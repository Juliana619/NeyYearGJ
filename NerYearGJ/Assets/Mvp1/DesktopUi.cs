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
        internal static readonly Color Wallpaper = new Color32(68, 109, 91, 255);
        internal static readonly Color InactiveTitle = new Color32(83, 112, 98, 255);
        internal static readonly Color Desktop = new Color32(220, 232, 223, 255);
        internal static readonly Color Paper = new Color32(248, 248, 239, 255);
        internal static readonly Color White = new Color32(255, 255, 250, 255);
        internal static readonly Color Line = new Color32(200, 215, 203, 255);
        internal static readonly Color Edge = new Color32(86, 109, 94, 255);
        internal static readonly Color Empty = new Color32(234, 241, 232, 255);
        internal static readonly Color Muted = new Color32(70, 93, 82, 255);
        internal static readonly Color Gold = new Color32(251, 199, 110, 255);
        internal static readonly Color Warm = new Color32(254, 226, 190, 255);
        internal static readonly Color Warning = new Color32(136, 58, 32, 255);
        internal static readonly Color Overdue = new Color32(248, 219, 211, 255);
        internal static readonly Color People = new Color32(208, 232, 195, 255);
        internal static readonly Color Material = new Color32(248, 227, 181, 255);
        internal static readonly Color Phenomenon = new Color32(207, 231, 240, 255);
        internal static readonly Color Product = new Color32(230, 222, 243, 255);
        internal static readonly Color Scrim = new Color32(16, 36, 29, 185);

        internal static Color ItemColor(Item item) => item switch
        {
            Item.Empty => Empty,
            Item.Person or Item.Plant or Item.MythicalCreature or Item.Cat or Item.Bird => People,
            Item.Wax or Item.Glass or Item.Metal or Item.Sugar or Item.Paper or Item.Fabric or Item.Dough
                or Item.CocoaPowder => Material,
            Item.Snow or Item.Fire or Item.Bubbles or Item.Electricity => Phenomenon,
            _ => Product
        };
    }

    internal sealed class DesktopUi
    {
        private readonly TMP_FontAsset font;
        private readonly TMP_FontAsset displayFont;
        private readonly TMP_FontAsset readingFont;
        private readonly Action playClick;

        internal DesktopUi(TMP_FontAsset font, TMP_FontAsset displayFont, TMP_FontAsset readingFont, Action playClick)
        {
            this.font = font;
            this.displayFont = displayFont != null ? displayFont : font;
            this.readingFont = readingFont != null ? readingFont : font;
            this.playClick = playClick;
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

        internal UnityEngine.UI.Image Panel(RectTransform rect, Color color, bool input = false)
        {
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = input;
            return image;
        }

        internal UnityEngine.UI.Image Frame(RectTransform rect, Color color, bool input = false, bool inset = false)
        {
            var image = Panel(rect, color, input);
            Color upper = inset ? Palette.Edge : Palette.White;
            Color lower = inset ? Palette.White : Palette.Edge;
            const float edge = 2;
            Border(rect, "TopEdge", upper, new Vector2(0, 1), Vector2.one, new Vector2(0, -edge), Vector2.zero);
            Border(rect, "LeftEdge", upper, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(edge, 0));
            Border(rect, "BottomEdge", lower, Vector2.zero, new Vector2(1, 0), new Vector2(edge, 0), new Vector2(0, edge));
            Border(rect, "RightEdge", lower, new Vector2(1, 0), Vector2.one, new Vector2(-edge, edge), new Vector2(0, -edge));
            return image;
        }

        private void Border(RectTransform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform edge = Box(parent, name, 0, 0, 0, 0);
            edge.anchorMin = anchorMin;
            edge.anchorMax = anchorMax;
            edge.offsetMin = offsetMin;
            edge.offsetMax = offsetMax;
            Panel(edge, color);
        }

        internal static void Place(RectTransform rect, Rect bounds)
        {
            rect.anchoredPosition = new Vector2(bounds.x, -bounds.y);
            rect.sizeDelta = bounds.size;
        }

        internal TextMeshProUGUI Label(Transform parent, string name, string text, Rect bounds, float size,
            Color color, bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
            => CreateLabel(font, parent, name, text, bounds, size, color, bold, alignment);

        internal TextMeshProUGUI DisplayLabel(Transform parent, string name, string text, Rect bounds, float size,
            Color color, bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
            => CreateLabel(displayFont, parent, name, text, bounds, size, color, bold, alignment);

        internal TextMeshProUGUI ReadingLabel(Transform parent, string name, string text, Rect bounds, float size,
            Color color, bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
            => CreateLabel(readingFont, parent, name, text, bounds, size, color, bold, alignment);

        private static TextMeshProUGUI CreateLabel(TMP_FontAsset asset, Transform parent, string name, string text,
            Rect bounds, float size, Color color, bool bold, TextAlignmentOptions alignment)
        {
            RectTransform rect = Box(parent, name, bounds.x, bounds.y, bounds.width, bounds.height);
            rect.gameObject.SetActive(false);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = asset;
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

        internal UnityEngine.UI.RawImage Picture(Transform parent, string name, Rect bounds)
        {
            RectTransform rect = Box(parent, name, bounds.x, bounds.y, bounds.width, bounds.height);
            var picture = rect.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            picture.raycastTarget = false;
            return picture;
        }

        internal static void SetPicture(UnityEngine.UI.RawImage image, DesktopPicture picture)
        {
            Texture2D texture = picture?.GetTexture();
            image.texture = texture;
            image.enabled = texture != null;
            if (texture == null)
                return;

            Rect bounds = image.rectTransform.rect;
            float frameAspect = bounds.width / bounds.height;
            float pictureAspect = (float)texture.width / texture.height;
            float width = Mathf.Min(1, frameAspect / pictureAspect);
            float height = Mathf.Min(1, pictureAspect / frameAspect);
            image.uvRect = new Rect((1 - width) / 2, (1 - height) / 2, width, height);
        }

        internal UnityEngine.UI.ScrollRect ScrollList(RectTransform bounds)
        {
            Frame(bounds, Palette.Empty, inset: true);
            float width = bounds.rect.width;
            float height = bounds.rect.height;
            var viewport = Box(bounds, "Viewport", 2, 2, width - 18, height - 4);
            Panel(viewport, Palette.Empty, input: true);
            viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();

            var content = Box(viewport, "Content", 0, 0, 0, 0);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.spacing = 5;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit =
                UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            var track = Box(bounds, "Scrollbar", width - 16, 2, 14, height - 4);
            Frame(track, Palette.Line, input: true, inset: true);
            var sliding = Box(track, "SlidingArea", 2, 2, 10, height - 8);
            var thumb = Box(sliding, "Thumb", 0, 0, 0, 0);
            var face = Frame(thumb, Palette.People, input: true);
            var scrollbar = track.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
            scrollbar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = thumb;
            scrollbar.targetGraphic = face;
            scrollbar.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };

            var scroll = bounds.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scroll.inertia = false;
            scroll.scrollSensitivity = 30;
            scroll.verticalScrollbar = scrollbar;
            return scroll;
        }

        internal static RectTransform ListRow(UnityEngine.UI.ScrollRect list, string name, float height)
        {
            var row = Box(list.content, name, 0, 0, 0, height);
            row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = height;
            return row;
        }

        internal UnityEngine.UI.Button Button(RectTransform rect, Color color, Action pressed, out UnityEngine.UI.Image image,
            bool bevel = true, bool clickSound = true)
        {
            image = bevel ? Frame(rect, color, input: true) : Panel(rect, color, input: true);
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color32(242, 249, 242, 255);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color32(204, 220, 208, 255);
            colors.disabledColor = new Color32(205, 215, 210, 255);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                if (clickSound)
                    playClick();
                pressed();
            });
            return button;
        }
    }
}
