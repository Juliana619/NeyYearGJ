using System;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class PuddleChat
    {
        private static readonly (int Minute, string Author, string Subject, string Message, string[] Replies, bool Call)[] Agenda =
        {
            (9 * 60, "Лена", "Старт смены", "Привет! Витрину снимают сегодня. Напиши, что берёшь в работу первым.",
                new[] { "Начну со снеговика.", "Сначала проверю сроки." }, false),
            (9 * 60 + 35, "Саша", "Фото витрины", "Фотограф уже пришёл. У фонарика пламя должно быть хорошо видно сквозь стекло.",
                new[] { "Отмечу в задаче.", "Покажу на пробном кадре." }, false),
            (10 * 60 + 15, "Лена", "Звонок", "Ты на связи? Фотографу нужен ориентир, когда мы покажем свечу.",
                new[] { "Свечу покажем к сроку.", "Пришлю время в чате." }, true),
        };

        private readonly Action changed;
        private readonly string[] answers = new string[Agenda.Length];
        private readonly bool[] accepted = new bool[Agenda.Length];
        private readonly RectTransform[] entries = new RectTransform[Agenda.Length];
        private readonly UnityEngine.UI.Image[] entryFaces = new UnityEngine.UI.Image[Agenda.Length];
        private readonly TextMeshProUGUI[] entryStatuses = new TextMeshProUGUI[Agenda.Length];
        private readonly TextMeshProUGUI[] choiceLabels = new TextMeshProUGUI[2];
        private readonly GameObject choices;
        private readonly TextMeshProUGUI author;
        private readonly TextMeshProUGUI context;
        private readonly TextMeshProUGUI message;
        private readonly TextMeshProUGUI answer;
        private readonly TextMeshProUGUI answerCaption;
        private readonly TextMeshProUGUI choiceCaption;

        private int arrived;
        private int read;
        private int selected;

        internal PuddleChat(RectTransform content, DesktopUi ui, Action changed)
        {
            this.changed = changed;
            ui.Label(content, "InboxTitle", "Коллеги", new Rect(14, 43, 139, 25), 18, Palette.Ink, true);
            var inbox = DesktopUi.Box(content, "Inbox", 12, 72, 152, 386);
            ui.Frame(inbox, Palette.Empty, inset: true);
            for (int i = 0; i < entries.Length; i++)
            {
                int entryIndex = i;
                var entry = DesktopUi.Box(inbox, "Conversation", 5, 5 + i * 58, 142, 53);
                ui.Button(entry, Palette.Paper, () => Select(entryIndex), out entryFaces[i]);
                ui.Label(entry, "Author", Agenda[i].Author, new Rect(8, 4, 126, 23), 16, Palette.Ink, true);
                entryStatuses[i] = ui.Label(entry, "Status", "", new Rect(8, 27, 128, 19), 12, Palette.Muted);
                entries[i] = entry;
            }

            var conversation = DesktopUi.Box(content, "Conversation", 174, 45, 350, 413);
            ui.Frame(conversation, Palette.Paper, inset: true);
            author = ui.Label(conversation, "Author", "", new Rect(12, 10, 326, 28), 21, Palette.Ink, true);
            context = ui.Label(conversation, "Context", "", new Rect(12, 39, 326, 20), 13, Palette.Muted);
            var messageBox = DesktopUi.Box(conversation, "Message", 12, 72, 326, 95);
            ui.Panel(messageBox, Palette.Phenomenon);
            message = ui.Label(messageBox, "Text", "", new Rect(10, 10, 306, 74), 15,
                Palette.Ink, alignment: TextAlignmentOptions.TopLeft);
            message.textWrappingMode = TextWrappingModes.Normal;

            answerCaption = ui.Label(conversation, "You", "Ты", new Rect(12, 189, 326, 22), 14, Palette.Ink, true);
            answer = ui.Label(conversation, "Answer", "", new Rect(12, 216, 326, 74), 15,
                Palette.Ink, alignment: TextAlignmentOptions.TopLeft);
            answer.textWrappingMode = TextWrappingModes.Normal;

            choices = DesktopUi.Box(conversation, "Choices", 12, 188, 326, 167).gameObject;
            choiceCaption = ui.Label(choices.transform, "Caption", "Ответ", new Rect(0, 0, 326, 24), 14, Palette.Ink, true);
            for (int i = 0; i < choiceLabels.Length; i++)
            {
                int option = i;
                var choice = DesktopUi.Box(choices.transform, "Reply", 0, 31 + i * 53, 326, 45);
                ui.Button(choice, Palette.People, () => Choose(option), out _);
                choiceLabels[i] = ui.Label(choice, "Caption", "", new Rect(10, 4, 306, 37), 15, Palette.Ink, true);
                choiceLabels[i].textWrappingMode = TextWrappingModes.Normal;
            }
        }

        internal int Unread => arrived - read;

        internal bool HasIncomingCall
        {
            get
            {
                for (int i = 0; i < arrived; i++)
                {
                    if (IsIncomingCall(i))
                        return true;
                }

                return false;
            }
        }

        internal void Reset()
        {
            Array.Clear(answers, 0, answers.Length);
            Array.Clear(accepted, 0, accepted.Length);
            arrived = 0;
            read = 0;
            selected = 0;
            Render();
        }

        internal (bool NewMessage, bool NewCall) Advance(int minute)
        {
            bool newMessage = false;
            bool newCall = false;
            while (arrived < Agenda.Length && minute >= Agenda[arrived].Minute)
            {
                if (Agenda[arrived].Call)
                {
                    newCall = true;
                }
                else
                {
                    selected = arrived;
                    newMessage = true;
                }

                arrived++;
            }

            if (newMessage || newCall)
                Render();
            return (newMessage, newCall);
        }

        internal void MarkSeen() => read = arrived;

        private bool IsIncomingCall(int index) => Agenda[index].Call && !accepted[index] && answers[index] == null;

        private void Select(int index)
        {
            selected = index;
            Render();
        }

        private void Choose(int option)
        {
            if (selected >= arrived || answers[selected] != null)
                return;

            if (IsIncomingCall(selected))
            {
                if (option == 0)
                    accepted[selected] = true;
                else
                    answers[selected] = "Звонок отклонён.";
            }
            else
            {
                answers[selected] = Agenda[selected].Replies[option];
            }

            Render();
            changed();
        }

        private void Render()
        {
            for (int i = 0; i < entries.Length; i++)
            {
                entries[i].gameObject.SetActive(i < arrived);
                if (i >= arrived)
                    continue;

                entryFaces[i].color = IsIncomingCall(i) ? Palette.Material : i == selected ? Palette.People : Palette.Paper;
                entryStatuses[i].text = answers[i] != null ? "Есть ответ" : Agenda[i].Subject;
            }

            bool hasMessage = arrived > 0;
            bool answered = hasMessage && answers[selected] != null;
            author.text = hasMessage ? Agenda[selected].Author : "Коллеги";
            context.text = hasMessage ? $"{Shift.Clock(Agenda[selected].Minute)} · {Agenda[selected].Subject}" : "";
            message.text = hasMessage ? Agenda[selected].Message : "Здесь появятся сообщения коллег.";
            choices.SetActive(hasMessage && !answered);
            answerCaption.gameObject.SetActive(answered);
            answer.gameObject.SetActive(answered);
            answer.text = answered ? answers[selected] : "";
            if (!hasMessage || answered)
                return;

            bool calling = IsIncomingCall(selected);
            if (calling)
                message.text = $"{Agenda[selected].Author} звонит.";
            choiceCaption.text = calling ? "Входящий звонок" : "Ответ";
            choiceLabels[0].text = calling ? "Принять" : Agenda[selected].Replies[0];
            choiceLabels[1].text = calling ? "Отклонить" : Agenda[selected].Replies[1];
        }
    }
}
