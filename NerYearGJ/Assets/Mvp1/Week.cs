using System.Collections.Generic;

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
        Cat = 16,
        Bird,
        CocoaPowder,
        Dough,
        Electricity,
        Bubbles,
        Paper,
        Fabric,
        Sparklers,
        Mandarin,
        GiftStocking,
        CatCostume,
        GiftBox,
        Elf,
        FatherFrostCostume,
        CandyCane,
        PaperSnowflake,
        Champagne,
        StringLights,
        BullfinchCard,
        ChristmasTree,
        Fireworks,
        Gingerbread,
        GingerbreadPerson,
        FatherFrostHat,
        FoilTinsel,
        MarshmallowCocoa,
        Wreath,
        TreeStar,
        TreeBauble,
        FatherFrostFigurine,
        SnowGlobe,
        Tinsel,
        SnowMaidenFigurine,
        ConfettiPopper,
        OlivierTartlets,
        TreeBells,
        ElectricCandles,
        Nutcracker,
        ArtificialSnow,
        FestiveTablecloth,
        BullfinchTableware,
        KrampusFigurine,
        CatCandle,
        LetterToFatherFrost,
        CatHouse,
        BullfinchOrnament,
        BirdFeeder,
        ChocolateStars,
        MandarinCake,
        CandyCaneCocoa,
        MandarinSoda,
        FizzingCandy
    }

    internal readonly struct Order
    {
        internal Order(int number, int day, Item product, string title, string author, string client,
            string message, string hint, string inlineHints, bool tutorial, params int[] prerequisites)
        {
            Number = number;
            Day = day;
            Product = product;
            Title = title;
            Author = author;
            Client = client;
            Message = message;
            Hint = hint;
            InlineHints = inlineHints;
            Tutorial = tutorial;
            Prerequisites = prerequisites;
        }

        internal int Number { get; }
        internal int Day { get; }
        internal Item Product { get; }
        internal string Title { get; }
        internal string Author { get; }
        internal string Client { get; }
        internal string Message { get; }
        internal string Hint { get; }
        internal string InlineHints { get; }
        internal bool Tutorial { get; }
        internal int[] Prerequisites { get; }
    }

    internal readonly struct IngredientUnlock
    {
        internal IngredientUnlock(int day, Generator generator, Item item, string colleague, string message, string reply)
        {
            Day = day;
            Generator = generator;
            Item = item;
            Colleague = colleague;
            Message = message;
            Reply = reply;
        }

        internal int Day { get; }
        internal Generator Generator { get; }
        internal Item Item { get; }
        internal string Colleague { get; }
        internal string Message { get; }
        internal string Reply { get; }
    }

    internal static class Week
    {
        // Новогодняя суета — заказы на неделю.xlsx
        internal const int FirstDay = 25;
        internal const int LastDay = 31;
        internal const int DayCount = LastDay - FirstDay + 1;

        internal static readonly Item[][] StartingSupplies =
        {
            new[] { Item.Person, Item.MythicalCreature },
            new[] { Item.Paper, Item.Wax, Item.Metal, Item.Sugar, Item.Fabric },
            new[] { Item.Fire, Item.Snow },
        };

        internal static readonly IngredientUnlock[] Unlocks =
        {
            new IngredientUnlock(26, Generator.People, Item.Plant, "Ирина",
                "Я сейчас поливала цветок и поняла, что нам не хватает растений! Добавим?",
                "отличная идея! Спасибо!"),
            new IngredientUnlock(26, Generator.Materials, Item.Dough, "Нина",
                "А давай что-то из теста сделаем? У нас на складе запас завалялся.",
                "О, я такое люблю, давай :)"),
            new IngredientUnlock(26, Generator.Materials, Item.Glass, "Саша",
                "Привет, я тут посмотрел на свой объектив и подумал, почему бы нам не делать что-то из стекла?",
                "Спасибо! Запишу в идеи."),
            new IngredientUnlock(27, Generator.People, Item.Bird, "Павел",
                "Может ты не знаешь, я состою в клубе орнитологов. Почему мы не делаем птиц?",
                "Птички милые ^_^ добавлю в свои идеи!"),
            new IngredientUnlock(27, Generator.Phenomena, Item.Bubbles, "Тамара",
                "Привет. Мы тут с малышами мыльные пузыри дули. Может тебе это как-то поможет с вдохновением...",
                "А хорошая идея! Фиксирую!"),
            new IngredientUnlock(28, Generator.People, Item.Cat, "Ася",
                "Ты подписана на наши соцсети? Там если что кот страничку ведет, он почти наш маскот! Почему мы не делаем ничего с котами?",
                "Ох, это большое упущение. Сейчас запишу в идеи!"),
            new IngredientUnlock(29, Generator.Materials, Item.CocoaPowder, "Даша",
                "Очень я его люблю, Утром с молоком я пью, Но не кофе и не чай, Ну-ка быстро отвечай!",
                "Ээээ.... какао?"),
            new IngredientUnlock(30, Generator.Phenomena, Item.Electricity, "Лена",
                "Привет, ты как? Справляешься? Я сегодня чуть на работу не опоздала, прикинь! " +
                "Трамвай встал из-за того, что электричество вырубили во всем районе. Эх, тебе не понять, ты-то из дома работаешь...",
                "Лена, спасибо за идею! Нам определенно не хватало электричества!"),
        };

        internal static readonly (Item First, Item Second, Item Product)[] Recipes =
        {
            (Item.Metal, Item.Fire, Item.Sparklers),
            (Item.Plant, Item.Sugar, Item.Mandarin),
            (Item.Fabric, Item.GiftBox, Item.GiftStocking),
            (Item.Cat, Item.FatherFrostCostume, Item.CatCostume),
            (Item.Paper, Item.Fabric, Item.GiftBox),
            (Item.Person, Item.Snow, Item.Snowman),
            (Item.MythicalCreature, Item.GiftBox, Item.Elf),
            (Item.Wax, Item.Fire, Item.Candle),
            (Item.FatherFrostHat, Item.Fabric, Item.FatherFrostCostume),
            (Item.Sugar, Item.Fire, Item.CandyCane),
            (Item.Paper, Item.Snow, Item.PaperSnowflake),
            (Item.Glass, Item.Bubbles, Item.Champagne),
            (Item.Metal, Item.Electricity, Item.StringLights),
            (Item.Bird, Item.Paper, Item.BullfinchCard),
            (Item.Plant, Item.Snow, Item.ChristmasTree),
            (Item.Sparklers, Item.Fire, Item.Fireworks),
            (Item.Dough, Item.Fire, Item.Gingerbread),
            (Item.Gingerbread, Item.Person, Item.GingerbreadPerson),
            (Item.Candle, Item.Glass, Item.Lantern),
            (Item.FatherFrostFigurine, Item.Fabric, Item.FatherFrostHat),
            (Item.Metal, Item.Paper, Item.FoilTinsel),
            (Item.CocoaPowder, Item.Sugar, Item.MarshmallowCocoa),
            (Item.Plant, Item.Tinsel, Item.Wreath),
            (Item.ChristmasTree, Item.Metal, Item.TreeStar),
            (Item.ChristmasTree, Item.Glass, Item.TreeBauble),
            (Item.Person, Item.MythicalCreature, Item.FatherFrostFigurine),
            (Item.Glass, Item.Snow, Item.SnowGlobe),
            (Item.Metal, Item.Fabric, Item.Tinsel),
            (Item.FatherFrostFigurine, Item.Snow, Item.SnowMaidenFigurine),
            (Item.Paper, Item.Bubbles, Item.ConfettiPopper),
            (Item.Dough, Item.Plant, Item.OlivierTartlets),
            (Item.Metal, Item.Tinsel, Item.TreeBells),
            (Item.Candle, Item.Electricity, Item.ElectricCandles),
            (Item.Person, Item.Metal, Item.Nutcracker),
            (Item.Snow, Item.Bubbles, Item.ArtificialSnow),
            (Item.Fabric, Item.PaperSnowflake, Item.FestiveTablecloth),
            (Item.Glass, Item.BullfinchCard, Item.BullfinchTableware),
            (Item.MythicalCreature, Item.Fire, Item.KrampusFigurine),
            (Item.Cat, Item.Wax, Item.CatCandle),
            (Item.Paper, Item.Wax, Item.LetterToFatherFrost),
            (Item.Cat, Item.GiftBox, Item.CatHouse),
            (Item.Bird, Item.Glass, Item.BullfinchOrnament),
            (Item.Bird, Item.GiftBox, Item.BirdFeeder),
            (Item.Dough, Item.CocoaPowder, Item.ChocolateStars),
            (Item.Dough, Item.Mandarin, Item.MandarinCake),
            (Item.CocoaPowder, Item.CandyCane, Item.CandyCaneCocoa),
            (Item.Bubbles, Item.Mandarin, Item.MandarinSoda),
            (Item.Bubbles, Item.Sugar, Item.FizzingCandy),
        };

        internal static readonly Order[] Orders =
        {
            // 25 декабря
            new Order(6, 25, Item.Snowman, "Украшение на вход в офис", "Лена", "Наш офис",
                "Директор попросил украсить вход чем-то большим и снежным. Потом добавил, что в эпоху ИИ важно оставаться человечным, а украшение должно это подчеркнуть! Записала как есть.",
                "снежный\nчеловечный", "снежным\nчеловечным", true),
            new Order(8, 25, Item.Candle, "Украшение для магазина", "Лена", "IDEA",
                "Магазин IDEA хочет поставить у окна что-нибудь яркое, тёплое, уютное, чтобы завлекать клиентов с улицы. В письме отдельно написали, что прошли проверку пожаробезопасности.",
                "прошли проверку пожаробезопасности", "прошли проверку пожаробезопасности", true),
            new Order(26, 25, Item.FatherFrostFigurine, "Магия вне Хогвартса", "Вера", "Родители и дети",
                "Звонили обеспокоенные родители, дети просят какого-то зимнего волшебника. Фанфакт: в трубке было слышно, как играет «Матушка-земля».",
                "волшебник", "волшебника", false),

            // 26 декабря
            new Order(19, 26, Item.Lantern, "Свеча на витрину улучшенная", "Саша", "Конкурент IDEA",
                "Конкуренты IDEA увидели их витрину, им теперь тоже так нужно. Но точно такой же вариант им не подходит: противопожарную проверку они не проходили. Нужно что-нибудь похожее, но более безопасное.",
                "похожее\nбезопаснее", "похожее\nболее безопасное", true, 8),
            new Order(20, 26, Item.FatherFrostHat, "Украшение бюста деда", "Лена", "Магазин канцтоваров",
                "У магазина канцтоваров у входа стоит бюст их маскота — бородатого деда. Просят придумать ему зимний головной убор, а то боятся, что замёрзнет.",
                "бородатого деда\nзимний головной убор", "бородатого деда\nзимний головной убор", false, 26),
            new Order(1, 26, Item.Sparklers, "Чем занять любителей петард?", "Семён", "Охрана офиса",
                "Коллеги раскидывают возле крыльца офиса петарды, когда выходят покурить, и пугают прохожих! Придумайте какую-то альтернативу для этих любителей пиротехники и шума!",
                "пиротехника", "пиротехники", false),
            new Order(2, 26, Item.Mandarin, "Фрукты на стол!", "Нина", "Коллеги за кофе",
                "Коллеги жалуются, что в нарезках из яблок и груш не хватает новогоднего настроения. Какие сладкие фрукты им можно положить?",
                "сладкие фрукты", "сладкие фрукты", false),
            new Order(5, 26, Item.GiftBox, "Куда сложить подарки?", "Марина", "Магазин игрушек",
                "Магазин игрушек хочет раздавать подарки своим маленьким клиентам. Им нужна простая упаковка из двух материалов.",
                "упаковка из двух материалов", "упаковка из двух материалов", false),
            new Order(11, 26, Item.PaperSnowflake, "Украшение для школьных окон", "Анна", "Школа",
                "Детям дали задание: украсить окна в классе. У учителя есть только бумага и ножницы. Что такого они могут сами сделать?",
                "бумага", "бумага", false),
            new Order(15, 26, Item.ChristmasTree, "Коттеджный посёлок хочет новогоднего вайба", "Ирина", "Коттеджный посёлок",
                "В новом коттеджном посёлке всё завяло и пожухло, что, собственно, зимой естественно. Но новосёлы с юга в шоке! Они просят посадить что-то зелёное, чтобы в центре площади стояло и радовало и зимой, и в целом круглый год.",
                "посадить\nзима", "посадить\nи зимой", false),
            new Order(17, 26, Item.Gingerbread, "К кофе", "Нина", "Коллеги за кофе",
                "Коллеги, у нас закончилось печенье! С чем теперь кофе пить? Давайте что-то придумаем, тесто ещё осталось.",
                "тесто", "тесто", false),

            // 27 декабря
            new Order(9, 27, Item.FatherFrostCostume, "Костюм для деда", "Тамара", "Детский сад «Змей Горыныч»",
                "На утренник заявился бородатый дед и просит костюм. Говорит, подарки раздавать будет. У нас ничего такого нет. Во что его оденем?",
                "бородатый мужчина\nкостюм", "бородатый дед\nкостюм", false, 20),
            new Order(47, 27, Item.MandarinSoda, "Дети хотят пить!", "Тамара", "Детский сад «Змей Горыныч»",
                "Дети хотят пить! Что-то мы не подумали... Нужен сладкий новогодний напиток с пузырьками. И никакого алкоголя, пожалуйста, я так, на всякий случай.",
                "новогодний напиток\nс пузырьками", "новогодний напиток\nс пузырьками", false, 2, 9),
            new Order(48, 27, Item.FizzingCandy, "Подарок на утренник", "Тамара", "Детский сад «Змей Горыныч»",
                "Дед Мороз пришёл к детям не только без костюма, но и без подарков... Давай быстро придумаем что-нибудь сладкое, и пусть оно шипит. Садик всё-таки «Змей Горыныч». Да, я знаю, что он дракон.",
                "сладкое\nшипит", "сладкое\nшипит", false, 9, 47),
            new Order(7, 27, Item.Elf, "Кто раздаст подарки?", "Марина", "Магазин игрушек",
                "Магазин игрушек остался доволен нашей подарочной упаковкой, но оказалось, что у них нет дополнительных сотрудников для выдачи подарков, все продавцы у касс. Нужен кто-то из новогодних сказок, кто сможет раздавать подарки.",
                "сказки\nраздавать подарки", "новогодних сказок\nраздавать подарки", false, 5),
            new Order(12, 27, Item.Champagne, "Чем занять руки коллег?", "Глеб", "Стартап",
                "Привет, работаю сейчас со стартапом, который занимается ваннами для релаксации. Пусть гости сначала нормально досмотрят демо, а уже потом скажут своё «Amazing!». Надо чем-то занять им руки, чтобы не хлопали на каждом слайде. Все гости взрослые.",
                "релаксация", "релаксации", false),
            new Order(14, 27, Item.BullfinchCard, "Поздравление для орнитологов", "Павел", "Клуб орнитологов",
                "Готовлю поздравление для клуба орнитологов. Бюджет скромный, поэтому председатель просто хочет выразить благодарность словами на бумаге. И подумай над украшением.",
                "орнитологи\nбумага", "орнитологов\nбумаге", false),
            new Order(18, 27, Item.GingerbreadPerson, "Пряник, но новогодний", "Нина", "Коллеги за кофе",
                "Коллеги, пряники — это хорошо, но давайте подумаем чуть-чуть получше :) Пусть у новых будут руки и ноги! Это определённо создаст новогоднюю атмосферу.",
                "Пряники\nруки и ноги", "пряники\nруки и ноги", false, 17),
            new Order(28, 27, Item.Tinsel, "Украшение для ресепшена", "Лена", "Наш офис",
                "Мы использовали всю бумагу, чтобы помочь школьникам со снежинками, но давайте не забывать и про наш офис и украсим стойку менеджера! Какие у нас ещё остались материалы?",
                "использовали всю бумагу", "использовали всю бумагу", false, 11),

            // 28 декабря
            new Order(4, 28, Item.CatCostume, "Костюм для нестандартной модели", "Саша", "Фотостудия",
                "Звонил фотограф с новогодней съёмки. Семья привела с собой кого-то ещё, но я не понял кого, связь плохая. На словах «костюм с дыркой для хвоста» связь оборвалась. Обратно пока не дозвонился.",
                "новогодняя съёмка\nкостюм с дыркой для хвоста", "новогодней съёмки\nкостюм с дыркой для хвоста", false, 9),
            new Order(3, 28, Item.GiftStocking, "Оригинальная упаковка для подарка", "Лена", "Магазин упаковки",
                "Магазину упаковки нужен вариант для небольшого подарка. Им важно, чтобы упаковку можно было использовать повторно и использовать как украшение в целом. Поищи подходящий материал.",
                "упаковка", "упаковку", false, 5),
            new Order(10, 28, Item.CandyCane, "Szczęśliwego Nowego Roku", "Марта", "Коллеги на польском вечере",
                "В Польше я видела сладость в цветах польского флага. Давай сделаем такую к нашему вечеру в офисе.",
                "сладость", "сладость", false),
            new Order(23, 28, Item.Wreath, "Новогодние двери", "Ирина", "Коттеджный посёлок",
                "Коттеджный посёлок в восторге от новогодней ёлки. Кажется, они любители ботаники. Теперь они хотят украсить чем-то таким и свои двери. Подбери украшение, которое можно повесить снаружи.",
                "любители ботаники", "любители ботаники", false, 15, 28),
            new Order(30, 28, Item.ConfettiPopper, "Оставьте их сухими", "Глеб", "Стартап",
                "На показе ванн для релаксации хотим, чтобы на гостей посыпалось что-нибудь в духе пузырьков. Пиджаки при этом должны остаться сухими, так что подумай над подходящим материалом.",
                "пузырьки", "пузырьков", false, 12),
            new Order(31, 28, Item.OlivierTartlets, "Оливье порционно", "Глеб", "Стартап",
                "Опросили гостей презентации, и оказалось, что больше половины — веганы. Бюджета на посудомойщицу хватит, лишь чтобы помыть бокалы, а тарелки мыть уже некому. Придумайте новогодний салат, который можно съесть вместе с формочкой.",
                "веганы\nсъесть вместе с формочкой", "веганы\nсъесть вместе с формочкой", false, 12),
            new Order(37, 28, Item.BullfinchTableware, "Снегири на тарелках", "Павел", "Клуб орнитологов",
                "Открытки раздали, а у клуба появился бюджет на подарки. Председатель просит придумать посуду в тему открыток, и даже не одноразовую!",
                "не одноразовая посуда", "посуду|не одноразовую", false, 14),

            // 29 декабря
            new Order(39, 29, Item.CatCandle, "Свеча для мерча", "Ася", "Команда соцсетей",
                "Нам очень понравился костюм для любимца с фотосессии. Сделай украшение, подобное тому, что использовали при оформлении окон у IDEA, чтобы продавать его среди подписчиков звезды нашего блога! Кстати, он передаёт тебе свой новогодний мяу!",
                "украшение для витрины IDEA\nлюбимец с фотосессии", "оформлении окон у IDEA\nлюбимца с фотосессии", false, 4, 8),
            new Order(22, 29, Item.MarshmallowCocoa, "Чем нам запивать?", "Даша", "Коллеги, которые не пьют кофе",
                "Любители кофе! А вы хоть подумали, что кто-то ваш кофе не любит и не пьёт? Он слишком горький! Чем нам запивать ваши имбирные пряники?",
                "слишком горький\nзапивать", "слишком горький\nзапивать", false, 18),
            new Order(27, 29, Item.SnowGlobe, "Падал прошлогодний снег", "Саша", "Фотостудия",
                "Давайте для съёмки придумаем какую-нибудь крутую динамическую штуку, чтоб её можно было трясти и типа как хлопья снега падали.",
                "снег", "хлопья снега", false, 4),
            new Order(25, 29, Item.TreeBauble, "Чтоб им пусто не было", "Ирина", "Коттеджный посёлок",
                "Ветки на ёлке совсем пустые. Повесьте что-нибудь такое, что будет ловить солнце.",
                "Ветки\nловить солнце", "Ветки\nловить солнце", false, 15),
            new Order(29, 29, Item.SnowMaidenFigurine, "Снегурочка для сувенирной полки", "Вера", "Родители и дети",
                "Фигурка деда детям понравилась. А где девушка, которая приходит с ним на праздники? Давай сделаем её на основе деда.",
                "Фигурка деда", "Фигурка деда", false, 26),
            new Order(40, 29, Item.LetterToFatherFrost, "Почта Деда Мороза", "Лена", "Дети, которые пишут Деду Морозу",
                "Звонили дети, говорят, хотят письмо отправить Деду Морозу, а на почте все конверты обычные. Письмо Деду Морозу нужно запечатать по-настоящему, из материала, что тает на огне, чтоб не вскрывал никто и не подглядывал.",
                "письмо\nразмягчается от огня", "письмо\nтает на огне", false),
            new Order(36, 29, Item.FestiveTablecloth, "Скатерть к чаепитию", "Анна", "Школа",
                "Дети налепили украшения на окна и теперь хотят чаепитие. Можно накрыть стол скатертью с таким же узором?",
                "скатерть с таким же узором", "скатертью с таким же узором", false, 11),

            // 30 декабря
            new Order(13, 30, Item.StringLights, "Перегорела лампочка в переговорке", "Лена", "Наш офис",
                "Коллеги! У нас в переговорке лампочка перегорела, давайте подумаем, чем можно заменить, чтоб было по-новогоднему. Розетка свободная имеется.",
                "Розетка", "Розетка", false),
            new Order(16, 30, Item.Fireworks, "Окончание презентации стартапа", "Глеб", "Стартап",
                "С бокалами разобрались. Как закончим презентацию, выведем всех на улицу. Нужно что-нибудь в духе бенгальских огней, только чтобы увидел весь город!",
                "бенгальские огни", "бенгальских огней", false, 1, 12),
            new Order(21, 30, Item.FoilTinsel, "Украшаем вентиляторы", "Саша", "Магазин вентиляторов",
                "Магазин вентиляторов зимой пустует. Хозяин хочет включить один прибор на витрине и повесить на него лёгкие блестящие полоски, чтобы красиво развевались на ветру.",
                "лёгкие блестящие", "лёгкие блестящие", false),
            new Order(32, 30, Item.TreeBells, "Ветер с моря дул", "Ирина", "Коттеджный посёлок",
                "На площади весь день ветер. Было бы прикольно, чтобы на ёлке что-нибудь звенело. Посмотри, осталось ли у нас после украшения стойки то блестящее украшение.",
                "звенело\nукрашение стойки", "звенело\nукрашения стойки", false, 15, 28),
            new Order(38, 30, Item.KrampusFigurine, "Адский Новый год", "Марина", "Магазин игрушек",
                "Магазин игрушек жалуется, что дедов морозов и снегурочек плохо раскупают, так как дети теперь любят страшилки. Кого им такого фантастического можно посоветовать, типа новогоднего дьявола, погорячее?",
                "новогодний дьявол\nпогорячее", "новогоднего дьявола\nпогорячее", false, 7),
            new Order(41, 30, Item.CatHouse, "Необычный домик", "Ася", "Команда соцсетей",
                "Мы упаковывали подарки подписчикам, и кот занял коробку. Фото пришлю. Сделай ему такую же коробку, а эту пора отправлять.",
                "кот занял коробку\nтакую же коробку", "кот занял коробку\nтакую же коробку", false, 5, 39),
            new Order(44, 30, Item.ChocolateStars, "Звёздочки к дегустации", "Нина", "Коллеги за кофе",
                "Коллеги, которые не любят кофе, не дают нам попробовать их напиток! А ещё у нас имбирные пряники кончились… Короче, придумайте новое угощение.",
                "не дают попробовать их напиток", "не дают нам попробовать их напиток", false, 17, 22),
            new Order(46, 30, Item.CandyCaneCocoa, "Польские правки", "Марта", "Коллеги на польском вечере",
                "Белое с красным получилось как надо. Теперь нужен горячий напиток к встрече. О, и поместим туда тот же леденец!",
                "горячий напиток\nтот же леденец", "горячий напиток\nтот же леденец", false, 10),

            // 31 декабря
            new Order(24, 31, Item.TreeStar, "Что на верхушке?", "Ирина", "Коттеджный посёлок",
                "На верхушке ёлки как-то пустовато. Нужна блестящая вещь, чтобы с дальнего конца площади её было видно.",
                "ёлка блестящая вещь", "верхушке ёлки|блестящая вещь", false, 15, 25),
            new Order(33, 31, Item.ElectricCandles, "Противопожарное украшение", "Саша", "Конкурент IDEA",
                "Помнишь тех конкурентов IDEA? Их там чуть не закрыли за наши фонарики. Просят теперь аналог, но совсем без огня.",
                "аналог\nсовсем без огня", "аналог\nсовсем без огня", false, 8, 19),
            new Order(34, 31, Item.Nutcracker, "Ах, театр!", "Саша", "Балетный театр",
                "Из балетного театра попросили украсить холл. Какое там у них сейчас представление самое популярное? Вроде про человечка, который колет орехи. Да уж, из какого материала должна быть его челюсть…",
                "человечек\nиз какого материала его челюсть", "человечка\nиз какого материала должна быть его челюсть", false),
            new Order(42, 31, Item.BullfinchOrnament, "Ёлочная коллаба", "Ирина", "Коттеджный посёлок",
                "Оказывается, один из жителей посёлка состоит в клубе орнитологов. Он получил тарелку от клуба и просит теперь подвеску для ёлки с тем же рисунком. Давай лучше объёмную игрушку сделаем. Какой материал подойдёт? Как и для шариков?",
                "тот же рисунок\nматериал как для шариков", "тем же рисунком\nКак и для шариков", false, 15, 37),
            new Order(43, 31, Item.BirdFeeder, "Пир на весь мир", "Семён", "Охрана офиса",
                "Коллеги, а ловко вы с тем котом придумали. Давайте что-то подобное и для наших питомцев за окном придумаем? А то они уже все подоконники обгадили... ",
                "подобное, что с тем котом придумали", "с тем котом придумали|что-то подобное", false, 5, 41),
            new Order(45, 31, Item.MandarinCake, "Сладость или гадость", "Семён", "Охрана офиса",
                "Дети пришли попрошайничать новогодние сладости. Давайте их угостим, но не сахаром и конфетами, что-то более полезное и новогоднее. И сытное, чтоб не возвращались за добавкой!",
                "сытное не сахар", "не сахаром и конфетами|сытное", false, 1, 2),
            new Order(35, 31, Item.ArtificialSnow, "Последний заказ стартапа", "Глеб", "Стартап",
                "Хлопушка нам зашла! Давай на финал возьмем тот же объект, но только с холодными хлопьями вместо бумаги. И всё, дальше слайд «Спасибо за внимание».",
                "Хлопушка\nхолодные хлопья", "Хлопушка\nхолодными хлопьями", false, 16, 30, 31),
        };

        private static readonly Dictionary<int, int> OrderIndexes = BuildOrderIndexes();

        internal static int IndexOfOrder(int number) => OrderIndexes[number];

        internal static int ArrivalDelay(int number) => number switch
        {
            26 => 50,
            2 => 35,
            48 => 50,
            23 => 45,
            25 => 35,
            21 => 45,
            34 => 40,
            _ => 0
        };

        private static Dictionary<int, int> BuildOrderIndexes()
        {
            var indexes = new Dictionary<int, int>();
            for (int i = 0; i < Orders.Length; i++)
                indexes.Add(Orders[i].Number, i);
            return indexes;
        }

        internal static (string Role, string About) Profile(string colleague) => colleague switch
        {
            "Семён" => ("Охранник офиса", "Слежу за входом и замечаю, когда у крыльца становится слишком шумно. Если у ребят за окном пустая кормушка, тоже замечу первым."),
            "Нина" => ("Офис-менеджер", "Держу в офисе немного теста про запас. Кофе уже готов, а новые угощения давайте пробовать вместе."),
            "Даша" => ("Специалист по закупкам", "Заказываю всё, чего не хватает в офисе. Сама кофе не пью, зато хорошее какао найду даже перед праздниками."),
            "Марина" => ("Менеджер по работе с магазинами", "Работаю с магазинами игрушек и знаю, у каких полок дети задерживаются. Если кассы забиты, придумаю, как раздать подарки без очереди."),
            "Тамара" => ("Координатор детских мероприятий", "Готовлю утренники в «Змее Горыныче». У меня есть план, запасной план и ещё один на случай, если Дед Мороз опять придёт без костюма."),
            "Анна" => ("Методист детских программ", "Помогаю учителям с поделками для класса. Люблю идеи, которые дети могут повторить сами с бумагой и ножницами."),
            "Глеб" => ("Продюсер презентаций", "Собираю презентации для стартапов. Люблю эффектный финал, но сначала проверяю, хватит ли гостям бокалов."),
            "Павел" => ("Дизайнер сувениров", "Делаю сувениры и хожу на встречи клуба орнитологов. Если рисуем снегиря, я первым проверю, похож ли он на снегиря."),
            "Ирина" => ("Координатор выездных работ", "Езжу по площадкам и смотрю, где не хватает украшений. На площади могу подсказать, что будет видно даже с дальнего конца."),
            "Вера" => ("Дизайнер игрушек", "Записываю детские вопросы про игрушки и делаю по ним эскизы. Потом проверяю, как фигурки будут смотреться на полке."),
            "Ася" => ("Менеджер соцсетей", "Веду соцсети вместе с котом. Снимаю я, реквизит занимает он. Если снова залезет в коробку, пришлю фото."),
            "Марта" => ("Координатор корпоративных встреч", "Устраиваю тематические вечера в офисе. Помню вкус и цвет любимых угощений и всегда оставляю порцию тем, кто задержался."),
            _ => ("Коллега", "")
        };

        internal static string Name(Item item) => item switch
        {
            Item.Cat => "Кот",
            Item.Bird => "Птица",
            Item.Wax => "Воск",
            Item.CocoaPowder => "Какао-порошок",
            Item.Dough => "Тесто",
            Item.Electricity => "Электричество",
            Item.MythicalCreature => "Мифическое существо",
            Item.Sugar => "Сахар",
            Item.Bubbles => "Пузырьки",
            Item.Person => "Человек",
            Item.Plant => "Растение",
            Item.Paper => "Бумага",
            Item.Glass => "Стекло",
            Item.Fabric => "Ткань",
            Item.Fire => "Огонь",
            Item.Snow => "Снег",
            Item.Metal => "Металл",
            Item.Sparklers => "Бенгальские огни",
            Item.Mandarin => "Мандарин",
            Item.GiftStocking => "Носок для подарков",
            Item.CatCostume => "Новогодний костюм для кота",
            Item.GiftBox => "Подарочная коробка",
            Item.Snowman => "Снеговик",
            Item.Elf => "Новогодний эльф",
            Item.Candle => "Свеча",
            Item.FatherFrostCostume => "Костюм Деда Мороза",
            Item.CandyCane => "Леденец-трость",
            Item.PaperSnowflake => "Снежинка из бумаги",
            Item.Champagne => "Бокал шампанского",
            Item.StringLights => "Гирлянда",
            Item.BullfinchCard => "Открытка со снегирями",
            Item.ChristmasTree => "Новогодняя ёлка",
            Item.Fireworks => "Салют",
            Item.Gingerbread => "Имбирный пряник",
            Item.GingerbreadPerson => "Пряничный человечек",
            Item.Lantern => "Новогодний фонарик",
            Item.FatherFrostHat => "Шапка Деда Мороза",
            Item.FoilTinsel => "Ёлочный дождик",
            Item.MarshmallowCocoa => "Какао с маршмеллоу",
            Item.Wreath => "Рождественский венок",
            Item.TreeStar => "Звезда на ёлку",
            Item.TreeBauble => "Ёлочный шар",
            Item.FatherFrostFigurine => "Фигурка Деда Мороза",
            Item.SnowGlobe => "Снежный шар",
            Item.Tinsel => "Мишура",
            Item.SnowMaidenFigurine => "Фигурка Снегурочки",
            Item.ConfettiPopper => "Хлопушка с конфетти",
            Item.OlivierTartlets => "Оливье в тарталетках",
            Item.TreeBells => "Колокольчики на ёлку",
            Item.ElectricCandles => "Электрические свечки",
            Item.Nutcracker => "Щелкунчик",
            Item.ArtificialSnow => "Искусственный снег",
            Item.FestiveTablecloth => "Праздничная скатерть",
            Item.BullfinchTableware => "Новогодняя посуда со снегирями",
            Item.KrampusFigurine => "Фигурка Крампуса",
            Item.CatCandle => "Свеча-котик",
            Item.LetterToFatherFrost => "Письмо Деду Морозу",
            Item.CatHouse => "Подарочный домик для кота",
            Item.BullfinchOrnament => "Ёлочная игрушка «Снегирь»",
            Item.BirdFeeder => "Зимняя кормушка",
            Item.ChocolateStars => "Шоколадные звёздочки",
            Item.MandarinCake => "Мандариновый кекс",
            Item.CandyCaneCocoa => "Какао с леденцом",
            Item.MandarinSoda => "Мандариновая газировка",
            Item.FizzingCandy => "Шипучие конфеты",
            _ => string.Empty
        };
    }
}
