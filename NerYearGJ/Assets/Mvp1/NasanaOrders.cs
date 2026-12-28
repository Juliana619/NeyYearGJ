using System;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class NasanaOrders
    {
        internal const float DeliveryFeedbackSeconds = 0.85f;
        private const float ShakeDuration = 0.32f;
        private const float ArrivalSeconds = 1.7f;
        private const int ListWidth = 432;
        private const int ListHeight = 462;
        private const int ViewWidth = 408;
        private const int RowWidth = ViewWidth - 8;
        private const int InnerWidth = RowWidth - 4;
        private const int TextLeft = 52;
        private const int TitleWidth = InnerWidth - TextLeft - 92;
        private const int DescriptionWidth = InnerWidth - 24;
        private const int DescriptionTop = 13;
        private const int TagGap = 4;
        private static readonly Color DropHighlight = new Color32(221, 193, 244, 255);
        private static readonly Color[] TagColors = { Palette.People, Palette.Phenomenon, Palette.Material, Palette.Product };

        private enum Tab
        {
            Current,
            Completed,
            Author
        }

        private readonly OrderRow[] rows = new OrderRow[Shift.OrderCount];
        private readonly Action changed;
        private readonly ItemArt itemArt;
        private readonly ColleaguePortraits portraits;
        private readonly UnityEngine.UI.ScrollRect scroll;
        private readonly UnityEngine.UI.Scrollbar scrollbar;
        private readonly TextMeshProUGUI deliveryCount;
        private readonly TextMeshProUGUI paceGoal;
        private readonly TextMeshProUGUI emptyList;
        private readonly GameObject returnToResults;
        private readonly (UnityEngine.UI.Image Face, TextMeshProUGUI Caption) currentTab;
        private readonly (UnityEngine.UI.Image Face, TextMeshProUGUI Caption) completedTab;
        private readonly (UnityEngine.UI.Image Face, TextMeshProUGUI Caption) authorTab;
        private readonly RectTransform details;
        private readonly UnityEngine.UI.Image detailsFace;
        private readonly TextMeshProUGUI description;
        private readonly OrderHintLinks hintLinks;
        private readonly RectTransform clientDivider;
        private readonly TextMeshProUGUI client;
        private readonly RectTransform delivery;
        private readonly UnityEngine.UI.Image deliveredIcon;
        private readonly TextMeshProUGUI deliveredName;
        private readonly RectTransform hintGuide;
        private readonly RectTransform dropHint;
        private readonly UnityEngine.UI.Button submitButton;
        private readonly RectTransform deliveryFeedback;
        private readonly CanvasGroup deliveryAlpha;
        private float deliveryAt;
        private float deliveryTop;
        private int expandedOrder = -1;
        private int guidedOrder = -1;
        private Tab selectedTab;
        private string authorFilter;
        private bool layoutDirty = true;

        private sealed class OrderRow
        {
            internal Order Order { get; }
            internal OrderBrief Brief { get; }
            internal RectTransform Bounds;
            internal RectTransform Header;
            internal RectTransform Tags;
            internal RectTransform Divider;
            internal float HeaderHeight;
            internal RectTransform Visual;
            internal float ShakeUntil;
            internal bool WasAvailable;
            internal bool ArrivalPending;
            internal float ArrivalAt = -1;
            internal Color BaseFace;
            internal bool DropHovered;
            internal UnityEngine.UI.LayoutElement Layout;
            internal UnityEngine.UI.Image Face;
            internal TextMeshProUGUI Status;
            internal TextMeshProUGUI Deadline;
            internal TextMeshProUGUI Toggle;

            internal OrderRow(Order order)
            {
                Order = order;
                Brief = OrderBrief.For(order);
            }
        }

        internal NasanaOrders(RectTransform pane, DesktopUi ui, ItemArt itemArt, ColleaguePortraits portraits,
            Action changed, Action<int> submit,
            Action showResults)
        {
            this.changed = changed;
            this.itemArt = itemArt;
            this.portraits = portraits;
            ui.Label(pane, "Heading", "Мои задачи", new Rect(13, 39, 200, 30), 20, Palette.Ink, true);
            paceGoal = ui.Label(pane, "PaceGoal", "", new Rect(160, 42, 114, 25), 13, Palette.Muted,
                alignment: TextAlignmentOptions.MidlineRight);
            deliveryCount = ui.Label(pane, "Completed", "", new Rect(286, 42, 156, 25), 14, Palette.Muted,
                alignment: TextAlignmentOptions.MidlineRight);
            var results = DesktopUi.Box(pane, "ReturnToResults", 12, 576, 152, 32);
            ui.Button(results, Palette.People, showResults, out _);
            ui.Label(results, "Caption", "К итогам смены", new Rect(4, 2, 144, 28), 14,
                Palette.Ink, true, TextAlignmentOptions.Center);
            returnToResults = results.gameObject;

            var tabs = DesktopUi.Box(pane, "Tabs", 12, 73, ListWidth, 32);
            currentTab = BuildTab(tabs, ui, Tab.Current, "Текущие", 0, 112);
            completedTab = BuildTab(tabs, ui, Tab.Completed, "Выполненные", 116, 132);
            authorTab = BuildTab(tabs, ui, Tab.Author, "", 252, 180);
            var list = DesktopUi.Box(pane, "TaskList", 12, 109, ListWidth, ListHeight);
            ui.Frame(list, Palette.Empty, inset: true);
            var viewport = DesktopUi.Box(list, "Viewport", 2, 2, ViewWidth, ListHeight - 4);
            ui.Panel(viewport, Palette.Empty, input: true);
            viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();

            var content = DesktopUi.Box(viewport, "Content", 0, 0, 0, 0);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.spacing = 6;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            scrollbar = BuildScrollbar(list, ui);
            scroll = list.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scroll.inertia = false;
            scroll.scrollSensitivity = 32;
            scroll.verticalScrollbar = scrollbar;

            for (int i = 0; i < rows.Length; i++)
                rows[i] = BuildRow(content, ui, i);

            emptyList = ui.Label(viewport, "Empty", "", new Rect(18, 19, ViewWidth - 36, 27), 15,
                Palette.Muted, alignment: TextAlignmentOptions.Center);
            details = DesktopUi.Box(viewport, "ExpandedTask", 0, 0, InnerWidth, 0);
            detailsFace = ui.Panel(details, Palette.Paper);
            ui.Panel(DesktopUi.Box(details, "Divider", 10, 0, InnerWidth - 20, 1), Palette.Line);
            delivery = DesktopUi.Box(details, "Delivery", 12, DescriptionTop, DescriptionWidth, 52);
            ui.Frame(delivery, Palette.Empty, inset: true);
            var itemTile = DesktopUi.Box(delivery, "ItemTile", 8, 8, 36, 36);
            ui.Frame(itemTile, Palette.Product, inset: true);
            deliveredIcon = ui.Panel(DesktopUi.Box(itemTile, "Icon", 4, 4, 28, 28), Color.white);
            ui.Label(delivery, "Label", "прикрепленный объект", new Rect(54, 6, DescriptionWidth - 64, 17), 13, Palette.Muted);
            deliveredName = ui.Label(delivery, "ItemName", "", new Rect(54, 23, DescriptionWidth - 64, 22), 16, Palette.Ink, true);

            description = ui.ReadingLabel(details, "Description", "", new Rect(12, DescriptionTop, DescriptionWidth, 0), 16,
                Palette.Ink, alignment: TextAlignmentOptions.TopLeft);
            description.richText = true;
            description.textWrappingMode = TextWrappingModes.Normal;
            description.lineSpacing = 2;
            hintLinks = description.gameObject.AddComponent<OrderHintLinks>();
            hintLinks.Initialize(description, PinHint);
            clientDivider = DesktopUi.Box(details, "ClientDivider", 12, 0, DescriptionWidth, 1);
            ui.Panel(clientDivider, Palette.Line);
            client = ui.ReadingLabel(details, "Client", "", new Rect(12, 0, DescriptionWidth, 22), 14, Palette.Muted,
                alignment: TextAlignmentOptions.TopLeft);
            client.textWrappingMode = TextWrappingModes.Normal;
            clientDivider.gameObject.SetActive(false);
            client.gameObject.SetActive(false);
            hintGuide = ui.Label(details, "HintGuide", "Нажми на подсказку, чтобы закрепить её.",
                new Rect(12, 0, DescriptionWidth, 20), 14, Palette.Muted).rectTransform;
            var submitBounds = DesktopUi.Box(details, "Submit", 12, 0, 102, 32);
            submitButton = ui.Button(submitBounds, Palette.People, () => submit(expandedOrder), out _, clickSound: false);
            ui.Label(submitBounds, "Caption", "Сдать", new Rect(5, 3, 92, 26), 15,
                Palette.Ink, true, TextAlignmentOptions.Center);
            dropHint = ui.Label(details, "DropHint", "Можно перетащить предмет на карточку.",
                new Rect(12, 0, DescriptionWidth, 24), 14, Palette.Muted).rectTransform;

            deliveryFeedback = DesktopUi.Box(viewport, "DeliveryFeedback", 0, 0, 156, 37);
            ui.Frame(deliveryFeedback, Palette.People);
            ui.Label(deliveryFeedback, "Caption", "Задача выполнена", new Rect(9, 3, 138, 31),
                14, Palette.Ink, true, TextAlignmentOptions.Center);
            deliveryAlpha = deliveryFeedback.gameObject.AddComponent<CanvasGroup>();
            deliveryAlpha.blocksRaycasts = false;
            deliveryFeedback.gameObject.SetActive(false);
        }

        private (UnityEngine.UI.Image Face, TextMeshProUGUI Caption) BuildTab(RectTransform tabs, DesktopUi ui,
            Tab kind, string title, float x, float width)
        {
            var tab = DesktopUi.Box(tabs, kind.ToString(), x, 0, width, 32);
            ui.Button(tab, Palette.Desktop, () =>
            {
                SelectTab(kind);
                changed();
            }, out var face);
            var caption = ui.Label(tab, "Caption", title, new Rect(4, 2, width - 8, 28), 15, Palette.Ink,
                true, TextAlignmentOptions.Center);
            caption.overflowMode = TextOverflowModes.Ellipsis;
            return (face, caption);
        }

        private static void RenderTab((UnityEngine.UI.Image Face, TextMeshProUGUI Caption) tab, bool active)
        {
            tab.Face.color = active ? Palette.Pine : Palette.Desktop;
            tab.Caption.color = active ? Palette.White : Palette.Ink;
        }

        private static UnityEngine.UI.Scrollbar BuildScrollbar(RectTransform list, DesktopUi ui)
        {
            var track = DesktopUi.Box(list, "Scrollbar", ViewWidth + 2, 2, 20, ListHeight - 4);
            ui.Frame(track, Palette.Line, input: true, inset: true);
            var sliding = DesktopUi.Box(track, "SlidingArea", 2, 2, 16, ListHeight - 8);
            var thumb = DesktopUi.Box(sliding, "Thumb", 0, 0, 0, 0);
            var face = ui.Frame(thumb, Palette.People, input: true);
            var scrollbar = track.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
            scrollbar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = thumb;
            scrollbar.targetGraphic = face;
            scrollbar.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            return scrollbar;
        }

        private OrderRow BuildRow(RectTransform content, DesktopUi ui, int index)
        {
            var row = new OrderRow(Shift.OrderAt(index));
            row.Bounds = DesktopUi.Box(content, row.Order.Product.ToString(), 0, 0, RowWidth, 60);
            row.Visual = DesktopUi.Box(row.Bounds, "Visual", 0, 0, 0, 0);
            row.Visual.anchorMin = Vector2.zero;
            row.Visual.anchorMax = Vector2.one;
            row.Visual.offsetMin = row.Visual.offsetMax = Vector2.zero;
            ui.Frame(row.Visual, Palette.Paper);
            row.Layout = row.Bounds.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            row.Layout.preferredHeight = 64;
            row.Header = DesktopUi.Box(row.Visual, "Header", 2, 2, InnerWidth, 60);
            ui.Button(row.Header, Palette.White, () => ToggleOrder(index), out row.Face, bevel: false);

            Action showAuthor = () =>
            {
                if (guidedOrder == index)
                {
                    ToggleOrder(index);
                    return;
                }

                SelectTab(Tab.Author, row.Brief.Author);
                changed();
            };
            DrawAvatar(ui, row.Header, row.Brief.Author, showAuthor);
            var title = ui.Label(row.Header, "Title", row.Brief.Title, new Rect(TextLeft, 7, TitleWidth, 20),
                16, Palette.Ink, true, TextAlignmentOptions.TopLeft);
            title.textWrappingMode = TextWrappingModes.Normal;
            float titleHeight = Mathf.Max(20, MeasureText(title, TitleWidth));
            SetHeight(title.rectTransform, titleHeight);
            float authorTop = 7 + titleHeight;
            var authorBounds = DesktopUi.Box(row.Header, "Author", TextLeft, authorTop, TitleWidth, 18);
            ui.Button(authorBounds, Color.clear, showAuthor, out var authorFace, bevel: false);
            authorFace.canvasRenderer.cullTransparentMesh = false;
            var authorName = ui.Label(authorBounds, "Name", row.Brief.Author, new Rect(0, 0, TitleWidth, 17), 13, Palette.Pine);
            authorName.fontStyle = FontStyles.Underline;
            authorName.overflowMode = TextOverflowModes.Ellipsis;
            float authorWidth = Mathf.Min(TitleWidth, Mathf.Ceil(authorName.GetPreferredValues(authorName.text).x) + 3);
            float authorHeight = Mathf.Max(18, MeasureText(authorName, authorWidth));
            authorBounds.sizeDelta = new Vector2(authorWidth, authorHeight);
            authorName.rectTransform.sizeDelta = authorBounds.sizeDelta;

            float tagsTop = authorTop + authorHeight + 4;
            row.HeaderHeight = Mathf.Max(58, tagsTop + 4);
            SetHeight(row.Header, row.HeaderHeight);
            row.Tags = BuildTags(ui, row, tagsTop);
            row.Divider = DesktopUi.Box(row.Header, "DeadlineDivider", InnerWidth - 86, 6, 1, row.HeaderHeight - 12);
            ui.Panel(row.Divider, Palette.Line);
            row.Deadline = ui.Label(row.Header, "Deadline", "", new Rect(InnerWidth - 82, 6, 55, 20),
                14, Palette.Ink, true, TextAlignmentOptions.MidlineRight);
            row.Status = ui.Label(row.Header, "Status", "", new Rect(InnerWidth - 82, 27, 73, 20),
                12, Palette.Muted, alignment: TextAlignmentOptions.MidlineRight);
            row.Toggle = ui.Label(row.Header, "Toggle", "+", new Rect(InnerWidth - 25, 6, 18, 20),
                16, Palette.Pine, true, TextAlignmentOptions.Center);
            return row;
        }

        private static RectTransform BuildTags(DesktopUi ui, OrderRow row, float top)
        {
            const int padding = 6;
            var tags = DesktopUi.Box(row.Header, "Tags", TextLeft, top, TitleWidth, 0);
            for (int i = 0; i < row.Brief.HintCount; i++)
            {
                var tag = DesktopUi.Box(tags, "Tag", 0, 0, TitleWidth, 20);
                ui.Panel(tag, TagColors[i % TagColors.Length]);
                var label = ui.Label(tag, "Caption", row.Brief.HintCaptionAt(i),
                    new Rect(padding, 2, TitleWidth - 2 * padding, 20), 13, Palette.Ink);
                label.textWrappingMode = TextWrappingModes.Normal;
                float width = Mathf.Min(TitleWidth, Mathf.Ceil(label.GetPreferredValues(label.text).x) + 2 * padding + 1);
                float height = Mathf.Max(22, MeasureText(label, width - 2 * padding) + 4);
                tag.sizeDelta = new Vector2(width, height);
                label.rectTransform.sizeDelta = new Vector2(width - 2 * padding, height - 4);
                tag.gameObject.SetActive(false);
            }
            return tags;
        }

        private static float LayoutTags(OrderRow row)
        {
            float left = 0;
            float top = 0;
            float lineHeight = 0;
            for (int i = 0; i < row.Tags.childCount; i++)
            {
                var tag = (RectTransform)row.Tags.GetChild(i);
                bool visible = row.Brief.IsPinned(i);
                tag.gameObject.SetActive(visible);
                if (!visible)
                    continue;

                Vector2 size = tag.sizeDelta;
                if (left > 0 && left + size.x > TitleWidth)
                {
                    left = 0;
                    top += lineHeight + TagGap;
                    lineHeight = 0;
                }
                tag.anchoredPosition = new Vector2(left, -top);
                left += size.x + TagGap;
                lineHeight = Mathf.Max(lineHeight, size.y);
            }
            return top + lineHeight;
        }

        private void DrawAvatar(DesktopUi ui, RectTransform header, string author, Action showAuthor)
        {
            if (author != "Саша" && author != "Лена")
            {
                var portrait = new PuddlePortrait(ui, header, "Avatar", new Rect(8, 9, 36, 36), showAuthor);
                portrait.Set(author, portraits.For(author, compact: true));
                return;
            }

            bool sasha = author == "Саша";
            var avatar = DesktopUi.Box(header, "Avatar", 8, 9, 36, 36);
            ui.Button(avatar, sasha ? Palette.Phenomenon : Palette.Material, showAuthor, out _);
            Color hair = sasha ? Palette.Pine : new Color32(117, 62, 46, 255);
            Color skin = new Color32(241, 192, 154, 255);
            ui.Panel(DesktopUi.Box(avatar, "Hair", 9, 5, 18, sasha ? 16 : 23), hair);
            ui.Panel(DesktopUi.Box(avatar, "Face", 12, 11, 12, 14), skin);
            ui.Panel(DesktopUi.Box(avatar, "Fringe", 11, 8, sasha ? 14 : 9, 5), hair);
            ui.Panel(DesktopUi.Box(avatar, "LeftEye", 14, 16, 2, 2), Palette.Ink);
            ui.Panel(DesktopUi.Box(avatar, "RightEye", 20, 16, 2, 2), Palette.Ink);
            ui.Panel(DesktopUi.Box(avatar, "Shirt", 8, 27, 20, 7), sasha ? Palette.Warning : Palette.PineLight);
            ui.Panel(DesktopUi.Box(avatar, "Collar", 16, 24, 4, 5), skin);
        }

        internal void ShowCompleted() => SelectTab(Tab.Completed);

        internal void BeginDay()
        {
            selectedTab = Tab.Current;
            authorFilter = null;
            expandedOrder = -1;

            foreach (OrderRow row in rows)
                ResetArrival(row);
            ScrollTo(0);
            layoutDirty = true;
        }

        internal void RestartDay(int day)
        {
            BeginDay();
            foreach (OrderRow row in rows)
            {
                if (row.Order.Day == day)
                    row.Brief.Reset();
                row.ShakeUntil = 0;
                row.Visual.anchoredPosition = Vector2.zero;
            }
            deliveryFeedback.gameObject.SetActive(false);
        }

        private void SelectTab(Tab tab, string author = null)
        {
            string nextAuthor = tab == Tab.Author ? author ?? authorFilter : null;
            if (selectedTab == tab && nextAuthor == authorFilter)
                return;

            authorFilter = nextAuthor;
            selectedTab = tab;
            expandedOrder = -1;

            layoutDirty = true;
            ScrollTo(0);
        }

        internal void Reset()
        {
            selectedTab = Tab.Current;
            authorFilter = null;
            expandedOrder = -1;

            foreach (OrderRow row in rows)
            {
                row.Brief.Reset();
                ResetArrival(row);
                row.ShakeUntil = 0;
                row.Visual.anchoredPosition = Vector2.zero;
            }

            deliveryFeedback.gameObject.SetActive(false);
            layoutDirty = true;
            details.gameObject.SetActive(false);
            ScrollTo(0);
        }

        internal bool TrackArrivals(Shift shift)
        {
            bool arrived = false;
            for (int i = 0; i < rows.Length; i++)
            {
                OrderRow row = rows[i];
                bool available = shift.IsCurrentOrder(i);
                if (available && !row.WasAvailable && (shift.Minute > Shift.StartMinute || shift.DeliveredToday > 0))
                {
                    row.ArrivalPending = true;
                    arrived = true;
                }
                else if (!available)
                {
                    row.ArrivalPending = false;
                    row.ArrivalAt = -1;
                }

                row.WasAvailable = available;
            }

            return arrived;
        }

        private static void ResetArrival(OrderRow row)
        {
            row.WasAvailable = false;
            row.ArrivalPending = false;
            row.ArrivalAt = -1;
        }

        internal void TickArrivals()
        {
            float now = Time.unscaledTime;
            foreach (OrderRow row in rows)
            {
                if (row.ArrivalPending && row.Header.gameObject.activeInHierarchy && IsHeaderVisible(row))
                {
                    row.ArrivalPending = false;
                    row.ArrivalAt = now;
                }

                if (row.ArrivalAt < 0)
                    continue;

                float progress = Mathf.Clamp01((now - row.ArrivalAt) / ArrivalSeconds);
                float glow = (1 - progress) * (0.68f + 0.32f * Mathf.Cos(progress * Mathf.PI * 4));
                row.Face.color = row.DropHovered ? DropHighlight : Color.Lerp(row.BaseFace, Palette.Gold, glow);
                if (progress >= 1)
                    row.ArrivalAt = -1;
            }
        }

        private bool IsHeaderVisible(OrderRow row)
        {
            float top = scroll.viewport.InverseTransformPoint(row.Header.position).y;
            return top > scroll.viewport.rect.yMin && top - row.Header.rect.height < scroll.viewport.rect.yMax;
        }

        internal void ShakeOrder(int index)
        {
            rows[index].ShakeUntil = Time.time + ShakeDuration;
        }

        internal void ShowDeliveryFeedback(int index)
        {
            Vector3 local = scroll.viewport.InverseTransformPoint(rows[index].Header.position);
            deliveryTop = Mathf.Clamp(-local.y + 12, 14, scroll.viewport.rect.height - 42);
            deliveryAt = Time.time;
            deliveryFeedback.SetAsLastSibling();
            deliveryFeedback.gameObject.SetActive(true);
            TickFeedback();
        }

        internal void TickFeedback()
        {
            float now = Time.time;
            foreach (OrderRow row in rows)
            {
                if (row.ShakeUntil <= 0)
                    continue;

                float remaining = Mathf.Clamp01((row.ShakeUntil - now) / ShakeDuration);
                float elapsed = 1 - remaining;
                row.Visual.anchoredPosition = new Vector2(Mathf.Sin(elapsed * Mathf.PI * 7) * 8 * remaining, 0);
                if (remaining <= 0)
                    row.ShakeUntil = 0;
            }

            if (!deliveryFeedback.gameObject.activeSelf)
                return;

            float progress = Mathf.Clamp01((now - deliveryAt) / DeliveryFeedbackSeconds);
            deliveryFeedback.anchoredPosition = new Vector2((ViewWidth - 156) / 2f, -(deliveryTop - progress * 10));
            deliveryAlpha.alpha = Mathf.Min(Mathf.Clamp01(progress * 12), Mathf.Clamp01((1 - progress) * 4));
            if (progress >= 1)
                deliveryFeedback.gameObject.SetActive(false);
        }

        internal int ExpandedOrder => expandedOrder;
        internal RectTransform SubmitBounds => (RectTransform)submitButton.transform;
        internal RectTransform DescriptionBounds => description.rectTransform;

        internal int FirstUnpinnedHint(int order)
        {
            OrderBrief brief = rows[order].Brief;
            for (int i = 0; i < brief.HintCount; i++)
            {
                if (!brief.IsPinned(i))
                    return i;
            }

            return -1;
        }

        internal bool TryGetHintBounds(int hint, out Rect bounds) => hintLinks.TryGetBounds(hint, out bounds);

        internal RectTransform OrderBounds(int index) => rows[index].Bounds;
        internal RectTransform OrderHeader(int index) => rows[index].Header;

        internal void CollapseOrder()
        {
            if (expandedOrder >= 0)
                ToggleOrder(expandedOrder);
        }

        internal RectTransform GuideOrder(int index)
        {
            SelectTab(Tab.Current);
            expandedOrder = -1;
            layoutDirty = true;
            SetTutorialScrolling(false);
            guidedOrder = index;
            changed();
            ScrollTo(-rows[index].Bounds.anchoredPosition.y);
            return OrderHeader(index);
        }

        internal void SetTutorialScrolling(bool enabled)
        {
            if (enabled)
                guidedOrder = -1;
            scroll.StopMovement();
            scroll.vertical = enabled;
        }

        internal bool TryFindOrder(Shift shift, Vector2 position, out int index)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(scroll.viewport, position))
            {
                for (int i = 0; i < rows.Length; i++)
                {
                    RectTransform card = rows[i].Bounds;
                    if (card.gameObject.activeInHierarchy && shift.CanDeliver(i)
                        && RectTransformUtility.RectangleContainsScreenPoint(card, position))
                    {
                        index = i;
                        return true;
                    }
                }
            }

            index = -1;
            return false;
        }

        internal void Render(Shift shift, int selected, int dropHover)
        {
            paceGoal.text = $"Цель {Shift.Clock(shift.TargetMinute)}";
            paceGoal.color = shift.OnPace ? Palette.Muted : Palette.Warning;
            deliveryCount.text = $"Неделя {shift.Delivered} / {Shift.OrderCount}";
            bool shiftEnded = shift.Phase == ShiftPhase.Won || shift.Phase == ShiftPhase.Lost;
            returnToResults.SetActive(shiftEnded);
            RenderTab(currentTab, selectedTab == Tab.Current);
            RenderTab(completedTab, selectedTab == Tab.Completed);
            authorTab.Face.gameObject.SetActive(authorFilter != null);
            if (authorFilter != null)
            {
                authorTab.Caption.text = $"Задачи от: {authorFilter}";
                RenderTab(authorTab, selectedTab == Tab.Author);
            }

            int visibleCount = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                OrderRow row = rows[i];
                OrderStatus status = shift.StatusAt(i);
                bool current = shift.IsCurrentOrder(i);
                bool completed = status == OrderStatus.Delivered;
                bool visible = selectedTab switch
                {
                    Tab.Completed => completed,
                    Tab.Author => row.Brief.Author == authorFilter && (completed || current),
                    _ => current
                };
                if (row.Bounds.gameObject.activeSelf != visible)
                {
                    row.Bounds.gameObject.SetActive(visible);
                    layoutDirty = true;
                }

                if (!visible)
                {
                    if (i == expandedOrder)
                    {
                        expandedOrder = -1;

                    }
                    continue;
                }

                visibleCount++;
                bool expanded = i == expandedOrder;
                row.Toggle.text = expanded ? "-" : "+";
                RenderStatus(row, shift, i, expanded);
                row.BaseFace = row.Face.color;
                row.DropHovered = dropHover == i;
                if (row.DropHovered)
                    row.Face.color = DropHighlight;
            }

            emptyList.text = selectedTab switch
            {
                Tab.Completed => "Выполненных задач пока нет.",
                Tab.Author => "У этого автора пока нет задач.",
                _ => "Текущих задач нет."
            };
            emptyList.gameObject.SetActive(visibleCount == 0);
            RenderDetails(shift, selected);
            detailsFace.color = dropHover >= 0 && expandedOrder == dropHover ? DropHighlight : Palette.Paper;

            if (layoutDirty && scroll.isActiveAndEnabled)
                LayoutRows();
        }

        private void RenderDetails(Shift shift, int selected)
        {
            details.gameObject.SetActive(expandedOrder >= 0);
            if (expandedOrder < 0)
                return;

            OrderBrief brief = rows[expandedOrder].Brief;
            OrderStatus status = shift.StatusAt(expandedOrder);
            bool completed = status == OrderStatus.Delivered;
            bool canSubmit = shift.CanDeliver(expandedOrder);
            string text = completed ? brief.OriginalDescription : brief.Description;

            if (description.text != text)
            {
                description.text = text;
                layoutDirty = true;
            }
            string recipient = rows[expandedOrder].Order.Client;
            string clientText = recipient.Length == 0 ? "" : $"Для кого · {recipient}";
            if (client.text != clientText)
            {
                client.text = clientText;
                bool showClient = clientText.Length != 0;
                clientDivider.gameObject.SetActive(showClient);
                client.gameObject.SetActive(showClient);
                layoutDirty = true;
            }
            description.raycastTarget = canSubmit;
            bool showHints = description.raycastTarget && brief.HintCount > 0;
            if (hintGuide.gameObject.activeSelf != showHints)
            {
                hintGuide.gameObject.SetActive(showHints);
                layoutDirty = true;
            }
            if (delivery.gameObject.activeSelf != completed)
            {
                delivery.gameObject.SetActive(completed);
                layoutDirty = true;
            }

            if (completed)
            {
                Item item = shift.DeliveredItemAt(expandedOrder);
                deliveredName.text = Shift.Name(item);
                itemArt.Render(deliveredIcon, item);
            }

            if (submitButton.gameObject.activeSelf != canSubmit)
            {
                submitButton.gameObject.SetActive(canSubmit);
                dropHint.gameObject.SetActive(canSubmit);
                layoutDirty = true;
            }
            submitButton.interactable = canSubmit && selected >= 0;
        }

        private static void RenderStatus(OrderRow row, Shift shift, int index, bool expanded)
        {
            OrderStatus status = shift.StatusAt(index);
            row.Deadline.text = status == OrderStatus.Delivered ? $"{row.Order.Day} дек."
                : Shift.Clock(shift.DeadlineAt(index));
            switch (status)
            {
                case OrderStatus.Delivered:
                    row.Face.color = Palette.People;
                    row.Status.color = Palette.Ink;
                    row.Status.text = "Сдано";
                    break;
                case OrderStatus.Overdue:
                    row.Face.color = Palette.Overdue;
                    row.Status.color = Palette.Warning;
                    row.Status.text = "Просрочено";
                    break;
                default:
                    int remaining = shift.DeadlineAt(index) - shift.Minute;
                    bool urgent = remaining <= Shift.MergeMinutes;
                    row.Face.color = urgent ? Palette.Warm : expanded ? Palette.Empty : Palette.White;
                    row.Status.color = urgent ? Palette.Warning : Palette.Muted;
                    row.Status.text = remaining == 0 ? "Сейчас" : $"{remaining} мин";
                    break;
            }
        }

        private void ToggleOrder(int index)
        {
            OrderRow row = rows[index];
            float previousTop = -row.Bounds.anchoredPosition.y - scroll.content.anchoredPosition.y;
            expandedOrder = expandedOrder == index ? -1 : index;

            layoutDirty = true;
            changed();

            float spaceAbove = Mathf.Max(0, scroll.viewport.rect.height - row.Header.rect.height - 100);
            ScrollTo(-row.Bounds.anchoredPosition.y - Mathf.Clamp(previousTop, 0, spaceAbove));
        }

        private void PinHint(int index)
        {
            if (expandedOrder < 0 || !description.raycastTarget || !rows[expandedOrder].Brief.Pin(index))
                return;

            layoutDirty = true;
            changed();
        }

        private void LayoutRows()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                OrderRow row = rows[i];
                if (!row.Bounds.gameObject.activeSelf)
                    continue;

                bool expanded = i == expandedOrder;
                float tagsHeight = LayoutTags(row);
                float headerHeight = Mathf.Max(row.HeaderHeight, -row.Tags.anchoredPosition.y + tagsHeight + 4);
                SetHeight(row.Header, headerHeight);
                SetHeight(row.Divider, headerHeight - 12);
                float expandedHeight = expanded ? LayoutDetails(row, headerHeight) : 0;
                row.Layout.preferredHeight = headerHeight + expandedHeight + 4;
            }

            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scrollbar.interactable = scroll.content.rect.height > scroll.viewport.rect.height;
            ScrollTo(scroll.content.anchoredPosition.y);
            layoutDirty = false;
        }

        private float LayoutDetails(OrderRow row, float headerHeight)
        {
            if (details.parent != row.Visual)
                details.SetParent(row.Visual, false);

            float descriptionTop = delivery.gameObject.activeSelf ? DescriptionTop + delivery.rect.height + 12 : DescriptionTop;
            float descriptionHeight = MeasureText(description, DescriptionWidth);
            DesktopUi.Place(description.rectTransform, new Rect(12, descriptionTop, DescriptionWidth, descriptionHeight));
            float bottom = descriptionTop + descriptionHeight;
            if (client.gameObject.activeSelf)
            {
                float clientHeight = MeasureText(client, DescriptionWidth);
                DesktopUi.Place(clientDivider, new Rect(12, bottom + 7, DescriptionWidth, 1));
                DesktopUi.Place(client.rectTransform, new Rect(12, bottom + 15, DescriptionWidth, clientHeight));
                bottom += 15 + clientHeight;
            }
            if (hintGuide.gameObject.activeSelf)
            {
                hintGuide.anchoredPosition = new Vector2(12, -(bottom + 7));
                bottom += 27;
            }

            if (submitButton.gameObject.activeSelf)
            {
                float buttonTop = bottom + 6;
                ((RectTransform)submitButton.transform).anchoredPosition = new Vector2(12, -buttonTop);
                dropHint.anchoredPosition = new Vector2(12, -(buttonTop + 36));
                bottom = buttonTop + 60;
            }

            float height = bottom + 11;
            DesktopUi.Place(details, new Rect(2, 2 + headerHeight, InnerWidth, height));
            return height;
        }

        private static float MeasureText(TextMeshProUGUI label, float width) =>
            Mathf.Ceil(label.GetPreferredValues(label.text, width, float.PositiveInfinity).y) + 2;

        private static void SetHeight(RectTransform rect, float height) =>
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);

        private void ScrollTo(float offset)
        {
            scroll.StopMovement();
            float limit = Mathf.Max(0, scroll.content.rect.height - scroll.viewport.rect.height);
            scroll.content.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, limit));
        }
    }
}
