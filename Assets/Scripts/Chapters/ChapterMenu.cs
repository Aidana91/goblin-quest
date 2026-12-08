using System.Collections;
using UnityEngine;

// Главное меню: герой и монстры на лужайке, камера плавно кружит.
public class ChapterMenu : Chapter
{
    public override string MusicId { get { return "meadow"; } }
    public override string[] Prewarm { get { return new[] { "cave" }; } }

    Transform camT;
    Vector3 focus = new Vector3(0f, 1.4f, 0f);
    float ang = 200f;

    protected override void Build()
    {
        Lighting(new Color(0.55f, 0.52f, 0.72f), true, new Color(0.18f, 0.16f, 0.3f), 0.012f);
        Sun(new Vector3(40f, 150f, 0f), 0.9f, new Color(1f, 0.82f, 0.65f));
        Camera cam = MakeCamera(new Color(0.18f, 0.16f, 0.3f));
        camT = cam.transform;

        Material grass = Mats.Textured(Tex.Noise(128, new Color(0.14f, 0.34f, 0.16f), new Color(0.26f, 0.5f, 0.24f), 6, 5), Color.white, new Vector2(12f, 12f), 0.05f);
        Prims.Cube(transform, "Ground", new Vector3(0f, -0.5f, 0f), new Vector3(120f, 1f, 120f), grass);

        // Круглая площадка и костёр
        Prims.Cyl(transform, "Stage", new Vector3(0f, 0.04f, 0f), 11f, 0.08f, Mats.Make(new Color(0.4f, 0.34f, 0.28f), 0.1f));
        Props.Campfire(transform, new Vector3(0f, 0f, 0f));

        Random.InitState(11);
        for (int i = 0; i < 26; i++)
        {
            float a = i * Mathf.PI * 2f / 26f + Random.Range(-0.1f, 0.1f);
            float r = Random.Range(15f, 30f);
            Props.Tree(transform, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), Random.Range(0.9f, 1.5f));
        }
        for (int i = 0; i < 5; i++)
        {
            float a = i * 1.26f + 0.4f;
            Props.GlowMushroom(transform, new Vector3(Mathf.Cos(a) * 7f, 0f, Mathf.Sin(a) * 7f),
                i % 2 == 0 ? new Color(0.4f, 1f, 0.7f) : new Color(0.9f, 0.5f, 1f), 1.3f, true);
        }

        // Герой и монстры вокруг костра
        GameObject hero = new GameObject("Hero");
        hero.transform.SetParent(transform, false);
        hero.transform.position = new Vector3(0f, 0f, -3.6f);
        HumanoidRig rig = Characters.Hero(hero.transform);
        rig.dance = true;
        rig.danceSpeed = 2.2f;
        Util.LookAt(hero.transform, Vector3.zero);

        Monster slime = Monster.Create(Monster.Kind.Slime, transform, new Vector3(-3.6f, 0f, -0.5f), 90f);
        Monster skel = Monster.Create(Monster.Kind.Skeleton, transform, new Vector3(3.6f, 0f, -0.5f), -90f);
        Monster bat = Monster.Create(Monster.Kind.Bat, transform, new Vector3(0f, 0f, 3.8f), 180f);
        slime.gameObject.AddComponent<Dancer>().bounce = 0.12f;
        skel.gameObject.AddComponent<Dancer>().spin = 30f;
        bat.gameObject.AddComponent<Dancer>().bounce = 0.05f;
        NameTags.Add(slime.transform, "Бульк", 2.4f, Color.white);
        NameTags.Add(skel.transform, "Костя", 3.0f, Color.white);
        NameTags.Add(bat.transform, "Шуша", 3.4f, Color.white);

        G.ui.Menu = true;
    }

    public override IEnumerator Run()
    {
        G.ui.StartClicked = false;
        G.ui.QuitClicked = false;
        while (true)
        {
            if (G.ui.QuitClicked) { G.ui.QuitClicked = false; G.Quit(); }
            // Enter / Пробел тоже запускают игру
            if (G.ui.StartClicked || In.ConfirmKeyDown()) break;
            yield return null;
        }
        G.ui.Menu = false;
        GameState.Reset();
        G.Go(ChapterId.Prologue);
    }

    void LateUpdate()
    {
        if (camT == null) return;
        ang += 6f * Time.deltaTime;
        float r = 9.5f;
        camT.position = focus + new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad) * r, 2.4f, Mathf.Cos(ang * Mathf.Deg2Rad) * r);
        camT.LookAt(focus);
    }
}
