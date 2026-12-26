using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace NewYearHustle
{
    internal sealed class PuddleChat
    {
        private const double BusySeconds = 60;
        private static readonly (int Minute, string Author, string Subject, string Message, string[] Replies, bool Call)[] Agenda =
        {
            (9 * 60, "Лена", "Старт смены", "Привет! Витрину снимают сегодня. Напиши, что берёшь в работу первым.",
                new[] { "Начну со снеговика.", "Сначала проверю сроки." }, false),
            (9 * 60 + 35, "Саша", "Фото витрины", "Фотограф уже пришёл. У фонарика пламя должно быть хорошо видно сквозь стекло.",
                new[] { "Отмечу в задаче.", "Покажу на пробном кадре." }, false),
            (10 * 60 + 15, "Лена", "Звонок", "Ты на связи? Фотографу нужен ориентир, когда мы покажем свечу.",
                new[] { "Свечу покажем к сроку.", "Пришлю время в чате." }, true),
        };

        private enum Page
        {
            Conversation,
            TaskPicker,
            Help,
            NoMood
        }

        private sealed class Colleague
        {
            internal string Name { get; }
            internal UnityEngine.UI.Image Face;
            internal TextMeshProUGUI Status;
            internal int HelpedOrder = -1;
            internal Item LastHint;
            internal bool GaveHelp;
            internal double BusyUntil;

            internal Colleague(string name) => Name = name;
        }

        private sealed class HelpTask
        {
            internal string Title;
            internal Colleague Owner;
            internal RectTransform Bounds;
            internal bool UseSecondIngredient;
        }

        private readonly Action changed;
        private readonly Dictionary<string, Colleague> colleagues = new();
        private readonly HelpTask[] tasks = new HelpTask[Shift.OrderCount];
        private readonly string[] answers = new string[Agenda.Length];
        private readonly bool[] accepted = new bool[Agenda.Length];
        private readonly RectTransform[] entries = new RectTransform[Agenda.Length];
        private readonly UnityEngine.UI.Image[] entryFaces = new UnityEngine.UI.Image[Agenda.Length];
        private readonly TextMeshProUGUI[] entryStatuses = new TextMeshProUGUI[Agenda.Length];
        private readonly TextMeshProUGUI[] choiceLabels = new TextMeshProUGUI[2];
        private readonly GameObject choices;
        private readonly TextMeshProUGUI author;
        private readonly TextMeshProUGUI context;
        private readonly RectTransform messageBox;
        private readonly TextMeshProUGUI message;
        private readonly TextMeshProUGUI answer;
        private readonly TextMeshProUGUI answerCaption;
        private readonly TextMeshProUGUI choiceCaption;
        private readonly UnityEngine.UI.ScrollRect picker;
        private readonly UnityEngine.UI.Button helpButton;
        private readonly TextMeshProUGUI helpCaption;
        private readonly GameObject busyNotice;
        private readonly GameObject emptyPicker;

        private Shift shift;
        private Colleague colleague;
        private Page page;
        private Page pageBeforePicker;
        private int arrived;
        private int read;
        private int selected = -1;

        internal PuddleChat(RectTransform content, DesktopUi ui, Action changed)
        {
            this.changed = changed;
            for (int i = 0; i < tasks.Length; i++)
            {
                OrderBrief brief = OrderBrief.For(Shift.OrderAt(i).Product);
                tasks[i] = new HelpTask { Title = brief.Title, Owner = GetColleague(brief.Author) };
            }
            foreach (var entry in Agenda)
                GetColleague(entry.Author);

            ui.Label(content, "InboxTitle", "Коллеги", new Rect(14, 43, 139, 25), 18, Palette.Ink, true);
            var inbox = DesktopUi.Box(content, "Inbox", 12, 72, 152, 386);
            var inboxList = BuildList(inbox, ui);
            BuildContacts(inboxList, ui);

            var conversation = DesktopUi.Box(content, "Conversation", 174, 45, 350, 413);
            ui.Frame(conversation, Palette.Paper, inset: true);
            author = ui.Label(conversation, "Author", "", new Rect(12, 10, 326, 28), 21, Palette.Ink, true);
            context = ui.Label(conversation, "Context", "", new Rect(12, 39, 326, 23), 13, Palette.Muted);
            context.overflowMode = TextOverflowModes.Ellipsis;
            messageBox = DesktopUi.Box(conversation, "Message", 12, 72, 326, 95);
            ui.Panel(messageBox, Palette.Phenomenon);
            message = ui.Label(messageBox, "Text", "", new Rect(10, 10, 306, 74), 15,
                Palette.Ink, alignment: TextAlignmentOptions.TopLeft);
            message.textWrappingMode = TextWrappingModes.Normal;

            answerCaption = ui.Label(conversation, "You", "Ты", new Rect(12, 189, 326, 22), 14, Palette.Ink, true);
            answer = ui.Label(conversation, "Answer", "", new Rect(12, 216, 326, 74), 15,
                Palette.Ink, alignment: TextAlignmentOptions.TopLeft);
            answer.textWrappingMode = TextWrappingModes.Normal;

            choices = DesktopUi.Box(conversation, "Choices", 12, 188, 326, 148).gameObject;
            choiceCaption = ui.Label(choices.transform, "Caption", "Ответ", new Rect(0, 0, 326, 24), 14, Palette.Ink, true);
            for (int i = 0; i < choiceLabels.Length; i++)
            {
                int option = i;
                var choice = DesktopUi.Box(choices.transform, "Reply", 0, 31 + i * 53, 326, 45);
                ui.Button(choice, Palette.People, () => Choose(option), out _);
                choiceLabels[i] = ui.Label(choice, "Caption", "", new Rect(10, 4, 306, 37), 15, Palette.Ink, true);
                choiceLabels[i].textWrappingMode = TextWrappingModes.Normal;
            }

            var busyBox = DesktopUi.Box(conversation, "BusyNotice", 12, 178, 326, 46);
            ui.Frame(busyBox, Palette.Material, inset: true);
            ui.Label(busyBox, "Text", "Пока не могу помочь. Напиши через минуту.",
                new Rect(10, 5, 306, 36), 14, Palette.Ink).textWrappingMode = TextWrappingModes.Normal;
            busyNotice = busyBox.gameObject;

            var pickerBounds = DesktopUi.Box(conversation, "TaskPicker", 12, 72, 326, 272);
            picker = BuildList(pickerBounds, ui);
            emptyPicker = ui.Label(picker.viewport, "Empty", "Незавершённых задач нет.",
                new Rect(14, 12, 270, 28), 14, Palette.Muted).gameObject;
            for (int i = 0; i < tasks.Length; i++)
            {
                int order = i;
                var row = AddRow(picker, "Task", 46);
                ui.Button(row, Palette.Paper, () => GiveHint(order), out _);
                var title = ui.Label(row, "Title", tasks[i].Title, new Rect(8, 3, 276, 40), 15, Palette.Ink, true);
                title.textWrappingMode = TextWrappingModes.Normal;
                tasks[i].Bounds = row;
            }

            var help = DesktopUi.Box(conversation, "Help", 12, 365, 326, 34);
            helpButton = ui.Button(help, Palette.People, RequestHelp, out _);
            helpCaption = ui.Label(help, "Caption", "Помоги с задачей", new Rect(8, 3, 310, 28), 15, Palette.Ink,
                true, TextAlignmentOptions.Center);
        }

        private Colleague GetColleague(string name)
        {
            if (!colleagues.TryGetValue(name, out var contact))
            {
                contact = new Colleague(name);
                colleagues.Add(name, contact);
            }
            return contact;
        }

        private void BuildContacts(UnityEngine.UI.ScrollRect list, DesktopUi ui)
        {
            foreach (Colleague contact in colleagues.Values)
            {
                var row = AddRow(list, "Contact", 47);
                ui.Button(row, Palette.Paper, () => SelectContact(contact), out contact.Face);
                ui.Label(row, "Name", contact.Name, new Rect(8, 4, 112, 22), 16, Palette.Ink, true);
                contact.Status = ui.Label(row, "Status", "", new Rect(8, 25, 112, 18), 12, Palette.Muted);
            }

            var title = AddRow(list, "MessagesHeading", 24);
            ui.Label(title, "Caption", "Сообщения", new Rect(3, 3, 118, 18), 13, Palette.Muted, true);
            for (int i = 0; i < entries.Length; i++)
            {
                int index = i;
                var row = AddRow(list, "Conversation", 53);
                ui.Button(row, Palette.Paper, () => SelectMessage(index), out entryFaces[i]);
                ui.Label(row, "Author", Agenda[i].Author, new Rect(8, 4, 112, 23), 16, Palette.Ink, true);
                entryStatuses[i] = ui.Label(row, "Status", "", new Rect(8, 27, 112, 19), 12, Palette.Muted);
                entries[i] = row;
            }
        }

        private static UnityEngine.UI.ScrollRect BuildList(RectTransform bounds, DesktopUi ui)
        {
            ui.Frame(bounds, Palette.Empty, inset: true);
            float width = bounds.rect.width;
            float height = bounds.rect.height;
            var viewport = DesktopUi.Box(bounds, "Viewport", 2, 2, width - 18, height - 4);
            ui.Panel(viewport, Palette.Empty, input: true);
            viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();

            var content = DesktopUi.Box(viewport, "Content", 0, 0, 0, 0);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.spacing = 5;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit =
                UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            var track = DesktopUi.Box(bounds, "Scrollbar", width - 16, 2, 14, height - 4);
            ui.Frame(track, Palette.Line, input: true, inset: true);
            var sliding = DesktopUi.Box(track, "SlidingArea", 2, 2, 10, height - 8);
            var thumb = DesktopUi.Box(sliding, "Thumb", 0, 0, 0, 0);
            var face = ui.Frame(thumb, Palette.People, input: true);
            var scrollbar = track.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
            scrollbar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = thumb;
            scrollbar.targetGraphic = face;
            scrollbar.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };

            var scroll = bounds.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scroll.inertia = false;
            scroll.scrollSensitivity = 30;
            scroll.verticalScrollbar = scrollbar;
            return scroll;
        }

        private static RectTransform AddRow(UnityEngine.UI.ScrollRect list, string name, float height)
        {
            var row = DesktopUi.Box(list.content, name, 0, 0, 0, height);
            row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = height;
            return row;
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
            foreach (Colleague contact in colleagues.Values)
            {
                contact.HelpedOrder = -1;
                contact.LastHint = Item.Empty;
                contact.GaveHelp = false;
                contact.BusyUntil = 0;
            }
            foreach (HelpTask task in tasks)
                task.UseSecondIngredient = false;

            arrived = 0;
            read = 0;
            selected = -1;
            colleague = null;
            page = Page.Conversation;
            Render();
        }

        internal (bool NewMessage, bool NewCall) Advance(int minute)
        {
            int newestMessage = -1;
            bool newCall = false;
            while (arrived < Agenda.Length && minute >= Agenda[arrived].Minute)
            {
                if (Agenda[arrived].Call)
                    newCall = true;
                else
                    newestMessage = arrived;

                arrived++;
            }

            if (newestMessage >= 0)
                SelectMessage(newestMessage);
            else if (newCall)
                Render();
            return (newestMessage >= 0, newCall);
        }

        internal void MarkSeen() => read = arrived;

        internal void RefreshOrders(Shift currentShift)
        {
            shift = currentShift;
            RenderHelpControls();
        }

        internal void UpdateBusy(double now)
        {
            bool expired = false;
            foreach (Colleague contact in colleagues.Values)
            {
                if (contact.BusyUntil > 0 && now >= contact.BusyUntil)
                {
                    contact.BusyUntil = 0;
                    expired = true;
                }
            }

            if (expired)
                Render();
        }

        private bool IsIncomingCall(int index) => Agenda[index].Call && !accepted[index] && answers[index] == null;

        private void SelectContact(Colleague contact)
        {
            colleague = contact;
            selected = -1;
            page = contact.HelpedOrder >= 0 ? Page.Help : Page.Conversation;
            Render();
        }

        private void SelectMessage(int index)
        {
            selected = index;
            colleague = colleagues[Agenda[index].Author];
            page = Page.Conversation;
            Render();
        }

        private void Choose(int option)
        {
            if (page != Page.Conversation || selected < 0 || selected >= arrived || answers[selected] != null)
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

        private bool CanHelpWithTask(int index) =>
            colleague != null && tasks[index].Owner == colleague && shift != null && shift.CanDeliver(index);

        private bool HasUnfinishedTasks()
        {
            for (int i = 0; i < tasks.Length; i++)
            {
                if (CanHelpWithTask(i))
                    return true;
            }
            return false;
        }

        private void RequestHelp()
        {
            if (page == Page.TaskPicker)
            {
                page = pageBeforePicker;
                Render();
                return;
            }

            if (colleague == null || !HasUnfinishedTasks())
                return;

            double now = Time.realtimeSinceStartupAsDouble;
            UpdateBusy(now);
            if (colleague.BusyUntil > 0 || colleague.GaveHelp)
            {
                if (colleague.GaveHelp)
                {
                    colleague.GaveHelp = false;
                    colleague.BusyUntil = now + BusySeconds;
                }

                page = Page.Help;
                Render();
                return;
            }

            if (!shift.CanRequestHint)
            {
                ShowNoMood();
                return;
            }

            pageBeforePicker = page;
            page = Page.TaskPicker;
            Render();
            picker.content.anchoredPosition = Vector2.zero;
        }

        private void GiveHint(int order)
        {
            if (page != Page.TaskPicker || !CanHelpWithTask(order))
                return;

            HelpTask task = tasks[order];
            Item item = Shift.HintIngredientFor(Shift.OrderAt(order).Product, task.UseSecondIngredient);
            if (item == Item.Empty)
                return;

            if (!shift.TrySpendMoodOnHint())
            {
                ShowNoMood();
                return;
            }

            task.UseSecondIngredient = !task.UseSecondIngredient;
            colleague.HelpedOrder = order;
            colleague.LastHint = item;
            colleague.GaveHelp = true;
            page = Page.Help;
            Render();
            changed();
        }

        private void ShowNoMood()
        {
            page = Page.NoMood;
            Render();
        }

        private void Render()
        {
            foreach (Colleague contact in colleagues.Values)
            {
                bool busy = contact.BusyUntil > 0;
                contact.Face.color = busy ? Palette.Material : contact == colleague ? Palette.People : Palette.Paper;
                contact.Status.text = busy ? "Занят" : "На связи";
            }

            for (int i = 0; i < entries.Length; i++)
            {
                entries[i].gameObject.SetActive(i < arrived);
                if (i >= arrived)
                    continue;

                entryFaces[i].color = IsIncomingCall(i) ? Palette.Material
                    : i == selected && page == Page.Conversation ? Palette.People : Palette.Paper;
                entryStatuses[i].text = answers[i] != null ? "Есть ответ" : Agenda[i].Subject;
            }

            author.text = colleague?.Name ?? "Коллеги";
            bool hasMessage = page == Page.Conversation && selected >= 0 && selected < arrived;
            bool answered = hasMessage && answers[selected] != null;
            messageBox.gameObject.SetActive(page != Page.TaskPicker);
            choices.SetActive(hasMessage && !answered);
            answerCaption.gameObject.SetActive(answered);
            answer.gameObject.SetActive(answered);
            answer.text = answered ? answers[selected] : "";
            busyNotice.SetActive(page == Page.Help && colleague.BusyUntil > 0);

            if (page == Page.TaskPicker)
            {
                context.text = $"Выбери задачу · настроение -{Shift.HintMoodCost}";
            }
            else if (page == Page.NoMood)
            {
                context.text = "Помощь с задачей";
                message.text = "Для подсказки нужно настроение. Возьми перерыв.";
            }
            else if (page == Page.Help)
            {
                context.text = tasks[colleague.HelpedOrder].Title;
                message.text = $"Попробуй «{Shift.Name(colleague.LastHint)}».";
            }
            else if (hasMessage)
            {
                RenderMessage(answered);
            }
            else
            {
                context.text = "";
                message.text = colleague == null ? "Здесь появятся сообщения коллег." : "Можно попросить подсказку к задаче.";
            }

            RenderHelpControls();
        }

        private void RenderMessage(bool answered)
        {
            var entry = Agenda[selected];
            context.text = $"{Shift.Clock(entry.Minute)} · {entry.Subject}";
            bool calling = IsIncomingCall(selected);
            message.text = calling ? $"{entry.Author} звонит." : entry.Message;
            if (answered)
                return;

            choiceCaption.text = calling ? "Входящий звонок" : "Ответ";
            choiceLabels[0].text = calling ? "Принять" : entry.Replies[0];
            choiceLabels[1].text = calling ? "Отклонить" : entry.Replies[1];
        }

        private void RenderHelpControls()
        {
            bool chooseTask = page == Page.TaskPicker;
            picker.gameObject.SetActive(chooseTask);
            helpButton.gameObject.SetActive(colleague != null && shift?.Phase == ShiftPhase.Playing);
            helpButton.interactable = chooseTask || HasUnfinishedTasks();
            helpCaption.text = chooseTask ? "Назад" : "Помоги с задачей";
            if (!chooseTask)
                return;

            bool hasTasks = false;
            for (int i = 0; i < tasks.Length; i++)
            {
                bool visible = CanHelpWithTask(i);
                tasks[i].Bounds.gameObject.SetActive(visible);
                hasTasks |= visible;
            }
            emptyPicker.SetActive(!hasTasks);
        }
    }
}
