using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class RoomSpeech
    {
        private static readonly Color Ink = new Color32(16, 15, 20, 255);
        private const float Margin = 15;
        private const float BelowFace = 24;
        private const float Cut = 6;
        private readonly RectTransform hud;
        private readonly RectTransform bounds;
        private readonly RectTransform fill;
        private readonly RectTransform middle;
        private readonly RectTransform center;
        private readonly RectTransform tail;
        private readonly TextMeshProUGUI caption;
        private int shownFrame;

        internal RoomSpeech(RectTransform hud, DesktopUi ui)
        {
            this.hud = hud;
            bounds = DesktopUi.Box(hud, "RoomSpeech", 0, 0, 0, 0);
            fill = DesktopUi.Box(bounds, "Fill", 0, 0, 0, 0);
            middle = DesktopUi.Box(bounds, "Middle", 0, 0, 0, 0);
            center = DesktopUi.Box(bounds, "Center", 0, 0, 0, 0);
            ui.Panel(fill, Ink);
            ui.Panel(middle, Ink);
            ui.Panel(center, Ink);

            tail = DesktopUi.Box(bounds, "Tail", 0, 0, 21, 12);
            for (int step = 0; step < 4; step++)
                ui.Panel(DesktopUi.Box(tail, "Step", 9 - step * 3, step * 3, 3 + step * 6, 3), Ink);

            caption = ui.ReadingLabel(bounds, "Text", "", Rect.zero, 18, Color.white);
            caption.textWrappingMode = TextWrappingModes.Normal;
            Hide();
        }

        internal bool IsVisible => bounds.gameObject.activeSelf;

        internal void Show(string message, Vector2 face)
        {
            caption.text = message;
            const float padding = 17;
            float width = Mathf.Clamp(Mathf.Ceil(caption.GetPreferredValues(message).x) + 2 * padding, 125, 390);
            float textWidth = width - 2 * padding;
            float height = Mathf.Ceil(caption.GetPreferredValues(message, textWidth, float.PositiveInfinity).y) + 26;
            bounds.sizeDelta = new Vector2(width, height);
            DesktopUi.Place(fill, new Rect(0, Cut, width, height - 2 * Cut));
            DesktopUi.Place(middle, new Rect(3, 3, width - 6, height - 6));
            DesktopUi.Place(center, new Rect(Cut, 0, width - 2 * Cut, height));
            DesktopUi.Place(caption.rectTransform, new Rect(padding, 10, textWidth, height - 20));
            shownFrame = Time.frameCount;
            bounds.SetAsLastSibling();
            bounds.gameObject.SetActive(true);
            Follow(face);
        }

        internal void Hide() => bounds.gameObject.SetActive(false);

        internal void DismissOnInput()
        {
            if (IsVisible && shownFrame < Time.frameCount)
                Hide();
        }

        internal void Follow(Vector2 face)
        {
            Vector2 size = bounds.sizeDelta;
            float x = Mathf.Clamp(face.x - 25, Margin, hud.rect.width - size.x - Margin);
            float y = Mathf.Clamp(face.y + BelowFace, 60, hud.rect.height - size.y - Margin);
            bounds.anchoredPosition = new Vector2(x, -y);
            float left = Mathf.Clamp(face.x - x - tail.rect.width / 2, Cut, size.x - Cut - tail.rect.width);
            tail.anchoredPosition = new Vector2(left, tail.rect.height);
        }
    }
}
