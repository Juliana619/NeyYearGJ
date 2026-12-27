using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class PictureFolder
    {
        private readonly DesktopUi ui;
        private readonly DesktopPictures pictures;
        private readonly Action<DesktopPicture> apply;
        private readonly Action focus;
        private readonly UnityEngine.UI.ScrollRect list;
        private readonly UnityEngine.UI.RawImage preview;
        private readonly TextMeshProUGUI title;
        private readonly TextMeshProUGUI currentWallpaper;
        private readonly GameObject empty;
        private readonly UnityEngine.UI.Button applyButton;
        private readonly UnityEngine.UI.Button resetButton;
        private readonly Dictionary<DesktopPicture, UnityEngine.UI.Image> rows = new();
        private DesktopPicture selected;

        internal PictureFolder(RectTransform pane, DesktopUi ui, DesktopPictures pictures,
            Action<DesktopPicture> apply, Action focus)
        {
            this.ui = ui;
            this.pictures = pictures;
            this.apply = apply;
            this.focus = focus;
            selected = pictures.Wallpaper;

            ui.Label(pane, "SavedHeading", "Сохранённые", new Rect(14, 43, 171, 24), 15, Palette.Ink, true);
            RectTransform left = DesktopUi.Box(pane, "SavedPictures", 12, 72, 179, 348);
            list = ui.ScrollList(left);
            var prompt = ui.Label(list.viewport, "Empty", "Сохрани картинку из Puddle.",
                new Rect(9, 12, 134, 58), 14, Palette.Muted, alignment: TextAlignmentOptions.TopLeft);
            prompt.textWrappingMode = TextWrappingModes.Normal;
            empty = prompt.gameObject;

            RectTransform frame = DesktopUi.Box(pane, "Preview", 203, 46, 435, 247);
            ui.Frame(frame, Palette.Wallpaper, inset: true);
            preview = ui.Picture(frame, "Picture", new Rect(2, 2, 431, 243));
            title = ui.Label(pane, "PictureTitle", "", new Rect(203, 303, 435, 28), 19, Palette.Ink, true);
            title.overflowMode = TextOverflowModes.Ellipsis;

            applyButton = AddButton(pane, "SetWallpaper", "Сделать фоном", new Rect(203, 344, 191, 42),
                Palette.People, () => this.apply(selected));
            resetButton = AddButton(pane, "ResetWallpaper", "Вернуть зелёный фон", new Rect(404, 344, 234, 42),
                Palette.Empty, () => this.apply(null));
            currentWallpaper = ui.Label(pane, "CurrentWallpaper", "", new Rect(203, 392, 435, 25), 14, Palette.Muted);
            currentWallpaper.overflowMode = TextOverflowModes.Ellipsis;
            Refresh();
        }

        private UnityEngine.UI.Button AddButton(Transform parent, string name, string caption, Rect rect,
            Color fill, Action pressed)
        {
            RectTransform button = DesktopUi.Box(parent, name, rect.x, rect.y, rect.width, rect.height);
            var control = ui.Button(button, fill, pressed, out _);
            ui.Label(button, "Caption", caption, new Rect(4, 3, rect.width - 8, rect.height - 6),
                16, Palette.Ink, true, TextAlignmentOptions.Center);
            return control;
        }

        private void AddPicture(DesktopPicture picture)
        {
            RectTransform row = DesktopUi.ListRow(list, picture.Key, 103);
            ui.Button(row, Palette.Paper, () =>
            {
                selected = picture;
                focus();
                Refresh();
            }, out var face);
            var thumbnail = ui.Picture(row, "Thumbnail", new Rect(5, 5, 143, 75));
            DesktopUi.SetPicture(thumbnail, picture);
            var caption = ui.Label(row, "Caption", picture.Title, new Rect(5, 81, 143, 20), 13, Palette.Ink, true);
            caption.overflowMode = TextOverflowModes.Ellipsis;
            rows.Add(picture, face);
        }

        internal void Refresh()
        {
            foreach (DesktopPicture picture in pictures.Saved)
            {
                if (!rows.ContainsKey(picture))
                    AddPicture(picture);
            }

            if (selected == null && pictures.Saved.Count > 0)
                selected = pictures.Saved[0];
            foreach (var row in rows)
                row.Value.color = row.Key == selected ? Palette.People : Palette.Paper;

            empty.SetActive(pictures.Saved.Count == 0);
            DesktopUi.SetPicture(preview, selected);
            title.text = selected?.Title ?? "Зелёный фон";
            applyButton.interactable = selected != null && selected != pictures.Wallpaper;
            resetButton.interactable = pictures.Wallpaper != null;
            currentWallpaper.text = $"Текущий фон · {pictures.Wallpaper?.Title ?? "Зелёный"}";
        }
    }
}

