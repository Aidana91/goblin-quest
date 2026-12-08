using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Глава 2: побег. Герой и принцесса бегут за руку (Shift: рывок), монстры гонятся по следу, на пути лужи, камни и контрольные точки.
// В конце тоннеля монстры попадаются в ловушку Крысиного короля.
public class ChapterEscape : Chapter
{
    public override string MusicId { get { return "escape"; } }

    public override string[] Prewarm { get { return new[] { "rats", "tender" }; } }

    const float HeroSpeedMul = 1.2f;
    const float PuddleMul = 0.7f;

    MapGrid map;
    Transform princess;
    HumanoidRig princessRig;
    Companion comp;
    Monster slime, skel, bat;
    readonly List<Chaser> chasers = new List<Chaser>();
    readonly List<Vector3> spawns = new List<Vector3>();
    readonly List<Vector3> trail = new List<Vector3>();
    Vector3 lastCrumb;

    Vector3 checkpoint;
    int checkpointTrail;
    readonly List<Vector3> cpPos = new List<Vector3>();
    readonly List<GameObject> cpObj = new List<GameObject>();
    readonly List<bool> cpHit = new List<bool>();

    Vector3 ratPos;
    bool running, caught, finished;
    float grace, barkT;
    int caughtCount, barks;

    // ---------- построение ----------

    protected override void Build()
    {
        Lighting(new Color(0.24f, 0.13f, 0.14f), true, new Color(0.09f, 0.025f, 0.035f), 0.011f);
        MakeFollowCamera(new Color(0.05f, 0.01f, 0.02f), 6.2f, 6f);

        map = MapGrid.Parse(Maps.Escape);
        Material wall = Mats.Textured(Tex.Noise(128, new Color(0.2f, 0.12f, 0.12f), new Color(0.42f, 0.28f, 0.24f), 5, 31), Color.white, new Vector2(1f, 1f), 0.05f);
        Material floor = Mats.Textured(Tex.Noise(128, new Color(0.22f, 0.15f, 0.13f), new Color(0.38f, 0.27f, 0.22f), 6, 32), Color.white, new Vector2(1f, 1f), 0.05f);
        Material ceil = Mats.Textured(Tex.Noise(64, new Color(0.1f, 0.06f, 0.07f), new Color(0.22f, 0.14f, 0.15f), 4, 33), Color.white, new Vector2(1f, 1f), 0.02f);
        map.Build(transform, true, wall, floor, ceil);
        CaveDecor.Build(transform, map, 33, true);

        foreach (Vector3 p in map.Find('T')) Props.Torch(transform, p);

        Material puddle = Mats.Make(new Color(0.15f, 0.45f, 0.9f), 0.95f, 0.7f);
        foreach (Vector3 p in map.Find('~'))
            Prims.Cube(transform, "Puddle", new Vector3(p.x, 0.02f, p.z), new Vector3(2.9f, 0.04f, 2.9f), puddle);

        Material rock = Mats.Textured(Tex.Noise(64, new Color(0.22f, 0.2f, 0.22f), new Color(0.42f, 0.38f, 0.4f), 5, 34), Color.white, new Vector2(1f, 1f), 0.05f);
        Random.InitState(35);
        foreach (Vector3 p in map.Find('r')) Props.Rock(transform, p, 1.9f, rock, true);

        Color[] cc = { new Color(1f, 0.5f, 0.3f), new Color(1f, 0.8f, 0.3f) };
        int ci = 0;
        foreach (Vector3 p in map.Find('c')) Props.Crystal(transform, p, cc[ci++ % 2], 1.5f);

        // контрольные точки
        foreach (Vector3 p in map.Find('k'))
        {
            cpPos.Add(p);
            cpHit.Add(false);
            cpObj.Add(Props.Crystal(transform, p, new Color(1f, 0.9f, 0.3f), 1.2f));
        }

        ratPos = map.First('R');

        // герой
        Vector3 start = map.First('S');
        MakeHero(start, 90f, true);
        Hero.speedMul = HeroSpeedMul;
        Hero.canSprint = true;
        checkpoint = start;
        trail.Add(start);
        lastCrumb = start;
        checkpointTrail = 1;

        // принцесса
        GameObject pg = new GameObject("Princess");
        pg.transform.SetParent(transform, false);
        pg.transform.position = map.First('P');
        princessRig = Characters.Princess(pg.transform);
        princess = pg.transform;
        Util.LookAt(princess, start);
        NameTags.Add(princess, "Принцесса", 2.4f, new Color(1f, 0.7f, 0.85f));
        comp = pg.AddComponent<Companion>();
        comp.hero = Hero.transform;
        comp.heroRig = Hero.rig;
        comp.rig = princessRig;
        comp.map = map;
        comp.enabled = false;     // включится, когда начнётся побег

        // монстры
        List<Vector3> ms = map.Find('m');
        spawns.AddRange(ms);
        slime = Monster.Create(Monster.Kind.Slime, transform, ms[0], 90f);
        skel = Monster.Create(Monster.Kind.Skeleton, transform, ms[1], 90f);
        bat = Monster.Create(Monster.Kind.Bat, transform, ms[2], 90f);
        NameTags.Add(slime.transform, "Бульк", 2.2f, new Color(0.6f, 1f, 0.6f));
        NameTags.Add(skel.transform, "Костя", 3.0f, new Color(0.9f, 0.95f, 1f));
        NameTags.Add(bat.transform, "Шуша", 3.6f, new Color(0.85f, 0.7f, 1f));
        chasers.Add(MakeChaser(slime, 3.6f, true));
        chasers.Add(MakeChaser(skel, 5.2f, true));
        chasers.Add(MakeChaser(bat, 6.0f, false));

        G.ui.Hud = true;
        G.ui.ShowFragments = false;
        gameObject.AddComponent<LightCuller>().Collect(transform, 38f);
    }

