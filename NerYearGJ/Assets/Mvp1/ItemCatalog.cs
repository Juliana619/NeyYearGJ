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
            internal string Recipe;
            internal TextMeshProUGUI Name;
            internal TextMeshProUGUI Ingredients;
            internal TextMeshProUGUI UnknownIcon;
            internal UnityEngine.UI.Image Icon;
        }

        internal ItemCatalog(RectTransform content, DesktopUi ui, ItemArt art, IReadOnlyList<string> generators)
        {
            this.art = art;
            ui.Label(content, "ItemColumn", "Предмет", new Rect(70, 39, 195, 25), 15, Palette.Muted, true);
            ui.Label(content, "RecipeColumn", "Из чего собирается", new Rect(279, 39, 278, 25), 15, Palette.Muted, true);
            var scroll = ui.ScrollList(DesktopUi.Box(content, "Catalog", 12, 69, 564, 343));
            var sources = new Dictionary<Item, string>();
            for (int i = 0; i < generators.Count; i++)
            foreach (Item item in Shift.PossibleItems((Generator)i))
                sources[item] = generators[i];

            foreach (Item item in Enum.GetValues(typeof(Item)))
            {
                if (item == Item.Empty)
                    continue;

                var recipe = Shift.FindRecipe(item);
                string ingredients = recipe.Product == Item.Empty
                    ? $"Генератор «{sources[item]}»"
                    : $"{Shift.Name(recipe.First)} + {Shift.Name(recipe.Second)}";
                var row = DesktopUi.ListRow(scroll, item.ToString(), 52);
                ui.Panel(row, Palette.Paper);
                var iconBounds = DesktopUi.Box(row, "IconWell", 7, 5, 42, 42);
                ui.Frame(iconBounds, Palette.Empty, inset: true);
                ui.Panel(DesktopUi.Box(row, "Divider", 251, 8, 1, 36), Palette.Line);
                var entry = new Row
                {
                    Item = item,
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
            foreach (Row row in rows)
            {
                bool known = shift.HasDiscovered(row.Item);
                art.Render(row.Icon, known ? row.Item : Item.Empty);
                row.UnknownIcon.gameObject.SetActive(!known);
                row.Name.text = known ? Shift.Name(row.Item) : "???";
                row.Ingredients.text = known ? row.Recipe : "???";
            }
        }
    }
}
