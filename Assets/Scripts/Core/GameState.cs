using System.Collections.Generic;

// Всё, что игра помнит о прохождении: предметы, куски ключа, флаги сюжета.
public static class GameState
{
    public const int FragmentsNeeded = 3;

    public static int Fragments;
    static readonly Dictionary<string, int> items = new Dictionary<string, int>();
    static readonly HashSet<string> flags = new HashSet<string>();

    public static void Reset()
    {
        Fragments = 0;
        items.Clear();
        flags.Clear();
    }

    public static void AddItem(string id)
    {
        int n;
        items.TryGetValue(id, out n);
        items[id] = n + 1;
    }

    public static int Count(string id)
    {
        int n;
        items.TryGetValue(id, out n);
        return n;
    }

    public static bool Has(string flag) { return flags.Contains(flag); }
    public static void Set(string flag) { flags.Add(flag); }
    public static bool AllFragments { get { return Fragments >= FragmentsNeeded; } }

    // Что герой знает о гоблинах (по Разговорнику): подсказка на первом допросе.
    public static List<string> GateFacts()
    {
        List<string> f = new List<string>();
        if (Has("phrasebook"))
        {
            f.Add("Гоблины здороваются словом «Грыз!»");
            f.Add("Обожают суп из пещерных грибов");
            f.Add("Боятся солнца");
            f.Add("Вечно ищут новый дом: нору, пещеру, дупло");
            f.Add("Никогда не говорят слово «человек»");
        }
        else f.Add("(Разговорник не найден, придётся импровизировать)");
        return f;
    }

    // Что можно сказать Крысиному королю: подсказки на третьем допросе (нужно угодить в трёх пунктах).
    public static List<string> KingFacts()
    {
        List<string> f = new List<string>();
        f.Add("Король любит почёт: назови его «Ваше Величество»");
        int cheese = Count("cheese");
        f.Add(cheese > 0 ? "Ты принёс сыр (" + cheese + "): король обожает сыр" : "Король обожает сыр (ты его не нашёл)");
        f.Add("Поднеси ему подарок или угощение");
        f.Add("Он ни разу не был на балу: пригласи его");
        f.Add("Извинись, что вошёл без спроса");
        f.Add("Не командуй, не угрожай и не говори «человек»");
        return f;
    }
}
