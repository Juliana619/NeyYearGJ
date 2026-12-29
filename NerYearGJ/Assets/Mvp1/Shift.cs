using System;
using System.Collections.Generic;

namespace NewYearHustle
{
    internal enum Generator
    {
        People,
        Materials,
        Phenomena
    }

    internal enum OrderStatus
    {
        Locked,
        Open,
        Delivered,
        Overdue
    }

    internal enum ShiftPhase
    {
        Ready,
        Playing,
        Won,
        Lost
    }

    internal enum BoardMove
    {
        None,
        Moved,
        Merged,
        Rejected,
        Exhausted
    }

    internal enum RoomAction
    {
        Snack,
        Pet,
        Sleep,
        Computer
    }

    internal readonly struct RoomActionInfo
    {
        internal RoomActionInfo(string name, string verb, int minutes, int energy, int mood)
        {
            Name = name;
            Verb = verb;
            Minutes = minutes;
            Energy = energy;
            Mood = mood;
        }

        internal string Name { get; }
        internal string Verb { get; }
        internal int Minutes { get; }
        internal int Energy { get; }
        internal int Mood { get; }

        internal static RoomActionInfo For(RoomAction action) => action switch
        {
            RoomAction.Snack => new RoomActionInfo("Холодильник", "Перекусить", 15, 10, 0),
            RoomAction.Pet => new RoomActionInfo("Кот", "Погладить", 10, 0, 10),
            RoomAction.Sleep => new RoomActionInfo("Кровать", "Поспать", 120, Shift.MaxEnergy, 0),
            RoomAction.Computer => new RoomActionInfo("Компьютер", "Вернуться к работе", 0, 0, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
    }

    internal sealed class Shift
    {
        internal const int Columns = 7;
        internal const int Rows = 5;
        internal const int SlotCount = Columns * Rows;
        internal const int MaxEnergy = 24;
        internal const int MaxMood = 24;
        internal const int MaxOverdue = 3;
        internal const int StartMinute = 9 * 60;
        internal const int DrawMinutes = 5;
        internal const int MergeMinutes = 15;
        internal const int MergeCost = 1;
        internal const int HintMoodCost = 1;
        internal const int ReplyMinutes = 5;
        private const int BossLineMoodCost = 1;
        private const int AggressiveReplyLimit = 5;
        internal const int DeliveryMood = 2;
        internal const int GeneratorCount = 3;
        internal const string AfterWorkMergeHint = "Ой, на сегодня хватит!";
        internal const string IngredientOfferHint = "Кажется, там коллеги написали что-то важное, надо проверить.";

        private const int DeadlineGraceMinutes = 120;
        private const int DeadlineSpacingMinutes = 15;
        private const int MinimumOpenMinutes = 90;
        private const int MistakeMoodCost = 1;
        private const int DrawMissLimit = 3;

        // Цели темпа смен с 25 по 31 декабря.
        private static readonly int[] GoalMinutesByDay = { 175, 520, 690, 780, 595, 620, 665 };
        private static readonly int[] BaseDeadlines = BuildDeadlines();

        private readonly Item[] board = new Item[SlotCount];
        private readonly HashSet<Item> discovered = new();
        private readonly List<Item>[] supplies = new List<Item>[GeneratorCount];
        private readonly List<Item>[] supplyBags = new List<Item>[GeneratorCount];
        private readonly int[] missedDraws = new int[GeneratorCount];
        private readonly Random random;
        private readonly OrderStatus[] statuses = new OrderStatus[OrderCount];
        private readonly int[] deadlines = new int[OrderCount];
        private readonly Item[] deliveredItems = new Item[OrderCount];
        private readonly bool[] unlockedIngredients = new bool[Week.Unlocks.Length];
        private readonly HashSet<Item> undrawnIngredients = new();
        private DayStart dayStart;
        private bool conductWarningIssued;

        private sealed class DayStart
        {
            private readonly Item[] board;
            private readonly Item[] discovered;
            private readonly Item[][] supplies;
            private readonly Item[][] bags;
            private readonly OrderStatus[] statuses;
            private readonly int[] deadlines;
            private readonly Item[] deliveredItems;
            private readonly bool[] unlocked;
            private readonly HashSet<Item> undrawnIngredients;
            private readonly int occupied;
            private readonly int delivered;
            private readonly int onTimeDelivered;
            private readonly int resourceSpendingActions;
            private readonly int friendlyReplies;
            private readonly int aggressiveReplies;
            private readonly double playSeconds;
            private readonly bool conductWarned;

            internal DayStart(Shift shift)
            {
                board = (Item[])shift.board.Clone();
                discovered = new Item[shift.discovered.Count];
                shift.discovered.CopyTo(discovered);
                supplies = Array.ConvertAll(shift.supplies, supply => supply.ToArray());
                bags = Array.ConvertAll(shift.supplyBags, bag => bag.ToArray());
                statuses = (OrderStatus[])shift.statuses.Clone();
                deadlines = (int[])shift.deadlines.Clone();
                deliveredItems = (Item[])shift.deliveredItems.Clone();
                unlocked = (bool[])shift.unlockedIngredients.Clone();
                undrawnIngredients = new HashSet<Item>(shift.undrawnIngredients);
                occupied = shift.Occupied;
                delivered = shift.Delivered;
                onTimeDelivered = shift.OnTimeDelivered;
                resourceSpendingActions = shift.ResourceSpendingActions;
                friendlyReplies = shift.FriendlyReplies;
                aggressiveReplies = shift.AggressiveReplies;
                playSeconds = shift.PlaySeconds;
                conductWarned = shift.conductWarningIssued;
            }

            internal void Restore(Shift shift)
            {
                shift.StartDay(shift.Day);
                shift.Phase = ShiftPhase.Playing;
                shift.Occupied = occupied;
                shift.Delivered = delivered;
                shift.OnTimeDelivered = onTimeDelivered;
                shift.ResourceSpendingActions = resourceSpendingActions;
                shift.FriendlyReplies = friendlyReplies;
                shift.AggressiveReplies = aggressiveReplies;
                shift.PlaySeconds = playSeconds;
                shift.conductWarningIssued = conductWarned;
                board.CopyTo(shift.board, 0);
                statuses.CopyTo(shift.statuses, 0);
                deadlines.CopyTo(shift.deadlines, 0);
                deliveredItems.CopyTo(shift.deliveredItems, 0);
                unlocked.CopyTo(shift.unlockedIngredients, 0);
                shift.undrawnIngredients.Clear();
                shift.undrawnIngredients.UnionWith(undrawnIngredients);
                shift.discovered.Clear();
                shift.discovered.UnionWith(discovered);
                for (int i = 0; i < GeneratorCount; i++)
                {
                    shift.supplies[i].Clear();
                    shift.supplies[i].AddRange(supplies[i]);
                    shift.supplyBags[i].Clear();
                    shift.supplyBags[i].AddRange(bags[i]);
                }
            }
        }

        internal Shift(Random random = null)
        {
            this.random = random ?? new Random();
            for (int i = 0; i < supplies.Length; i++)
            {
                supplies[i] = new List<Item>(Week.StartingSupplies[i]);
                discovered.UnionWith(supplies[i]);
                supplyBags[i] = new List<Item>();
            }

            StartDay(Week.FirstDay);
        }

        internal ShiftPhase Phase { get; private set; }
        internal int Day { get; private set; }
        internal int Minute { get; private set; }
        internal int TargetMinute => StartMinute + GoalMinutesByDay[Day - Week.FirstDay];
        internal bool OnPace => Minute <= TargetMinute;
        internal int OnPaceDays { get; private set; }
        internal int Energy { get; private set; }
        internal int Mood { get; private set; }
        internal bool CanRequestHint => Phase == ShiftPhase.Playing && Mood >= HintMoodCost;
        internal int Occupied { get; private set; }
        internal int Delivered { get; private set; }
        internal int OnTimeDelivered { get; private set; }
        internal int ResourceSpendingActions { get; private set; }
        internal int FriendlyReplies { get; private set; }
        internal int AggressiveReplies { get; private set; }
        internal int ColleagueReplies => FriendlyReplies + AggressiveReplies;
        internal double PlaySeconds { get; private set; }
        internal int DeliveredToday { get; private set; }
        internal int OrdersToday { get; private set; }
        internal int Overdue { get; private set; }
        internal bool TodaysOrdersDone => DeliveredToday == OrdersToday;
        internal bool CanAdvanceDay => Phase == ShiftPhase.Playing && Day < Week.LastDay && TodaysOrdersDone;

        internal bool HasPendingIngredientOffers
        {
            get
            {
                for (int i = 0; i < Week.Unlocks.Length; i++)
                {
                    if (Week.Unlocks[i].Day <= Day && !unlockedIngredients[i])
                        return true;
                }

                return false;
            }
        }

        internal bool AwaitingIngredientCollection => HasPendingIngredientOffers || undrawnIngredients.Count > 0;

        internal static int OrderCount => Week.Orders.Length;
        internal static Order OrderAt(int index) => Week.Orders[index];
        internal OrderStatus StatusAt(int index) => statuses[index];
        internal int DeadlineAt(int index) => deadlines[index];
        internal Item DeliveredItemAt(int index) => deliveredItems[index];
        internal Item ItemAt(int index) => board[index];
        internal bool HasDiscovered(Item item) => discovered.Contains(item);

        internal void TickPlayTime(float seconds)
        {
            if (Phase == ShiftPhase.Playing)
                PlaySeconds += seconds;
        }

        internal string ReplyToColleague(bool aggressive)
        {
            if (Phase != ShiftPhase.Playing)
                return "Смена завершена.";

            if (aggressive)
                AggressiveReplies++;
            else
                FriendlyReplies++;
            Advance(ReplyMinutes);
            return $"Ответ занял {ReplyMinutes} мин.";
        }

        internal bool TryIssueConductWarning()
        {
            if (conductWarningIssued || AggressiveReplies < AggressiveReplyLimit)
                return false;

            conductWarningIssued = true;
            return true;
        }

        internal int SpendMoodOnBossLine()
        {
            int spent = Math.Min(BossLineMoodCost, Mood);
            Mood -= spent;
            return spent;
        }

        internal bool CanDeliver(int index) =>
            Phase == ShiftPhase.Playing && statuses[index] is OrderStatus.Open or OrderStatus.Overdue;

        internal void Begin()
        {
            if (Phase != ShiftPhase.Ready)
                return;

            Phase = ShiftPhase.Playing;
            OpenDueOrders();
            dayStart = new DayStart(this);
        }

        internal void PrepareRoomIntro()
        {
            Energy = MaxEnergy - 5;
            Mood = MaxMood - 6;
        }

        internal void SkipRoomIntro()
        {
            Energy = MaxEnergy;
            Mood = MaxMood;
        }

        internal bool RestartDay()
        {
            if (Phase != ShiftPhase.Lost || dayStart == null)
                return false;

            dayStart.Restore(this);
            return true;
        }

        internal string AdvanceDay()
        {
            if (!CanAdvanceDay)
                return "Сначала сдай заказы на сегодня.";

            string result = OnPace ? "Смена завершена в целевое время." : "Смена завершена после цели по времени.";
            RecordPace();
            StartDay(Day + 1);
            OpenDueOrders();
            dayStart = new DayStart(this);
            return $"{result} Началась смена {Day} декабря.";
        }

        private void StartDay(int day)
        {
            Day = day;
            Minute = StartMinute;
            Energy = MaxEnergy;
            Mood = MaxMood;
            Overdue = 0;
            DeliveredToday = 0;
            OrdersToday = 0;
            Array.Clear(missedDraws, 0, missedDraws.Length);
            foreach (Order order in Week.Orders)
            {
                if (order.Day == day)
                    OrdersToday++;
            }
        }

        private void RecordPace()
        {
            if (OnPace)
                OnPaceDays++;
        }

        internal bool IsScheduled(int index) => OrderAt(index).Day == Day;

        internal bool IsCurrentOrder(int index) =>
            IsScheduled(index) && statuses[index] is OrderStatus.Open or OrderStatus.Overdue;

        private void OpenDueOrders()
        {
            int limit = (Day - Week.FirstDay) switch
            {
                0 or 1 => 3,
                2 => 4,
                _ => 5
            };
            int active = 0;
            for (int i = 0; i < OrderCount; i++)
            {
                if (IsCurrentOrder(i))
                    active++;
            }

            int waiting = -1;
            int earliestDelay = int.MaxValue;
            int elapsed = Minute - StartMinute;
            for (int i = 0; i < OrderCount && active < limit; i++)
            {
                if (statuses[i] != OrderStatus.Locked || !IsScheduled(i))
                    continue;

                Order order = OrderAt(i);
                bool ready = Array.TrueForAll(order.Prerequisites,
                    number => statuses[Week.IndexOfOrder(number)] == OrderStatus.Delivered);
                if (!ready)
                    continue;

                int delay = Week.ArrivalDelay(order.Number);
                if (elapsed < delay)
                {
                    if (delay < earliestDelay)
                    {
                        waiting = i;
                        earliestDelay = delay;
                    }
                    continue;
                }

                OpenOrder(i);
                active++;
            }

            // Keep the first day's timed arrival. Later shifts can offer the next order when the queue is empty.
            if (active == 0 && waiting >= 0 && Day > Week.FirstDay)
                OpenOrder(waiting);
        }

        private void OpenOrder(int index)
        {
            statuses[index] = OrderStatus.Open;
            deadlines[index] = Math.Max(BaseDeadlines[index], Minute + MinimumOpenMinutes);
        }

        private static int[] BuildDeadlines()
        {
            var slots = new int[Week.DayCount];
            var result = new int[OrderCount];
            for (int i = 0; i < result.Length; i++)
            {
                Order order = OrderAt(i);
                int day = order.Day - Week.FirstDay;
                result[i] = StartMinute + GoalMinutesByDay[day] + DeadlineGraceMinutes
                    + slots[day]++ * DeadlineSpacingMinutes;
            }

            return result;
        }

        internal static IEnumerable<Item> PossibleItems(Generator generator)
        {
            foreach (Item item in Week.StartingSupplies[(int)generator])
                yield return item;

            foreach (IngredientUnlock unlock in Week.Unlocks)
            {
                if (unlock.Generator == generator)
                    yield return unlock.Item;
            }
        }

        internal bool HasIngredient(Generator generator, Item item) => supplies[(int)generator].Contains(item);
        internal int OpenIngredientCount(Generator generator) => supplies[(int)generator].Count;

        internal bool IsIngredientUnlocked(int index) => unlockedIngredients[index];

        internal bool UnlockIngredient(int index)
        {
            IngredientUnlock unlock = Week.Unlocks[index];
            if (Phase != ShiftPhase.Playing || Day < unlock.Day || unlockedIngredients[index])
                return false;

            int generator = (int)unlock.Generator;
            supplies[generator].Add(unlock.Item);
            discovered.Add(unlock.Item);
            if (supplyBags[generator].Count > 0)
                supplyBags[generator].Add(unlock.Item);
            unlockedIngredients[index] = true;
            undrawnIngredients.Add(unlock.Item);
            return true;
        }

        internal static Item HintIngredientFor(Item product, bool useSecondIngredient)
        {
            var recipe = FindRecipe(product);
            return useSecondIngredient ? recipe.Second : recipe.First;
        }

        internal static (Item First, Item Second, Item Product) FindRecipe(Item product) =>
            Array.Find(Week.Recipes, recipe => recipe.Product == product);

        internal string Draw(Generator generator)
        {
            if (Phase != ShiftPhase.Playing)
                return "Смена завершена.";

            if (HasPendingIngredientOffers)
                return IngredientOfferHint;

            if (Energy == 0)
                return "Энергия закончилась. Отдохни в комнате.";

            int slot = Array.IndexOf(board, Item.Empty);
            if (slot < 0)
                return "Доска заполнена. Освободи клетку на доске.";

            Item item = DrawIngredient((int)generator);
            undrawnIngredients.Remove(item);
            board[slot] = item;
            Energy--;
            ResourceSpendingActions++;
            Occupied++;
            Advance(DrawMinutes);
            return $"На доске появился предмет «{Name(item)}».";
        }

        private Item DrawIngredient(int generator)
        {
            List<Item> bag = supplyBags[generator];
            if (bag.Count == 0)
                bag.AddRange(supplies[generator]);

            HashSet<Item> missing = MissingOrderIngredients();
            List<Item> candidates = bag;
            if (missedDraws[generator] >= DrawMissLimit)
            {
                List<Item> needed = bag.FindAll(missing.Contains);
                // A needed ingredient may already have been drawn in this round of the bag.
                if (needed.Count == 0)
                    needed = supplies[generator].FindAll(missing.Contains);
                if (needed.Count > 0)
                    candidates = needed;
            }

            Item item = candidates[random.Next(candidates.Count)];
            bag.Remove(item);
            missedDraws[generator] = !missing.Contains(item) && supplies[generator].Exists(missing.Contains)
                ? missedDraws[generator] + 1
                : 0;
            return item;
        }

        private HashSet<Item> MissingOrderIngredients()
        {
            var inventory = new Dictionary<Item, int>();
            foreach (Item item in board)
            {
                if (item == Item.Empty)
                    continue;
                inventory.TryGetValue(item, out int count);
                inventory[item] = count + 1;
            }

            var missing = new HashSet<Item>();
            for (int i = 0; i < OrderCount; i++)
            {
                if (IsCurrentOrder(i))
                    CollectMissingIngredients(OrderAt(i).Product, inventory, missing);
            }
            return missing;
        }

        private static void CollectMissingIngredients(Item item, Dictionary<Item, int> inventory, HashSet<Item> missing)
        {
            if (inventory.TryGetValue(item, out int count) && count > 0)
            {
                inventory[item] = count - 1;
                return;
            }

            var recipe = FindRecipe(item);
            if (recipe.Product == Item.Empty)
            {
                missing.Add(item);
                return;
            }

            CollectMissingIngredients(recipe.First, inventory, missing);
            CollectMissingIngredients(recipe.Second, inventory, missing);
        }

        internal bool TrySpendMoodOnHint()
        {
            if (!CanRequestHint)
                return false;

            Mood -= HintMoodCost;
            ResourceSpendingActions++;
            return true;
        }

        private static Item MergeResult(Item first, Item second)
        {
            foreach (var recipe in Week.Recipes)
            {
                if ((first == recipe.First && second == recipe.Second) || (first == recipe.Second && second == recipe.First))
                    return recipe.Product;
            }

            return Item.Empty;
        }

        internal string MoveOrMerge(int from, int to, out BoardMove move)
        {
            move = BoardMove.None;
            if (Phase != ShiftPhase.Playing || from == to || board[from] == Item.Empty)
                return "Выбери предмет на доске.";

            Item first = board[from];
            Item second = board[to];
            if (second == Item.Empty)
            {
                board[from] = Item.Empty;
                board[to] = first;
                move = BoardMove.Moved;
                return "Предмет перемещён.";
            }

            if (TodaysOrdersDone)
                return AfterWorkMergeHint;

            move = BoardMove.Rejected;
            Item product = MergeResult(first, second);
            if (product == Item.Empty)
                return ApplyMistakeMoodCost("Для этой пары нет рецепта.");

            if (Mood >= MergeCost)
                Mood -= MergeCost;
            else if (Energy >= MergeCost)
                Energy -= MergeCost;
            else
            {
                move = BoardMove.Exhausted;
                return "Настроение и энергия закончились. Отдохни в комнате.";
            }

            ResourceSpendingActions++;
            move = BoardMove.Merged;
            board[from] = Item.Empty;
            board[to] = product;
            discovered.Add(product);
            Occupied--;
            Advance(MergeMinutes);
            return $"Готово — {Name(product)}. Мерж занял {MergeMinutes} мин.";
        }

        internal string Submit(int slot, int orderIndex)
        {
            if (statuses[orderIndex] == OrderStatus.Locked)
                return "Этот заказ пока закрыт.";

            if (!CanDeliver(orderIndex))
                return "Этот заказ уже закрыт.";

            Order order = OrderAt(orderIndex);
            Item item = board[slot];
            if (item != order.Product)
            {
                string message = order.Tutorial ? $"Для этого заказа нужен предмет «{Name(order.Product)}»."
                    : "Этот предмет не подходит для задачи.";
                return item == Item.Empty ? message : ApplyMistakeMoodCost(message);
            }

            bool late = statuses[orderIndex] == OrderStatus.Overdue;
            deliveredItems[orderIndex] = item;
            board[slot] = Item.Empty;
            Occupied--;
            statuses[orderIndex] = OrderStatus.Delivered;
            Delivered++;
            DeliveredToday++;
            if (!late)
                OnTimeDelivered++;
            Mood = Math.Min(MaxMood, Mood + DeliveryMood);

            if (Delivered < OrderCount)
                OpenDueOrders();

            return late ? $"Заказ «{Name(order.Product)}» сдан с опозданием." : $"Заказ «{Name(order.Product)}» сдан.";
        }

        internal bool TryCompleteWeek()
        {
            if (Phase != ShiftPhase.Playing || Delivered != OrderCount)
                return false;

            RecordPace();
            Phase = ShiftPhase.Won;
            return true;
        }

        private string ApplyMistakeMoodCost(string message)
        {
            int cost = Math.Min(Mood, MistakeMoodCost);
            if (cost == 0)
                return message;

            Mood -= cost;
            ResourceSpendingActions++;
            return $"{message} Настроение -{cost}.";
        }

        internal string Discard(int slot)
        {
            if (Phase != ShiftPhase.Playing || board[slot] == Item.Empty)
                return "Выбери предмет для корзины.";

            board[slot] = Item.Empty;
            Occupied--;
            return "Предмет отправлен в корзину.";
        }

        internal (int Energy, int Mood) RoomRecovery(RoomActionInfo activity)
        {
            return (Math.Min(activity.Energy, MaxEnergy - Energy), Math.Min(activity.Mood, MaxMood - Mood));
        }

        internal string DoRoomAction(RoomAction action)
        {
            if (Phase != ShiftPhase.Playing)
                return "Смена завершена.";

            RoomActionInfo activity = RoomActionInfo.For(action);
            if (activity.Minutes == 0)
                return string.Empty;

            var (energy, mood) = RoomRecovery(activity);
            if (energy == 0 && mood == 0)
                return RoomRefusal(action);

            Energy += energy;
            Mood += mood;
            Advance(activity.Minutes);

            string outcome = action switch
            {
                RoomAction.Snack => "Перекус",
                RoomAction.Pet => "Погладили кота",
                _ => "Сон"
            };
            return $"{outcome} · {activity.Minutes} мин";
        }

        internal static string RoomRefusal(RoomAction action) => action switch
        {
            RoomAction.Snack => "Не хочу сейчас есть, мне надо работать.",
            RoomAction.Pet => "Прости котик, мне надо работать.",
            RoomAction.Sleep => "Не хочу сейчас спать, мне надо работать.",
            _ => string.Empty
        };

        private void Advance(int minutes)
        {
            Minute += minutes;
            for (int i = 0; i < OrderCount; i++)
            {
                if (statuses[i] == OrderStatus.Open && Minute > deadlines[i])
                {
                    statuses[i] = OrderStatus.Overdue;
                    Overdue++;
                }
            }

            if (Overdue >= MaxOverdue)
                Phase = ShiftPhase.Lost;
            else
                OpenDueOrders();
        }

        internal static string Clock(int minute) => $"{minute / 60:00}:{minute % 60:00}";
        internal static string Name(Item item) => Week.Name(item);
    }
}
