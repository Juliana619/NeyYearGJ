using System;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal enum WindowId
    {
        Board,
        Orders,
        Puddle,
        Pictures,
        Player
    }

    internal enum WindowState
    {
        Open,
        Minimized,
        Closed
    }

    internal sealed class DesktopTaskbar
    {
        internal const int ProgramCount = 5;
        private const int Height = 60;
        private const int TabWidth = 144;
        private const int TabGap = 6;
        private const int TabStart = 130;
        private const int TabSpace = 450;
        private const int PuddleIndex = (int)WindowId.Puddle;
        private const int OrdersIndex = (int)WindowId.Orders;
        private const int BadgeWidth = 18;
        private const int MeterSegments = 6;
        private static readonly int[] CompactTabWidths = { 78, 82, 91, 99, 76 };

        private readonly RectTransform[] tabs = new RectTransform[ProgramCount];
        private readonly RectTransform[] tabIcons = new RectTransform[ProgramCount];
        private readonly UnityEngine.UI.Image[] tabFaces = new UnityEngine.UI.Image[ProgramCount];
        private readonly TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[ProgramCount];
        private readonly TextMeshProUGUI[] launcherLabels = new TextMeshProUGUI[ProgramCount];
        private readonly UnityEngine.UI.Image puddleBadge;
        private readonly TextMeshProUGUI puddleBadgeLabel;
        private readonly UnityEngine.UI.Image[] energyBars = new UnityEngine.UI.Image[MeterSegments];
        private readonly UnityEngine.UI.Image[] moodBars = new UnityEngine.UI.Image[MeterSegments];
        private readonly UnityEngine.UI.Image startFace;
        private readonly RectTransform launcher;
        private readonly TextMeshProUGUI energy;
        private readonly TextMeshProUGUI mood;
        private readonly TextMeshProUGUI clock;
        private readonly TextMeshProUGUI date;
        private readonly TextMeshProUGUI overdue;
        private bool blinkingPuddle;
        private float puddleAlertAt;
        private float ordersAlertAt;
        private float ordersAlertUntil;
        private bool ordersUnread;
        private bool ordersFocused;

        internal DesktopTaskbar(RectTransform root, DesktopUi ui, Action<WindowId> selectTab,
            Action<WindowId> openWindow, Action takeBreak, Action minimizeAll)
        {
            float top = root.sizeDelta.y - Height;
            var bar = DesktopUi.Box(root, "Taskbar", 0, top, root.sizeDelta.x, Height);
            ui.Frame(bar, Palette.Desktop);

            var start = DesktopUi.Box(bar, "Start", 12, 12, 106, 36);
            ui.Button(start, Palette.People, () => SetLauncher(!launcher.gameObject.activeSelf), out startFace);
            DrawStartIcon(ui, start);
            ui.DisplayLabel(start, "Caption", "Пуск", new Rect(37, 3, 60, 30), 17, Palette.Ink, true);

            for (int i = 0; i < tabs.Length; i++)
            {
                WindowId window = (WindowId)i;
                var tab = DesktopUi.Box(bar, window.ToString(), TabStart + i * (TabWidth + TabGap), 12, TabWidth, 36);
                ui.Button(tab, Palette.Empty, () => selectTab(window), out tabFaces[i]);
                tabIcons[i] = DrawProgramIcon(ui, tab, window, 9, 9);
                tabLabels[i] = ui.DisplayLabel(tab, "Caption", TitleFor(window), new Rect(33, 3, 104, 30),
                    16, Palette.Ink, true);
                tabLabels[i].enableAutoSizing = true;
                tabLabels[i].fontSizeMin = 12;
                tabLabels[i].fontSizeMax = 16;
                tabLabels[i].overflowMode = TextOverflowModes.Ellipsis;
                tabs[i] = tab;
            }

            var unreadBadge = DesktopUi.Box(tabs[PuddleIndex], "Unread", 0, 9, BadgeWidth, 18);
            puddleBadge = ui.Panel(unreadBadge, Palette.Pine);
            puddleBadgeLabel = ui.DisplayLabel(unreadBadge, "Count", "", new Rect(0, 0, BadgeWidth, 18),
                12, Palette.White, true, TextAlignmentOptions.Center);
            puddleBadgeLabel.enableAutoSizing = true;
            puddleBadgeLabel.fontSizeMin = 8;
            puddleBadgeLabel.fontSizeMax = 12;
            unreadBadge.gameObject.SetActive(false);

            var cheat = DesktopUi.Box(bar, "Break", 586, 10, 182, 40);
            ui.Button(cheat, Palette.Gold, takeBreak, out _);
            ui.DisplayLabel(cheat, "Caption", $"Перерыв · {Shift.BreakMinutes} мин", new Rect(10, 2, 162, 20), 15, Palette.Ink, true);
            var breakCost = ui.DisplayLabel(cheat, "Cost", $"Энергия +{Shift.BreakEnergy} · Настроение +{Shift.BreakMood}",
                new Rect(10, 21, 162, 15), 11, Palette.Ink);
            breakCost.enableAutoSizing = true;
            breakCost.fontSizeMin = 9;
            breakCost.fontSizeMax = 11;

            var tray = DesktopUi.Box(bar, "Tray", 778, 9, 468, 42);
            ui.Frame(tray, Palette.Empty, inset: true);
            ui.DisplayLabel(tray, "OverdueCaption", "Просрочки", new Rect(9, 3, 75, 16), 11, Palette.Muted);
            overdue = ui.DisplayLabel(tray, "Overdue", "", new Rect(9, 19, 75, 18), 15, Palette.Ink, true);
            ui.Panel(DesktopUi.Box(tray, "OverdueDivider", 87, 6, 1, 30), Palette.Line);

            energy = BuildMeter(ui, tray, "Energy", 98, energyBars);
            ui.Panel(DesktopUi.Box(tray, "MoodDivider", 230, 6, 1, 30), Palette.Line);
            mood = BuildMeter(ui, tray, "Mood", 241, moodBars);

            ui.Panel(DesktopUi.Box(tray, "ClockDivider", 380, 6, 1, 30), Palette.Line);
            date = ui.DisplayLabel(tray, "Date", "", new Rect(388, 2, 72, 16), 11, Palette.Muted,
                alignment: TextAlignmentOptions.MidlineRight);
            clock = ui.DisplayLabel(tray, "Clock", "", new Rect(388, 17, 72, 22), 19, Palette.Ink, true,
                TextAlignmentOptions.MidlineRight);

            var minimize = DesktopUi.Box(bar, "MinimizeAll", root.sizeDelta.x - 26, 9, 17, 42);
            ui.Button(minimize, Palette.Empty, minimizeAll, out _);
            ui.Panel(DesktopUi.Box(minimize, "Line", 7, 9, 2, 24), Palette.Edge);
            var minimizeTip = DesktopUi.Box(minimize, "Tooltip", -198, -35, 217, 29);
            ui.Frame(minimizeTip, Palette.Warm, inset: true);
            ui.Label(minimizeTip, "Caption", "Свернуть все приложения", new Rect(8, 2, 201, 25), 14, Palette.Ink);
            minimizeTip.gameObject.SetActive(false);
            var pointer = minimize.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            pointer.triggers.Add(new UnityEngine.EventSystems.EventTrigger.Entry
            {
                eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter,
                callback = new UnityEngine.EventSystems.EventTrigger.TriggerEvent()
            });
            pointer.triggers[0].callback.AddListener(_ => minimizeTip.gameObject.SetActive(true));
            pointer.triggers.Add(new UnityEngine.EventSystems.EventTrigger.Entry
            {
                eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit,
                callback = new UnityEngine.EventSystems.EventTrigger.TriggerEvent()
            });
            pointer.triggers[1].callback.AddListener(_ => minimizeTip.gameObject.SetActive(false));

            launcher = DesktopUi.Box(root, "StartMenu", 0, 0, root.sizeDelta.x, root.sizeDelta.y);
            ui.Button(launcher, Color.clear, () => SetLauncher(false), out _, bevel: false, clickSound: false);
            const int menuHeight = 50 + ProgramCount * 43;
            var menu = DesktopUi.Box(launcher, "Programs", 12, top - menuHeight, 226, menuHeight);
            ui.Frame(menu, Palette.Desktop, input: true);
            var title = DesktopUi.Box(menu, "Title", 4, 4, 218, 29);
            ui.Panel(title, Palette.Pine);
            ui.DisplayLabel(title, "Caption", "Программы", new Rect(10, 2, 198, 25), 15, Palette.White, true);
            for (int i = 0; i < tabs.Length; i++)
            {
                WindowId window = (WindowId)i;
                var item = DesktopUi.Box(menu, window.ToString(), 8, 41 + i * 43, 210, 38);
                ui.Button(item, Palette.Paper, () => openWindow(window), out _);
                DrawProgramIcon(ui, item, window, 10, 10);
                launcherLabels[i] = ui.DisplayLabel(item, "Caption", TitleFor(window), new Rect(35, 3, 164, 32),
                    16, Palette.Ink, true);
            }

            SetLauncher(false);
        }

        private static TextMeshProUGUI BuildMeter(DesktopUi ui, RectTransform tray, string name,
            float x, UnityEngine.UI.Image[] units)
        {
            for (int i = 0; i < units.Length; i++)
            {
                var cell = DesktopUi.Box(tray, name + "Unit", x + i * 21, 24, 17, 9);
                ui.Panel(cell, Palette.Line);
                units[i] = ui.Panel(DesktopUi.Box(cell, "Fill", 0, 0, 17, 9), Palette.PineLight);
            }

            return ui.DisplayLabel(tray, name, "", new Rect(x, 3, 132, 17), 13, Palette.Ink, true);
        }

        private static void RenderMeter(TextMeshProUGUI label, string name, int value, int maximum,
            UnityEngine.UI.Image[] units, Color fill)
        {
            label.text = $"{name} {value} / {maximum}";
            float filled = value * units.Length / (float)maximum;
            for (int i = 0; i < units.Length; i++)
            {
                units[i].color = fill;
                units[i].rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                    17 * Mathf.Clamp01(filled - i));
            }
        }

        internal static string TitleFor(WindowId window) => window switch
        {
            WindowId.Board => "DOSka",
            WindowId.Orders => "Nasana",
            WindowId.Pictures => "Картинки",
            WindowId.Player => "Плеер",
            _ => "Puddle"
        };

        internal static RectTransform DrawProgramIcon(DesktopUi ui, RectTransform parent, WindowId window, float x, float y,
            float size = 18)
        {
            var icon = DesktopUi.Box(parent, "ProgramIcon", x, y, 18, 18);
            float scale = size / 18;
            icon.localScale = new Vector3(scale, scale, 1);
            switch (window)
            {
                case WindowId.Board:
                    ui.Panel(icon, Palette.People);
                    for (int i = 0; i < 4; i++)
                        ui.Panel(DesktopUi.Box(icon, "Square", 3 + i % 2 * 7, 3 + i / 2 * 7, 5, 5), Palette.Pine);
                    break;
                case WindowId.Orders:
                    ui.Panel(icon, Palette.Material);
                    for (int i = 0; i < 3; i++)
                        ui.Panel(DesktopUi.Box(icon, "Line", 3, 4 + i * 4, 12, 2), Palette.Warning);
                    break;
                case WindowId.Pictures:
                    ui.Panel(DesktopUi.Box(icon, "TabShadow", 1, 3, 9, 6), Palette.Warning);
                    ui.Panel(DesktopUi.Box(icon, "FolderShadow", 1, 7, 17, 10), Palette.Warning);
                    ui.Panel(DesktopUi.Box(icon, "Tab", 2, 4, 7, 5), Palette.Material);
                    ui.Panel(DesktopUi.Box(icon, "Folder", 2, 8, 15, 8), Palette.Gold);
                    ui.Panel(DesktopUi.Box(icon, "Edge", 3, 9, 13, 1), Palette.Warm);
                    break;
                case WindowId.Player:
                    ui.Panel(icon, Palette.Product);
                    ui.Panel(DesktopUi.Box(icon, "Cassette", 2, 4, 14, 11), Palette.Pine);
                    ui.Panel(DesktopUi.Box(icon, "TapeWindow", 4, 6, 10, 4), Palette.White);
                    ui.Panel(DesktopUi.Box(icon, "Reel", 5, 7, 2, 2), Palette.PineLight);
                    ui.Panel(DesktopUi.Box(icon, "Reel", 11, 7, 2, 2), Palette.PineLight);
                    ui.Panel(DesktopUi.Box(icon, "Label", 5, 12, 8, 2), Palette.Phenomenon);
                    break;
                default:
                    ui.Panel(icon, Palette.Phenomenon);
                    ui.Panel(DesktopUi.Box(icon, "Bubble", 3, 3, 12, 9), Palette.PineLight);
                    ui.Panel(DesktopUi.Box(icon, "Tail", 5, 12, 3, 3), Palette.PineLight);
                    ui.Panel(DesktopUi.Box(icon, "Text", 5, 6, 8, 2), Palette.White);
                    break;
            }

            return icon;
        }

        private static void DrawStartIcon(DesktopUi ui, RectTransform parent)
        {
            var icon = DesktopUi.Box(parent, "StartIcon", 10, 8, 20, 20);
            ui.Panel(icon, Palette.Pine);
            ui.Panel(DesktopUi.Box(icon, "TopBough", 8, 3, 4, 4), Palette.White);
            ui.Panel(DesktopUi.Box(icon, "MiddleBough", 6, 7, 8, 4), Palette.White);
            ui.Panel(DesktopUi.Box(icon, "LowerBough", 4, 11, 12, 4), Palette.White);
            ui.Panel(DesktopUi.Box(icon, "Trunk", 9, 15, 2, 3), Palette.White);
        }

        internal void SetLauncher(bool open)
        {
            launcher.gameObject.SetActive(open);
            startFace.color = open ? Palette.Material : Palette.People;
        }

        internal RectTransform TabBounds(WindowId window) => tabs[(int)window];

        internal void FlashOrders()
        {
            ordersAlertAt = Time.unscaledTime;
            ordersAlertUntil = ordersAlertAt + 2.5f;
        }

        internal void ClearOrdersFlash() => ordersAlertUntil = 0;

        internal void RenderTabs(DesktopWindow[] windows, WindowId focusedWindow, int unread, bool hasCall, bool newOrders)
        {
            ordersUnread = newOrders;
            ordersFocused = focusedWindow == WindowId.Orders && windows[OrdersIndex].IsOpen;
            bool puddleNotification = unread > 0 || hasCall;
            int count = 0;
            foreach (DesktopWindow window in windows)
            {
                if (window.State != WindowState.Closed)
                    count++;
            }

            if (puddleNotification && windows[PuddleIndex].State == WindowState.Closed)
                count++;
            if (ordersUnread && windows[OrdersIndex].State == WindowState.Closed)
                count++;

            float tabWidth = Mathf.Min(TabWidth, (TabSpace + TabGap) / (float)Mathf.Max(1, count) - TabGap);
            bool compact = count == ProgramCount;
            float nextTab = TabStart;
            for (int i = 0; i < windows.Length; i++)
            {
                WindowState state = windows[i].State;
                bool active = state == WindowState.Open && (WindowId)i == focusedWindow;
                bool notification = (i == PuddleIndex && puddleNotification) || (i == OrdersIndex && ordersUnread);
                bool visible = state != WindowState.Closed || notification;
                tabs[i].gameObject.SetActive(visible);
                if (visible)
                {
                    float width = compact ? CompactTabWidths[i] : tabWidth;
                    tabs[i].anchoredPosition = new Vector2(nextTab, -12);
                    tabs[i].sizeDelta = new Vector2(width, 36);
                    tabIcons[i].anchoredPosition = compact ? new Vector2(6, -10) : new Vector2(9, -9);
                    tabIcons[i].localScale = compact ? new Vector3(15f / 18, 15f / 18, 1) : Vector3.one;
                    float labelLeft = compact ? 25 : 33;
                    float labelRight = width - 4;
                    if (i == PuddleIndex && unread > 0)
                    {
                        float badgeLeft = labelRight - BadgeWidth;
                        puddleBadge.rectTransform.anchoredPosition = new Vector2(badgeLeft, -9);
                        labelRight = badgeLeft - 2;
                    }

                    tabLabels[i].fontSizeMin = compact && i == PuddleIndex ? 11 : 12;
                    DesktopUi.Place(tabLabels[i].rectTransform, new Rect(labelLeft, 3, labelRight - labelLeft, 30));
                    nextTab += width + TabGap;
                }

                tabFaces[i].color = active ? Palette.PineLight : notification ? Palette.Material : Palette.Empty;
                tabLabels[i].color = active ? Palette.White : Palette.Ink;
            }

            bool blink = unread > 0 && !(windows[PuddleIndex].IsOpen && focusedWindow == WindowId.Puddle);
            if (blink && !blinkingPuddle)
                puddleAlertAt = Time.unscaledTime;
            blinkingPuddle = blink;
            TickNotifications();

            puddleBadge.gameObject.SetActive(unread > 0);
            puddleBadge.color = hasCall ? Palette.Warning : Palette.Pine;
            puddleBadgeLabel.text = hasCall ? $"{unread}!" : unread.ToString();
            tabLabels[PuddleIndex].text = hasCall && unread == 0 ? "Puddle !" : "Puddle";

            string puddleTitle = unread > 0 ? $"Puddle ({unread})" : "Puddle";
            launcherLabels[PuddleIndex].text = hasCall ? $"{puddleTitle} · звонок" : puddleTitle;
        }

        internal void TickNotifications()
        {
            if (blinkingPuddle)
            {
                bool highlight = Mathf.Repeat(Time.unscaledTime - puddleAlertAt, 1) < 0.6f;
                tabFaces[PuddleIndex].color = highlight ? Palette.Material : Palette.Empty;
            }

            if (tabs[OrdersIndex].gameObject.activeSelf)
            {
                bool pulse = (ordersUnread || Time.unscaledTime < ordersAlertUntil)
                    && Mathf.Repeat(Time.unscaledTime - ordersAlertAt, 0.9f) < 0.55f;
                tabFaces[OrdersIndex].color = pulse ? Palette.Gold : ordersFocused ? Palette.PineLight : Palette.Empty;
                tabLabels[OrdersIndex].color = ordersFocused && !pulse ? Palette.White : Palette.Ink;
            }
        }

        internal RectTransform EnergyBounds => energy.rectTransform;
        internal RectTransform MoodBounds => mood.rectTransform;

        internal void RenderTray(Shift shift)
        {
            date.text = $"{shift.Day} декабря";
            clock.text = Shift.Clock(shift.Minute);
            clock.color = shift.OnPace ? Palette.Ink : Palette.Warning;
            RenderMeter(energy, "Энергия", shift.Energy, Shift.MaxEnergy, energyBars, Palette.PineLight);
            RenderMeter(mood, "Настроение", shift.Mood, Shift.MaxMood, moodBars, Palette.Gold);
            overdue.text = $"{shift.Overdue} / {Shift.MaxOverdue}";
            overdue.color = shift.Overdue > 0 ? Palette.Warning : Palette.Ink;
        }
    }
}
