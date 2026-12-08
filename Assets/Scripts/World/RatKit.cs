using UnityEngine;

// Всё для крысиного логова, собранное из примитивов: крысы, Крысиный король, трон, сыр, мышеловки, клетка из верёвок.
public static class RatKit
{
    public static readonly Color Fur = new Color(0.52f, 0.46f, 0.44f);
    public static readonly Color KingFur = new Color(0.62f, 0.5f, 0.4f);

    // Крыса: нос смотрит вдоль +Z. scale 1 - обычная крыса, король обычно 2.2-2.6.
    public static GameObject Rat(Transform parent, Vector3 pos, float scale, bool king)
    {
        GameObject root = new GameObject(king ? "RatKing" : "Rat");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        Transform body = new GameObject("Body").transform;
        body.SetParent(root.transform, false);

        float k = scale;
        Material fur = Mats.Make(king ? KingFur : Fur, 0.1f);
        Material pink = Mats.Make(new Color(0.95f, 0.65f, 0.7f), 0.2f);
        Material dark = Mats.Make(new Color(0.04f, 0.03f, 0.03f), 0.5f);

        Prims.Ellipsoid(body, "Torso", new Vector3(0f, 0.28f * k, -0.05f * k), new Vector3(0.42f * k, 0.38f * k, 0.7f * k), fur);
        Prims.Ellipsoid(body, "Head", new Vector3(0f, 0.3f * k, 0.38f * k), new Vector3(0.3f * k, 0.28f * k, 0.36f * k), fur);
        Prims.Sphere(body, "Nose", new Vector3(0f, 0.28f * k, 0.57f * k), 0.09f * k, pink);
        Prims.Ellipsoid(body, "EarL", new Vector3(-0.12f * k, 0.48f * k, 0.3f * k), new Vector3(0.17f * k, 0.17f * k, 0.04f * k), pink);
        Prims.Ellipsoid(body, "EarR", new Vector3(0.12f * k, 0.48f * k, 0.3f * k), new Vector3(0.17f * k, 0.17f * k, 0.04f * k), pink);
        Prims.Sphere(body, "EyeL", new Vector3(-0.08f * k, 0.36f * k, 0.52f * k), 0.05f * k, dark);
        Prims.Sphere(body, "EyeR", new Vector3(0.08f * k, 0.36f * k, 0.52f * k), 0.05f * k, dark);
        GameObject tail = Prims.Cyl(body, "Tail", new Vector3(0f, 0.2f * k, -0.52f * k), 0.045f * k, 0.6f * k, pink);
        tail.transform.localRotation = Quaternion.Euler(75f, 0f, 0f);

        if (king)
        {
            Material gold = Mats.Make(new Color(1f, 0.85f, 0.25f), 0.6f, 0.3f);
            Material red = Mats.Make(new Color(0.75f, 0.1f, 0.15f), 0.2f);
            Prims.MeshObj(body, "Crown", Meshes.Frustum(0.12f * k, 0.15f * k, 0.12f * k, 12), new Vector3(0f, 0.42f * k, 0.36f * k), Quaternion.identity, Vector3.one, gold);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                Prims.MeshObj(body, "Spike" + i, Meshes.Cone(0.03f * k, 0.09f * k, 6),
                    new Vector3(Mathf.Cos(a) * 0.14f * k, 0.54f * k, 0.36f * k + Mathf.Sin(a) * 0.14f * k), Quaternion.identity, Vector3.one, gold);
            }
            GameObject cape = Prims.Cube(body, "Cape", new Vector3(0f, 0.3f * k, -0.28f * k), new Vector3(0.5f * k, 0.5f * k, 0.04f * k), red);
            cape.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            Prims.Cyl(body, "Scepter", new Vector3(0.3f * k, 0.3f * k, 0.15f * k), 0.04f * k, 0.6f * k, gold);
            Prims.Sphere(body, "ScepterTop", new Vector3(0.3f * k, 0.62f * k, 0.15f * k), 0.1f * k, Mats.Make(new Color(0.95f, 0.3f, 0.4f), 0.5f, 0.6f));
        }
        return root;
    }

    // Крыса, которая бегает или бродит (RatRunner)
    public static RatRunner RunnerRat(Transform parent, Vector3 pos, float scale)
    {
        GameObject r = Rat(parent, pos, scale, false);
        return r.AddComponent<RatRunner>();
    }

    // Клетка из верёвок: купол над основанием. groundCenter - центр основания.
    public static GameObject RopeCage(Transform parent, Vector3 groundCenter, float radius, float height)
    {
        GameObject root = new GameObject("RopeCage");
        root.transform.SetParent(parent, false);
        root.transform.position = groundCenter;
        Transform t = root.transform;
        Material rope = Mats.Make(new Color(0.66f, 0.52f, 0.3f), 0.05f);
        Material wood = Mats.Make(new Color(0.4f, 0.27f, 0.14f), 0.1f);
        Prims.Cyl(t, "Floor", new Vector3(0f, 0.04f, 0f), radius * 2f, 0.08f, wood);

        int n = 10;
        Vector3 apex = new Vector3(0f, height, 0f);
        Vector3[] baseRing = new Vector3[n];
        Vector3[] midRing = new Vector3[n];
        Vector3[] topRing = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            baseRing[i] = dir * radius + new Vector3(0f, 0.06f, 0f);
            midRing[i] = dir * radius * 0.7f + new Vector3(0f, height * 0.38f, 0f);
            topRing[i] = dir * radius * 0.38f + new Vector3(0f, height * 0.7f, 0f);
        }
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            Prims.Rope(t, baseRing[i], midRing[i], 0.06f, rope);
            Prims.Rope(t, midRing[i], topRing[i], 0.06f, rope);
            Prims.Rope(t, topRing[i], apex, 0.06f, rope);
            Prims.Rope(t, baseRing[i], baseRing[j], 0.05f, rope);
            Prims.Rope(t, midRing[i], midRing[j], 0.05f, rope);
            Prims.Rope(t, topRing[i], topRing[j], 0.05f, rope);
        }
        return root;
    }

    public static GameObject Cheese(Transform parent, Vector3 pos)
    {
        GameObject root = new GameObject("Cheese");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        Material yellow = Mats.Make(new Color(1f, 0.82f, 0.2f), 0.3f, 0.45f);
        Material hole = Mats.Make(new Color(0.8f, 0.55f, 0.08f), 0.2f);
        Prims.Cyl(root.transform, "Wheel", new Vector3(0f, 0.55f, 0f), 0.95f, 0.4f, yellow);
        Prims.Sphere(root.transform, "H1", new Vector3(0.2f, 0.75f, 0.1f), 0.17f, hole);
        Prims.Sphere(root.transform, "H2", new Vector3(-0.18f, 0.75f, -0.12f), 0.13f, hole);
        Prims.Sphere(root.transform, "H3", new Vector3(0.05f, 0.75f, -0.25f), 0.1f, hole);
        Prims.Sphere(root.transform, "H4", new Vector3(0.47f, 0.55f, 0f), 0.14f, hole);
        Prims.PointLight(root.transform, new Vector3(0f, 1.2f, 0f), new Color(1f, 0.9f, 0.4f), 0.9f, 5f);
        Floaty f = root.AddComponent<Floaty>();
        f.amp = 0.08f;
        f.spin = 50f;
        return root;
    }

    // Мышеловка: bar - дужка, которая захлопывается (Snap)
    public static GameObject Mousetrap(Transform parent, Vector3 pos, out Transform bar)
    {
        GameObject root = new GameObject("Mousetrap");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        Material wood = Mats.Make(new Color(0.58f, 0.38f, 0.2f), 0.2f);
        Material metal = Mats.Make(new Color(0.72f, 0.72f, 0.78f), 0.6f);
        Prims.Cube(root.transform, "Board", new Vector3(0f, 0.05f, 0f), new Vector3(1.2f, 0.1f, 0.75f), wood);
        Prims.Cube(root.transform, "Plate", new Vector3(0.3f, 0.11f, 0f), new Vector3(0.4f, 0.03f, 0.4f), metal);
        Prims.Sphere(root.transform, "Bait", new Vector3(0.3f, 0.22f, 0f), 0.2f, Mats.Make(new Color(1f, 0.85f, 0.25f), 0.3f, 1.0f));
        Transform b = new GameObject("Bar").transform;
        b.SetParent(root.transform, false);
        b.localPosition = new Vector3(-0.5f, 0.13f, 0f);
        Prims.Cube(b, "BarBody", new Vector3(0.5f, 0f, 0f), new Vector3(1.0f, 0.05f, 0.05f), metal);
        b.localRotation = Quaternion.Euler(0f, 0f, 95f);   // взведена
        bar = b;
        return root;
    }

    // Трон из золотых ложек и вилок: лицом к +Z. Верх подушки на высоте 1.4 м.
    public static GameObject Throne(Transform parent, Vector3 pos)
    {
        GameObject root = new GameObject("Throne");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        Transform t = root.transform;
        Material gold = Mats.Make(new Color(1f, 0.82f, 0.3f), 0.7f, 0.25f);
        Material velvet = Mats.Make(new Color(0.7f, 0.08f, 0.15f), 0.2f);
        Material stone = Mats.Make(new Color(0.45f, 0.4f, 0.38f), 0.1f);
        Prims.Cyl(t, "Step1", new Vector3(0f, 0.15f, 0f), 6.4f, 0.3f, stone, true);
        Prims.Cyl(t, "Step2", new Vector3(0f, 0.4f, 0f), 4.6f, 0.2f, stone, true);
        Prims.Cube(t, "Seat", new Vector3(0f, 0.85f, 0f), new Vector3(1.9f, 0.7f, 1.6f), gold);
        Prims.Cube(t, "Cushion", new Vector3(0f, 1.3f, 0.05f), new Vector3(1.7f, 0.22f, 1.4f), velvet);
        Prims.Cube(t, "Back", new Vector3(0f, 2.5f, -0.75f), new Vector3(2.0f, 3.6f, 0.22f), gold);
        Prims.Cube(t, "BackVelvet", new Vector3(0f, 2.4f, -0.62f), new Vector3(1.6f, 3.0f, 0.08f), velvet);
        Prims.Cube(t, "ArmL", new Vector3(-1.05f, 1.5f, 0f), new Vector3(0.24f, 0.5f, 1.5f), gold);
        Prims.Cube(t, "ArmR", new Vector3(1.05f, 1.5f, 0f), new Vector3(0.24f, 0.5f, 1.5f), gold);
        Prims.Sphere(t, "TopL", new Vector3(-0.9f, 4.4f, -0.75f), 0.45f, gold);
        Prims.Sphere(t, "TopR", new Vector3(0.9f, 4.4f, -0.75f), 0.45f, gold);
        Prims.PointLight(t, new Vector3(0f, 3.5f, 2.5f), new Color(1f, 0.85f, 0.5f), 1.4f, 14f);
        return root;
    }

    // Тёмная нора в стене (смотрит вдоль +Z)
    public static GameObject Hole(Transform parent, Vector3 pos, float yaw)
    {
        GameObject root = new GameObject("RatHole");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Prims.Ellipsoid(root.transform, "Dark", new Vector3(0f, 1.0f, 0f), new Vector3(3.0f, 2.2f, 0.5f), Mats.Make(new Color(0.01f, 0.01f, 0.01f), 0f));
        Material stone = Mats.Make(new Color(0.3f, 0.26f, 0.25f), 0.05f);
        for (int i = 0; i < 6; i++)
        {
            float a = Mathf.PI * (0.1f + i * 0.16f);
            Prims.Sphere(root.transform, "Rim" + i, new Vector3(Mathf.Cos(a) * 1.55f, 1.0f + Mathf.Sin(a) * 1.15f, 0.1f), 0.45f, stone);
        }
        return root;
    }
}

