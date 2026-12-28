using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NewYearHustle
{
    public sealed class BoardCell : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, IPointerEnterHandler,
        IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private Desktop desktop;
        private ItemArt itemArt;
        private int index;
        private UnityEngine.UI.Image border;
        private UnityEngine.UI.Image tile;
        private UnityEngine.UI.Image icon;
        private TextMeshProUGUI label;
        private GameObject dot;
        private bool dragged;
        private RectTransform face;
        private UnityEngine.UI.Image flash;
        private readonly UnityEngine.UI.Image[] sparks = new UnityEngine.UI.Image[6];
        private Coroutine mergeFeedback;

        internal RectTransform Bounds { get; private set; }

        internal void Initialize(Desktop owner, DesktopUi ui, ItemArt art, int slot, float size)
        {
            desktop = owner;
            itemArt = art;
            index = slot;
            Bounds = (RectTransform)transform;
            border = ui.Panel(Bounds, Palette.Line, true);
            face = DesktopUi.Box(Bounds, "Face", 0, 0, size, size);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(0.5f, 0.5f);
            face.anchoredPosition = Vector2.zero;
            tile = ui.Panel(DesktopUi.Box(face, "Tile", 2, 2, size - 4, size - 4), Palette.Empty);
            dot = DesktopUi.Box(face, "GridDot", size / 2 - 2, size / 2 - 2, 4, 4).gameObject;
            ui.Panel((RectTransform)dot.transform, Palette.Line);
            icon = ui.Panel(DesktopUi.Box(face, "Icon", 16, 8, size - 32, size - 32), Color.white);
            label = ui.Label(face, "Item", "", new Rect(3, size - 22, size - 6, 18),
                13, Palette.Ink, true, TextAlignmentOptions.Center);
            label.enableAutoSizing = true;
            label.fontSizeMin = 10;
            label.fontSizeMax = 13;
            label.overflowMode = TextOverflowModes.Ellipsis;
            flash = ui.Panel(DesktopUi.Box(face, "MergeFlash", 2, 2, size - 4, size - 4), Color.clear);
            for (int i = 0; i < sparks.Length; i++)
            {
                RectTransform bit = DesktopUi.Box(face, "MergeSpark", 0, 0, 5, 5);
                bit.anchorMin = bit.anchorMax = bit.pivot = new Vector2(0.5f, 0.5f);
                sparks[i] = ui.Panel(bit, Color.clear);
            }
        }

        internal static string ShortName(Item item) => item switch
        {
            Item.Lantern => "Фонарик",
            Item.MythicalCreature => "Существо",
            _ => Shift.Name(item)
        };

        internal void Render(Item item, bool selected, bool lifted)
        {
            Item shown = lifted ? Item.Empty : item;
            border.color = selected ? Palette.Warning : Palette.Line;
            tile.color = Palette.ItemColor(shown);
            itemArt.Render(icon, shown);
            label.enabled = shown != Item.Empty;
            FitCaption(shown == Item.Gingerbread);
            label.text = ShortName(shown);
            dot.SetActive(shown == Item.Empty);
        }

        private void FitCaption(bool twoLines)
        {
            TextWrappingModes wrapping = twoLines ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            if (label.textWrappingMode == wrapping)
                return;

            label.textWrappingMode = wrapping;
            float size = face.rect.width;
            float iconInset = twoLines ? 22 : 16;
            float captionHeight = twoLines ? 31 : 18;
            DesktopUi.Place(icon.rectTransform, new Rect(iconInset, twoLines ? 5 : 8,
                size - 2 * iconInset, size - 2 * iconInset));
            DesktopUi.Place(label.rectTransform, new Rect(3, size - captionHeight - 4, size - 6, captionHeight));
        }

        internal void PlayMergeFeedback(bool success)
        {
            if (!isActiveAndEnabled)
                return;
            if (mergeFeedback != null)
                StopCoroutine(mergeFeedback);
            ResetFeedback();
            mergeFeedback = StartCoroutine(AnimateMerge(success));
        }

        private IEnumerator AnimateMerge(bool success)
        {
            float duration = success ? 0.45f : 0.28f;
            float started = Time.time;
            while (Time.time - started < duration)
            {
                float progress = (Time.time - started) / duration;
                float fade = 1 - progress;
                if (success)
                {
                    float scale = 1 + Mathf.Sin(progress * Mathf.PI) * fade * 0.19f;
                    face.localScale = new Vector3(scale, scale, 1);
                    flash.color = new Color(0.54f, 0.88f, 0.58f, 0.47f * fade);
                    for (int i = 0; i < sparks.Length; i++)
                    {
                        float angle = (i + 0.25f) * 2 * Mathf.PI / sparks.Length;
                        float distance = Mathf.Lerp(10, face.rect.width * 0.48f, Mathf.Sqrt(progress));
                        sparks[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                        sparks[i].color = new Color(1f, 0.89f, 0.48f, fade);
                    }
                }
                else
                {
                    face.anchoredPosition = new Vector2(Mathf.Sin(progress * Mathf.PI * 7) * fade * 6, 0);
                    flash.color = new Color(0.8f, 0.28f, 0.25f, 0.32f * fade);
                }

                yield return null;
            }

            ResetFeedback();
            mergeFeedback = null;
        }

        private void OnDisable()
        {
            if (mergeFeedback != null)
                StopCoroutine(mergeFeedback);
            mergeFeedback = null;
            if (flash != null)
                ResetFeedback();
        }

        private void ResetFeedback()
        {
            face.anchoredPosition = Vector2.zero;
            face.localScale = Vector3.one;
            flash.color = Color.clear;
            foreach (var spark in sparks)
                spark.color = Color.clear;
        }

        public void OnPointerEnter(PointerEventData eventData) => desktop.HoverSlot(index);
        public void OnPointerExit(PointerEventData eventData) => desktop.ExitSlot(index);

        public void OnPointerDown(PointerEventData eventData)
        {
            dragged = false;
            desktop.ExitSlot(index);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && !dragged)
                desktop.ClickSlot(index);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                dragged = desktop.BeginDrag(index, eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (dragged)
                desktop.DragTo(eventData.position, eventData.pointerCurrentRaycast.gameObject);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragged)
                desktop.DropAt(eventData);
        }
    }
}
