using System;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class NasanaOrders
    {
        private const int ListWidth = 432;
        private const int ListHeight = 462;
        private const int ViewWidth = 408;
        private const int RowWidth = ViewWidth - 8;
        private const int InnerWidth = RowWidth - 4;
        private const int TextLeft = 52;
        private const int TitleWidth = InnerWidth - TextLeft - 92;
        private const int DescriptionWidth = InnerWidth - 24;
        private const int DescriptionTop = 13;

        private readonly OrderRow[] rows = new OrderRow[Shift.OrderCount];
        private readonly Action changed;
        private readonly ItemArt itemArt;
        private readonly UnityEngine.UI.ScrollRect scroll;
        private readonly UnityEngine.UI.Scrollbar scrollbar;
        private readonly TextMeshProUGUI deliveryCount;
        private readonly TextMeshProUGUI emptyList;
        private readonly GameObject lossCondition;
        private readonly GameObject returnToResults;
        private readonly (UnityEngine.UI.Image Face, TextMeshProUGUI Caption) currentTab;
        private readonly (UnityEngine.UI.Image Face, TextMeshProUGUI Caption) completedTab;
        private readonly RectTransform details;
        private readonly TextMeshProUGUI description;
        private readonly RectTransform delivery;
        private readonly UnityEngine.UI.Image deliveredIcon;
        private readonly TextMeshProUGUI deliveredName;
        private readonly RectTransform hintGuide;
        private readonly RectTransform dropHint;
        private readonly UnityEngine.UI.Button submitButton;
        private int expandedOrder = -1;
        private bool showCompleted;
        private bool layoutDirty = true;

        private sealed class OrderRow
        {
            internal Order Order { get; }
            internal OrderBrief Brief { get; }
            internal RectTransform Bounds;
            internal RectTransform Header;
            internal RectTransform Divider;
            internal UnityEngine.UI.LayoutElement Layout;
            internal UnityEngine.UI.Image Face;
            internal TextMeshProUGUI Summary;
            internal TextMeshProUGUI Status;
            internal TextMeshProUGUI Toggle;

            internal OrderRow(Order order)
            {
                Order = order;
                Brief = OrderBrief.For(order.Product);
            }
        }

        internal NasanaOrders(RectTransform pane, DesktopUi ui, ItemArt itemArt, Action changed, Action<int> submit, Action showResults)
        {
            this.changed = changed;
            this.itemArt = itemArt;
            ui.Label(pane, "Heading", "Мои задачи", new Rect(13, 39, 200, 30), 20, Palette.Ink, true);
            deliveryCount = ui.Label(pane, "Completed", "", new Rect(286, 42, 156, 25), 14, Palette.Muted,
                alignment: TextAlignmentOptions.MidlineRight);
            lossCondition = ui.Label(pane, "LossCondition", "Третья просрочка завершает смену.",
                new Rect(13, 578, 429, 25), 14, Palette.Warning, true).gameObject;
            var results = DesktopUi.Box(pane, "ReturnToResults", 12, 576, 152, 32);
            ui.Button(results, Palette.People, showResults, out _);
            ui.Label(results, "Caption", "К итогам смены", new Rect(4, 2, 144, 28), 14,
                Palette.Ink, true, TextAlignmentOptions.Center);
            returnToResults = results.gameObject;

            var tabs = DesktopUi.Box(pane, "Tabs", 12, 73, ListWidth, 32);
            currentTab = BuildTab(tabs, ui, "Current", "Текущие", 0, completed: false);
            completedTab = BuildTab(tabs, ui, "Completed", "Выполненные", 140, completed: true);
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
            ui.Panel(details, Palette.Paper);
            ui.Panel(DesktopUi.Box(details, "Divider", 10, 0, InnerWidth - 20, 1), Palette.Line);
            delivery = DesktopUi.Box(details, "Delivery", 12, DescriptionTop, DescriptionWidth, 52);
            ui.Frame(delivery, Palette.Empty, inset: true);
            var itemTile = DesktopUi.Box(delivery, "ItemTile", 8, 8, 36, 36);
            ui.Frame(itemTile, Palette.Product, inset: true);
            deliveredIcon = ui.Panel(DesktopUi.Box(itemTile, "Icon", 4, 4, 28, 28), Color.white);
            ui.Label(delivery, "Label", "Сданный предмет", new Rect(54, 6, DescriptionWidth - 64, 17), 13, Palette.Muted);
            deliveredName = ui.Label(delivery, "ItemName", "", new Rect(54, 23, DescriptionWidth - 64, 22), 16, Palette.Ink, true);

            description = ui.Label(details, "Description", "", new Rect(12, DescriptionTop, DescriptionWidth, 0), 16,
                Palette.Ink, alignment: TextAlignmentOptions.TopLeft);
            description.textWrappingMode = TextWrappingModes.Normal;
            description.lineSpacing = 2;
            description.gameObject.AddComponent<OrderHintLinks>().Initialize(description, PinHint);
            hintGuide = ui.Label(details, "HintGuide", "Нажми на подсказку, чтобы закрепить её.",
                new Rect(12, 0, DescriptionWidth, 20), 14, Palette.Muted).rectTransform;
            var submitBounds = DesktopUi.Box(details, "Submit", 12, 0, 102, 32);
            submitButton = ui.Button(submitBounds, Palette.People, () => submit(expandedOrder), out _);
            ui.Label(submitBounds, "Caption", "Сдать", new Rect(5, 3, 92, 26), 15,
                Palette.Ink, true, TextAlignmentOptions.Center);
            dropHint = ui.Label(details, "DropHint", "Перетащи предмет сюда.",
                new Rect(126, 0, 258, 32), 14, Palette.Muted).rectTransform;
            details.gameObject.SetActive(false);
        }

        private (UnityEngine.UI.Image Face, TextMeshProUGUI Caption) BuildTab(RectTransform tabs, DesktopUi ui,
            string name, string title, float x, bool completed)
        {
            var tab = DesktopUi.Box(tabs, name, x, 0, 136, 32);
            ui.Button(tab, Palette.Desktop, () =>
            {
                SelectTab(completed);
                changed();
            }, out var face);
            var caption = ui.Label(tab, "Caption", title, new Rect(4, 2, 128, 28), 15, Palette.Ink,
                true, TextAlignmentOptions.Center);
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
            ui.Frame(row.Bounds, Palette.Paper);
            row.Layout = row.Bounds.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            row.Layout.preferredHeight = 64;
            row.Header = DesktopUi.Box(row.Bounds, "Header", 2, 2, InnerWidth, 60);
            ui.Button(row.Header, Palette.White, () => ToggleOrder(index), out row.Face, bevel: false);

            DrawAvatar(ui, row.Header, row.Brief.Author);
            var title = ui.Label(row.Header, "Title", row.Brief.Title, new Rect(TextLeft, 7, TitleWidth, 20),
                16, Palette.Ink, true, TextAlignmentOptions.TopLeft);
            title.textWrappingMode = TextWrappingModes.Normal;
            float titleHeight = Mathf.Max(20, MeasureText(title, TitleWidth));
            SetHeight(title.rectTransform, titleHeight);
            float authorTop = 7 + titleHeight;
            ui.Label(row.Header, "Author", row.Brief.Author, new Rect(TextLeft, authorTop, TitleWidth, 17),
                13, Palette.Muted);
            row.Summary = ui.Label(row.Header, "Summary", "", new Rect(TextLeft, authorTop + 20, TitleWidth, 0),
                13, Palette.Muted, alignment: TextAlignmentOptions.TopLeft);
            row.Summary.textWrappingMode = TextWrappingModes.Normal;

            row.Divider = DesktopUi.Box(row.Header, "DeadlineDivider", InnerWidth - 86, 6, 1, 48);
            ui.Panel(row.Divider, Palette.Line);
            ui.Label(row.Header, "Deadline", Shift.Clock(row.Order.Deadline), new Rect(InnerWidth - 82, 6, 55, 20),
                14, Palette.Ink, true, TextAlignmentOptions.MidlineRight);
            row.Status = ui.Label(row.Header, "Status", "", new Rect(InnerWidth - 82, 27, 73, 20),
                12, Palette.Muted, alignment: TextAlignmentOptions.MidlineRight);
            row.Toggle = ui.Label(row.Header, "Toggle", "+", new Rect(InnerWidth - 25, 6, 18, 20),
                16, Palette.Pine, true, TextAlignmentOptions.Center);
            return row;
        }

        private static void DrawAvatar(DesktopUi ui, RectTransform header, string author)
        {
            bool sasha = author == "Саша";
            var avatar = DesktopUi.Box(header, "Avatar", 8, 9, 36, 36);
            ui.Frame(avatar, sasha ? Palette.Phenomenon : Palette.Material, inset: true);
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

        internal void SelectTab(bool completed)
        {
            if (showCompleted == completed)
                return;

            showCompleted = completed;
            expandedOrder = -1;
            layoutDirty = true;
            ScrollTo(0);
        }

        internal void Reset()
        {
            showCompleted = false;
            expandedOrder = -1;
            foreach (OrderRow row in rows)
                row.Brief.Reset();
            layoutDirty = true;
            details.gameObject.SetActive(false);
            ScrollTo(0);
        }

        internal bool TryFindOrder(Vector2 position, out int index)
        {
            if (!showCompleted && RectTransformUtility.RectangleContainsScreenPoint(scroll.viewport, position))
            {
                for (int i = 0; i < rows.Length; i++)
                {
                    RectTransform card = rows[i].Bounds;
                    if (card.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(card, position))
                    {
                        index = i;
                        return true;
                    }
                }
            }

            index = -1;
            return false;
        }

        internal void Render(Shift shift, int selected, int holding)
        {
            deliveryCount.text = $"Сдано {shift.Delivered} / {rows.Length}";
            bool shiftEnded = shift.Phase == ShiftPhase.Won || shift.Phase == ShiftPhase.Lost;
            lossCondition.SetActive(!shiftEnded);
            returnToResults.SetActive(shiftEnded);
            RenderTab(currentTab, !showCompleted);
            RenderTab(completedTab, showCompleted);

            int visibleCount = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                OrderRow row = rows[i];
                bool visible = (shift.StatusAt(i) == OrderStatus.Delivered) == showCompleted;
                if (row.Bounds.gameObject.activeSelf != visible)
                {
                    row.Bounds.gameObject.SetActive(visible);
                    layoutDirty = true;
                }

                if (!visible)
                {
                    if (i == expandedOrder)
                        expandedOrder = -1;
                    continue;
                }

                visibleCount++;
                if (row.Summary.text != row.Brief.Summary)
                {
                    row.Summary.text = row.Brief.Summary;
                    layoutDirty = true;
                }

                bool expanded = i == expandedOrder;
                row.Toggle.text = expanded ? "-" : "+";
                RenderStatus(row, shift, i, holding, expanded);
            }

            emptyList.text = showCompleted ? "Выполненных задач пока нет." : "Текущих задач нет.";
            emptyList.gameObject.SetActive(visibleCount == 0);
            RenderDetails(shift, selected);

            if (layoutDirty && scroll.isActiveAndEnabled)
                LayoutRows();
        }

        private void RenderDetails(Shift shift, int selected)
        {
            details.gameObject.SetActive(expandedOrder >= 0);
            if (expandedOrder < 0)
                return;

            OrderBrief brief = rows[expandedOrder].Brief;
            description.text = showCompleted ? brief.OriginalDescription : brief.Description;
            description.raycastTarget = !showCompleted;
            hintGuide.gameObject.SetActive(!showCompleted);
            delivery.gameObject.SetActive(showCompleted);
            if (showCompleted)
            {
                Item item = shift.DeliveredItemAt(expandedOrder);
                deliveredName.text = Shift.Name(item);
                itemArt.Render(deliveredIcon, item);
            }

            bool canSubmit = !showCompleted && shift.Phase == ShiftPhase.Playing && shift.StatusAt(expandedOrder) == OrderStatus.Open;
            if (submitButton.gameObject.activeSelf != canSubmit)
            {
                submitButton.gameObject.SetActive(canSubmit);
                dropHint.gameObject.SetActive(canSubmit);
                layoutDirty = true;
            }
            submitButton.interactable = canSubmit && selected >= 0;
        }

        private static void RenderStatus(OrderRow row, Shift shift, int index, int holding, bool expanded)
        {
            switch (shift.StatusAt(index))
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
                    int remaining = row.Order.Deadline - shift.Minute;
                    bool urgent = remaining <= Shift.MergeMinutes;
                    bool showHint = row.Order.ShowDeliveryHint && shift.Phase == ShiftPhase.Playing
                        && holding >= 0 && shift.ItemAt(holding) == row.Order.Product;
                    row.Face.color = showHint ? Palette.Product : urgent ? Palette.Warm
                        : expanded ? Palette.Empty : Palette.White;
                    row.Status.color = urgent ? Palette.Warning : Palette.Muted;
                    row.Status.text = showHint ? "Можно сдать" : remaining == 0 ? "Сейчас" : $"{remaining} мин";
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
            if (showCompleted || expandedOrder < 0 || !rows[expandedOrder].Brief.Pin(index))
                return;

            OrderRow row = rows[expandedOrder];
            float previousHeight = row.Header.rect.height;
            float offset = scroll.content.anchoredPosition.y;
            changed();

            if (offset >= -row.Bounds.anchoredPosition.y + previousHeight)
                ScrollTo(offset + row.Header.rect.height - previousHeight);
        }

        private void LayoutRows()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                OrderRow row = rows[i];
                if (!row.Bounds.gameObject.activeSelf)
                    continue;

                bool hasSummary = row.Summary.text.Length > 0;
                float summaryHeight = hasSummary ? MeasureText(row.Summary, TitleWidth) : 0;
                row.Summary.gameObject.SetActive(hasSummary);
                SetHeight(row.Summary.rectTransform, summaryHeight);
                float headerHeight = Mathf.Max(58, -row.Summary.rectTransform.anchoredPosition.y + summaryHeight + 6);
                SetHeight(row.Header, headerHeight);
                SetHeight(row.Divider, headerHeight - 12);
                float expandedHeight = i == expandedOrder ? LayoutDetails(row, headerHeight) : 0;
                row.Layout.preferredHeight = headerHeight + expandedHeight + 4;
            }

            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scrollbar.interactable = scroll.content.rect.height > scroll.viewport.rect.height;
            ScrollTo(scroll.content.anchoredPosition.y);
            layoutDirty = false;
        }

        private float LayoutDetails(OrderRow row, float headerHeight)
        {
            if (details.parent != row.Bounds)
                details.SetParent(row.Bounds, false);

            float descriptionTop = showCompleted ? DescriptionTop + delivery.rect.height + 12 : DescriptionTop;
            float descriptionHeight = MeasureText(description, DescriptionWidth);
            DesktopUi.Place(description.rectTransform, new Rect(12, descriptionTop, DescriptionWidth, descriptionHeight));
            float bottom = descriptionTop + descriptionHeight;
            if (hintGuide.gameObject.activeSelf)
            {
                hintGuide.anchoredPosition = new Vector2(12, -(bottom + 7));
                bottom += 27;
            }

            if (submitButton.gameObject.activeSelf)
            {
                float buttonTop = bottom + 6;
                ((RectTransform)submitButton.transform).anchoredPosition = new Vector2(12, -buttonTop);
                dropHint.anchoredPosition = new Vector2(126, -buttonTop);
                bottom = buttonTop + 32;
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
