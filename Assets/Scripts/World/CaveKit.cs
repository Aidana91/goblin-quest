using System.Collections.Generic;
using UnityEngine;

// Предметы новых комнат пещеры: постер рок-группы и вещи Кости, ключи, стол для ужина,
// блестяшки Шуши и праздничные украшения. Всё собирается из простых фигур.
// Позиции задаются в мировых координатах (главы лежат в начале координат).
public static class CaveKit
{
    static Material M(Color c, float smooth = 0.2f, float emit = 0f) { return Mats.Make(c, smooth, emit); }

    static GameObject Root(Transform p, string name, Vector3 pos, float yaw = 0f)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(p, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return go;
    }

    // ---------- постер рок-группы «Ржавые Черепа» (картинка рисуется кодом) ----------

    static Texture2D posterTex;

    static Texture2D PosterTexture()
    {
        if (posterTex != null) return posterTex;
        const int W = 128, H = 176;
        Texture2D t = new Texture2D(W, H, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Point;
        Color[] px = new Color[W * H];
        Color top = new Color(0.32f, 0.05f, 0.35f), bottom = new Color(0.05f, 0.02f, 0.08f);
        Color bone = new Color(0.95f, 0.92f, 0.82f), black = new Color(0.04f, 0.03f, 0.05f);
        Color orange = new Color(1f, 0.5f, 0.1f), red = new Color(0.85f, 0.12f, 0.15f), yellow = new Color(1f, 0.9f, 0.2f);
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                float v = y / (float)(H - 1);
                Color c = Color.Lerp(bottom, top, v);

                // лучи за черепом
                float dx = x - 64f, dy = y - 108f;
                float ang = Mathf.Atan2(dy, dx);
                if (Mathf.Sin(ang * 9f) > 0.55f && dx * dx + dy * dy > 40f * 40f) c = Color.Lerp(c, orange, 0.55f);
                float r2 = dx * dx + dy * dy;
                if (r2 < 46f * 46f && r2 > 40f * 40f) c = orange;

                // череп: круг, челюсть, глазницы, нос, зубы
                bool skull = r2 < 34f * 34f;
                if (x > 44 && x < 84 && y > 62 && y < 84) skull = true;
                if (skull) c = bone;
                float ex1 = x - 52f, ex2 = x - 76f, ey = y - 106f;
                if (ex1 * ex1 + ey * ey < 10f * 10f || ex2 * ex2 + ey * ey < 10f * 10f) c = black;
                if (ex1 * ex1 + ey * ey < 4f * 4f || ex2 * ex2 + ey * ey < 4f * 4f) c = red;
                if (y > 84 && y < 94 && Mathf.Abs(x - 64f) < (94f - y) * 0.5f + 1f) c = black;
                if (y > 62 && y < 76 && x > 48 && x < 80 && (x % 6) == 0) c = black;

                // молнии по бокам
                if (Mathf.Abs((x - 14f) - (y - 40f) * 0.5f * Mathf.Sin(y * 0.35f)) < 3f && y > 30 && y < 150) c = yellow;
                if (Mathf.Abs((x - 114f) + (y - 40f) * 0.5f * Mathf.Sin(y * 0.35f)) < 3f && y > 30 && y < 150) c = yellow;

                // нижняя красная плашка с «буквами»
                if (y < 24) c = red;
                if (y > 6 && y < 18 && x > 10 && x < 118 && ((x / 5) % 2 == 0) && ((x * 7 + y) % 11 != 0)) c = bone;
                // рамка
                if (x < 3 || x > W - 4 || y < 3 || y > H - 4) c = black;
                px[y * W + x] = c;
            }
        }
        t.SetPixels(px);
        t.Apply(false);
        posterTex = t;
        return t;
    }

    // Большой постер. yaw: куда смотрит лицевая сторона (0 - в сторону +z).
    public static GameObject Poster(Transform p, Vector3 pos, float yaw)
    {
        GameObject root = Root(p, "Poster", pos, yaw);
        Material pic = Mats.Textured(PosterTexture(), Color.white, Vector2.one, 0.1f);
        Prims.Cube(root.transform, "Pic", Vector3.zero, new Vector3(3.6f, 4.9f, 0.08f), pic);
        Material frame = M(new Color(0.08f, 0.06f, 0.06f), 0.1f);
        Prims.Cube(root.transform, "FrameL", new Vector3(-1.85f, 0f, 0f), new Vector3(0.12f, 5.1f, 0.14f), frame);
        Prims.Cube(root.transform, "FrameR", new Vector3(1.85f, 0f, 0f), new Vector3(0.12f, 5.1f, 0.14f), frame);
        Prims.Cube(root.transform, "FrameT", new Vector3(0f, 2.5f, 0f), new Vector3(3.8f, 0.12f, 0.14f), frame);
        Prims.Cube(root.transform, "FrameB", new Vector3(0f, -2.5f, 0f), new Vector3(3.8f, 0.12f, 0.14f), frame);
        Prims.PointLight(root.transform, new Vector3(0f, 0f, 1.6f), new Color(1f, 0.55f, 0.35f), 0.9f, 7f);
        return root;
    }

    // ---------- ключ ----------

    // Золотой ключ, лежащий плашмя; кольцо в сторону -x.
    public static GameObject Key(Transform p, Vector3 pos, float scale, bool light)
    {
        GameObject root = Root(p, "Key", pos);
        Material gold = M(new Color(1f, 0.82f, 0.2f), 0.7f, 0.9f);
        float s = scale;
        for (int i = 0; i < 10; i++)
        {
            float a = i * Mathf.PI * 2f / 10f;
            GameObject c = Prims.Cube(root.transform, "Ring", new Vector3(-0.5f * s + Mathf.Cos(a) * 0.19f * s, 0f, Mathf.Sin(a) * 0.19f * s),
                new Vector3(0.11f * s, 0.08f * s, 0.11f * s), gold);
            c.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
        }
        Prims.Cube(root.transform, "Shaft", new Vector3(0.05f * s, 0f, 0f), new Vector3(0.95f * s, 0.08f * s, 0.08f * s), gold);
        Prims.Cube(root.transform, "Tooth1", new Vector3(0.42f * s, 0f, -0.1f * s), new Vector3(0.1f * s, 0.08f * s, 0.22f * s), gold);
        Prims.Cube(root.transform, "Tooth2", new Vector3(0.27f * s, 0f, -0.08f * s), new Vector3(0.1f * s, 0.08f * s, 0.17f * s), gold);
        if (light) Prims.PointLight(root.transform, new Vector3(0f, 0.5f * s, 0f), new Color(1f, 0.85f, 0.4f), 0.9f, 3.5f);
        return root;
    }

    // Ключ на спине монстра: стоит торчком, плоскостью назад (-z родителя).
    public static GameObject KeyOnBack(Transform monster, Vector3 localPos)
    {
        GameObject k = Key(monster, Vector3.zero, 1.15f, true);
        k.transform.localPosition = localPos;
        k.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 25f, 0f);
        return k;
    }

    // ---------- мебель и вещи ----------

    public static GameObject Table(Transform p, Vector3 pos, Vector3 size, float yaw = 0f)
    {
        GameObject root = Root(p, "Table", pos, yaw);
        Material wood = M(new Color(0.42f, 0.26f, 0.13f), 0.25f);
        Prims.Cube(root.transform, "Top", new Vector3(0f, 0.9f, 0f), new Vector3(size.x, 0.12f, size.z), wood);
        float lx = size.x * 0.5f - 0.15f, lz = size.z * 0.5f - 0.15f;
        for (int i = 0; i < 4; i++)
            Prims.Cube(root.transform, "Leg", new Vector3((i % 2 == 0 ? -1 : 1) * lx, 0.42f, (i < 2 ? -1 : 1) * lz), new Vector3(0.14f, 0.84f, 0.14f), wood);
        return root;
    }

    public static GameObject Amp(Transform p, Vector3 pos, float yaw)
    {
        GameObject root = Root(p, "Amp", pos, yaw);
        Material black = M(new Color(0.07f, 0.07f, 0.08f), 0.3f);
        Prims.Cube(root.transform, "Body", new Vector3(0f, 0.8f, 0f), new Vector3(1.5f, 1.6f, 0.8f), black);
        Material grill = M(new Color(0.2f, 0.2f, 0.22f), 0.1f);
        Prims.Cube(root.transform, "Grill", new Vector3(0f, 0.7f, 0.41f), new Vector3(1.3f, 1.1f, 0.04f), grill);
        for (int i = 0; i < 5; i++)
            Prims.Cyl(root.transform, "Knob", new Vector3(-0.5f + i * 0.25f, 1.42f, 0.41f), 0.12f, 0.08f, M(new Color(0.9f, 0.9f, 0.85f), 0.5f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Prims.Sphere(root.transform, "Led", new Vector3(0.62f, 1.42f, 0.42f), 0.08f, M(new Color(1f, 0.2f, 0.15f), 0.2f, 1.6f));
        return root;
    }

    public static GameObject Drums(Transform p, Vector3 pos, float yaw)
    {
        GameObject root = Root(p, "Drums", pos, yaw);
        Material red = M(new Color(0.7f, 0.1f, 0.12f), 0.5f);
        Material chrome = M(new Color(0.75f, 0.75f, 0.8f), 0.8f);
        Material gold = M(new Color(1f, 0.8f, 0.3f), 0.8f, 0.3f);
        GameObject kick = Prims.Cyl(root.transform, "Kick", new Vector3(0f, 0.6f, 0f), 1.2f, 0.7f, red);
        kick.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        GameObject t1 = Prims.Cyl(root.transform, "Tom1", new Vector3(-0.45f, 1.35f, 0.1f), 0.55f, 0.32f, red);
        t1.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
        GameObject t2 = Prims.Cyl(root.transform, "Tom2", new Vector3(0.45f, 1.35f, 0.1f), 0.55f, 0.32f, red);
        t2.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
        Prims.Cyl(root.transform, "Snare", new Vector3(-1.1f, 0.95f, 0.8f), 0.6f, 0.26f, chrome);
        Prims.Cyl(root.transform, "StandL", new Vector3(-1.1f, 0.45f, 0.8f), 0.05f, 0.9f, chrome);
        Prims.Cyl(root.transform, "CymbalPole", new Vector3(1.3f, 1.0f, -0.1f), 0.05f, 2.0f, chrome);
        Prims.Cyl(root.transform, "Cymbal", new Vector3(1.3f, 2.0f, -0.1f), 0.95f, 0.03f, gold);
        Prims.Cyl(root.transform, "CymbalPole2", new Vector3(-1.3f, 1.1f, -0.2f), 0.05f, 2.2f, chrome);
        Prims.Cyl(root.transform, "Cymbal2", new Vector3(-1.3f, 2.2f, -0.2f), 0.8f, 0.03f, gold);
        return root;
    }

    public static GameObject Guitar(Transform p, Vector3 pos, float yaw, Color body)
    {
        GameObject root = Root(p, "Guitar", pos, yaw);
        Material b = M(body, 0.6f);
        Material neck = M(new Color(0.25f, 0.15f, 0.08f), 0.3f);
        GameObject g = new GameObject("Tilt");
        g.transform.SetParent(root.transform, false);
        g.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
        Prims.Ellipsoid(g.transform, "Body", new Vector3(0f, 0.55f, 0f), new Vector3(0.75f, 0.9f, 0.16f), b);
        Prims.Ellipsoid(g.transform, "Body2", new Vector3(0f, 1.05f, 0f), new Vector3(0.55f, 0.6f, 0.16f), b);
        Prims.Cube(g.transform, "Neck", new Vector3(0f, 1.9f, 0f), new Vector3(0.14f, 1.4f, 0.08f), neck);
        Prims.Cube(g.transform, "Head", new Vector3(0f, 2.7f, 0f), new Vector3(0.22f, 0.32f, 0.06f), neck);
        Prims.Cube(g.transform, "Strings", new Vector3(0f, 1.7f, 0.05f), new Vector3(0.05f, 2.0f, 0.01f), M(new Color(0.9f, 0.9f, 0.9f), 0.8f));
        return root;
    }

    public static GameObject Bed(Transform p, Vector3 pos, float yaw)
    {
        GameObject root = Root(p, "Bed", pos, yaw);
        Prims.Cube(root.transform, "Frame", new Vector3(0f, 0.25f, 0f), new Vector3(2.4f, 0.5f, 1.3f), M(new Color(0.2f, 0.17f, 0.2f), 0.2f));
        Prims.Cube(root.transform, "Mattress", new Vector3(0f, 0.6f, 0f), new Vector3(2.3f, 0.25f, 1.2f), M(new Color(0.35f, 0.12f, 0.4f), 0.3f));
        Prims.Ellipsoid(root.transform, "Pillow", new Vector3(-0.8f, 0.85f, 0f), new Vector3(0.7f, 0.25f, 0.5f), M(new Color(0.95f, 0.93f, 0.85f), 0.3f));
        return root;
    }

    // Вывеска у двери (текст рисует интерфейс через NameTags).
    public static GameObject Sign(Transform p, Vector3 pos, float yaw, string text, Color col, float width = 1.1f)
    {
        GameObject root = Root(p, "Sign", pos, yaw);
        Prims.Cube(root.transform, "Plate", new Vector3(0f, 0f, 0f), new Vector3(width, 0.6f, 0.08f), M(new Color(0.3f, 0.2f, 0.1f), 0.2f));
        Prims.Cube(root.transform, "Face", new Vector3(0f, 0f, 0.05f), new Vector3(width - 0.15f, 0.45f, 0.02f), M(col, 0.2f, 0.25f));
        NameTags.Add(root.transform, text, 0.1f, Color.white);
        return root;
    }

    // ---------- блестяшки Шуши ----------

    // Россыпь блестящих вещей по комнате. min/max - углы комнаты в мире, skip - место для ключа (его не засыпаем).
    public static GameObject ShinyHoard(Transform p, Vector3 min, Vector3 max, Vector3 skip, int seed)
    {
        GameObject root = Root(p, "Shiny", Vector3.zero);
        Random.InitState(seed);
        Color goldC = new Color(1f, 0.8f, 0.25f), silverC = new Color(0.85f, 0.88f, 0.95f);
        Color[] gemC =
        {
            new Color(0.9f, 0.2f, 0.4f), new Color(0.25f, 0.6f, 1f), new Color(0.3f, 1f, 0.6f), new Color(0.8f, 0.4f, 1f)
        };
        Material gold = M(goldC, 0.8f, 0.5f);
        Material silver = M(silverC, 0.9f, 0.4f);
        Material[] gems = new Material[gemC.Length];
        for (int i = 0; i < gemC.Length; i++) gems[i] = M(gemC[i], 0.8f, 0.9f);

        // большая куча сокровищ в углу
        Vector3 heap = new Vector3(max.x - 3.2f, 0f, max.z - 3.2f);
        Prims.Ellipsoid(root.transform, "Heap", heap + Vector3.up * 0.7f, new Vector3(4.2f, 1.6f, 4.2f), gold);
        for (int i = 0; i < 12; i++)
        {
            Vector3 q = heap + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.9f, 1.5f), Random.Range(-1.6f, 1.6f));
            Prims.Sphere(root.transform, "Gem", q, Random.Range(0.18f, 0.34f), gems[i % gems.Length]);
        }

        int placed = 0, guard = 0;
        while (placed < 46 && guard < 400)
        {
            guard++;
            Vector3 q = new Vector3(Random.Range(min.x + 1f, max.x - 1f), 0f, Random.Range(min.z + 1f, max.z - 1f));
            if (Util.FlatDist(q, skip) < 2.4f) continue;
            if (Util.FlatDist(q, heap) < 2.8f) continue;
            placed++;
            int kind = Random.Range(0, 6);
            switch (kind)
            {
                case 0:   // стопка монет
                    for (int h = 0; h < Random.Range(2, 6); h++)
                        Prims.Cyl(root.transform, "Coin", q + Vector3.up * (0.04f + h * 0.07f), 0.42f, 0.06f, gold);
                    break;
                case 1:   // драгоценный камень (без своего света: в комнате и так много огней)
                    {
                        GameObject g = Prims.Ellipsoid(root.transform, "Gem", q + Vector3.up * 0.25f, new Vector3(0.38f, 0.55f, 0.38f), gems[Random.Range(0, gems.Length)]);
                        g.transform.localRotation = Quaternion.Euler(Random.Range(-20f, 20f), Random.Range(0f, 360f), Random.Range(-20f, 20f));
                        break;
                    }
                case 2:   // ложка или вилка
                    {
                        GameObject s = Prims.Cube(root.transform, "Spoon", q + Vector3.up * 0.03f, new Vector3(0.1f, 0.03f, 0.7f), silver);
                        s.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 180f), 0f);
                        Prims.Ellipsoid(s.transform, "Bowl", new Vector3(0f, 0f, 0.45f), new Vector3(1.6f, 1.5f, 0.35f), silver);
                        break;
                    }
                case 3:   // кубок
                    Prims.MeshObj(root.transform, "Cup", Meshes.Frustum(0.28f, 0.16f, 0.55f, 10), q, Quaternion.identity, Vector3.one, gold);
                    break;
                case 4:   // зеркальце на ребре
                    {
                        GameObject m = Prims.Cyl(root.transform, "Mirror", q + Vector3.up * 0.45f, 0.8f, 0.04f, silver);
                        m.transform.localRotation = Quaternion.Euler(80f, Random.Range(0f, 360f), 0f);
                        break;
                    }
                default:  // жемчужины
                    for (int h = 0; h < 4; h++)
                        Prims.Sphere(root.transform, "Pearl", q + new Vector3(Random.Range(-0.25f, 0.25f), 0.12f, Random.Range(-0.25f, 0.25f)), 0.2f,
                            M(new Color(0.97f, 0.95f, 0.98f), 0.9f, 0.5f));
                    break;
            }
        }

        // мишура под потолком
        for (int i = 0; i < 4; i++)
        {
            float z = Mathf.Lerp(min.z + 2f, max.z - 2f, i / 3f);
            Garland(root.transform, new Vector3(min.x + 0.4f, 5.3f, z), new Vector3(max.x - 0.4f, 5.3f, z), 0.7f, 9, new[] { silverC, goldC, gemC[0], gemC[1] });
        }

        // цветные огоньки отражаются в блестяшках
        Prims.PointLight(root.transform, heap + Vector3.up * 2.2f, new Color(1f, 0.85f, 0.4f), 1.4f, 9f);
        Prims.PointLight(root.transform, new Vector3(min.x + 3f, 2.4f, min.z + 3f), new Color(0.6f, 0.7f, 1f), 1.1f, 8f);
        return root;
    }

    // ---------- праздник ----------

    // Гирлянда с флажками между двумя точками (в мире).
    public static GameObject Garland(Transform p, Vector3 a, Vector3 b, float sag, int flags, Color[] cols)
    {
        GameObject root = Root(p, "Garland", Vector3.zero);
        Material rope = M(new Color(0.25f, 0.2f, 0.15f), 0.1f);
        int n = Mathf.Max(4, flags + 1);
        Vector3 prev = a;
        for (int i = 1; i <= n; i++)
        {
            float t = i / (float)n;
            Vector3 q = Vector3.Lerp(a, b, t);
            q.y -= Mathf.Sin(t * Mathf.PI) * sag;
            Prims.Rope(root.transform, prev, q, 0.04f, rope);
            if (i < n)
            {
                Color c = cols[i % cols.Length];
                GameObject f = Prims.Cube(root.transform, "Flag", q + Vector3.down * 0.22f, new Vector3(0.34f, 0.34f, 0.02f), M(c, 0.2f, 0.45f));
                f.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            prev = q;
        }
        return root;
    }

    // Воздушный шарик на ниточке: начало координат у земли, шарик покачивается.
    public static GameObject Balloon(Transform p, Vector3 pos, Color c, float height)
    {
        GameObject root = Root(p, "Balloon", pos);
        Prims.Cyl(root.transform, "String", new Vector3(0f, height * 0.5f, 0f), 0.015f, height, M(new Color(0.95f, 0.95f, 0.95f), 0.1f));
        Prims.Ellipsoid(root.transform, "Ball", new Vector3(0f, height + 0.4f, 0f), new Vector3(0.75f, 0.9f, 0.75f), M(c, 0.8f, 0.35f));
        Sway sw = root.AddComponent<Sway>();
        sw.amp = 3.5f;
        sw.speed = 1.4f;
        return root;
    }

    public static GameObject Cake(Transform p, Vector3 pos)
    {
        GameObject root = Root(p, "Cake", pos);
        Prims.Cyl(root.transform, "Plate", new Vector3(0f, 0.02f, 0f), 1.6f, 0.04f, M(new Color(0.9f, 0.9f, 0.95f), 0.7f));
        Prims.Cyl(root.transform, "L1", new Vector3(0f, 0.22f, 0f), 1.3f, 0.36f, M(new Color(0.95f, 0.5f, 0.65f), 0.4f));
        Prims.Cyl(root.transform, "L2", new Vector3(0f, 0.56f, 0f), 1.0f, 0.32f, M(new Color(1f, 0.95f, 0.85f), 0.4f));
        Prims.Cyl(root.transform, "L3", new Vector3(0f, 0.87f, 0f), 0.7f, 0.3f, M(new Color(0.95f, 0.5f, 0.65f), 0.4f));
        for (int i = 0; i < 5; i++)
        {
            float a = i * Mathf.PI * 2f / 5f;
            Vector3 q = new Vector3(Mathf.Cos(a) * 0.22f, 1.14f, Mathf.Sin(a) * 0.22f);
            Prims.Cyl(root.transform, "Candle", q, 0.05f, 0.24f, M(new Color(0.4f, 0.7f, 1f), 0.3f));
            Prims.Ellipsoid(root.transform, "Flame", q + Vector3.up * 0.2f, new Vector3(0.06f, 0.12f, 0.06f), M(new Color(1f, 0.7f, 0.2f), 0f, 1.8f));
        }
        Prims.PointLight(root.transform, new Vector3(0f, 1.6f, 0f), new Color(1f, 0.75f, 0.4f), 0.9f, 6f);
        return root;
    }

    public static GameObject GiftBox(Transform p, Vector3 pos, float size, Color c)
    {
        GameObject root = Root(p, "Gift", pos);
        Material box = M(c, 0.4f, 0.15f);
        Material rib = M(new Color(1f, 0.9f, 0.4f), 0.6f, 0.4f);
        Prims.Cube(root.transform, "Box", new Vector3(0f, size * 0.5f, 0f), Vector3.one * size, box);
        Prims.Cube(root.transform, "Lid", new Vector3(0f, size * 1.02f, 0f), new Vector3(size * 1.1f, size * 0.12f, size * 1.1f), box);
        Prims.Cube(root.transform, "RibA", new Vector3(0f, size * 0.55f, 0f), new Vector3(size * 0.16f, size * 1.1f, size * 1.04f), rib);
        Prims.Cube(root.transform, "RibB", new Vector3(0f, size * 0.55f, 0f), new Vector3(size * 1.04f, size * 1.1f, size * 0.16f), rib);
        Prims.Ellipsoid(root.transform, "BowL", new Vector3(-size * 0.2f, size * 1.18f, 0f), new Vector3(size * 0.4f, size * 0.26f, size * 0.2f), rib);
        Prims.Ellipsoid(root.transform, "BowR", new Vector3(size * 0.2f, size * 1.18f, 0f), new Vector3(size * 0.4f, size * 0.26f, size * 0.2f), rib);
        return root;
    }

    // Праздничный стол: миски с супом, свечи. size - длина по z и ширина по x.
    public static GameObject DinnerTable(Transform p, Vector3 pos, float length, float width)
    {
        GameObject root = Root(p, "DinnerTable", pos);
        Table(root.transform, Vector3.zero, new Vector3(width, 0f, length));
        GameObject dishes = Root(root.transform, "Dishes", Vector3.zero);   // посуду потом убирают под торт
        Material bowl = M(new Color(0.25f, 0.18f, 0.12f), 0.3f);
        Material soup = M(new Color(0.4f, 0.9f, 0.3f), 0.6f, 0.9f);
        for (int i = 0; i < 4; i++)
        {
            float z = -length * 0.5f + 1.2f + i * (length - 2.4f) / 3f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 q = new Vector3(side * width * 0.28f, 0.98f, z);
                Prims.Cyl(dishes.transform, "Bowl", q, 0.55f, 0.16f, bowl);
                Prims.Cyl(dishes.transform, "Soup", q + Vector3.up * 0.07f, 0.44f, 0.02f, soup);
            }
        }
        Prims.Cyl(dishes.transform, "Candle", new Vector3(0f, 1.15f, 0f), 0.09f, 0.4f, M(new Color(1f, 0.95f, 0.8f), 0.3f));
        Prims.Ellipsoid(dishes.transform, "Flame", new Vector3(0f, 1.4f, 0f), new Vector3(0.1f, 0.18f, 0.1f), M(new Color(1f, 0.7f, 0.2f), 0f, 1.8f));
        Prims.PointLight(root.transform, new Vector3(0f, 1.9f, 0f), new Color(1f, 0.8f, 0.5f), 1.1f, 9f);
        return root;
    }
}
