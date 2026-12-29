using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NewYearHustle
{
    internal sealed class PuddleMessage
    {
        private const float Gap = 6;
        private const float TextTop = 34;
        private readonly DesktopUi ui;
        private readonly RectTransform surface;
        private readonly LayoutElement layout;
        private readonly TextMeshProUGUI authorName;
        private readonly TextMeshProUGUI contextLabel;
        private readonly string context;
        private readonly TextMeshProUGUI body;
        private readonly float left;
        private readonly float width;
        private readonly List<ReplyButton> replies = new();
        private RectTransform attachment;
        private TextMeshProUGUI attachmentCaption;
        private TextMeshProUGUI linkCaption;
        private TextMeshProUGUI replyCost;
        private Action<int> onReply;
        private int replyCount;
        private bool fullWidthReply;
        private bool layoutPending;

        private sealed class ReplyButton
        {
            internal RectTransform Bounds;
            internal TextMeshProUGUI Label;
        }

        internal RectTransform LinkBounds { get; private set; }
        internal RectTransform FirstReplyBounds => replyCount > 0 ? replies[0].Bounds : null;
        internal bool Read { get; private set; }
        internal bool ReadNeedsReply => Read && replyCount > 0;

        internal PuddleMessage(DesktopUi ui, ScrollRect feed, string author, string context, string text,
            PortraitArt portrait = default, Action openProfile = null, bool outgoing = false)
        {
            this.ui = ui;
            this.context = context;
            RectTransform row = DesktopUi.ListRow(feed, outgoing ? "OwnMessage" : "Message", 0);
            layout = row.GetComponent<LayoutElement>();
            float inset = outgoing ? 84 : 0;
            float surfaceWidth = feed.viewport.rect.width - 8 - inset;
            surface = DesktopUi.Box(row, "Card", inset, 0, surfaceWidth, 0);
            ui.Panel(surface, outgoing ? Palette.People : Palette.Paper);

            left = openProfile == null ? 12 : 62;
            width = surfaceWidth - left - 12;
            if (openProfile != null)
            {
                var avatar = new PuddlePortrait(ui, surface, "Avatar", new Rect(10, 9, 41, 41), openProfile);
                avatar.Set(author, portrait);
            }

            authorName = ui.ReadingLabel(surface, "Author", author, new Rect(left, 6, width, 25), 16, Palette.Ink, true);
            TruncateLine(authorName);
            contextLabel = ui.ReadingLabel(surface, "Context", context, new Rect(left, 7, width, 24), 12, Palette.Muted);
            TruncateLine(contextLabel);

            body = ui.ReadingLabel(surface, "Body", text, new Rect(left, TextTop, width, 0), 15,
                Palette.Ink, alignment: TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            Layout();
        }

        internal void Remove()
        {
            layout.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(layout.gameObject);
        }

        internal void SetText(string text)
        {
            body.text = text;
            Layout();
        }

        internal void SetReplies(string[] options, Action<int> selected, bool fullWidth = false, int minutes = 0)
        {
            onReply = selected;
            replyCount = options.Length;
            RefreshReadStatus();
            fullWidthReply = fullWidth && replyCount == 1;
            for (int i = 0; i < replyCount; i++)
            {
                if (i == replies.Count)
                {
                    int index = i;
                    RectTransform rect = DesktopUi.Box(surface, "Reply" + (index + 1), 0, 0, 0, 0);
                    ui.Button(rect, Palette.Empty, () => onReply?.Invoke(index), out _);
                    TextMeshProUGUI label = ui.ReadingLabel(rect, "Caption", "", new Rect(7, 3, 0, 0),
                        14, Palette.Ink, alignment: TextAlignmentOptions.Center);
                    label.textWrappingMode = TextWrappingModes.Normal;
                    replies.Add(new ReplyButton { Bounds = rect, Label = label });
                }

                replies[i].Bounds.gameObject.SetActive(true);
                replies[i].Label.text = options[i];
            }

            for (int i = replyCount; i < replies.Count; i++)
                replies[i].Bounds.gameObject.SetActive(false);

            if (minutes > 0 && replyCount > 0)
            {
                replyCost ??= ui.ReadingLabel(surface, "ReplyCost", "", Rect.zero, 13, Palette.Muted);
                replyCost.text = $"Ответ займёт {minutes} игровых минут";
                replyCost.gameObject.SetActive(true);
            }
            else if (replyCost != null)
            {
                replyCost.gameObject.SetActive(false);
            }

            Layout();
        }

        internal void SetRead(bool read)
        {
            if (Read == read)
                return;

            Read = read;
            RefreshReadStatus();
        }

        private void RefreshReadStatus()
        {
            contextLabel.text = ReadNeedsReply ? $"{context} · Ждёт ответа" : context;
            contextLabel.color = ReadNeedsReply ? Palette.Warning : Palette.Muted;
        }

        internal void SetLink(string url, Action open)
        {
            const float padding = 8;
            LinkBounds = DesktopUi.Box(surface, "DownloadLink", left, 0, width, 32);
            ui.Button(LinkBounds, Palette.Empty, open, out _);
            linkCaption = ui.ReadingLabel(LinkBounds, "Address", url,
                new Rect(padding, 2, width - 2 * padding, 28), 15, new Color32(28, 72, 152, 255));
            linkCaption.fontStyle = FontStyles.Underline;
            linkCaption.textWrappingMode = TextWrappingModes.Normal;
            Layout();
        }

        internal void SetIngredientPreview(Item item, ItemArt art)
        {
            float previewWidth = Mathf.Min(width, 232);
            attachment = DesktopUi.Box(surface, "IngredientPreview", left, 0, previewWidth, 67);
            ui.Frame(attachment, Palette.Empty, inset: true);
            var tile = DesktopUi.Box(attachment, "ItemTile", 7, 7, 53, 53);
            ui.Frame(tile, Palette.ItemColor(item));
            var image = ui.Panel(DesktopUi.Box(tile, "Icon", 7, 7, 39, 39), Color.white);
            art.Render(image, item);
            var name = ui.ReadingLabel(attachment, "Name", Shift.Name(item),
                new Rect(71, 8, previewWidth - 80, 51), 16, Palette.Ink, true);
            name.textWrappingMode = TextWrappingModes.Normal;
            Layout();
        }

        internal void SetAttachment(DesktopPicture picture, bool saved, Action open)
        {
            attachment = DesktopUi.Box(surface, "Attachment", left, 0, width, 86);
            ui.Button(attachment, Palette.Empty, open, out _);
            var thumbnail = ui.Picture(attachment, "Thumbnail", new Rect(6, 6, 131, 74));
            DesktopUi.SetPicture(thumbnail, picture);
            TruncateLine(ui.ReadingLabel(attachment, "Name", picture.Title, new Rect(148, 8, width - 157, 24),
                15, Palette.Ink, true));
            attachmentCaption = ui.ReadingLabel(attachment, "OpenCaption", "", new Rect(148, 42, width - 157, 28),
                14, Palette.Muted);
            SetSaved(saved);
            Layout();
        }

        internal void SetReaction(Texture2D texture)
        {
            attachment = DesktopUi.Box(surface, "Reaction", left, 0, 40, 40);
            float scale = 40f / Mathf.Max(texture.width, texture.height);
            float width = texture.width * scale;
            float height = texture.height * scale;
            ui.Picture(attachment, "Icon", new Rect((40 - width) / 2, (40 - height) / 2, width, height)).texture = texture;
            Layout();
        }

        internal void SetSaved(bool saved)
        {
            attachmentCaption.text = saved ? "Сохранено · Открыть" : "Открыть картинку";
        }

        internal void LayoutIfPending()
        {
            if (layoutPending)
                Layout();
        }

        private void Layout()
        {
            layoutPending = !surface.gameObject.activeInHierarchy;
            if (layoutPending)
                return;

            float nameWidth = Mathf.Min(width * 0.44f, Mathf.Ceil(authorName.GetPreferredValues(authorName.text).x) + 3);
            authorName.rectTransform.sizeDelta = new Vector2(nameWidth, 25);
            DesktopUi.Place(contextLabel.rectTransform, new Rect(left + nameWidth + 9, 7, width - nameWidth - 9, 24));

            float textHeight = string.IsNullOrEmpty(body.text) ? 0 : Measure(body, width);
            DesktopUi.Place(body.rectTransform, new Rect(left, TextTop, width, textHeight));
            float bottom = TextTop + textHeight;
            if (LinkBounds != null)
            {
                bottom += Gap;
                float height = Mathf.Max(32, Measure(linkCaption, linkCaption.rectTransform.rect.width) + 6);
                DesktopUi.Place(LinkBounds, new Rect(left, bottom, width, height));
                linkCaption.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height - 4);
                bottom += height;
            }

            if (attachment != null)
            {
                bottom += Gap;
                attachment.anchoredPosition = new Vector2(left, -bottom);
                bottom += attachment.sizeDelta.y;
            }

            if (replyCost != null && replyCost.gameObject.activeSelf)
            {
                bottom += Gap;
                DesktopUi.Place(replyCost.rectTransform, new Rect(left, bottom, width, 18));
                bottom += 18;
            }

            float columnWidth = fullWidthReply ? width : (width - Gap) / 2;
            for (int i = 0; i < replyCount; i += 2)
            {
                bottom += Gap;
                float height = Mathf.Max(34, Measure(replies[i].Label, columnWidth - 14) + 6);
                if (i + 1 < replyCount)
                    height = Mathf.Max(height, Measure(replies[i + 1].Label, columnWidth - 14) + 6);

                PlaceReply(replies[i], left, bottom, columnWidth, height);
                if (i + 1 < replyCount)
                    PlaceReply(replies[i + 1], left + columnWidth + Gap, bottom, columnWidth, height);
                bottom += height;
            }

            float rowHeight = Mathf.Max(60, bottom + 10);
            layout.preferredHeight = rowHeight;
            surface.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rowHeight);
        }

        private static void PlaceReply(ReplyButton reply, float x, float y, float width, float height)
        {
            DesktopUi.Place(reply.Bounds, new Rect(x, y, width, height));
            reply.Label.rectTransform.sizeDelta = new Vector2(width - 14, height - 6);
        }

        internal static void TruncateLine(TextMeshProUGUI label) =>
            label.overflowMode = label.font.HasCharacter('…', searchFallbacks: true)
                ? TextOverflowModes.Ellipsis
                : TextOverflowModes.Truncate;

        internal static float Measure(TextMeshProUGUI label, float width) =>
            Mathf.Ceil(label.GetPreferredValues(label.text, width, float.PositiveInfinity).y) + 3;
    }

    internal sealed class PuddlePortrait
    {
        private readonly RawImage image;
        private readonly TextMeshProUGUI initial;

        internal PuddlePortrait(DesktopUi ui, Transform parent, string name, Rect bounds, Action open = null)
        {
            RectTransform frame = DesktopUi.Box(parent, name, bounds.x, bounds.y, bounds.width, bounds.height);
            if (open != null)
                ui.Button(frame, Palette.People, open, out _);
            else
                ui.Frame(frame, Palette.People, inset: true);

            var face = new Rect(2, 2, bounds.width - 4, bounds.height - 4);
            image = ui.Picture(frame, "Portrait", face);
            initial = ui.ReadingLabel(frame, "Initial", "", face, bounds.height * 0.48f, Palette.Pine, true,
                TextAlignmentOptions.Center);
        }

        internal void Set(string name, PortraitArt portrait)
        {
            image.texture = portrait.Texture;
            image.uvRect = portrait.Uv;
            image.enabled = portrait.Texture != null;
            initial.gameObject.SetActive(!image.enabled);
            if (!image.enabled)
                initial.text = name.Substring(0, 1);
        }
    }
}