// Праздничные аксессуары для монстров на балу
public static class Costume
{
    public static GameObject TopHat(Color band)
    {
        GameObject root = new GameObject("TopHat");
        Material black = Mats.Make(new Color(0.07f, 0.07f, 0.09f), 0.5f);
        Prims.Cyl(root.transform, "Brim", new Vector3(0f, 0.02f, 0f), 0.62f, 0.04f, black);
        Prims.Cyl(root.transform, "Crown", new Vector3(0f, 0.25f, 0f), 0.4f, 0.46f, black);
        Prims.Cyl(root.transform, "Band", new Vector3(0f, 0.1f, 0f), 0.42f, 0.08f, Mats.Make(band, 0.3f));
        return root;
    }

    public static GameObject PartyHat(Color c)
    {
        GameObject root = new GameObject("PartyHat");
        Prims.MeshObj(root.transform, "Cone", Meshes.Cone(0.26f, 0.7f, 12), Vector3.zero, Quaternion.identity, Vector3.one, Mats.Make(c, 0.3f));
        Prims.Sphere(root.transform, "Pom", new Vector3(0f, 0.72f, 0f), 0.16f, Mats.Make(new Color(1f, 0.95f, 0.5f), 0.3f, 0.6f));
        root.AddComponent<Sway>().amp = 4f;
        return root;
    }

    public static GameObject Bow(Color c)
    {
        GameObject root = new GameObject("Bow");
        Material m = Mats.Make(c, 0.3f);
        Prims.Ellipsoid(root.transform, "WingL", new Vector3(-0.17f, 0.08f, 0f), new Vector3(0.3f, 0.2f, 0.12f), m);
        Prims.Ellipsoid(root.transform, "WingR", new Vector3(0.17f, 0.08f, 0f), new Vector3(0.3f, 0.2f, 0.12f), m);
        Prims.Sphere(root.transform, "Knot", new Vector3(0f, 0.08f, 0f), 0.14f, m);
        return root;
    }
}