    Chaser MakeChaser(Monster m, float speed, bool ground)
    {
        Chaser c = m.gameObject.AddComponent<Chaser>();
        c.mon = m;
        c.trail = trail;
        c.hero = Hero.transform;
        c.speed = speed;
        c.active = false;
        if (ground) c.terrain = p => InPuddle(p) ? 0.6f : 1f;
        return c;
    }

    // ---------- сюжет ----------

    public override IEnumerator Run()
    {
        G.ui.Objective = "";
        yield return G.Say(StoryScript.Get(StoryId.EscapeStart));

        comp.enabled = true;
        comp.Snap();
        G.ui.Objective = "Беги вперёд по тоннелям, принцесса бежит рядом.\nShift: рывок (тратит силы). Лужи замедляют. Золотые кристаллы: контрольные точки.";
        running = true;
        grace = 2.6f;
        foreach (Chaser c in chasers) c.active = true;
        yield return ShowBanner("БЕГИ!", "", 1.3f);
    }

    bool InPuddle(Vector3 p)
    {
        return map.At(Mathf.FloorToInt(p.x / MapGrid.Cell), Mathf.FloorToInt(p.z / MapGrid.Cell)) == '~';
    }

    void Update()
    {
        if (!running || Hero == null || finished) return;
        Vector3 hp = Hero.transform.position;
        float dt = Time.deltaTime;
        if (grace > 0f) grace -= dt;

        if (!G.Frozen)
        {
            Hero.speedMul = InPuddle(hp) ? PuddleMul : HeroSpeedMul;

            // след героя
            if (Util.FlatDist(hp, lastCrumb) >= 0.5f)
            {
                trail.Add(hp);
                lastCrumb = hp;
            }
        }

        // монстры кричат на бегу: они хотят что-то сказать, но принцесса не слушает
        if (!G.Frozen && !caught)
        {
            barkT += dt;
            if (barks == 0 && barkT > 9f) { barks++; Sfx.Squeak(0); G.Toast("Костя: «Принцесса, постой!»"); }
            else if (barks == 1 && barkT > 23f) { barks++; Sfx.Squeak(1); G.Toast("Шуша: «Нам нужно кое-что сказать!»"); }
        }

        // контрольные точки
        for (int i = 0; i < cpPos.Count; i++)
        {
            if (cpHit[i] || Util.FlatDist(hp, cpPos[i]) > 2.8f) continue;
            cpHit[i] = true;
            checkpoint = cpPos[i];
            checkpointTrail = trail.Count;
            Vector3 p = cpPos[i];
            if (cpObj[i] != null) Destroy(cpObj[i]);
            cpObj[i] = Props.Crystal(transform, p, new Color(0.4f, 1f, 0.5f), 1.2f);
            Sfx.Pickup();
            G.Toast("Контрольная точка!");
        }

        if (Util.FlatDist(hp, ratPos) < 3.2f && !caught)
        {
            finished = true;
            StartCoroutine(RatsStrike());
            return;
        }

        if (!caught && grace <= 0f && !G.Frozen)
        {
            foreach (Chaser c in chasers)
                if (c.active && Util.FlatDist(c.transform.position, hp) < 1.4f)
                {
                    StartCoroutine(Caught());
                    break;
                }
        }
    }

