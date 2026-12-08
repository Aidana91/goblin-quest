using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChatLine
{
    public bool player;
    public string text;
}

public enum BrainPreset { Gate, King }

// «Мозг» монстра на допросе. Игрок печатает ответ, монстр понимает его двумя способами сразу:
//  1) по ключевым словам (быстро и надёжно, ничего не пропускает из очевидного);
//  2) по своей маленькой обученной модели IntentModel (понимает опечатки, склонения и другие слова:
//     «сыыр», «светлейший монарх», «ищу себе обитель»).
// За каждый новый факт (поздоровался как гоблин, назвал любимый суп...) доверие растёт, «ошибки» (слово «человек»
// и т. п.) его снижают. Допрос заканчивается победой при доверии 100 или поражением, если доверие упало до 0
// или кончились реплики.
public class MonsterBrain
{
    public string Name = "Костя";
    public BrainPreset Preset;
    public int Trust;
    public int StartTrust = 30;
    public int TrustToWin = 100;
    public int MaxMessages = 10;
    public int Sent;
    public bool Busy, Finished, Convinced;
    public int LastDelta;
    public float DeltaTime = -100f;
    public List<ChatLine> Log = new List<ChatLine>();
    public List<string> Facts = new List<string>();

    readonly HashSet<string> credited = new HashSet<string>();
    int offlineLine;

    public MonsterBrain(BrainPreset preset) { Preset = preset; }

    string Opening
    {
        get
        {
            if (Preset == BrainPreset.Gate) return StoryScript.GateOpening;
            return StoryScript.KingOpening;
        }
    }

    public int MessagesLeft { get { return Mathf.Max(0, MaxMessages - Sent); } }

    // Начать проверку с нуля.
    public void Open()
    {
        Trust = StartTrust;
        Sent = 0;
        Busy = false;
        Finished = false;
        Convinced = false;
        LastDelta = 0;
        credited.Clear();
        Log.Clear();
        Log.Add(new ChatLine { player = false, text = Opening });
    }

    public void ForceWin()
    {
        if (Finished) return;
        Trust = TrustToWin;
        Finished = true;
        Convinced = true;
        Log.Add(new ChatLine { player = false, text = "(допрос пропущен клавишей F10)" });
    }

    public IEnumerator Say(string playerText)
    {
        if (Finished || Busy || string.IsNullOrWhiteSpace(playerText)) yield break;
        Busy = true;
        playerText = playerText.Trim();
        Log.Add(new ChatLine { player = true, text = playerText });

        // небольшая пауза: монстр «думает»
        yield return new WaitForSeconds(0.5f);

        string reply;
        int delta;
        Answer(playerText, out reply, out delta);

        int newTrust = Mathf.Clamp(Trust + delta, 0, 100);
        delta = newTrust - Trust;

        Sent++;
        LastDelta = delta;
        DeltaTime = Time.time;
        Trust = newTrust;
        Log.Add(new ChatLine { player = false, text = reply });

        if (Trust >= TrustToWin) { Finished = true; Convinced = true; }
        else if (Trust <= 0 || Sent >= MaxMessages) { Finished = true; Convinced = false; }

        Busy = false;
    }

    // ---------- понимание фраз ----------

    const float MlFact = 0.7f;       // модель уверена, что игрок сказал именно это (награда)
    const float MlPenalty = 0.95f;   // штрафы по модели только при очень высокой уверенности

    class Verdict
    {
        public int penalty;
        public string penaltyReply;
        public List<string> facts = new List<string>();
    }

    static string Norm(string s) { return s.ToLowerInvariant().Replace('ё', 'е'); }

    static bool Has(string t, params string[] words)
    {
        foreach (string w in words) if (t.Contains(w)) return true;
        return false;
    }

    static readonly char[] Seps = { ' ', ',', '.', '!', '?', '-', ':', ';', '(', ')', '"', '\'', '\n' };

    // «сыр» как слово: сыр, сыром, сырный, сырок, но не «сырой», «сырость», «сырьё»
    static bool IsCheese(string t)
    {
        foreach (string tok in t.Split(Seps, System.StringSplitOptions.RemoveEmptyEntries))
        {
            if (tok.StartsWith("сыр") && !(tok.StartsWith("сыро") || tok.StartsWith("сырь") || tok.StartsWith("сырц"))) return true;
        }
        return Has(t, "пармезан", "чеддер", "маасдам", "брынз", "гауд", "камамбер", "рокфор", "моцарелл", "эмменталь", "сулугуни", "горгонзол");
    }

    static float P(float[] p, string label) { return IntentModel.P(p, label); }

