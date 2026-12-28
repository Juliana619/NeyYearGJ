using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class ItemCatalog
    {
        private readonly List<Row> rows = new();
        private readonly ItemArt art;

        private sealed class Row
        {
            internal Item Item;
            internal RectTransform Bounds;
            internal string Recipe;
            internal TextMeshProUGUI Name;
            internal TextMeshProUGUI Ingredients;
            internal TextMeshProUGUI UnknownIcon;
            internal UnityEngine.UI.Image Icon;
        }

        internal ItemCatalog(RectTransform content, DesktopUi ui, ItemArt art)
        {
            this.art = art;
            ui.Label(content, "ItemColumn", "Предмет", new Rect(70, 39, 195, 25), 15, Palette.Muted, true);
            ui.Label(content, "RecipeColumn", "Из чего собирается", new Rect(279, 39, 278, 25), 15, Palette.Muted, true);
            var scroll = ui.ScrollList(DesktopUi.Box(content, "Catalog", 12, 69, 564, 343));
            foreach (Item item in Enum.GetValues(typeof(Item)))
            {
                var recipe = Shift.FindRecipe(item);
                if (recipe.Product == Item.Empty)
                    continue;

                string ingredients = $"{Shift.Name(recipe.First)} + {Shift.Name(recipe.Second)}";
                var row = DesktopUi.ListRow(scroll, item.ToString(), 52);
                ui.Panel(row, Palette.Paper);
                var iconBounds = DesktopUi.Box(row, "IconWell", 7, 5, 42, 42);
                ui.Frame(iconBounds, Palette.Empty, inset: true);
                ui.Panel(DesktopUi.Box(row, "Divider", 251, 8, 1, 36), Palette.Line);
                var entry = new Row
                {
                    Item = item,
                    Bounds = row,
                    Recipe = ingredients,
                    Icon = ui.Panel(DesktopUi.Box(iconBounds, "Icon", 5, 5, 32, 32), Color.white),
                    UnknownIcon = ui.Label(iconBounds, "Unknown", "?", new Rect(2, 1, 38, 40), 20,
                        Palette.Muted, true, TextAlignmentOptions.Center),
                    Name = ui.ReadingLabel(row, "Name", "", new Rect(54, 4, 192, 44), 15, Palette.Ink, true),
                    Ingredients = ui.ReadingLabel(row, "Ingredients", "", new Rect(263, 4, 267, 44), 14, Palette.Ink)
                };
                entry.Name.textWrappingMode = TextWrappingModes.Normal;
                entry.Ingredients.textWrappingMode = TextWrappingModes.Normal;
                rows.Add(entry);
            }
        }

        internal void Render(Shift shift)
        {
            int discoveredCount = RenderGroup(shift, known: true, index: 0);
            RenderGroup(shift, known: false, index: discoveredCount);
        }

        private int RenderGroup(Shift shift, bool known, int index)
        {
            foreach (Row row in rows)
            {
                if (shift.HasDiscovered(row.Item) != known)
                    continue;

                if (row.Bounds.GetSiblingIndex() != index)
                    row.Bounds.SetSiblingIndex(index);
                index++;

                art.Render(row.Icon, known ? row.Item : Item.Empty);
                row.UnknownIcon.gameObject.SetActive(!known);
                row.Name.text = known ? Shift.Name(row.Item) : "???";
                row.Ingredients.text = known ? row.Recipe : "???";
            }

            return index;
        }
    }
}
