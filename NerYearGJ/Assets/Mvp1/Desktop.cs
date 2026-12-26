using System;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    public sealed class Desktop : MonoBehaviour
    {
        private const int Width = 1280;
        private const int Height = 720;
        private const int WindowTop = 42;
        private const int WindowHeight = 536;
        private const int CellWidth = 104;
        private const int CellHeight = 60;
        private const int CellGap = 8;

        [SerializeField] private TMP_FontAsset font;

        private readonly BoardCell[] cells = new BoardCell[Shift.SlotCount];
        private readonly TextMeshProUGUI[] supplyNames = new TextMeshProUGUI[Shift.GeneratorCount];
        private readonly UnityEngine.UI.Button[] supplyButtons = new UnityEngine.UI.Button[Shift.GeneratorCount];
        private readonly OrderRow[] orders = new OrderRow[Shift.OrderCount];
        private readonly WindowView[] windows = new WindowView[2];

        private DesktopUi ui;
        private DesktopTaskbar taskbar;
        private Shift shift = new Shift();
        private RectTransform root;
        private RectTransform trash;
        private RectTransform ghost;
        private UnityEngine.UI.Image ghostColor;
        private TextMeshProUGUI ghostLabel;
        private RectTransform overlay;
        private TextMeshProUGUI overlayTitle;
        private TextMeshProUGUI overlayMessage;
        private TextMeshProUGUI overlayButton;
        private TextMeshProUGUI occupancy;
        private TextMeshProUGUI deliveryCount;
        private TextMeshProUGUI feedback;
        private RectTransform details;
        private TextMeshProUGUI detailTitle;
        private TextMeshProUGUI detailDeadline;
        private TextMeshProUGUI detailRecipe;
        private TextMeshProUGUI detailDescription;
        private UnityEngine.UI.Button detailSubmit;
        private WindowId focusedWindow;
        private int currentOrder;
        private int selected = -1;
        private int dragSource = -1;

        private sealed class WindowView
        {
            internal RectTransform Bounds;
            internal UnityEngine.UI.Image TitleBar;
            internal WindowState State;
        }

        private sealed class OrderRow
        {
            internal RectTransform Bounds;
            internal UnityEngine.UI.Image Background;
            internal UnityEngine.UI.Image SelectionMark;
            internal TextMeshProUGUI Status;
        }

        private void Awake()
        {
            if (font == null)
                throw new InvalidOperationException("The desktop requires a Cyrillic TMP font asset.");

            ui = new DesktopUi(font);
            BuildCanvas();
            BuildBoard();
            BuildOrders();
            BuildFeedback();
            taskbar = new DesktopTaskbar(root, ui, ClickTaskbarTab, window => ChangeWindow(window, WindowState.Open),
                () => Apply(shift.TakeBreak));
            BuildGhost();
            BuildOverlay();
            Refresh();
        }

        private void BuildCanvas()
        {
            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width, Height);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;

            root = DesktopUi.Box(canvasObject.transform, "Workstation", 0, 0, Width, Height);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;
            ui.Panel(root, Palette.Wallpaper);
        }

        private RectTransform BuildWindow(WindowId window, int x, int width)
        {
            var bounds = DesktopUi.Box(root, window.ToString(), x, WindowTop, width, WindowHeight);
            ui.Frame(bounds, Palette.Desktop);
            var title = DesktopUi.Box(bounds, "TitleBar", 4, 4, width - 8, 30);
            ui.Button(title, Palette.Pine, () => FocusWindow(window), out var titleBar, bevel: false);
            DesktopTaskbar.DrawProgramIcon(ui, title, window, 8, 6);
            ui.Label(title, "Title", DesktopTaskbar.TitleFor(window), new Rect(34, 3, width - 112, 24),
                17, Palette.White, true);

            var minimize = DesktopUi.Box(title, "Minimize", width - 65, 4, 25, 22);
            ui.Button(minimize, Palette.Desktop, () => ChangeWindow(window, WindowState.Minimized), out _);
            ui.Panel(DesktopUi.Box(minimize, "Mark", 7, 14, 11, 2), Palette.Ink);

            var close = DesktopUi.Box(title, "Close", width - 36, 4, 25, 22);
            ui.Button(close, Palette.Desktop, () => ChangeWindow(window, WindowState.Closed), out _);
            for (int i = 0; i < 2; i++)
            {
                var stroke = DesktopUi.Box(close, "CrossStroke", 12.5f, 11, 14, 2);
                stroke.pivot = new Vector2(0.5f, 0.5f);
                stroke.localRotation = Quaternion.Euler(0, 0, i == 0 ? 45 : -45);
                ui.Panel(stroke, Palette.Ink);
            }

            windows[(int)window] = new WindowView { Bounds = bounds, TitleBar = titleBar, State = WindowState.Open };
            return bounds;
        }

        private void BuildBoard()
        {
            RectTransform board = BuildWindow(WindowId.Board, 24, 818);
            ui.Label(board, "SupplyCosts", $"Выдача предмета · 1 энергия и {Shift.DrawMinutes} мин",
                new Rect(20, 38, 600, 22), 14, Palette.Muted);
            occupancy = ui.Label(board, "Occupancy", "", new Rect(610, 38, 188, 22), 14, Palette.Muted,
                alignment: TextAlignmentOptions.MidlineRight);

            string[] names = { "Кто", "Материалы", "Явления" };
            Color[] supplyColors = { Palette.People, Palette.Material, Palette.Phenomenon };
            for (int i = 0; i < names.Length; i++)
            {
                Generator kind = (Generator)i;
                var button = DesktopUi.Box(board, kind.ToString(), 20 + i * 262, 67, 254, 57);
                supplyButtons[i] = ui.Button(button, supplyColors[i], () => DrawItem(kind), out _);
                ui.Label(button, "Generator", names[i], new Rect(12, 4, 229, 20), 13, Palette.Muted);
                supplyNames[i] = ui.Label(button, "NextItem", "", new Rect(12, 22, 229, 29), 19, Palette.Ink, true);
            }

            var surface = DesktopUi.Box(board, "GridSurface", 18, 134, 782, 342);
            ui.Frame(surface, Palette.Paper, inset: true);
            for (int i = 0; i < cells.Length; i++)
            {
                int column = i % Shift.Columns;
                int row = i / Shift.Columns;
                var slot = DesktopUi.Box(surface, $"Slot{i + 1:00}", 3 + column * (CellWidth + CellGap),
                    5 + row * (CellHeight + CellGap), CellWidth, CellHeight);
                cells[i] = slot.gameObject.AddComponent<BoardCell>();
                cells[i].Initialize(this, ui, i, CellWidth, CellHeight);
            }

            trash = DesktopUi.Box(board, "Trash", 20, 487, 136, 34);
            ui.Button(trash, Palette.Empty, ClickTrash, out _);
            ui.Label(trash, "Caption", "Корзина", new Rect(8, 3, 120, 28), 16, Palette.Ink, true,
                TextAlignmentOptions.Center);
            ui.Label(board, "MergeCost", $"Мерж · {Shift.MergeMinutes} мин", new Rect(613, 487, 185, 34), 14,
                Palette.Muted, alignment: TextAlignmentOptions.MidlineRight);
        }

        private void BuildOrders()
        {
            RectTransform pane = BuildWindow(WindowId.Orders, 860, 396);
            ui.Label(pane, "Heading", "Мои задачи", new Rect(13, 39, 200, 30), 20, Palette.Ink, true);
            deliveryCount = ui.Label(pane, "Completed", "", new Rect(226, 42, 156, 25), 14, Palette.Muted,
                alignment: TextAlignmentOptions.MidlineRight);

            for (int i = 0; i < orders.Length; i++)
            {
                int orderIndex = i;
                Order order = Shift.OrderAt(i);
                var row = DesktopUi.Box(pane, order.Product.ToString(), 12, 75 + i * 54, 372, 49);
                ui.Button(row, Palette.White, () => ClickOrder(orderIndex), out var background);
                var selectionMark = ui.Panel(DesktopUi.Box(row, "Selection", 2, 2, 3, 45), Palette.Pine);
                ui.Label(row, "Product", Shift.Name(order.Product), new Rect(11, 4, 246, 22), 16, Palette.Ink, true);
                ui.Label(row, "Brief", BriefFor(order.Product).Short, new Rect(11, 25, 246, 18), 13, Palette.Muted);
                ui.Panel(DesktopUi.Box(row, "Divider", 260, 6, 1, 37), Palette.Line);
                ui.Label(row, "Deadline", Shift.Clock(order.Deadline), new Rect(269, 4, 93, 19), 14, Palette.Ink, true,
                    TextAlignmentOptions.MidlineRight);
                var status = ui.Label(row, "Status", "", new Rect(268, 24, 94, 19), 13, Palette.Muted,
                    alignment: TextAlignmentOptions.MidlineRight);
                orders[i] = new OrderRow { Bounds = row, Background = background, SelectionMark = selectionMark, Status = status };
            }

            BuildOrderDetails(pane);
            ui.Label(pane, "LossCondition", "Третья просрочка завершает смену.",
                new Rect(13, 499, 369, 25), 14, Palette.Warning, true);
        }

        private void BuildOrderDetails(RectTransform pane)
        {
            details = DesktopUi.Box(pane, "OrderDetails", 12, 246, 372, 241);
            ui.Frame(details, Palette.Paper, inset: true);
            detailTitle = ui.Label(details, "Title", "", new Rect(12, 9, 348, 28), 19, Palette.Ink, true);
            detailDeadline = ui.Label(details, "Deadline", "", new Rect(12, 39, 348, 20), 14, Palette.Muted);
            ui.Panel(DesktopUi.Box(details, "Divider", 12, 68, 348, 1), Palette.Line);
            detailRecipe = ui.Label(details, "Recipe", "", new Rect(12, 77, 348, 22), 15, Palette.Ink, true);
            detailDescription = ui.Label(details, "Description", "", new Rect(12, 112, 348, 68), 15,
                Palette.Muted, alignment: TextAlignmentOptions.TopLeft);
            detailDescription.textWrappingMode = TextWrappingModes.Normal;

            var submit = DesktopUi.Box(details, "Submit", 12, 191, 102, 34);
            detailSubmit = ui.Button(submit, Palette.People, () => ClickOrder(currentOrder), out _);
            ui.Label(submit, "Caption", "Сдать", new Rect(5, 3, 92, 28), 15, Palette.Ink, true,
                TextAlignmentOptions.Center);
            ui.Label(details, "Hint", "Перетащи предмет сюда.", new Rect(127, 191, 228, 34), 14, Palette.Muted);
        }

        private static (string Short, string Description) BriefFor(Item item) => item switch
        {
            Item.Snowman => ("Для входной зоны", "Нужен снеговик для холла. Улыбку попросили согласовать до обеда."),
            Item.Candle => ("Для витрины", "Пламя должно выглядеть тёплым даже на фотографии с улицы."),
            Item.Lantern => ("Для съёмки витрины", "Нужен фонарик, у которого сквозь стекло видно пламя."),
            _ => (string.Empty, string.Empty)
        };

        private void BuildFeedback()
        {
            var panel = DesktopUi.Box(root, "Feedback", 24, 596, 1232, 38);
            ui.Frame(panel, Palette.Empty, inset: true);
            feedback = ui.Label(panel, "Message", "Выбери генератор. Для мержа перетащи один предмет на другой.",
                new Rect(12, 3, 1208, 32), 15, Palette.Ink);
        }

        private void BuildGhost()
        {
            ghost = DesktopUi.Box(root, "DraggedItem", 0, 0, CellWidth, CellHeight);
            ghost.anchorMin = ghost.anchorMax = ghost.pivot = new Vector2(0.5f, 0.5f);
            ghostColor = ui.Frame(ghost, Palette.Product);
            ghostLabel = ui.Label(ghost, "Item", "",
                new Rect(4, 4, CellWidth - 8, CellHeight - 8), 16, Palette.Ink, true, TextAlignmentOptions.Center);
            ghost.gameObject.SetActive(false);
        }

        private void BuildOverlay()
        {
            overlay = DesktopUi.Box(root, "ShiftOverlay", 0, 0, Width, Height);
            ui.Panel(overlay, Palette.Scrim, input: true);
            var dialog = DesktopUi.Box(overlay, "Dialog", 342, 190, 596, 340);
            ui.Frame(dialog, Palette.Paper);
            var header = DesktopUi.Box(dialog, "TitleBar", 4, 4, 588, 34);
            ui.Panel(header, Palette.Pine);
            ui.Label(header, "Date", "Смена 30 декабря", new Rect(12, 3, 564, 28), 15, Palette.White, true);
            overlayTitle = ui.Label(dialog, "Title", "", new Rect(30, 59, 536, 70), 43, Palette.Ink, true);
            overlayMessage = ui.Label(dialog, "Message", "", new Rect(32, 136, 532, 87), 20, Palette.Muted);
            overlayMessage.textWrappingMode = TextWrappingModes.Normal;
            var start = DesktopUi.Box(dialog, "Start", 32, 246, 240, 56);
            ui.Button(start, Palette.Gold, StartShift, out _);
            overlayButton = ui.Label(start, "Caption", "", new Rect(8, 4, 224, 48), 20, Palette.Ink,
                true, TextAlignmentOptions.Center);
        }

        private void StartShift()
        {
            shift = new Shift();
            shift.Begin();
            currentOrder = 0;
            focusedWindow = WindowId.Board;
            foreach (WindowView window in windows)
                window.State = WindowState.Open;
            ClearHeldItem();
            taskbar.SetLauncher(false);
            feedback.text = "Выбери генератор и перетащи один предмет на другой.";
            Refresh();
        }

        private bool WindowIsOpen(WindowId window) => windows[(int)window].State == WindowState.Open;

        private void FocusWindow(WindowId window)
        {
            focusedWindow = window;
            RefreshWindows();
        }

        private void ClickTaskbarTab(WindowId window)
        {
            bool minimize = WindowIsOpen(window) && focusedWindow == window;
            ChangeWindow(window, minimize ? WindowState.Minimized : WindowState.Open);
        }

        private void ChangeWindow(WindowId window, WindowState state)
        {
            windows[(int)window].State = state;
            taskbar.SetLauncher(false);
            if (state == WindowState.Open)
            {
                focusedWindow = window;
            }
            else
            {
                if (window == WindowId.Board)
                    ClearHeldItem();
                if (focusedWindow == window)
                    focusedWindow = window == WindowId.Board ? WindowId.Orders : WindowId.Board;
            }

            if (state == WindowState.Closed)
                feedback.text = $"Открой «{DesktopTaskbar.TitleFor(window)}» через меню «Пуск».";
            Refresh();
        }

        private void RefreshWindows()
        {
            for (int i = 0; i < windows.Length; i++)
            {
                WindowView window = windows[i];
                window.Bounds.gameObject.SetActive(window.State == WindowState.Open);
                window.TitleBar.color = (WindowId)i == focusedWindow ? Palette.Pine : Palette.InactiveTitle;
            }

            taskbar.RenderTabs(windows[(int)WindowId.Board].State, windows[(int)WindowId.Orders].State, focusedWindow);
        }

        private void ClearHeldItem()
        {
            selected = -1;
            dragSource = -1;
            ghost.gameObject.SetActive(false);
        }

        private void DrawItem(Generator generator)
        {
            focusedWindow = WindowId.Board;
            Apply(() => shift.Draw(generator));
        }

        internal void ClickSlot(int slot)
        {
            if (shift.Phase != ShiftPhase.Playing || !WindowIsOpen(WindowId.Board))
                return;

            focusedWindow = WindowId.Board;
            int previous = selected;
            if (previous >= 0 && previous != slot)
            {
                selected = -1;
                Apply(() => shift.MoveOrMerge(previous, slot));
                return;
            }

            selected = previous == slot || shift.ItemAt(slot) == Item.Empty ? -1 : slot;
            feedback.text = selected >= 0
                ? $"Выбран предмет «{Shift.Name(shift.ItemAt(slot))}». Нажми на клетку, заказ или корзину."
                : "Выбери предмет или возьми новый у генератора.";
            Refresh();
        }

        internal bool BeginDrag(int slot, Vector2 position)
        {
            Item item = shift.ItemAt(slot);
            if (shift.Phase != ShiftPhase.Playing || item == Item.Empty || dragSource >= 0
                || !WindowIsOpen(WindowId.Board))
                return false;

            focusedWindow = WindowId.Board;
            selected = -1;
            dragSource = slot;
            ghostColor.color = Palette.ItemColor(item);
            ghostLabel.text = item == Item.Lantern ? "Фонарик" : Shift.Name(item);
            ghost.gameObject.SetActive(true);
            DragTo(position);
            Refresh();
            return true;
        }

        internal void DragTo(Vector2 position)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, position, null, out Vector2 local))
                ghost.anchoredPosition = local;
        }

        internal void DropAt(Vector2 position)
        {
            int from = dragSource;
            dragSource = -1;
            ghost.gameObject.SetActive(false);
            if (from < 0 || !WindowIsOpen(WindowId.Board))
                return;

            if (TryFindOrder(position, out int order))
            {
                currentOrder = order;
                focusedWindow = WindowId.Orders;
                Apply(() => shift.Submit(from, order));
                return;
            }

            if (RectTransformUtility.RectangleContainsScreenPoint(trash, position))
            {
                Apply(() => shift.Discard(from));
                return;
            }

            for (int i = 0; i < cells.Length; i++)
            {
                if (i == from || !RectTransformUtility.RectangleContainsScreenPoint(cells[i].Bounds, position))
                    continue;

                int destination = i;
                Apply(() => shift.MoveOrMerge(from, destination));
                return;
            }

            Refresh();
        }

        private bool TryFindOrder(Vector2 position, out int order)
        {
            order = currentOrder;
            if (!WindowIsOpen(WindowId.Orders))
                return false;

            for (int i = 0; i < orders.Length; i++)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(orders[i].Bounds, position))
                {
                    order = i;
                    return true;
                }
            }

            return RectTransformUtility.RectangleContainsScreenPoint(details, position);
        }

        private bool CanSubmit(int order, int slot) =>
            shift.Phase == ShiftPhase.Playing && slot >= 0 && shift.StatusAt(order) == OrderStatus.Open
            && shift.ItemAt(slot) == Shift.OrderAt(order).Product;

        private void ClickOrder(int order)
        {
            currentOrder = order;
            focusedWindow = WindowId.Orders;
            if (CanSubmit(order, selected))
            {
                int slot = selected;
                selected = -1;
                Apply(() => shift.Submit(slot, order));
                return;
            }
            Refresh();
        }

        private void ClickTrash()
        {
            focusedWindow = WindowId.Board;
            if (selected < 0)
            {
                feedback.text = "Перетащи лишний предмет в корзину или сначала выбери его на доске.";
                RefreshWindows();
                return;
            }

            int slot = selected;
            selected = -1;
            Apply(() => shift.Discard(slot));
        }

        private void Apply(Func<string> action)
        {
            int previousOverdue = shift.Overdue;
            string result = action();
            feedback.text = shift.Overdue > previousOverdue ? "Вышел срок заказа. " + result : result;
            Refresh();
        }

        private void Refresh()
        {
            RefreshWindows();
            taskbar.RenderTray(shift);
            occupancy.text = $"Занято {shift.Occupied} / {Shift.SlotCount}";
            deliveryCount.text = $"Сдано {shift.Delivered} / {Shift.OrderCount}";

            bool canDraw = shift.Phase == ShiftPhase.Playing && shift.Energy > 0 && shift.Occupied < Shift.SlotCount;
            for (int i = 0; i < supplyNames.Length; i++)
            {
                supplyNames[i].text = Shift.Name(shift.NextItem((Generator)i));
                supplyButtons[i].interactable = canDraw;
            }

            for (int i = 0; i < cells.Length; i++)
                cells[i].Render(shift.ItemAt(i), selected == i, dragSource == i);

            int holding = dragSource >= 0 ? dragSource : selected;
            for (int i = 0; i < orders.Length; i++)
                RefreshOrder(i, holding);
            RefreshOrderDetails();

            RenderOverlay();
        }

        private void RefreshOrder(int index, int holding)
        {
            Order order = Shift.OrderAt(index);
            OrderRow row = orders[index];
            row.SelectionMark.gameObject.SetActive(index == currentOrder);
            int remaining = order.Deadline - shift.Minute;
            switch (shift.StatusAt(index))
            {
                case OrderStatus.Delivered:
                    row.Background.color = Palette.People;
                    row.Status.color = Palette.Ink;
                    row.Status.text = "Сдано";
                    break;
                case OrderStatus.Overdue:
                    row.Background.color = Palette.Overdue;
                    row.Status.color = Palette.Warning;
                    row.Status.text = "Просрочено";
                    break;
                default:
                    bool canSubmit = CanSubmit(index, holding);
                    bool urgent = remaining <= Shift.MergeMinutes;
                    row.Background.color = canSubmit ? Palette.Product : urgent ? Palette.Warm
                        : index == currentOrder ? Palette.Empty : Palette.White;
                    row.Status.color = urgent ? Palette.Warning : Palette.Muted;
                    row.Status.text = canSubmit ? "Сдать сюда" : remaining == 0 ? "Сейчас" : $"{remaining} мин";
                    break;
            }
        }

        private void RefreshOrderDetails()
        {
            Order order = Shift.OrderAt(currentOrder);
            detailTitle.text = Shift.Name(order.Product);
            detailDeadline.text = $"До {Shift.Clock(order.Deadline)} · {orders[currentOrder].Status.text}";
            detailRecipe.text = Shift.RecipeFor(order.Product);
            detailDescription.text = BriefFor(order.Product).Description;
            detailSubmit.interactable = CanSubmit(currentOrder, selected);
        }

        private void RenderOverlay()
        {
            overlay.gameObject.SetActive(shift.Phase != ShiftPhase.Playing);
            switch (shift.Phase)
            {
                case ShiftPhase.Ready:
                    overlayTitle.text = "Новогодняя суета";
                    overlayMessage.text = "Собери три заказа на доске и сдай их к сроку. Время идёт от действий. Третья просрочка завершает смену.";
                    overlayButton.text = "Начать смену";
                    break;
                case ShiftPhase.Won:
                    overlayTitle.text = "Смена закрыта";
                    overlayMessage.text = $"Сдано {shift.Delivered} из {Shift.OrderCount}. Просрочек {shift.Overdue}. Премия сохранена.";
                    overlayButton.text = "Начать заново";
                    break;
                case ShiftPhase.Lost:
                    overlayTitle.text = "Премия сгорела";
                    overlayMessage.text = $"Три заказа просрочены. Смена закончилась в {Shift.Clock(shift.Minute)}.";
                    overlayButton.text = "Начать заново";
                    break;
            }
        }
    }
}
