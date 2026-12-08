using UnityEngine;

// Монстр из пака Quaternius (Resources/Models/*.fbx). Если модели нет, рисуется простая замена из примитивов.
public class Monster : MonoBehaviour
{
    public enum Kind { Slime, Skeleton, Bat, Dragon }

    // Если монстры идут боком или задом, поправь эти углы (градусы). Обычно подбирается автоматически.
    public static float ExtraYaw = 0f;

    public Kind kind;
    public SimpleAnim anim;
    public bool flying;
    public float hover;
    public string displayName = "";

    Transform visual;
    float baseY;
    float bobT;
    string idleKey = "idle", moveKey = "walk";
    bool moving;

    static float refYaw;
    static bool refDone;
    static bool warnedReadable;

    public static Monster Create(Kind kind, Transform parent, Vector3 pos, float yaw)
    {
        GameObject go = new GameObject(kind.ToString());
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.layer = 2;
        Monster m = go.AddComponent<Monster>();
        m.kind = kind;
        m.BuildVisual();
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Prims.SetLayer(go, 2);
        return m;
    }

    void BuildVisual()
    {
        switch (kind)
        {
            case Kind.Slime: idleKey = "idle"; moveKey = "walk"; break;
            case Kind.Skeleton: idleKey = "idle"; moveKey = "running"; break;
            case Kind.Bat: idleKey = "flying"; moveKey = "flying"; flying = true; hover = 1.7f; break;
            default: idleKey = "flying"; moveKey = "flying"; flying = true; hover = 1.8f; break;
        }

        GameObject prefab = Resources.Load<GameObject>("Models/" + kind);
        if (prefab == null)
        {
            Debug.LogWarning("Модель Resources/Models/" + kind + ".fbx не найдена: использую простую замену.");
            BuildFallback();
            return;
        }

        GameObject holder = new GameObject("Visual");
        holder.transform.SetParent(transform, false);
        visual = holder.transform;
        GameObject model = Instantiate(prefab, holder.transform, false);
        model.name = kind + "Model";
        Mats.FixImported(model);

        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.applyRootMotion = false;

        // 1) куда модель смотрит и какого она размера (до любых поворотов)
        Bounds b0;
        bool hasBounds = GetBounds(holder, out b0);
        float yawFix = DetectYaw(model);
        if (float.IsNaN(yawFix)) yawFix = kind == Kind.Skeleton ? ReferenceYaw() : 0f;
        yawFix += ExtraYaw;

        float target, ext;
        switch (kind)
        {
            case Kind.Slime: target = 1.4f; break;
            case Kind.Skeleton: target = 1.9f; break;
            case Kind.Bat: target = 1.7f; break;
            default: target = 3.6f; break;
        }
        ext = hasBounds ? (kind == Kind.Skeleton ? b0.size.y : Mathf.Max(b0.size.x, b0.size.y, b0.size.z)) : 1f;
        float s = ext > 0.001f ? target / ext : 1f;

        // 2) ставим на землю и в центр, масштабируя и вращая вокруг начала координат
        Quaternion rot = Quaternion.Euler(0f, yawFix, 0f);
        Vector3 p = holder.transform.position;
        Vector3 center = hasBounds ? b0.center : p;
        float bottom = hasBounds ? b0.min.y : p.y;
        Vector3 c2 = p + rot * ((center - p) * s);
        float bottom2 = p.y + (bottom - p.y) * s;
        holder.transform.localRotation = rot;
        holder.transform.localScale = Vector3.one * s;
        holder.transform.localPosition = new Vector3(p.x - c2.x, p.y - bottom2, p.z - c2.z);
        baseY = holder.transform.localPosition.y;

        anim = holder.AddComponent<SimpleAnim>();
        anim.Init(animator, Resources.LoadAll<AnimationClip>("Models/" + kind));
        anim.Play(idleKey);

        AddCollider();
    }

