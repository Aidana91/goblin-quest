using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Глава 3: логово Крысиного короля. Нужно найти три головки сыра, обойти мышеловки, открыть ворота стражи
// и убедить короля отпустить монстров. Потом они признаются принцессе, и она их прощает.
public class ChapterRats : Chapter
{
    public override string MusicId { get { return "rats"; } }
    public override string[] Prewarm { get { return new[] { "ball", "dance" }; } }

    const int CheeseNeeded = 3;

    MapGrid map;
    Transform princess;
    HumanoidRig princessRig;
    Companion comp;
    Monster slime, skel, bat;
    GameObject cage, gate, kingGo;
    readonly List<Transform> trapBars = new List<Transform>();
    readonly List<Vector3> trapPos = new List<Vector3>();
    readonly List<float> trapOpen = new List<float>();   // >0: захлопнута, сколько ещё ждать до взвода
    readonly List<RatRunner> rats = new List<RatRunner>();
    Vector3 lastSafe, kingPos;
    bool gateOpen, meeting;
    float trapCool;

    // ---------- построение ----------

    protected override void Build()
    {
        Lighting(new Color(0.3f, 0.2f, 0.16f), true, new Color(0.1f, 0.05f, 0.03f), 0.01f);
        MakeFollowCamera(new Color(0.06f, 0.03f, 0.02f), 6.2f, 6f);

        map = MapGrid.Parse(Maps.Lair);
        Material wall = Mats.Textured(Tex.Noise(128, new Color(0.24f, 0.16f, 0.1f), new Color(0.46f, 0.33f, 0.22f), 5, 41), Color.white, new Vector2(1f, 1f), 0.05f);
        Material floor = Mats.Textured(Tex.Noise(128, new Color(0.3f, 0.22f, 0.14f), new Color(0.5f, 0.38f, 0.24f), 6, 42), Color.white, new Vector2(1f, 1f), 0.05f);
        Material ceil = Mats.Textured(Tex.Noise(64, new Color(0.14f, 0.09f, 0.06f), new Color(0.28f, 0.19f, 0.13f), 4, 43), Color.white, new Vector2(1f, 1f), 0.02f);
        map.Build(transform, true, wall, floor, ceil);
        CaveDecor.Build(transform, map, 43, true);
        foreach (Vector3 p in map.Find('T')) Props.Torch(transform, p);

        // сыр
        foreach (Vector3 p in map.Find('C'))
        {
            GameObject ch = RatKit.Cheese(transform, p);
            GameObject target = ch;
            Hotspot.Add(ch, "взять сыр", () => TakeCheese(target), 2.8f);
        }

        // мышеловки
        foreach (Vector3 p in map.Find('M'))
        {
            Transform bar;
            RatKit.Mousetrap(transform, p, out bar);
            trapBars.Add(bar);
            trapPos.Add(p);
            trapOpen.Add(0f);
        }

        // ворота стражи перед тронным залом
        List<Vector3> bp = map.Find('B');
        Vector3 bc = (bp[0] + bp[1]) * 0.5f;
        gate = Props.Bars(transform, bc, 6f, 5f, Mats.Make(new Color(0.45f, 0.32f, 0.16f), 0.15f));
        Hotspot.Add(gate, "отдать сыр страже", () => G.Flow(OpenGate()), 4.4f, () => GameState.Count("cheese") >= CheeseNeeded && !gateOpen);
        Hotspot.Add(gate, "поговорить со стражей", () => G.Toast("Стража: «Без подарка к королю нельзя!» Сыр: " + GameState.Count("cheese") + "/" + CheeseNeeded), 4.4f,
            () => GameState.Count("cheese") < CheeseNeeded && !gateOpen);

        // крысы: бродят по залам
        Random.InitState(44);
        Vector3 s = map.First('S');
        for (int i = 0; i < 14; i++)
        {
            Vector3 c = RandomFloor(i < 5);
            RatRunner r = RatKit.RunnerRat(transform, c, Random.Range(0.85f, 1.15f));
            r.speed = Random.Range(4.5f, 6.5f);
            r.Roam(c, 2.8f);
            rats.Add(r);
        }

        // тронный зал
        kingPos = map.First('K');
        Vector3 tpos = new Vector3(kingPos.x, 0f, kingPos.z);
        GameObject throne = RatKit.Throne(transform, tpos);
        throne.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        kingGo = RatKit.Rat(transform, tpos + new Vector3(0f, 1.41f, 0.1f), 2.2f, true);
        kingGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        NameTags.Add(kingGo.transform, "Крысиный король", 3.2f, new Color(1f, 0.85f, 0.4f));
        // стража у трона
        for (int i = 0; i < 6; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Vector3 gp = tpos + new Vector3(side * (3.8f + (i / 2) * 1.5f), 0f, -2.2f - (i / 2) * 1.2f);
            RatRunner gr = RatKit.RunnerRat(transform, gp, 1.1f);
            gr.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            gr.Roam(gp, 0.8f);
            gr.speed = 2.5f;
        }
        Props.Torch(transform, tpos + new Vector3(-8f, 0f, -3f));
        Props.Torch(transform, tpos + new Vector3(8f, 0f, -3f));

        // клетка с монстрами
        Vector3 nc = map.First('N');
        cage = RatKit.RopeCage(transform, nc, 4.3f, 4.6f);
        slime = Monster.Create(Monster.Kind.Slime, transform, nc + new Vector3(-1.4f, 0f, 0.5f), 90f);
        skel = Monster.Create(Monster.Kind.Skeleton, transform, nc + new Vector3(0.9f, 0f, -0.9f), 60f);
        bat = Monster.Create(Monster.Kind.Bat, transform, nc + new Vector3(0.6f, 0f, 1.3f), 120f);
        NameTags.Add(slime.transform, "Бульк", 2.2f, new Color(0.6f, 1f, 0.6f));
        NameTags.Add(skel.transform, "Костя", 3.0f, new Color(0.9f, 0.95f, 1f));
        NameTags.Add(bat.transform, "Шуша", 3.6f, new Color(0.85f, 0.7f, 1f));

        // герой и принцесса
        MakeHero(s, 0f, true);
        lastSafe = s;
        GameObject pg = new GameObject("Princess");
        pg.transform.SetParent(transform, false);
        pg.transform.position = s + Vector3.right * 1.1f;
        princessRig = Characters.Princess(pg.transform);
        princess = pg.transform;
        NameTags.Add(princess, "Принцесса", 2.4f, new Color(1f, 0.7f, 0.85f));
        comp = pg.AddComponent<Companion>();
        comp.hero = Hero.transform;
        comp.heroRig = Hero.rig;
        comp.rig = princessRig;
        comp.map = map;

        G.ui.Hud = true;
        G.ui.ShowFragments = false;
        gameObject.AddComponent<LightCuller>().Collect(transform, 36f);
    }

