using System.Collections.Generic;
using UnityEngine;

public static class Meshes
{
    // Усечённый конус (конус при rTop = 0). Основание в y = 0, верх в y = h.
    public static Mesh Frustum(float rBottom, float rTop, float h, int seg = 14)
    {
        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> t = new List<int>();

        for (int i = 0; i <= seg; i++)
        {
            float a = i * 2f * Mathf.PI / seg;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            v.Add(new Vector3(c * rBottom, 0f, s * rBottom));
            v.Add(new Vector3(c * rTop, h, s * rTop));
            uv.Add(new Vector2(i / (float)seg, 0f));
            uv.Add(new Vector2(i / (float)seg, 1f));
        }
        for (int i = 0; i < seg; i++)
        {
            int b0 = 2 * i, t0 = 2 * i + 1, b1 = 2 * i + 2, t1 = 2 * i + 3;
            t.Add(b0); t.Add(t0); t.Add(t1);
            t.Add(b0); t.Add(t1); t.Add(b1);
        }

        if (rTop > 0.0001f)
        {
            int center = v.Count;
            v.Add(new Vector3(0f, h, 0f)); uv.Add(new Vector2(0.5f, 0.5f));
            int start = v.Count;
            for (int i = 0; i < seg; i++)
            {
                float a = i * 2f * Mathf.PI / seg;
                v.Add(new Vector3(Mathf.Cos(a) * rTop, h, Mathf.Sin(a) * rTop));
                uv.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
            }
            for (int i = 0; i < seg; i++) { t.Add(center); t.Add(start + (i + 1) % seg); t.Add(start + i); }
        }
        if (rBottom > 0.0001f)
        {
            int center = v.Count;
            v.Add(new Vector3(0f, 0f, 0f)); uv.Add(new Vector2(0.5f, 0.5f));
            int start = v.Count;
            for (int i = 0; i < seg; i++)
            {
                float a = i * 2f * Mathf.PI / seg;
                v.Add(new Vector3(Mathf.Cos(a) * rBottom, 0f, Mathf.Sin(a) * rBottom));
                uv.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
            }
            for (int i = 0; i < seg; i++) { t.Add(center); t.Add(start + i); t.Add(start + (i + 1) % seg); }
        }

        Mesh m = new Mesh();
        m.name = "Frustum";
        m.SetVertices(v);
        m.SetUVs(0, uv);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    public static Mesh Cone(float r, float h, int seg = 12) { return Frustum(r, 0f, h, seg); }
}

// Собирает много плоскостей и кубов в один меш (стены и пол пещер: один draw call и один коллайдер).
public class MeshBuilder
{
    readonly List<Vector3> v = new List<Vector3>();
    readonly List<Vector3> n = new List<Vector3>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<int> t = new List<int>();

    // Плоскость, смотрящая в сторону normal; up задаёт, где у неё «верх».
    public void Quad(Vector3 center, Vector3 normal, Vector3 up, float w, float h)
    {
        Vector3 r = Vector3.Cross(up, -normal).normalized;
        Vector3 bl = center - r * (w * 0.5f) - up * (h * 0.5f);
        Vector3 tl = center - r * (w * 0.5f) + up * (h * 0.5f);
        Vector3 tr = center + r * (w * 0.5f) + up * (h * 0.5f);
        Vector3 br = center + r * (w * 0.5f) - up * (h * 0.5f);
        int i = v.Count;
        v.Add(bl); v.Add(tl); v.Add(tr); v.Add(br);
        n.Add(normal); n.Add(normal); n.Add(normal); n.Add(normal);
        uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(0f, 1f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(1f, 0f));
        t.Add(i); t.Add(i + 1); t.Add(i + 2);
        t.Add(i); t.Add(i + 2); t.Add(i + 3);
    }

    public void Box(Vector3 center, Vector3 size)
    {
        Vector3 h = size * 0.5f;
        Face(center, new Vector3(1, 0, 0), Vector3.up, size, h);
        Face(center, new Vector3(-1, 0, 0), Vector3.up, size, h);
        Face(center, new Vector3(0, 1, 0), Vector3.forward, size, h);
        Face(center, new Vector3(0, -1, 0), Vector3.forward, size, h);
        Face(center, new Vector3(0, 0, 1), Vector3.up, size, h);
        Face(center, new Vector3(0, 0, -1), Vector3.up, size, h);
    }

    void Face(Vector3 center, Vector3 normal, Vector3 up, Vector3 size, Vector3 half)
    {
        Vector3 r = Vector3.Cross(up, -normal).normalized;
        float w = Mathf.Abs(Vector3.Dot(size, r));
        float hh = Mathf.Abs(Vector3.Dot(size, up));
        float d = Mathf.Abs(Vector3.Dot(half, normal));
        Quad(center + normal * d, normal, up, w, hh);
    }

    public Mesh ToMesh(string name)
    {
        Mesh m = new Mesh();
        m.name = name;
        m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(v);
        m.SetNormals(n);
        m.SetUVs(0, uv);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }
}