    // Надеть аксессуар на макушку монстра (шапка, бантик). Аксессуар следует за покачиванием модели.
    public void Wear(GameObject acc, float lift = 0f, float forward = 0f)
    {
        Transform root = visual != null ? visual : transform;
        Bounds b = new Bounds();
        bool has = false;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r.transform.IsChildOf(acc.transform)) continue;
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }
        Vector3 top = has ? new Vector3(b.center.x, b.max.y, b.center.z) : transform.position + Vector3.up * 1.5f;
        acc.transform.SetParent(root, true);
        acc.transform.position = top + Vector3.up * lift + transform.forward * forward;
        acc.transform.rotation = transform.rotation;
    }

    void AddCollider()
    {
        CapsuleCollider c = gameObject.AddComponent<CapsuleCollider>();
        float h = kind == Kind.Slime ? 1.2f : (kind == Kind.Dragon ? 2.8f : 1.8f);
        float r = kind == Kind.Slime ? 0.7f : (kind == Kind.Dragon ? 1.4f : 0.45f);
        if (flying) { c.isTrigger = true; }
        c.height = h;
        c.radius = r;
        c.center = new Vector3(0f, flying ? hover : h * 0.5f, 0f);
    }

    // ---------- ориентация ----------

    static bool GetBounds(GameObject go, out Bounds b)
    {
        b = new Bounds();
        bool has = false;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }
        return has;
    }

    // Находим «глаза» (материал Eyes) и считаем, на сколько градусов повернуть модель, чтобы она смотрела на +Z.
    static float DetectYaw(GameObject model)
    {
        Vector3 sum = Vector3.zero;
        int n = 0;
        Bounds all;
        if (!GetBounds(model, out all)) return float.NaN;

        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
        {
            Mesh mesh = null;
            SkinnedMeshRenderer smr = r as SkinnedMeshRenderer;
            if (smr != null) mesh = smr.sharedMesh;
            else
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null) mesh = mf.sharedMesh;
            }
            if (mesh == null) continue;
            if (!mesh.isReadable)
            {
                if (!warnedReadable)
                {
                    warnedReadable = true;
                    Debug.LogWarning("Модели монстров не читаются (Read/Write выключен). Меню Гоблин > Переимпортировать модели исправит ориентацию.");
                }
                return float.NaN;
            }

            Material[] mats = r.sharedMaterials;
            Vector3[] verts = mesh.vertices;
            for (int si = 0; si < mats.Length && si < mesh.subMeshCount; si++)
            {
                string nm = mats[si] != null ? mats[si].name.ToLowerInvariant() : "";
                if (!nm.Contains("eye")) continue;
                int[] tris = mesh.GetTriangles(si);
                for (int k = 0; k < tris.Length; k++)
                {
                    sum += r.transform.TransformPoint(verts[tris[k]]);
                    n++;
                }
            }
        }
        if (n == 0) return float.NaN;
        Vector3 d = sum / n - all.center;
        d.y = 0f;
        if (d.sqrMagnitude < 0.0004f) return float.NaN;
        return -Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    }

    // Скелет и летучая мышь сделаны одинаково: берём поворот у мыши.
    static float ReferenceYaw()
    {
        if (refDone) return refYaw;
        refDone = true;
        refYaw = 0f;
        GameObject prefab = Resources.Load<GameObject>("Models/Bat");
        if (prefab == null) return 0f;
        GameObject tmp = Instantiate(prefab);
        float y = DetectYaw(tmp);
        DestroyImmediate(tmp);
        if (!float.IsNaN(y)) refYaw = y;
        return refYaw;
    }

    // ---------- замена из примитивов ----------

    void BuildFallback()
    {
        GameObject holder = new GameObject("Visual");
        holder.transform.SetParent(transform, false);
        visual = holder.transform;
        Transform t = holder.transform;
        Material black = Mats.Make(Color.black, 0.5f);
        switch (kind)
        {
            case Kind.Slime:
            {
                Material green = Mats.Make(new Color(0.3f, 0.85f, 0.2f), 0.6f, 0.1f);
                Prims.Ellipsoid(t, "Body", new Vector3(0f, 0.5f, 0f), new Vector3(1.4f, 1f, 1.4f), green);
                Prims.Sphere(t, "EyeL", new Vector3(-0.28f, 0.75f, 0.55f), 0.26f, black);
                Prims.Sphere(t, "EyeR", new Vector3(0.28f, 0.75f, 0.55f), 0.26f, black);
                break;
            }
            case Kind.Skeleton:
            {
                Material bone = Mats.Make(new Color(0.93f, 0.9f, 0.78f), 0.2f);
                Prims.Cap(t, "Body", new Vector3(0f, 0.9f, 0f), 0.4f, 1.1f, bone);
                Prims.Sphere(t, "Skull", new Vector3(0f, 1.6f, 0f), 0.5f, bone);
                Prims.Sphere(t, "EyeL", new Vector3(-0.12f, 1.65f, 0.2f), 0.14f, black);
                Prims.Sphere(t, "EyeR", new Vector3(0.12f, 1.65f, 0.2f), 0.14f, black);
                Prims.Cyl(t, "LegL", new Vector3(-0.15f, 0.3f, 0f), 0.12f, 0.6f, bone);
                Prims.Cyl(t, "LegR", new Vector3(0.15f, 0.3f, 0f), 0.12f, 0.6f, bone);
                break;
            }
            case Kind.Bat:
            {
                Material purple = Mats.Make(new Color(0.35f, 0.2f, 0.55f), 0.2f);
                Prims.Sphere(t, "Body", new Vector3(0f, 0f, 0f), 0.7f, purple);
                Prims.Cube(t, "WingL", new Vector3(-0.7f, 0.1f, 0f), new Vector3(1f, 0.06f, 0.6f), purple);
                Prims.Cube(t, "WingR", new Vector3(0.7f, 0.1f, 0f), new Vector3(1f, 0.06f, 0.6f), purple);
                Prims.Sphere(t, "EyeL", new Vector3(-0.15f, 0.1f, 0.3f), 0.12f, black);
                Prims.Sphere(t, "EyeR", new Vector3(0.15f, 0.1f, 0.3f), 0.12f, black);
                break;
            }
            default:
            {
                Material red = Mats.Make(new Color(0.65f, 0.12f, 0.15f), 0.2f);
                Prims.Ellipsoid(t, "Body", new Vector3(0f, 0f, 0f), new Vector3(1.6f, 1.4f, 2.2f), red);
                Prims.Sphere(t, "Head", new Vector3(0f, 0.6f, 1.2f), 0.9f, red);
                Prims.Cube(t, "WingL", new Vector3(-1.6f, 0.4f, 0f), new Vector3(2.2f, 0.08f, 1.4f), Mats.Make(new Color(0.15f, 0.12f, 0.15f)));
                Prims.Cube(t, "WingR", new Vector3(1.6f, 0.4f, 0f), new Vector3(2.2f, 0.08f, 1.4f), Mats.Make(new Color(0.15f, 0.12f, 0.15f)));
                break;
            }
        }
        baseY = 0f;
        AddCollider();
    }

    // ---------- поведение ----------

    public void SetMoving(bool m)
    {
        if (anim == null || m == moving) return;
        moving = m;
        anim.Play(m ? moveKey : idleKey);
    }

    public void PlayOnce(string key)
    {
        if (anim != null) anim.Play(key, false);
    }

    public void PlayLoop(string key)
    {
        if (anim != null) anim.Play(key, true);
    }

    public void FaceToward(Vector3 worldPoint, float speed = 8f)
    {
        Vector3 d = worldPoint - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), speed * Time.deltaTime);
    }

    void Update()
    {
        if (visual == null) return;
        bobT += Time.deltaTime * 2f;
        float y = baseY;
        if (flying) y += hover + Mathf.Sin(bobT) * 0.12f;
        visual.localPosition = new Vector3(visual.localPosition.x, y, visual.localPosition.z);
    }
}
