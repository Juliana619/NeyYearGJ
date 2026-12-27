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
        Rejected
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
            RoomAction.Snack => new RoomActionInfo("Холодильник", "Перекусить", 15, 2, 0),
            RoomAction.Pet => new RoomActionInfo("Кот", "Погладить", 10, 0, 2),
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
        internal const int MaxEnergy = 6;
        internal const int MaxMood = 6;
        internal const int MaxOverdue = 3;
        internal const int StartMinute = 9 * 60;
        internal const int DrawMinutes = 5;
        internal const int MergeMinutes = 15;
        internal const int MergeCost = 1;
        internal const int HintMoodCost = 1;
        internal const int RecipeHintMinutes = 25;
        internal const int BreakMinutes = 25;
        internal const int BreakEnergy = 4;
        internal const int BreakMood = 3;
        internal const int GeneratorCount = 3;

        private const int DeadlineGraceMinutes = 120;
        private const int DeadlineSpacingMinutes = 15;
        private const int MinimumOpenMinutes = 90;

        // Цели темпа смен с 25 по 31 декабря.
        private static readonly int[] GoalMinutesByDay = { 175, 520, 690, 780, 595, 620, 665 };
        private static readonly int[] BaseDeadlines = BuildDeadlines();

        private readonly Item[] board = new Item[SlotCount];
        private readonly List<Item>[] supplies = new List<Item>[GeneratorCount];
        private readonly List<Item>[] supplyBags = new List<Item>[GeneratorCount];
        private readonly Random random;
        private readonly OrderStatus[] statuses = new OrderStatus[OrderCount];
        private readonly int[] deadlines = new int[OrderCount];
        private readonly Item[] deliveredItems = new Item[OrderCount];
        private readonly bool[] revealedRecipes = new bool[OrderCount];
        private readonly bool[] unlockedIngredients = new bool[Week.Unlocks.Length];

        internal Shift(Random random = null)
        {
            this.random = random ?? new Random();
            for (int i = 0; i < supplies.Length; i++)
            {
                supplies[i] = new List<Item>(Week.StartingSupplies[i]);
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
        internal int DeliveredToday { get; private set; }
        internal int OrdersToday { get; private set; }
        internal int Overdue { get; private set; }
        internal bool CanAdvanceDay => Phase == ShiftPhase.Playing && Day < Week.LastDay && DeliveredToday == OrdersToday;

        internal static int OrderCount => Week.Orders.Length;
        internal static Order OrderAt(int index) => Week.Orders[index];
        internal OrderStatus StatusAt(int index) => statuses[index];
        internal int DeadlineAt(int index) => deadlines[index];
        internal Item DeliveredItemAt(int index) => deliveredItems[index];
        internal Item ItemAt(int index) => board[index];

        internal bool CanDeliver(int index) =>
            Phase == ShiftPhase.Playing && statuses[index] is OrderStatus.Open or OrderStatus.Overdue;

        internal void Begin()
        {
            if (Phase != ShiftPhase.Ready)
                return;

            Phase = ShiftPhase.Playing;
            OpenDueOrders();
        }

        internal string AdvanceDay()
        {
            if (!CanAdvanceDay)
                return "Сначала сдай заказы на сегодня.";

            string result = OnPace ? "Смена завершена в целевое время." : "Смена завершена после цели по времени.";
            RecordPace();
            StartDay(Day + 1);
            OpenDueOrders();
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

        private void OpenDueOrders()
        {
            for (int i = 0; i < OrderCount; i++)
            {
                if (statuses[i] != OrderStatus.Locked || !IsScheduled(i))
                    continue;

                Order order = OrderAt(i);
                bool ready = Array.TrueForAll(order.Prerequisites,
                    number => statuses[Week.IndexOfOrder(number)] == OrderStatus.Delivered);
                if (!ready)
                    continue;

                statuses[i] = OrderStatus.Open;
                deadlines[i] = Math.Max(BaseDeadlines[i], Minute + MinimumOpenMinutes);
            }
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

        internal bool CanDraw => Phase == ShiftPhase.Playing && Energy > 0 && Occupied < SlotCount;
        internal bool HasIngredient(Generator generator, Item item) => supplies[(int)generator].Contains(item);
        internal int OpenIngredientCount(Generator generator) => supplies[(int)generator].Count;

        internal int AvailableUnlockFor(string colleague)
        {
            if (Phase == ShiftPhase.Playing)
            {
                for (int i = 0; i < Week.Unlocks.Length; i++)
                {
                    if (Week.Unlocks[i].Colleague == colleague && Week.Unlocks[i].Day <= Day && !unlockedIngredients[i])
                        return i;
                }
            }

            return -1;
        }

        internal bool UnlockIngredient(int index)
        {
            IngredientUnlock unlock = Week.Unlocks[index];
            if (Phase != ShiftPhase.Playing || Day < unlock.Day || unlockedIngredients[index])
                return false;

            int generator = (int)unlock.Generator;
            supplies[generator].Add(unlock.Item);
            if (supplyBags[generator].Count > 0)
                supplyBags[generator].Add(unlock.Item);
            unlockedIngredients[index] = true;
            return true;
        }

        internal static Item HintIngredientFor(Item product, bool useSecondIngredient)
        {
            var recipe = FindRecipe(product);
            return useSecondIngredient ? recipe.Second : recipe.First;
        }

        internal bool RecipeKnown(int index) => OrderAt(index).Tutorial || revealedRecipes[index];

        internal string RevealRecipe(int index)
        {
            if (!CanDeliver(index))
                return "Рецепт можно открыть у активной задачи.";

            if (!RecipeKnown(index))
            {
                revealedRecipes[index] = true;
                Advance(RecipeHintMinutes);
                return $"Открыт полный рецепт · {RecipeHintMinutes} мин.";
            }

            return "Показан полный рецепт.";
        }

        internal static string RecipeGuideFor(Item product)
        {
            var steps = new List<string>();
            AddRecipeSteps(product, steps);
            return string.Join("\n", steps);
        }

        private static void AddRecipeSteps(Item product, List<string> steps)
        {
            var recipe = FindRecipe(product);
            if (recipe.Product == Item.Empty)
                return;

            AddRecipeSteps(recipe.First, steps);
            AddRecipeSteps(recipe.Second, steps);
            steps.Add($"{Name(recipe.First)} + {Name(recipe.Second)} = {Name(product)}");
        }

        private static (Item First, Item Second, Item Product) FindRecipe(Item product) =>
            Array.Find(Week.Recipes, recipe => recipe.Product == product);

        internal string Draw(Generator generator)
        {
            if (Phase != ShiftPhase.Playing)
                return "Смена завершена.";

            if (Energy == 0)
                return "Энергия закончилась. Возьми перерыв.";

            int slot = Array.IndexOf(board, Item.Empty);
            if (slot < 0)
                return "Доска заполнена. Освободи клетку на доске.";

            int index = (int)generator;
            List<Item> bag = supplyBags[index];
            if (bag.Count == 0)
                bag.AddRange(supplies[index]);

            int position = random.Next(bag.Count);
            Item item = bag[position];
            bag.RemoveAt(position);
            board[slot] = item;
            Energy--;
            Occupied++;
            Advance(DrawMinutes);
            return $"На доске появился предмет «{Name(item)}».";
        }

        internal bool TrySpendMoodOnHint()
        {
            if (!CanRequestHint)
                return false;

            Mood -= HintMoodCost;
            return true;
        }

        internal static (Item Product, Item Alternative) MergeOptions(Item first, Item second)
        {
            Item product = Item.Empty;
            foreach (var recipe in Week.Recipes)
            {
                bool matches = first == recipe.First && second == recipe.Second
                    || first == recipe.Second && second == recipe.First;
                if (!matches)
                    continue;

                if (product != Item.Empty)
                    return (product, recipe.Product);
                product = recipe.Product;
            }

            return (product, Item.Empty);
        }

        internal string MoveOrMerge(int from, int to, out BoardMove move, Item choice = Item.Empty)
        {
            move = BoardMove.None;
            if (Phase != ShiftPhase.Playing || from == to || board[from] == Item.Empty)
                return "Выбери предмет на доске.";

            Item first = board[from];
            Item second = board[to];
            if (second == Item.Empty && choice == Item.Empty)
            {
                board[from] = Item.Empty;
                board[to] = first;
                move = BoardMove.Moved;
                return "Предмет перемещён.";
            }

            move = BoardMove.Rejected;
            var (product, alternative) = MergeOptions(first, second);
            if (product == Item.Empty)
                return "Для этой пары нет рецепта.";

            if (alternative != Item.Empty && choice == Item.Empty)
                return "Выбери результат мержа.";

            if (choice != Item.Empty && choice != product && choice != alternative)
                return "Этот рецепт недоступен для выбранных предметов.";

            if (Mood >= MergeCost)
                Mood -= MergeCost;
            else if (Energy >= MergeCost)
                Energy -= MergeCost;
            else
                return "Настроение и энергия закончились. Возьми перерыв.";

            move = BoardMove.Merged;
            Item result = choice == Item.Empty ? product : choice;
            board[from] = Item.Empty;
            board[to] = result;
            Occupied--;
            Advance(MergeMinutes);
            return $"Готово — {Name(result)}. Мерж занял {MergeMinutes} мин.";
        }

        internal string Submit(int slot, int orderIndex)
        {
            if (statuses[orderIndex] == OrderStatus.Locked)
                return "Этот заказ пока закрыт.";

            if (!CanDeliver(orderIndex))
                return "Этот заказ уже закрыт.";

            Order order = OrderAt(orderIndex);
            if (board[slot] != order.Product)
                return order.Tutorial ? $"Для этого заказа нужен предмет «{Name(order.Product)}»."
                    : "Этот предмет не подходит для задачи.";

            bool late = statuses[orderIndex] == OrderStatus.Overdue;
            deliveredItems[orderIndex] = board[slot];
            board[slot] = Item.Empty;
            Occupied--;
            statuses[orderIndex] = OrderStatus.Delivered;
            Delivered++;
            DeliveredToday++;

            if (Delivered == OrderCount)
            {
                RecordPace();
                Phase = ShiftPhase.Won;
            }
            else
                OpenDueOrders();

            return late ? $"Заказ «{Name(order.Product)}» сдан с опозданием." : $"Заказ «{Name(order.Product)}» сдан.";
        }

        internal string Discard(int slot)
        {
            if (Phase != ShiftPhase.Playing || board[slot] == Item.Empty)
                return "Выбери предмет для корзины.";

            board[slot] = Item.Empty;
            Occupied--;
            return "Предмет отправлен в корзину.";
        }

        internal string TakeBreak()
        {
            if (Phase != ShiftPhase.Playing)
                return "Смена завершена.";

            int energyRecovered = Math.Min(BreakEnergy, MaxEnergy - Energy);
            int moodRecovered = Math.Min(BreakMood, MaxMood - Mood);
            if (energyRecovered == 0 && moodRecovered == 0)
                return "Энергия и настроение уже на максимуме.";

            Energy += energyRecovered;
            Mood += moodRecovered;
            Advance(BreakMinutes);
            return $"Перерыв занял {BreakMinutes} мин. Энергия +{energyRecovered}, настроение +{moodRecovered}.";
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
            Energy += energy;
            Mood += mood;
            Advance(activity.Minutes);

            string outcome = action switch
            {
                RoomAction.Snack => "Перекус",
                RoomAction.Pet => "Погладили кота",
                _ => "Сон"
            };
            return $"{outcome} · {activity.Minutes} мин · Энергия +{energy} · Настроение +{mood}";
        }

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
        }

        internal static string Clock(int minute) => $"{minute / 60:00}:{minute % 60:00}";
        internal static string Name(Item item) => Week.Name(item);
    }
}
