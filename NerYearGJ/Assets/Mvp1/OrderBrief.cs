using System;
using System.Text;

namespace NewYearHustle
{
    internal sealed class OrderBrief
    {
        private readonly string description;
        private readonly Hint[] hints;
        private readonly int[] hintStarts;
        private readonly bool[] pinned;

        internal string Title { get; }
        internal string Author { get; }
        internal string OriginalDescription => description;
        internal string Description { get; private set; }
        internal string Summary { get; private set; }

        private readonly struct Hint
        {
            internal Hint(string excerpt, string summary = null)
            {
                Excerpt = excerpt;
                Summary = summary ?? excerpt;
            }

            internal string Excerpt { get; }
            internal string Summary { get; }
        }

        private OrderBrief(string title, string author, string description, params Hint[] hints)
        {
            Title = title;
            Author = author;
            this.description = description;
            this.hints = hints;
            hintStarts = new int[hints.Length];
            pinned = new bool[hints.Length];

            int offset = 0;
            for (int i = 0; i < hints.Length; i++)
            {
                string excerpt = hints[i].Excerpt;
                int start = description.IndexOf(excerpt, offset, StringComparison.Ordinal);
                if (start < 0)
                    throw new ArgumentException($"Missing hint «{excerpt}» in «{title}».", nameof(hints));

                hintStarts[i] = start;
                offset = start + excerpt.Length;
            }
            UpdateText();
        }

        internal static OrderBrief For(Item item) => item switch
        {
            Item.Snowman => new OrderBrief(
                "Украшение на вход в офис", "Лена",
                "Наш директор попросил украсить вход в офис чем-то большим и снежным. Еще он отметил, что в эпоху ИИ нам всем важно оставаться человечными. Пусть украшение это подчеркнет!",
                new Hint("большим"), new Hint("снежным"), new Hint("человечными", "человечным")),
            Item.Candle => new OrderBrief(
                "Украшение для магазина", "Лена",
                "Магазин товаров для дома IDEA попросил украшение, которое они хотят поставить у окна для привлечения покупателей. Что-то яркое, теплое и уютное. Так же магазин отчитался, что прошел все проверки для открытия, включая проверку пожаробезопасности.",
                new Hint("яркое"), new Hint("теплое"), new Hint("уютное"),
                new Hint("проверку пожаробезопасности", "прошли проверку пожаробезопасности")),
            Item.Lantern => new OrderBrief(
                "Свеча на витрину улучшенная", "Саша",
                "Конкуренты магазина IDEA захотели украсить себе окна точно так же, но вариант с обычной свечой им не подходит (нашел информацию, что проверку пожаробезопасности они не проходили). Может быть придумаем что-то похожее, но более безопасное?",
                new Hint("свечой"), new Hint("безопасное")),
            _ => throw new ArgumentOutOfRangeException(nameof(item), item, "No brief for this order.")
        };

        internal bool Pin(int index)
        {
            if (index < 0 || index >= hints.Length || pinned[index])
                return false;

            pinned[index] = true;
            UpdateText();
            return true;
        }

        internal void Reset()
        {
            Array.Clear(pinned, 0, pinned.Length);
            UpdateText();
        }

        private void UpdateText()
        {
            var full = new StringBuilder(description.Length);
            var summary = new StringBuilder();
            int offset = 0;
            for (int i = 0; i < hints.Length; i++)
            {
                Hint hint = hints[i];
                int start = hintStarts[i];
                full.Append(description, offset, start - offset)
                    .Append("<link=\"").Append(i).Append("\"><color=")
                    .Append(pinned[i] ? "#142A21" : "#225C41").Append("><u>");
                if (pinned[i])
                {
                    full.Append("<mark=#7CAF6C55>").Append(hint.Excerpt).Append("</mark>");
                    if (summary.Length > 0)
                        summary.Append(" · ");
                    summary.Append(hint.Summary);
                }
                else
                {
                    full.Append(hint.Excerpt);
                }

                full.Append("</u></color></link>");
                offset = start + hint.Excerpt.Length;
            }

            full.Append(description, offset, description.Length - offset);
            Description = full.ToString();
            Summary = summary.ToString();
        }
    }
}
