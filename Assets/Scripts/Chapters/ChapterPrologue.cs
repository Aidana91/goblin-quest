using System.Collections;
using UnityEngine;

// Пролог: луг перед пещерой. Найти Разговорник на пне и войти в пещеру.
public class ChapterPrologue : Chapter
{
    public override string MusicId { get { return "meadow"; } }
    public override string[] Prewarm { get { return new[] { "cave" }; } }

    static readonly Vector3 CaveMouth = new Vector3(0f, 0f, 29f);
    GameObject bookObj;
    float lastWarn = -10f;

    protected override void Build()
    {
        Lighting(new Color(0.62f, 0.66f, 0.78f), false, Color.white, 0f);
        Sun(new Vector3(50f, -30f, 0f), 1.1f, new Color(1f, 0.96f, 0.85f));
        MakeFollowCamera(new Color(0.55f, 0.78f, 0.95f), 6.5f, 0f);

        Material grass = Mats.Textured(Tex.Noise(128, new Color(0.18f, 0.46f, 0.16f), new Color(0.34f, 0.68f, 0.24f), 6, 3), Color.white, new Vector2(22f, 22f), 0.05f);
        Prims.Cube(transform, "Ground", new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 80f), grass, true);

        // невидимая ограда по краю луга
        Util.InvisibleWall(transform, new Vector3(0f, 3f, 37f), new Vector3(80f, 8f, 2f));
        Util.InvisibleWall(transform, new Vector3(0f, 3f, -37f), new Vector3(80f, 8f, 2f));
        Util.InvisibleWall(transform, new Vector3(37f, 3f, 0f), new Vector3(2f, 8f, 80f));
        Util.InvisibleWall(transform, new Vector3(-37f, 3f, 0f), new Vector3(2f, 8f, 80f));