    IEnumerator Caught()
    {
        caught = true;
        caughtCount++;
        Sfx.Thump();
        G.freeze++;
        G.Toast("Поймали! Возвращаемся к контрольной точке...");
        yield return G.ui.FadeTo(1f, 0.35f);

        // откатываем след к контрольной точке и отодвигаем преследователей
        if (checkpointTrail < trail.Count) trail.RemoveRange(checkpointTrail, trail.Count - checkpointTrail);
        if (trail.Count == 0) trail.Add(checkpoint);
        Hero.Teleport(checkpoint);
        lastCrumb = checkpoint;
        int back = trail.Count - 1;
        int[] gaps = { 56, 34, 20 };
        for (int i = 0; i < chasers.Count; i++)
        {
            int target = back - gaps[i];
            if (target <= 0)
            {
                chasers[i].transform.position = spawns[i];
                chasers[i].idx = 0;
            }
            else chasers[i].PlaceOnTrail(target);
        }
        comp.Snap();
        if (Cam != null) Cam.Snap();

        grace = 3.2f;
        yield return G.ui.FadeTo(0f, 0.35f);
        G.freeze--;
        caught = false;
    }

    // ---------- ловушка Крысиного короля ----------

    IEnumerator RatsStrike()
    {
        G.freeze++;
        foreach (Chaser c in chasers) c.active = false;
        G.ui.Objective = "";
        CinemaOn();
        yield return G.ui.FadeTo(1f, 0.3f);

        // Сцена: тоннель к северу от зала C. Герои у входа в тоннель, монстры прибегают из зала, нора на южной стене зала.
        const float cx = 18f;
        Vector3 netC = new Vector3(cx, 0f, 74f);
        Vector3 holePos = new Vector3(cx, 0f, 51f);

        Hero.Teleport(new Vector3(cx + 1f, 0f, 88f));
        Hero.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        comp.Snap();
        princessRig.walk = 0f;
        Hero.rig.walk = 0f;

        GameObject hole = RatKit.Hole(transform, holePos + new Vector3(0f, 0f, 0.02f), 0f);
        slime.transform.position = new Vector3(cx - 3.5f, 0f, 62f);
        skel.transform.position = new Vector3(cx, 0f, 60f);
        bat.transform.position = new Vector3(cx + 3.5f, 0f, 63f);
        slime.transform.rotation = skel.transform.rotation = bat.transform.rotation = Quaternion.identity;

        Vector3 widePos = new Vector3(cx + 0.5f, 3.2f, 92.5f);
        Vector3 wideLook = new Vector3(cx, 1.6f, 70f);
        Cam.Cut(widePos, wideLook);
        yield return G.ui.FadeTo(0f, 0.3f);

        // монстры бегут к принцессе
        StartCoroutine(Util.Walk(slime.transform, new Vector3(cx - 1.7f, 0f, 74.4f), 6f, slime, null));
        StartCoroutine(Util.Walk(skel.transform, new Vector3(cx + 0.3f, 0f, 72.6f), 8f, skel, null));
        StartCoroutine(Util.Walk(bat.transform, new Vector3(cx + 1.8f, 0f, 75.2f), 9f, bat, null));
        yield return new WaitForSeconds(1.9f);

        Dictionary<string, Subject> who = new Dictionary<string, Subject>();
        who["Костя"] = Subj(skel.transform, 1.4f, 3.6f, 1.4f, 0.4f);
        who["Бульк"] = Subj(slime.transform, 0.8f, 3.4f, -1.4f, 0.5f);
        who["Шуша"] = Subj(bat.transform, 1.7f, 3.4f, 1.2f, 0.3f);
        who["Принцесса"] = Subj(princess, 1.5f, 3.0f, 1.0f, 0.2f);
        who["Герой"] = Subj(Hero.transform, 1.5f, 3.0f, -1.0f, 0.2f);

        string[] a = StoryScript.Get(StoryId.StrikeA);
        yield return CineSay(Util.Slice(a, 0, 3), who, widePos, wideLook);

        // сеть падает на монстров
        Cam.Pan(widePos, wideLook, 4f);
        GameObject net = RatKit.RopeCage(transform, netC, 4.3f, 4.6f);
        net.transform.position = netC + Vector3.up * 5.2f;
        net.transform.localScale = new Vector3(1.1f, 0.05f, 1.1f);
        Sfx.Whoosh();
        float el = 0f;
        while (el < 0.55f)
        {
            el += Time.deltaTime;
            float k = Mathf.Clamp01(el / 0.55f);
            k = k * k;
            net.transform.position = netC + Vector3.up * Mathf.Lerp(5.2f, 0f, k);
            net.transform.localScale = new Vector3(1.1f - 0.1f * k, Mathf.Lerp(0.05f, 1f, k), 1.1f - 0.1f * k);
            yield return null;
        }
        net.transform.position = netC;
        net.transform.localScale = Vector3.one;
        slime.SetMoving(false); skel.SetMoving(false); bat.SetMoving(false);
        Sfx.Thump();
        Cam.Shake(0.5f, 0.35f);
        yield return new WaitForSeconds(0.5f);
        yield return CineSay(Util.Slice(a, 3, 5), who, widePos, wideLook);

        // крысы выбегают из норы и бегут кругами вокруг сети
        List<RatRunner> rats = new List<RatRunner>();
        for (int i = 0; i < 18; i++)
        {
            Vector3 sp = holePos + new Vector3(Random.Range(-1.2f, 1.2f), 0f, 1.2f + Random.Range(0f, 2.5f));
            RatRunner r = RatKit.RunnerRat(transform, sp, Random.Range(0.8f, 1.1f));
            float ang0 = Random.value * Mathf.PI * 2f;
            Vector3 ring = netC + new Vector3(Mathf.Cos(ang0), 0f, Mathf.Sin(ang0)) * 5.4f;
            r.GoTo(ring, Random.Range(8f, 11f));
            rats.Add(r);
            Sfx.Squeak(i % 3);
            if (i % 3 == 0) yield return new WaitForSeconds(0.12f);
        }
        yield return new WaitForSeconds(0.8f);
        for (int i = 0; i < rats.Count; i++)
        {
            Vector3 d = rats[i].transform.position - netC;
            rats[i].Circle(netC, 5.4f, (i % 2 == 0 ? 1f : -1f) * Random.Range(1.4f, 2.2f), Mathf.Atan2(d.z, d.x));
        }

        // Король выходит из норы
        GameObject kingGo = RatKit.Rat(transform, holePos + new Vector3(0f, 0f, 1.2f), 2.4f, true);
        RatRunner kr = kingGo.AddComponent<RatRunner>();
        NameTags.Add(kingGo.transform, "Крысиный король", 2.6f, new Color(1f, 0.85f, 0.4f));
        Sfx.Spawn();
        kr.hopHeight = 0.05f;
        kr.GoTo(new Vector3(cx, 0f, 62f), 5.5f);
        who["Крысиный король"] = Subj(kingGo.transform, 1.2f, 4.2f, 1.6f, 0.5f);
        yield return CineSay(Util.Slice(a, 5, 6), who, widePos, wideLook);
        while (!kr.arrived) yield return null;
        yield return CineSay(Util.Slice(a, 6, a.Length), who, widePos, wideLook);

        // сеть с монстрами утаскивают к норе
        Cam.Pan(widePos, wideLook, 4f);
        Cam.Shake(0.4f, 0.25f);
        slime.SetMoving(true); skel.SetMoving(true); bat.SetMoving(true);
        kr.GoTo(holePos + new Vector3(0f, 0f, 1.5f), 5f);
        Vector3 s0 = slime.transform.position, k0 = skel.transform.position, b0 = bat.transform.position;
        Vector3 end = holePos + new Vector3(0f, 0f, 2.4f);
        float dist = netC.z - end.z;
        float t = 0f, dur = dist / 6.5f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            Vector3 off = Vector3.back * dist * k;
            net.transform.position = netC + off;
            slime.transform.position = s0 + off;
            skel.transform.position = k0 + off;
            bat.transform.position = b0 + off;
            for (int i = 0; i < rats.Count; i++) rats[i].center = netC + off;
            yield return null;
        }
        yield return new WaitForSeconds(0.25f);
        Sfx.Thump();
        Destroy(net);
        slime.gameObject.SetActive(false);
        skel.gameObject.SetActive(false);
        bat.gameObject.SetActive(false);
        for (int i = 0; i < rats.Count; i++) rats[i].GoTo(holePos + new Vector3(Random.Range(-1f, 1f), 0f, 0.4f), 11f);
        yield return new WaitForSeconds(0.8f);
        for (int i = 0; i < rats.Count; i++) Destroy(rats[i].gameObject);
        Destroy(kingGo);
        Cam.Shake(0.6f, 0.4f);
        yield return new WaitForSeconds(0.9f);

        // герои остаются одни и решают вернуться
        princess.rotation = Hero.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        Cam.Pan(new Vector3(cx + 1.6f, 2.1f, 84f), new Vector3(cx + 0.4f, 1.5f, 88f), 1.4f);
        yield return new WaitForSeconds(0.7f);
        yield return CineSay(StoryScript.Get(StoryId.StrikeB), who, widePos, wideLook);

        yield return G.ui.FadeTo(1f, 0.6f);
        CinemaOff();
        G.freeze--;
        G.Go(ChapterId.Rats);
    }
}
