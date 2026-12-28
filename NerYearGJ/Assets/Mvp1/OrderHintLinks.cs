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

        internal bool TryGetBounds(int hint, out Rect bounds)
        {
            bounds = default;
            if (label.havePropertiesChanged || label.textInfo.linkCount == 0)
                label.ForceMeshUpdate();

            TMP_TextInfo text = label.textInfo;
            for (int i = 0; i < text.linkCount; i++)
            {
                TMP_LinkInfo link = text.linkInfo[i];
                if (!int.TryParse(link.GetLinkID(), out int index) || index != hint || link.linkTextLength == 0)
                    continue;

                int firstIndex = link.linkTextfirstCharacterIndex;
                TMP_CharacterInfo first = text.characterInfo[firstIndex];
                Vector2 min = first.bottomLeft;
                Vector2 max = first.topRight;
                for (int j = firstIndex + 1; j < firstIndex + link.linkTextLength; j++)
                {
                    TMP_CharacterInfo character = text.characterInfo[j];
                    if (character.lineNumber != first.lineNumber)
                        break;

                    min = Vector2.Min(min, character.bottomLeft);
                    max = Vector2.Max(max, character.topRight);
                }

                bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                return true;
            }

            return false;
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
