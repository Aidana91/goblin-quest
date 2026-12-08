using UnityEngine;

// Мерцание света (факелы, костёр)
public class Flicker : MonoBehaviour
{
    public Light target;
    public float baseIntensity = 1.5f;
    public float amount = 0.25f;
    float seed;

    void Start() { seed = Random.value * 100f; if (target == null) target = GetComponent<Light>(); }

    void Update()
    {
        if (target == null) return;
        target.intensity = baseIntensity * (1f - amount + amount * 2f * Mathf.PerlinNoise(Time.time * 7f, seed));
    }
}

// Лёгкое покачивание и вращение (книга, ключ, колокольчик)
public class Floaty : MonoBehaviour
{
    public float amp = 0.1f, speed = 2f, spin = 40f;
    float baseY, ph;

    void Start() { baseY = transform.localPosition.y; ph = Random.value * 6f; }

    void Update()
    {
        Vector3 p = transform.localPosition;
        p.y = baseY + Mathf.Sin(Time.time * speed + ph) * amp;
        transform.localPosition = p;
        transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
    }
}

// Реквизит: всё собирается из примитивов.
public static class Props
{
    public static GameObject Torch(Transform p, Vector3 pos)
    {
        GameObject root = new GameObject("Torch");
        root.transform.SetParent(p, false);
        root.transform.localPosition = pos;
        Prims.Cyl(root.transform, "Pole", new Vector3(0f, 0.65f, 0f), 0.12f, 1.3f, Mats.Make(new Color(0.35f, 0.22f, 0.1f)));
        Prims.Cyl(root.transform, "Bowl", new Vector3(0f, 1.35f, 0f), 0.34f, 0.14f, Mats.Make(new Color(0.15f, 0.12f, 0.1f)));
        Prims.Ellipsoid(root.transform, "Flame", new Vector3(0f, 1.6f, 0f), new Vector3(0.28f, 0.42f, 0.28f), Mats.Make(new Color(1f, 0.6f, 0.15f), 0f, 1.5f));
        Light l = Prims.PointLight(root.transform, new Vector3(0f, 1.9f, 0f), new Color(1f, 0.62f, 0.3f), 1.7f, 12f);
        Flicker f = l.gameObject.AddComponent<Flicker>();
        f.target = l;
        f.baseIntensity = 1.7f;
        return root;
    }

    public static GameObject Campfire(Transform p, Vector3 pos)
    {
        GameObject root = new GameObject("Campfire");
        root.transform.SetParent(p, false);
        root.transform.localPosition = pos;
        Material wood = Mats.Make(new Color(0.3f, 0.18f, 0.08f));
        for (int i = 0; i < 4; i++)
        {
            float a = i * 90f + 20f;
            Prims.Cyl(root.transform, "Log", new Vector3(0f, 0.18f, 0f), 0.16f, 1.1f, wood)
                .transform.localRotation = Quaternion.Euler(70f, a, 0f);
        }
        Prims.Ellipsoid(root.transform, "Flame", new Vector3(0f, 0.6f, 0f), new Vector3(0.6f, 0.9f, 0.6f), Mats.Make(new Color(1f, 0.55f, 0.1f), 0f, 1.6f));
        Light l = Prims.PointLight(root.transform, new Vector3(0f, 1.3f, 0f), new Color(1f, 0.6f, 0.25f), 2.2f, 16f);
        Flicker f = l.gameObject.AddComponent<Flicker>();
        f.target = l;
        f.baseIntensity = 2.2f;
        return root;
    }

    public static GameObject GlowMushroom(Transform p, Vector3 pos, Color glow, float size, bool light)
    {
        GameObject root = new GameObject("Mushroom");
        root.transform.SetParent(p, false);
        root.transform.localPosition = pos;
        Prims.Cyl(root.transform, "Stem", new Vector3(0f, 0.2f * size, 0f), 0.14f * size, 0.4f * size, Mats.Make(new Color(0.85f, 0.85f, 0.8f)));
        Prims.Ellipsoid(root.transform, "Cap", new Vector3(0f, 0.45f * size, 0f), new Vector3(0.6f, 0.34f, 0.6f) * size, Mats.Make(glow, 0.3f, 1.4f));
        if (light) Prims.PointLight(root.transform, new Vector3(0f, 0.9f * size, 0f), glow, 0.9f, 5.5f);
        return root;
    }

