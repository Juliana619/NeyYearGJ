using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NewYearHustle
{
    internal sealed class OrderBrief
    {
        private readonly (int Index, int Start, int Length)[] spans;
        private readonly bool[] pinned;
        private readonly string[] captions;

        internal string Title { get; }
        internal string Author { get; }
        internal string OriginalDescription { get; }
        internal string Description { get; private set; }
        internal int HintCount => pinned.Length;

        private OrderBrief(Order order)
        {
            Title = order.Title;
            Author = order.Author;
            OriginalDescription = order.Client.Length == 0 ? order.Message : $"{order.Message}\n\nДля кого · {order.Client}";
            string[] anchors = order.InlineHints.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            pinned = new bool[anchors.Length];
            captions = order.Hint.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            var matches = new List<(int Index, int Start, int Length)>();
            for (int i = 0; i < anchors.Length; i++)
            {
                foreach (string phrase in anchors[i].Split('|', StringSplitOptions.RemoveEmptyEntries))
                {
                    int start = order.Message.IndexOf(phrase, StringComparison.Ordinal);
                    if (start >= 0)
                        matches.Add((i, start, phrase.Length));
                }
            }

            spans = matches.OrderBy(span => span.Start).ToArray();
            UpdateText();
        }

        internal static OrderBrief For(Order order) => new OrderBrief(order);

        internal bool IsPinned(int index) => pinned[index];

        internal string HintCaptionAt(int index) => captions[index];

        internal bool Pin(int index)
        {
            if (index < 0 || index >= pinned.Length || pinned[index])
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
            var full = new StringBuilder(OriginalDescription.Length);
            int offset = 0;
            foreach (var span in spans)
            {
                if (span.Start < offset)
                    continue;

                bool selected = pinned[span.Index];
                full.Append(OriginalDescription, offset, span.Start - offset)
                    .Append("<link=\"").Append(span.Index).Append("\"><color=")
                    .Append(selected ? "#142A21" : "#225C41").Append("><b><u>");
                if (selected)
                    full.Append("<mark=#7CAF6C55>");
                full.Append(OriginalDescription, span.Start, span.Length);
                if (selected)
                    full.Append("</mark>");
                full.Append("</u></b></color></link>");
                offset = span.Start + span.Length;
            }

            full.Append(OriginalDescription, offset, OriginalDescription.Length - offset);
            Description = full.ToString();
        }
    }
}
