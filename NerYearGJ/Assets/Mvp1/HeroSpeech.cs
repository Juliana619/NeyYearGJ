using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class HeroSpeech
    {
        internal const string Tired = "Что-то я устала работать, пора сделать перерыв";
        internal const string Exhausted = "Что-то я устала работать, да и настроения нет";
        private readonly RectTransform bounds;
        private readonly RectTransform bubble;
        private readonly float normalHeight;
        private readonly TextMeshProUGUI caption;
        private readonly GameObject advanceHint;
        private readonly Vector2 home;
        private float hideAt;
        private int shownFrame;

        internal HeroSpeech(RectTransform parent, DesktopUi ui, Rect place,
            string speaker = null, PortraitArt art = default, string objectName = null)
        {
            bounds = DesktopUi.Box(parent, objectName ?? (speaker == null ? "HeroSpeech" : "LenaSpeech"),
                place.x, place.y, place.width, place.height);
            home = bounds.anchoredPosition;
            normalHeight = place.height;
            if (speaker != null)
            {
                var portrait = new PuddlePortrait(ui, bounds, "SpeakerPortrait",
                    new Rect(0, (place.height - 70) / 2, 70, 70));
                portrait.Set(speaker, art);
            }
            else
            {
                var portrait = DesktopUi.Box(bounds, "HeroPortrait", 0, 9, 70, 70);
                ui.Frame(portrait, Palette.Product);
                var face = ui.Picture(portrait, "Head", new Rect(3, 3, 64, 64));
                face.texture = Resources.Load<Texture2D>("Room/Player");
                if (face.texture != null)
                {
                    float width = face.texture.width;
                    float height = face.texture.height;
                    face.uvRect = new Rect(1205 / width, 1 - 877 / height, 128 / width, 136 / height);
                }
            }

            bubble = DesktopUi.Box(bounds, "Bubble", 85, 0, place.width - 85, place.height);
            ui.Frame(bubble, Palette.Paper);
            var tail = DesktopUi.Box(bubble, "Tail", -12, place.height / 2 - 7, 14, 14);
            for (int step = 0; step < 4; step++)
            {
                float height = 2 + step * 4;
                ui.Panel(DesktopUi.Box(tail, "Step", step * 3, (14 - height) / 2,
                    step == 3 ? 5 : 3, height), Palette.Paper);
            }
            caption = ui.ReadingLabel(bubble, "Text", "", new Rect(13, 7, place.width - 111, place.height - 14),
                16, Palette.Ink);
            caption.textWrappingMode = TextWrappingModes.Normal;
            advanceHint = ui.ReadingLabel(bubble, "ContinueHint", "Нажми, чтобы продолжить",
                new Rect(13, place.height - 28, place.width - 111, 21), 13, Palette.Muted,
                alignment: TextAlignmentOptions.MidlineRight).gameObject;
            advanceHint.SetActive(false);
            Hide();
        }

        internal void Show(string message, float seconds = 4, bool advanceOnTap = false, bool richText = false,
            Vector2 offset = default)
        {
            bounds.gameObject.SetActive(true);
            caption.richText = richText;
            caption.text = message;
            float padding = advanceOnTap ? 36 : 14;
            float textHeight = caption.GetPreferredValues(message, caption.rectTransform.rect.width,
                float.PositiveInfinity).y;
            float height = Mathf.Max(normalHeight, Mathf.Ceil(textHeight) + padding + 4);
            bounds.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            bounds.anchoredPosition = home + offset + Vector2.up * (height - normalHeight);
            bubble.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            caption.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height - padding);
            ((RectTransform)advanceHint.transform).anchoredPosition = new Vector2(13, 28 - height);
            advanceHint.SetActive(advanceOnTap);

            shownFrame = Time.frameCount;
            hideAt = seconds > 0 ? Time.unscaledTime + seconds : float.PositiveInfinity;
            bounds.SetAsLastSibling();
        }

        internal bool IsVisible => bounds.gameObject.activeSelf;

        internal bool Covers(Vector3 point) => IsVisible && bounds.rect.Contains(bounds.InverseTransformPoint(point));

        internal void Tick()
        {
            if (IsVisible && Time.unscaledTime >= hideAt)
                Hide();
        }

        internal bool DismissOnInput()
        {
            if (!IsVisible || shownFrame == Time.frameCount)
                return false;

            Hide();
            return true;
        }

        internal bool IsShowing(string message) => IsVisible && caption.text == message;

        internal void Hide() => bounds.gameObject.SetActive(false);
    }
}
