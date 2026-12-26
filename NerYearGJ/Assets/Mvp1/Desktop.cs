using System;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    public sealed class Desktop : MonoBehaviour
    {
        private const int Width = 1280;
        private const int Height = 720;
        private const int CellWidth = 104;
        private const int CellHeight = 68;
        private const int CellGap = 8;

        [SerializeField] private TMP_FontAsset font;

        private readonly BoardCell[] cells = new BoardCell[Shift.SlotCount];
        private readonly TextMeshProUGUI[] supplyNames = new TextMeshProUGUI[Shift.GeneratorCount];
        private readonly UnityEngine.UI.Button[] supplyButtons = new UnityEngine.UI.Button[Shift.GeneratorCount];
        private readonly UnityEngine.UI.Image[] energyBars = new UnityEngine.UI.Image[Shift.MaxEnergy];
        private readonly OrderCard[] orders = new OrderCard[Shift.OrderCount];

        private DesktopUi ui;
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
        private TextMeshProUGUI clock;
        private TextMeshProUGUI energy;
        private TextMeshProUGUI overdue;
        private TextMeshProUGUI occupancy;
        private TextMeshProUGUI deliveryCount;
        private TextMeshProUGUI feedback;
        private UnityEngine.UI.Image overduePanel;
        private int selected = -1;
        private int dragSource = -1;

        private sealed class OrderCard
        {
            internal RectTransform Bounds;
            internal UnityEngine.UI.Image Background;
            internal TextMeshProUGUI Status;
        }

        private void Awake()
        {
            if (font == null)
                throw new InvalidOperationException("The desktop requires a Cyrillic TMP font asset.");

            ui = new DesktopUi(font);
            BuildCanvas();
            BuildHeader();
            BuildBoard();
            BuildOrders();
            BuildFooter();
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
            ui.Panel(root, Palette.Desktop, corners: false);
        }

        private void BuildHeader()
        {
            RectTransform header = DesktopUi.Box(root, "ShiftHeader", 0, 0, Width, 88);
            ui.Panel(header, Palette.Pine, corners: false);
            ui.Label(header, "GameTitle", "Новогодняя суета", new Rect(24, 13, 374, 36), 30, Palette.White, true);
            ui.Label(header, "Date", "Смена 30 декабря", new Rect(26, 51, 364, 22), 16, Palette.SoftText);

            RectTransform clockPanel = DesktopUi.Box(header, "Clock", 417, 14, 152, 60);
            ui.Panel(clockPanel, Palette.PineLight);
            ui.Label(clockPanel, "Caption", "Игровое время", new Rect(12, 6, 130, 18), 13, Palette.SoftText);
            clock = ui.Label(clockPanel, "Value", "", new Rect(12, 24, 130, 29), 26, Palette.White, true);

            RectTransform energyPanel = DesktopUi.Box(header, "Energy", 583, 14, 216, 60);
            ui.Panel(energyPanel, Palette.PineLight);
            energy = ui.Label(energyPanel, "Value", "", new Rect(12, 7, 192, 22), 16, Palette.White, true);
            for (int i = 0; i < energyBars.Length; i++)
            {
                RectTransform bar = DesktopUi.Box(energyPanel, "EnergyUnit", 12 + i * 32, 38, 27, 8);
                energyBars[i] = ui.Panel(bar, Palette.Gold, corners: false);
            }

            RectTransform missedPanel = DesktopUi.Box(header, "Overdue", 813, 14, 158, 60);
            overduePanel = ui.Panel(missedPanel, Palette.PineLight);
            ui.Label(missedPanel, "Caption", "Просрочки", new Rect(12, 6, 130, 18), 13, Palette.SoftText);
            overdue = ui.Label(missedPanel, "Value", "", new Rect(12, 24, 130, 29), 24, Palette.White, true);

            RectTransform pause = DesktopUi.Box(header, "TakeBreak", 992, 14, 264, 60);
            ui.Button(pause, Palette.Gold, () => Apply(shift.TakeBreak), out _);
            ui.Label(pause, "Caption", "Перерыв", new Rect(14, 6, 236, 24), 19, Palette.Ink, true);
            ui.Label(pause, "Cost", $"+{Shift.BreakEnergy} энергии · {Shift.BreakMinutes} мин",
                new Rect(14, 32, 236, 21), 15, Palette.Ink);
        }

        private void BuildBoard()
        {
            RectTransform board = DesktopUi.Box(root, "Board", 24, 106, 818, 536);
            ui.Panel(board, Palette.Paper);
            ui.Label(board, "Title", "Доска", new Rect(20, 12, 375, 34), 27, Palette.Ink, true);
            occupancy = ui.Label(board, "Occupancy", "", new Rect(610, 16, 188, 26), 16, Palette.Muted,
                alignment: TextAlignmentOptions.MidlineRight);
            ui.Label(board, "SupplyCosts", $"Предмет стоит 1 энергию и {Shift.DrawMinutes} мин",
                new Rect(20, 45, 600, 22), 15, Palette.Muted);

            string[] names = { "Кто", "Материалы", "Явления" };
            Color[] supplyColors = { Palette.People, Palette.Material, Palette.Phenomenon };
            for (int i = 0; i < names.Length; i++)
            {
                Generator kind = (Generator)i;
                RectTransform button = DesktopUi.Box(board, kind.ToString(), 20 + i * 262, 76, 254, 61);
                supplyButtons[i] = ui.Button(button, supplyColors[i], () => Apply(() => shift.Draw(kind)), out _);
                ui.Label(button, "Generator", names[i], new Rect(12, 6, 229, 20), 14, Palette.Muted);
                supplyNames[i] = ui.Label(button, "NextItem", "", new Rect(12, 25, 229, 30), 20, Palette.Ink, true);
            }

            for (int i = 0; i < cells.Length; i++)
            {
                int column = i % Shift.Columns;
                int row = i / Shift.Columns;
                RectTransform slot = DesktopUi.Box(board, $"Slot{i + 1:00}", 20 + column * (CellWidth + CellGap),
                    155 + row * (CellHeight + CellGap), CellWidth, CellHeight);
                cells[i] = slot.gameObject.AddComponent<BoardCell>();
                cells[i].Initialize(this, ui, i, CellWidth, CellHeight);
            }
        }

        private void BuildOrders()
        {
            RectTransform pane = DesktopUi.Box(root, "Orders", 860, 106, 396, 536);
            ui.Panel(pane, Palette.Paper);
            ui.Label(pane, "Title", "Заказы", new Rect(18, 12, 204, 34), 27, Palette.Ink, true);
            deliveryCount = ui.Label(pane, "Completed", "", new Rect(225, 15, 153, 27), 15, Palette.Muted,
                alignment: TextAlignmentOptions.MidlineRight);
            ui.Label(pane, "DropHint", "Перетащи готовый предмет на заказ.",
                new Rect(18, 45, 358, 21), 15, Palette.Muted);

            for (int i = 0; i < orders.Length; i++)
            {
                int orderIndex = i;
                Order order = Shift.OrderAt(i);
                RectTransform card = DesktopUi.Box(pane, order.Product.ToString(), 18, 76 + i * 137, 360, 124);
                ui.Button(card, Palette.White, () => ClickOrder(orderIndex), out var background);
                ui.Label(card, "Product", Shift.Name(order.Product),
                    new Rect(14, 10, 332, 31), 22, Palette.Ink, true);
                ui.Label(card, "Recipe", Shift.RecipeFor(order.Product),
                    new Rect(14, 43, 332, 25), 16, Palette.Muted);
                ui.Panel(DesktopUi.Box(card, "Divider", 14, 77, 332, 1), Palette.Line, corners: false);
                ui.Label(card, "Deadline", $"До {Shift.Clock(order.Deadline)}",
                    new Rect(14, 86, 126, 28), 16, Palette.Ink, true);
                var status = ui.Label(card, "Status", "", new Rect(142, 86, 204, 28), 15, Palette.Muted,
                    bold: true, alignment: TextAlignmentOptions.MidlineRight);
                orders[i] = new OrderCard { Bounds = card, Background = background, Status = status };
            }

            ui.Label(pane, "LossCondition", "Три просрочки закончат смену.",
                new Rect(18, 490, 358, 28), 15, Palette.Warning, true);
        }

        private void BuildFooter()
        {
            trash = DesktopUi.Box(root, "Trash", 24, 657, 182, 43);
            ui.Button(trash, Palette.Pine, ClickTrash, out _);
            ui.Label(trash, "Caption", "Корзина", new Rect(12, 3, 158, 37), 17, Palette.White,
                true, TextAlignmentOptions.Center);
            RectTransform status = DesktopUi.Box(root, "Feedback", 220, 657, 1036, 43);
            ui.Panel(status, Palette.Paper);
            feedback = ui.Label(status, "Message", "Выбери генератор. Для мержа перетащи один предмет на другой.",
                new Rect(14, 3, 1008, 37), 16, Palette.Ink);
        }

        private void BuildGhost()
        {
            ghost = DesktopUi.Box(root, "DraggedItem", 0, 0, CellWidth, CellHeight);
            ghost.anchorMin = ghost.anchorMax = ghost.pivot = new Vector2(0.5f, 0.5f);
            ghostColor = ui.Panel(ghost, Palette.Product);
            ghostLabel = ui.Label(ghost, "Item", "",
                new Rect(4, 4, CellWidth - 8, CellHeight - 8), 16, Palette.Ink, true, TextAlignmentOptions.Center);
            ghost.gameObject.SetActive(false);
        }

        private void BuildOverlay()
        {
            overlay = DesktopUi.Box(root, "ShiftOverlay", 0, 0, Width, Height);
            ui.Panel(overlay, Palette.Scrim, input: true, corners: false);
            RectTransform dialog = DesktopUi.Box(overlay, "Dialog", 342, 190, 596, 340);
            ui.Panel(dialog, Palette.Paper);
            ui.Label(dialog, "Date", "30 декабря", new Rect(32, 28, 532, 27), 16, Palette.Muted);
            overlayTitle = ui.Label(dialog, "Title", "", new Rect(30, 59, 536, 70), 43, Palette.Ink, true);
            overlayMessage = ui.Label(dialog, "Message", "", new Rect(32, 136, 532, 87), 20, Palette.Muted);
            overlayMessage.textWrappingMode = TextWrappingModes.Normal;
            RectTransform start = DesktopUi.Box(dialog, "Start", 32, 246, 240, 56);
            ui.Button(start, Palette.Gold, StartShift, out _);
            overlayButton = ui.Label(start, "Caption", "", new Rect(8, 4, 224, 48), 20, Palette.Ink,
                true, TextAlignmentOptions.Center);
        }

        private void StartShift()
        {
            shift = new Shift();
            shift.Begin();
            selected = -1;
            dragSource = -1;
            ghost.gameObject.SetActive(false);
            feedback.text = $"Выбери генератор. Перетащи один предмет на другой. Мерж стоит {Shift.MergeMinutes} мин.";
            Refresh();
        }

        internal void ClickSlot(int slot)
        {
            if (shift.Phase != ShiftPhase.Playing)
                return;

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
            if (shift.Phase != ShiftPhase.Playing || item == Item.Empty)
                return false;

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
            if (from < 0)
                return;

            for (int i = 0; i < orders.Length; i++)
            {
                if (!RectTransformUtility.RectangleContainsScreenPoint(orders[i].Bounds, position))
                    continue;

                int orderIndex = i;
                Apply(() => shift.Submit(from, orderIndex));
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

        private void ClickOrder(int order)
        {
            if (selected < 0)
            {
                feedback.text = "Выбери готовый предмет или перетащи его на карточку заказа.";
                return;
            }

            int slot = selected;
            selected = -1;
            Apply(() => shift.Submit(slot, order));
        }

        private void ClickTrash()
        {
            if (selected < 0)
            {
                feedback.text = "Перетащи лишний предмет в корзину или сначала выбери его на доске.";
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
            clock.text = Shift.Clock(shift.Minute);
            energy.text = $"Энергия {shift.Energy} / {Shift.MaxEnergy}";
            overdue.text = $"{shift.Overdue} / {Shift.MaxOverdue}";
            overduePanel.color = shift.Overdue >= 2 ? Palette.Warning : Palette.PineLight;
            occupancy.text = $"Занято {shift.Occupied} / {Shift.SlotCount}";
            deliveryCount.text = $"Сдано {shift.Delivered} / {Shift.OrderCount}";
            for (int i = 0; i < energyBars.Length; i++)
                energyBars[i].color = i < shift.Energy ? Palette.Gold : Palette.Pine;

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

            RenderOverlay();
        }

        private void RefreshOrder(int index, int holding)
        {
            Order order = Shift.OrderAt(index);
            OrderCard card = orders[index];
            int remaining = order.Deadline - shift.Minute;
            switch (shift.StatusAt(index))
            {
                case OrderStatus.Delivered:
                    card.Background.color = Palette.People;
                    card.Status.color = Palette.Ink;
                    card.Status.text = "Сдано";
                    break;
                case OrderStatus.Overdue:
                    card.Background.color = Palette.Overdue;
                    card.Status.color = Palette.Warning;
                    card.Status.text = "Просрочено";
                    break;
                default:
                    bool match = holding >= 0 && shift.ItemAt(holding) == order.Product;
                    bool urgent = remaining <= Shift.MergeMinutes;
                    card.Background.color = match ? Palette.Product : urgent ? Palette.Warm : Palette.White;
                    card.Status.color = urgent ? Palette.Warning : Palette.Muted;
                    card.Status.text = match ? "Сдать сюда" : remaining == 0 ? "Сдать сейчас" : $"{remaining} мин";
                    break;
            }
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

        private void OnDestroy()
        {
            ui?.Dispose();
        }
    }
}