    Verdict Analyze(string text)
    {
        Verdict v = new Verdict();
        string t = Norm(text);
        float[] p = IntentModel.Predict(text);
        v.penalty = Penalty(t, p, out v.penaltyReply);
        v.facts = Detect(t, p);
        return v;
    }

    // Что игрок «выдал себя»: возвращает штраф (отрицательное число) или 0.
    int Penalty(string t, float[] p, out string reply)
    {
        reply = null;
        if (Preset == BrainPreset.King)
        {
            if (Has(t, "человек", "люди", "людей"))
            { reply = "Человек?! В моём логове?! Стража!.. Ах, ты же гоблин. Но слово это не произноси!"; return -25; }
            if (Has(t, "убью", "побью", "дерусь", "драка", "сражайся", "нападу", "крыса", "крысой", "жирный", "толстый"))
            { reply = "Угрожать королю?! Или обзываться?! Какая дерзость!"; return -20; }
            if (Has(t, "отпусти", "освободи", "верни", "отдай") && !Has(t, "прошу", "пожалуйста", "умоляю", "молю", "будьте добры", "будь добр"))
            { reply = "Приказывать мне?! В моём королевстве приказываю только я!"; return -15; }
            return 0;
        }

        // стражник у входа
        if (Has(t, "человек", "люди", "людей", "принцесс", "выпусти", "впусти меня", "не гоблин", "спасти", "спасу", "освобод", "украсть")
            || P(p, "human_slip") >= MlPenalty)
        { reply = "Что-что?! Гоблины о таком не говорят. Подозрительно!"; return -25; }
        if (Has(t, "люблю солнц", "обожаю солнц", "солнце красив", "солнце тепл", "люблю солнечн")
            || (P(p, "sun_love") >= 0.9f && P(p, "sun_fear") < 0.5f))
        { reply = "Солнце?! Гоблины его боятся. Ты точно наш?"; return -15; }
        return 0;
    }

    // Какие «факты» упомянул игрок: ключевые слова плюс уверенные ответы модели
    List<string> Detect(string t, float[] p)
    {
        List<string> r = new List<string>();
        if (Preset == BrainPreset.King)
        {
            string tt = " " + t + " ";
            if (Has(tt, "величеств", "король", "королев", "ваше ", "высочеств", "повелител", "государ") || P(p, "respect") >= MlFact) r.Add("respect");
            if (IsCheese(t) || P(p, "cheese") >= MlFact) r.Add("cheese");
            if (Has(tt, "подар", " дар ", "дарю", "принес", "угощ", "презент", "гостинц") || P(p, "gift") >= MlFact) r.Add("gift");
            if (Has(tt, " бал ", " бал.", " бал,", " бал!", " бале ", " бала ", " балу ", "танц", "праздн", "приглаш", "вечерин") || P(p, "ball") >= MlFact) r.Add("ball");
            if (Has(tt, "извин", "прости ", "простите", "прощени", "виноват", "сожалею") || P(p, "sorry") >= MlFact) r.Add("sorry");
        }
        else
        {
            string h = t.Replace("домой", " ");
            if (Has(t, "грыз") || P(p, "greet") >= MlFact) r.Add("greet");
            if ((Has(t, "суп", "похлебк", "варево") && Has(t, "гриб")) || Has(t, "грибной суп", "грибного суп", "грибным суп") || P(p, "soup") >= MlFact) r.Add("soup");
            bool sunWords = Has(t, "солнц", "солнечн") && Has(t, "боюсь", "боятся", "боимся", "не люблю", "ненавижу", "прячусь", "избегаю", "страшно", "пугает", "не выношу", "не переношу", "терпеть не могу", "вредно", "обжигает");
            if (sunWords || (P(p, "sun_fear") >= MlFact && P(p, "sun_fear") > P(p, "sun_love"))) r.Add("sun");
            if (Has(h, "ищу дом", "новый дом", "ищу нору", "ищу пещер", "дупло", "найти дом", "ищу жилье", "ищу жилище", "ищу уютн", "хочу жить", "хочу поселиться", "свой дом", "ищу себе дом")
                || (Has(h, "дом", "нору", "нора", "жилье") && Has(h, "ищу", "ищем", "найти", "нужен", "нужна", "хочу"))
                || P(p, "home") >= MlFact) r.Add("home");
        }
        return r;
    }

    // Главная функция: что ответить и сколько доверия добавить или отнять.
    void Answer(string text, out string reply, out int delta)
    {
        offlineLine++;
        Verdict v = Analyze(text);
        if (v.penalty < 0) { delta = v.penalty; reply = v.penaltyReply; return; }

        List<string> fresh = new List<string>();
        foreach (string f in v.facts) if (credited.Add(f)) fresh.Add(f);

        if (fresh.Count > 0)
        {
            delta = 25 * fresh.Count;
            reply = FreshReply(fresh[0]);
            return;
        }
        if (v.facts.Count > 0)
        {
            delta = 2;
            reply = "Это ты уже говорил. Расскажи что-нибудь ещё.";
            return;
        }
        delta = 0;
        reply = HintReply();
    }