    Vector3 RandomFloor(bool nearStart)
    {
        for (int i = 0; i < 40; i++)
        {
            int x = Random.Range(8, 32);
            int z = nearStart ? Random.Range(3, 9) : Random.Range(14, 25);
            if (map.At(x, z) == '.' && map.IsFloor(x - 1, z) && map.IsFloor(x + 1, z) && map.IsFloor(x, z - 1) && map.IsFloor(x, z + 1)
                && map.IsFloor(x - 1, z - 1) && map.IsFloor(x + 1, z + 1) && map.IsFloor(x - 1, z + 1) && map.IsFloor(x + 1, z - 1)) return map.Center(x, z);
        }
        return map.First('S') + new Vector3(0f, 0f, 6f);
    }

    // ---------- сыр, мышеловки, ворота ----------

    void TakeCheese(GameObject obj)
    {
        Sfx.Pickup();
        Sfx.Squeak(2);
        GameState.AddItem("cheese");
        if (obj != null) Destroy(obj);
        int n = GameState.Count("cheese");
        G.Toast("Сыр для короля: " + Mathf.Min(n, CheeseNeeded) + "/" + CheeseNeeded);
        Refresh();
    }

    void Refresh()
    {
        int n = GameState.Count("cheese");
        if (gateOpen) G.ui.Objective = "Подойди к Крысиному королю и поговори с ним вежливо.";
        else if (n >= CheeseNeeded) G.ui.Objective = "Сыр собран! Отнеси его страже у ворот на севере среднего зала.";
        else G.ui.Objective = "Найди 3 головки сыра: " + n + "/" + CheeseNeeded + "\nОни спрятаны по закоулкам. Берегись мышеловок: щёлк!";
    }