    public static GameObject Crystal(Transform p, Vector3 pos, Color c, float size)
    {
        GameObject root = new GameObject("Crystal");
        root.transform.SetParent(p, false);
        root.transform.localPosition = pos;
        Material m = Mats.Make(c, 0.6f, 1.2f);
        Mesh cone = Meshes.Frustum(0.18f * size, 0.02f * size, 1f * size, 5);
        Prims.MeshObj(root.transform, "C1", cone, Vector3.zero, Quaternion.Euler(0f, 0f, 0f), Vector3.one, m);
        Prims.MeshObj(root.transform, "C2", cone, new Vector3(0.2f * size, 0f, 0.05f), Quaternion.Euler(0f, 0f, -18f), new Vector3(0.8f, 0.7f, 0.8f), m);
        Prims.MeshObj(root.transform, "C3", cone, new Vector3(-0.18f * size, 0f, -0.05f), Quaternion.Euler(0f, 0f, 20f), new Vector3(0.7f, 0.6f, 0.7f), m);
        Prims.PointLight(root.transform, new Vector3(0f, 0.6f * size, 0f), c, 1f, 7f);
        return root;
    }

    static Mesh unitCone;

    // Все сталактиты и сталагмиты делят один меш, меняется только масштаб.
    public static GameObject Stalagmite(Transform p, Vector3 pos, float h, bool hanging, Material m)
    {
        if (unitCone == null) unitCone = Meshes.Cone(0.28f, 1f, 8);
        return Prims.MeshObj(p, hanging ? "Stalactite" : "Stalagmite", unitCone, pos,
            hanging ? Quaternion.Euler(180f, 0f, 0f) : Quaternion.identity, new Vector3(h, h, h), m);
    }

    public static GameObject Bone(Transform p, Vector3 pos, float yaw)
    {
        GameObject root = new GameObject("Bone");
        root.transform.SetParent(p, false);
        root.transform.localPosition = pos;
        root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Material m = Mats.Make(new Color(0.96f, 0.93f, 0.8f), 0.2f, 0.35f);
        GameObject shaft = Prims.Cyl(root.transform, "Shaft", new Vector3(0f, 0.12f, 0f), 0.13f, 0.8f, m);
        shaft.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Prims.Sphere(root.transform, "EndA", new Vector3(-0.4f, 0.12f, 0.07f), 0.2f, m);
        Prims.Sphere(root.transform, "EndB", new Vector3(-0.4f, 0.12f, -0.07f), 0.2f, m);
        Prims.Sphere(root.transform, "EndC", new Vector3(0.4f, 0.12f, 0.07f), 0.2f, m);
        Prims.Sphere(root.transform, "EndD", new Vector3(0.4f, 0.12f, -0.07f), 0.2f, m);
        Prims.PointLight(root.transform, new Vector3(0f, 0.8f, 0f), new Color(1f, 0.97f, 0.85f), 0.9f, 4.5f);
        return root;
    }

    // Колокольчик на подставке. size: 0 малый, 1 средний, 2 большой.
    public static GameObject Bell(Transform p, Vector3 pos, int size, Color tint)
    {
        float k = 0.7f + size * 0.35f;
        GameObject root = new GameObject("Bell" + size);
        root.transform.SetParent(p, false);
        root.transform.localPosition = pos;
        Material wood = Mats.Make(new Color(0.35f, 0.22f, 0.1f));
        Prims.Cyl(root.transform, "Post", new Vector3(0f, 1f, 0f), 0.14f, 2f, wood);
        Prims.Cube(root.transform, "Beam", new Vector3(0f, 2.05f, 0f), new Vector3(0.12f, 0.12f, 1.0f * k), wood);
        GameObject bell = new GameObject("BellBody");
        bell.transform.SetParent(root.transform, false);
        bell.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        Material gold = Mats.Make(tint, 0.6f, 0.45f);
        Prims.MeshObj(bell.transform, "Shell", Meshes.Frustum(0.42f * k, 0.18f * k, 0.6f * k, 14), Vector3.zero, Quaternion.identity, Vector3.one, gold);
        Prims.Sphere(bell.transform, "Clapper", new Vector3(0f, -0.02f, 0f), 0.14f * k, Mats.Make(new Color(0.3f, 0.2f, 0.1f)));
        Prims.Cyl(root.transform, "Rope", new Vector3(0f, 1.85f, 0f), 0.03f, 0.35f, wood);
        Prims.PointLight(root.transform, new Vector3(0f, 1.3f, 0.6f), tint, 0.8f, 4.5f);
        return root;
    }

