using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class RoomSpeech
    {
        private static readonly Color Ink = new Color32(80, 51, 35, 255);
        private const float Margin = 15;
        private const float HudClearance = 56;
        private const float HeadGap = 14;
        private readonly RectTransform hud;
        private readonly RectTransform bounds;
        private readonly RoomSpeechPlate plate;
        private readonly TextMeshProUGUI caption;
        private int shownFrame;

        internal RoomSpeech(RectTransform hud, DesktopUi ui)
        {
            this.hud = hud;
            bounds = DesktopUi.Box(hud, "RoomSpeech", 0, 0, 0, 0);
            plate = bounds.gameObject.AddComponent<RoomSpeechPlate>();
            plate.raycastTarget = false;
            caption = ui.ReadingLabel(bounds, "Text", "", Rect.zero, 18, Ink, true, TextAlignmentOptions.Center);
            caption.textWrappingMode = TextWrappingModes.Normal;
            Hide();
        }

        internal bool IsVisible => bounds.gameObject.activeSelf;

        internal void Show(string message, Vector2 head)
        {
            bounds.gameObject.SetActive(true);
            caption.text = message;
            const float padding = 18;
            float preferred = caption.GetPreferredValues(message, float.PositiveInfinity, float.PositiveInfinity).x;
            float width = Mathf.Clamp(Mathf.Ceil(preferred) + 2 * padding, 155, 410);
            float textWidth = width - 2 * padding;
            float height = Mathf.Ceil(caption.GetPreferredValues(message, textWidth, float.PositiveInfinity).y) + 26;
            bounds.sizeDelta = new Vector2(width, height);
            DesktopUi.Place(caption.rectTransform, new Rect(padding, 10, textWidth, height - 20));
            shownFrame = Time.frameCount;
            bounds.SetAsLastSibling();
            Follow(head);
        }

        internal void Hide() => bounds.gameObject.SetActive(false);

        internal bool DismissOnInput()
        {
            if (!IsVisible || Time.frameCount <= shownFrame)
                return false;

            Hide();
            return true;
        }

        internal void Follow(Vector2 head)
        {
            Vector2 size = bounds.sizeDelta;
            float x = head.x - 55;
            float y = head.y - HeadGap - RoomSpeechPlate.TailLength - size.y;
            if (y < HudClearance)
            {
                const float sideGap = 48;
                x = head.x + sideGap + size.x <= hud.rect.width - Margin
                    ? head.x + sideGap
                    : head.x - sideGap - size.x;
                y = head.y - size.y * 0.75f - RoomSpeechPlate.TailLength;
            }

            x = Mathf.Clamp(x, Margin, hud.rect.width - size.x - Margin);
            y = Mathf.Clamp(y, HudClearance, hud.rect.height - size.y - RoomSpeechPlate.TailLength - Margin);
            bounds.anchoredPosition = new Vector2(x, -y);

            float aim = head.x - x;
            float tailX = Mathf.Clamp(aim + 5, 25, size.x - 25);
            plate.SetTail(tailX, Mathf.Clamp(aim - tailX, -9, 9));
        }
    }
}
