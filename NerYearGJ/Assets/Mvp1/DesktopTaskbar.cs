using System;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal enum WindowId
    {
        Board,
        Orders
    }

    internal enum WindowState
    {
        Open,
        Minimized,
        Closed
    }

    internal sealed class DesktopTaskbar
    {
        private const int Height = 60;
        private const int TabWidth = 144;

        private readonly RectTransform[] tabs = new RectTransform[2];
        private readonly UnityEngine.UI.Image[] tabFaces = new UnityEngine.UI.Image[2];
        private readonly TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[2];
        private readonly UnityEngine.UI.Image[] energyBars = new UnityEngine.UI.Image[Shift.MaxEnergy];
        private readonly UnityEngine.UI.Image startFace;
        private readonly RectTransform launcher;
        private readonly TextMeshProUGUI energy;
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

            var cheat = DesktopUi.Box(bar, "Break", 730, 10, 168, 40);
            ui.Button(cheat, Palette.Gold, takeBreak, out _);
            ui.Label(cheat, "Caption", "Перерыв", new Rect(10, 2, 148, 20), 15, Palette.Ink, true);
            ui.Label(cheat, "Cost", $"+{Shift.BreakEnergy} энергии · {Shift.BreakMinutes} мин",
                new Rect(10, 21, 148, 15), 12, Palette.Ink);

            var tray = DesktopUi.Box(bar, "Tray", 908, 9, 360, 42);
            ui.Frame(tray, Palette.Empty, inset: true);
            ui.Label(tray, "OverdueCaption", "Просрочки", new Rect(9, 3, 85, 16), 11, Palette.Muted);
            overdue = ui.Label(tray, "Overdue", "", new Rect(9, 19, 85, 18), 15, Palette.Ink, true);
            ui.Panel(DesktopUi.Box(tray, "OverdueDivider", 98, 6, 1, 30), Palette.Line);

            energy = ui.Label(tray, "Energy", "", new Rect(108, 3, 140, 17), 13, Palette.Ink, true);
            for (int i = 0; i < energyBars.Length; i++)
            {
                var cell = DesktopUi.Box(tray, "EnergyUnit", 108 + i * 22, 24, 18, 9);
                energyBars[i] = ui.Panel(cell, Palette.PineLight);
            }

            ui.Panel(DesktopUi.Box(tray, "ClockDivider", 250, 6, 1, 30), Palette.Line);
            ui.Label(tray, "Date", "30 декабря", new Rect(260, 2, 91, 16), 11, Palette.Muted,
                alignment: TextAlignmentOptions.MidlineRight);
            clock = ui.Label(tray, "Clock", "", new Rect(260, 17, 91, 22), 19, Palette.Ink, true,
                TextAlignmentOptions.MidlineRight);

            launcher = DesktopUi.Box(root, "StartMenu", 0, 0, root.sizeDelta.x, root.sizeDelta.y);
            ui.Button(launcher, Color.clear, () => SetLauncher(false), out _, bevel: false);
            var menu = DesktopUi.Box(launcher, "Programs", 12, top - 136, 226, 136);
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
                ui.Label(item, "Caption", TitleFor(window), new Rect(35, 3, 164, 32), 16, Palette.Ink, true);
            }
            SetLauncher(false);
        }

        internal static string TitleFor(WindowId window) => window == WindowId.Board ? "Доска" : "Заказы";

        internal static void DrawProgramIcon(DesktopUi ui, RectTransform parent, WindowId window, float x, float y)
        {
            var icon = DesktopUi.Box(parent, "ProgramIcon", x, y, 18, 18);
            ui.Panel(icon, window == WindowId.Board ? Palette.People : Palette.Material);
            if (window == WindowId.Board)
            {
                for (int i = 0; i < 4; i++)
                    ui.Panel(DesktopUi.Box(icon, "Square", 3 + i % 2 * 7, 3 + i / 2 * 7, 5, 5), Palette.Pine);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                    ui.Panel(DesktopUi.Box(icon, "Line", 3, 4 + i * 4, 12, 2), Palette.Warning);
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

        internal void RenderTabs(WindowState board, WindowState orders, WindowId focusedWindow)
        {
            bool boardTabVisible = board != WindowState.Closed;
            RenderTab(WindowId.Board, board, focusedWindow, 130);
            RenderTab(WindowId.Orders, orders, focusedWindow, boardTabVisible ? 130 + TabWidth + 6 : 130);
        }

        private void RenderTab(WindowId window, WindowState state, WindowId focusedWindow, float x)
        {
            int index = (int)window;
            bool active = state == WindowState.Open && focusedWindow == window;
            tabs[index].gameObject.SetActive(state != WindowState.Closed);
            tabs[index].anchoredPosition = new Vector2(x, -12);
            tabFaces[index].color = active ? Palette.PineLight : Palette.Empty;
            tabLabels[index].color = active ? Palette.White : Palette.Ink;
        }

        internal void RenderTray(Shift shift)
        {
            clock.text = Shift.Clock(shift.Minute);
            energy.text = $"Энергия {shift.Energy} / {Shift.MaxEnergy}";
            overdue.text = $"{shift.Overdue} / {Shift.MaxOverdue}";
            overdue.color = shift.Overdue > 0 ? Palette.Warning : Palette.Ink;
            for (int i = 0; i < energyBars.Length; i++)
                energyBars[i].color = i < shift.Energy ? Palette.PineLight : Palette.Line;
        }
    }
}
