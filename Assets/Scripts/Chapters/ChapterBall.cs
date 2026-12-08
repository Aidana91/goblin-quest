using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Финал: бал во дворце. Сестра раскаивается, монстры в нарядах, Крысиный король и дракон среди гостей, танцевальная игра и счастливый конец.
public class ChapterBall : Chapter
{
    public override string MusicId { get { return "ball"; } }

    public override string[] Prewarm { get { return new[] { "dance" }; } }

    HumanoidRig princessRig, sisterRig;
    Transform princess, sister;
    Monster slime, skel, bat, dragon;
    GameObject kingGo;
    DanceGame dance;
    bool storyDone, danceCam;

    protected override void Build()
    {
        Lighting(new Color(0.62f, 0.55f, 0.68f), false, Color.white, 0f);
        Sun(new Vector3(60f, 20f, 0f), 0.6f, new Color(1f, 0.92f, 0.8f));
        MakeFollowCamera(new Color(0.06f, 0.05f, 0.12f), 7.5f, 11.4f);
        dance = gameObject.AddComponent<DanceGame>();

        const float half = 20f;
        const float wallH = 12f;
        Material marble = Mats.Textured(Tex.Checker(new Color(0.93f, 0.9f, 0.85f), new Color(0.55f, 0.5f, 0.6f)), Color.white, new Vector2(10f, 10f), 0.6f);
        Prims.Cube(transform, "Floor", new Vector3(0f, -0.5f, 0f), new Vector3(half * 2f, 1f, half * 2f), marble, true);

        Material cream = Mats.Make(new Color(0.95f, 0.88f, 0.75f), 0.2f);
        Material gold = Mats.Make(new Color(1f, 0.82f, 0.3f), 0.7f, 0.25f);
        Material night = Mats.Make(new Color(0.25f, 0.35f, 0.7f), 0.8f, 0.9f);

        // стены, потолок
        Prims.Cube(transform, "WallN", new Vector3(0f, wallH * 0.5f, half + 0.5f), new Vector3(half * 2f + 2f, wallH, 1f), cream, true);
        Prims.Cube(transform, "WallS", new Vector3(0f, wallH * 0.5f, -half - 0.5f), new Vector3(half * 2f + 2f, wallH, 1f), cream, true);
        Prims.Cube(transform, "WallE", new Vector3(half + 0.5f, wallH * 0.5f, 0f), new Vector3(1f, wallH, half * 2f + 2f), cream, true);
        Prims.Cube(transform, "WallW", new Vector3(-half - 0.5f, wallH * 0.5f, 0f), new Vector3(1f, wallH, half * 2f + 2f), cream, true);
        Prims.Cube(transform, "Ceiling", new Vector3(0f, wallH + 0.25f, 0f), new Vector3(half * 2f + 2f, 0.5f, half * 2f + 2f), Mats.Make(new Color(0.85f, 0.75f, 0.6f), 0.1f));

        // окна с ночным небом и золотые рамы
        for (int i = -2; i <= 2; i++)
        {
            float p = i * 7f;
            Prims.Cube(transform, "WinN", new Vector3(p, 6f, half - 0.02f), new Vector3(3f, 6f, 0.1f), night);
            Prims.Cube(transform, "FrameN", new Vector3(p, 6f, half - 0.06f), new Vector3(3.4f, 6.4f, 0.1f), gold);
            Prims.Cube(transform, "WinE", new Vector3(half - 0.02f, 6f, p), new Vector3(0.1f, 6f, 3f), night);
            Prims.Cube(transform, "FrameE", new Vector3(half - 0.06f, 6f, p), new Vector3(0.1f, 6.4f, 3.4f), gold);
            Prims.Cube(transform, "WinW", new Vector3(-half + 0.02f, 6f, p), new Vector3(0.1f, 6f, 3f), night);
            Prims.Cube(transform, "FrameW", new Vector3(-half + 0.06f, 6f, p), new Vector3(0.1f, 6.4f, 3.4f), gold);
        }

        // колонны
        for (int i = 0; i < 6; i++)
        {
            float z = -15f + i * 6f;
            Prims.Cyl(transform, "ColE", new Vector3(16f, wallH * 0.5f, z), 1.3f, wallH, cream, true);
            Prims.Cyl(transform, "ColW", new Vector3(-16f, wallH * 0.5f, z), 1.3f, wallH, cream, true);
            Prims.Cyl(transform, "CapE", new Vector3(16f, 0.2f, z), 1.8f, 0.4f, gold);
            Prims.Cyl(transform, "CapW", new Vector3(-16f, 0.2f, z), 1.8f, 0.4f, gold);
        }

        // красная ковровая дорожка
        Prims.Cube(transform, "Carpet", new Vector3(0f, 0.02f, -9f), new Vector3(5f, 0.04f, 22f), Mats.Make(new Color(0.65f, 0.08f, 0.15f), 0.1f));

        // люстры
        for (int i = 0; i < 3; i++)
        {
            Vector3 c = new Vector3(0f, 9.2f, -12f + i * 12f);
            Prims.Cyl(transform, "Chain", c + Vector3.up * 1.6f, 0.08f, 3.2f, gold);
            Prims.Cyl(transform, "Ring", c, 3.6f, 0.15f, gold);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 0.25f;
                Prims.Sphere(transform, "Flame", c + new Vector3(Mathf.Cos(a) * 1.7f, 0.3f, Mathf.Sin(a) * 1.7f), 0.3f, Mats.Make(new Color(1f, 0.9f, 0.6f), 0f, 2f));
            }
            Prims.PointLight(transform, c + Vector3.down * 0.6f, new Color(1f, 0.88f, 0.65f), 1.7f, 26f);
        }

