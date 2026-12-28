using UnityEngine;
using UnityEngine.EventSystems;

namespace NewYearHustle
{
    public sealed partial class Desktop
    {
        private enum WorkIntroStep { None, Puddle }

        private WorkIntroStep workIntro;
        private bool doskaInstalled;
        private RectTransform tutorialLayer;
        private TutorialInputCover tutorialCover;
        private RectTransform tutorialTarget;
        private HeroSpeech tutorialHero;
        private GuideArrow tutorialArrow;

        private void BuildWorkTutorial()
        {
            tutorialLayer = DesktopUi.Box(root, "WorkTutorial", 0, 0, Width, Height);
            var cover = DesktopUi.Box(tutorialLayer, "PointerCover", 0, 0, Width, Height);
            ui.Panel(cover, Color.clear, input: true).canvasRenderer.cullTransparentMesh = false;
            tutorialCover = cover.gameObject.AddComponent<TutorialInputCover>();
            tutorialHero = new HeroSpeech(tutorialLayer, ui, new Rect(24, 528, 548, 92));
            tutorialArrow = new GuideArrow(tutorialLayer, ui, "TutorialArrow");
            tutorialLayer.gameObject.SetActive(false);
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
            EventSystem.current?.SetSelectedGameObject(null);
            tutorialHero.Show("Кто-то что-то написал в Puddle, надо проверить", 0);
            GuideWorkInput(taskbar.TabBounds(WindowId.Puddle));
        }

        private void ClearWorkTutorial()
        {
            workIntro = WorkIntroStep.None;
            tutorialTarget = null;
            tutorialCover.Allow();
            tutorialArrow.Hide();
            tutorialHero.Hide();
            tutorialLayer.gameObject.SetActive(false);
        }

        private void GuideWorkInput(RectTransform target)
        {
            tutorialCover.Allow(target);
            tutorialTarget = target;
            TickWorkTutorial();
        }

        private void TickWorkTutorial()
        {
            if (tutorialTarget == null || !tutorialTarget.gameObject.activeInHierarchy)
            {
                tutorialArrow.Hide();
                return;
            }

            Rect shape = tutorialTarget.rect;
            Vector3 edge = tutorialTarget.TransformPoint(new Vector3(shape.center.x, shape.yMax));
            Vector3 point = root.InverseTransformPoint(edge);
            tutorialArrow.Show(new Vector2(point.x - root.rect.xMin - GuideArrow.Width / 2,
                root.rect.yMax - point.y - GuideArrow.Height - 6));
        }

        private void OnTutorialWindowOpened(WindowId window)
        {
            if (workIntro != WorkIntroStep.Puddle || window != WindowId.Puddle)
                return;

            SetDoskaInstalled(true);
            ClearWorkTutorial();
        }
    }
}
