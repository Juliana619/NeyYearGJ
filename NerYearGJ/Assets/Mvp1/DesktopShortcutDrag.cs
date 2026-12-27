using UnityEngine;
using UnityEngine.EventSystems;

namespace NewYearHustle
{
    public sealed class DesktopShortcutDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform desktop;
        private RectTransform shortcut;
        private Vector2 pressPoint;
        private Vector2 startPosition;
        private bool moving;

        internal void Initialize(RectTransform desktop)
        {
            this.desktop = desktop;
            shortcut = (RectTransform)transform;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            moving = eventData.button == PointerEventData.InputButton.Left
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    desktop, eventData.pressPosition, eventData.pressEventCamera, out pressPoint);
            if (!moving)
                return;

            eventData.eligibleForClick = false;
            startPosition = shortcut.anchoredPosition;
            shortcut.SetAsLastSibling();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Time.timeScale == 0)
            {
                moving = false;
                return;
            }

            if (!moving || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                desktop, eventData.position, eventData.pressEventCamera, out Vector2 pointer))
                return;

            Vector2 position = startPosition + pointer - pressPoint;
            Vector2 limits = desktop.rect.size - shortcut.rect.size;
            shortcut.anchoredPosition = new Vector2(
                Mathf.Clamp(position.x, 0, limits.x), Mathf.Clamp(position.y, -limits.y, 0));
        }

        public void OnEndDrag(PointerEventData eventData) => moving = false;

        private void OnDisable() => moving = false;
    }
}
