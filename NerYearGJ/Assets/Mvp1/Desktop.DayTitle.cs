using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NewYearHustle
{
    public sealed partial class Desktop
    {
        private const float DayTitleSeconds = 1.6f;
        private static readonly string[] MorningLines =
        {
            "Кот выглядит так, будто я уже опаздываю. Надо бы позавтракать.",
            "У кота план на сегодня покороче. Поспать и ещё поспать.",
            "Если новогоднее чудо существует, пусть оно сегодня ответит на письма за меня.",
            "Кот опять занял моё место. Надеюсь, он хотя бы читает рабочий чат.",
            "Скоро Новый год. Премию уже мысленно потратила, а работать всё ещё надо.",
            "До праздника рукой подать. До кнопки «Завершить рабочий день» пока подальше.",
            "Последний рабочий день года. Кот уже репетирует праздничный сон."
        };

        private RectTransform dayTitle;
        private TextMeshProUGUI dayTitleCaption;
        private bool startRoomTutorial;
        private float dayTitleRemaining;

        private void BuildDayTitle()
        {
            dayTitle = DesktopUi.Box(root.parent, "DayTitle", 0, 0, 0, 0);
            dayTitle.anchorMin = Vector2.zero;
            dayTitle.anchorMax = Vector2.one;
            dayTitle.offsetMin = dayTitle.offsetMax = Vector2.zero;
            ui.Panel(dayTitle, Color.black, input: true);
            dayTitleCaption = ui.DisplayLabel(dayTitle, "Date", "", new Rect(0, 0, 560, 78),
                42, Color.white, true, TextAlignmentOptions.Center);
            RectTransform textBounds = dayTitleCaption.rectTransform;
            textBounds.anchorMin = textBounds.anchorMax = textBounds.pivot = new Vector2(0.5f, 0.5f);
            textBounds.anchoredPosition = Vector2.zero;
            dayTitle.gameObject.SetActive(false);
        }

        private void BeginRoomMorning(bool tutorial = false)
        {
            speech.Hide();
            HideIngredientNotice();
            HideRecoveryNotice();
            ClearWorkTutorial();
            room.Close();
            taskbar.SetLauncher(false);
            EventSystem.current?.SetSelectedGameObject(null);
            startRoomTutorial = tutorial;
            dayTitleRemaining = DayTitleSeconds;
            dayTitleCaption.text = $"{shift.Day} декабря";
            dayTitle.gameObject.SetActive(true);
        }

        private bool TickDayTitle()
        {
            if (!dayTitle.gameObject.activeSelf)
                return false;

            dayTitleRemaining -= Time.unscaledDeltaTime;
            if (dayTitleRemaining <= 0)
            {
                dayTitle.gameObject.SetActive(false);
                bool teachIngredients = shift.Day == IngredientLessonDay && !shift.IsIngredientUnlocked(GlassProposal);
                if (teachIngredients)
                    workIntro = WorkIntroStep.MorningRoomCall;

                string greeting = teachIngredients ? MorningCallLine : MorningLines[shift.Day - Week.FirstDay];
                room.Open(shift, startRoomTutorial, greeting, morningCall: teachIngredients);
                Refresh();
            }

            return true;
        }
    }
}