        // стол со сладостями у стены
        Prims.Cube(transform, "Table", new Vector3(10f, 0.55f, 18.2f), new Vector3(9f, 1.1f, 1.6f), Mats.Make(new Color(0.95f, 0.95f, 1f), 0.1f), true);
        Color[] sweets = { new Color(1f, 0.5f, 0.7f), new Color(1f, 0.9f, 0.4f), new Color(0.6f, 0.9f, 1f), new Color(0.8f, 0.6f, 1f) };
        for (int i = 0; i < 8; i++)
        {
            Prims.Cyl(transform, "Cake", new Vector3(6.5f + i * 1f, 1.3f, 18.2f), 0.7f, 0.4f, Mats.Make(sweets[i % 4], 0.3f));
            Prims.Sphere(transform, "Cherry", new Vector3(6.5f + i * 1f, 1.6f, 18.2f), 0.22f, Mats.Make(new Color(0.9f, 0.1f, 0.2f), 0.6f));
        }

        // гости кружатся парами
        for (int i = 0; i < 16; i++)
        {
            GameObject g = new GameObject("Guest" + i);
            g.transform.SetParent(transform, false);
            HumanoidRig r = Characters.Guest(g.transform, i + 1);
            r.dance = true;
            r.danceSpeed = 2.4f + (i % 3) * 0.4f;
            Orbiter o = g.AddComponent<Orbiter>();
            o.center = Vector3.zero;
            bool inner = i < 8;
            o.radius = inner ? 9f : 12.5f;
            o.omega = (inner ? 0.28f : -0.2f);
            o.angle = (i % 8) * Mathf.PI * 2f / 8f + (inner ? 0f : 0.3f);
            g.transform.position = new Vector3(Mathf.Cos(o.angle), 0f, Mathf.Sin(o.angle)) * o.radius;
        }

        // главные герои
        MakeHero(new Vector3(0f, 0f, -3f), 0f, false);
        Hero.rig.dance = true;

