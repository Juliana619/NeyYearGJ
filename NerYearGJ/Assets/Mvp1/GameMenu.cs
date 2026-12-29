using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace NewYearHustle
{
    internal sealed class GameMenu
    {
        private enum Page
        {
            Main,
            Playing,
            Paused,
            Settings
        }

        private readonly GameAudio audio;
        private readonly RectTransform gameplay;
        private readonly CanvasGroup gameInput;
        private readonly RectTransform main;
        private readonly RectTransform mainDialog;
        private readonly TitleArtwork artwork;
        private readonly RectTransform pause;
        private readonly RectTransform pauseButtons;
        private readonly UnityEngine.UI.Button testNextDay;
        private readonly RectTransform settings;
        private readonly RectTransform settingsDialog;
        private Action leaveAfterSwat;

        private Page page;
        private Page settingsReturn;
        private bool holdsPause;
        private float resumeTimeScale;

        internal bool IsPlaying => page == Page.Playing;

        internal GameMenu(RectTransform gameplay, DesktopUi ui, GameAudio audio, Action play,
            Action leaveShift, Action exitGame, Action skipDayForTesting = null)
        {
            this.gameplay = gameplay;
            this.audio = audio;
            gameInput = gameplay.gameObject.AddComponent<CanvasGroup>();

            RectTransform root = Stretch(gameplay.parent, "GameMenu");
            main = Stretch(root, "MainMenu");
            ui.Panel(main, Palette.Ink, input: true);
            artwork = new TitleArtwork(Center(main, "Artwork", TitleArtwork.Width, TitleArtwork.Height), ui);
            mainDialog = Dialog(main, ui, "TitleWindow", "Главное меню", 414, 294);
            mainDialog.anchoredPosition = TitleArtwork.MonitorCenter;
            Button(mainDialog, ui, "Play", "Играть", new Rect(32, 71, 350, 52), Palette.People, () =>
            {
                audio.StartMusic();
                LeaveMain(play);
            });
            Button(mainDialog, ui, "Settings", "Настройки", new Rect(32, 141, 350, 52), Palette.Empty, ShowSettings);
            Button(mainDialog, ui, "Exit", "Выход", new Rect(32, 211, 350, 52), Palette.Empty, () => LeaveMain(exitGame));

            pause = Stretch(root, "PauseMenu");
            ui.Button(pause, new Color(0, 0, 0, 0.90f), ResumeFromPause, out _, bevel: false, clickSound: false).transition =
                UnityEngine.UI.Selectable.Transition.None;
            int pauseWidth = skipDayForTesting == null ? 284 : 352;
            pauseButtons = Center(pause, "PauseButtons", pauseWidth, skipDayForTesting == null ? 120 : 188);
            Button(pauseButtons, ui, "Settings", "Настройки", new Rect(0, 0, pauseWidth, 52), Palette.People, ShowSettings);
            Button(pauseButtons, ui, "MainMenu", "Выйти в меню", new Rect(0, 68, pauseWidth, 52), Palette.Empty, leaveShift);
            if (skipDayForTesting != null)
                testNextDay = Button(pauseButtons, ui, "TestNextDay", "Перейти к следующему дню",
                    new Rect(0, 136, pauseWidth, 52), Palette.Gold, skipDayForTesting);

            settings = Stretch(root, "SettingsMenu");
            var blocker = ui.Panel(settings, Color.clear, input: true);
            blocker.canvasRenderer.cullTransparentMesh = false;
            settingsDialog = Dialog(settings, ui, "SettingsWindow", "Настройки", 484, 304);
            VolumeSlider(settingsDialog, ui, "Effects", "Громкость звука", 60, audio.EffectsVolume,
                audio.SetEffectsVolume, audio.PlayClick);
            VolumeSlider(settingsDialog, ui, "Music", "Громкость музыки", 143, audio.MusicVolume,
                audio.SetMusicVolume);
            Button(settingsDialog, ui, "Back", "Назад", new Rect(318, 239, 140, 42), Palette.People, CloseSettings);

            Show(Page.Main);
        }

        private static RectTransform Stretch(Transform parent, string name)
        {
            RectTransform rect = DesktopUi.Box(parent, name, 0, 0, 0, 0);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static RectTransform Center(RectTransform parent, string name, float width, float height)
        {
            RectTransform rect = DesktopUi.Box(parent, name, 0, 0, width, height);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        private static RectTransform Dialog(RectTransform parent, DesktopUi ui, string name, string title,
            float width, float height)
        {
            RectTransform window = Center(parent, name, width, height);
            ui.Frame(window, Palette.Desktop, input: true);
            RectTransform titlebar = DesktopUi.Box(window, "TitleBar", 4, 4, width - 8, 39);
            ui.Panel(titlebar, Palette.Pine);
            ui.Label(titlebar, "Title", title, new Rect(12, 2, width - 32, 35), 22, Palette.White, true);
            return window;
        }

        private UnityEngine.UI.Button Button(RectTransform parent, DesktopUi ui, string name, string caption, Rect bounds,
            Color fill, Action action)
        {
            RectTransform rect = DesktopUi.Box(parent, name, bounds.x, bounds.y, bounds.width, bounds.height);
            var button = ui.Button(rect, fill, action, out _);
            ui.Label(rect, "Caption", caption, new Rect(8, 2, bounds.width - 16, bounds.height - 4),
                19, Palette.Ink, true, TextAlignmentOptions.Center);
            return button;
        }

        private static void VolumeSlider(RectTransform parent, DesktopUi ui, string name,
            string caption, float top, int initial, Action<int> changed, Action preview = null)
        {
            const float width = 432;
            RectTransform row = DesktopUi.Box(parent, name, 26, top, width, 64);
            ui.Label(row, "Label", caption, new Rect(0, 0, width - 68, 25), 17, Palette.Ink, true);
            TextMeshProUGUI percent = ui.Label(row, "Value", initial + "%", new Rect(width - 62, 0, 62, 25),
                17, Palette.Ink, true, TextAlignmentOptions.MidlineRight);

            RectTransform bounds = DesktopUi.Box(row, "Slider", 0, 27, width, 34);
            var hit = ui.Panel(bounds, Color.clear, input: true);
            hit.canvasRenderer.cullTransparentMesh = false;
            ui.Frame(DesktopUi.Box(bounds, "Track", 0, 10, width, 14), Palette.Line, inset: true);
            RectTransform fillArea = DesktopUi.Box(bounds, "FillArea", 2, 12, width - 4, 10);
            RectTransform fill = Stretch(fillArea, "Fill");
            ui.Panel(fill, Palette.PineLight);

            RectTransform handleArea = DesktopUi.Box(bounds, "HandleArea", 10, 4, width - 20, 26);
            RectTransform handle = DesktopUi.Box(handleArea, "Handle", 0, 0, 20, 26);
            handle.anchorMin = Vector2.zero;
            handle.anchorMax = new Vector2(0, 1);
            handle.pivot = new Vector2(0.5f, 0.5f);
            handle.sizeDelta = new Vector2(20, 0);
            handle.anchoredPosition = Vector2.zero;
            UnityEngine.UI.Image thumb = ui.Frame(handle, Palette.People, input: true);
            ui.Panel(DesktopUi.Box(handle, "Grip", 9, 6, 2, 14), Palette.Edge);

            var slider = bounds.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.targetGraphic = thumb;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.minValue = 0;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(initial);
            slider.onValueChanged.AddListener(value =>
            {
                int level = Mathf.RoundToInt(value);
                percent.text = level + "%";
                changed(level);
            });

            if (preview != null)
            {
                var pointer = bounds.gameObject.AddComponent<EventTrigger>();
                var release = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
                release.callback.AddListener(_ => preview());
                pointer.triggers.Add(release);
            }
        }

        internal void Tick()
        {
            if (!main.gameObject.activeSelf)
                return;

            if (leaveAfterSwat == null && Pointer.current?.press.wasPressedThisFrame == true)
                artwork.Swat();
            artwork.Tick(Time.unscaledDeltaTime);

            if (leaveAfterSwat != null && artwork.CanLeave)
            {
                Action leave = leaveAfterSwat;
                leaveAfterSwat = null;
                leave();
            }
        }

        private void LeaveMain(Action action)
        {
            if (leaveAfterSwat != null)
                return;

            artwork.SwatIfIdle();
            leaveAfterSwat = action;
        }

        internal void BeginPlaying()
        {
            audio.StartMusic();
            Show(Page.Playing);
        }

        internal void ShowMain()
        {
            audio.SaveSettings();
            Show(Page.Main);
        }

        internal void ShowPause(bool canSkipDayForTesting = false)
        {
            if (testNextDay != null)
                testNextDay.interactable = canSkipDayForTesting;
            audio.PlayClick();
            Show(Page.Paused);
        }

        internal void Back()
        {
            if (page == Page.Settings)
            {
                audio.PlayClick();
                CloseSettings();
            }
            else if (page == Page.Paused)
            {
                ResumeFromPause();
            }
        }

        private void ResumeFromPause()
        {
            audio.PlayClick();
            Show(Page.Playing);
        }

        private void ShowSettings()
        {
            if (leaveAfterSwat != null)
                return;

            settingsReturn = page;
            audio.StartMusic();
            Show(Page.Settings);
        }

        private void CloseSettings()
        {
            audio.SaveSettings();
            Show(settingsReturn);
        }

        private void Show(Page next)
        {
            page = next;
            bool showMain = page == Page.Main || (page == Page.Settings && settingsReturn == Page.Main);
            bool showPause = page == Page.Paused || (page == Page.Settings && settingsReturn == Page.Paused);
            if (showPause && !holdsPause)
            {
                holdsPause = true;
                resumeTimeScale = Time.timeScale;
                Time.timeScale = 0;
            }
            else if (!showPause)
            {
                ReleasePause();
            }

            gameplay.gameObject.SetActive(!showMain);
            gameInput.interactable = gameInput.blocksRaycasts = IsPlaying;
            main.gameObject.SetActive(showMain);
            if (!showMain)
                artwork.Reset();
            mainDialog.gameObject.SetActive(page == Page.Main);
            pause.gameObject.SetActive(showPause);
            pauseButtons.gameObject.SetActive(page == Page.Paused);
            settingsDialog.anchoredPosition = showMain ? TitleArtwork.MonitorCenter : Vector2.zero;
            settings.gameObject.SetActive(page == Page.Settings);
            EventSystem.current?.SetSelectedGameObject(null);
        }

        internal void ReleasePause()
        {
            if (!holdsPause)
                return;

            Time.timeScale = resumeTimeScale;
            holdsPause = false;
        }
    }
}

