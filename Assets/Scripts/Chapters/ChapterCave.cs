using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Глава 1: Пещера монстров.
// Допрос у входа, помощь монстрам (у каждого свой ключ), ужин, «туалет», комната Шуши,
// шёпот с принцессой, праздник-сюрприз, догонялки и побег.
public class ChapterCave : Chapter
{
    public override string MusicId { get { return "cave"; } }
    public override string[] Prewarm { get { return new[] { "escape" }; } }

    // ---------- места действия (мировые координаты, метры) ----------

    static readonly Vector3 TableC = new Vector3(76f, 0f, 61.5f);          // праздничный стол в большом зале
    static readonly Vector3 SeatKostya = new Vector3(73.2f, 0f, 59.5f);
    static readonly Vector3 SeatSlime = new Vector3(78.8f, 0f, 59.5f);
    static readonly Vector3 SeatBat = new Vector3(78.8f, 0f, 64f);
    static readonly Vector3 SeatHero = new Vector3(73.2f, 0f, 63.5f);
    static readonly Vector3 PosterPos = new Vector3(34.5f, 3f, 110.85f);    // постер в комнате Кости
    static readonly Vector3 WcPos = new Vector3(52.5f, 0f, 94.5f);          // туалет в конце коридора
    static readonly Vector3 HallSpot = new Vector3(66f, 0f, 92f);           // коридор у северного тоннеля
    static readonly Vector3 TunnelTop = new Vector3(66f, 0f, 83f);          // верх северного тоннеля

    // камеры кат-сцен: откуда и куда смотрим
    static readonly Vector3 DinnerCam = new Vector3(58f, 4.2f, 49f);
    static readonly Vector3 DinnerLook = new Vector3(76f, 1.3f, 61.5f);
    static readonly Vector3 PartyCam = new Vector3(52f, 4.6f, 50f);
    static readonly Vector3 PartyLook = new Vector3(76f, 1.8f, 63f);
    static readonly Vector3 SouthCam = new Vector3(72f, 4.2f, 58f);
    static readonly Vector3 SouthLook = new Vector3(60f, 2f, 42f);
    static readonly Vector3 WhisperCam = new Vector3(60f, 2.3f, 95.5f);
    static readonly Vector3 WhisperLook = new Vector3(66f, 1.3f, 100.6f);
    static readonly Vector3 FinalCam = new Vector3(66f, 4.4f, 51f);
    static readonly Vector3 FinalLook = new Vector3(76f, 1.5f, 62f);

    MapGrid map;
    LightCuller culler;
    Monster kostya, slime, bat, dragon;
    GameObject bars, door, princessObj;
    GameObject slimeKey, skelKey, shushaKey, posterTag;
    GameObject dinnerTable, cake, gift, partyGarlands, partyBalloons, banner;
    HumanoidRig princessRig;
    Companion comp;
    readonly List<Transform> bellBodies = new List<Transform>();
    bool gatePassed, kostyaInHub, slimeHunt, slimeBack, cellOpen;
    int bellNext;

    // ---------- построение мира ----------

    protected override void Build()
    {
        Lighting(new Color(0.2f, 0.18f, 0.25f), true, new Color(0.03f, 0.02f, 0.05f), 0.012f);
        MakeFollowCamera(new Color(0.02f, 0.015f, 0.03f), 6f, 6f);

        map = MapGrid.Parse(Maps.Cave);
        Material wall = Mats.Textured(Tex.Noise(128, new Color(0.17f, 0.15f, 0.17f), new Color(0.38f, 0.33f, 0.31f), 5, 21), Color.white, new Vector2(1f, 1f), 0.05f);
        Material floor = Mats.Textured(Tex.Noise(128, new Color(0.2f, 0.17f, 0.15f), new Color(0.36f, 0.31f, 0.26f), 6, 22), Color.white, new Vector2(1f, 1f), 0.05f);
        Material ceil = Mats.Textured(Tex.Noise(64, new Color(0.1f, 0.09f, 0.11f), new Color(0.22f, 0.2f, 0.23f), 4, 23), Color.white, new Vector2(1f, 1f), 0.02f);
        map.Build(transform, true, wall, floor, ceil);

        foreach (Vector3 p in map.Find('T')) Props.Torch(transform, p);
        CaveDecor.Build(transform, map, 21, false, new[] { PosterPos, WcPos, map.First('P') }, 3.5f);
        Props.Campfire(transform, map.First('f'));

        // решётка у входа
        List<Vector3> bpos = map.Find('B');
        Vector3 bc = (bpos[0] + bpos[1]) * 0.5f;
        bars = Props.Bars(transform, bc, 6f, 5f, Mats.Make(new Color(0.2f, 0.2f, 0.24f), 0.5f));

        // монстры
        kostya = Monster.Create(Monster.Kind.Skeleton, transform, map.First('G'), 180f);
        slime = Monster.Create(Monster.Kind.Slime, transform, map.First('M'), 90f);
        bat = Monster.Create(Monster.Kind.Bat, transform, map.First('A'), -90f);
        NameTags.Add(kostya.transform, "Костя", 3.0f, new Color(0.9f, 0.95f, 1f));
        NameTags.Add(slime.transform, "Бульк", 2.2f, new Color(0.6f, 1f, 0.6f));
        NameTags.Add(bat.transform, "Шуша", 3.6f, new Color(0.85f, 0.7f, 1f));
        Props.Cauldron(transform, map.First('M') + new Vector3(2.6f, 0f, 0f));

        // золотой ключ Булька торчит у него на спине (пока слизь не знает)
        slimeKey = CaveKit.KeyOnBack(slime.transform, new Vector3(0f, 0.85f, -0.68f));
        slimeKey.SetActive(false);

        BuildQuestItems();
        BuildSkeletonRoom();
        BuildHall();
        BuildCell();
        BuildParty();

        MakeHero(map.First('S'), 0f, true);

        // принцесса держит героя за руку, когда её выпустят
        comp = princessObj.AddComponent<Companion>();
        comp.hero = Hero.transform;
        comp.heroRig = Hero.rig;
        comp.rig = princessRig;
        comp.map = map;
        comp.enabled = false;

        G.ui.Hud = true;
        G.ui.ShowFragments = true;
        culler = gameObject.AddComponent<LightCuller>();
        culler.Collect(transform, 38f);
    }

