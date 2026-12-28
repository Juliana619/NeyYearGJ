using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class RoomSpeech
    {
        private const float Margin = 15;
        private const float Outline = 2;
        private const float FaceGap = 48;
        private const float TailSize = 17;
        private readonly RectTransform hud;
        private readonly RectTransform bounds;
        private readonly RectTransform fill;
        private readonly RectTransform tail;
        private readonly TextMeshProUGUI caption;
        private readonly RectTransform dismiss;

        internal RoomSpeech(RectTransform hud, DesktopUi ui)
        {
            this.hud = hud;
            dismiss = DesktopUi.Box(hud, "DismissRoomSpeech", 0, 0, hud.rect.width, hud.rect.height);
            ui.Button(dismiss, Color.clear, Hide, out var hit, bevel: false);
            hit.canvasRenderer.cullTransparentMesh = false;
            bounds = DesktopUi.Box(hud, "RoomSpeech", 0, 0, 0, 0);
            ui.Panel(bounds, Color.white);
            fill = DesktopUi.Box(bounds, "Fill", 0, 0, 0, 0);
            ui.Panel(fill, Color.black);

            tail = DesktopUi.Box(bounds, "Tail", 0, 0, TailSize, TailSize);
            tail.pivot = new Vector2(0.5f, 0.5f);
            tail.localRotation = Quaternion.Euler(0, 0, 45);
            ui.Panel(tail, Color.white);
            ui.Panel(DesktopUi.Box(tail, "Fill", Outline, Outline, TailSize - 2 * Outline, TailSize - 2 * Outline), Color.black);
            tail.SetAsFirstSibling();

            caption = ui.ReadingLabel(bounds, "Text", "", Rect.zero, 18, Color.white);
            caption.textWrappingMode = TextWrappingModes.Normal;
            Hide();
        }

        internal bool IsVisible => bounds.gameObject.activeSelf;

        internal void Show(string message, Vector2 face)
        {
            caption.text = message;
            const float padding = 15;
            float width = Mathf.Clamp(Mathf.Ceil(caption.GetPreferredValues(message).x) + 2 * padding, 125, 380);
            float textWidth = width - 2 * padding;
            float height = Mathf.Ceil(caption.GetPreferredValues(message, textWidth, float.PositiveInfinity).y) + 22;
            bounds.sizeDelta = new Vector2(width, height);
            DesktopUi.Place(fill, new Rect(Outline, Outline, width - 2 * Outline, height - 2 * Outline));
            DesktopUi.Place(caption.rectTransform, new Rect(padding, 10, textWidth, height - 20));
            dismiss.SetAsLastSibling();
            dismiss.gameObject.SetActive(true);
            bounds.SetAsLastSibling();
            bounds.gameObject.SetActive(true);
            Follow(face);
        }

        internal void Hide()
        {
            bounds.gameObject.SetActive(false);
            dismiss.gameObject.SetActive(false);
        }

        private void Follow(Vector2 face)
        {
            Vector2 size = bounds.sizeDelta;
            bool right = face.x + FaceGap + size.x <= hud.rect.width - Margin;
            float x = Mathf.Clamp(right ? face.x + FaceGap : face.x - FaceGap - size.x,
                Margin, hud.rect.width - size.x - Margin);
            float y = Mathf.Clamp(face.y - size.y / 2, 60, hud.rect.height - size.y - Margin);
            bounds.anchoredPosition = new Vector2(x, -y);
            tail.anchoredPosition = new Vector2(right ? 0 : size.x,
                -Mathf.Clamp(face.y - y, TailSize, size.y - TailSize));
        }
    }
}
