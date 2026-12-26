using System;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal enum WindowId
    {
        Board,
        Orders,
        Puddle
    }

    internal enum WindowState
    {
        Open,
        Minimized,
        Closed
    }

    internal sealed class DesktopTaskbar
    {
        internal const int ProgramCount = 3;
        private const int Height = 60;
        private const int TabWidth = 144;

        private readonly RectTransform[] tabs = new RectTransform[ProgramCount];
        private readonly UnityEngine.UI.Image[] tabFaces = new UnityEngine.UI.Image[ProgramCount];
        private readonly TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[ProgramCount];
        private readonly TextMeshProUGUI[] launcherLabels = new TextMeshProUGUI[ProgramCount];
        private readonly UnityEngine.UI.Image[] energyBars = new UnityEngine.UI.Image[Shift.MaxEnergy];
        private readonly UnityEngine.UI.Image[] moodBars = new UnityEngine.UI.Image[Shift.MaxMood];
        private readonly UnityEngine.UI.Image startFace;
        private readonly RectTransform launcher;
        private readonly TextMeshProUGUI energy;
        private readonly TextMeshProUGUI mood;
        private readonly TextMeshProUGUI clock;
        private readonly TextMeshProUGUI overdue;

        internal DesktopTaskbar(RectTransform root, DesktopUi ui, Action<WindowId> selectTab,
            Action<WindowId> openWindow, Action takeBreak)
        {
            float top = root.sizeDelta.y - Height;
            var bar = DesktopUi.Box(root, "Taskbar", 0, top, root.sizeDelta.x, Height);
            ui.Frame(bar, Palette.Desktop);

            var start = DesktopUi.Box(bar, "Start", 12, 12, 106, 36);
            ui.Button(start, Palette.People, () => SetLauncher(!launcher.gameObject.activeSelf), out startFace);
            DrawStartIcon(ui, start);
            ui.Label(start, "Caption", "Пуск", new Rect(37, 3, 60, 30), 17, Palette.Ink, true);

            for (int i = 0; i < tabs.Length; i++)
            {
                WindowId window = (WindowId)i;
                var tab = DesktopUi.Box(bar, window.ToString(), 130 + i * (TabWidth + 6), 12, TabWidth, 36);
                ui.Button(tab, Palette.Empty, () => selectTab(window), out tabFaces[i]);
                DrawProgramIcon(ui, tab, window, 9, 9);
                tabLabels[i] = ui.Label(tab, "Caption", TitleFor(window), new Rect(33, 3, 104, 30),
                    16, Palette.Ink, true);
                tabs[i] = tab;
            }

            var cheat = DesktopUi.Box(bar, "Break", 586, 10, 182, 40);
            ui.Button(cheat, Palette.Gold, takeBreak, out _);
            ui.Label(cheat, "Caption", $"Перерыв · {Shift.BreakMinutes} мин", new Rect(10, 2, 162, 20), 15, Palette.Ink, true);
            ui.Label(cheat, "Cost", $"Энергия +{Shift.BreakEnergy} · Настроение +{Shift.BreakMood}",
                new Rect(10, 21, 162, 15), 11, Palette.Ink);

            var tray = DesktopUi.Box(bar, "Tray", 778, 9, 490, 42);
            ui.Frame(tray, Palette.Empty, inset: true);
            ui.Label(tray, "OverdueCaption", "Просрочки", new Rect(9, 3, 75, 16), 11, Palette.Muted);
            overdue = ui.Label(tray, "Overdue", "", new Rect(9, 19, 75, 18), 15, Palette.Ink, true);
            ui.Panel(DesktopUi.Box(tray, "OverdueDivider", 87, 6, 1, 30), Palette.Line);

            energy = BuildMeter(ui, tray, "Energy", 98, energyBars);
            ui.Panel(DesktopUi.Box(tray, "MoodDivider", 230, 6, 1, 30), Palette.Line);
            mood = BuildMeter(ui, tray, "Mood", 241, moodBars);

            ui.Panel(DesktopUi.Box(tray, "ClockDivider", 380, 6, 1, 30), Palette.Line);
            ui.Label(tray, "Date", "30 декабря", new Rect(390, 2, 91, 16), 11, Palette.Muted,
                alignment: TextAlignmentOptions.MidlineRight);
            clock = ui.Label(tray, "Clock", "", new Rect(390, 17, 91, 22), 19, Palette.Ink, true,
                TextAlignmentOptions.MidlineRight);

            launcher = DesktopUi.Box(root, "StartMenu", 0, 0, root.sizeDelta.x, root.sizeDelta.y);
            ui.Button(launcher, Color.clear, () => SetLauncher(false), out _, bevel: false);
            const int menuHeight = 179;
            var menu = DesktopUi.Box(launcher, "Programs", 12, top - menuHeight, 226, menuHeight);
            ui.Frame(menu, Palette.Desktop, input: true);
            var title = DesktopUi.Box(menu, "Title", 4, 4, 218, 29);
            ui.Panel(title, Palette.Pine);
            ui.Label(title, "Caption", "Программы", new Rect(10, 2, 198, 25), 15, Palette.White, true);
            for (int i = 0; i < tabs.Length; i++)
            {
                WindowId window = (WindowId)i;
                var item = DesktopUi.Box(menu, window.ToString(), 8, 41 + i * 43, 210, 38);
                ui.Button(item, Palette.Paper, () => openWindow(window), out _);
                DrawProgramIcon(ui, item, window, 10, 10);
                launcherLabels[i] = ui.Label(item, "Caption", TitleFor(window), new Rect(35, 3, 164, 32),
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
                units[i] = ui.Panel(cell, Palette.Line);
            }

            return ui.Label(tray, name, "", new Rect(x, 3, 132, 17), 13, Palette.Ink, true);
        }

        private static void RenderMeter(TextMeshProUGUI label, string name, int value, UnityEngine.UI.Image[] units, Color fill)
        {
            label.text = $"{name} {value} / {units.Length}";
            for (int i = 0; i < units.Length; i++)
                units[i].color = i < value ? fill : Palette.Line;
        }

        internal static string TitleFor(WindowId window) => window switch
        {
            WindowId.Board => "DOSka",
            WindowId.Orders => "Nasana",
            _ => "Puddle"
        };

        internal static void DrawProgramIcon(DesktopUi ui, RectTransform parent, WindowId window, float x, float y,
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
                default:
                    ui.Panel(icon, Palette.Phenomenon);
                    ui.Panel(DesktopUi.Box(icon, "Bubble", 3, 3, 12, 9), Palette.PineLight);
                    ui.Panel(DesktopUi.Box(icon, "Tail", 5, 12, 3, 3), Palette.PineLight);
                    ui.Panel(DesktopUi.Box(icon, "Text", 5, 6, 8, 2), Palette.White);
                    break;
            }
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

        internal void RenderTabs(DesktopWindow[] windows, WindowId focusedWindow, int unread, bool hasCall)
        {
            int visible = 0;
            for (int i = 0; i < windows.Length; i++)
            {
                WindowState state = windows[i].State;
                bool active = state == WindowState.Open && (WindowId)i == focusedWindow;
                tabs[i].gameObject.SetActive(state != WindowState.Closed);
                if (state != WindowState.Closed)
                {
                    tabs[i].anchoredPosition = new Vector2(130 + visible * (TabWidth + 6), -12);
                    visible++;
                }

                bool notification = (WindowId)i == WindowId.Puddle && (unread > 0 || hasCall);
                tabFaces[i].color = active ? Palette.PineLight : notification ? Palette.Material : Palette.Empty;
                tabLabels[i].color = active ? Palette.White : Palette.Ink;
            }

            string puddleTitle = unread > 0 ? $"Puddle ({unread})" : "Puddle";
            tabLabels[(int)WindowId.Puddle].text = hasCall ? "Puddle !" : puddleTitle;
            launcherLabels[(int)WindowId.Puddle].text = hasCall ? "Puddle · звонок" : puddleTitle;
        }

        internal void RenderTray(Shift shift)
        {
            clock.text = Shift.Clock(shift.Minute);
            RenderMeter(energy, "Энергия", shift.Energy, energyBars, Palette.PineLight);
            RenderMeter(mood, "Настроение", shift.Mood, moodBars, Palette.Gold);
            overdue.text = $"{shift.Overdue} / {Shift.MaxOverdue}";
            overdue.color = shift.Overdue > 0 ? Palette.Warning : Palette.Ink;
        }
    }
}
