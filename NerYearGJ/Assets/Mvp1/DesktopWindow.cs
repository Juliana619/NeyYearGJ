using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class DesktopWindow
    {
        private const int TitleHeight = 30;
        private const float SnapDistance = 16;

        private readonly RectTransform workspace;
        private readonly RectTransform titleBar;
        private readonly UnityEngine.UI.Image titleFace;
        private readonly TextMeshProUGUI titleLabel;
        private readonly Rect initialRect;
        private readonly GameObject restoreGlyph;
        private readonly List<UnityEngine.UI.Button> controls = new();
        private Rect restoredRect;
        private Vector2 dragPosition;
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
            titleLabel = ui.DisplayLabel(titleBar, "Title", title, new Rect(titleLeft, 3, initialRect.width - 135, 24),
                17, Palette.White, true);
            titleBar.gameObject.AddComponent<WindowTitleDrag>().Initialize(workspace, focus, BeginMove, MoveBy);

            CloseBounds = AddControl(ui, "Close", -28, close);
            for (int i = 0; i < 2; i++)
            {
                RectTransform stroke = DesktopUi.Box(CloseBounds, "CrossStroke", 12.5f, 11, 14, 2);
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
                RectTransform button = AddControl(ui, "Minimize", maximize == null ? -56 : -84, minimize);
                ui.Panel(DesktopUi.Box(button, "Mark", 7, 14, 11, 2), Palette.Ink);
            }
        }

        internal RectTransform Bounds { get; }
        internal RectTransform CloseBounds { get; }
        internal RectTransform Content { get; }
        internal WindowState State { get; private set; } = WindowState.Open;
        internal bool IsOpen => State == WindowState.Open;

        private RectTransform AddControl(DesktopUi ui, string name, float rightOffset, Action action)
        {
            var button = DesktopUi.Box(titleBar, name, 0, 4, 25, 22);
            button.anchorMin = button.anchorMax = Vector2.one;
            button.anchoredPosition = new Vector2(rightOffset, -4);
            controls.Add(ui.Button(button, Palette.Desktop, action, out _));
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

        private void BeginMove() => dragPosition = restoredRect.position;

        private void MoveBy(Vector2 delta)
        {
            if (maximized)
                return;

            float right = Mathf.Max(0, workspace.rect.width - restoredRect.width);
            float bottom = Mathf.Max(0, workspace.rect.height - restoredRect.height);
            dragPosition.x = Mathf.Clamp(dragPosition.x + delta.x, 0, right);
            dragPosition.y = Mathf.Clamp(dragPosition.y - delta.y, 0, workspace.rect.height - TitleHeight - 8);
            restoredRect.position = new Vector2(SnapToEdge(dragPosition.x, right), SnapToEdge(dragPosition.y, bottom));
            ApplyBounds(restoredRect);
        }

        private static float SnapToEdge(float position, float farEdge)
        {
            if (position <= SnapDistance)
                return 0;

            return Mathf.Abs(position - farEdge) <= SnapDistance ? farEdge : position;
        }

        internal void SetState(WindowState state)
        {
            State = state;
            Bounds.gameObject.SetActive(IsOpen);
        }

        internal void LockControls(bool locked)
        {
            foreach (var control in controls)
                control.interactable = !locked;
        }

        internal void SetFocused(bool focused)
        {
            titleFace.color = focused ? Palette.Pine : Palette.InactiveTitle;
        }

        internal void SetTitle(string title) => titleLabel.text = title;

        internal void PlaceLeftOf(DesktopWindow neighbor)
        {
            if (maximized)
                ToggleMaximized();

            const float gap = 8;
            float maxX = Mathf.Max(0, workspace.rect.width - restoredRect.width);
            float maxY = Mathf.Max(0, workspace.rect.height - restoredRect.height);
            restoredRect.x = Mathf.Clamp(neighbor.Bounds.anchoredPosition.x - restoredRect.width - gap, 0, maxX);
            restoredRect.y = Mathf.Clamp(restoredRect.y, 0, maxY);
            ApplyBounds(restoredRect);
        }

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