    IEnumerator OpenGate()
    {
        gateOpen = true;
        Sfx.Squeak(0);
        yield return G.Say(new[] { "Стража|Сыр?! Для Его Величества? Проходите, проходите!" });
        Sfx.Door();
        yield return Util.Slide(gate.transform, Vector3.up * 5.6f, 1.6f);
        Destroy(gate);
        Refresh();
    }

    void SpringTrap(int i, Vector3 heroPos)
    {
        trapOpen[i] = 3.5f;
        Sfx.Snap();
        Cam.Shake(0.25f, 0.18f);
        G.Toast("Щёлк! Мышеловка. Осторожнее!");
        StartCoroutine(Bounce(i));
    }

    IEnumerator Bounce(int i)
    {
        float el = 0f;
        Transform bar = trapBars[i];
        while (el < 0.12f)
        {
            el += Time.deltaTime;
            bar.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(95f, 0f, el / 0.12f));
            yield return null;
        }
        bar.localRotation = Quaternion.identity;
        // герой отлетает от ловушки назад, на безопасное место
        G.freeze++;
        yield return G.ui.FadeTo(1f, 0.2f);
        Hero.Teleport(lastSafe);
        comp.Snap();
        if (Cam != null) Cam.Snap();
        yield return G.ui.FadeTo(0f, 0.2f);
        G.freeze--;
    }

    // ---------- сюжет ----------

    public override IEnumerator Run()
    {
        G.ui.Objective = "";
        yield return ShowBanner("Логово Крысиного короля", "", 2.4f);
        yield return G.Say(StoryScript.Get(StoryId.LairIntro));
        Refresh();

        // ждём, пока герой войдёт в тронный зал
        while (Util.FlatDist(Hero.transform.position, kingPos) > 16f) yield return null;
        yield return KingScene();
    }

    void Update()
    {
        if (Hero == null || meeting) return;
        Vector3 hp = Hero.transform.position;

        // ловушки взводятся обратно
        for (int i = 0; i < trapPos.Count; i++)
        {
            if (trapOpen[i] > 0f)
            {
                trapOpen[i] -= Time.deltaTime;
                if (trapOpen[i] <= 0f) trapBars[i].localRotation = Quaternion.Euler(0f, 0f, 95f);
            }
        }
        if (G.Frozen) return;

        bool nearTrap = false;
        for (int i = 0; i < trapPos.Count; i++)
        {
            float d = Util.FlatDist(hp, trapPos[i]);
            if (d < 2.3f) nearTrap = true;
            if (trapOpen[i] <= 0f && d < 0.95f) { SpringTrap(i, hp); return; }
        }
        if (!nearTrap) lastSafe = hp;
    }

    IEnumerator KingScene()
    {
        meeting = true;
        G.freeze++;
        G.ui.Objective = "";
        CinemaOn();
        yield return G.ui.FadeTo(1f, 0.3f);

        float cx = kingPos.x, kz = kingPos.z;
        Hero.Teleport(new Vector3(cx + 0.5f, 0f, kz - 15f));
        Hero.transform.rotation = Quaternion.identity;
        comp.Snap();
        Vector3 widePos = new Vector3(cx - 1.5f, 3.4f, kz - 19.5f);
        Vector3 wideLook = new Vector3(cx, 2.0f, kz - 2f);
        Cam.Cut(widePos, wideLook);
        yield return G.ui.FadeTo(0f, 0.3f);

        Dictionary<string, Subject> who = new Dictionary<string, Subject>();
        who["Крысиный король"] = Subj(kingGo.transform, 1.6f, 5.0f, 1.6f, 0.8f);
        who["Бульк"] = Subj(slime.transform, 0.8f, 3.4f, 1.4f, 0.5f);
        who["Шуша"] = Subj(bat.transform, 1.7f, 3.4f, 1.2f, 0.3f);
        who["Костя"] = Subj(skel.transform, 1.4f, 3.6f, 1.4f, 0.4f);
        who["Принцесса"] = Subj(princess, 1.5f, 3.0f, 1.0f, 0.2f);
        who["Герой"] = Subj(Hero.transform, 1.5f, 3.0f, -1.0f, 0.2f);

        // монстры в клетке смотрят на вошедших
        Util.LookAt(slime.transform, Hero.transform.position);
        Util.LookAt(skel.transform, Hero.transform.position);
        Util.LookAt(bat.transform, Hero.transform.position);

        yield return CineSay(StoryScript.Get(StoryId.KingMeet), who, widePos, wideLook);

        // допрос: камера остаётся на короле, чёрные полосы убираем
        G.ui.Cinema = false;
        ShotOn(who["Крысиный король"], false);
        MonsterBrain king = new MonsterBrain(BrainPreset.King);
        king.Name = "Крысиный король";
        king.Facts = GameState.KingFacts();
        yield return G.Interrogate(king, "Разговор с Крысиным королём", StoryScript.Get(StoryId.KingWin), StoryScript.Get(StoryId.KingLose));

        // освобождение: крысы перегрызают верёвки, сеть падает
        CinemaOn();
        Cam.Pan(widePos, wideLook, 2f);
        yield return new WaitForSeconds(0.4f);
        Sfx.Squeak(1);
        Sfx.Snap();
        float el = 0f;
        Vector3 cs = cage.transform.localScale;
        while (el < 0.7f)
        {
            el += Time.deltaTime;
            float k = Mathf.Clamp01(el / 0.7f);
            cage.transform.localScale = new Vector3(cs.x * (1f + 0.15f * k), cs.y * (1f - 0.97f * k), cs.z * (1f + 0.15f * k));
            yield return null;
        }
        Destroy(cage);
        Sfx.Thump();

        // монстры бегут к принцессе
        Vector3 pp = princess.position;
        StartCoroutine(Util.Walk(slime.transform, pp + new Vector3(-2.2f, 0f, 2.4f), 6f, slime, null));
        StartCoroutine(Util.Walk(skel.transform, pp + new Vector3(0.9f, 0f, 3.2f), 8f, skel, null));
        yield return Util.Walk(bat.transform, pp + new Vector3(-0.4f, 0f, 2.8f), 9f, bat, null);
        yield return new WaitForSeconds(0.6f);
        Util.LookAt(slime.transform, pp);
        Util.LookAt(skel.transform, pp);
        Util.LookAt(bat.transform, pp);
        Util.LookAt(princess, slime.transform.position);
        Util.LookAt(Hero.transform, skel.transform.position);

        // трогательная сцена
        Music.Play("tender");
        Vector3 groupPos = new Vector3(pp.x - 5.5f, 2.8f, pp.z - 5.5f);
        Vector3 groupLook = new Vector3(pp.x - 0.3f, 1.4f, pp.z + 1.6f);
        Cam.Pan(groupPos, groupLook, 1.6f);
        yield return CineSay(StoryScript.Get(StoryId.Reunion), who, groupPos, groupLook);

        // признание: камера сбоку, чуть ближе
        Vector3 mid = (princess.position + skel.transform.position) * 0.5f;
        Vector3 side = Vector3.Cross(Util.Flat(skel.transform.position - princess.position).normalized, Vector3.up);
        Vector3 closePos = mid + side * 5.5f + Vector3.up * 2.0f;
        Vector3 closeLook = mid + Vector3.up * 1.4f;
        string[] conf = StoryScript.Get(StoryId.Confession);
        yield return CineSay(Util.Slice(conf, 0, 6), who, closePos, closeLook);

        // принцесса прощает: сыплются искорки, монстры прыгают от радости
        Sparkles sp = princess.gameObject.AddComponent<Sparkles>();
        sp.radius = 3.2f;
        sp.rate = 18f;
        sp.emitting = true;
        yield return CineSay(Util.Slice(conf, 6, 8), who, closePos, closeLook);
        Sfx.Chime();
        slime.gameObject.AddComponent<Dancer>().bounce = 0.3f;
        skel.gameObject.AddComponent<Dancer>().spin = 80f;
        bat.gameObject.AddComponent<Dancer>().bounce = 0.1f;
        Util.LookAt(kingGo.transform, princess.position);
        yield return CineSay(Util.Slice(conf, 8, conf.Length), who, closePos, closeLook);
        sp.emitting = false;

        yield return G.ui.FadeTo(1f, 0.7f);
        CinemaOff();
        G.freeze--;
        G.Go(ChapterId.Ball);
    }
}
