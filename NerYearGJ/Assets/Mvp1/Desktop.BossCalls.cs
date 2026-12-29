using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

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
            bossIncoming.gameObject.SetActive(true);
            bossCallLayer.SetAsLastSibling();
            bossCallLayer.gameObject.SetActive(true);
        }

        private void AnswerBossCall()
        {
            if (!BossCallRinging)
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
            ui.Panel(victoryResults, Color.black, input: true);
            ResultLine("Message", "Ура, премия осталась, а значит, кот получит вкусняшки к Новому году!", 125, 64, 25, true);
            victoryOnTime = ResultLine("OnTime", "", 222, 34, 20);
            victoryReplies = ResultLine("Replies", "", 262, 34, 20);
            victoryTime = ResultLine("Time", "", 302, 34, 20);
            ResultLine("Thanks", "Спасибо за прохождение!", 404, 40, 23, true);
            ResultLine("Jam", "Игра сделана в рамках джема «Один Месяц — Одна Игра № 4».", 454, 35, 18);
            ResultLine("Author", "By jusi619.", 492, 31, 17);

            var replay = DesktopUi.Box(victoryResults, "Replay", 386, 573, 240, 48);
            ui.Button(replay, Palette.Gold, StartFromResults, out _);
            ui.ReadingLabel(replay, "Caption", "Начать заново", new Rect(8, 3, 224, 42),
                18, Palette.Ink, true, TextAlignmentOptions.Center);
            var completed = DesktopUi.Box(victoryResults, "CompletedOrders", 654, 573, 240, 48);
            ui.Button(completed, Palette.People, ReviewCompletedOrders, out _);
            ui.ReadingLabel(completed, "Caption", "Выполненные задачи", new Rect(8, 3, 224, 42),
                17, Palette.Ink, true, TextAlignmentOptions.Center);
            victoryResults.gameObject.SetActive(false);
        }

        private TextMeshProUGUI ResultLine(string name, string text, float top, float height, float size, bool bold = false)
        {
            const float width = 900;
            var line = ui.ReadingLabel(victoryResults, name, text, new Rect((Width - width) / 2, top, width, height),
                size, Color.white, bold, TextAlignmentOptions.Center);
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
