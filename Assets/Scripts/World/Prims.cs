using UnityEngine;
using UnityEngine.Rendering;

// Быстрое создание объектов из примитивов Unity (размеры в метрах).
public static class Prims
{
    static GameObject Make(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool collider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        if (mat != null) r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        if (!collider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.Destroy(c);
        }
        return go;
    }

    public static GameObject Cube(Transform p, string n, Vector3 pos, Vector3 size, Material m, bool col = false)
    {
        return Make(PrimitiveType.Cube, p, n, pos, size, m, col);
    }

    public static GameObject Sphere(Transform p, string n, Vector3 pos, float d, Material m, bool col = false)
    {
        return Make(PrimitiveType.Sphere, p, n, pos, new Vector3(d, d, d), m, col);
    }

    public static GameObject Ellipsoid(Transform p, string n, Vector3 pos, Vector3 size, Material m, bool col = false)
    {
        return Make(PrimitiveType.Sphere, p, n, pos, size, m, col);
    }

    // Цилиндр: d - диаметр, h - полная высота
    public static GameObject Cyl(Transform p, string n, Vector3 pos, float d, float h, Material m, bool col = false)
    {
        return Make(PrimitiveType.Cylinder, p, n, pos, new Vector3(d, h * 0.5f, d), m, col);
    }

    // Капсула: d - диаметр, h - полная высота
    public static GameObject Cap(Transform p, string n, Vector3 pos, float d, float h, Material m, bool col = false)
    {
        return Make(PrimitiveType.Capsule, p, n, pos, new Vector3(d, h * 0.5f, d), m, col);
    }

    public static GameObject MeshObj(Transform p, string n, Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, Material m, bool col = false)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(p, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        if (col) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }


    // Верёвка / палка между двумя точками (мировые координаты), d - толщина
    public static GameObject Rope(Transform p, Vector3 a, Vector3 b, float d, Material m)
    {
        Vector3 dir = b - a;
        float len = dir.magnitude;
        GameObject go = Make(PrimitiveType.Cylinder, p, "Rope", (a + b) * 0.5f, new Vector3(d, Mathf.Max(0.001f, len * 0.5f), d), m, false);
        if (len > 0.0001f) go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir / len);
        return go;
    }

    public static Light PointLight(Transform p, Vector3 pos, Color c, float intensity, float range)
    {
        GameObject go = new GameObject("Light");
        go.transform.SetParent(p, false);
        go.transform.localPosition = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    public static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform t in go.transform) SetLayer(t.gameObject, layer);
    }
}
