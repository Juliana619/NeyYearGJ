using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NewYearHustle
{
    public sealed partial class Desktop
    {
        private const string BossCaller = "Начальник";
        private static readonly string[] UnansweredLines =
        {
            "Мне тут коллеги пожаловались, что ты им на сообщения не отвечаешь.",
            "Я понимаю, работы сейчас у всех много.",
            "Но не стоит игнорировать своих коллег!"
        };
        private static readonly string[] AggressionLines =
        {
            "Коллеги пожаловались, что ты ведёшь себя токсично по отношению к ним.",
            "Пожалуйста, выбирай выражения при общении!",
            "Иначе тебе придётся пройти курсы тёплого общения.",
            "40 часов лекций — и всё это вне рабочего времени.",
            "В следующий раз думай над ответами, договорились?"
        };

        private enum BossCall { None, Unanswered, Aggression, Final }

        private RectTransform bossCallLayer;
        private RectTransform bossIncoming;
        private HeroSpeech bossSpeech;
        private BossCall activeBossCall;
        private string[] bossLines;
        private int bossLine;
        private bool victoryCallFinished;
        private RectTransform victoryResults;
        private RectTransform victorySummary;
        private RectTransform showVictorySummary;
        private TextMeshProUGUI victoryOnTime;
        private TextMeshProUGUI victoryReplies;
        private TextMeshProUGUI victoryTime;

        private bool BossCallActive => activeBossCall != BossCall.None;
        private bool BossCallRinging => BossCallActive && bossLine < 0;

        private void BuildBossCalls()
        {
            bossCallLayer = DesktopUi.Box(root, "BossCall", 0, 0, Width, Height);
            ui.Panel(bossCallLayer, Palette.Scrim, input: true);
            bossIncoming = DesktopUi.Box(bossCallLayer, "Incoming", (Width - 396) / 2, (Height - 254) / 2, 396, 254);
            ui.Frame(bossIncoming, Palette.Desktop);
            var header = DesktopUi.Box(bossIncoming, "Title", 3, 3, 390, 34);
            ui.Panel(header, Palette.Pine);
            ui.DisplayLabel(header, "Caption", "Звонок от начальника", new Rect(11, 3, 366, 28), 18, Palette.White, true);
            var art = portraits.For(BossCaller);
            var portrait = new PuddlePortrait(ui, bossIncoming, "Portrait", new Rect(143, 52, 110, 110));
            portrait.Set(BossCaller, art);
            var answer = DesktopUi.Box(bossIncoming, "AnswerCall", 63, 182, 270, 48);
            ui.Button(answer, Palette.People, AnswerBossCall, out _);
            ui.ReadingLabel(answer, "Caption", "Поднять трубку", new Rect(7, 3, 256, 42),
                18, Palette.Ink, true, TextAlignmentOptions.Center);
            bossSpeech = new HeroSpeech(bossCallLayer, ui, new Rect(224, 280, 832, 150), BossCaller, art, "BossSpeech");
            bossCallLayer.gameObject.SetActive(false);
        }

        private bool TickBossCalls(float seconds)
        {
            if (BossCallActive || victoryResults.gameObject.activeSelf)
                return true;
            if (chat.WaitingForBossReply || workIntro != WorkIntroStep.None)
                return false;

            if (shift.Phase == ShiftPhase.Won && revealResultsAt <= 0 && !victoryCallFinished)
                BeginBossCall(BossCall.Final, FinalBossLines());
            if (shift.Phase != ShiftPhase.Playing)
                return BossCallActive;

            chat.TickReplyClock(seconds);
            if (shift.TryIssueConductWarning())
                BeginBossCall(BossCall.Aggression, AggressionLines);
            else if (chat.TakeUnansweredComplaint())
                BeginBossCall(BossCall.Unanswered, UnansweredLines);

            return BossCallActive;
        }

        private void BeginBossCall(BossCall kind, string[] lines)
        {
            ClearHeldItem();
            taskbar.SetLauncher(false);
            EventSystem.current?.SetSelectedGameObject(null);
            speech.Hide();
            audio.StopRoomSounds();

            activeBossCall = kind;
            bossLines = lines;
            bossLine = -1;
            bossSpeech.Hide();
            if (room.IsOpen)
            {
                HideRecoveryNotice();
                bossIncoming.gameObject.SetActive(false);
                room.WaitForBossCall();
            }
            else
            {
                ShowBossIncoming();
            }
        }

        private void ShowBossIncoming()
        {
            bossIncoming.gameObject.SetActive(true);
            bossCallLayer.SetAsLastSibling();
            bossCallLayer.gameObject.SetActive(true);
        }

        private void AnswerBossCall()
        {
            if (!BossCallRinging || room.IsOpen)
                return;

            EventSystem.current?.SetSelectedGameObject(null);
            bossIncoming.gameObject.SetActive(false);
            bossLine = 0;
            bossSpeech.Show(bossLines[bossLine], 0, advanceOnTap: true);
        }

        private void AdvanceBossDialogue()
        {
            if (bossLine < 0 || !bossSpeech.DismissOnInput())
                return;

            if (activeBossCall != BossCall.Final)
            {
                int spent = shift.SpendMoodOnBossLine();
                if (spent > 0)
                {
                    taskbar.RenderTray(shift);
                    room.Refresh(shift);
                    ShowResourceNotice("Замечание начальника", $"Настроение -{spent}", Palette.Overdue);
                }
            }

            bossLine++;
            if (bossLine < bossLines.Length)
            {
                bossSpeech.Show(bossLines[bossLine], 0, advanceOnTap: true);
                return;
            }

            victoryCallFinished |= activeBossCall == BossCall.Final;
            CloseBossCall();
            Refresh();
        }

        private void CloseBossCall()
        {
            activeBossCall = BossCall.None;
            bossLines = null;
            bossSpeech.Hide();
            bossCallLayer.gameObject.SetActive(false);
        }

        private void ResetBossCalls()
        {
            CloseBossCall();
            victoryCallFinished = false;
            SetVictorySummary(false);
            victoryResults.gameObject.SetActive(false);
        }

        private string[] FinalBossLines()
        {
            int onTime = shift.OnTimeDelivered * 100 / Shift.OrderCount;
            var lines = new List<string>
            {
                "Вот и всё, все задачи закрыли.",
                "Большое спасибо за помощь.",
                $"Ты закрыла вовремя {onTime}% задач."
            };
            if (onTime >= 90)
                lines.Add("И это крутой результат!");
            else if (onTime >= 50)
                lines.Add("И это хорошая работа.");
            else
            {
                lines.Add("Ну, ты хотя бы старалась.");
                lines.Add("Старалась же?");
            }

            if (shift.ColleagueReplies == 0)
            {
                lines.Add("Коллеги почти не успели с тобой пообщаться.");
            }
            else
            {
                int friendly = shift.FriendlyReplies * 100 / shift.ColleagueReplies;
                if (friendly >= 90)
                    lines.Add("Коллеги отмечают твой позитивный настрой.");
                else if (friendly >= 50)
                    lines.Add("Коллеги отмечают, что ты неплохо к ним относишься.");
                else
                {
                    lines.Add("Коллеги отмечают, что ты много негативишь.");
                    lines.Add("Надеюсь, в следующем году твоя жизнь станет не такой грустной.");
                }
            }

            lines.Add($"Доброжелательных и нейтральных ответов — {shift.FriendlyReplies}, агрессивных — {shift.AggressiveReplies}.");
            lines.Add("С наступающим Новым годом!");
            return lines.ToArray();
        }

        private void BuildVictoryResults()
        {
            victoryResults = DesktopUi.Box(root, "VictoryResults", 0, 0, Width, Height);
            var art = victoryResults.gameObject.AddComponent<RawImage>();
            art.texture = Resources.Load<Texture2D>("Room/Holidays/VictoryFireworks");
            art.color = art.texture != null ? Color.white : Palette.Pine;
            art.raycastTarget = true;

            showVictorySummary = VictoryButton(victoryResults, "ShowSummary", "Итоги недели",
                new Rect(Width - 196, Height - 60, 176, 40), Palette.People, () => SetVictorySummary(true));
            victorySummary = DesktopUi.Box(victoryResults, "Summary", 0, 0, Width, Height);
            ui.Panel(victorySummary, new Color(0.06f, 0.04f, 0.12f, 0.54f), input: true);
            var card = DesktopUi.Box(victorySummary, "Card", (Width - 660) / 2, (Height - 322) / 2, 660, 322);
            ui.Frame(card, Palette.Desktop);
            var heading = DesktopUi.Box(card, "Heading", 4, 4, 652, 37);
            ui.Panel(heading, Palette.Pine);
            ui.DisplayLabel(heading, "Caption", "Итоги недели", new Rect(13, 3, 380, 31), 19, Palette.White, true);
            VictoryButton(card, "BackToScene", "К сцене", new Rect(542, 8, 104, 29),
                Palette.Empty, () => SetVictorySummary(false));

            ResultLine(card, "Message", "Ура, премия осталась, а значит, кот получит вкусняшки к Новому году!",
                51, 35, 18, true);
            victoryOnTime = ResultLine(card, "OnTime", "", 98, 25, 16);
            victoryReplies = ResultLine(card, "Replies", "", 125, 25, 16);
            victoryTime = ResultLine(card, "Time", "", 152, 25, 16);
            ResultLine(card, "Thanks", "Спасибо за прохождение!", 190, 26, 18, true);
            ResultLine(card, "Jam", "Игра сделана в рамках джема «Один Месяц — Одна Игра № 4».", 219, 21, 14);
            ResultLine(card, "Author", "By jusi619.", 240, 21, 14);
            VictoryButton(card, "Replay", "Начать заново", new Rect(85, 271, 236, 38), Palette.Gold, StartFromResults);
            VictoryButton(card, "CompletedOrders", "Выполненные задачи", new Rect(339, 271, 236, 38),
                Palette.People, ReviewCompletedOrders);

            SetVictorySummary(false);
            victoryResults.gameObject.SetActive(false);
        }

        private void SetVictorySummary(bool show)
        {
            victorySummary.gameObject.SetActive(show);
            showVictorySummary.gameObject.SetActive(!show);
        }

        private RectTransform VictoryButton(RectTransform parent, string name, string caption, Rect rect,
            Color fill, System.Action action)
        {
            var button = DesktopUi.Box(parent, name, rect.x, rect.y, rect.width, rect.height);
            ui.Button(button, fill, action, out _);
            ui.ReadingLabel(button, "Caption", caption, new Rect(6, 2, rect.width - 12, rect.height - 4),
                16, Palette.Ink, true, TextAlignmentOptions.Center);
            return button;
        }

        private TextMeshProUGUI ResultLine(RectTransform card, string name, string text, float top, float height,
            float size, bool bold = false)
        {
            var line = ui.ReadingLabel(card, name, text, new Rect(16, top, card.rect.width - 32, height),
                size, Palette.Ink, bold, TextAlignmentOptions.Center);
            line.textWrappingMode = TextWrappingModes.Normal;
            return line;
        }

        private void RenderVictoryResults()
        {
            bool show = shift.Phase == ShiftPhase.Won && victoryCallFinished && !reviewingOrders;
            if (show && !victoryResults.gameObject.activeSelf)
            {
                victoryOnTime.text = $"Количество вовремя выполненных задач — {shift.OnTimeDelivered} из {Shift.OrderCount}.";
                victoryReplies.text = $"Количество агрессивных ответов коллегам — {shift.AggressiveReplies} из {shift.ColleagueReplies}.";
                victoryTime.text = $"Время, затраченное на прохождение — {(int)(shift.PlaySeconds / 60)} мин.";
                victoryResults.SetAsLastSibling();
            }

            victoryResults.gameObject.SetActive(show);
        }
    }
}
