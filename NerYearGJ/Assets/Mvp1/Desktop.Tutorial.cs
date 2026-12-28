using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NewYearHustle
{
    public sealed partial class Desktop
    {
        private const float DoskaInstallSeconds = 1.25f;
        private const float InstallBarWidth = 316;
        private enum WorkIntroStep { None, Puddle, Download, Installing, IncomingCall, DoskaShortcut, BoardExplained }

        private WorkIntroStep workIntro;
        private bool doskaInstalled;
        private RectTransform tutorialLayer;
        private TutorialInputCover tutorialCover;
        private RectTransform tutorialTarget;
        private HeroSpeech tutorialHero;
        private HeroSpeech tutorialLena;
        private GuideArrow tutorialArrow;
        private RectTransform tutorialContinue;
        private RectTransform tutorialModal;
        private RectTransform doskaInstaller;
        private RectTransform installProgress;
        private RectTransform lenaCall;
        private float installStarted;

        private void BuildWorkTutorial()
        {
            tutorialLayer = DesktopUi.Box(root, "WorkTutorial", 0, 0, Width, Height);
            var cover = DesktopUi.Box(tutorialLayer, "PointerCover", 0, 0, Width, Height);
            ui.Panel(cover, Color.clear, input: true).canvasRenderer.cullTransparentMesh = false;
            tutorialCover = cover.gameObject.AddComponent<TutorialInputCover>();
            tutorialContinue = DesktopUi.Box(tutorialLayer, "ContinueDialogue", 0, 0, Width, Height);
            ui.Button(tutorialContinue, Color.clear, ContinueWorkDialogue, out var hit, bevel: false);
            hit.canvasRenderer.cullTransparentMesh = false;

            var speechBounds = new Rect(24, 528, 548, 92);
            PortraitArt lena = portraits.For("Лена");
            tutorialHero = new HeroSpeech(tutorialLayer, ui, speechBounds);
            tutorialLena = new HeroSpeech(tutorialLayer, ui, speechBounds, "Лена", lena);
            tutorialArrow = new GuideArrow(tutorialLayer, ui, "TutorialArrow");
            BuildTutorialPopups(lena);
            ClearWorkTutorial();
        }

        private void BuildTutorialPopups(PortraitArt lena)
        {
            tutorialModal = DesktopUi.Box(tutorialLayer, "TutorialModal", 0, 0, Width, Height);
            ui.Panel(tutorialModal, Palette.Scrim);

            doskaInstaller = BuildTutorialPopup("DoskaInstaller", "Установка DOSka", 208);
            DesktopTaskbar.DrawProgramIcon(ui, doskaInstaller, WindowId.Board, 169, 50, 58);
            ui.ReadingLabel(doskaInstaller, "Status", "Установка программы...", new Rect(22, 119, 352, 29),
                18, Palette.Ink, alignment: TextAlignmentOptions.Center);
            var track = DesktopUi.Box(doskaInstaller, "Progress", 36, 161, 324, 21);
            ui.Frame(track, Palette.Empty, inset: true);
            installProgress = DesktopUi.Box(track, "Fill", 4, 4, 0, 13);
            ui.Panel(installProgress, Palette.PineLight);

            lenaCall = BuildTutorialPopup("LenaCall", "звонок от Лена", 254);
            var portrait = new PuddlePortrait(ui, lenaCall, "LenaPortrait", new Rect(143, 52, 110, 110));
            portrait.Set("Лена", lena);
            var answer = DesktopUi.Box(lenaCall, "AnswerCall", 63, 182, 270, 48);
            ui.Button(answer, Palette.People, AnswerLena, out _);
            ui.ReadingLabel(answer, "Caption", "Поднять трубку", new Rect(7, 3, 256, 42),
                18, Palette.Ink, true, TextAlignmentOptions.Center);
        }

        private RectTransform BuildTutorialPopup(string name, string title, float height)
        {
            const float width = 396;
            var popup = DesktopUi.Box(tutorialModal, name, (Width - width) / 2, (Height - height) / 2, width, height);
            ui.Frame(popup, Palette.Desktop);
            var header = DesktopUi.Box(popup, "Title", 3, 3, width - 6, 34);
            ui.Panel(header, Palette.Pine);
            ui.DisplayLabel(header, "Caption", title, new Rect(11, 3, width - 28, 28), 18, Palette.White, true);
            return popup;
        }

        private void SetDoskaInstalled(bool installed)
        {
            doskaInstalled = installed;
            shortcuts[(int)WindowId.Board].gameObject.SetActive(installed);
        }

        private void BeginWorkTutorial()
        {
            workIntro = WorkIntroStep.Puddle;
            tutorialLayer.SetAsLastSibling();
            tutorialLayer.gameObject.SetActive(true);
            tutorialHero.Show("Кто-то что-то написал в Puddle, надо проверить", 0);
            GuideWorkInput(taskbar.TabBounds(WindowId.Puddle));
        }

        private void ClearWorkTutorial()
        {
            workIntro = WorkIntroStep.None;
            GuideWorkInput(null);
            tutorialHero.Hide();
            tutorialLena.Hide();
            tutorialContinue.gameObject.SetActive(false);
            tutorialModal.gameObject.SetActive(false);
            doskaInstaller.gameObject.SetActive(false);
            lenaCall.gameObject.SetActive(false);
            tutorialLayer.gameObject.SetActive(false);
        }

        private void GuideWorkInput(RectTransform target)
        {
            EventSystem.current?.SetSelectedGameObject(null);
            tutorialCover.Allow(target);
            tutorialTarget = target;
            PositionWorkArrow();
        }

        private void TickWorkTutorial()
        {
            if (workIntro == WorkIntroStep.Installing)
            {
                float progress = Mathf.Clamp01((Time.unscaledTime - installStarted) / DoskaInstallSeconds);
                installProgress.sizeDelta = new Vector2(InstallBarWidth * progress, installProgress.sizeDelta.y);
                if (progress >= 1)
                    RingLena();
            }

            PositionWorkArrow();
        }

        private void PositionWorkArrow()
        {
            if (tutorialTarget == null || !tutorialTarget.gameObject.activeInHierarchy)
            {
                tutorialArrow.Hide();
                return;
            }

            Rect shape = tutorialTarget.rect;
            Vector3 top = root.InverseTransformPoint(tutorialTarget.TransformPoint(new Vector3(shape.center.x, shape.yMax)));
            float x = Mathf.Clamp(top.x - root.rect.xMin - GuideArrow.Width / 2, 0, Width - GuideArrow.Width);
            float y = root.rect.yMax - top.y - GuideArrow.Height - 6;
            bool pointUp = y < 5 || workIntro == WorkIntroStep.Download;
            if (pointUp)
            {
                Vector3 bottom = root.InverseTransformPoint(
                    tutorialTarget.TransformPoint(new Vector3(shape.center.x, shape.yMin)));
                y = root.rect.yMax - bottom.y + 9;
            }

            tutorialArrow.Show(new Vector2(x, y), pointUp);
        }

        private void OnTutorialWindowOpened(WindowId window)
        {
            if (workIntro == WorkIntroStep.Puddle && window == WindowId.Puddle)
            {
                workIntro = WorkIntroStep.Download;
                tutorialHero.Hide();
                feedback.text = string.Empty;
                GuideWorkInput(chat.DoskaDownloadBounds);
            }
            else if (workIntro == WorkIntroStep.DoskaShortcut && window == WindowId.Board)
            {
                workIntro = WorkIntroStep.BoardExplained;
                GuideWorkInput(null);
                tutorialLena.Show("В этой программе ты сможешь генерировать и объединять свои идеи", 0, advanceOnTap: true);
                tutorialContinue.gameObject.SetActive(true);
            }
        }

        private void DownloadDoska()
        {
            if (workIntro != WorkIntroStep.Download)
            {
                if (doskaInstalled)
                    feedback.text = "DOSka уже установлена.";
                return;
            }

            workIntro = WorkIntroStep.Installing;
            GuideWorkInput(null);
            tutorialModal.gameObject.SetActive(true);
            doskaInstaller.gameObject.SetActive(true);
            installProgress.sizeDelta = new Vector2(0, installProgress.sizeDelta.y);
            installStarted = Time.unscaledTime;
        }

        private void RingLena()
        {
            SetDoskaInstalled(true);
            workIntro = WorkIntroStep.IncomingCall;
            doskaInstaller.gameObject.SetActive(false);
            lenaCall.gameObject.SetActive(true);
            audio.PlayNotification();
        }

        private void AnswerLena()
        {
            if (workIntro != WorkIntroStep.IncomingCall)
                return;

            lenaCall.gameObject.SetActive(false);
            tutorialModal.gameObject.SetActive(false);
            ChangeWindow(WindowId.Puddle, WindowState.Closed);
            feedback.text = string.Empty;
            workIntro = WorkIntroStep.DoskaShortcut;
            RectTransform shortcut = shortcuts[(int)WindowId.Board];
            shortcut.SetAsLastSibling();
            tutorialLena.Show("Нажми на ярлык DOSka, чтобы запустить программу", 0);
            GuideWorkInput(shortcut);
        }

        private void ContinueWorkDialogue()
        {
            if (workIntro == WorkIntroStep.BoardExplained)
                ClearWorkTutorial();
        }
    }
}