        Random.InitState(3);
        // лес по краям
        int placed = 0;
        for (int tries = 0; tries < 400 && placed < 60; tries++)
        {
            Vector3 p = new Vector3(Random.Range(-35f, 35f), 0f, Random.Range(-35f, 36f));
            bool nearPath = Mathf.Abs(p.x) < 6f && p.z > -24f && p.z < 33f;
            bool nearStump = Util.FlatDist(p, new Vector3(-9f, 0f, -6f)) < 5f;
            if (nearPath || nearStump) continue;
            if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) < 17f && Random.value < 0.6f) continue;
            Props.Tree(transform, p, Random.Range(0.8f, 1.5f));
            placed++;
        }
        // цветы
        Color[] fl = { new Color(1f, 0.9f, 0.3f), new Color(1f, 0.5f, 0.7f), new Color(0.95f, 0.95f, 1f), new Color(0.7f, 0.5f, 1f) };
        for (int i = 0; i < 110; i++)
        {
            Vector3 p = new Vector3(Random.Range(-33f, 33f), 0.1f, Random.Range(-33f, 28f));
            Prims.Sphere(transform, "Flower", p, 0.22f, Mats.Make(fl[i % fl.Length], 0.2f));
        }
        // облака
        for (int i = 0; i < 7; i++)
        {
            Vector3 p = new Vector3(Random.Range(-50f, 50f), Random.Range(30f, 40f), Random.Range(-30f, 60f));
            Prims.Ellipsoid(transform, "Cloud", p, new Vector3(Random.Range(10f, 18f), 3f, Random.Range(5f, 8f)), Mats.Make(Color.white, 0f, 0.3f));
        }

        // пень с Разговорником
        Vector3 stump = new Vector3(-9f, 0f, -6f);
        GameObject st = Prims.Cyl(transform, "Stump", stump + Vector3.up * 0.4f, 1.5f, 0.8f, Mats.Make(new Color(0.42f, 0.28f, 0.14f)), true);
        Prims.Cyl(transform, "StumpTop", stump + Vector3.up * 0.81f, 1.3f, 0.03f, Mats.Make(new Color(0.7f, 0.55f, 0.3f)));
        bookObj = new GameObject("Phrasebook");
        bookObj.transform.SetParent(transform, false);
        bookObj.transform.position = stump + Vector3.up * 1.3f;
        Prims.Cube(bookObj.transform, "Cover", Vector3.zero, new Vector3(0.55f, 0.12f, 0.75f), Mats.Make(new Color(0.15f, 0.5f, 0.2f), 0.3f, 0.2f));
        Prims.Cube(bookObj.transform, "Pages", new Vector3(0.03f, 0f, 0f), new Vector3(0.48f, 0.1f, 0.7f), Mats.Make(new Color(0.95f, 0.9f, 0.75f)));
        Prims.PointLight(bookObj.transform, Vector3.up * 0.4f, new Color(1f, 0.9f, 0.5f), 1.2f, 6f);
        bookObj.AddComponent<Floaty>();
        NameTags.Add(bookObj.transform, "Разговорник", 0.8f, new Color(1f, 0.9f, 0.5f));
        Hotspot.Add(st, "прочитать Разговорник", () => G.Flow(ReadBook()), 3.4f, () => !GameState.Has("phrasebook"));

        BuildCaveMouth();

        MakeHero(new Vector3(0f, 0f, -20f), 0f, false);
        G.ui.Hud = true;
        G.ui.ShowFragments = false;
    }

    void BuildCaveMouth()
    {
        Material rock = Mats.Textured(Tex.Noise(64, new Color(0.25f, 0.24f, 0.27f), new Color(0.46f, 0.44f, 0.46f), 5, 9), Color.white, new Vector2(2f, 2f), 0.05f);
        Vector3 c = CaveMouth;
        // гора (без собственного коллайдера: у сферы он не растягивается и закрывал бы дорогу, поэтому ставим невидимые стенки)
        Prims.Ellipsoid(transform, "Mountain", new Vector3(c.x, 6f, c.z + 10f), new Vector3(46f, 30f, 22f), rock, false);
        Prims.Ellipsoid(transform, "RockL", new Vector3(c.x - 9f, 3f, c.z + 1f), new Vector3(9f, 8f, 7f), rock, false);
        Prims.Ellipsoid(transform, "RockR", new Vector3(c.x + 9f, 3f, c.z + 1f), new Vector3(9f, 8f, 7f), rock, false);
        Util.InvisibleWall(transform, new Vector3(c.x, 3f, c.z + 2.2f), new Vector3(60f, 8f, 2f));
        Util.InvisibleWall(transform, new Vector3(c.x - 9f, 3f, c.z), new Vector3(7f, 8f, 5f));
        Util.InvisibleWall(transform, new Vector3(c.x + 9f, 3f, c.z), new Vector3(7f, 8f, 5f));
        // арка и тёмный проём
        Prims.Cube(transform, "Opening", new Vector3(c.x, 2.4f, c.z + 0.4f), new Vector3(5.4f, 4.8f, 1.2f), Mats.Make(new Color(0.01f, 0.01f, 0.02f), 0f));
        Prims.Cube(transform, "PillarL", new Vector3(c.x - 3.2f, 2.8f, c.z - 0.2f), new Vector3(1.2f, 5.6f, 1.8f), rock);
        Prims.Cube(transform, "PillarR", new Vector3(c.x + 3.2f, 2.8f, c.z - 0.2f), new Vector3(1.2f, 5.6f, 1.8f), rock);
        Prims.Cube(transform, "Lintel", new Vector3(c.x, 5.6f, c.z - 0.2f), new Vector3(8.2f, 1.2f, 1.8f), rock);
        // череп-вывеска
        Prims.Sphere(transform, "Skull", new Vector3(c.x, 6.7f, c.z - 1.2f), 1.3f, Mats.Make(new Color(0.95f, 0.93f, 0.85f)));
        Prims.Sphere(transform, "EyeL", new Vector3(c.x - 0.28f, 6.8f, c.z - 1.8f), 0.32f, Mats.Make(Color.black));
        Prims.Sphere(transform, "EyeR", new Vector3(c.x + 0.28f, 6.8f, c.z - 1.8f), 0.32f, Mats.Make(Color.black));
        Props.Torch(transform, new Vector3(c.x - 5f, 0f, c.z - 2.5f));
        Props.Torch(transform, new Vector3(c.x + 5f, 0f, c.z - 2.5f));
        Prims.PointLight(transform, new Vector3(c.x, 2.5f, c.z - 1f), new Color(0.6f, 0.3f, 1f), 1.4f, 9f);
    }

    IEnumerator ReadBook()
    {
        Sfx.Pickup();
        yield return G.Say(StoryScript.Get(StoryId.Phrasebook));
        GameState.Set("phrasebook");
        if (bookObj != null) Destroy(bookObj);
        G.ui.Objective = "Иди ко входу в Пещеру монстров (на север, под череп)";
        G.Toast("Разговорник получен!");
    }

    public override IEnumerator Run()
    {
        G.ui.Objective = "Найди Разговорник гоблина на пне (налево от тебя) и нажми E";
        yield return ShowBanner("Пролог", "Луг перед Пещерой монстров", 2.4f);
        yield return G.Say(StoryScript.Get(StoryId.Prologue));

        while (true)
        {
            Vector3 hp = Hero.transform.position;
            bool near = hp.z > CaveMouth.z - 5f && Mathf.Abs(hp.x) < 5f;
            if (near && !G.busy)
            {
                if (GameState.Has("phrasebook")) break;
                if (Time.time - lastWarn > 4f)
                {
                    lastWarn = Time.time;
                    G.Toast("Без Разговорника в пещеру нельзя! Он лежит на пне слева.");
                    Hero.Teleport(new Vector3(hp.x, 0f, CaveMouth.z - 8f));
                }
            }
            yield return null;
        }

        G.busy = true;
        G.Go(ChapterId.Cave);
    }
}