    public static GameObject Cauldron(Transform p, Vector3 pos)
    {
        GameObject root = new GameObject("Cauldron");
        root.transform.SetParent(p, false);
        root.transform.localPosition = pos;
        Material iron = Mats.Make(new Color(0.12f, 0.12f, 0.14f), 0.3f);
        Prims.Ellipsoid(root.transform, "Pot", new Vector3(0f, 0.55f, 0f), new Vector3(1.4f, 1.0f, 1.4f), iron);
        Prims.Cyl(root.transform, "Soup", new Vector3(0f, 0.95f, 0f), 1.0f, 0.04f, Mats.Make(new Color(0.4f, 0.9f, 0.3f), 0.5f, 1.2f));
        for (int i = 0; i < 3; i++)
        {
            float a = i * 120f * Mathf.Deg2Rad;
            Prims.Cyl(root.transform, "Leg", new Vector3(Mathf.Cos(a) * 0.5f, 0.1f, Mathf.Sin(a) * 0.5f), 0.12f, 0.2f, iron);
        }
        Prims.PointLight(root.transform, new Vector3(0f, 1.5f, 0f), new Color(0.5f, 1f, 0.35f), 1.1f, 7f);
        return root;
    }

    public static GameObject Tree(Transform p, Vector3 pos, float scale)
    {
        GameObject root = new GameObject("Tree");
        root.transform.SetParent(p, false);
        root.transform.localPosition = pos;
        Prims.Cyl(root.transform, "Trunk", new Vector3(0f, 1.2f * scale, 0f), 0.5f * scale, 2.4f * scale, Mats.Make(new Color(0.38f, 0.25f, 0.13f)), true);
        Material leaf = Mats.Make(new Color(0.16f, 0.45f + Random.value * 0.12f, 0.2f));
        Prims.MeshObj(root.transform, "Crown1", Meshes.Cone(1.7f * scale, 2.8f * scale, 9), new Vector3(0f, 1.8f * scale, 0f), Quaternion.identity, Vector3.one, leaf);
        Prims.MeshObj(root.transform, "Crown2", Meshes.Cone(1.3f * scale, 2.4f * scale, 9), new Vector3(0f, 3.4f * scale, 0f), Quaternion.identity, Vector3.one, leaf);
        return root;
    }

    public static GameObject Rock(Transform p, Vector3 pos, float size, Material m, bool collider)
    {
        GameObject go = Prims.Ellipsoid(p, "Rock", pos + Vector3.up * size * 0.3f, new Vector3(size, size * 0.7f, size * 0.9f), m, collider);
        go.transform.localRotation = Quaternion.Euler(0f, Random.value * 360f, 0f);
        return go;
    }

    public static GameObject Bars(Transform p, Vector3 center, float width, float height, Material m)
    {
        GameObject root = new GameObject("Bars");
        root.transform.SetParent(p, false);
        root.transform.localPosition = center;
        int n = Mathf.RoundToInt(width / 0.45f);
        for (int i = 0; i <= n; i++)
        {
            float x = -width * 0.5f + width * i / n;
            Prims.Cyl(root.transform, "Bar", new Vector3(x, height * 0.5f, 0f), 0.14f, height, m);
        }
        Prims.Cube(root.transform, "BeamTop", new Vector3(0f, height - 0.15f, 0f), new Vector3(width, 0.22f, 0.3f), m);
        Prims.Cube(root.transform, "BeamMid", new Vector3(0f, height * 0.5f, 0f), new Vector3(width, 0.16f, 0.24f), m);
        Prims.Cube(root.transform, "BeamLow", new Vector3(0f, 0.3f, 0f), new Vector3(width, 0.2f, 0.28f), m);
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, height * 0.5f, 0f);
        col.size = new Vector3(width, height, 0.5f);
        return root;
    }
}
