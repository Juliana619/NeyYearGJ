using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace NewYearHustle
{
    public sealed partial class Desktop : MonoBehaviour
    {
        private const int Width = 1280;
        private const int Height = 720;
        private const int WorkHeight = 622;
        private const int CellGap = 6;
        private const string TrashHint = "Пора тут прибраться. Выбери предмет и нажми на кнопку «Корзина», или просто перетащи его туда";
        private const int PickerColumns = 3;
        private const int PickerTileWidth = 114;
        private const int PickerTileHeight = 109;
        private const float HelpReminderSeconds = 120f;
        private const string HelpReminder = "Хм, что-то не получается. Я ведь могу попросить подсказку у коллеги, " +
            "который создал задачу в Puddle. Хорошо, что подсказки можно брать неограниченное количество раз :)";
        private const string PendingRepliesHint = "Я не могу завершить рабочий день, пока не отвечу на все сообщения =_=";
        private static readonly string[] GeneratorNames = { "Существа и растения", "Материалы", "Явления" };

        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private TMP_FontAsset displayFont;
        [SerializeField] private TMP_FontAsset readingFont;
        [SerializeField] private ItemSpriteOverride[] itemSprites;

        private readonly BoardCell[] cells = new BoardCell[Shift.SlotCount];
        private readonly TextMeshProUGUI[] supplyNames = new TextMeshProUGUI[Shift.GeneratorCount];
        private readonly UnityEngine.UI.Button[] supplyButtons = new UnityEngine.UI.Button[Shift.GeneratorCount];
        private readonly DesktopWindow[] windows = new DesktopWindow[DesktopTaskbar.ProgramCount];
        private readonly RectTransform[] shortcuts = new RectTransform[DesktopTaskbar.ProgramCount];

        private DesktopUi ui;
        private ItemArt itemArt;
        private ColleaguePortraits portraits;
        private DesktopTaskbar taskbar;
        private PuddleChat chat;
        private DesktopPictures pictures;
        private PictureFolder pictureFolder;
        private PictureViewer pictureViewer;
        private bool pictureViewerFocused;
        private UnityEngine.UI.RawImage wallpaper;
        private NasanaOrders nasana;
        private RoomView room;
        private GameMenu menu;
        private GameAudio audio;
        private MusicPlayer player;
        private HeroSpeech speech;
        private GuideArrow trashArrow;
        private GuideArrow endWorkdayArrow;
        private bool escapeHeld;
        private bool unreadOrders;
        private bool morningDesktop;
        private bool helpReminderShown;
        private float timeWithoutDelivery;
        private float revealResultsAt;
        private Shift shift = new Shift();
        private RectTransform root;
        private RectTransform workspace;
        private RectTransform trash;
        private RectTransform ideasButton;
        private RectTransform ghost;
        private UnityEngine.UI.Image ghostColor;
        private UnityEngine.UI.Image ghostIcon;
        private float cellSize;
        private DesktopWindow generatorHelp;
        private RectTransform peopleHelp;
        private DesktopWindow catalogWindow;
        private ItemCatalog catalog;
        private Item[][] generatorItems;
        private HelpTile[] helpTiles;
        private TextMeshProUGUI helpCaption;
        private Item[] shownItems = Array.Empty<Item>();
        private Generator shownGenerator;
        private RectTransform tooltip;
        private TextMeshProUGUI tooltipLabel;
        private int hoveredSlot = -1;
        private Item hoveredItem;
        private RectTransform overlay;
        private RectTransform bossGate;
        private RectTransform overlayCompleted;
        private bool reviewingOrders;
        private TextMeshProUGUI overlayTitle;
        private TextMeshProUGUI overlayMessage;
        private TextMeshProUGUI overlayButton;
        private TextMeshProUGUI occupancy;
        private UnityEngine.UI.Image mergeResourceIcon;
        private TextMeshProUGUI feedback;
        private RectTransform endWorkday;
        private RectTransform endWorkdayUnavailable;
        private TextMeshProUGUI endWorkdayCaption;
        private WindowId focusedWindow;
        private int selected = -1;
        private int dragSource = -1;
        private int orderUnderDrag = -1;

        private sealed class HelpTile
        {
            internal RectTransform Bounds;
            internal UnityEngine.UI.Image Icon;
            internal TextMeshProUGUI UnknownIcon;
            internal TextMeshProUGUI Caption;
            internal TextMeshProUGUI Info;
            internal UnityEngine.UI.Image Background;
        }

        private void Awake()
        {
            if (font == null)
                throw new InvalidOperationException("The desktop requires a Cyrillic TMP font asset.");

            audio = new GameAudio(transform);
            ui = new DesktopUi(font, displayFont, readingFont, audio.PlayClick);
            itemArt = new ItemArt(itemSprites);
            portraits = new ColleaguePortraits();
            pictures = new DesktopPictures();
            BuildCanvas();
            BuildShortcuts();
            BuildBoard();
            BuildOrders();
            BuildPuddle();
            BuildPictureFolder();
            pictureViewer = new PictureViewer(workspace, ui, pictures, FocusPictureViewer, ClosePictureViewer, chat.SavePicture);
            BuildGeneratorHelp();
            BuildCatalog();
            BuildFeedback();
            BuildIngredientNotice();
            BuildRecoveryNotice();
            BuildGhost();
            BuildTooltip();
            speech = new HeroSpeech(root, ui, new Rect(338, WorkHeight - 106, 484, 92));
            taskbar = new DesktopTaskbar(root, ui, ClickTaskbarTab, window => ChangeWindow(window, WindowState.Open),
                MinimizeAll);
            room = new RoomView(root, ui, audio, DoRoomAction, CloseRoom, PauseGame, NotifyWorkMessage, SkipIntro);
            BuildOverlay();
            BuildBossCalls();
            BuildVictoryResults();
            bossGate = DesktopUi.Box(root, "BossGate", 0, 0, Width, Height);
            ui.Panel(bossGate, Palette.Scrim, input: true);
            bossGate.gameObject.SetActive(false);
            BuildMusicPlayer();
            BuildDayTitle();
            menu = new GameMenu(root, ui, audio, StartShift, LeaveShift, QuitGame);
            BuildWorkTutorial();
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
                shortcuts[i] = shortcut;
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
            BuildActionCost(board, "SupplyCosts", 20, 37,
                BoardIcon.Draw, BoardIcon.Energy, 1, Shift.DrawMinutes);
            occupancy = ui.Label(board, "Occupancy", "", new Rect(610, 38, 188, 22), 14, Palette.Muted,
                alignment: TextAlignmentOptions.MidlineRight);

            Color[] supplyColors = { Palette.People, Palette.Material, Palette.Phenomenon };
            for (int i = 0; i < GeneratorNames.Length; i++)
            {
                Generator kind = (Generator)i;
                float x = 20 + i * 262;
                var button = DesktopUi.Box(board, kind.ToString(), x, 67, 214, 57);
                supplyButtons[i] = ui.Button(button, supplyColors[i], () => DrawItem(kind), out _, clickSound: false);
                ui.Label(button, "Generator", GeneratorNames[i], new Rect(12, 4, 192, 20), 13, Palette.Muted);
                supplyNames[i] = ui.Label(button, "Availability", "", new Rect(12, 22, 192, 29), 19, Palette.Ink, true);
                supplyNames[i].enableAutoSizing = true;
                supplyNames[i].fontSizeMin = 14;
                supplyNames[i].fontSizeMax = 19;

                var help = DesktopUi.Box(board, kind + "Help", x + 217, 67, 37, 57);
                if (kind == Generator.People)
                    peopleHelp = help;
                ui.Button(help, supplyColors[i], () => OpenGeneratorHelp(kind), out _);
                ui.ReadingLabel(help, "Question", "?", new Rect(3, 3, 31, 51), 22, Palette.Ink, true, TextAlignmentOptions.Center);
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
            ui.Button(trash, Palette.Empty, ClickTrash, out _, clickSound: false);
            ui.Label(trash, "Caption", "Корзина", new Rect(8, 3, 120, 28), 16, Palette.Ink, true,
                TextAlignmentOptions.Center);
            trashArrow = new GuideArrow(trash, ui, "TrashArrow");
            ideasButton = DesktopUi.Box(board, "MyIdeas", 164, WorkHeight - 44, 168, 34);
            ui.Button(ideasButton, Palette.People, OpenCatalog, out _);
            ui.Label(ideasButton, "Caption", "Мои придумки", new Rect(8, 3, 152, 28), 16, Palette.Ink, true,
                TextAlignmentOptions.Center);
            mergeResourceIcon = BuildActionCost(board, "MergeCost", 620, WorkHeight - 39,
                BoardIcon.Merge, BoardIcon.Mood, Shift.MergeCost, Shift.MergeMinutes);
        }

        private UnityEngine.UI.Image BuildActionCost(Transform parent, string name, float x, float y,
            BoardIcon action, BoardIcon resource, int amount, int minutes)
        {
            RectTransform row = DesktopUi.Box(parent, name, x, y, 178, 24);
            AddBoardIcon(row, "Action", action, 0, 0, 24);
            var resourceIcon = AddBoardIcon(row, "Resource", resource, 36, 2, 20);
            ui.Label(row, "ResourceCost", $"-{amount}", new Rect(58, 0, 26, 24), 15, Palette.Muted);
            AddBoardIcon(row, "Time", BoardIcon.Time, 92, 2, 20);
            ui.Label(row, "TimeCost", $"{minutes} мин", new Rect(117, 0, 61, 24), 15, Palette.Muted);
            return resourceIcon;
        }

        private UnityEngine.UI.Image AddBoardIcon(Transform parent, string name, BoardIcon icon,
            float x, float y, float size)
        {
            var image = ui.Panel(DesktopUi.Box(parent, name, x, y, size, size), Color.white);
            image.sprite = itemArt.Icon(icon);
            image.enabled = image.sprite != null;
            return image;
        }

        private void BuildOrders()
        {
            RectTransform pane = BuildWindow(WindowId.Orders, new Rect(824, 0, 456, WorkHeight));
            nasana = new NasanaOrders(pane, ui, itemArt, portraits, () =>
            {
                FocusWindow(WindowId.Orders);
                Refresh();
            }, SubmitSelectedItem, ReturnToShiftResults);
        }

        private void BuildPuddle()
        {
            RectTransform content = BuildWindow(WindowId.Puddle, new Rect(454, 82, 804, 510));
            chat = new PuddleChat(content, ui, portraits, audio, itemArt, () =>
            {
                FocusWindow(WindowId.Puddle);
                RefreshWithChat(feedback.text);
            }, pictures, PictureSaved, OpenPictureViewer, DownloadDoska, OnTutorialHintGiven, ShowIngredientNotice, OnSocialReply);
            chat.Reset();
        }

        private void BuildPictureFolder()
        {
            RectTransform content = BuildWindow(WindowId.Pictures, new Rect(516, 115, 650, 432));
            pictureFolder = new PictureFolder(content, ui, pictures, SetWallpaper, () => FocusWindow(WindowId.Pictures));
        }

        private void BuildMusicPlayer()
        {
            RectTransform content = BuildWindow(WindowId.Player, new Rect(874, 44, 388, 562), allowMaximize: false);
            player = new MusicPlayer(content, ui, audio.Playlist, () => FocusWindow(WindowId.Player));
        }

        private void OpenPictureViewer(DesktopPicture picture)
        {
            if (chat.WaitingForBossReply || BossCallActive || room.IsOpen)
                return;

            ClearHeldItem();
            pictureViewer.Open(picture);
            FocusPictureViewer();
        }

        private void FocusPictureViewer()
        {
            pictureViewerFocused = true;
            pictureViewer.Window.Bounds.SetAsLastSibling();
            ClearTooltip();
            taskbar.SetLauncher(false);
            RefreshWindows();
        }

        private void ClosePictureViewer()
        {
            pictureViewer.Close();
            SelectFrontmostWindow();
            RefreshWindows();
        }

        private void PictureSaved(DesktopPicture picture)
        {
            pictureFolder.Refresh();
            pictureViewer.Refresh();
            feedback.text = $"«{picture.Title}» теперь в папке «Картинки».";
            audio.Play(GameSound.PictureSaved);
        }

        private void SetWallpaper(DesktopPicture picture)
        {
            if (!pictures.SetWallpaper(picture))
                return;

            FocusWindow(WindowId.Pictures);
            DesktopUi.SetPicture(wallpaper, pictures.Wallpaper);
            pictureFolder.Refresh();
        }

        private void BuildCatalog()
        {
            catalogWindow = new DesktopWindow(workspace, ui, "Мои придумки", new Rect(260, 100, 588, 427),
                FocusCatalog, CloseCatalog);
            catalog = new ItemCatalog(catalogWindow.Content, ui, itemArt);
            catalogWindow.SetState(WindowState.Closed);
        }

        private void OpenCatalog()
        {
            CloseGeneratorHelp();
            bool guided = workIntro == WorkIntroStep.MorningIdeasButton;
            if (guided)
                catalogWindow.Reset(WindowState.Open);
            else
                catalogWindow.SetState(WindowState.Open);

            catalog.Render(shift);
            FocusCatalog();
            if (guided)
                ShowIdeasHint();
        }

        private void CloseCatalog()
        {
            catalogWindow.SetState(WindowState.Closed);
            if (WindowIsOpen(WindowId.Board))
                FocusWindow(WindowId.Board);
        }

        private void FocusCatalog()
        {
            ClearTooltip();
            catalogWindow.Bounds.SetAsLastSibling();
            catalogWindow.SetFocused(true);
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
                var card = DesktopUi.Box(content, "PossibleItem", 0, 0, PickerTileWidth - 4, PickerTileHeight - 4);
                var background = ui.Panel(card, Palette.Paper);
                var tile = DesktopUi.Box(card, "Tile", 24, 1, 62, 62);
                ui.Frame(tile, Palette.Empty, inset: true);
                var icon = ui.Panel(DesktopUi.Box(tile, "Icon", 9, 9, 44, 44), Color.white);
                var unknown = ui.Label(tile, "Unknown", "?", new Rect(2, 2, 58, 58), 29, Palette.Muted,
                    true, TextAlignmentOptions.Center);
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
                    Bounds = card, Icon = icon, UnknownIcon = unknown, Caption = caption,
                    Info = info, Background = background
                };
            }

            generatorHelp.SetState(WindowState.Closed);
        }

        private void OpenGeneratorHelp(Generator generator)
        {
            shownGenerator = generator;
            shownItems = generatorItems[(int)generator];
            generatorHelp.SetTitle(GeneratorNames[(int)generator]);
            helpCaption.text = "Предметы выпадают случайно";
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
                bool available = shift.HasIngredient(shownGenerator, item);
                itemArt.Render(tile.Icon, available ? item : Item.Empty);
                tile.UnknownIcon.gameObject.SetActive(!available);
                tile.Caption.text = available ? Shift.Name(item) : "???";
                tile.Info.text = available ? "Открыт" : "Недоступно";
                tile.Background.color = available ? Palette.People : Palette.Empty;
            }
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
            if (windows[(int)WindowId.Board].IsOpen)
                FocusWindow(WindowId.Board);
        }

        private void BuildFeedback()
        {
            var panel = DesktopUi.Box(root, "Feedback", 0, WorkHeight, Width, 38);
            ui.Frame(panel, Palette.Empty, inset: true);
            feedback = ui.Label(panel, "Message", "Выбери генератор. Для мержа перетащи один предмет на другой.",
                new Rect(12, 3, Width - 602, 32), 15, Palette.Ink);
            feedback.overflowMode = TextOverflowModes.Ellipsis;

            endWorkday = DesktopUi.Box(panel, "EndWorkday", Width - 578, 3, 257, 32);
            ui.Button(endWorkday, Palette.Gold, ClickEndWorkday, out _, clickSound: false);
            endWorkdayUnavailable = DesktopUi.Box(endWorkday, "Unavailable", 0, 0, 257, 32);
            ui.Frame(endWorkdayUnavailable, new Color32(211, 215, 213, 255), inset: true);
            endWorkdayCaption = ui.DisplayLabel(endWorkday, "Caption", "Завершить рабочий день",
                new Rect(5, 2, 247, 28), 15, Palette.Ink, true, TextAlignmentOptions.Center);
            endWorkdayArrow = new GuideArrow(endWorkday, ui, "EndWorkdayArrow");
            var roomButton = DesktopUi.Box(panel, "LeaveComputer", Width - 313, 3, 184, 32);
            ui.Button(roomButton, Palette.People, OpenRoom, out _);
            ui.Label(roomButton, "Caption", "Встать из-за ПК", new Rect(5, 2, 174, 28), 15, Palette.Ink, true,
                TextAlignmentOptions.Center);
            var pauseButton = DesktopUi.Box(panel, "Pause", Width - 121, 3, 113, 32);
            ui.Button(pauseButton, Palette.Empty, PauseGame, out _, clickSound: false);
            ui.Label(pauseButton, "Caption", "Пауза · Esc", new Rect(4, 2, 105, 28), 14, Palette.Ink, true,
                TextAlignmentOptions.Center);
        }

        private void PauseGame()
        {
            if (!menu.IsPlaying || chat.WaitingForBossReply || workIntro == WorkIntroStep.MorningIncomingCall
                || BossCallActive || victoryResults.gameObject.activeSelf)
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
            dayTitle.gameObject.SetActive(false);
            ResetBossCalls();
            HideIngredientNotice();
            HideRecoveryNotice();
            ClearWorkTutorial();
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
            speech.Hide();
            HideIngredientNotice();
            HideRecoveryNotice();
            ClearWorkTutorial();
            room.Open(shift);
            Refresh();
        }

        private void NotifyWorkMessage() => RefreshWithChat("Новое сообщение в Puddle.");

        private void SkipIntro()
        {
            shift.SkipRoomIntro();
            room.Close();
            ClearTooltip();
            ResetWindows();
            RefreshWithChat("Открой Nasana, чтобы увидеть заказы.");
        }

        private void CloseRoom()
        {
            bool startingWork = room.FinishingIntro;
            room.Close();
            HideRecoveryNotice();
            ClearTooltip();
            if (morningDesktop)
            {
                morningDesktop = false;
                bool mail = chat.Unread > 0 || chat.HasIncomingCall || workIntro == WorkIntroStep.MorningRoomCall;
                windows[(int)WindowId.Puddle].SetState(mail ? WindowState.Minimized : WindowState.Closed);
            }
            if (BossCallRinging)
            {
                ShowBossIncoming();
                Refresh();
                return;
            }

            if (workIntro == WorkIntroStep.MorningRoomCall)
            {
                BeginMorningCallPopup();
                return;
            }

            Refresh();
            if (startingWork)
                BeginWorkTutorial();
        }

        private void DoRoomAction(RoomAction action)
        {
            Apply(() =>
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
            ghostIcon = ui.Panel(DesktopUi.Box(ghost, "Icon", 16, 16, cellSize - 32, cellSize - 32), Color.white);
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
            if (dragSource >= 0)
                return;

            ClearTooltip();
            if (shift.Phase != ShiftPhase.Playing || !WindowIsOpen(WindowId.Board))
                return;

            Item item = shift.ItemAt(slot);
            if (item == Item.Empty)
                return;

            hoveredSlot = slot;
            hoveredItem = item;
            ShowItemTooltip(item, root.InverseTransformPoint(cells[slot].Bounds.position));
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
            menu.Tick();
            if (!menu.IsPlaying || TickDayTitle())
                return;

            shift.TickPlayTime(Time.unscaledDeltaTime);
            TickRecoveryNotice();
            if (TickBossCalls(Time.unscaledDeltaTime))
            {
                if (BossCallRinging && room.IsOpen)
                    room.Tick(Time.deltaTime);
                return;
            }

            chat.UpdateBusy(Time.realtimeSinceStartupAsDouble);
            taskbar.TickNotifications();
            speech.Tick();
            trashArrow.Tick();
            endWorkdayArrow.Tick();
            TickIngredientNotice();
            room.Tick(Time.deltaTime);
            TickWorkTutorial();
            TickHelpReminder(Time.unscaledDeltaTime);
            nasana.TickFeedback();
            if (WindowIsOpen(WindowId.Orders) && !room.IsOpen)
                nasana.TickArrivals();
            if (revealResultsAt > 0 && Time.time >= revealResultsAt)
            {
                revealResultsAt = 0;
                RenderOverlay();
            }

            if (hoveredSlot >= 0 && shift.ItemAt(hoveredSlot) != hoveredItem)
                ClearTooltip();
        }

        private void TickHelpReminder(float seconds)
        {
            if (helpReminderShown || room.IsOpen || workIntro != WorkIntroStep.None || shift.Phase != ShiftPhase.Playing
                || shift.DeliveredToday != 0 || chat.WaitingForBossReply)
                return;

            timeWithoutDelivery += seconds;
            if (timeWithoutDelivery < HelpReminderSeconds || speech.IsVisible)
                return;

            helpReminderShown = true;
            speech.Show(HelpReminder, seconds: 8);
        }

        private void LateUpdate()
        {
            bool gameplay = menu.IsPlaying && !dayTitle.gameObject.activeSelf
                && (shift.Phase == ShiftPhase.Playing || BossCallRinging);
            bool callInRoom = workIntro == WorkIntroStep.MorningRoomCall || BossCallRinging && room.IsOpen;
            bool tutorialCall = workIntro is WorkIntroStep.IncomingCall or WorkIntroStep.MorningIncomingCall;
            bool ringing = BossCallActive ? BossCallRinging : callInRoom || tutorialCall || chat.HasIncomingCall;
            audio.Tick(Time.unscaledDeltaTime, gameplay, ringing, callInRoom ? room.ComputerCallPan : 0);
            if (!DialogueInputReceived())
                return;

            if (BossCallActive)
            {
                AdvanceBossDialogue();
                return;
            }

            room.DismissSpeechOnInput();
            speech.DismissOnInput();
            DismissWorkDialogueOnInput();
        }

        private static bool DialogueInputReceived()
        {
            if (Pointer.current?.press.wasReleasedThisFrame == true)
                return true;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                foreach (var key in keyboard.allKeys)
                {
                    if (key.wasPressedThisFrame)
                        return true;
                }
            }

            return false;
        }

        private void ShowItemTooltip(Item item, Vector2 local)
        {
            tooltipLabel.text = Shift.Name(item);
            float width = Mathf.Ceil(tooltipLabel.GetPreferredValues(tooltipLabel.text).x) + 16;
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
            ui.Button(start, Palette.Gold, StartFromResults, out _);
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
            ResetBossCalls();
            shift = new Shift();
            shift.Begin();
            pictures.Reset();
            pictureFolder.Reset();
            DesktopUi.SetPicture(wallpaper, pictures.Wallpaper);
            speech.Hide();
            room.Close();
            revealResultsAt = 0;
            reviewingOrders = false;
            nasana.Reset();
            ClearHeldItem();
            chat.Reset();
            ResetWindows(forTutorial: true);
            chat.RememberDayStart();
            shift.PrepareRoomIntro();
            BeginRoomMorning(tutorial: true);
            feedback.text = "Открой Nasana, чтобы увидеть заказы. Для мержа перетащи один предмет на другой.";
            Refresh();
        }

        private void StartFromResults()
        {
            if (shift.Phase != ShiftPhase.Lost)
            {
                StartShift();
                return;
            }
            if (!shift.RestartDay())
                return;

            ResetBossCalls();
            room.Close();
            speech.Hide();
            revealResultsAt = 0;
            reviewingOrders = false;
            ClearHeldItem();
            nasana.RestartDay(shift.Day);
            chat.RestartDay(shift);
            ResetWindows(forMorning: true);
            BeginRoomMorning();
            RefreshWithChat($"Смена {shift.Day} декабря началась заново.");
        }

        private bool CanEndWorkday => shift.CanAdvanceDay && !chat.HasPendingReplies;

        private void ClickEndWorkday()
        {
            if (shift.Phase != ShiftPhase.Playing)
                return;

            if (!shift.TodaysOrdersDone)
            {
                audio.PlayClick();
                speech.Show("Я не могу закончить работу, у меня ещё остались задачи :(");
            }
            else if (chat.HasPendingReplies)
            {
                audio.PlayClick();
                speech.Show(PendingRepliesHint);
            }
            else if (CanEndWorkday)
            {
                audio.Play(GameSound.EndWorkday);
                EnterNextDay();
            }
        }

        private void EnterNextDay()
        {
            ClearHeldItem();
            nasana.BeginDay();
            ResetWindows(forMorning: true);
            Apply(shift.AdvanceDay);
            chat.RememberDayStart();
            BeginRoomMorning();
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

        private void ResetWindows(bool forTutorial = false, bool forMorning = false)
        {
            HideRecoveryNotice();
            ClearWorkTutorial();
            endWorkdayArrow.Hide();
            ClearOrderNotices();
            SetDoskaInstalled(!forTutorial);
            generatorHelp.Reset(WindowState.Closed);
            catalogWindow.Reset(WindowState.Closed);
            pictureViewer.Close();
            pictureViewerFocused = false;
            shownItems = Array.Empty<Item>();
            for (int i = 0; i < windows.Length; i++)
            {
                WindowState startingState = (WindowId)i switch
                {
                    WindowId.Board => WindowState.Open,
                    WindowId.Pictures or WindowId.Player => WindowState.Closed,
                    _ => WindowState.Minimized
                };
                windows[i].Reset(forTutorial || forMorning ? WindowState.Closed : startingState);
            }
            taskbar.SetLauncher(false);
            if (!forTutorial && !forMorning)
                FocusWindow(WindowId.Board);
        }

        private bool WindowIsOpen(WindowId window) => windows[(int)window].IsOpen;

        private void FocusWindow(WindowId window)
        {
            if (chat.WaitingForBossReply && window != WindowId.Puddle)
                return;

            pictureViewerFocused = false;
            focusedWindow = window;
            windows[(int)window].Bounds.SetAsLastSibling();
            ClearTooltip();
            RefreshWindows();
        }

        private void ToggleMaximized(WindowId window)
        {
            if (chat.WaitingForBossReply)
                return;

            FocusWindow(window);
            windows[(int)window].ToggleMaximized();
        }

        private void MinimizeAll()
        {
            if (chat.WaitingForBossReply)
                return;

            ClearHeldItem();
            generatorHelp.SetState(WindowState.Closed);
            catalogWindow.SetState(WindowState.Closed);
            pictureViewer.Close();
            pictureViewerFocused = false;
            shownItems = Array.Empty<Item>();
            taskbar.SetLauncher(false);
            foreach (DesktopWindow window in windows)
            {
                if (window.IsOpen)
                    window.SetState(WindowState.Minimized);
            }
            Refresh();
        }

        private void ClickTaskbarTab(WindowId window)
        {
            bool minimize = WindowIsOpen(window) && focusedWindow == window;
            ChangeWindow(window, minimize ? WindowState.Minimized : WindowState.Open);
        }

        private void ChangeWindow(WindowId window, WindowState state)
        {
            if (window == WindowId.Board && !doskaInstalled)
                return;
            if (chat.WaitingForBossReply && (window != WindowId.Puddle || state != WindowState.Open))
                return;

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
                    catalogWindow.SetState(WindowState.Closed);
                }

                if (focusedWindow == window)
                    SelectFrontmostWindow();
            }

            if (state == WindowState.Closed)
                feedback.text = $"Открой {DesktopTaskbar.TitleFor(window)} с рабочего стола или через меню «Пуск».";
            Refresh();
            if (state == WindowState.Open)
                OnTutorialWindowOpened(window);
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

            pictureViewerFocused = pictureViewer.Window.IsOpen && pictureViewer.Window.Bounds.GetSiblingIndex() > highest;
        }

        private void RefreshWindows()
        {
            WindowId? activeProgram = pictureViewerFocused ? null : focusedWindow;
            for (int i = 0; i < windows.Length; i++)
                windows[i].SetFocused((WindowId)i == activeProgram);
            pictureViewer.Window.SetFocused(pictureViewerFocused);

            if (!room.IsOpen && activeProgram == WindowId.Puddle && WindowIsOpen(WindowId.Puddle))
                chat.MarkSeen();
            if (!room.IsOpen && activeProgram == WindowId.Orders && WindowIsOpen(WindowId.Orders))
                unreadOrders = false;
            taskbar.RenderTabs(windows, activeProgram, chat.Unread, chat.HasIncomingCall, unreadOrders);
        }

        private void ClearHeldItem()
        {
            selected = -1;
            dragSource = -1;
            orderUnderDrag = -1;
            ghost.gameObject.SetActive(false);
            ClearTooltip();
        }

        private void DrawItem(Generator generator)
        {
            FocusWindow(WindowId.Board);
            if (shift.Phase == ShiftPhase.Playing && shift.HasPendingIngredientOffers)
            {
                audio.PlayClick();
                speech.Show(Shift.IngredientOfferHint);
                return;
            }

            bool tired = shift.Phase == ShiftPhase.Playing && shift.Energy == 0;
            int occupied = shift.Occupied;
            Apply(() => shift.Draw(generator));
            audio.Play(shift.Occupied > occupied ? GameSound.ItemDrawn : GameSound.Click);
            if (tired)
                ShowFatigueHint();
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
            ghost.gameObject.SetActive(true);
            DragTo(position);
            Refresh();
            return true;
        }

        internal void DragTo(Vector2 position, GameObject target = null)
        {
            if (dragSource < 0 || !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, position, null, out Vector2 local))
                return;

            ghost.anchoredPosition = local;
            ShowItemTooltip(shift.ItemAt(dragSource), local + new Vector2(-cellSize / 2, cellSize / 2));
            int hoveredOrder = FindOrderDrop(target, position, out int order) ? order : -1;
            if (hoveredOrder != orderUnderDrag)
            {
                orderUnderDrag = hoveredOrder;
                nasana.Render(shift, selected, orderUnderDrag);
            }
        }

        internal void DropAt(PointerEventData eventData)
        {
            int from = dragSource;
            dragSource = -1;
            orderUnderDrag = -1;
            ghost.gameObject.SetActive(false);
            ClearTooltip();
            if (from < 0 || !WindowIsOpen(WindowId.Board))
                return;

            Vector2 position = eventData.position;
            GameObject target = eventData.pointerCurrentRaycast.gameObject;
            if (FindOrderDrop(target, position, out int order))
            {
                FocusWindow(WindowId.Orders);
                SubmitItem(from, order);
                return;
            }

            if (DropTouchesTrash(position))
            {
                DiscardItem(from);
                return;
            }

            if (HitsWindow(target, WindowId.Board))
            {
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

        private bool DropTouchesTrash(Vector2 position)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, position, null, out Vector2 local))
                return false;

            var carried = new Rect(local + ghost.rect.min, ghost.rect.size);
            Vector2 basketMin = root.InverseTransformPoint(trash.TransformPoint(trash.rect.min));
            Vector2 basketMax = root.InverseTransformPoint(trash.TransformPoint(trash.rect.max));
            Vector2 near = Vector2.Max(carried.min, basketMin);
            Vector2 far = Vector2.Min(carried.max, basketMax);
            if (near.x >= far.x || near.y >= far.y)
                return false;

            // Check the part of the basket touched by the item, even if the pointer is outside it.
            Vector2 overlap = (near + far) * 0.5f;
            var hit = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, root.TransformPoint(overlap))
            };
            var targets = new List<RaycastResult>();
            EventSystem.current.RaycastAll(hit, targets);
            return targets.Count > 0 && HitsWindow(targets[0].gameObject, WindowId.Board);
        }

        private bool FindOrderDrop(GameObject target, Vector2 position, out int order)
        {
            order = -1;
            return HitsWindow(target, WindowId.Orders) && nasana.TryFindOrder(shift, position, out order);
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
            if (shift.TodaysOrdersDone && shift.ItemAt(to) != Item.Empty)
            {
                audio.PlayClick();
                speech.Show(Shift.AfterWorkMergeHint);
                feedback.text = string.Empty;
                Refresh();
                return;
            }

            BoardMove move = BoardMove.None;
            Apply(() => shift.MoveOrMerge(from, to, out move));
            if (move is BoardMove.Merged or BoardMove.Rejected or BoardMove.Exhausted)
            {
                bool merged = move == BoardMove.Merged;
                cells[to].PlayMergeFeedback(merged);
                audio.Play(merged ? GameSound.MergeSucceeded : GameSound.MergeRejected);
            }
            else if (move == BoardMove.Moved)
            {
                audio.Play(GameSound.ItemPlaced);
            }

            if (move == BoardMove.Exhausted)
                ShowFatigueHint();
        }

        private void ShowFatigueHint() =>
            speech.Show(shift.Energy == 0 && shift.Mood == 0 ? HeroSpeech.Exhausted : HeroSpeech.Tired);

        private void SubmitItem(int slot, int order)
        {
            Apply(() =>
            {
                string result = shift.Submit(slot, order);
                if (shift.StatusAt(order) == OrderStatus.Delivered)
                {
                    nasana.ShowDeliveryFeedback(order);
                    audio.Play(GameSound.OrderDelivered);
                }
                else
                {
                    nasana.ShakeOrder(order);
                    audio.Play(GameSound.MergeRejected);
                }

                return result;
            });

            if (shift.Day == Week.FirstDay && CanEndWorkday && !endWorkdayArrow.IsVisible)
                AnnounceFirstDayEnd();
        }

        private void AnnounceFirstDayEnd()
        {
            chat.ReceiveLenaMessage(shift, "Кажется, на сегодня закончили. Нажми на кнопку " +
                "\"Завершить рабочий день\", чтобы перейти к следующему дню");
            ChangeWindow(WindowId.Puddle, WindowState.Open);
            endWorkdayArrow.Show(new Vector2((endWorkday.rect.width - GuideArrow.Width) / 2, -46));
        }

        private void ClickTrash()
        {
            FocusWindow(WindowId.Board);
            if (selected < 0)
            {
                audio.PlayClick();
                feedback.text = "Перетащи лишний предмет в корзину или сначала выбери его на доске.";
                RefreshWindows();
                return;
            }

            int slot = selected;
            selected = -1;
            DiscardItem(slot);
        }

        private void DiscardItem(int slot)
        {
            int occupied = shift.Occupied;
            Apply(() => shift.Discard(slot));
            if (shift.Occupied < occupied)
                audio.Play(GameSound.Trash);
        }

        private void Apply(Func<string> action)
        {
            int previousDay = shift.Day;
            int previousEnergy = shift.Energy;
            int previousMood = shift.Mood;
            int previousOverdue = shift.Overdue;
            string result = action();
            if (shift.Overdue > previousOverdue)
            {
                result = "Вышел срок заказа. " + result;
                OpenBossGate();
            }

            RefreshWithChat(result);
            if (shift.Day == previousDay)
            {
                ShowRecoveryNotice(shift.Energy - previousEnergy, shift.Mood - previousMood);
                bool spentLastResource = (previousEnergy > 0 && shift.Energy == 0)
                    || (previousMood > 0 && shift.Mood == 0);
                if (spentLastResource && !room.IsOpen && workIntro == WorkIntroStep.None && shift.Phase == ShiftPhase.Playing
                    && !chat.WaitingForBossReply)
                    ShowFatigueHint();
            }
        }

        private void OnSocialReply(bool aggressive)
        {
            FocusWindow(WindowId.Puddle);
            Apply(() => shift.ReplyToColleague(aggressive));
        }

        private void OpenBossGate()
        {
            room.Close();
            speech.Hide();
            ClearHeldItem();
            taskbar.SetLauncher(false);
            EventSystem.current?.SetSelectedGameObject(null);
            bossGate.SetAsLastSibling();
            bossGate.gameObject.SetActive(true);
            DesktopWindow puddle = windows[(int)WindowId.Puddle];
            puddle.Bounds.SetParent(bossGate, false);
            puddle.SetState(WindowState.Open);
            puddle.LockControls(true);
            chat.ShowBossWarning(shift, CloseBossGate);
            FocusWindow(WindowId.Puddle);
            audio.Play(GameSound.Deadline);
        }

        private void CloseBossGate()
        {
            DesktopWindow puddle = windows[(int)WindowId.Puddle];
            puddle.Bounds.SetParent(workspace, false);
            puddle.Bounds.SetAsLastSibling();
            puddle.LockControls(false);
            bossGate.gameObject.SetActive(false);
            RefreshWithChat(feedback.text);
        }

        private void RefreshWithChat(string result)
        {
            bool newCall = shift.Phase == ShiftPhase.Playing && !room.AwaitingWorkMessage && chat.Advance(shift);
            if (!chat.HasPendingReplies && shift.TryCompleteWeek())
                revealResultsAt = Time.time + NasanaOrders.DeliveryFeedbackSeconds;

            feedback.text = newCall ? result + " Звонок в Puddle." : result;
            Refresh();
        }

        private void ClearOrderNotices()
        {
            unreadOrders = false;
            taskbar.ClearOrdersFlash();
        }

        private void Refresh()
        {
            if (nasana.TrackArrivals(shift))
            {
                unreadOrders = true;
                taskbar.FlashOrders();
            }
            RefreshWindows();
            taskbar.RenderTray(shift);
            bool canEndWorkday = CanEndWorkday;
            endWorkdayUnavailable.gameObject.SetActive(!canEndWorkday);
            endWorkdayCaption.color = canEndWorkday ? Palette.Ink : Palette.Muted;
            room.Refresh(shift);
            occupancy.text = $"Занято {shift.Occupied} / {Shift.SlotCount}";
            RefreshTrashHint();
            mergeResourceIcon.sprite = itemArt.Icon(shift.Mood > 0 ? BoardIcon.Mood : BoardIcon.Energy);
            mergeResourceIcon.enabled = mergeResourceIcon.sprite != null;

            for (int i = 0; i < supplyNames.Length; i++)
            {
                supplyNames[i].text = $"Доступно {shift.OpenIngredientCount((Generator)i)}";
                supplyButtons[i].interactable = shift.Phase == ShiftPhase.Playing;
            }
            if (generatorHelp.IsOpen)
                RenderPicker();
            if (catalogWindow.IsOpen)
                catalog.Render(shift);

            for (int i = 0; i < cells.Length; i++)
                cells[i].Render(shift.ItemAt(i), selected == i, dragSource == i);

            nasana.Render(shift, selected, orderUnderDrag);
            chat.RefreshOrders(shift);

            RenderOverlay();
        }

        private void RefreshTrashHint()
        {
            bool full = shift.Occupied == Shift.SlotCount && shift.Phase == ShiftPhase.Playing
                && WindowIsOpen(WindowId.Board) && !room.IsOpen && !chat.WaitingForBossReply;
            if (full && !trashArrow.IsVisible)
            {
                trashArrow.Show(new Vector2((trash.rect.width - GuideArrow.Width) / 2, -52));
                speech.Show(TrashHint, 0);
            }
            else if (!full && trashArrow.IsVisible)
            {
                trashArrow.Hide();
                if (speech.IsShowing(TrashHint))
                    speech.Hide();
            }
        }

        private void RenderOverlay()
        {
            bool showLoss = shift.Phase == ShiftPhase.Lost && !chat.WaitingForBossReply && !reviewingOrders;
            overlay.gameObject.SetActive(showLoss);
            overlayCompleted.gameObject.SetActive(shift.Delivered > 0);
            if (showLoss)
            {
                overlayTitle.text = "Премия сгорела";
                overlayMessage.text = "Три заказа просрочены. Кот останется без подарка...";
                overlayButton.text = "Начать день заново";
            }

            RenderVictoryResults();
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
            portraits?.Dispose();
        }
    }
}
