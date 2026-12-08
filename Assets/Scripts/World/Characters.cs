using UnityEngine;

// Человечек из примитивов: ходит, стоит и танцует (покачивает руками, ногами, юбкой).
public class HumanoidRig : MonoBehaviour
{
    public Transform body, armL, armR, legL, legR, dress;
    public float walk;           // 0..1: скорость ходьбы
    public bool dance;
    public float danceSpeed = 3f;

    float t;

    void Update()
    {
        float dt = Time.deltaTime;
        if (body == null) return;

        if (dance)
        {
            t += dt * danceSpeed;
            body.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(t)) * 0.12f, 0f);
            body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f) * 6f);
            if (armL != null) armL.localRotation = Quaternion.Euler(-140f + Mathf.Sin(t) * 25f, 0f, -10f);
            if (armR != null) armR.localRotation = Quaternion.Euler(-140f - Mathf.Sin(t) * 25f, 0f, 10f);
            if (legL != null) legL.localRotation = Quaternion.Euler(Mathf.Sin(t) * 25f, 0f, 0f);
            if (legR != null) legR.localRotation = Quaternion.Euler(-Mathf.Sin(t) * 25f, 0f, 0f);
            if (dress != null) dress.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t) * 5f);
            return;
        }

        t += dt * (3f + walk * 7f);
        float a = Mathf.Sin(t) * 38f * walk;
        if (legL != null) legL.localRotation = Quaternion.Euler(a, 0f, 0f);
        if (legR != null) legR.localRotation = Quaternion.Euler(-a, 0f, 0f);
        if (armL != null) armL.localRotation = Quaternion.Euler(-a * 0.9f, 0f, -3f);
        if (armR != null) armR.localRotation = Quaternion.Euler(a * 0.9f, 0f, 3f);
        body.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(t)) * 0.05f * walk, 0f);
        body.localRotation = Quaternion.identity;
        if (dress != null) dress.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t) * 3f * walk);
    }
}

public static class Characters
{
    class Look
    {
        public Color tunic, tunicDark, skin, pants, boots, hair, dressColor, trim;
        public bool dress, hood, ears, fakeNose, crown, hair3d, hump, bun, collar;
    }

    public static HumanoidRig Hero(Transform parent)
    {
        Look l = new Look();
        l.tunic = new Color(0.30f, 0.64f, 0.22f);
        l.tunicDark = new Color(0.20f, 0.46f, 0.16f);
        l.skin = new Color(0.86f, 0.80f, 0.55f);     // лицо чуть зеленоватое: грим гоблина
        l.pants = new Color(0.32f, 0.24f, 0.16f);
        l.boots = new Color(0.25f, 0.16f, 0.1f);
        l.trim = new Color(0.45f, 0.30f, 0.16f);
        l.hood = true; l.ears = true; l.fakeNose = true; l.hump = true;
        return Build(parent, l);
    }

    public static HumanoidRig Princess(Transform parent)
    {
        Look l = new Look();
        l.dress = true;
        l.dressColor = new Color(1f, 0.55f, 0.75f);
        l.tunic = new Color(1f, 0.65f, 0.82f);
        l.skin = new Color(0.97f, 0.82f, 0.7f);
        l.hair = new Color(0.95f, 0.8f, 0.3f);
        l.pants = l.skin;
        l.boots = new Color(0.9f, 0.35f, 0.55f);
        l.trim = new Color(1f, 0.85f, 0.3f);
        l.crown = true; l.hair3d = true;
        return Build(parent, l);
    }

    public static HumanoidRig Sister(Transform parent)
    {
        Look l = new Look();
        l.dress = true;
        l.dressColor = new Color(0.55f, 0.15f, 0.55f);
        l.tunic = new Color(0.65f, 0.2f, 0.6f);
        l.skin = new Color(0.95f, 0.78f, 0.66f);
        l.hair = new Color(0.12f, 0.08f, 0.1f);
        l.pants = l.skin;
        l.boots = new Color(0.2f, 0.1f, 0.2f);
        l.trim = new Color(1f, 0.85f, 0.3f);
        l.crown = true; l.hair3d = true; l.bun = true; l.collar = true;
        return Build(parent, l);
    }

