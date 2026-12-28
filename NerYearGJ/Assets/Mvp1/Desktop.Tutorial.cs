using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NewYearHustle
{
    public sealed partial class Desktop
    {
        private const float DoskaInstallSeconds = 1.25f;
        private const float InstallBarWidth = 316;
        private static readonly int TutorialOrder = Week.IndexOfOrder(6);
        private static readonly int HintTutorialOrder = Week.IndexOfOrder(8);
        private const string AskColleaguesLine = "Если нужна помощь, то ты всегда можешь обратиться к коллегам, которые делали задачу";

        private enum WorkIntroStep
        {
            None,
            Puddle,
            Download,
            Installing,
            IncomingCall,
            DoskaShortcut,
            BoardExplained,
            NasanaShortcut,
            NasanaOrder,
            PinOrderHints,
            DrawPerson,
            OpenPeopleHelp,
            ClosePeopleHelp,
            DrawSnow,
            MergeSnowman,
            DeliverSnowman,
            CandleOrder,
            RequestHint,
            ChooseHintTask
        }

        private WorkIntroStep workIntro;
        private bool doskaInstalled;
        private RectTransform tutorialLayer;
        private TutorialInputCover tutorialCover;
        private RectTransform tutorialTarget;
        private HeroSpeech tutorialHero;
        private HeroSpeech tutorialLena;
        private GuideArrow tutorialArrow;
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

            var speechBounds = new Rect(24, 528, 548, 92);
            PortraitArt lena = portraits.For("Лена");
            tutorialHero = new HeroSpeech(tutorialLayer, ui, speechBounds);
            tutorialLena = new HeroSpeech(tutorialLayer, ui, new Rect(24, 507, 654, 113), "Лена", lena);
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
            tutorialCover.gameObject.SetActive(true);
            tutorialLayer.gameObject.SetActive(true);
            tutorialHero.Show("Кто-то что-то написал в Puddle, надо проверить", 0);
            GuideWorkInput(taskbar.TabBounds(WindowId.Puddle));
        }

        private void ClearWorkTutorial()
        {
            workIntro = WorkIntroStep.None;
            nasana.SetTutorialScrolling(true);
            GuideWorkInput();
            tutorialHero.Hide();
            tutorialLena.Hide();
            tutorialModal.gameObject.SetActive(false);
            doskaInstaller.gameObject.SetActive(false);
            lenaCall.gameObject.SetActive(false);
            tutorialLayer.gameObject.SetActive(false);
        }

        private void GuideWorkInput(params RectTransform[] targets)
        {
            EventSystem.current?.SetSelectedGameObject(null);
            tutorialCover.Allow(targets);
            tutorialCover.gameObject.SetActive(true);
            tutorialTarget = targets.Length > 0 ? targets[0] : null;
            PositionWorkArrow();
        }

        private void TickWorkTutorial()
        {
            if (workIntro == WorkIntroStep.None)
            {
                if (tutorialLayer.gameObject.activeSelf)
                {
                    tutorialLena.Tick();
                    if (!tutorialLena.IsVisible)
                        tutorialLayer.gameObject.SetActive(false);
                }

                return;
            }

            if (workIntro == WorkIntroStep.Installing)
            {
                float progress = Mathf.Clamp01((Time.unscaledTime - installStarted) / DoskaInstallSeconds);
                installProgress.sizeDelta = new Vector2(InstallBarWidth * progress, installProgress.sizeDelta.y);
                if (progress >= 1)
                    RingLena();
            }

            TickOrderLesson();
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
            if (workIntro == WorkIntroStep.PinOrderHints
                && !nasana.TryGetHintBounds(nasana.FirstUnpinnedHint(TutorialOrder), out shape))
            {
                tutorialArrow.Hide();
                return;
            }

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
                GuideWorkInput();
                tutorialCover.gameObject.SetActive(false);
                tutorialLena.Show("В этой программе ты сможешь генерировать и объединять свои идеи", 0, advanceOnTap: true);
            }
            else if ((workIntro is WorkIntroStep.NasanaShortcut or WorkIntroStep.BoardExplained)
                && window == WindowId.Orders)
            {
                RestoreTutorialBoard();
                nasana.SetTutorialScrolling(false);
                string title = Shift.OrderAt(TutorialOrder).Title;
                TeachOrderStep(WorkIntroStep.NasanaOrder,
                    $"В Nasana видно, кто оставил заказ и к какому времени он нужен. Открой «{title}».",
                    nasana.OrderHeader(TutorialOrder));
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
            GuideWorkInput();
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

        private void DismissWorkDialogueOnInput()
        {
            tutorialHero.DismissOnInput();
            if (!tutorialLena.DismissOnInput() || workIntro != WorkIntroStep.BoardExplained)
                return;

            RestoreTutorialBoard();
            RectTransform shortcut = shortcuts[(int)WindowId.Orders];
            shortcut.SetAsLastSibling();
            TeachOrderStep(WorkIntroStep.NasanaShortcut,
                "Заказы приходят в Nasana. Открой её с рабочего стола.", shortcut);
        }

        private void RestoreTutorialBoard()
        {
            var board = windows[(int)WindowId.Board];
            board.Reset(WindowState.Open);
            RefreshWindows();
        }

        private void TeachOrderStep(WorkIntroStep step, string line, params RectTransform[] targets)
        {
            workIntro = step;
            tutorialLena.Show(line, 0);
            GuideWorkInput(targets);
        }

        private void TickOrderLesson()
        {
            switch (workIntro)
            {
                case WorkIntroStep.NasanaOrder when nasana.ExpandedOrder == TutorialOrder:
                    TeachOrderStep(WorkIntroStep.PinOrderHints,
                        "Изучи описание задачи. Как правило, там есть слова-подсказки. " +
                        "В нашем случае это слова «снежным» и «человечным». " +
                        "Если нажмешь на эти слова, то они будут отображаться, даже если свернешь задачу",
                        nasana.DescriptionBounds);
                    break;
                case WorkIntroStep.PinOrderHints when nasana.FirstUnpinnedHint(TutorialOrder) < 0:
                    TeachOrderStep(WorkIntroStep.DrawPerson,
                        "Из подсказок можно понять, что нам нужны элементы ЧЕЛОВЕК и СНЕГ. " +
                        "Человек выпадает из генератора идей «Существа и растения». " +
                        "Нажми на него. Если выпадет не человек, нажми ещё раз.",
                        (RectTransform)supplyButtons[(int)Generator.People].transform);
                    break;
                case WorkIntroStep.DrawPerson when FindTutorialItem(Item.Person) != null:
                    TeachOrderStep(WorkIntroStep.OpenPeopleHelp,
                        "Ты всегда можешь посмотреть что может выпасть с генератора, нажав на знак вопроса", peopleHelp);
                    break;
                case WorkIntroStep.OpenPeopleHelp when generatorHelp.IsOpen:
                    TeachOrderStep(WorkIntroStep.ClosePeopleHelp,
                        "Здесь перечислено, что может выпасть. Закрой справку, чтобы продолжить.",
                        generatorHelp.CloseBounds);
                    break;
                case WorkIntroStep.ClosePeopleHelp when !generatorHelp.IsOpen:
                    TeachOrderStep(WorkIntroStep.DrawSnow,
                        "Теперь нужен СНЕГ. Нажми «Явления». Если выпадет что-то другое, попробуй ещё раз.",
                        (RectTransform)supplyButtons[(int)Generator.Phenomena].transform);
                    break;
                case WorkIntroStep.DrawSnow:
                    RectTransform snow = FindTutorialItem(Item.Snow);
                    if (snow != null)
                    {
                        TeachOrderStep(WorkIntroStep.MergeSnowman,
                            "Объедини человека и снег. Перетащи один предмет на другой или нажми на оба по очереди.",
                            FindTutorialItem(Item.Person), snow);
                    }
                    break;
                case WorkIntroStep.MergeSnowman:
                    RectTransform snowman = FindTutorialItem(Item.Snowman);
                    if (snowman != null)
                    {
                        TeachOrderStep(WorkIntroStep.DeliverSnowman,
                            "Снеговик готов! Перетащи его на заказ в Nasana или выбери его и нажми «Сдать».",
                            snowman, nasana.OrderBounds(TutorialOrder));
                    }
                    break;
                case WorkIntroStep.DeliverSnowman:
                    GuideSnowmanDelivery();
                    break;
                case WorkIntroStep.CandleOrder when nasana.ExpandedOrder == HintTutorialOrder:
                    BeginHintLesson();
                    break;
                case WorkIntroStep.RequestHint:
                    RectTransform task = chat.VisibleHelpTask(HintTutorialOrder);
                    if (task != null)
                    {
                        TeachOrderStep(WorkIntroStep.ChooseHintTask,
                            "Выбери заказ «Украшение для магазина», и я подскажу один из ингредиентов.", task);
                    }
                    break;
            }
        }

        private RectTransform FindTutorialItem(Item item)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                if (shift.ItemAt(i) == item)
                    return cells[i].Bounds;
            }

            return null;
        }

        private void GuideSnowmanDelivery()
        {
            if (shift.StatusAt(TutorialOrder) == OrderStatus.Delivered)
            {
                TeachOrderStep(WorkIntroStep.CandleOrder,
                    "Первый заказ готов! Открой следующий, «Украшение для магазина».",
                    nasana.OrderHeader(HintTutorialOrder));
                return;
            }

            if (dragSource >= 0)
                tutorialTarget = nasana.OrderHeader(TutorialOrder);
            else if (selected >= 0)
                tutorialTarget = nasana.ExpandedOrder == TutorialOrder
                    ? nasana.SubmitBounds : nasana.OrderHeader(TutorialOrder);
            else
                tutorialTarget = FindTutorialItem(Item.Snowman);
        }

        private void BeginHintLesson()
        {
            nasana.CollapseOrder();
            chat.ReceiveLenaMessage(shift, AskColleaguesLine);
            ChangeWindow(WindowId.Puddle, WindowState.Open);
            TeachOrderStep(WorkIntroStep.RequestHint, AskColleaguesLine, chat.HelpBounds);
        }

        private void OnTutorialHintGiven(int order)
        {
            if (workIntro != WorkIntroStep.ChooseHintTask || order != HintTutorialOrder)
                return;

            ClearWorkTutorial();
            tutorialCover.gameObject.SetActive(false);
            tutorialLayer.gameObject.SetActive(true);
            tutorialLena.Show("Начни с воска. Остальные заказы можешь сделать сама.", 4);
        }
    }
}
