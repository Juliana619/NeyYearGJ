using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace NewYearHustle
{
    public sealed class Desktop : MonoBehaviour
    {
        private const int Width = 1280;
        private const int Height = 720;
        private const int WorkHeight = 622;
        private const int CellGap = 6;
        private const int PickerColumns = 3;
        private const int PickerTileWidth = 114;
        private const int PickerTileHeight = 109;
        private const float TooltipDelay = 0.6f;
        private static readonly string[] GeneratorNames = { "Существа и растения", "Материалы", "Явления" };

        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private TMP_FontAsset displayFont;
        [SerializeField] private ItemSpriteOverride[] itemSprites;

        private readonly BoardCell[] cells = new BoardCell[Shift.SlotCount];
        private readonly TextMeshProUGUI[] supplyNames = new TextMeshProUGUI[Shift.GeneratorCount];
        private readonly UnityEngine.UI.Button[] supplyButtons = new UnityEngine.UI.Button[Shift.GeneratorCount];
        private readonly DesktopWindow[] windows = new DesktopWindow[DesktopTaskbar.ProgramCount];

        private DesktopUi ui;
        private ItemArt itemArt;
        private DesktopTaskbar taskbar;
        private PuddleChat chat;
        private DesktopPictures pictures;
        private PictureFolder pictureFolder;
        private UnityEngine.UI.RawImage wallpaper;
        private NasanaOrders nasana;
        private RoomView room;
        private GameMenu menu;
        private GameAudio audio;
        private MusicPlayer player;
        private bool escapeHeld;
        private float revealResultsAt;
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
        private TextMeshProUGUI helpCaption;
        private Item[] shownItems = Array.Empty<Item>();
        private Generator shownGenerator;
        private bool pickingMerge;
        private int mergeFrom;
        private int mergeTo;
        private Item mergeFirst;
        private Item mergeSecond;
        private RectTransform tooltip;
        private TextMeshProUGUI tooltipLabel;
        private int hoveredSlot = -1;
        private Item hoveredItem;
        private float tooltipAt;
        private RectTransform overlay;
        private RectTransform overlayCompleted;
        private bool reviewingOrders;
        private TextMeshProUGUI overlayTitle;
        private TextMeshProUGUI overlayMessage;
        private TextMeshProUGUI overlayButton;
        private TextMeshProUGUI occupancy;
        private TextMeshProUGUI mergeCost;
        private TextMeshProUGUI feedback;
        private WindowId focusedWindow;
        private int selected = -1;
        private int dragSource = -1;

        private sealed class HelpTile
        {
            internal RectTransform Bounds;
            internal UnityEngine.UI.Image Icon;
            internal TextMeshProUGUI Caption;
            internal TextMeshProUGUI Info;
            internal UnityEngine.UI.Button Button;
            internal UnityEngine.UI.Image Background;
        }

        private void Awake()
        {
            if (font == null)
                throw new InvalidOperationException("The desktop requires a Cyrillic TMP font asset.");

            ui = new DesktopUi(font, displayFont);
            itemArt = new ItemArt(itemSprites);
            pictures = new DesktopPictures();
            BuildCanvas();
            BuildShortcuts();
            BuildBoard();
            BuildOrders();
            BuildPuddle();
            BuildPictureFolder();
            BuildGeneratorHelp();
            BuildFeedback();
            BuildGhost();
            BuildTooltip();
            taskbar = new DesktopTaskbar(root, ui, ClickTaskbarTab, window => ChangeWindow(window, WindowState.Open),
                () => Apply(shift.TakeBreak));
            room = new RoomView(root, ui, DoRoomAction, CloseRoom, PauseGame);
            BuildOverlay();
            audio = new GameAudio(transform);
            BuildMusicPlayer();
            menu = new GameMenu(root, ui, audio, StartShift, LeaveShift, QuitGame);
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
            wallpaper = ui.Picture(root, "Wallpaper", new Rect(0, 0, Width, Height));
            DesktopUi.SetPicture(wallpaper, pictures.Wallpaper);
            workspace = DesktopUi.Box(root, "DesktopArea", 0, 0, Width, WorkHeight);
            workspace.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        }

        private void BuildShortcuts()
        {
            const int left = 826;
            const int right = 14;
            const int gap = 6;
            const int shortcutHeight = 76;
            const int iconSize = 36;
            int shortcutWidth = Mathf.Min(94, (Width - left - right - gap * (windows.Length - 1)) / windows.Length);
            var desktop = DesktopUi.Box(workspace, "Shortcuts", 0, 0, Width, WorkHeight);
            for (int i = 0; i < windows.Length; i++)
            {
                WindowId window = (WindowId)i;
                string title = DesktopTaskbar.TitleFor(window);
                var shortcut = DesktopUi.Box(desktop, $"{title}Shortcut", left + i * (shortcutWidth + gap),
                    24, shortcutWidth, shortcutHeight);
                var button = ui.Button(shortcut, Color.white, () => ChangeWindow(window, WindowState.Open),
                    out var hit, bevel: false);
                hit.canvasRenderer.cullTransparentMesh = false;
                var colors = button.colors;
                colors.normalColor = colors.selectedColor = new Color32(24, 55, 42, 16);
                colors.highlightedColor = new Color32(45, 81, 65, 182);
                colors.pressedColor = Palette.Pine;
                button.colors = colors;

                DesktopTaskbar.DrawProgramIcon(ui, shortcut, window, (shortcutWidth - iconSize) / 2, 8, iconSize);
                var caption = DesktopUi.Box(shortcut, "CaptionPlate", 1, 49, shortcutWidth - 2, 23);
                ui.Panel(caption, new Color32(21, 48, 37, 187));
                ui.Label(caption, "Caption", title, new Rect(0, 0, shortcutWidth - 2, 23), 15, Palette.White,
                    true, TextAlignmentOptions.Center);
                shortcut.gameObject.AddComponent<DesktopShortcutDrag>().Initialize(desktop);
            }
        }

        private RectTransform BuildWindow(WindowId window, Rect bounds, bool allowMaximize = true)
        {
            Action maximize = allowMaximize ? () => ToggleMaximized(window) : null;
            var desktopWindow = new DesktopWindow(workspace, ui, DesktopTaskbar.TitleFor(window), bounds,
                () => FocusWindow(window), () => ChangeWindow(window, WindowState.Closed),
                () => ChangeWindow(window, WindowState.Minimized), maximize,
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
            ui.Label(board, "SupplyCosts",
                $"Случайный предмет · {Shift.DrawMinutes} мин и 1 энергия",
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
                supplyNames[i] = ui.Label(button, "Availability", "", new Rect(12, 22, 192, 29), 19, Palette.Ink, true);
                supplyNames[i].enableAutoSizing = true;
                supplyNames[i].fontSizeMin = 14;
                supplyNames[i].fontSizeMax = 19;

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
            mergeCost = ui.Label(board, "MergeCost", "", new Rect(408, WorkHeight - 44, 390, 34),
                14, Palette.Muted, alignment: TextAlignmentOptions.MidlineRight);
        }

        private void BuildOrders()
        {
            RectTransform pane = BuildWindow(WindowId.Orders, new Rect(824, 0, 456, WorkHeight));
            nasana = new NasanaOrders(pane, ui, itemArt, () =>
            {
                FocusWindow(WindowId.Orders);
                Refresh();
            }, SubmitSelectedItem, ReturnToShiftResults, AdvanceDay, order => Apply(() => shift.RevealRecipe(order)));
        }

        private void BuildPuddle()
        {
            RectTransform content = BuildWindow(WindowId.Puddle, new Rect(454, 82, 804, 510));
            chat = new PuddleChat(content, ui, () =>
            {
                FocusWindow(WindowId.Puddle);
                Refresh();
            }, pictures, PictureSaved);
            chat.Reset();
        }

        private void BuildPictureFolder()
        {
            RectTransform content = BuildWindow(WindowId.Pictures, new Rect(516, 115, 650, 432));
            pictureFolder = new PictureFolder(content, ui, pictures, SetWallpaper, () => FocusWindow(WindowId.Pictures));
        }

        private void BuildMusicPlayer()
        {
            RectTransform content = BuildWindow(WindowId.Player, new Rect(898, 384, 340, 183), allowMaximize: false);
            player = new MusicPlayer(content, ui, audio, () => FocusWindow(WindowId.Player));
        }

        private void PictureSaved(DesktopPicture picture)
        {
            pictureFolder.Refresh();
            feedback.text = $"«{picture.Title}» теперь в папке «Картинки».";
        }

        private void SetWallpaper(DesktopPicture picture)
        {
            if (!pictures.SetWallpaper(picture))
                return;

            FocusWindow(WindowId.Pictures);
            DesktopUi.SetPicture(wallpaper, pictures.Wallpaper);
            pictureFolder.Refresh();
        }

        private void BuildGeneratorHelp()
        {
            const int helpWidth = 382;
            int capacity = 0;
            generatorItems = new Item[Shift.GeneratorCount][];
            for (int i = 0; i < generatorItems.Length; i++)
            {
                generatorItems[i] = new List<Item>(Shift.PossibleItems((Generator)i)).ToArray();
                capacity = Math.Max(capacity, generatorItems[i].Length);
            }

            int rows = (capacity + PickerColumns - 1) / PickerColumns;
            generatorHelp = new DesktopWindow(workspace, ui, "Генератор",
                new Rect(223, 180, helpWidth, 78 + rows * PickerTileHeight), FocusGeneratorHelp, CloseGeneratorHelp);
            RectTransform content = generatorHelp.Content;
            helpCaption = ui.Label(content, "Caption", "", new Rect(12, 42, helpWidth - 24, 24), 16, Palette.Ink, true);
            helpTiles = new HelpTile[capacity];
            for (int i = 0; i < helpTiles.Length; i++)
            {
                int index = i;
                var card = DesktopUi.Box(content, "PossibleItem", 0, 0, PickerTileWidth - 4, PickerTileHeight - 4);
                var button = ui.Button(card, Palette.Paper, () => SelectPickerItem(index), out var background);
                var tile = DesktopUi.Box(card, "Tile", 24, 1, 62, 62);
                ui.Frame(tile, Palette.Empty, inset: true);
                var icon = ui.Panel(DesktopUi.Box(tile, "Icon", 9, 9, 44, 44), Color.white);
                var caption = ui.Label(card, "Name", "", new Rect(3, 63, 104, 26), 13, Palette.Ink, true,
                    TextAlignmentOptions.Center);
                caption.textWrappingMode = TextWrappingModes.Normal;
                caption.enableAutoSizing = true;
                caption.fontSizeMin = 10;
                caption.fontSizeMax = 13;
                var info = ui.Label(card, "Availability", "", new Rect(3, 89, 104, 15), 11, Palette.Muted,
                    alignment: TextAlignmentOptions.Center);
                helpTiles[i] = new HelpTile
                {
                    Bounds = card, Icon = icon, Caption = caption, Info = info, Button = button, Background = background
                };
            }

            generatorHelp.SetState(WindowState.Closed);
        }

        private void OpenGeneratorHelp(Generator generator)
        {
            pickingMerge = false;
            shownGenerator = generator;
            shownItems = generatorItems[(int)generator];
            OpenPicker(GeneratorNames[(int)generator], "Предметы выпадают случайно");
        }

        private void OpenMergeChoice(int from, int to, Item product, Item alternative)
        {
            pickingMerge = true;
            mergeFrom = from;
            mergeTo = to;
            mergeFirst = shift.ItemAt(from);
            mergeSecond = shift.ItemAt(to);
            shownItems = new[] { product, alternative };
            OpenPicker("Мерж", "Выбери результат");
        }

        private void OpenPicker(string title, string caption)
        {
            generatorHelp.SetTitle(title);
            helpCaption.text = caption;
            generatorHelp.SetState(WindowState.Open);
            RenderPicker();
            FocusGeneratorHelp();
        }

        private void RenderPicker()
        {
            for (int i = 0; i < helpTiles.Length; i++)
            {
                HelpTile tile = helpTiles[i];
                bool visible = i < shownItems.Length;
                tile.Bounds.gameObject.SetActive(visible);
                if (!visible)
                    continue;

                int row = i / PickerColumns;
                int rowCount = Math.Min(PickerColumns, shownItems.Length - row * PickerColumns);
                float left = (generatorHelp.Content.rect.width - rowCount * PickerTileWidth) / 2;
                DesktopUi.Place(tile.Bounds, new Rect(left + i % PickerColumns * PickerTileWidth,
                    70 + row * PickerTileHeight, PickerTileWidth - 4, PickerTileHeight - 4));
                Item item = shownItems[i];
                itemArt.Render(tile.Icon, item);
                tile.Caption.text = Shift.Name(item);

                tile.Button.enabled = pickingMerge;
                tile.Background.raycastTarget = pickingMerge;
                if (pickingMerge)
                {
                    tile.Background.color = Palette.Product;
                    tile.Info.text = $"{Shift.MergeMinutes} мин";
                    tile.Button.interactable = shift.Phase == ShiftPhase.Playing;
                    continue;
                }

                bool available = shift.HasIngredient(shownGenerator, item);
                tile.Background.color = available ? Palette.People : Palette.Empty;
                if (available)
                    tile.Info.text = "Открыт";
                else
                {
                    IngredientUnlock unlock = Array.Find(Week.Unlocks, entry => entry.Item == item);
                    tile.Info.text = shift.Day < unlock.Day ? $"С {unlock.Day} дек." : $"{unlock.Colleague} · Puddle";
                }
            }
        }

        private void SelectPickerItem(int index)
        {
            if (!pickingMerge || index >= shownItems.Length)
                return;

            Item item = shownItems[index];
            CloseGeneratorHelp();

            if (shift.ItemAt(mergeFrom) != mergeFirst || shift.ItemAt(mergeTo) != mergeSecond)
            {
                Apply(() => "Пара на доске изменилась. Выбери предметы снова.");
                return;
            }

            CompleteMerge(mergeFrom, mergeTo, item);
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
            shownItems = Array.Empty<Item>();
            pickingMerge = false;
            if (windows[(int)WindowId.Board].IsOpen)
                FocusWindow(WindowId.Board);
        }

        private void BuildFeedback()
        {
            var panel = DesktopUi.Box(root, "Feedback", 0, WorkHeight, Width, 38);
            ui.Frame(panel, Palette.Empty, inset: true);
            feedback = ui.Label(panel, "Message", "Выбери генератор. Для мержа перетащи один предмет на другой.",
                new Rect(12, 3, Width - 337, 32), 15, Palette.Ink);
            feedback.overflowMode = TextOverflowModes.Ellipsis;
            var roomButton = DesktopUi.Box(panel, "LeaveComputer", Width - 313, 3, 184, 32);
            ui.Button(roomButton, Palette.People, OpenRoom, out _);
            ui.Label(roomButton, "Caption", "Встать из-за ПК", new Rect(5, 2, 174, 28), 15, Palette.Ink, true,
                TextAlignmentOptions.Center);
            var pauseButton = DesktopUi.Box(panel, "Pause", Width - 121, 3, 113, 32);
            ui.Button(pauseButton, Palette.Empty, PauseGame, out _);
            ui.Label(pauseButton, "Caption", "Пауза · Esc", new Rect(4, 2, 105, 28), 14, Palette.Ink, true,
                TextAlignmentOptions.Center);
        }

        private void PauseGame()
        {
            if (!menu.IsPlaying)
                return;

            ClearTooltip();
            taskbar.SetLauncher(false);
            if (dragSource >= 0)
            {
                ClearHeldItem();
                Refresh();
            }

            menu.ShowPause();
        }

        private void LeaveShift()
        {
            room.Close();
            ClearHeldItem();
            ClearTooltip();
            revealResultsAt = 0;
            reviewingOrders = false;
            menu.ShowMain();
        }

        private void QuitGame()
        {
            audio.SaveSettings();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OpenRoom()
        {
            if (!menu.IsPlaying || shift.Phase != ShiftPhase.Playing || room.IsOpen)
                return;

            ClearHeldItem();
            ClearTooltip();
            taskbar.SetLauncher(false);
            EventSystem.current?.SetSelectedGameObject(null);
            room.Open(shift);
            Refresh();
        }

        private void CloseRoom()
        {
            room.Close();
            Refresh();
        }

        private string DoRoomAction(RoomAction action)
        {
            return Apply(() =>
            {
                string result = shift.DoRoomAction(action);
                if (shift.Phase != ShiftPhase.Playing)
                    room.Close();
                return result;
            });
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
            tooltipAt = Time.time + TooltipDelay;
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
            bool escapeDown = Keyboard.current?.escapeKey.isPressed == true;
            if (escapeDown && !escapeHeld)
            {
                if (menu.IsPlaying)
                    PauseGame();
                else
                    menu.Back();
            }

            escapeHeld = escapeDown;
            if (!menu.IsPlaying)
                return;

            chat.UpdateBusy(Time.realtimeSinceStartupAsDouble);
            room.Tick(Time.deltaTime);
            nasana.TickFeedback();
            if (revealResultsAt > 0 && Time.time >= revealResultsAt)
            {
                revealResultsAt = 0;
                RenderOverlay();
            }

            if (hoveredSlot < 0)
                return;
            if (shift.ItemAt(hoveredSlot) != hoveredItem)
            {
                ClearTooltip();
                return;
            }
            if (tooltip.gameObject.activeSelf || Time.time < tooltipAt)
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
            ui.Label(header, "Date", "25–31 декабря", new Rect(12, 3, 564, 28), 15, Palette.White, true);
            overlayTitle = ui.Label(dialog, "Title", "", new Rect(30, 59, 536, 70), 43, Palette.Ink, true);
            overlayMessage = ui.Label(dialog, "Message", "", new Rect(32, 136, 532, 87), 20, Palette.Muted);
            overlayMessage.textWrappingMode = TextWrappingModes.Normal;
            var start = DesktopUi.Box(dialog, "Start", 32, 246, 240, 56);
            ui.Button(start, Palette.Gold, StartShift, out _);
            overlayButton = ui.Label(start, "Caption", "", new Rect(8, 4, 224, 48), 20, Palette.Ink,
                true, TextAlignmentOptions.Center);
            overlayCompleted = DesktopUi.Box(dialog, "CompletedOrders", 286, 246, 240, 56);
            ui.Button(overlayCompleted, Palette.People, ReviewCompletedOrders, out _);
            ui.Label(overlayCompleted, "Caption", "Выполненные задачи", new Rect(8, 4, 224, 48), 18, Palette.Ink,
                true, TextAlignmentOptions.Center);
        }

        private void StartShift()
        {
            menu.BeginPlaying();
            shift = new Shift();
            shift.Begin();
            room.Close();
            revealResultsAt = 0;
            reviewingOrders = false;
            nasana.Reset();
            ClearHeldItem();
            chat.Reset();
            ResetWindows();
            RefreshWithChat("Открой Nasana с рабочего стола, чтобы увидеть заказы. Для мержа перетащи один предмет на другой.");
        }

        private void AdvanceDay()
        {
            if (!shift.CanAdvanceDay)
                return;

            if (generatorHelp.IsOpen)
                CloseGeneratorHelp();
            ClearHeldItem();
            nasana.BeginDay();
            Apply(shift.AdvanceDay);
        }

        private void ReviewCompletedOrders()
        {
            reviewingOrders = true;
            nasana.ShowCompleted();
            ChangeWindow(WindowId.Orders, WindowState.Open);
        }

        private void ReturnToShiftResults()
        {
            reviewingOrders = false;
            RenderOverlay();
        }

        private void ResetWindows()
        {
            generatorHelp.Reset(WindowState.Closed);
            shownItems = Array.Empty<Item>();
            pickingMerge = false;
            for (int i = 0; i < windows.Length; i++)
            {
                WindowState startingState = (WindowId)i switch
                {
                    WindowId.Board => WindowState.Open,
                    WindowId.Pictures or WindowId.Player => WindowState.Closed,
                    _ => WindowState.Minimized
                };
                windows[i].Reset(startingState);
            }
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
                if (window == WindowId.Player)
                    player.Refresh();
            }
            else
            {
                if (window == WindowId.Orders)
                    reviewingOrders = false;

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

            if (!room.IsOpen && focusedWindow == WindowId.Puddle && WindowIsOpen(WindowId.Puddle))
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
            if (!menu.IsPlaying || shift.Phase != ShiftPhase.Playing || !WindowIsOpen(WindowId.Board))
                return;

            FocusWindow(WindowId.Board);
            int previous = selected;
            if (previous >= 0 && previous != slot)
            {
                selected = -1;
                MoveOrMerge(previous, slot);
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
            if (!menu.IsPlaying || shift.Phase != ShiftPhase.Playing || item == Item.Empty || dragSource >= 0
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
            if (HitsWindow(target, WindowId.Orders) && nasana.TryFindOrder(shift, position, out int order))
            {
                FocusWindow(WindowId.Orders);
                SubmitItem(from, order);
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

                    MoveOrMerge(from, i);
                    return;
                }
            }

            Refresh();
        }

        private bool HitsWindow(GameObject target, WindowId window)
        {
            return target != null && WindowIsOpen(window) && target.transform.IsChildOf(windows[(int)window].Bounds);
        }

        private void SubmitSelectedItem(int order)
        {
            if (selected < 0 || order < 0 || !shift.CanDeliver(order))
                return;

            int slot = selected;
            selected = -1;
            FocusWindow(WindowId.Orders);
            SubmitItem(slot, order);
        }

        private void MoveOrMerge(int from, int to)
        {
            var (product, alternative) = Shift.MergeOptions(shift.ItemAt(from), shift.ItemAt(to));
            if (alternative != Item.Empty)
            {
                Refresh();
                OpenMergeChoice(from, to, product, alternative);
                return;
            }

            CompleteMerge(from, to, Item.Empty);
        }

        private void CompleteMerge(int from, int to, Item choice)
        {
            BoardMove move = BoardMove.None;
            Apply(() => shift.MoveOrMerge(from, to, out move, choice));
            if (move == BoardMove.Merged || move == BoardMove.Rejected)
                cells[to].PlayMergeFeedback(move == BoardMove.Merged);
        }

        private void SubmitItem(int slot, int order)
        {
            Apply(() =>
            {
                string result = shift.Submit(slot, order);
                if (shift.StatusAt(order) == OrderStatus.Delivered)
                {
                    nasana.ShowDeliveryFeedback(order);
                    if (shift.Phase == ShiftPhase.Won)
                        revealResultsAt = Time.time + NasanaOrders.DeliveryFeedbackSeconds;
                }
                else
                {
                    nasana.ShakeOrder(order);
                }

                return result;
            });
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

        private string Apply(Func<string> action)
        {
            int previousOverdue = shift.Overdue;
            string result = action();
            if (shift.Overdue > previousOverdue)
                result = "Вышел срок заказа. " + result;

            RefreshWithChat(result);
            return feedback.text;
        }

        private void RefreshWithChat(string result)
        {
            bool newCall = shift.Phase == ShiftPhase.Playing && chat.Advance(shift);
            feedback.text = newCall ? result + " Звонок в Puddle." : result;
            Refresh();
        }

        private void Refresh()
        {
            RefreshWindows();
            taskbar.RenderTray(shift);
            room.Refresh(shift);
            occupancy.text = $"Занято {shift.Occupied} / {Shift.SlotCount}";
            string mergeResource = shift.Mood > 0 ? "Настроение" : "Энергия";
            mergeCost.text = $"Мерж · {mergeResource} -{Shift.MergeCost} · {Shift.MergeMinutes} мин";

            for (int i = 0; i < supplyNames.Length; i++)
            {
                supplyNames[i].text = $"Доступно {shift.OpenIngredientCount((Generator)i)}";
                supplyButtons[i].interactable = shift.CanDraw;
            }
            if (generatorHelp.IsOpen)
                RenderPicker();

            for (int i = 0; i < cells.Length; i++)
                cells[i].Render(shift.ItemAt(i), selected == i, dragSource == i);

            nasana.Render(shift, selected, dragSource >= 0 ? dragSource : selected);
            chat.RefreshOrders(shift);

            RenderOverlay();
        }

        private void RenderOverlay()
        {
            bool shiftEnded = shift.Phase is ShiftPhase.Won or ShiftPhase.Lost;
            overlay.gameObject.SetActive(shiftEnded && !reviewingOrders && revealResultsAt <= 0);
            overlayCompleted.gameObject.SetActive(shift.Delivered > 0);
            switch (shift.Phase)
            {
                case ShiftPhase.Won:
                    overlayTitle.text = "Неделя закрыта";
                    overlayMessage.text = $"Сдано {shift.Delivered} из {Shift.OrderCount} заказов. " +
                        $"Смен в целевом темпе {shift.OnPaceDays} из {Week.DayCount}.";
                    overlayButton.text = "Начать заново";
                    break;
                case ShiftPhase.Lost:
                    overlayTitle.text = "Премия сгорела";
                    overlayMessage.text = $"Три заказа просрочены. Смена закончилась в {Shift.Clock(shift.Minute)}.";
                    overlayButton.text = "Начать заново";
                    break;
            }
        }
        private void OnApplicationPause(bool paused)
        {
            if (paused)
                audio?.SaveSettings();
        }

        private void OnDestroy()
        {
            menu?.ReleasePause();
            audio?.SaveSettings();
            room?.Dispose();
            itemArt?.Dispose();
        }
    }
}
