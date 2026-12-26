using System;

namespace NewYearHustle
{
    internal enum Item
    {
        Empty,
        Person,
        Wax,
        Glass,
        Snow,
        Fire,
        Snowman,
        Candle,
        Lantern,
        Metal,
        Plant,
        Sugar,
        MythicalCreature,
        TinSoldier,
        SugaredCranberries,
        FireBreathingDragon
    }

    internal enum Generator
    {
        People,
        Materials,
        Phenomena
    }

    internal enum OrderStatus
    {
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

    internal readonly struct Order
    {
        internal Order(Item product, int deadline, bool showDeliveryHint = false)
        {
            Product = product;
            Deadline = deadline;
            ShowDeliveryHint = showDeliveryHint;
        }

        internal Item Product { get; }
        internal int Deadline { get; }
        internal bool ShowDeliveryHint { get; }
    }

    internal sealed class Shift
    {
        internal const int Columns = 7;
        internal const int Rows = 5;
        internal const int SlotCount = Columns * Rows;
        internal const int MaxEnergy = 6;
        internal const int MaxMood = 6;
        internal const int MaxOverdue = 3;
        internal const int DrawMinutes = 10;
        internal const int MergeMinutes = 30;
        internal const int MergeCost = 1;
        internal const int HintMoodCost = 1;
        internal const int BreakMinutes = 45;
        internal const int BreakEnergy = 3;
        internal const int BreakMood = 3;
        internal const int GeneratorCount = 3;

        private static readonly Item[][] Supplies =
        {
            new[] { Item.Person, Item.Person, Item.Plant, Item.MythicalCreature },
            new[] { Item.Wax, Item.Glass, Item.Wax, Item.Metal, Item.Sugar },
            new[] { Item.Snow, Item.Fire, Item.Fire, Item.Fire }
        };

        private static readonly (Item First, Item Second, Item Product)[] Recipes =
        {
            (Item.Person, Item.Snow, Item.Snowman),
            (Item.Wax, Item.Fire, Item.Candle),
            (Item.Candle, Item.Glass, Item.Lantern),
            (Item.Person, Item.Metal, Item.TinSoldier),
            (Item.Plant, Item.Sugar, Item.SugaredCranberries),
            (Item.MythicalCreature, Item.Fire, Item.FireBreathingDragon)
        };

        private static readonly Order[] Orders =
        {
            new Order(Item.Snowman, 10 * 60 + 30, showDeliveryHint: true),
            new Order(Item.Candle, 12 * 60),
            new Order(Item.Lantern, 14 * 60 + 30),
            new Order(Item.TinSoldier, 15 * 60 + 30),
            new Order(Item.SugaredCranberries, 16 * 60 + 30),
            new Order(Item.FireBreathingDragon, 18 * 60)
        };

        private readonly Item[] board = new Item[SlotCount];
        private readonly int[] supplyPositions = new int[GeneratorCount];
        private readonly OrderStatus[] statuses = new OrderStatus[Orders.Length];
        private readonly Item[] deliveredItems = new Item[Orders.Length];

        internal ShiftPhase Phase { get; private set; }
        internal int Minute { get; private set; } = 9 * 60;
        internal int Energy { get; private set; } = MaxEnergy;
        internal int Mood { get; private set; } = MaxMood;
        internal bool CanRequestHint => Phase == ShiftPhase.Playing && Mood >= HintMoodCost;
        internal int Occupied { get; private set; }
        internal int Delivered { get; private set; }
        internal int Overdue { get; private set; }

        internal static int OrderCount => Orders.Length;

        internal static Order OrderAt(int index) => Orders[index];
        internal OrderStatus StatusAt(int index) => statuses[index];
        internal bool CanDeliver(int index) => Phase == ShiftPhase.Playing && statuses[index] != OrderStatus.Delivered;
        internal Item DeliveredItemAt(int index) => deliveredItems[index];
        internal Item ItemAt(int index) => board[index];

        internal void Begin()
        {
            if (Phase == ShiftPhase.Ready)
                Phase = ShiftPhase.Playing;
        }

        internal static ReadOnlySpan<Item> PossibleItems(Generator generator) => Supplies[(int)generator];