    void BuildQuestItems()
    {
        // грибы для Булька (западный грот)
        foreach (Vector3 p in map.Find('m'))
        {
            GameObject m = Props.GlowMushroom(transform, p, new Color(0.45f, 1f, 0.75f), 1.5f, true);
            GameObject target = m;
            Hotspot.Add(m, "собрать гриб", () => Collect("mushroom", target, "Грибы"), 2.8f, () => GameState.Has("q_Slime"));
        }

        // кости Кости: две в зале, одна в его комнате
        foreach (Vector3 p in map.Find('b'))
        {
            GameObject b = Props.Bone(transform, p, Random.Range(0f, 180f));
            GameObject target = b;
            Hotspot.Add(b, "поднять кость", () => Collect("bone", target, "Кости"), 2.8f, () => GameState.Has("q_Skeleton"));
        }

        // колокольчики Шуши (восточный грот): 1 малый, 2 средний, 3 большой
        Color[] tints = { new Color(0.75f, 0.9f, 1f), new Color(1f, 0.85f, 0.35f), new Color(0.95f, 0.55f, 0.25f) };
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = map.First((char)('1' + i));
            GameObject bell = Props.Bell(transform, p, i, tints[i]);
            bellBodies.Add(bell.transform.Find("BellBody"));
            int idx = i;
            Hotspot.Add(bell, "позвонить в колокольчик", () => RingBell(idx), 2.8f, () => GameState.Has("q_Bat") && !GameState.Has("bells_done"));
        }

