using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NewYearHustle
{
    public sealed class RoomHotspot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private Action<bool> hover;
        private Action use;

        internal void Initialize(Action<bool> hoverChanged, Action select)
        {
            hover = hoverChanged;
            use = select;
        }

        public void OnPointerEnter(PointerEventData eventData) => hover?.Invoke(true);
        public void OnPointerExit(PointerEventData eventData) => hover?.Invoke(false);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                use?.Invoke();
        }
    }
}

