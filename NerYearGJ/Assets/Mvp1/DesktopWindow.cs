using System;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class DesktopWindow
    {
        private const int TitleHeight = 30;

        private readonly RectTransform workspace;
        private readonly RectTransform titleBar;
        private readonly UnityEngine.UI.Image titleFace;
        private readonly TextMeshProUGUI titleLabel;
        private readonly Rect initialRect;
        private readonly GameObject restoreGlyph;
        private Rect restoredRect;
        private bool maximized;

        internal DesktopWindow(RectTransform workspace, DesktopUi ui, string title, Rect initialRect,
            Action focus, Action close, Action minimize = null, Action maximize = null,
            Action<RectTransform> drawIcon = null)
        {
            this.workspace = workspace;
            this.initialRect = initialRect;
            restoredRect = initialRect;
            Bounds = DesktopUi.Box(workspace, title, initialRect.x, initialRect.y, initialRect.width, initialRect.height);
            ui.Frame(Bounds, Palette.Desktop, input: true);

            Content = DesktopUi.Box(Bounds, "Content", 0, 0, initialRect.width, initialRect.height);
            Content.anchorMin = Content.anchorMax = Content.pivot = new Vector2(0.5f, 0.5f);
            Content.anchoredPosition = Vector2.zero;

            titleBar = DesktopUi.Box(Bounds, "TitleBar", 4, 4, initialRect.width - 8, TitleHeight);
            titleFace = ui.Panel(titleBar, Palette.Pine, input: true);
            drawIcon?.Invoke(titleBar);
            float titleLeft = drawIcon == null ? 10 : 34;
            titleLabel = ui.Label(titleBar, "Title", title, new Rect(titleLeft, 3, initialRect.width - 135, 24),
                17, Palette.White, true);
            titleBar.gameObject.AddComponent<WindowTitleDrag>().Initialize(workspace, focus, MoveBy);

            RectTransform closeButton = AddControl(ui, "Close", -28, close);
            for (int i = 0; i < 2; i++)
            {
                RectTransform stroke = DesktopUi.Box(closeButton, "CrossStroke", 12.5f, 11, 14, 2);
                stroke.pivot = new Vector2(0.5f, 0.5f);
                stroke.localRotation = Quaternion.Euler(0, 0, i == 0 ? 45 : -45);
                ui.Panel(stroke, Palette.Ink);
            }

            if (maximize != null)
            {
                RectTransform button = AddControl(ui, "Maximize", -56, maximize);
                DrawMaximizeGlyph(ui, button, 7, 6, 11, 10);
                restoreGlyph = DesktopUi.Box(button, "RestoreGlyph", 5, 5, 14, 12).gameObject;
                DrawMaximizeGlyph(ui, (RectTransform)restoreGlyph.transform, 0, 2, 9, 8);
                restoreGlyph.SetActive(false);
            }

            if (minimize != null)
            {
                RectTransform button = AddControl(ui, "Minimize", -84, minimize);
                ui.Panel(DesktopUi.Box(button, "Mark", 7, 14, 11, 2), Palette.Ink);
            }
        }

        internal RectTransform Bounds { get; }
        internal RectTransform Content { get; }
        internal WindowState State { get; private set; } = WindowState.Open;
        internal bool IsOpen => State == WindowState.Open;

        private RectTransform AddControl(DesktopUi ui, string name, float rightOffset, Action action)
        {
            var button = DesktopUi.Box(titleBar, name, 0, 4, 25, 22);
            button.anchorMin = button.anchorMax = Vector2.one;
            button.anchoredPosition = new Vector2(rightOffset, -4);
            ui.Button(button, Palette.Desktop, action, out _);
            return button;
        }

        private static void DrawMaximizeGlyph(DesktopUi ui, RectTransform parent, float x, float y, float width, float height)
        {
            var glyph = DesktopUi.Box(parent, "Outline", x, y, width, height);
            ui.Panel(glyph, Palette.Ink);
            ui.Panel(DesktopUi.Box(glyph, "Interior", 1, 2, width - 2, height - 3), Palette.Desktop);
        }

        private void ApplyBounds(Rect rect)
        {
            DesktopUi.Place(Bounds, rect);
            titleBar.sizeDelta = new Vector2(rect.width - 8, TitleHeight);
        }

        private void MoveBy(Vector2 delta)
        {
            if (maximized)
                return;

            restoredRect.x = Mathf.Clamp(restoredRect.x + delta.x, 0, workspace.sizeDelta.x - restoredRect.width);
            restoredRect.y = Mathf.Clamp(restoredRect.y - delta.y, 0, workspace.sizeDelta.y - TitleHeight - 8);
            ApplyBounds(restoredRect);
        }

        internal void SetState(WindowState state)
        {
            State = state;
            Bounds.gameObject.SetActive(IsOpen);
        }

        internal void SetFocused(bool focused)
        {
            titleFace.color = focused ? Palette.Pine : Palette.InactiveTitle;
        }

        internal void SetTitle(string title) => titleLabel.text = title;

        internal void ToggleMaximized()
        {
            maximized = !maximized;
            restoreGlyph.SetActive(maximized);
            ApplyBounds(maximized ? new Rect(Vector2.zero, workspace.sizeDelta) : restoredRect);
        }

        internal void Reset(WindowState state)
        {
            maximized = false;
            if (restoreGlyph != null)
                restoreGlyph.SetActive(false);
            restoredRect = initialRect;
            ApplyBounds(restoredRect);
            SetState(state);
        }
    }
}
