using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NewYearHustle
{
    public sealed class Desktop : MonoBehaviour
    {
        private const int Width = 1280;
        private const int Height = 720;
        private const int WorkHeight = 622;
        private const int CellGap = 6;
        private const float TooltipDelay = 0.6f;
        private static readonly string[] GeneratorNames = { "Кто", "Материалы", "Явления" };

        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private ItemSpriteOverride[] itemSprites;

        private readonly BoardCell[] cells = new BoardCell[Shift.SlotCount];
        private readonly TextMeshProUGUI[] supplyNames = new TextMeshProUGUI[Shift.GeneratorCount];
        private readonly UnityEngine.UI.Button[] supplyButtons = new UnityEngine.UI.Button[Shift.GeneratorCount];
        private readonly OrderRow[] orders = new OrderRow[Shift.OrderCount];
        private readonly DesktopWindow[] windows = new DesktopWindow[DesktopTaskbar.ProgramCount];

        private DesktopUi ui;
        private ItemArt itemArt;
        private DesktopTaskbar taskbar;
        private PuddleChat chat;
        private Shift shift = new Shift();
        private RectTransform root;
        private RectTransform workspace;
        private RectTransform trash;
        private RectTransform ghost;
        private UnityEngine.UI.Image ghostColor;
        private UnityEngine.UI.Image ghostIcon;
        private TextMeshProUGUI ghostLabel;
        private float cellSize;
        private DesktopWindow generatorHelp;
        private Item[][] generatorItems;
        private HelpTile[] helpTiles;
        private RectTransform tooltip;
        private TextMeshProUGUI tooltipLabel;
        private int hoveredSlot = -1;
        private Item hoveredItem;
        private float tooltipAt;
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
        private TextMeshProUGUI detailDescription;
        private UnityEngine.UI.Button detailSubmit;
        private WindowId focusedWindow;
        private int currentOrder = -1;
        private int selected = -1;
        private int dragSource = -1;

        private sealed class OrderRow
        {
            internal RectTransform Bounds;
            internal UnityEngine.UI.Image Background;
            internal UnityEngine.UI.Image SelectionMark;
            internal OrderBrief Brief;
            internal TextMeshProUGUI Summary;
            internal TextMeshProUGUI Status;
        }

        private sealed class HelpTile
        {
            internal RectTransform Bounds;
            internal UnityEngine.UI.Image Icon;
            internal TextMeshProUGUI Caption;
        }

        private void Awake()
        {
            if (font == null)
                throw new InvalidOperationException("The desktop requires a Cyrillic TMP font asset.");

            ui = new DesktopUi(font);
            itemArt = new ItemArt(itemSprites);
            BuildCanvas();
            BuildShortcuts();
            BuildBoard();
            BuildOrders();
            BuildPuddle();
            BuildGeneratorHelp();
            BuildFeedback();
            BuildGhost();
            BuildTooltip();
            taskbar = new DesktopTaskbar(root, ui, ClickTaskbarTab, window => ChangeWindow(window, WindowState.Open),
                () => Apply(shift.TakeBreak));
            BuildOverlay();
            ResetWindows();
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
            workspace = DesktopUi.Box(root, "DesktopArea", 0, 0, Width, WorkHeight);
            workspace.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        }

        private void BuildShortcuts()
        {
            const int shortcutWidth = 94;
            const int shortcutHeight = 76;
            const int iconSize = 36;
            var desktop = DesktopUi.Box(workspace, "Shortcuts", 0, 0, Width, WorkHeight);
            for (int i = 0; i < windows.Length; i++)
            {
                WindowId window = (WindowId)i;
                string title = DesktopTaskbar.TitleFor(window);
                var shortcut = DesktopUi.Box(desktop, $"{title}Shortcut", 846 + i * 102, 24, shortcutWidth, shortcutHeight);
                var button = ui.Button(shortcut, Color.white, () => ChangeWindow(window, WindowState.Open),
                    out _, bevel: false);
                var colors = button.colors;
                colors.normalColor = colors.selectedColor = Palette.Wallpaper;
                colors.highlightedColor = Palette.PineLight;
                colors.pressedColor = Palette.Pine;
                button.colors = colors;

                DesktopTaskbar.DrawProgramIcon(ui, shortcut, window, (shortcutWidth - iconSize) / 2, 8, iconSize);
                ui.Label(shortcut, "Caption", title, new Rect(0, 49, shortcutWidth, 23), 16, Palette.White,
                    true, TextAlignmentOptions.Center);
                shortcut.gameObject.AddComponent<DesktopShortcutDrag>().Initialize(desktop);
            }
        }

        private RectTransform BuildWindow(WindowId window, Rect bounds)
        {
            var desktopWindow = new DesktopWindow(workspace, ui, DesktopTaskbar.TitleFor(window), bounds,
                () => FocusWindow(window), () => ChangeWindow(window, WindowState.Closed),
                () => ChangeWindow(window, WindowState.Minimized), () => ToggleMaximized(window),
                title => DesktopTaskbar.DrawProgramIcon(ui, title, window, 8, 6));
            windows[(int)window] = desktopWindow;
            return desktopWindow.Content;
        }

        private void BuildBoard()
        {
            const int boardWidth = 818;
            const int gridHeight = 436;
            const int gridWidth = 782;
            RectTransform board = BuildWindow(WindowId.Board, new Rect(0, 0, boardWidth, WorkHeight));
            ui.Label(board, "SupplyCosts", $"Выдача предмета · 1 энергия и {Shift.DrawMinutes} мин",
                new Rect(20, 38, 600, 22), 14, Palette.Muted);
            occupancy = ui.Label(board, "Occupancy", "", new Rect(610, 38, 188, 22), 14, Palette.Muted,
                alignment: TextAlignmentOptions.MidlineRight);

            Color[] supplyColors = { Palette.People, Palette.Material, Palette.Phenomenon };
            for (int i = 0; i < GeneratorNames.Length; i++)
            {
                Generator kind = (Generator)i;
                float x = 20 + i * 262;
                var button = DesktopUi.Box(board, kind.ToString(), x, 67, 214, 57);
                supplyButtons[i] = ui.Button(button, supplyColors[i], () => DrawItem(kind), out _);
                ui.Label(button, "Generator", GeneratorNames[i], new Rect(12, 4, 192, 20), 13, Palette.Muted);
                supplyNames[i] = ui.Label(button, "NextItem", "", new Rect(12, 22, 192, 29), 19, Palette.Ink, true);

                var help = DesktopUi.Box(board, kind + "Help", x + 217, 67, 37, 57);
                ui.Button(help, supplyColors[i], () => OpenGeneratorHelp(kind), out _);
                ui.Label(help, "Question", "?", new Rect(3, 3, 31, 51), 21, Palette.Ink, true, TextAlignmentOptions.Center);
            }

            var surface = DesktopUi.Box(board, "GridSurface", 18, 134, gridWidth, gridHeight);
            ui.Frame(surface, Palette.Paper, inset: true);
            cellSize = Mathf.Floor(Mathf.Min(
                (gridWidth - 12 - (Shift.Columns - 1) * CellGap) / (float)Shift.Columns,
                (gridHeight - 12 - (Shift.Rows - 1) * CellGap) / (float)Shift.Rows));
            float gridLeft = (gridWidth - (Shift.Columns * cellSize + (Shift.Columns - 1) * CellGap)) / 2;
            float gridTop = (gridHeight - (Shift.Rows * cellSize + (Shift.Rows - 1) * CellGap)) / 2;
            for (int i = 0; i < cells.Length; i++)
            {
                int column = i % Shift.Columns;
                int row = i / Shift.Columns;
                var slot = DesktopUi.Box(surface, $"Slot{i + 1:00}", gridLeft + column * (cellSize + CellGap),
                    gridTop + row * (cellSize + CellGap), cellSize, cellSize);
                cells[i] = slot.gameObject.AddComponent<BoardCell>();
                cells[i].Initialize(this, ui, itemArt, i, cellSize);
            }

            trash = DesktopUi.Box(board, "Trash", 20, WorkHeight - 44, 136, 34);
            ui.Button(trash, Palette.Empty, ClickTrash, out _);
            ui.Label(trash, "Caption", "Корзина", new Rect(8, 3, 120, 28), 16, Palette.Ink, true,
                TextAlignmentOptions.Center);
            ui.Label(board, "MergeCost", $"Мерж · {Shift.MergeMinutes} мин", new Rect(613, WorkHeight - 44, 185, 34),
                14, Palette.Muted, alignment: TextAlignmentOptions.MidlineRight);
        }

        private void BuildOrders()
        {
            const int rowHeight = 60;
            const int rowStep = 66;
            RectTransform pane = BuildWindow(WindowId.Orders, new Rect(824, 0, 456, WorkHeight));
            ui.Label(pane, "Heading", "Мои задачи", new Rect(13, 39, 200, 30), 20, Palette.Ink, true);
            deliveryCount = ui.Label(pane, "Completed", "", new Rect(286, 42, 156, 25), 14, Palette.Muted,
                alignment: TextAlignmentOptions.MidlineRight);

            for (int i = 0; i < orders.Length; i++)
            {
                int orderIndex = i;
                Order order = Shift.OrderAt(i);
                OrderBrief brief = OrderBrief.For(order.Product);
                var row = DesktopUi.Box(pane, order.Product.ToString(), 12, 75 + i * rowStep, 432, rowHeight);
                ui.Button(row, Palette.White, () => ClickOrder(orderIndex), out var background);
                var selectionMark = ui.Panel(DesktopUi.Box(row, "Selection", 2, 2, 3, rowHeight - 4), Palette.Pine);
                ui.Label(row, "Title", brief.Title, new Rect(11, 4, 301, 22), 16, Palette.Ink, true);
                var summary = ui.Label(row, "Summary", "", new Rect(11, 24, 301, 32), 13, Palette.Muted,
                    alignment: TextAlignmentOptions.TopLeft);
                summary.textWrappingMode = TextWrappingModes.Normal;
                ui.Panel(DesktopUi.Box(row, "Divider", 320, 6, 1, rowHeight - 12), Palette.Line);
                ui.Label(row, "Deadline", Shift.Clock(order.Deadline), new Rect(329, 4, 93, 19), 14, Palette.Ink, true,
                    TextAlignmentOptions.MidlineRight);
                var status = ui.Label(row, "Status", "", new Rect(328, 24, 94, 19), 13, Palette.Muted,
                    alignment: TextAlignmentOptions.MidlineRight);
                orders[i] = new OrderRow
                {
                    Bounds = row, Background = background, SelectionMark = selectionMark,
                    Brief = brief, Summary = summary, Status = status
                };
            }

            BuildOrderDetails(pane);
            ui.Label(pane, "LossCondition", "Третья просрочка завершает смену.",
                new Rect(13, 578, 429, 25), 14, Palette.Warning, true);
        }

        private void BuildOrderDetails(RectTransform pane)
        {
            details = DesktopUi.Box(pane, "OrderDetails", 12, 279, 432, 281);
            ui.Frame(details, Palette.Paper, inset: true);
            detailTitle = ui.Label(details, "Title", "", new Rect(12, 9, 408, 28), 19, Palette.Ink, true);
            detailDeadline = ui.Label(details, "Deadline", "", new Rect(12, 39, 408, 20), 14, Palette.Muted);
            ui.Panel(DesktopUi.Box(details, "Divider", 12, 68, 408, 1), Palette.Line);
            detailDescription = ui.Label(details, "Description", "", new Rect(12, 82, 408, 120), 16,
                Palette.Ink, alignment: TextAlignmentOptions.TopLeft);
            detailDescription.textWrappingMode = TextWrappingModes.Normal;
            detailDescription.lineSpacing = 2;
            detailDescription.gameObject.AddComponent<OrderHintLinks>().Initialize(detailDescription, PinOrderHint);
            ui.Label(details, "HintGuide", "Нажми на подчёркнутую подсказку, чтобы закрепить её.",
                new Rect(12, 208, 408, 21), 14, Palette.Muted);

            var submit = DesktopUi.Box(details, "Submit", 12, 237, 102, 33);
            detailSubmit = ui.Button(submit, Palette.People, SubmitCurrentOrder, out _);
            ui.Label(submit, "Caption", "Сдать", new Rect(5, 3, 92, 26), 15, Palette.Ink, true,
                TextAlignmentOptions.Center);
            ui.Label(details, "DropHint", "Перетащи предмет сюда.", new Rect(127, 237, 290, 33), 14, Palette.Muted);
        }

        private void BuildPuddle()
        {
            RectTransform content = BuildWindow(WindowId.Puddle, new Rect(722, 112, 536, 470));
            chat = new PuddleChat(content, ui, RefreshWindows);
            chat.Reset();
        }

        private void BuildGeneratorHelp()
        {
            const int helpWidth = 382;
            const int columns = 3;
            const int tileWidth = 114;
            const int tileHeight = 97;
            int capacity = 0;
            generatorItems = new Item[Shift.GeneratorCount][];
            for (int i = 0; i < generatorItems.Length; i++)
            {
                var unique = new List<Item>();
                foreach (Item item in Shift.PossibleItems((Generator)i))
                {
                    if (!unique.Contains(item))
                        unique.Add(item);
                }

                generatorItems[i] = unique.ToArray();
                capacity = Math.Max(capacity, unique.Count);
            }

            int rows = (capacity + columns - 1) / columns;
            generatorHelp = new DesktopWindow(workspace, ui, "Генератор", new Rect(223, 180, helpWidth, 78 + rows * tileHeight),
                FocusGeneratorHelp, CloseGeneratorHelp);
            RectTransform content = generatorHelp.Content;
            ui.Label(content, "Caption", "Возможные предметы", new Rect(12, 42, helpWidth - 24, 24), 16, Palette.Ink, true);
            helpTiles = new HelpTile[capacity];
            for (int i = 0; i < helpTiles.Length; i++)
            {
                var card = DesktopUi.Box(content, "PossibleItem", 0, 0, tileWidth, tileHeight);
                var tile = DesktopUi.Box(card, "Tile", 24, 0, 66, 66);
                ui.Frame(tile, Palette.Empty, inset: true);
                var icon = ui.Panel(DesktopUi.Box(tile, "Icon", 9, 9, 48, 48), Color.white);
                var caption = ui.Label(card, "Name", "", new Rect(3, 67, 108, 25), 14, Palette.Ink, true,
                    TextAlignmentOptions.Center);
                helpTiles[i] = new HelpTile { Bounds = card, Icon = icon, Caption = caption };
            }

            generatorHelp.SetState(WindowState.Closed);
        }

        private void OpenGeneratorHelp(Generator generator)
        {
            const int columns = 3;
            Item[] items = generatorItems[(int)generator];
            generatorHelp.SetTitle(GeneratorNames[(int)generator]);
            for (int i = 0; i < helpTiles.Length; i++)
            {
                HelpTile tile = helpTiles[i];
                tile.Bounds.gameObject.SetActive(i < items.Length);
                if (i >= items.Length)
                    continue;

                int row = i / columns;
                int rowCount = Math.Min(columns, items.Length - row * columns);
                Vector2 size = tile.Bounds.sizeDelta;
                float left = (generatorHelp.Content.sizeDelta.x - rowCount * size.x) / 2;
                DesktopUi.Place(tile.Bounds, new Rect(left + i % columns * size.x, 70 + row * size.y, size.x, size.y));
                itemArt.Render(tile.Icon, items[i]);
                tile.Caption.text = Shift.Name(items[i]);
            }

            generatorHelp.SetState(WindowState.Open);
            FocusGeneratorHelp();
        }

        private void FocusGeneratorHelp()
        {
            ClearTooltip();
            generatorHelp.Bounds.SetAsLastSibling();
            generatorHelp.SetFocused(true);
        }

        private void CloseGeneratorHelp()
        {
            generatorHelp.SetState(WindowState.Closed);
            if (windows[(int)WindowId.Board].IsOpen)
                FocusWindow(WindowId.Board);
        }

        private void BuildFeedback()
        {
            var panel = DesktopUi.Box(root, "Feedback", 0, WorkHeight, Width, 38);
            ui.Frame(panel, Palette.Empty, inset: true);
            feedback = ui.Label(panel, "Message", "Выбери генератор. Для мержа перетащи один предмет на другой.",
                new Rect(12, 3, Width - 24, 32), 15, Palette.Ink);
        }

        private void BuildGhost()
        {
            ghost = DesktopUi.Box(root, "DraggedItem", 0, 0, cellSize, cellSize);
            ghost.anchorMin = ghost.anchorMax = ghost.pivot = new Vector2(0.5f, 0.5f);
            ghostColor = ui.Frame(ghost, Palette.Product);
            ghostIcon = ui.Panel(DesktopUi.Box(ghost, "Icon", 16, 8, cellSize - 32, cellSize - 32), Color.white);
            ghostLabel = ui.Label(ghost, "Item", "",
                new Rect(3, cellSize - 22, cellSize - 6, 18), 13, Palette.Ink, true, TextAlignmentOptions.Center);
            ghost.gameObject.SetActive(false);
        }

        private void BuildTooltip()
        {
            tooltip = DesktopUi.Box(root, "ItemTooltip", 0, 0, 120, 27);
            ui.Frame(tooltip, Palette.Warm, inset: true);
            tooltipLabel = ui.Label(tooltip, "Caption", "", new Rect(8, 2, 104, 23), 14, Palette.Ink);
            tooltip.gameObject.SetActive(false);
        }

        internal void HoverSlot(int slot)
        {
            ClearTooltip();
            if (shift.Phase != ShiftPhase.Playing || dragSource >= 0 || !WindowIsOpen(WindowId.Board))
                return;

            Item item = shift.ItemAt(slot);
            if (item == Item.Empty)
                return;

            hoveredSlot = slot;
            hoveredItem = item;
            tooltipAt = Time.unscaledTime + TooltipDelay;
        }

        internal void ExitSlot(int slot)
        {
            if (slot == hoveredSlot)
                ClearTooltip();
        }

        private void ClearTooltip()
        {
            hoveredSlot = -1;
            tooltip.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (hoveredSlot < 0)
                return;
            if (shift.ItemAt(hoveredSlot) != hoveredItem)
            {
                ClearTooltip();
                return;
            }
            if (tooltip.gameObject.activeSelf || Time.unscaledTime < tooltipAt)
                return;

            tooltipLabel.text = Shift.Name(hoveredItem);
            float width = Mathf.Ceil(tooltipLabel.GetPreferredValues(tooltipLabel.text).x) + 16;
            Vector3 local = root.InverseTransformPoint(cells[hoveredSlot].Bounds.position);
            float x = Mathf.Clamp(local.x + Width / 2f + 6, 2, Width - width - 2);
            float top = Height / 2f - local.y;
            float below = top + cellSize + 4;
            const int height = 27;
            float y = Mathf.Clamp(below + height <= WorkHeight ? below : top - height - 4, 2, WorkHeight - height);
            DesktopUi.Place(tooltip, new Rect(x, y, width, height));
            tooltipLabel.rectTransform.sizeDelta = new Vector2(width - 16, 23);
            tooltip.gameObject.SetActive(true);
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
            currentOrder = -1;
            foreach (OrderRow row in orders)
                row.Brief.Reset();
            ClearHeldItem();
            chat.Reset();
            ResetWindows();
            RefreshWithChat("Открой Nasana с рабочего стола, чтобы увидеть заказы. Для мержа перетащи один предмет на другой.");
        }

        private void ResetWindows()
        {
            generatorHelp.Reset(WindowState.Closed);
            for (int i = 0; i < windows.Length; i++)
                windows[i].Reset((WindowId)i == WindowId.Board ? WindowState.Open : WindowState.Minimized);
            taskbar.SetLauncher(false);
            FocusWindow(WindowId.Board);
        }

        private bool WindowIsOpen(WindowId window) => windows[(int)window].IsOpen;

        private void FocusWindow(WindowId window)
        {
            focusedWindow = window;
            windows[(int)window].Bounds.SetAsLastSibling();
            ClearTooltip();
            RefreshWindows();
        }

        private void ToggleMaximized(WindowId window)
        {
            FocusWindow(window);
            windows[(int)window].ToggleMaximized();
        }

        private void ClickTaskbarTab(WindowId window)
        {
            bool minimize = WindowIsOpen(window) && focusedWindow == window;
            ChangeWindow(window, minimize ? WindowState.Minimized : WindowState.Open);
        }

        private void ChangeWindow(WindowId window, WindowState state)
        {
            windows[(int)window].SetState(state);
            taskbar.SetLauncher(false);
            ClearTooltip();
            if (state == WindowState.Open)
            {
                FocusWindow(window);
            }
            else
            {
                if (window == WindowId.Board)
                {
                    ClearHeldItem();
                    generatorHelp.SetState(WindowState.Closed);
                }

                if (focusedWindow == window)
                    SelectFrontmostWindow();
            }

            if (state == WindowState.Closed)
                feedback.text = $"Открой {DesktopTaskbar.TitleFor(window)} с рабочего стола или через меню «Пуск».";
            Refresh();
        }

        private void SelectFrontmostWindow()
        {
            int highest = -1;
            for (int i = 0; i < windows.Length; i++)
            {
                int sibling = windows[i].Bounds.GetSiblingIndex();
                if (windows[i].IsOpen && sibling > highest)
                {
                    highest = sibling;
                    focusedWindow = (WindowId)i;
                }
            }
        }

        private void RefreshWindows()
        {
            for (int i = 0; i < windows.Length; i++)
                windows[i].SetFocused((WindowId)i == focusedWindow);

            if (focusedWindow == WindowId.Puddle && WindowIsOpen(WindowId.Puddle))
                chat.MarkSeen();
            taskbar.RenderTabs(windows, focusedWindow, chat.Unread, chat.HasIncomingCall);
        }

        private void ClearHeldItem()
        {
            selected = -1;
            dragSource = -1;
            ghost.gameObject.SetActive(false);
        }

        private void DrawItem(Generator generator)
        {
            FocusWindow(WindowId.Board);
            Apply(() => shift.Draw(generator));
        }

        internal void ClickSlot(int slot)
        {
            if (shift.Phase != ShiftPhase.Playing || !WindowIsOpen(WindowId.Board))
                return;

            FocusWindow(WindowId.Board);
            int previous = selected;
            if (previous >= 0 && previous != slot)
            {
                selected = -1;
                Apply(() => shift.MoveOrMerge(previous, slot));
                return;
            }

            selected = previous == slot || shift.ItemAt(slot) == Item.Empty ? -1 : slot;
            feedback.text = selected >= 0
                ? $"Выбран предмет «{Shift.Name(shift.ItemAt(slot))}». Нажми на клетку или корзину. Для сдачи открой задачу в Nasana."
                : "Выбери предмет или возьми новый у генератора.";
            Refresh();
        }

        internal bool BeginDrag(int slot, Vector2 position)
        {
            Item item = shift.ItemAt(slot);
            if (shift.Phase != ShiftPhase.Playing || item == Item.Empty || dragSource >= 0
                || !WindowIsOpen(WindowId.Board))
                return false;

            FocusWindow(WindowId.Board);
            selected = -1;
            dragSource = slot;
            ghostColor.color = Palette.ItemColor(item);
            itemArt.Render(ghostIcon, item);
            ghostLabel.text = BoardCell.ShortName(item);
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

        internal void DropAt(PointerEventData eventData)
        {
            int from = dragSource;
            dragSource = -1;
            ghost.gameObject.SetActive(false);
            if (from < 0 || !WindowIsOpen(WindowId.Board))
                return;

            Vector2 position = eventData.position;
            GameObject target = eventData.pointerCurrentRaycast.gameObject;
            if (HitsWindow(target, WindowId.Orders) && TryFindOrder(position, out int order))
            {
                FocusWindow(WindowId.Orders);
                Apply(() => shift.Submit(from, order));
                return;
            }

            if (HitsWindow(target, WindowId.Board))
            {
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
            }

            Refresh();
        }

        private bool HitsWindow(GameObject target, WindowId window)
        {
            return target != null && WindowIsOpen(window) && target.transform.IsChildOf(windows[(int)window].Bounds);
        }

        private bool TryFindOrder(Vector2 position, out int order)
        {
            for (int i = 0; i < orders.Length; i++)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(orders[i].Bounds, position))
                {
                    order = i;
                    return true;
                }
            }

            order = currentOrder;
            return order >= 0 && RectTransformUtility.RectangleContainsScreenPoint(details, position);
        }

        private bool CanSubmit(int order, int slot) =>
            shift.Phase == ShiftPhase.Playing && slot >= 0 && shift.StatusAt(order) == OrderStatus.Open
            && shift.ItemAt(slot) == Shift.OrderAt(order).Product;

        private void ClickOrder(int order)
        {
            currentOrder = order;
            FocusWindow(WindowId.Orders);
            Refresh();
        }

        private void PinOrderHint(int hint)
        {
            if (currentOrder < 0 || !orders[currentOrder].Brief.Pin(hint))
                return;

            FocusWindow(WindowId.Orders);
            Refresh();
        }

        private void SubmitCurrentOrder()
        {
            int order = currentOrder;
            if (order < 0 || !CanSubmit(order, selected))
                return;

            int slot = selected;
            selected = -1;
            FocusWindow(WindowId.Orders);
            Apply(() => shift.Submit(slot, order));
        }

        private void ClickTrash()
        {
            FocusWindow(WindowId.Board);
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
            if (shift.Overdue > previousOverdue)
                result = "Вышел срок заказа. " + result;

            RefreshWithChat(result);
        }

        private void RefreshWithChat(string result)
        {
            var (newMessage, newCall) = shift.Phase == ShiftPhase.Playing ? chat.Advance(shift.Minute) : (false, false);
            if (newMessage)
            {
                feedback.text = result + " Новое сообщение в Puddle.";
                ChangeWindow(WindowId.Puddle, WindowState.Open);
                return;
            }

            feedback.text = newCall ? result + " Звонок в Puddle." : result;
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
            row.Summary.text = row.Brief.Summary;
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
                    row.Status.text = canSubmit ? "Можно сдать" : remaining == 0 ? "Сейчас" : $"{remaining} мин";
                    break;
            }
        }

        private void RefreshOrderDetails()
        {
            details.gameObject.SetActive(currentOrder >= 0);
            if (currentOrder < 0)
                return;

            Order order = Shift.OrderAt(currentOrder);
            OrderRow row = orders[currentOrder];
            detailTitle.text = row.Brief.Title;
            detailDeadline.text = $"До {Shift.Clock(order.Deadline)} · {row.Status.text}";
            detailDescription.text = row.Brief.Description;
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
        private void OnDestroy()
        {
            itemArt?.Dispose();
        }
    }
}
