using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NewYearHustle
{
    public sealed class BoardCell : MonoBehaviour, IPointerDownHandler, IPointerClickHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private Desktop desktop;
        private int index;
        private UnityEngine.UI.Image border;
        private UnityEngine.UI.Image tile;
        private TextMeshProUGUI label;
        private GameObject dot;
        private bool dragged;

        internal RectTransform Bounds { get; private set; }

        internal void Initialize(Desktop owner, DesktopUi ui, int slot, float width, float height)
        {
            desktop = owner;
            index = slot;
            Bounds = (RectTransform)transform;
            border = ui.Panel(Bounds, Palette.Line, true);
            tile = ui.Panel(DesktopUi.Box(Bounds, "Tile", 2, 2, width - 4, height - 4), Palette.Empty);
            dot = DesktopUi.Box(Bounds, "GridDot", width / 2 - 2, height / 2 - 2, 4, 4).gameObject;
            ui.Panel((RectTransform)dot.transform, Palette.Line, corners: false);
            label = ui.Label(Bounds, "Item", "", new Rect(4, 4, width - 8, height - 8),
                16, Palette.Ink, true, TextAlignmentOptions.Center);
        }

        internal void Render(Item item, bool selected, bool lifted)
        {
            border.color = selected ? Palette.Warning : Palette.Line;
            tile.color = Palette.ItemColor(item);
            label.enabled = item != Item.Empty && !lifted;
            label.text = item == Item.Lantern ? "Фонарик" : Shift.Name(item);
            dot.SetActive(item == Item.Empty || lifted);
            if (lifted)
                tile.color = Palette.Empty;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            dragged = false;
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
                desktop.DragTo(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragged)
                desktop.DropAt(eventData.position);
        }
    }
}
