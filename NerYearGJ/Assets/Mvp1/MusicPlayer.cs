using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NewYearHustle
{
    internal sealed class MusicPlayer
    {
        private const float Margin = 12;
        private const float TrackHeight = 34;

        private readonly DesktopUi ui;
        private readonly MusicPlaylist playlist;
        private readonly Action focus;
        private readonly TextMeshProUGUI title;
        private readonly TextMeshProUGUI artist;
        private readonly TextMeshProUGUI status;
        private readonly TextMeshProUGUI trackCount;
        private readonly TextMeshProUGUI playbackCaption;
        private readonly Button play;
        private readonly Button previous;
        private readonly Button next;
        private readonly ToggleView shuffle;
        private readonly ToggleView repeat;
        private readonly ToggleView[] tracks;

        internal MusicPlayer(RectTransform content, DesktopUi ui, MusicPlaylist playlist, Action focus)
        {
            this.ui = ui;
            this.playlist = playlist;
            this.focus = focus;
            float width = content.sizeDelta.x - Margin * 2;

            RectTransform display = DesktopUi.Box(content, "Display", Margin, 44, width, 80);
            ui.Frame(display, Palette.Pine, inset: true);
            title = ui.DisplayLabel(display, "TrackTitle", "", new Rect(10, 4, width - 20, 29),
                21, Palette.White, true);
            FitSingleLine(title, 15);
            artist = ui.DisplayLabel(display, "TrackArtist", "", new Rect(10, 32, width - 20, 20),
                16, Palette.People);
            FitSingleLine(artist, 12);
            status = ui.DisplayLabel(display, "Status", "", new Rect(10, 54, width - 86, 21),
                14, Palette.People);
            trackCount = ui.DisplayLabel(display, "TrackCount", "", new Rect(width - 67, 54, 57, 21),
                14, Palette.People, alignment: TextAlignmentOptions.MidlineRight);

            previous = AddButton(content, "Previous", "«", new Rect(Margin, 134, 62, 34),
                Palette.Empty, playlist.Previous, out _);
            play = AddButton(content, "PlayPause", "", new Rect(Margin + 70, 134, width - 140, 34),
                Palette.People, playlist.TogglePlayback, out playbackCaption);
            next = AddButton(content, "Next", "»", new Rect(Margin + width - 62, 134, 62, 34),
                Palette.Empty, playlist.Next, out _);

            float modeWidth = (width - 8) * 0.5f;
            shuffle = AddToggle(DesktopUi.Box(content, "Shuffle", Margin, 178, modeWidth, 34),
                modeWidth, 34, "Случайно", playlist.ToggleShuffle);
            repeat = AddToggle(DesktopUi.Box(content, "Repeat", Margin + modeWidth + 8, 178, modeWidth, 34),
                modeWidth, 34, "Повтор трека", playlist.ToggleRepeat);

            ui.DisplayLabel(content, "PlaylistHeading", "Плейлист", new Rect(Margin, 217, width, 22),
                17, Palette.Ink, true);
            const float listTop = 242;
            var list = ui.ScrollList(DesktopUi.Box(content, "Playlist", Margin, listTop, width,
                content.sizeDelta.y - listTop - Margin));
            list.content.GetComponent<VerticalLayoutGroup>().spacing = 3;
            float rowWidth = list.viewport.rect.width - 8;
            tracks = new ToggleView[playlist.TrackCount];
            for (int i = 0; i < tracks.Length; i++)
            {
                int index = i;
                RectTransform row = DesktopUi.ListRow(list, $"Track{i + 1}", TrackHeight);
                tracks[i] = AddToggle(row, rowWidth, TrackHeight, playlist.TitleAt(i),
                    () => playlist.ToggleTrack(index), playlist.ArtistAt(i), () => playlist.PlayTrack(index));
                FitSingleLine(tracks[i].Caption, 13);
            }

            playlist.Changed += Refresh;
            Refresh();
        }

        private Action FocusThen(Action action) => () =>
        {
            focus();
            action();
        };

        private Button AddButton(Transform parent, string name, string caption, Rect rect,
            Color fill, Action action, out TextMeshProUGUI label)
        {
            RectTransform bounds = DesktopUi.Box(parent, name, rect.x, rect.y, rect.width, rect.height);
            var button = ui.Button(bounds, fill, FocusThen(action), out _);
            label = ui.DisplayLabel(bounds, "Caption", caption, new Rect(4, 2, rect.width - 8, rect.height - 4),
                17, Palette.Ink, true, TextAlignmentOptions.Center);
            return button;
        }

        private ToggleView AddToggle(RectTransform bounds, float width, float height, string caption,
            Action action, string byline = "", Action playTrack = null)
        {
            ui.Button(bounds, Palette.Empty, FocusThen(playTrack ?? action), out var face);
            RectTransform check = DesktopUi.Box(bounds, "Checkbox", 11, (height - 17) * 0.5f, 17, 17);
            if (playTrack == null)
                ui.Frame(check, Palette.Paper, inset: true);
            else
                ui.Button(check, Palette.Paper, FocusThen(action), out _);
            var mark = ui.Panel(DesktopUi.Box(check, "Mark", 4, 4, 9, 9), Palette.Pine);

            bool hasArtist = !string.IsNullOrEmpty(byline);
            float textWidth = width - 45;
            var label = ui.DisplayLabel(bounds, "Caption", caption,
                new Rect(37, 2, textWidth, hasArtist ? 16 : height - 4), 16, Palette.Ink);
            if (hasArtist)
            {
                var credit = ui.DisplayLabel(bounds, "Artist", byline, new Rect(37, 17, textWidth, 15),
                    13, Palette.Muted);
                FitSingleLine(credit, 11);
            }

            return new ToggleView(face, mark.gameObject, label);
        }

        private static void FitSingleLine(TextMeshProUGUI label, float min)
        {
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = min;
            label.enableAutoSizing = true;
            label.overflowMode = TextOverflowModes.Truncate;
        }

        internal void Refresh()
        {
            int current = playlist.CurrentTrack;
            bool hasTrack = current >= 0;
            title.text = hasTrack ? playlist.TitleAt(current) : tracks.Length > 0 ? "Плейлист пуст" : "Нет треков";
            artist.text = hasTrack ? playlist.ArtistAt(current) : "";
            status.text = hasTrack ? (playlist.MusicEnabled ? "Играет" : "На паузе") : "";
            trackCount.text = hasTrack && playlist.IsIncluded(current)
                ? $"{playlist.CurrentNumber} / {playlist.IncludedCount}" : "";
            playbackCaption.text = playlist.MusicEnabled && hasTrack ? "Пауза" : "Играть";
            play.interactable = hasTrack;
            previous.interactable = playlist.CanGoBack;
            next.interactable = playlist.CanGoNext;

            shuffle.Set(playlist.Shuffle, playlist.Shuffle);
            repeat.Set(playlist.RepeatTrack, playlist.RepeatTrack);
            for (int i = 0; i < tracks.Length; i++)
                tracks[i].Set(playlist.IsIncluded(i), i == current);
        }

        private sealed class ToggleView
        {
            private readonly Image face;
            private readonly GameObject mark;

            internal TextMeshProUGUI Caption { get; }

            internal ToggleView(Image face, GameObject mark, TextMeshProUGUI caption)
            {
                this.face = face;
                this.mark = mark;
                Caption = caption;
            }

            internal void Set(bool isOn, bool highlighted)
            {
                face.color = highlighted ? Palette.People : isOn ? Palette.Paper : Palette.Empty;
                Caption.color = isOn ? Palette.Ink : Palette.Muted;
                mark.SetActive(isOn);
            }
        }
    }
}
