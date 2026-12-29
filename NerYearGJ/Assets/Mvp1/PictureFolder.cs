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

        internal void Reset()
        {
            foreach (var row in rows.Values)
            {
                row.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(row.gameObject);
            }

            rows.Clear();
            selected = null;
            list.StopMovement();
            list.content.anchoredPosition = Vector2.zero;
            Refresh();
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

    internal sealed class PictureViewer
    {
        private readonly DesktopPictures pictures;
        private readonly RectTransform frame;
        private readonly UnityEngine.UI.RawImage image;
        private readonly UnityEngine.UI.Button saveButton;
        private readonly TextMeshProUGUI saveCaption;
        private DesktopPicture current;

        internal PictureViewer(RectTransform workspace, DesktopUi ui, DesktopPictures pictures,
            Action focus, Action close, Action<DesktopPicture> save)
        {
            this.pictures = pictures;
            Window = new DesktopWindow(workspace, ui, "Просмотр картинки", new Rect(280, 20, 720, 580),
                focus, close, drawIcon: title => DesktopTaskbar.DrawProgramIcon(ui, title, WindowId.Pictures, 8, 6));
            frame = DesktopUi.Box(Window.Content, "PhotoFrame", 12, 45, 696, 464);
            ui.Frame(frame, Palette.Pine, inset: true);
            image = ui.Picture(frame, "Picture", Rect.zero);

            var controls = DesktopUi.Box(Window.Content, "SavePicture", 484, 522, 224, 42);
            saveButton = ui.Button(controls, Palette.People, () => save(current), out _, clickSound: false);
            saveCaption = ui.ReadingLabel(controls, "Caption", "Сохранить картинку", new Rect(4, 3, 216, 36),
                16, Palette.Ink, true, TextAlignmentOptions.Center);
            Close();
        }

        internal DesktopWindow Window { get; }

        internal void Open(DesktopPicture picture)
        {
            current = picture;
            Window.SetTitle(picture.Title);
            Texture2D texture = picture.GetTexture();
            image.texture = texture;
            image.enabled = texture != null;
            if (texture != null)
            {
                Vector2 frameSize = frame.rect.size;
                Vector2 available = frameSize - Vector2.one * 8;
                float scale = Mathf.Min(available.x / texture.width, available.y / texture.height);
                var size = new Vector2(texture.width, texture.height) * scale;
                DesktopUi.Place(image.rectTransform, new Rect((frameSize - size) / 2, size));
            }

            Window.SetState(WindowState.Open);
            Refresh();
        }

        internal void Refresh()
        {
            bool saved = pictures.IsSaved(current);
            saveButton.interactable = current != null && !saved;
            saveCaption.text = saved ? "Картинка сохранена" : "Сохранить картинку";
        }

        internal void Close()
        {
            Window.SetState(WindowState.Closed);
            current = null;
            image.texture = null;
        }
    }
}