        GameObject pg = new GameObject("Princess");
        pg.transform.SetParent(transform, false);
        pg.transform.position = new Vector3(1.8f, 0f, -3f);
        pg.transform.rotation = Quaternion.Euler(0f, 20f, 0f);
        princessRig = Characters.Princess(pg.transform);
        princessRig.dance = true;
        NameTags.Add(pg.transform, "Принцесса", 2.4f, new Color(1f, 0.7f, 0.85f));
        princess = pg.transform;

        GameObject sg = new GameObject("Sister");
        sg.transform.SetParent(transform, false);
        sg.transform.position = new Vector3(0f, 0f, 4f);
        sg.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        sisterRig = Characters.Sister(sg.transform);
        NameTags.Add(sg.transform, "Сестра", 2.4f, new Color(0.9f, 0.6f, 1f));
        sister = sg.transform;

        slime = Monster.Create(Monster.Kind.Slime, transform, new Vector3(-3.4f, 0f, -2.2f), 150f);
        skel = Monster.Create(Monster.Kind.Skeleton, transform, new Vector3(3.8f, 0f, -5.5f), -140f);
        bat = Monster.Create(Monster.Kind.Bat, transform, new Vector3(-1.5f, 0f, -6.5f), 20f);
        slime.gameObject.AddComponent<Dancer>().bounce = 0.14f;
        skel.gameObject.AddComponent<Dancer>().spin = 40f;
        bat.gameObject.AddComponent<Dancer>().bounce = 0.05f;
        NameTags.Add(slime.transform, "Бульк", 2.2f, new Color(0.6f, 1f, 0.6f));
        NameTags.Add(skel.transform, "Костя", 3.0f, new Color(0.9f, 0.95f, 1f));
        NameTags.Add(bat.transform, "Шуша", 3.6f, new Color(0.85f, 0.7f, 1f));

        // наряды
        skel.Wear(Costume.TopHat(new Color(0.9f, 0.2f, 0.4f)), 0.02f);
        slime.Wear(Costume.PartyHat(new Color(1f, 0.5f, 0.8f)), -0.12f);
        bat.Wear(Costume.Bow(new Color(1f, 0.35f, 0.55f)), 0.02f);

        // гости из пещеры: дракон Дракоша и Крысиный король у стола со сладостями
        dragon = Monster.Create(Monster.Kind.Dragon, transform, new Vector3(-11f, 0f, 9f), 140f);
        dragon.gameObject.AddComponent<Dancer>().spin = 25f;
        NameTags.Add(dragon.transform, "Дракоша", 4.6f, new Color(1f, 0.6f, 0.4f));
        Vector3 kp = new Vector3(8.5f, 0f, 14.5f);
        kingGo = RatKit.Rat(transform, kp, 1.7f, true);
        RatRunner kr = kingGo.AddComponent<RatRunner>();
        kr.speed = 2.6f;
        kr.hopHeight = 0.04f;
        kr.Roam(kp, 2.2f);
        NameTags.Add(kingGo.transform, "Крысиный король", 2.4f, new Color(1f, 0.85f, 0.4f));
        RatKit.Cheese(transform, new Vector3(11f, 1.1f, 17.6f));
        RatKit.Cheese(transform, new Vector3(14f, 1.1f, 17.6f));

        // крысиный хоровод под ногами танцующих
        for (int i = 0; i < 8; i++)
        {
            RatRunner rr = RatKit.RunnerRat(transform, new Vector3(0f, 0f, -3f), 0.8f);
            rr.Circle(new Vector3(0f, 0f, -3f), 5.2f, 1.6f, i * Mathf.PI * 2f / 8f);
        }

