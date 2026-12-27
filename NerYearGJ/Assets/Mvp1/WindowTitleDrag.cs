using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NewYearHustle
{
    public sealed class WindowTitleDrag : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform workspace;
        private Action focus;
        private Action beginMove;
        private Action<Vector2> move;
        private Vector2 last;
        private bool moving;

        internal void Initialize(RectTransform workspace, Action focus, Action beginMove, Action<Vector2> move)
        {
            this.workspace = workspace;
            this.focus = focus;
            this.beginMove = beginMove;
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
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    workspace, eventData.pressPosition, eventData.pressEventCamera, out last);
            if (moving)
                beginMove();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Time.timeScale == 0)
            {
                moving = false;
                return;
            }

            if (!moving || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                workspace, eventData.position, eventData.pressEventCamera, out Vector2 now))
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
