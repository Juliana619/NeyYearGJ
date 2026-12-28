using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NewYearHustle
{
    public sealed partial class Desktop
    {
        private const int IngredientLessonDay = Week.FirstDay + 1;
        private const string MorningCallLine = "Ой, уже с утра звонят... Надо бы ответить.";
        private static readonly int GlassProposal = Array.FindIndex(Week.Unlocks, proposal => proposal.Item == Item.Glass);
        private const float IngredientNoticeSeconds = 3;
        private const float IngredientNoticeFade = 0.55f;
        private CanvasGroup ingredientNotice;
        private Image ingredientNoticeIcon;
        private float ingredientNoticeUntil;

        private void BeginMorningCallPopup()
        {
            windows[(int)WindowId.Puddle].Reset(WindowState.Minimized);
            SelectFrontmostWindow();
            chat.PrepareIngredientGuide();
            PresentLenaCall(WorkIntroStep.MorningIncomingCall);
            Refresh();
        }

        private void TickIngredientLesson()
        {
            if (workIntro != WorkIntroStep.MorningContact)
                return;

            RectTransform reply = chat.GuideIngredientReply(GlassProposal);
            if (reply != null)
            {
                TeachOrderStep(WorkIntroStep.MorningReply,
                    "Ответь на сообщение, чтобы добавить новый предмет в генератор.", reply);
            }
        }

        private void BuildIngredientNotice()
        {
            var bounds = DesktopUi.Box(root, "IngredientNotice", 24, WorkHeight - 99, 420, 56);
            ui.Frame(bounds, Palette.People);
            ingredientNotice = bounds.gameObject.AddComponent<CanvasGroup>();
            ingredientNotice.interactable = false;
            ingredientNotice.blocksRaycasts = false;
            var tile = DesktopUi.Box(bounds, "ItemTile", 7, 7, 42, 42);
            ui.Frame(tile, Palette.Paper, inset: true);
            ingredientNoticeIcon = ui.Panel(DesktopUi.Box(tile, "Icon", 5, 5, 32, 32), Color.white);
            ui.ReadingLabel(bounds, "Caption", "Новый предмет добавлен в генератор",
                new Rect(60, 6, 350, 44), 16, Palette.Ink, true, TextAlignmentOptions.MidlineLeft)
                .textWrappingMode = TextWrappingModes.Normal;
            HideIngredientNotice();
        }

        private void ShowIngredientNotice(int index)
        {
            bool startResourceLesson = workIntro == WorkIntroStep.MorningReply && index == GlassProposal;
            if (startResourceLesson)
                ClearWorkTutorial();

            var bounds = (RectTransform)ingredientNotice.transform;
            bounds.anchoredPosition = startResourceLesson
                ? new Vector2(Width - 444, -16)
                : new Vector2(24, 99 - WorkHeight);
            itemArt.Render(ingredientNoticeIcon, Week.Unlocks[index].Item);
            ingredientNoticeUntil = Time.unscaledTime + IngredientNoticeSeconds;
            ingredientNotice.alpha = 1;
            ingredientNotice.transform.SetAsLastSibling();
            ingredientNotice.gameObject.SetActive(true);

            if (startResourceLesson)
                BeginResourceLesson();
        }

        private void TickIngredientNotice()
        {
            if (!ingredientNotice.gameObject.activeSelf)
                return;

            float remaining = ingredientNoticeUntil - Time.unscaledTime;
            ingredientNotice.alpha = Mathf.Clamp01(remaining / IngredientNoticeFade);
            if (remaining <= 0)
                HideIngredientNotice();
        }

        private void HideIngredientNotice() => ingredientNotice.gameObject.SetActive(false);
    }
}