        // поговорить с монстрами (пока они не сели за стол)
        Hotspot.Add(slime.gameObject, "поговорить с Бульком", () => G.Flow(TalkSlime()), 3.6f,
            () => gatePassed && !slimeHunt && !GameState.Has("dinner_started"));
        Hotspot.Add(slime.gameObject, "схватить ключ", () => G.Flow(GrabSlimeKey()), 3.2f, () => slimeHunt && slimeBack);
        Hotspot.Add(slime.gameObject, "ключ на спине (Бульк смотрит!)",
            () => G.Toast("Бульк смотрит на тебя! Подожди, пока он отвернётся."), 3.2f, () => slimeHunt && !slimeBack);
        Hotspot.Add(bat.gameObject, "поговорить с Шушей", () => G.Flow(TalkBat()), 3.6f,
            () => gatePassed && !GameState.Has("dinner_started"));
        Hotspot.Add(kostya.gameObject, "поговорить с Костей", () => G.Flow(TalkKostya()), 3.6f,
            () => kostyaInHub && !GameState.Has("dinner_started"));
    }

    // Комната Кости: рок-постер, стол с запасным ключом, усилители, барабаны, гитары, кровать
    void BuildSkeletonRoom()
    {
        GameObject poster = CaveKit.Poster(transform, PosterPos, 180f);
        posterTag = new GameObject("PosterTag");
        posterTag.transform.SetParent(poster.transform, false);
        posterTag.transform.localPosition = new Vector3(0f, -1.85f, 0.1f);
        NameTags.Add(posterTag.transform, "РЖАВЫЕ ЧЕРЕПА", 0f, new Color(1f, 0.95f, 0.8f));
        posterTag.SetActive(false);   // подпись видна только вблизи (не просвечивает сквозь стены)
        Hotspot.Add(poster, "рассмотреть постер",
            () => G.Toast("Постер группы «Ржавые Черепа». Внизу от руки: «Лучшему фанату Косте»."), 4.2f, () => gatePassed);

        Vector3 kp = map.First('k');
        CaveKit.Table(transform, kp, new Vector3(2.6f, 0f, 1.5f));
        skelKey = CaveKit.Key(transform, kp + new Vector3(0f, 1.0f, 0f), 1.1f, true);
        Hotspot.Add(skelKey, "взять запасной ключ Кости", () => TakeSkeletonKey(), 2.8f,
            () => GameState.Has("q_Skeleton") && !GameState.Has("key_Skeleton"));

        CaveKit.Amp(transform, new Vector3(30.8f, 0f, 109.6f), 180f);
        CaveKit.Amp(transform, new Vector3(38.2f, 0f, 109.6f), 180f);
        CaveKit.Drums(transform, new Vector3(41f, 0f, 98f), 180f);
        CaveKit.Guitar(transform, new Vector3(22.6f, 0f, 101f), 90f, new Color(0.8f, 0.1f, 0.15f));
        CaveKit.Guitar(transform, new Vector3(22.8f, 0f, 103.4f), 90f, new Color(0.15f, 0.35f, 0.85f));
        CaveKit.Bed(transform, new Vector3(31f, 0f, 92.5f), 0f);
    }

    // Коридор у камеры: туалет слева (запад), комната Шуши справа (восток)
    void BuildHall()
    {
        Material wood = Mats.Make(new Color(0.35f, 0.22f, 0.12f), 0.2f);
        GameObject wc = Prims.Cube(transform, "WcDoor", new Vector3(51.1f, 1.5f, WcPos.z), new Vector3(0.14f, 3f, 2f), wood);
        CaveKit.Sign(transform, new Vector3(51.2f, 3.55f, WcPos.z), 90f, "ТУАЛЕТ", new Color(0.2f, 0.5f, 0.9f), 1.5f);
        Hotspot.Add(wc, "зайти в туалет", () => G.Flow(UseWc()), 3.4f, () => GameState.Has("dinner_done"));

        // комната Шуши, вход справа от развилки
        CaveKit.Sign(transform, new Vector3(91.5f, 4.6f, 94.5f), 270f, "КОМНАТА ШУШИ", new Color(0.55f, 0.35f, 0.85f), 3.4f);
        Vector3 keyPos = map.First('Y');
        CaveKit.ShinyHoard(transform, new Vector3(93f, 0f, 84f), new Vector3(117f, 0f, 108f), keyPos, 77);
        shushaKey = CaveKit.Key(transform, new Vector3(keyPos.x, 0.12f, keyPos.z), 1.0f, true);
        Hotspot.Add(shushaKey, "взять ключ Шуши", () => G.Flow(TakeShushaKey()), 2.8f,
            () => GameState.Has("dinner_done") && !GameState.Has("key_Shusha"));
    }

    void BuildCell()
    {
        // дверь камеры (две клетки шириной)
        List<Vector3> d = map.Find('D');
        Vector3 dc = (d[0] + d[1]) * 0.5f;
        door = Props.Bars(transform, dc, 6f, 5f, Mats.Make(new Color(0.32f, 0.2f, 0.1f), 0.2f));
        Prims.Cube(door.transform, "Lock", new Vector3(0f, 2.2f, -0.25f), new Vector3(0.7f, 0.8f, 0.3f), Mats.Make(new Color(1f, 0.85f, 0.25f), 0.7f, 0.6f));
        Prims.PointLight(door.transform, new Vector3(0f, 2.2f, -1.5f), new Color(1f, 0.85f, 0.4f), 1f, 6f);

        Hotspot.Add(door, "шепнуть принцессе", () => G.Flow(WhisperScene()), 4.2f,
            () => GameState.AllFragments && !GameState.Has("whispered"));
        Hotspot.Add(door, "осмотреть дверь",
            () => G.Toast("Дверь заперта. Нужны три ключа монстров: " + GameState.Fragments + "/3"), 4.2f, () => !GameState.AllFragments);
        Hotspot.Add(door, "осмотреть дверь",
            () => G.Toast("Рано. Сначала нужно отвлечь монстров: они сидят в большом зале."), 4.2f,
            () => GameState.Has("whispered") && !GameState.Has("party_agree"));
        Hotspot.Add(door, "открыть камеру тремя ключами", () => G.Flow(OpenCell()), 4.2f,
            () => GameState.Has("party_agree") && !cellOpen);

        // принцесса
        princessObj = new GameObject("Princess");
        princessObj.transform.SetParent(transform, false);
        princessObj.transform.position = map.First('P');
        princessObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        princessRig = Characters.Princess(princessObj.transform);
        NameTags.Add(princessObj.transform, "Принцесса", 2.4f, new Color(1f, 0.7f, 0.85f));
    }

    // Всё для праздника заготовлено заранее и спрятано: сцена просто включает вещи по очереди
    void BuildParty()
    {
        dinnerTable = CaveKit.DinnerTable(transform, TableC, 8f, 3.2f);
        dinnerTable.SetActive(false);

        cake = CaveKit.Cake(transform, TableC + new Vector3(0f, 0.96f, 0.6f));
        cake.SetActive(false);

        gift = CaveKit.GiftBox(transform, TableC, 0.9f, new Color(0.85f, 0.2f, 0.3f));
        gift.SetActive(false);

        Color[] cols =
        {
            new Color(1f, 0.3f, 0.35f), new Color(1f, 0.85f, 0.25f), new Color(0.3f, 0.7f, 1f),
            new Color(0.4f, 0.9f, 0.45f), new Color(1f, 0.5f, 0.8f)
        };

        partyGarlands = new GameObject("PartyGarlands");
        partyGarlands.transform.SetParent(transform, false);
        CaveKit.Garland(partyGarlands.transform, new Vector3(41f, 5.5f, 50f), new Vector3(91f, 5.5f, 50f), 0.9f, 14, cols);
        CaveKit.Garland(partyGarlands.transform, new Vector3(41f, 5.6f, 72f), new Vector3(91f, 5.6f, 72f), 0.9f, 14, cols);
        CaveKit.Garland(partyGarlands.transform, new Vector3(60f, 5.5f, 44f), new Vector3(60f, 5.5f, 79f), 0.8f, 9, cols);
        CaveKit.Garland(partyGarlands.transform, new Vector3(88f, 5.5f, 44f), new Vector3(88f, 5.5f, 79f), 0.8f, 9, cols);
        partyGarlands.SetActive(false);

        partyBalloons = new GameObject("PartyBalloons");
        partyBalloons.transform.SetParent(transform, false);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI * 2f / 12f;
            float r = 6.5f + (i % 3) * 1.2f;
            Vector3 p = TableC + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            CaveKit.Balloon(partyBalloons.transform, p, cols[i % cols.Length], 1.6f + (i % 4) * 0.35f);
        }
        partyBalloons.SetActive(false);

        // баннер над столом
        banner = new GameObject("BannerRoot");
        banner.transform.SetParent(transform, false);
        Vector3 bp = new Vector3(76f, 4.3f, 70f);
        Material cloth = Mats.Make(new Color(0.75f, 0.12f, 0.2f), 0.2f, 0.25f);
        Material trim = Mats.Make(new Color(1f, 0.82f, 0.25f), 0.6f, 0.5f);
        Prims.Cube(banner.transform, "Cloth", bp, new Vector3(9f, 1.0f, 0.06f), cloth);
        Prims.Cube(banner.transform, "TrimT", bp + new Vector3(0f, 0.55f, 0f), new Vector3(9.2f, 0.1f, 0.08f), trim);
        Prims.Cube(banner.transform, "TrimB", bp - new Vector3(0f, 0.55f, 0f), new Vector3(9.2f, 0.1f, 0.08f), trim);
        Material rope = Mats.Make(new Color(0.25f, 0.2f, 0.15f), 0.1f);
        Prims.Rope(banner.transform, new Vector3(71.8f, 6f, 70f), new Vector3(71.8f, 4.8f, 70f), 0.05f, rope);
        Prims.Rope(banner.transform, new Vector3(80.2f, 6f, 70f), new Vector3(80.2f, 4.8f, 70f), 0.05f, rope);
        GameObject tag = new GameObject("BannerTag");
        tag.transform.SetParent(banner.transform, false);
        tag.transform.position = bp;
        NameTags.Add(tag.transform, "С ПРИХОДОМ, ГОБЛИН!", 0f, new Color(1f, 0.92f, 0.5f));
        banner.SetActive(false);

        // Дракоша придёт позже, с подарком
        dragon = Monster.Create(Monster.Kind.Dragon, transform, new Vector3(60f, 0f, 34f), 0f);
        NameTags.Add(dragon.transform, "Дракоша", 4.8f, new Color(1f, 0.7f, 0.4f));
        dragon.gameObject.SetActive(false);
    }

    void Update()
    {
        if (posterTag == null || Hero == null) return;
        bool near = Util.FlatDist(Hero.transform.position, PosterPos) < 14f;
        if (posterTag.activeSelf != near) posterTag.SetActive(near);
    }

    // ---------- задания ----------

    void Collect(string item, GameObject obj, string label)
    {
        Sfx.Pickup();
        GameState.AddItem(item);
        if (obj != null) Destroy(obj);
        G.Toast(label + ": " + Mathf.Min(3, GameState.Count(item)) + "/3");
        Refresh();
    }

    void RingBell(int i)
    {
        Sfx.Bell(i);
        if (i < bellBodies.Count && bellBodies[i] != null) StartCoroutine(Util.Swing(bellBodies[i], 25f, 1.1f));
        if (i == bellNext)
        {
            bellNext++;
            if (bellNext >= 3)
            {
                GameState.Set("bells_done");
                G.Toast("Колокольчики звонят к ужину! Вернись к Шуше.");
                Refresh();
            }
            else G.Toast("Верно! Дальше: " + (bellNext == 1 ? "средний" : "большой"));
        }
        else
        {
            Sfx.Wrong();
            bellNext = (i == 0) ? 1 : 0;
            G.Toast("Не по порядку! Начни с малого, потом средний и большой.");
        }
    }

    void GiveKey(string whose)
    {
        GameState.Fragments++;
        Sfx.Success();
        G.Toast("Ключ " + whose + ": " + GameState.Fragments + "/" + GameState.FragmentsNeeded);
    }

    bool FriendsDone()
    {
        return GameState.Has("key_Slime") && GameState.Has("done_Skeleton") && GameState.Has("key_Skeleton");
    }

    // ---------- Бульк ----------

    IEnumerator TalkSlime()
    {
        yield return Util.Face(slime.transform, Hero.transform.position, 0.4f);
        if (!GameState.Has("q_Slime"))
        {
            yield return G.Say(StoryScript.Intro(QuestNpc.Slime));
            GameState.Set("q_Slime");
        }
        else if (GameState.Has("key_Slime")) yield return G.Say(StoryScript.Chat(QuestNpc.Slime));
        else if (GameState.Count("mushroom") >= 3)
        {
            // Бульк теряет ключ, а герой замечает его у слизи на спине
            if (slimeKey != null) slimeKey.SetActive(true);
            culler.Collect(transform, 38f);
            yield return G.Say(StoryScript.Get(StoryId.SlimeMushrooms));
            slimeHunt = true;
            StartCoroutine(SlimeCycle());
        }
        else yield return G.Say(StoryScript.Remind(QuestNpc.Slime));
        Refresh();
    }

    // Бульк то отворачивается к котлу (спиной к герою, ключ виден), то оглядывается
    IEnumerator SlimeCycle()
    {
        bool backPhase = true;
        float t = 0f, phaseLen = 4f;
        while (slimeHunt)
        {
            if (G.busy || G.Frozen) { yield return null; continue; }
            t += Time.deltaTime;
            Vector3 away = Util.Flat(slime.transform.position - Hero.transform.position);
            if (away.sqrMagnitude > 0.01f)
            {
                if (backPhase)
                {
                    slime.transform.rotation = Quaternion.Slerp(slime.transform.rotation, Quaternion.LookRotation(away), 3f * Time.deltaTime);
                    slimeBack = Vector3.Angle(slime.transform.forward, away) < 45f;
                }
                else
                {
                    slimeBack = false;
                    slime.transform.rotation = Quaternion.Slerp(slime.transform.rotation, Quaternion.LookRotation(-away), 7f * Time.deltaTime);
                }
            }
            if (t >= phaseLen)
            {
                t = 0f;
                backPhase = !backPhase;
                if (!backPhase) slimeBack = false;
                phaseLen = backPhase ? Random.Range(5f, 7f) : Random.Range(2.2f, 3.2f);
            }
            yield return null;
        }
        slimeBack = false;
    }

    IEnumerator GrabSlimeKey()
    {
        slimeHunt = false;
        slimeBack = false;
        GameState.Set("key_Slime");
        if (slimeKey != null) Destroy(slimeKey);
        GiveKey("Булька");
        yield return Util.Face(slime.transform, Hero.transform.position, 0.4f);
        yield return G.Say(StoryScript.Get(StoryId.SlimeKeyGrab));
        Refresh();
    }

    // ---------- Костя ----------

    IEnumerator TalkKostya()
    {
        yield return Util.Face(kostya.transform, Hero.transform.position, 0.4f);
        if (!GameState.Has("q_Skeleton"))
        {
            yield return G.Say(StoryScript.Intro(QuestNpc.Skeleton));
            GameState.Set("q_Skeleton");
        }
        else if (GameState.Has("done_Skeleton")) yield return G.Say(StoryScript.Chat(QuestNpc.Skeleton));
        else if (GameState.Count("bone") >= 3)
        {
            GameState.Set("done_Skeleton");
            yield return G.Say(StoryScript.Get(GameState.Has("key_Skeleton") ? StoryId.SkeletonDoneKey : StoryId.SkeletonDoneNoKey));
        }
        else yield return G.Say(StoryScript.Remind(QuestNpc.Skeleton));
        Refresh();
    }

    void TakeSkeletonKey()
    {
        GameState.Set("key_Skeleton");
        if (skelKey != null) Destroy(skelKey);
        GiveKey("Кости");
        Refresh();
    }

    // ---------- Шуша ----------

    IEnumerator TalkBat()
    {
        yield return Util.Face(bat.transform, Hero.transform.position, 0.4f);
        if (!GameState.Has("q_Bat"))
        {
            if (!FriendsDone()) yield return G.Say(StoryScript.Get(StoryId.BatLocked));
            else
            {
                yield return G.Say(StoryScript.Intro(QuestNpc.Bat));
                GameState.Set("q_Bat");
            }
        }
        else if (GameState.Has("bells_done"))
        {
            yield return G.Say(StoryScript.Get(StoryId.BatDone));
            GameState.Set("done_Bat");
            yield return DinnerScene();
            yield break;
        }
        else yield return G.Say(StoryScript.Remind(QuestNpc.Bat));
        Refresh();
    }

    IEnumerator UseWc()
    {
        if (!GameState.Has("wc_used"))
        {
            GameState.Set("wc_used");
            yield return G.Say(StoryScript.Get(StoryId.WcJoke));
            Refresh();
        }
        else G.Toast("Руки вымыты. Пора заняться делом: комната Шуши справа.");
    }

    IEnumerator TakeShushaKey()
    {
        GameState.Set("key_Shusha");
        if (shushaKey != null) Destroy(shushaKey);
        GiveKey("Шуши");
        yield return G.Say(StoryScript.Get(StoryId.ShushaKey));
        Refresh();
    }

    // ---------- цель на экране ----------

    void Refresh()
    {
        if (!gatePassed)
        {
            G.ui.Objective = "Убеди стражника Костю, что ты гоблин: подойди к нему.";
            return;
        }
        if (GameState.Has("party_agree"))
        {
            G.ui.Objective = cellOpen
                ? "Веди принцессу к праздничному столу. Держитесь за руки!"
                : "Монстры согласились! Открой камеру тремя ключами (северный тоннель) и приведи принцессу.";
            return;
        }
        if (GameState.Has("whispered")) { G.ui.Objective = "Придумай, как отвлечь монстров."; return; }
        if (GameState.AllFragments)
        {
            G.ui.Objective = "Все три ключа у тебя! Иди к камере принцессы (северный тоннель, дверь с замком) и шепни ей.";
            return;
        }
        if (GameState.Has("dinner_done"))
        {
            G.ui.Objective = "Ты «в туалете». Найди ключ Шуши среди блестяшек: правая дверь в северном тоннеле, комната Шуши.";
            return;
        }
        if (GameState.Has("dinner_started")) { G.ui.Objective = ""; return; }

        if (FriendsDone())
        {
            G.ui.Objective = !GameState.Has("q_Bat") ? "Ключи Булька и Кости у тебя. Поговори с Шушей (летучая мышь)."
                : GameState.Has("bells_done") ? "Вернись к Шуше: она объявит ужин."
                : "Звони в колокольчики Шуши: малый, средний, большой (восточный грот).";
            return;
        }

        string s = "Помоги монстрам и найди их ключи:\n";
        if (GameState.Has("key_Slime")) s += "[x] Бульк: ключ у тебя\n";
        else if (!GameState.Has("q_Slime")) s += "[ ] Поговори с Бульком (слизь у котла)\n";
        else if (GameState.Count("mushroom") < 3) s += "[ ] Грибы для Булька: " + GameState.Count("mushroom") + "/3 (западный грот)\n";
        else if (!slimeHunt) s += "[ ] Отнеси грибы Бульку\n";
        else s += "[ ] У Булька на спине блестит ключ: хватай, пока он не смотрит!\n";

        if (GameState.Has("done_Skeleton") && GameState.Has("key_Skeleton")) s += "[x] Костя: готово, ключ у тебя";
        else if (!GameState.Has("q_Skeleton")) s += "[ ] Поговори с Костей (скелет)";
        else
        {
            if (!GameState.Has("done_Skeleton"))
                s += GameState.Count("bone") < 3 ? "[ ] Кости Кости: " + GameState.Count("bone") + "/3 (две в зале, одна в его комнате)\n" : "[ ] Верни кости Косте\n";
            if (!GameState.Has("key_Skeleton")) s += "[ ] Запасной ключ Кости: в его комнате, на столе у постера";
        }
        G.ui.Objective = s.TrimEnd('\n');
    }

    // ---------- сюжет ----------

    public override IEnumerator Run()
    {
        Refresh();
        yield return ShowBanner("Пещера монстров", "У входа стоит скелет-стражник", 2.4f);
        yield return G.Say(StoryScript.Get(StoryId.GateIntro));

        while (Util.FlatDist(Hero.transform.position, kostya.transform.position) > 6.5f) yield return null;

        yield return Util.Face(kostya.transform, Hero.transform.position, 0.5f);
        MonsterBrain gate = new MonsterBrain(BrainPreset.Gate);
        gate.Name = "Костя";
        gate.Facts = GameState.GateFacts();
        yield return G.Interrogate(gate, "Допрос у входа в пещеру", StoryScript.Get(StoryId.GateWin), StoryScript.Get(StoryId.GateLose));

        // решётка поднимается, Костя уходит в зал
        gatePassed = true;
        Sfx.Door();
        if (bars != null) yield return Util.Slide(bars.transform, Vector3.up * 5.6f, 1.6f);
        if (bars != null) Destroy(bars);
        Refresh();
        StartCoroutine(KostyaToHub());
        G.Toast("Путь свободен! Поговори с монстрами в зале.");

        // ждём, пока герой приведёт принцессу к празднику
        while (!cellOpen || G.busy || Util.FlatDist(Hero.transform.position, TableC) > 9f || Util.FlatDist(princessObj.transform.position, TableC) > 11f)
            yield return null;
        yield return FinalScene();
    }

    IEnumerator KostyaToHub()
    {
        Vector3 g = map.First('G');
        Vector3 k = map.First('K');
        Vector3[] path = { new Vector3(g.x, 0f, g.z + 3f), new Vector3(g.x, 0f, k.z - 4f), k };
        yield return Util.Walk(kostya.transform, path, 4.6f, kostya, null);
        kostyaInHub = true;
        Refresh();
    }

    // Кто в кадре во время реплик
    Dictionary<string, Subject> Who()
    {
        Dictionary<string, Subject> d = new Dictionary<string, Subject>();
        d["Костя"] = Subj(kostya.transform, 1.5f, 3.4f);
        d["Бульк"] = Subj(slime.transform, 0.9f, 3.0f);
        d["Шуша"] = Subj(bat.transform, 1.9f, 3.2f);
        d["Герой"] = Subj(Hero.transform, 1.5f, 2.8f);
        d["Принцесса"] = Subj(princessObj.transform, 1.5f, 2.6f);
        if (dragon != null) d["Дракоша"] = Subj(dragon.transform, 2.4f, 6.5f, 2f, 0.6f);
        return d;
    }

    static void Seat(Monster m, Vector3 pos, float yaw)
    {
        m.SetMoving(false);
        m.transform.position = pos;
        m.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    // Показать спрятанную вещь с хлопком и небольшой паузой
    IEnumerator Reveal(GameObject go, float wait)
    {
        go.SetActive(true);
        culler.Collect(transform, 38f);
        Sfx.Spawn();
        yield return new WaitForSeconds(wait);
    }

    // ---------- ужин ----------

    IEnumerator DinnerScene()
    {
        GameState.Set("dinner_started");
        G.ui.Objective = "";
        G.freeze++;
        CinemaOn();
        yield return G.ui.FadeTo(1f, 0.6f);

        dinnerTable.SetActive(true);
        culler.Collect(transform, 38f);
        Seat(kostya, SeatKostya, 90f);
        Seat(slime, SeatSlime, 270f);
        Seat(bat, SeatBat, 270f);
        Hero.Teleport(SeatHero);
        Hero.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        Cam.Cut(DinnerCam, DinnerLook);
        yield return G.ui.FadeTo(0f, 0.6f);

        yield return CineSay(StoryScript.Get(StoryId.Dinner), Who(), DinnerCam, DinnerLook);

        // герой «идёт в туалет»: оказывается у начала северного тоннеля
        yield return G.ui.FadeTo(1f, 0.5f);
        CinemaOff();
        Hero.Teleport(TunnelTop);
        Hero.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        Cam.yaw = 0f;
        Cam.Snap();
        GameState.Set("dinner_done");
        Refresh();
        yield return G.ui.FadeTo(0f, 0.5f);
        G.freeze--;
    }

    // ---------- шёпот у решётки ----------

    IEnumerator WhisperScene()
    {
        GameState.Set("whispered");
        G.ui.Objective = "";
        G.freeze++;
        CinemaOn();

        yield return Hero.WalkPath(new[] { new Vector3(66f, 0f, 98.4f) }, 4.5f);
        Util.LookAt(Hero.transform, new Vector3(66f, 0f, 110f));
        Cam.Cut(WhisperCam, WhisperLook);

        // принцесса подходит к решётке
        yield return Util.Walk(princessObj.transform, new Vector3(66f, 0f, 102.2f), 2.6f, null, princessRig);
        yield return Util.Face(princessObj.transform, Hero.transform.position, 0.3f);

        yield return CineSay(StoryScript.Get(StoryId.Whisper), Who(), WhisperCam, WhisperLook);

        yield return Util.Walk(princessObj.transform, map.First('P'), 2.4f, null, princessRig);
        princessObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        yield return G.ui.FadeTo(1f, 0.5f);
        CinemaOff();
        yield return PartyScene();
    }

    // ---------- сюрприз для гоблина ----------

    IEnumerator PartyScene()
    {
        // герой всё ещё в «туалете»: ждёт в коридоре, пока монстры украшают зал
        CinemaOn();
        Hero.Teleport(HallSpot);
        Hero.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        Cam.Cut(PartyCam, PartyLook);
        yield return G.ui.FadeTo(0f, 0.6f);

        string[] decor = StoryScript.Get(StoryId.PartyDecor);
        Dictionary<string, Subject> who = Who();

        yield return CineSay(Util.Slice(decor, 0, 3), who, PartyCam, PartyLook);
        StartCoroutine(Util.Walk(kostya.transform, new[] { new Vector3(66f, 0f, 70f), new Vector3(88f, 0f, 71f) }, 3.5f, kostya, null));
        StartCoroutine(Util.Walk(slime.transform, new[] { new Vector3(66f, 0f, 56f), new Vector3(84f, 0f, 52f) }, 2.6f, slime, null));
        StartCoroutine(Util.Walk(bat.transform, new[] { new Vector3(82f, 0f, 74f), new Vector3(70f, 0f, 66f) }, 4f, bat, null));
        yield return Reveal(partyGarlands, 0.9f);
        yield return Reveal(banner, 0.9f);

        yield return CineSay(Util.Slice(decor, 3, decor.Length), who, PartyCam, PartyLook);
        Transform dishes = dinnerTable.transform.Find("Dishes");
        if (dishes != null) dishes.gameObject.SetActive(false);
        yield return Reveal(cake, 0.8f);
        yield return Reveal(partyBalloons, 0.9f);

        // приходит Дракоша с подарком
        string[] drag = StoryScript.Get(StoryId.PartyDragon);
        yield return CineSay(Util.Slice(drag, 0, 1), who, PartyCam, PartyLook);
        dragon.gameObject.SetActive(true);
        gift.transform.SetParent(dragon.transform, false);
        gift.transform.localPosition = new Vector3(0f, 1.6f, 1.7f);
        gift.transform.localRotation = Quaternion.identity;
        gift.SetActive(true);
        culler.Collect(transform, 38f);
        Sfx.Thump();
        Cam.Cut(SouthCam, SouthLook);
        yield return Util.Walk(dragon.transform, new[] { new Vector3(60f, 0f, 47f), new Vector3(72f, 0f, 55f), new Vector3(82.5f, 0f, 66f) }, 5f, dragon, null);

        gift.transform.SetParent(transform, true);
        gift.transform.position = TableC + new Vector3(0f, 0.96f, -2.4f);
        gift.transform.rotation = Quaternion.identity;
        Util.LookAt(dragon.transform, new Vector3(66f, 0f, 70f));

        yield return CineSay(Util.Slice(drag, 1, drag.Length), who, PartyCam, PartyLook);

        // все встают на места, делая вид, что ничего не происходит
        Vector3[] spots = { new Vector3(80.6f, 0f, 58.5f), new Vector3(81f, 0f, 62f), new Vector3(80.6f, 0f, 66f) };
        Coroutine w1 = StartCoroutine(Util.Walk(kostya.transform, spots[0], 4f, kostya, null));
        Coroutine w2 = StartCoroutine(Util.Walk(slime.transform, spots[1], 3f, slime, null));
        Coroutine w3 = StartCoroutine(Util.Walk(bat.transform, spots[2], 4f, bat, null));
        yield return w1;
        yield return w2;
        yield return w3;
        Vector3 meet = new Vector3(71.5f, 0f, 63.2f);
        Util.LookAt(kostya.transform, meet);
        Util.LookAt(slime.transform, meet);
        Util.LookAt(bat.transform, meet);
        Util.LookAt(dragon.transform, meet);

        // герой возвращается и удивляется
        Coroutine walk = StartCoroutine(Hero.WalkPath(new[] { new Vector3(66f, 0f, 82f), new Vector3(66f, 0f, 74f), meet }, 5f));
        Cam.Pan(PartyCam, new Vector3(70f, 1.6f, 64f), 1.6f);
        yield return walk;
        Util.LookAt(Hero.transform, spots[1]);

        yield return CineSay(StoryScript.Get(StoryId.PartyReturn), Who(), PartyCam, PartyLook);
        yield return CineSay(StoryScript.Get(StoryId.PartyRefuse), Who(), PartyCam, PartyLook);
        yield return CineSay(StoryScript.Get(StoryId.PartyAgree), Who(), PartyCam, PartyLook);

        GameState.Set("party_agree");
        yield return G.ui.FadeTo(1f, 0.4f);
        CinemaOff();
        Hero.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        Cam.yaw = 0f;
        Cam.Snap();
        Refresh();
        yield return G.ui.FadeTo(0f, 0.4f);
        G.freeze--;
    }

    // ---------- камеру открывают, принцесса идёт с героем ----------

    IEnumerator OpenCell()
    {
        Sfx.Door();
        if (door != null) yield return Util.Slide(door.transform, Vector3.up * 5.6f, 1.6f);
        if (door != null) Destroy(door);
        cellOpen = true;

        Vector3 h = Hero.transform.position;
        yield return Util.Walk(princessObj.transform, new[] { new Vector3(66f, 0f, 101.5f), new Vector3(h.x + 1.1f, 0f, h.z + 0.6f) }, 3.2f, null, princessRig);
        yield return G.Say(StoryScript.Get(StoryId.CellOpened));

        comp.enabled = true;
        comp.Holding = true;
        comp.Snap();
        Refresh();
    }

    // ---------- догонялки и побег ----------

    IEnumerator FinalScene()
    {
        G.busy = true;
        G.freeze++;
        G.ui.Objective = "";
        CinemaOn();
        Cam.Cut(FinalCam, FinalLook);

        string[] tag = StoryScript.Get(StoryId.FinalTag);
        yield return CineSay(Util.Slice(tag, 0, 3), Who(), FinalCam, FinalLook);

        // Костя водит: отворачивается, считает, а остальные «прячутся»
        yield return Util.Face(kostya.transform, new Vector3(110f, 0f, 58f), 0.5f);
        StartCoroutine(Util.Walk(slime.transform, new Vector3(88f, 0f, 50f), 3.2f, slime, null));
        StartCoroutine(Util.Walk(bat.transform, new[] { new Vector3(86f, 0f, 76f), new Vector3(90f, 0f, 69f) }, 4f, bat, null));
        StartCoroutine(Util.Walk(dragon.transform, new Vector3(90f, 0f, 57f), 3f, dragon, null));
        yield return CineSay(Util.Slice(tag, 3, tag.Length), Who(), FinalCam, FinalLook);

        // герой и принцесса убегают к южному проходу
        yield return G.ui.FadeTo(1f, 0.25f);
        CinemaOff();
        Cam.yaw = 200f;
        Cam.Snap();
        yield return G.ui.FadeTo(0f, 0.25f);
        yield return Hero.WalkPath(new[] { new Vector3(66f, 0f, 54f), new Vector3(60f, 0f, 45f), new Vector3(60f, 0f, 38f) }, 6.5f);

        Cam.Shake(0.8f, 0.12f);
        yield return G.Say(StoryScript.Get(StoryId.FinalCatch));
        G.freeze--;
        G.Go(ChapterId.Escape);
    }
}
