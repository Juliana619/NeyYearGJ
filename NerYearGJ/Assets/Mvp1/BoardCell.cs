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

        internal RectTransform Bounds { get; private set; }

        internal void Initialize(Desktop owner, DesktopUi ui, ItemArt art, int slot, float size)
        {
            desktop = owner;
            itemArt = art;
            index = slot;
            Bounds = (RectTransform)transform;
            border = ui.Panel(Bounds, Palette.Line, true);
            tile = ui.Panel(DesktopUi.Box(Bounds, "Tile", 2, 2, size - 4, size - 4), Palette.Empty);
            dot = DesktopUi.Box(Bounds, "GridDot", size / 2 - 2, size / 2 - 2, 4, 4).gameObject;
            ui.Panel((RectTransform)dot.transform, Palette.Line);
            icon = ui.Panel(DesktopUi.Box(Bounds, "Icon", 16, 8, size - 32, size - 32), Color.white);
            label = ui.Label(Bounds, "Item", "", new Rect(3, size - 22, size - 6, 18),
                13, Palette.Ink, true, TextAlignmentOptions.Center);
        }

        internal static string ShortName(Item item) => item switch
        {
            Item.Lantern => "Фонарик",
            Item.MythicalCreature => "Существо",
            Item.TinSoldier => "Солдатик",
            Item.SugaredCranberries => "Клюква",
            Item.FireBreathingDragon => "Дракончик",
            _ => Shift.Name(item)
        };

        internal void Render(Item item, bool selected, bool lifted)
        {
            Item shown = lifted ? Item.Empty : item;
            border.color = selected ? Palette.Warning : Palette.Line;
            tile.color = Palette.ItemColor(shown);
            itemArt.Render(icon, shown);
            label.enabled = shown != Item.Empty;
            label.text = ShortName(shown);
            dot.SetActive(shown == Item.Empty);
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
                desktop.DragTo(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragged)
                desktop.DropAt(eventData);
        }
    }
}
