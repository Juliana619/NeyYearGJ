using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NewYearHustle
{
    public sealed partial class Desktop
    {
        private const float RecoveryNoticeWidth = 358;
        private const float RecoveryNoticeSeconds = 3;
        private const float RecoveryNoticeAppear = 0.18f;
        private const float RecoveryNoticeFade = 0.48f;

        private RectTransform recoveryNotice;
        private CanvasGroup recoveryNoticeVisibility;
        private Image recoveryNoticeFace;
        private TextMeshProUGUI recoveryNoticeTitle;
        private TextMeshProUGUI recoveryNoticeAmount;
        private Vector2 recoveryNoticePosition;
        private float recoveryNoticeStarted;

        private void BuildRecoveryNotice()
        {
            recoveryNotice = DesktopUi.Box(root, "RecoveryNotice", 0, 0, RecoveryNoticeWidth, 56);
            recoveryNoticeFace = ui.Frame(recoveryNotice, Palette.People);
            recoveryNoticeVisibility = recoveryNotice.gameObject.AddComponent<CanvasGroup>();
            recoveryNoticeVisibility.blocksRaycasts = false;
            recoveryNoticeVisibility.interactable = false;
            recoveryNoticeTitle = ui.ReadingLabel(recoveryNotice, "Title", "Восстановлено",
                new Rect(12, 4, RecoveryNoticeWidth - 24, 23),
                17, Palette.Ink, true);
            recoveryNoticeAmount = ui.ReadingLabel(recoveryNotice, "Amount", "",
                new Rect(12, 26, RecoveryNoticeWidth - 24, 23), 16, Palette.Ink);
            HideRecoveryNotice();
        }

        private void ShowRecoveryNotice(int energy, int mood)
        {
            if (energy <= 0 && mood <= 0)
                return;

            string amount = energy > 0 ? $"Энергия +{energy}" : "";
            if (mood > 0)
                amount += (energy > 0 ? " · " : "") + $"Настроение +{mood}";

            ShowResourceNotice("Восстановлено", amount, Palette.People);
        }

        private void ShowResourceNotice(string title, string amount, Color color)
        {
            recoveryNoticeTitle.text = title;
            recoveryNoticeAmount.text = amount;
            recoveryNoticeFace.color = color;
            float top = (room.IsOpen ? Height : WorkHeight) - 74;
            recoveryNoticePosition = new Vector2(Width - RecoveryNoticeWidth - 24, -top);
            recoveryNoticeStarted = Time.unscaledTime;
            recoveryNotice.SetAsLastSibling();
            recoveryNotice.gameObject.SetActive(true);
            TickRecoveryNotice();
        }

        private void TickRecoveryNotice()
        {
            if (!recoveryNotice.gameObject.activeSelf)
                return;

            float elapsed = Time.unscaledTime - recoveryNoticeStarted;
            if (elapsed >= RecoveryNoticeSeconds)
            {
                HideRecoveryNotice();
                return;
            }

            float appear = Mathf.Clamp01(elapsed / RecoveryNoticeAppear);
            float fade = Mathf.Clamp01((RecoveryNoticeSeconds - elapsed) / RecoveryNoticeFade);
            recoveryNoticeVisibility.alpha = appear * fade;
            recoveryNotice.anchoredPosition = recoveryNoticePosition + Vector2.down * (12 * (1 - appear));
        }

        private void HideRecoveryNotice() => recoveryNotice.gameObject.SetActive(false);

        private void BeginResourceLesson() =>
            TeachResourceStep(WorkIntroStep.MorningEnergy,
                "Генератор тратит 1 ед. энергии за предмет. Следи за шкалой внизу. Перекус и сон восстанавливают энергию.",
                taskbar.EnergyBounds);

        private void ShowMoodLesson() =>
            TeachResourceStep(WorkIntroStep.MorningMood,
                $"Мерж тратит {Shift.MergeCost} ед. настроения. При нуле тратится энергия. Ошибки и подсказки тоже снижают настроение. " +
                "Чтобы поднять настроение, погладь кота.",
                taskbar.MoodBounds);

        private void TeachResourceStep(WorkIntroStep step, string line, RectTransform meter)
        {
            workIntro = step;
            ShowWorkTutorial();
            tutorialLena.Show(line, 0, advanceOnTap: true);
            GuideWorkInput();
            tutorialTarget = meter;
            PositionWorkArrow();
        }
    }
}
