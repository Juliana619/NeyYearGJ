using System;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class MusicPlayer
    {
        private readonly DesktopUi ui;
        private readonly GameAudio audio;
        private readonly Action focus;
        private readonly TextMeshProUGUI title;
        private readonly TextMeshProUGUI status;
        private readonly TextMeshProUGUI trackCount;
        private readonly TextMeshProUGUI playbackCaption;
        private readonly UnityEngine.UI.Button play;
        private readonly UnityEngine.UI.Button previous;
        private readonly UnityEngine.UI.Button next;

        internal MusicPlayer(RectTransform content, DesktopUi ui, GameAudio audio, Action focus)
        {
            this.ui = ui;
            this.audio = audio;
            this.focus = focus;
            float width = content.sizeDelta.x;

            RectTransform display = DesktopUi.Box(content, "Display", 12, 46, width - 24, 70);
            ui.Frame(display, Palette.Pine, inset: true);
            title = ui.DisplayLabel(display, "TrackTitle", "", new Rect(10, 5, width - 44, 32),
                20, Palette.White, true);
            title.overflowMode = TextOverflowModes.Ellipsis;
            status = ui.DisplayLabel(display, "Status", "", new Rect(10, 40, width - 114, 22),
                14, Palette.People);
            trackCount = ui.DisplayLabel(display, "TrackCount", "", new Rect(width - 91, 40, 55, 22),
                14, Palette.People, alignment: TextAlignmentOptions.MidlineRight);

            previous = AddButton(content, "Previous", "«", new Rect(12, 130, 62, 37),
                Palette.Empty, () => audio.StepTrack(-1), out _);
            play = AddButton(content, "PlayPause", "", new Rect(82, 130, width - 164, 37),
                Palette.People, audio.ToggleMusic, out playbackCaption);
            next = AddButton(content, "Next", "»", new Rect(width - 74, 130, 62, 37),
                Palette.Empty, () => audio.StepTrack(1), out _);

            Refresh();
        }

        private UnityEngine.UI.Button AddButton(Transform parent, string name, string caption, Rect rect,
            Color fill, Action action, out TextMeshProUGUI label)
        {
            RectTransform bounds = DesktopUi.Box(parent, name, rect.x, rect.y, rect.width, rect.height);
            var button = ui.Button(bounds, fill, () =>
            {
                focus();
                audio.PlayClick();
                action();
                Refresh();
            }, out _);
            label = ui.DisplayLabel(bounds, "Caption", caption, new Rect(4, 2, rect.width - 8, rect.height - 4),
                17, Palette.Ink, true, TextAlignmentOptions.Center);
            return button;
        }

        internal void Refresh()
        {
            bool hasTrack = audio.TrackCount > 0;
            title.text = hasTrack ? audio.TrackTitle : "Нет треков";
            status.text = hasTrack ? (audio.MusicEnabled ? "Играет" : "На паузе") : "";
            trackCount.text = hasTrack ? $"{audio.TrackNumber} / {audio.TrackCount}" : "";
            playbackCaption.text = audio.MusicEnabled && hasTrack ? "Пауза" : "Играть";
            play.interactable = hasTrack;
            previous.interactable = next.interactable = audio.TrackCount > 1;
        }
    }
}