    // Гость на балу: случайные цвета, платье или камзол
    public static HumanoidRig Guest(Transform parent, int seed)
    {
        System.Random r = new System.Random(seed * 7919 + 13);
        Look l = new Look();
        bool dress = (seed % 2) == 0;
        Color c = Color.HSVToRGB((float)r.NextDouble(), 0.55f + (float)r.NextDouble() * 0.3f, 0.7f + (float)r.NextDouble() * 0.3f);
        l.dress = dress;
        l.dressColor = c;
        l.tunic = c;
        l.tunicDark = c * 0.7f;
        l.skin = Color.Lerp(new Color(0.98f, 0.84f, 0.72f), new Color(0.62f, 0.44f, 0.32f), (float)r.NextDouble());
        l.hair = Color.Lerp(new Color(0.1f, 0.07f, 0.05f), new Color(0.85f, 0.65f, 0.3f), (float)r.NextDouble());
        l.pants = dress ? l.skin : new Color(0.15f, 0.15f, 0.25f);
        l.boots = new Color(0.15f, 0.1f, 0.08f);
        l.trim = new Color(1f, 0.85f, 0.3f);
        l.hair3d = dress;
        return Build(parent, l);
    }

    static HumanoidRig Build(Transform parent, Look L)
    {
        GameObject root = new GameObject("Model");
        root.transform.SetParent(parent, false);
        HumanoidRig rig = root.AddComponent<HumanoidRig>();

        Material mSkin = Mats.Make(L.skin, 0.1f);
        Material mTunic = Mats.Make(L.tunic, 0.1f);
        Material mDark = Mats.Make(L.tunicDark, 0.1f);
        Material mPants = Mats.Make(L.pants, 0.1f);
        Material mBoots = Mats.Make(L.boots, 0.2f);
        Material mTrim = Mats.Make(L.trim, 0.3f);
        Material mBlack = Mats.Make(new Color(0.05f, 0.05f, 0.05f), 0.5f);

        Transform body = new GameObject("Body").transform;
        body.SetParent(root.transform, false);
        rig.body = body;

        // торс
        Prims.Cap(body, "Torso", new Vector3(0f, 1.12f, 0f), 0.46f, 0.72f, mTunic);
        Prims.Cyl(body, "Belt", new Vector3(0f, 0.9f, 0f), 0.48f, 0.08f, mTrim);

        // голова
        Transform head = new GameObject("Head").transform;
        head.SetParent(body, false);
        head.localPosition = new Vector3(0f, 1.62f, 0f);
        Prims.Sphere(head, "Face", new Vector3(0f, 0f, 0.03f), 0.36f, mSkin);
        Prims.Sphere(head, "EyeL", new Vector3(-0.07f, 0.03f, 0.2f), 0.06f, mBlack);
        Prims.Sphere(head, "EyeR", new Vector3(0.07f, 0.03f, 0.2f), 0.06f, mBlack);

        if (L.hood)
        {
            Prims.Sphere(head, "Hood", new Vector3(0f, 0.05f, -0.06f), 0.47f, mDark);
            // острые ушки гоблина
            Mesh ear = Meshes.Cone(0.07f, 0.32f, 8);
            Prims.MeshObj(head, "EarL", ear, new Vector3(-0.2f, 0.05f, 0f), Quaternion.Euler(0f, 0f, 75f), Vector3.one, mDark);
            Prims.MeshObj(head, "EarR", ear, new Vector3(0.2f, 0.05f, 0f), Quaternion.Euler(0f, 0f, -75f), Vector3.one, mDark);
        }
        if (L.fakeNose)
        {
            Mesh nose = Meshes.Cone(0.05f, 0.14f, 8);
            Prims.MeshObj(head, "FakeNose", nose, new Vector3(0f, -0.03f, 0.2f), Quaternion.Euler(90f, 0f, 0f), Vector3.one, mTunic);
        }
        if (L.hump)
        {
            // «горб» из подушки на спине
            Prims.Ellipsoid(body, "Pillow", new Vector3(0f, 1.1f, -0.3f), new Vector3(0.42f, 0.45f, 0.3f), Mats.Make(new Color(0.95f, 0.9f, 0.75f), 0.1f));
        }
        if (L.hair3d)
        {
            Material mHair = Mats.Make(L.hair, 0.25f);
            Prims.Sphere(head, "HairBack", new Vector3(0f, 0.04f, -0.07f), 0.4f, mHair);
            Prims.Cap(head, "HairLong", new Vector3(0f, -0.36f, -0.14f), 0.22f, 0.8f, mHair);
            if (L.bun) Prims.Sphere(head, "Bun", new Vector3(0f, 0.27f, -0.05f), 0.2f, mHair);
        }
        if (L.crown)
        {
            Material gold = Mats.Make(new Color(1f, 0.85f, 0.25f), 0.6f, 0.2f);
            float cy = L.bun ? 0.17f : 0.16f;
            Prims.MeshObj(head, "Crown", Meshes.Frustum(0.15f, 0.19f, 0.09f, 12), new Vector3(0f, cy, 0.01f), Quaternion.identity, Vector3.one, gold);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                Prims.MeshObj(head, "Spike" + i, Meshes.Cone(0.03f, 0.08f, 6),
                    new Vector3(Mathf.Cos(a) * 0.17f, cy + 0.08f, 0.01f + Mathf.Sin(a) * 0.17f), Quaternion.identity, Vector3.one, gold);
            }
        }

