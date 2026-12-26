using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NewYearHustle
{
    public sealed class OrderHintLinks : MonoBehaviour, IPointerClickHandler
    {
        private TextMeshProUGUI label;
        private Action<int> pin;

        internal void Initialize(TextMeshProUGUI description, Action<int> pinHint)
        {
            label = description;
            pin = pinHint;
            label.richText = true;
            label.raycastTarget = true;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            int link = TMP_TextUtilities.FindIntersectingLink(label, eventData.position, eventData.pressEventCamera);
            if (link >= 0 && int.TryParse(label.textInfo.linkInfo[link].GetLinkID(), out int hint))
                pin(hint);
        }
    }
}
