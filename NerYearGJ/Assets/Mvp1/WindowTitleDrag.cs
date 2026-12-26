using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NewYearHustle
{
    public sealed class WindowTitleDrag : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform workspace;
        private Action focus;
        private Action<Vector2> move;
        private Vector2 last;
        private bool moving;

        internal void Initialize(RectTransform workspace, Action focus, Action<Vector2> move)
        {
            this.workspace = workspace;
            this.focus = focus;
            this.move = move;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                focus();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            moving = eventData.button == PointerEventData.InputButton.Left
                && eventData.pointerPressRaycast.gameObject == gameObject
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(workspace, eventData.pressPosition, null, out last);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!moving || !RectTransformUtility.ScreenPointToLocalPointInRectangle(workspace, eventData.position, null, out Vector2 now))
                return;

            move(now - last);
            last = now;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            moving = false;
        }

        private void OnDisable()
        {
            moving = false;
        }
    }
}