        // руки
        Material mSleeve = L.dress ? mTunic : mTunic;
        rig.armL = Arm(body, "ArmL", -0.31f, mSleeve, mSkin);
        rig.armR = Arm(body, "ArmR", 0.31f, mSleeve, mSkin);

        // ноги
        rig.legL = Leg(root.transform, "LegL", -0.13f, mPants, mBoots);
        rig.legR = Leg(root.transform, "LegR", 0.13f, mPants, mBoots);

        if (L.dress)
        {
            Material mDress = Mats.Make(L.dressColor, 0.2f);
            GameObject d = Prims.MeshObj(body, "Dress", Meshes.Frustum(0.55f, 0.2f, 1.0f, 16), new Vector3(0f, 0.1f, 0f), Quaternion.identity, Vector3.one, mDress);
            rig.dress = d.transform;
            Prims.Cyl(body, "DressTrim", new Vector3(0f, 0.12f, 0f), 1.1f, 0.05f, mTrim);
            if (L.collar) Prims.Cyl(body, "Collar", new Vector3(0f, 1.4f, 0f), 0.7f, 0.05f, mTrim);
        }

        return rig;
    }

    static Transform Arm(Transform parent, string name, float x, Material sleeve, Material hand)
    {
        Transform pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = new Vector3(x, 1.4f, 0f);
        Prims.Cap(pivot, "Sleeve", new Vector3(0f, -0.26f, 0f), 0.14f, 0.56f, sleeve);
        Prims.Sphere(pivot, "Hand", new Vector3(0f, -0.56f, 0f), 0.14f, hand);
        return pivot;
    }

    static Transform Leg(Transform parent, string name, float x, Material pants, Material boot)
    {
        Transform pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = new Vector3(x, 0.88f, 0f);
        Prims.Cap(pivot, "Leg", new Vector3(0f, -0.4f, 0f), 0.17f, 0.8f, pants);
        Prims.Cube(pivot, "Boot", new Vector3(0f, -0.82f, 0.05f), new Vector3(0.18f, 0.12f, 0.28f), boot);
        return pivot;
    }
}
