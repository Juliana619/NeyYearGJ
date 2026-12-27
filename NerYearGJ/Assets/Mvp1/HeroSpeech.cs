using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class HeroSpeech
    {
        internal const string Tired = "Что-то я устала работать... Да и настроения нет...";
        private readonly RectTransform bounds;
        private readonly TextMeshProUGUI caption;
        private float hideAt;

        internal HeroSpeech(RectTransform parent, DesktopUi ui, Rect place)
        {
            bounds = DesktopUi.Box(parent, "HeroSpeech", place.x, place.y, place.width, place.height);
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

            ui.Panel(DesktopUi.Box(bounds, "Tail", 75, 38, 12, 12), Palette.Paper);
            ui.Panel(DesktopUi.Box(bounds, "TailStep", 70, 41, 5, 6), Palette.Paper);
            var bubble = DesktopUi.Box(bounds, "Bubble", 85, 0, place.width - 85, place.height);
            ui.Frame(bubble, Palette.Paper);
            caption = ui.ReadingLabel(bubble, "Text", "", new Rect(13, 7, place.width - 111, place.height - 14),
                16, Palette.Ink);
            caption.textWrappingMode = TextWrappingModes.Normal;
            Hide();
        }

        internal void Show(string message, float seconds = 4)
        {
            caption.text = message;
            hideAt = seconds > 0 ? Time.unscaledTime + seconds : float.PositiveInfinity;
            bounds.SetAsLastSibling();
            bounds.gameObject.SetActive(true);
        }

        internal void Tick()
        {
            if (bounds.gameObject.activeSelf && Time.unscaledTime >= hideAt)
                Hide();
        }

        internal bool IsShowing(string message) => bounds.gameObject.activeSelf && caption.text == message;

        internal void Hide() => bounds.gameObject.SetActive(false);
    }
}