        internal static Item HintIngredientFor(Item product, bool useSecondIngredient)
        {
            foreach (var recipe in Recipes)
            {
                if (recipe.Product == product)
                    return useSecondIngredient ? recipe.Second : recipe.First;
            }

            return Item.Empty;
        }

        internal Item NextItem(Generator generator)
        {
            int index = (int)generator;
            return Supplies[index][supplyPositions[index]];
        }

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
            Item item = NextItem(generator);
            supplyPositions[index] = (supplyPositions[index] + 1) % Supplies[index].Length;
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

        internal string MoveOrMerge(int from, int to)
        {
            if (Phase != ShiftPhase.Playing || from == to || board[from] == Item.Empty)
                return "Выбери предмет на доске.";

            Item first = board[from];
            Item second = board[to];
            if (second == Item.Empty)
            {
                board[from] = Item.Empty;
                board[to] = first;
                return "Предмет перемещён.";
            }

            foreach (var recipe in Recipes)
            {
                bool matches = first == recipe.First && second == recipe.Second
                    || first == recipe.Second && second == recipe.First;
                if (!matches)
                    continue;

                if (Mood > 0)
                    Mood -= MergeCost;
                else if (Energy >= MergeCost)
                    Energy -= MergeCost;
                else
                    return "Настроение и энергия закончились. Возьми перерыв.";

                board[from] = Item.Empty;
                board[to] = recipe.Product;
                Occupied--;
                Advance(MergeMinutes);
                return $"Готово — {Name(recipe.Product)}. Мерж занял {MergeMinutes} мин.";
            }

            return "Для этой пары нет рецепта.";
        }

        internal string Submit(int slot, int orderIndex)
        {
            if (!CanDeliver(orderIndex))
                return "Этот заказ уже закрыт.";

            Order order = Orders[orderIndex];
            Item product = order.Product;
            if (board[slot] != product)
                return order.ShowDeliveryHint ? $"Для этого заказа нужен предмет «{Name(product)}»."
                    : "Этот предмет не подходит для задачи.";

            bool late = statuses[orderIndex] == OrderStatus.Overdue;
            deliveredItems[orderIndex] = board[slot];
            board[slot] = Item.Empty;
            Occupied--;
            statuses[orderIndex] = OrderStatus.Delivered;
            Delivered++;
            ResolveShift();
            return late ? $"Заказ «{Name(product)}» сдан с опозданием." : $"Заказ «{Name(product)}» сдан.";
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
            Energy += energyRecovered;
            Mood += moodRecovered;
            Advance(BreakMinutes);
            return energyRecovered > 0 || moodRecovered > 0
                ? $"Перерыв занял {BreakMinutes} мин. Энергия +{energyRecovered}, настроение +{moodRecovered}."
                : $"Прошло {BreakMinutes} мин. Энергия и настроение уже на максимуме.";
        }

        private void Advance(int minutes)
        {
            Minute += minutes;
            for (int i = 0; i < Orders.Length; i++)
            {
                if (statuses[i] == OrderStatus.Open && Minute > Orders[i].Deadline)
                {
                    statuses[i] = OrderStatus.Overdue;
                    Overdue++;
                }
            }

            ResolveShift();
        }

        private void ResolveShift()
        {
            if (Overdue >= MaxOverdue)
                Phase = ShiftPhase.Lost;
            else if (Delivered == Orders.Length)
                Phase = ShiftPhase.Won;
        }

        internal static string Clock(int minute) => $"{minute / 60:00}:{minute % 60:00}";

        internal static string Name(Item item) => item switch
        {
            Item.Person => "Человек",
            Item.Wax => "Воск",
            Item.Glass => "Стекло",
            Item.Snow => "Снег",
            Item.Fire => "Огонь",
            Item.Snowman => "Снеговик",
            Item.Candle => "Свеча",
            Item.Lantern => "Новогодний фонарик",
            Item.Metal => "Металл",
            Item.Plant => "Растение",
            Item.Sugar => "Сахар",
            Item.MythicalCreature => "Мифическое существо",
            Item.TinSoldier => "Оловянный солдатик",
            Item.SugaredCranberries => "Клюква в сахаре",
            Item.FireBreathingDragon => "Огнедышащий дракончик",
            _ => string.Empty
        };
    }
}
