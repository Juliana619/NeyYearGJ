using UnityEngine;

namespace NewYearHustle
{
    internal sealed class GuideArrow
    {
        internal const float Width = 36;
        internal const float Height = 40;
        private readonly RectTransform bounds;
        private readonly RectTransform glyph;
        private Vector2 origin;

        internal GuideArrow(RectTransform parent, DesktopUi ui, string name)
        {
            bounds = DesktopUi.Box(parent, name, 0, 0, Width, Height);
            glyph = DesktopUi.Box(bounds, "Glyph", 0, 0, Width, Height);
            glyph.anchorMin = glyph.anchorMax = glyph.pivot = new Vector2(0.5f, 0.5f);
            glyph.anchoredPosition = Vector2.zero;
            Draw(ui, "Stem", new Rect(11, 0, 14, 24), Palette.Warning);
            Draw(ui, "StemLight", new Rect(14, 2, 8, 24), Palette.Gold);
            for (int step = 0; step < 5; step++)
            {
                int inset = step * 3;
                Draw(ui, "Outline", new Rect(2 + inset, 21 + step * 3, 32 - inset * 2, 3), Palette.Warning);
                Draw(ui, "Light", new Rect(4 + inset, 20 + step * 3, 28 - inset * 2, 3), Palette.Gold);
            }
            Hide();
        }

        internal bool IsVisible => bounds.gameObject.activeSelf;

        internal void Show(Vector2 topLeft, bool pointUp = false)
        {
            origin = new Vector2(topLeft.x, -topLeft.y);
            glyph.localRotation = pointUp ? Quaternion.Euler(0, 0, 180) : Quaternion.identity;
            bounds.gameObject.SetActive(true);
            Tick();
        }

        internal void Tick()
        {
            if (IsVisible)
                bounds.anchoredPosition = origin + Vector2.up * (4 + 4 * Mathf.Sin(Time.unscaledTime * 6));
        }

        internal void Hide() => bounds.gameObject.SetActive(false);

        private void Draw(DesktopUi ui, string name, Rect rect, Color color) =>
            ui.Panel(DesktopUi.Box(glyph, name, rect.x, rect.y, rect.width, rect.height), color);
    }
}