        G.ui.Hud = true;
        G.ui.ShowFragments = false;
    }

    void Update()
    {
        if (Hero == null || Hero.rig == null) return;
        bool still = In.Move().sqrMagnitude < 0.01f;
        Hero.rig.dance = G.Frozen || (storyDone && still);
    }

    public override IEnumerator Run()
    {
        G.ui.Objective = "";
        yield return ShowBanner("Королевский бал", "", 2.4f);

        Vector3 widePos = new Vector3(0f, 5.5f, -15.5f);
        Vector3 wideLook = new Vector3(0f, 1.6f, 0f);
        Dictionary<string, Subject> who = new Dictionary<string, Subject>();
        who["Принцесса"] = Subj(princess, 1.5f, 3.2f, 1.0f, 0.2f);
        who["Сестра"] = Subj(sister, 1.5f, 3.4f, -1.0f, 0.2f);
        who["Костя"] = Subj(skel.transform, 1.5f, 3.8f, 1.2f, 0.4f);
        who["Бульк"] = Subj(slime.transform, 0.8f, 3.4f, -1.2f, 0.5f);
        who["Шуша"] = Subj(bat.transform, 1.7f, 3.4f, 1.2f, 0.3f);
        who["Крысиный король"] = Subj(kingGo.transform, 1.0f, 3.6f, 1.0f, 0.5f);
        who["Дракоша"] = Subj(dragon.transform, 2.2f, 8.0f, 2.0f, 1.0f);
        who["Герой"] = Subj(Hero.transform, 1.5f, 3.2f, -1.0f, 0.2f);

        CinemaOn();
        Cam.Cut(widePos, wideLook);
        string[] all = StoryScript.Get(StoryId.Ball);
        yield return CineSay(Util.Slice(all, 0, 5), who, widePos, wideLook);

        // сестра прощена и пускается в пляс, с потолка сыплется конфетти
        sisterRig.dance = true;
        GameObject cf = new GameObject("Confetti");
        cf.transform.SetParent(transform, false);
        Confetti c = cf.AddComponent<Confetti>();
        c.height = 11f;
        c.area = 15f;
        c.Init(160);
        Sfx.Success();
        yield return new WaitForSeconds(0.6f);

        yield return CineSay(Util.Slice(all, 5, all.Length), who, widePos, wideLook);
        CinemaOff();

        // танцевальная игра
        StartCoroutine(DanceCam());
        yield return dance.Play(G, null);
        danceCam = false;
        Cam.Release();
        Music.Play("ball");
        Sfx.Success();

        string stars = dance.Stars >= 3 ? "★ ★ ★" : (dance.Stars == 2 ? "★ ★ ☆" : (dance.Stars == 1 ? "★ ☆ ☆" : ""));
        if (stars.Length > 0)
        {
            G.ui.Banner = "Королевский танец " + stars;
            G.ui.BannerSub = dance.Summary;
            yield return new WaitForSeconds(4f);
            G.ui.Banner = "";
            G.ui.BannerSub = "";
        }

        CinemaOn();
        Cam.Pan(widePos, wideLook, 2f);
        yield return CineSay(StoryScript.Get(StoryId.BallEnd), who, widePos, wideLook);
        CinemaOff();

        storyDone = true;
        G.ui.Objective = "Можно потанцевать: ходи по залу, а если встанешь, герой пустится в пляс.\nR: начать игру заново    Esc: меню";
        G.ui.Banner = "КОНЕЦ";
        G.ui.BannerSub = "Спасибо за игру! Счастливый конец для всех.";

        while (!In.RestartDown()) yield return null;
        GameState.Reset();
        G.Go(ChapterId.Prologue);
    }

    // Камера медленно кружит вокруг танцующих, пока идёт игра
    IEnumerator DanceCam()
    {
        danceCam = true;
        float ang = -1.2f;
        Vector3 center = new Vector3(0f, 0f, -3f);
        while (danceCam)
        {
            ang += 0.2f * Time.deltaTime;
            Vector3 pos = center + new Vector3(Mathf.Sin(ang), 0f, -Mathf.Cos(ang)) * 11f + Vector3.up * 4.6f;
            Cam.Pan(pos, center + Vector3.up * 1.4f, 3f);
            yield return null;
        }
    }
}
