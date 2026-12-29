using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NewYearHustle
{
    internal sealed class PuddleChat
    {
        private const double BusySeconds = 30;
        private const int WorkActionsBetweenPosts = 3;
        private const int BossReplyRequired = -1;
        private const string BossName = "Начальник";
        private const string DoskaDownloadUrl = "https://doska.program/happynewyear/install";
        private static readonly (string Message, string Reply)[] BossWarnings =
        {
            ("Ты просрочила задачу! На тебя вообще можно положиться? Еще раз такое повторится и я буду очень-очень зол!",
                "Извините, пожалуйста. Я постараюсь больше не косячить :("),
            ("Ты что расслабилась, я не понял? На носу Новый год, работы дофига! Работай нормально, иначе лишу тебя премии!",
                "Я что-то не уследила за временем, извините. Не лишайте, пожалуйста, я хочу коту подарок сделать!"),
            ("Ну ты даешь, просрочить три задачи за день! Ты всех нас подвела! Остаешься без премии!!!!!!!!",
                "Простите...")
        };
        private static readonly string[] CallButtons = { "Принять", "Отклонить" };
        private static readonly PuddleEntry[] Agenda = PuddleAgenda.Entries;
        private static readonly string[] FriendlyReactions = { "Smile", "Hearts", "Bouquet", "Snowflake", "PartyPopper" };
        private static readonly string[] AggressiveReactions = { "Crying", "Disappointed", "Angry", "BrokenHeart" };
        private const float EarliestComplaintSeconds = 120;
        private const float LatestComplaintSeconds = 300;

        private sealed class Colleague
        {
            internal string Name { get; }
            internal string Role { get; }
            internal string About { get; }
            internal PortraitArt Portrait { get; }
            internal readonly List<PuddleMessage> Messages = new();
            internal ContactRow Row;
            internal ScrollRect Feed;
            internal int Unread;
            internal bool ScrollToLatest;
            internal double BusyUntil;

            internal Colleague(string name, string role, string about, PortraitArt portrait)
            {
                Name = name;
                Role = role;
                About = about;
                Portrait = portrait;
            }
        }

        private sealed class ContactRow
        {
            internal readonly RectTransform Bounds;
            private readonly Image face;
            private readonly Image badge;
            private readonly TextMeshProUGUI badgeLabel;
            private readonly TextMeshProUGUI preview;
            private readonly TextMeshProUGUI time;
            private readonly float previewWidth;

            internal ContactRow(DesktopUi ui, ScrollRect contacts, Colleague contact, Action select, Action profile)
            {
                const float left = 51;
                float width = contacts.viewport.rect.width - 8;
                Bounds = DesktopUi.ListRow(contacts, contact.Name, 62);
                ui.Button(Bounds, Palette.Paper, select, out face);
                var portrait = new PuddlePortrait(ui, Bounds, "Avatar", new Rect(7, 10, 36, 36), profile);
                portrait.Set(contact.Name, contact.Portrait);
                var name = ui.ReadingLabel(Bounds, "Name", contact.Name,
                    new Rect(left, 6, width - left - 54, 22), 16, Palette.Ink, true);
                name.enableAutoSizing = true;
                name.fontSizeMin = 12;
                name.fontSizeMax = 16;
                PuddleMessage.TruncateLine(name);
                time = ui.ReadingLabel(Bounds, "Time", "", new Rect(width - 49, 7, 40, 20), 11, Palette.Muted,
                    alignment: TextAlignmentOptions.Right);

                previewWidth = width - left - 8;
                preview = ui.ReadingLabel(Bounds, "Preview", "", new Rect(left, 30, previewWidth, 21), 13, Palette.Muted);
                PuddleMessage.TruncateLine(preview);
                badge = ui.Panel(DesktopUi.Box(Bounds, "Badge", width - 32, 31, 24, 20), Palette.Pine);
                badgeLabel = ui.ReadingLabel(badge.transform, "Count", "", new Rect(0, 0, 24, 20),
                    12, Palette.White, true, TextAlignmentOptions.Center);
            }

            internal string Preview => preview.text;
            internal string Clock => time.text;

            internal void SetPreview(string text, string clock)
            {
                preview.text = text;
                time.text = clock;
            }

            internal void Render(bool selected, int unread, bool needsAttention)
            {
                face.color = selected ? Palette.People : Palette.Paper;
                bool showBadge = unread > 0 || needsAttention;
                badge.gameObject.SetActive(showBadge);
                badge.color = unread > 0 ? Palette.Pine : Palette.Gold;
                badgeLabel.color = unread > 0 ? Palette.White : Palette.Ink;
                badgeLabel.text = unread > 0 ? (unread > 99 ? "99+" : unread.ToString()) : "!";
                preview.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                    showBadge ? previewWidth - 28 : previewWidth);
            }
        }

        private sealed class Post
        {
            internal Colleague Contact;
            internal PuddleMessage View;
            internal int Minute;
            internal bool Ringing;
            internal bool Answered;
            internal bool Declined;
            internal bool Reported;
            internal double ReplyDue;
        }

        private sealed class HelpTask
        {
            internal readonly Colleague Owner;
            internal readonly RectTransform Row;
            internal bool UseSecondIngredient;

            internal HelpTask(Colleague owner, RectTransform row)
            {
                Owner = owner;
                Row = row;
            }
        }

        private readonly DesktopUi ui;
        private readonly ColleaguePortraits portraits;
        private readonly GameAudio audio;
        private readonly ItemArt itemArt;
        private readonly Action changed;
        private readonly DesktopPictures pictures;
        private readonly Action<DesktopPicture> pictureSaved;
        private readonly Action<DesktopPicture> openPicture;
        private readonly Action downloadDoska;
        private readonly Action<int> hintGiven;
        private readonly Action<int> ingredientAccepted;
        private readonly Action<bool> socialReply;
        private readonly Dictionary<string, Colleague> colleagues = new();
        private readonly Post[] posts = new Post[Agenda.Length];
        private readonly PuddleMessage[] ingredientPosts = new PuddleMessage[Week.Unlocks.Length];
        private readonly HelpTask[] tasks = new HelpTask[Shift.OrderCount];
        private readonly PuddlePortrait dialogPortrait;
        private readonly TextMeshProUGUI dialogName;
        private readonly TextMeshProUGUI dialogStatus;
        private readonly Button dialogHelp;
        private readonly ScrollRect contacts;
        private readonly GameObject emptyDialog;
        private readonly GameObject newestButton;
        private readonly GameObject overlay;
        private readonly GameObject profileCard;
        private readonly GameObject taskCard;
        private readonly PuddlePortrait profilePortrait;
        private readonly TextMeshProUGUI profileName;
        private readonly TextMeshProUGUI profileRole;
        private readonly TextMeshProUGUI profileStatus;
        private readonly TextMeshProUGUI profileAbout;
        private readonly Button helpButton;
        private readonly ScrollRect picker;

        private Shift shift;
        private Colleague selected;
        private Colleague profile;
        private Colleague guidedContact;
        private int arrived;
        private int nextColleaguePostAt;
        private DayStart dayStart;
        private PuddleMessage bossReply;
        private double replyClock;
        private int displayedDialogStatus = int.MinValue;
        private int displayedProfileStatus = int.MinValue;

        private sealed class DayStart
        {
            internal int Arrived;
            internal int NextColleaguePostAt;
            internal Colleague Selected;
            internal PuddleMessage[] IngredientPosts;
            internal bool[] SecondHints;
            internal (bool Ringing, bool Answered, bool Declined, bool Reported, double ReplyDue)[] Posts;
            internal double ReplyClock;
            internal readonly List<ContactStart> Contacts = new();
        }

        private readonly struct ContactStart
        {
            private readonly Colleague contact;
            private readonly bool[] readMessages;
            private readonly int unread;
            private readonly int order;
            private readonly double busyUntil;
            private readonly string preview;
            private readonly string clock;

            internal ContactStart(Colleague contact)
            {
                this.contact = contact;
                readMessages = new bool[contact.Messages.Count];
                for (int i = 0; i < readMessages.Length; i++)
                    readMessages[i] = contact.Messages[i].Read;
                unread = contact.Unread;
                order = contact.Row.Bounds.GetSiblingIndex();
                busyUntil = contact.BusyUntil;
                preview = contact.Row.Preview;
                clock = contact.Row.Clock;
            }

            internal int Order => order;

            internal void Restore()
            {
                for (int i = contact.Messages.Count - 1; i >= readMessages.Length; i--)
                {
                    contact.Messages[i].Remove();
                    contact.Messages.RemoveAt(i);
                }
                for (int i = 0; i < readMessages.Length; i++)
                    contact.Messages[i].SetRead(readMessages[i]);
                contact.Unread = unread;
                contact.BusyUntil = busyUntil;
                contact.ScrollToLatest = true;
                contact.Row.SetPreview(preview, clock);
                contact.Row.Bounds.SetAsLastSibling();
            }
        }

        internal PuddleChat(RectTransform content, DesktopUi ui, ColleaguePortraits portraits, GameAudio audio,
            ItemArt itemArt, Action changed, DesktopPictures pictures, Action<DesktopPicture> pictureSaved,
            Action<DesktopPicture> openPicture, Action downloadDoska, Action<int> hintGiven, Action<int> ingredientAccepted, Action<bool> socialReply)
        {
            this.ui = ui;
            this.portraits = portraits;
            this.audio = audio;
            this.itemArt = itemArt;
            this.changed = changed;
            this.pictures = pictures;
            this.pictureSaved = pictureSaved;
            this.openPicture = openPicture;
            this.downloadDoska = downloadDoska;
            this.hintGiven = hintGiven;
            this.ingredientAccepted = ingredientAccepted;
            this.socialReply = socialReply;

            foreach (var entry in Agenda)
                GetColleague(entry.Author);
            GetColleague(BossName);
            foreach (IngredientUnlock unlock in Week.Unlocks)
                GetColleague(unlock.Colleague);
            var briefs = new OrderBrief[tasks.Length];
            for (int i = 0; i < briefs.Length; i++)
            {
                briefs[i] = OrderBrief.For(Shift.OrderAt(i));
                GetColleague(briefs[i].Author);
            }

            const float top = 44;
            const float margin = 12;
            const float sidebarWidth = 222;
            const float dialogLeft = margin + sidebarWidth + 10;
            float bodyHeight = content.rect.height - top - margin;
            float dialogWidth = content.rect.width - dialogLeft - margin;

            var sidebar = DesktopUi.Box(content, "Sidebar", margin, top, sidebarWidth, bodyHeight);
            var sidebarHeader = DesktopUi.Box(sidebar, "Heading", 0, 0, sidebarWidth, 42);
            ui.Frame(sidebarHeader, Palette.Desktop);
            ui.ReadingLabel(sidebarHeader, "Caption", "Личные сообщения", new Rect(11, 4, sidebarWidth - 22, 34),
                17, Palette.Ink, true);
            contacts = ui.ScrollList(DesktopUi.Box(sidebar, "Contacts", 0, 49, sidebarWidth, bodyHeight - 49));

            var header = DesktopUi.Box(content, "ChatHeader", dialogLeft, top, dialogWidth, 54);
            ui.Frame(header, Palette.PineLight);
            dialogPortrait = new PuddlePortrait(ui, header, "Avatar", new Rect(8, 7, 40, 40),
                () => OpenProfile(selected));
            dialogName = ui.ReadingLabel(header, "Name", "", new Rect(57, 5, dialogWidth - 315, 25), 19, Palette.White, true);
            PuddleMessage.TruncateLine(dialogName);
            dialogStatus = ui.ReadingLabel(header, "Status", "", new Rect(57, 29, dialogWidth - 315, 18),
                13, Palette.Empty);

            var helpInDialog = DesktopUi.Box(header, "RequestHelp", dialogWidth - 163, 12, 153, 30);
            dialogHelp = ui.Button(helpInDialog, Palette.People, () => RequestHelp(selected), out _);
            ui.ReadingLabel(helpInDialog, "Caption", "Помоги с задачей", new Rect(4, 2, 145, 26), 14, Palette.Ink, true,
                TextAlignmentOptions.Center);

            var jump = DesktopUi.Box(header, "Newest", dialogWidth - 257, 12, 86, 30);
            ui.Button(jump, Palette.Empty, JumpToLatest, out _);
            ui.ReadingLabel(jump, "Caption", "К новым", new Rect(2, 2, 82, 26), 14, Palette.Ink, true,
                TextAlignmentOptions.Center);
            newestButton = jump.gameObject;
            newestButton.SetActive(false);

            var conversations = DesktopUi.Box(content, "Conversations", dialogLeft, top + 61, dialogWidth, bodyHeight - 61);
            foreach (Colleague contact in colleagues.Values)
            {
                contact.Row = new ContactRow(ui, contacts, contact, () => OpenConversation(contact),
                    () => ClickContactPortrait(contact));

                contact.Feed = ui.ScrollList(DesktopUi.Box(conversations, contact.Name, 0, 0,
                    conversations.rect.width, conversations.rect.height));
                contact.Feed.scrollSensitivity = 44;
                contact.Feed.onValueChanged.AddListener(_ =>
                {
                    if (contact == selected)
                        UpdateNewestButton();
                });
                contact.Feed.gameObject.SetActive(false);
            }
            emptyDialog = ui.ReadingLabel(conversations, "Empty", "Сообщений пока нет",
                new Rect(10, 0, dialogWidth - 34, conversations.rect.height), 16, Palette.Muted,
                alignment: TextAlignmentOptions.Center).gameObject;

            var shade = DesktopUi.Box(content, "ProfileOverlay", 4, 39, content.rect.width - 8, content.rect.height - 44);
            ui.Panel(shade, Palette.Scrim, input: true);
            overlay = shade.gameObject;

            RectTransform card = BuildCard(shade, "Profile", "Профиль");
            profileCard = card.gameObject;
            profilePortrait = new PuddlePortrait(ui, card, "PortraitFrame", new Rect(14, 52, 94, 94));
            profileName = ui.ReadingLabel(card, "Name", "", new Rect(121, 51, 251, 29), 22, Palette.Ink, true);
            profileRole = ui.ReadingLabel(card, "Role", "", new Rect(121, 83, 251, 40), 15,
                Palette.Ink, alignment: TextAlignmentOptions.TopLeft);
            profileRole.textWrappingMode = TextWrappingModes.Normal;
            profileStatus = ui.ReadingLabel(card, "Status", "", new Rect(121, 124, 251, 21), 14, Palette.Muted);

            ui.ReadingLabel(card, "AboutHeading", "О себе", new Rect(14, 157, 358, 24), 16, Palette.Pine, true);
            profileAbout = ui.ReadingLabel(card, "About", "", new Rect(14, 185, 358, 65), 15,
                Palette.Ink, alignment: TextAlignmentOptions.TopLeft);
            profileAbout.textWrappingMode = TextWrappingModes.Normal;
            var help = DesktopUi.Box(card, "RequestHelp", 14, 254, 192, 34);
            helpButton = ui.Button(help, Palette.People, () => RequestHelp(profile), out _);
            ui.ReadingLabel(help, "Caption", "Помоги с задачей", new Rect(4, 2, 184, 30), 15, Palette.Ink, true,
                TextAlignmentOptions.Center);

            RectTransform task = BuildCard(shade, "TaskPicker", "Помощь с задачей");
            taskCard = task.gameObject;
            ui.ReadingLabel(task, "Cost", $"Выбери задачу · настроение -{Shift.HintMoodCost}",
                new Rect(14, 45, 358, 25), 14, Palette.Muted);
            picker = ui.ScrollList(DesktopUi.Box(task, "Tasks", 14, 75, 358, 170));
            for (int i = 0; i < tasks.Length; i++)
            {
                int index = i;
                OrderBrief brief = briefs[i];
                RectTransform row = DesktopUi.ListRow(picker, "Task" + (i + 1), 46);
                ui.Button(row, Palette.Paper, () => GiveHint(index), out _);
                ui.ReadingLabel(row, "Title", brief.Title, new Rect(7, 3, 308, 40), 15, Palette.Ink, true)
                    .textWrappingMode = TextWrappingModes.Normal;
                tasks[i] = new HelpTask(colleagues[brief.Author], row);
            }

            var back = DesktopUi.Box(task, "Back", 14, 254, 126, 34);
            ui.Button(back, Palette.Empty, () => SetTaskPicker(false), out _);
            ui.ReadingLabel(back, "Caption", "Назад", new Rect(3, 2, 120, 30), 15, Palette.Ink, true,
                TextAlignmentOptions.Center);
            overlay.SetActive(false);
            taskCard.SetActive(false);
        }

        private RectTransform BuildCard(RectTransform parent, string name, string title)
        {
            const float width = 388;
            const float height = 302;
            RectTransform card = DesktopUi.Box(parent, name, (parent.rect.width - width) / 2,
                (parent.rect.height - height) / 2, width, height);
            ui.Frame(card, Palette.Desktop, input: true);
            RectTransform bar = DesktopUi.Box(card, "TitleBar", 4, 4, 380, 32);
            ui.Panel(bar, Palette.Pine);
            ui.DisplayLabel(bar, "Title", title, new Rect(9, 3, 331, 26), 16, Palette.White, true);
            RectTransform button = DesktopUi.Box(bar, "Close", 350, 4, 26, 24);
            ui.Button(button, Palette.Empty, () =>
            {
                CloseProfile();
                changed();
            }, out _);
            ui.ReadingLabel(button, "Caption", "×", new Rect(1, 0, 24, 24), 16, Palette.Ink, true,
                TextAlignmentOptions.Center);
            return card;
        }

        private Colleague GetColleague(string name)
        {
            if (colleagues.TryGetValue(name, out Colleague existing))
                return existing;

            var (role, about) = Week.Profile(name);
            PortraitArt portrait = portraits.For(name);
            Colleague contact = name switch
            {
                "Лена" => new Colleague(name, "Менеджер проектов",
                    "Веду задачи и слежу за дедлайнами. Если они горят, то я тоже(", portrait),
                "Саша" => new Colleague(name, "Менеджер по съёмкам и внешним заказам",
                    "Хочешь отправить голосовое? Лучше пришли фото.", portrait),
                BossName => new Colleague(name, "Руководитель", "Введите информацию о себе.", portrait),
                _ => new Colleague(name, role, about, portrait)
            };
            colleagues.Add(name, contact);
            return contact;
        }

        internal int Unread
        {
            get
            {
                int count = 0;
                foreach (Colleague contact in colleagues.Values)
                    count += contact.Unread;
                return count;
            }
        }

        internal bool HasIncomingCall => HasCall();
        internal bool WaitingForBossReply => bossReply != null;

        internal bool HasPendingReplies
        {
            get
            {
                if (WaitingForBossReply)
                    return true;

                for (int i = 0; i < arrived; i++)
                {
                    if (!posts[i].Answered && (posts[i].Ringing || Agenda[i].Replies.Length > 0))
                        return true;
                }

                for (int i = 0; i < ingredientPosts.Length; i++)
                {
                    if (ingredientPosts[i] != null && !shift.IsIngredientUnlocked(i))
                        return true;
                }

                return false;
            }
        }

        private bool HasCall(Colleague contact = null)
        {
            for (int i = 0; i < arrived; i++)
            {
                if (posts[i].Ringing && (contact == null || posts[i].Contact == contact))
                    return true;
            }

            return false;
        }

        internal void Reset()
        {
            ClearIngredientGuide();
            Array.Clear(posts, 0, posts.Length);
            Array.Clear(ingredientPosts, 0, ingredientPosts.Length);
            arrived = 0;
            nextColleaguePostAt = 0;
            replyClock = 0;
            dayStart = null;
            bossReply = null;
            shift = null;
            selected = null;
            foreach (Colleague contact in colleagues.Values)
            {
                contact.Feed.gameObject.SetActive(false);
                contact.Feed.StopMovement();
                contact.Feed.content.anchoredPosition = Vector2.zero;
                foreach (Transform child in contact.Feed.content)
                {
                    child.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(child.gameObject);
                }
                contact.Messages.Clear();
                contact.Unread = 0;
                contact.ScrollToLatest = true;
                contact.BusyUntil = 0;
                contact.Row.SetPreview("Нет сообщений", "");
                contact.Row.Bounds.SetAsLastSibling();
            }

            foreach (HelpTask task in tasks)
                task.UseSecondIngredient = false;

            SelectConversation(colleagues[Agenda[0].Author]);
        }

        internal void RememberDayStart()
        {
            dayStart = new DayStart
            {
                Arrived = arrived,
                NextColleaguePostAt = nextColleaguePostAt,
                Selected = selected,
                IngredientPosts = (PuddleMessage[])ingredientPosts.Clone(),
                SecondHints = Array.ConvertAll(tasks, task => task.UseSecondIngredient),
                Posts = new (bool, bool, bool, bool, double)[arrived],
                ReplyClock = replyClock
            };
            for (int i = 0; i < arrived; i++)
            {
                Post post = posts[i];
                dayStart.Posts[i] = (post.Ringing, post.Answered, post.Declined, post.Reported, post.ReplyDue);
            }
            foreach (Colleague contact in colleagues.Values)
                dayStart.Contacts.Add(new ContactStart(contact));
            dayStart.Contacts.Sort((left, right) => left.Order.CompareTo(right.Order));
        }

        internal void RestartDay(Shift currentShift)
        {
            shift = currentShift;
            bossReply = null;
            if (dayStart == null)
                return;

            foreach (ContactStart contact in dayStart.Contacts)
                contact.Restore();
            for (int i = 0; i < dayStart.Arrived; i++)
            {
                int index = i;
                var entry = Agenda[i];
                Post post = posts[i];
                (post.Ringing, post.Answered, post.Declined, post.Reported, post.ReplyDue) = dayStart.Posts[i];
                post.View.SetText(post.Ringing || (entry.Call && post.Answered && post.Declined)
                    ? $"{post.Contact.Name} звонит." : entry.Message);
                SetPostReplies(index);
            }
            Array.Clear(posts, dayStart.Arrived, posts.Length - dayStart.Arrived);
            arrived = dayStart.Arrived;
            nextColleaguePostAt = dayStart.NextColleaguePostAt;
            replyClock = dayStart.ReplyClock;
            dayStart.IngredientPosts.CopyTo(ingredientPosts, 0);
            for (int i = 0; i < ingredientPosts.Length; i++)
            {
                if (ingredientPosts[i] != null)
                    SetIngredientReply(i);
            }
            for (int i = 0; i < tasks.Length; i++)
                tasks[i].UseSecondIngredient = dayStart.SecondHints[i];
            SelectConversation(dayStart.Selected);
        }

        internal RectTransform DoskaDownloadBounds => posts[0]?.View.LinkBounds;
        internal RectTransform HelpBounds => (RectTransform)dialogHelp.transform;

        internal RectTransform VisibleHelpTask(int index) =>
            tasks[index].Row.gameObject.activeInHierarchy ? tasks[index].Row : null;

        internal void ReceiveLenaMessage(Shift currentShift, string text)
        {
            shift = currentShift;
            Colleague lena = colleagues["Лена"];
            AddMessage(lena, lena.Name, shift.Minute, text);
            lena.Unread++;
            lena.ScrollToLatest = true;
            SelectConversation(lena);
            audio.Play(GameSound.Message);
        }

        internal void PrepareIngredientGuide() => SelectConversation(colleagues["Лена"]);

        internal RectTransform GuideIngredientContact(int index)
        {
            guidedContact = colleagues[Week.Unlocks[index].Colleague];
            contacts.vertical = false;
            RectTransform target = guidedContact.Row.Bounds;
            Reveal(contacts, target);
            return target;
        }

        internal RectTransform GuideIngredientReply(int index)
        {
            if (selected != guidedContact)
                return null;

            RectTransform reply = ingredientPosts[index]?.FirstReplyBounds;
            if (reply == null || !reply.gameObject.activeInHierarchy)
                return null;

            selected.Feed.vertical = false;
            Reveal(selected.Feed, reply);
            return reply;
        }

        internal void ClearIngredientGuide()
        {
            contacts.vertical = true;
            if (guidedContact != null)
            {
                guidedContact.Feed.vertical = true;
                guidedContact = null;
            }
        }

        private static void Reveal(ScrollRect scroll, RectTransform target)
        {
            scroll.StopMovement();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            RectTransform viewport = scroll.viewport;
            Rect area = target.rect;
            float top = viewport.InverseTransformPoint(target.TransformPoint(0, area.yMax, 0)).y;
            float bottom = viewport.InverseTransformPoint(target.TransformPoint(0, area.yMin, 0)).y;
            float adjustment = top > viewport.rect.yMax ? viewport.rect.yMax - top : Mathf.Max(0, viewport.rect.yMin - bottom);
            float offset = Mathf.Clamp(scroll.content.anchoredPosition.y + adjustment, 0, FeedBottom(scroll));
            scroll.content.anchoredPosition = new Vector2(0, offset);
        }

        internal bool Advance(Shift currentShift)
        {
            shift = currentShift;
            bool newCall = false;
            bool newMessages = false;
            while (arrived < Agenda.Length)
            {
                var entry = Agenda[arrived];
                if (entry.Day > shift.Day || (entry.Day == shift.Day && entry.Minute > shift.Minute))
                    break;
                bool colleaguePost = entry.Social || entry.Call;
                if (colleaguePost && (shift.TodaysOrdersDone || shift.AwaitingIngredientCollection
                    || shift.ResourceSpendingActions < nextColleaguePostAt))
                    break;

                int index = arrived++;
                int minute = colleaguePost ? shift.Minute : entry.Minute;
                if (colleaguePost)
                    nextColleaguePostAt = shift.ResourceSpendingActions + WorkActionsBetweenPosts;
                newMessages |= !entry.Call;
                Colleague contact = colleagues[entry.Author];
                newCall |= entry.Call;

                string text = entry.Call ? $"{contact.Name} звонит." : entry.Message;
                PuddleMessage message = AddMessage(contact, contact.Name, minute, text, entry.Subject);
                posts[index] = new Post
                {
                    Contact = contact,
                    View = message,
                    Minute = minute,
                    Ringing = entry.Call,
                    ReplyDue = entry.Social
                        ? replyClock + UnityEngine.Random.Range(EarliestComplaintSeconds, LatestComplaintSeconds)
                        : double.PositiveInfinity
                };
                contact.Unread++;
                SetPostReplies(index);
                if (index == 0)
                    message.SetLink(DoskaDownloadUrl, downloadDoska);
                if (entry.Picture != null)
                    message.SetAttachment(entry.Picture, pictures.IsSaved(entry.Picture), () => openPicture(entry.Picture));
            }

            for (int i = 0; i < Week.Unlocks.Length; i++)
            {
                IngredientUnlock unlock = Week.Unlocks[i];
                if (ingredientPosts[i] != null || unlock.Day > shift.Day)
                    continue;

                Colleague contact = colleagues[unlock.Colleague];
                PuddleMessage message = AddMessage(contact, contact.Name, shift.Minute, unlock.Message);
                message.SetIngredientPreview(unlock.Item, itemArt);
                ingredientPosts[i] = message;
                SetIngredientReply(i);
                contact.Unread++;
                newMessages = true;
            }

            if (newMessages || newCall)
            {
                RefreshContactList();
                RefreshFeed();
            }
            if (newMessages)
                audio.Play(GameSound.Message);
            return newCall;
        }

        internal void ShowBossWarning(Shift currentShift, Action answered)
        {
            shift = currentShift;
            var boss = colleagues[BossName];
            var warning = BossWarnings[Math.Min(shift.Overdue, BossWarnings.Length) - 1];
            PuddleMessage message = AddMessage(boss, boss.Name, shift.Minute, warning.Message);
            bossReply = message;
            boss.Unread++;
            boss.ScrollToLatest = true;
            SelectConversation(boss);
            message.SetReplies(new[] { warning.Reply }, _ =>
            {
                if (bossReply != message)
                    return;

                bossReply = null;
                message.SetReplies(Array.Empty<string>(), null);
                AddOwnMessage(boss, warning.Reply);
                boss.ScrollToLatest = true;
                RefreshContactList();
                RefreshHeader();
                RefreshFeed();
                answered();
            });
            RefreshFeed();
        }

        internal void MarkSeen()
        {
            if (!overlay.activeSelf && selected.Unread > 0)
            {
                selected.Unread = 0;
                foreach (PuddleMessage message in selected.Messages)
                    message.SetRead(true);
                RenderContactRow(selected);
            }

            RefreshFeed();
        }

        internal void RefreshOrders(Shift currentShift)
        {
            shift = currentShift;
            RefreshHeader();
            RefreshProfile();
        }

        internal void UpdateBusy(double now)
        {
            if (selected != null)
            {
                int status = WaitingForBossReply ? BossReplyRequired : BusyTimeLeft(selected, now);
                SetStatus(dialogStatus, status, Palette.Gold, Palette.Empty, ref displayedDialogStatus);
            }

            if (profile != null)
                SetStatus(profileStatus, BusyTimeLeft(profile, now), Palette.Warning, Palette.Muted, ref displayedProfileStatus);
        }

        private static int BusyTimeLeft(Colleague contact, double now) =>
            (int) Math.Ceiling(Math.Max(0, contact.BusyUntil - now));

        private static void SetStatus(TextMeshProUGUI label, int seconds, Color busy, Color available, ref int displayed)
        {
            if (seconds == displayed)
                return;

            displayed = seconds;
            label.text = seconds switch
            {
                BossReplyRequired => "Нужен ответ",
                0 => "На связи",
                _ => $"Занят · {seconds / 60}:{seconds % 60:00}"
            };
            label.color = seconds == 0 ? available : busy;
        }

        internal void SavePicture(DesktopPicture picture)
        {
            if (!pictures.Save(picture))
                return;

            for (int i = 0; i < arrived; i++)
            {
                if (Agenda[i].Picture == picture)
                    posts[i].View.SetSaved(true);
            }

            pictureSaved(picture);
        }

        internal void TickReplyClock(float seconds) => replyClock += seconds;

        internal bool TakeUnansweredComplaint()
        {
            bool reported = false;
            for (int i = 0; i < arrived; i++)
            {
                Post post = posts[i];
                if (post.Answered || post.Reported || replyClock < post.ReplyDue)
                    continue;

                post.Reported = true;
                reported = true;
            }

            return reported;
        }

        private void SetPostReplies(int index)
        {
            Post post = posts[index];
            PuddleEntry entry = Agenda[index];
            string[] replies = post.Answered ? Array.Empty<string>() : post.Ringing ? CallButtons : entry.Replies;
            post.View.SetReplies(replies, option => Choose(index, option), minutes: entry.Social ? Shift.ReplyMinutes : 0);
        }

        private void Choose(int index, int option)
        {
            Post post = posts[index];
            if (post == null || post.Answered || post.Contact != selected || WaitingForBossReply)
                return;

            var entry = Agenda[index];
            if (entry.Social && shift.Phase != ShiftPhase.Playing)
                return;

            if (post.Ringing)
            {
                post.Ringing = false;
                if (option == 0)
                {
                    selected.ScrollToLatest |= AtLatestMessage(selected.Feed);
                    post.View.SetText(entry.Message);
                    SetPostReplies(index);
                    if (selected.Messages[selected.Messages.Count - 1] == post.View)
                        selected.Row.SetPreview(entry.Message, Shift.Clock(post.Minute));
                    RefreshContactList();
                    RefreshFeed();
                    changed();
                    return;
                }

                post.Declined = true;
                Reply(post, "Звонок отклонён.");
                return;
            }

            if (option >= 0 && option < entry.Replies.Length)
                Reply(post, entry.Replies[option], entry.Social, option == entry.AggressiveReply);
        }

        private void Reply(Post post, string text, bool social = false, bool aggressive = false)
        {
            post.Answered = true;
            post.View.SetReplies(Array.Empty<string>(), null);
            AddOwnMessage(post.Contact, text);
            if (social)
                AddReaction(post.Contact, aggressive);

            post.Contact.ScrollToLatest = true;
            RefreshContactList();
            RefreshFeed();
            if (social)
                socialReply(aggressive);
            else
                changed();
        }

        private void AddReaction(Colleague contact, bool aggressive)
        {
            string[] choices = aggressive ? AggressiveReactions : FriendlyReactions;
            string name = choices[UnityEngine.Random.Range(0, choices.Length)];
            var image = Resources.Load<Texture2D>($"Reactions/{name}");
            if (image != null)
                AddMessage(contact, contact.Name, shift.Minute, "", preview: "Реакция").SetReaction(image);
        }

        private PuddleMessage AddMessage(Colleague contact, string author, int minute, string text,
            string subject = null, bool outgoing = false, string preview = null)
        {
            contact.ScrollToLatest |= AtLatestMessage(contact.Feed);
            string clock = Shift.Clock(minute);
            string context = subject == null ? clock : $"{clock} · {subject}";
            var message = new PuddleMessage(ui, contact.Feed, author, context, text, contact.Portrait,
                author == contact.Name ? () => OpenProfile(contact) : null, outgoing);
            contact.Messages.Add(message);
            contact.Row.SetPreview(preview ?? (outgoing ? $"Ты · {text}" : text), clock);
            contact.Row.Bounds.SetAsFirstSibling();
            return message;
        }

        private void AddOwnMessage(Colleague contact, string text) =>
            AddMessage(contact, "Ты", shift.Minute, text, outgoing: true);

        private void OpenConversation(Colleague contact)
        {
            SelectConversation(contact);
            changed();
        }

        private void ClickContactPortrait(Colleague contact)
        {
            if (contact == guidedContact)
                OpenConversation(contact);
            else
                OpenProfile(contact);
        }

        private void SelectConversation(Colleague contact)
        {
            if (WaitingForBossReply && contact.Name != BossName)
                return;

            CloseProfile();
            if (selected != contact)
            {
                selected?.Feed.gameObject.SetActive(false);
                selected = contact;
                selected.Feed.gameObject.SetActive(true);
                dialogPortrait.Set(contact.Name, contact.Portrait);
                dialogName.text = contact.Name;
            }

            RefreshContactList();
            RefreshHeader();
            RefreshFeed();
        }

        private void RefreshContactList()
        {
            foreach (Colleague contact in colleagues.Values)
                RenderContactRow(contact);
        }

        private void RenderContactRow(Colleague contact)
        {
            bool needsAttention = HasCall(contact) || contact.Messages.Exists(message => message.ReadNeedsReply);
            contact.Row.Render(contact == selected, contact.Unread, needsAttention);
        }

        private void RefreshHeader()
        {
            UpdateBusy(Time.realtimeSinceStartupAsDouble);
            dialogHelp.gameObject.SetActive(selected.Name != BossName);
            dialogHelp.interactable = HasHelpTask(selected);
        }

        private void SetIngredientReply(int index)
        {
            PuddleMessage post = ingredientPosts[index];
            if (shift.IsIngredientUnlocked(index))
                post.SetReplies(Array.Empty<string>(), null);
            else
                post.SetReplies(new[] { Week.Unlocks[index].Reply }, _ => ReplyToIngredient(index), fullWidth: true);
        }

        private void ReplyToIngredient(int index)
        {
            IngredientUnlock proposal = Week.Unlocks[index];
            Colleague contact = colleagues[proposal.Colleague];
            if (selected != contact || WaitingForBossReply || !shift.UnlockIngredient(index))
                return;

            SetIngredientReply(index);
            AddOwnMessage(contact, proposal.Reply);
            contact.ScrollToLatest = true;
            RefreshContactList();
            RefreshFeed();
            changed();
            ingredientAccepted(index);
        }

        private static float FeedBottom(ScrollRect feed) => Mathf.Max(0, feed.content.rect.height - feed.viewport.rect.height);

        private static bool AtLatestMessage(ScrollRect feed) => FeedBottom(feed) - feed.content.anchoredPosition.y <= 20;

        private void UpdateNewestButton() => newestButton.SetActive(!AtLatestMessage(selected.Feed));

        private void JumpToLatest()
        {
            selected.ScrollToLatest = true;
            RefreshFeed();
            changed();
        }

        private void RefreshFeed()
        {
            ScrollRect feed = selected.Feed;
            if (!feed.isActiveAndEnabled)
                return;

            foreach (PuddleMessage message in selected.Messages)
                message.LayoutIfPending();
            LayoutRebuilder.ForceRebuildLayoutImmediate(feed.content);
            if (selected.ScrollToLatest)
            {
                feed.StopMovement();
                feed.content.anchoredPosition = new Vector2(0, FeedBottom(feed));
                selected.ScrollToLatest = false;
            }

            emptyDialog.SetActive(selected.Messages.Count == 0);
            UpdateNewestButton();
        }

        private void OpenProfile(Colleague contact)
        {
            if (WaitingForBossReply)
                return;

            ShowProfile(contact);
            SetTaskPicker(false);
            changed();
        }

        private void ShowProfile(Colleague contact)
        {
            profile = contact;
            profilePortrait.Set(contact.Name, contact.Portrait);
            profileName.text = contact.Name;
            profileRole.text = contact.Role;
            profileAbout.text = contact.About;
            overlay.SetActive(true);
        }

        private void CloseProfile()
        {
            overlay.SetActive(false);
            profile = null;
        }

        private void SetTaskPicker(bool show)
        {
            profileCard.SetActive(!show);
            taskCard.SetActive(show);
            RefreshProfile();
            if (show)
                picker.content.anchoredPosition = Vector2.zero;
        }

        private bool CanHelpWithTask(Colleague contact, int index) =>
            contact != null && tasks[index].Owner == contact && shift != null && shift.CanDeliver(index);

        private bool HasHelpTask(Colleague contact)
        {
            for (int i = 0; i < tasks.Length; i++)
            {
                if (CanHelpWithTask(contact, i))
                    return true;
            }

            return false;
        }

        private void RefreshProfile()
        {
            if (profile == null)
                return;

            UpdateBusy(Time.realtimeSinceStartupAsDouble);
            bool hasTasks = false;
            for (int i = 0; i < tasks.Length; i++)
            {
                bool valid = CanHelpWithTask(profile, i);
                hasTasks |= valid;
                tasks[i].Row.gameObject.SetActive(valid);
            }

            helpButton.gameObject.SetActive(shift?.Phase == ShiftPhase.Playing);
            helpButton.interactable = hasTasks;
        }

        private void RequestHelp(Colleague contact)
        {
            if (!HasHelpTask(contact))
                return;

            if (contact.BusyUntil > Time.realtimeSinceStartupAsDouble)
            {
                AddOwnMessage(contact, "Помоги с задачей.");
                AddMessage(contact, contact.Name, shift.Minute, "Пока не могу помочь. Напиши чуть позже.");
                ReturnToConversation(contact);
            }
            else if (!shift.CanRequestHint)
            {
                ShowNoMood(contact);
            }
            else
            {
                ShowProfile(contact);
                SetTaskPicker(true);
                changed();
            }
        }

        private void GiveHint(int order)
        {
            if (!taskCard.activeSelf || !CanHelpWithTask(profile, order))
                return;

            HelpTask task = tasks[order];
            Colleague contact = task.Owner;
            double now = Time.realtimeSinceStartupAsDouble;
            if (contact.BusyUntil > now)
                return;

            OrderBrief brief = OrderBrief.For(Shift.OrderAt(order));
            Item item = Shift.HintIngredientFor(Shift.OrderAt(order).Product, task.UseSecondIngredient);
            if (item == Item.Empty)
                return;

            if (!shift.TrySpendMoodOnHint())
            {
                ShowNoMood(contact);
                return;
            }

            task.UseSecondIngredient = !task.UseSecondIngredient;
            contact.BusyUntil = now + BusySeconds;
            AddOwnMessage(contact, $"Помоги с задачей «{brief.Title}».");
            AddMessage(contact, contact.Name, shift.Minute, $"Попробуй «{Shift.Name(item)}».");
            ReturnToConversation(contact);
            hintGiven(order);
        }

        private void ShowNoMood(Colleague contact)
        {
            AddMessage(contact, "Puddle", shift.Minute, "Для подсказки нужно настроение. Попробуй погладить кота.");
            ReturnToConversation(contact);
        }

        private void ReturnToConversation(Colleague contact)
        {
            contact.ScrollToLatest = true;
            SelectConversation(contact);
            audio.Play(GameSound.Message);
            changed();
        }
    }
}