    // Для проверок: какие факты и штрафы видит мозг в этой фразе (ничего не меняет).
    public string Explain(string text)
    {
        Verdict v = Analyze(text);
        return "penalty=" + v.penalty + " facts=[" + string.Join(",", v.facts.ToArray()) + "]";
    }

    string Pick(params string[] variants) { return variants[offlineLine % variants.Length]; }

    string FreshReply(string fact)
    {
        if (Preset == BrainPreset.King)
        {
            switch (fact)
            {
                case "respect": return Pick("Ваше Величество... Ммм, мне нравится, как это звучит! А чем ты порадуешь короля?", "Приятно слышать! Вот это правильное обращение. А что ты принёс?");
                case "cheese": return Pick("Сыр?! Ты сказал «сыр»?! Мои усы дрожат! Говори ещё!", "Сыр... Мой любимый, с дырочками... А что ещё ты хочешь сказать?");
                case "gift": return Pick("Подарок для короля! Давно такого не слышал. Что-нибудь ещё?", "Угощение для меня? Хм, не такой уж ты и плохой гоблин.");
                case "ball": return Pick("Бал?! Меня на бал никогда не звали... Продолжай, продолжай!", "Праздник с танцами? Ох, мой хвост уже сам притоптывает!");
                default: return Pick("Извинения? От гоблина? Редкость. Ценю. Что скажешь ещё?", "Сожалеешь? Хм, король это ценит. Продолжай.");
            }
        }
        if (Preset == BrainPreset.Gate)
        {
            switch (fact)
            {
                case "greet": return Pick("Грыз-грыз! Так здороваются только свои. А какой суп ты любишь?", "Грыз! Давно не слышал родного слова. А чем ты питаешься?");
                case "soup": return Pick("Грибной суп, верно! А солнце ты как, любишь?", "Суп из грибов, ага! Свой, значит. А как тебе солнышко?");
                case "sun": return Pick("Правильно, от солнца одни веснушки! А что ты ищешь в нашей пещере?", "Верно, солнце не для гоблинов! Зачем пришёл в пещеру?");
                default: return Pick("Дом - это святое. Расскажи ещё что-нибудь по-гоблински.", "Все мы ищем дом. Скажи ещё что-нибудь гоблинское.");
            }
        }
        return "Хм... Ну ладно. Расскажи ещё что-нибудь.";
    }

    // Наводящий вопрос про ещё не названный факт
    string HintReply()
    {
        string[] order = Preset == BrainPreset.King
            ? new[] { "respect", "cheese", "gift", "ball", "sorry" }
            : new[] { "greet", "soup", "sun", "home" };
        foreach (string f in order)
        {
            if (credited.Contains(f)) continue;
            if (Preset == BrainPreset.King)
            {
                switch (f)
                {
                    case "respect": return Pick("Хм... А как положено обращаться к королю?", "Что-то ты невежлив. Как нужно обращаться к королю?");
                    case "cheese": return Pick("Хм... А что я люблю больше всего на свете? Подумай про еду.", "Чем пахнет в моём королевстве? Подумай!");
                    case "gift": return Pick("Хм... Ты что, с пустыми руками? А подарок для короля?", "В гости без подарка не ходят, не так ли?");
                    case "ball": return Pick("Хм... Королю скучно на троне. Чем бы его развеселить? Слышал про праздники?", "Ходят слухи о королевском бале. Что ты о нём думаешь?");
                    default: return Pick("Хм... А ты не хочешь извиниться за беспокойство?", "Врываться в чужое логово невежливо, не так ли?");
                }
            }
            if (Preset == BrainPreset.Gate)
            {
                switch (f)
                {
                    case "greet": return Pick("Хм... А как гоблины здороваются, а?", "Кости скрипят от сомнений. Как здороваются гоблины?");
                    case "soup": return Pick("Хм... А какой суп у вас, у гоблинов, самый любимый?", "Чем гоблины обедают, а? Расскажи про еду.");
                    case "sun": return Pick("Хм... А как ты относишься к солнцу?", "А что ты думаешь о солнышке, гоблин?");
                    default: return Pick("Хм... А что ты ищешь в нашей пещере?", "Зачем гоблин пришёл в чужую пещеру?");
                }
            }
        }
        return "Хм... Ну ладно. Расскажи ещё что-нибудь.";
    }
}
