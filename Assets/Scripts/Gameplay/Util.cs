using System.Collections;
using UnityEngine;

// Мелкие помощники для сюжетных сцен.
public static class Util
{
    // Часть массива реплик [from, to)
    public static string[] Slice(string[] a, int from, int to)
    {
        if (to > a.Length) to = a.Length;
        string[] r = new string[Mathf.Max(0, to - from)];
        for (int i = 0; i < r.Length; i++) r[i] = a[from + i];
        return r;
    }

    public static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    public static float FlatDist(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    // Идти по точкам (для монстров и людей), без столкновений: пути выбраны вручную.
    public static IEnumerator Walk(Transform t, Vector3[] pts, float speed, Monster mon, HumanoidRig rig)
    {
        if (mon != null) mon.SetMoving(true);
        for (int i = 0; i < pts.Length; i++)
        {
            Vector3 target = pts[i];
            target.y = t.position.y;
            while (true)
            {
                Vector3 d = target - t.position;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist < 0.12f) break;
                Vector3 dir = d / dist;
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
                t.position += dir * Mathf.Min(speed * Time.deltaTime, dist);
                if (rig != null) rig.walk = 1f;
                yield return null;
            }
        }
        if (mon != null) mon.SetMoving(false);
        if (rig != null) rig.walk = 0f;
    }

    public static IEnumerator Walk(Transform t, Vector3 target, float speed, Monster mon, HumanoidRig rig)
    {
        return Walk(t, new[] { target }, speed, mon, rig);
    }

    // Плавно повернуться к точке
    public static IEnumerator Face(Transform t, Vector3 point, float secs)
    {
        float el = 0f;
        while (el < secs)
        {
            el += Time.deltaTime;
            Vector3 d = point - t.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.001f)
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(d), 8f * Time.deltaTime);
            yield return null;
        }
    }

    public static void LookAt(Transform t, Vector3 point)
    {
        Vector3 d = point - t.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.001f) t.rotation = Quaternion.LookRotation(d);
    }

    // Качание колокольчика / предмета после удара
    public static IEnumerator Swing(Transform t, float amp, float secs)
    {
        float el = 0f;
        while (el < secs)
        {
            el += Time.deltaTime;
            float k = 1f - el / secs;
            t.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(el * 18f) * amp * k);
            yield return null;
        }
        t.localRotation = Quaternion.identity;
    }

    public static IEnumerator Slide(Transform t, Vector3 delta, float secs)
    {
        Vector3 a = t.position, b = t.position + delta;
        float el = 0f;
        while (el < secs)
        {
            el += Time.deltaTime;
            t.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, el / secs));
            yield return null;
        }
        t.position = b;
    }

    // Неподвижная область-коллайдер (невидимые стены вокруг луга и зала)
    public static void InvisibleWall(Transform parent, Vector3 center, Vector3 size)
    {
        GameObject go = new GameObject("Wall");
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        BoxCollider c = go.AddComponent<BoxCollider>();
        c.size = size;
    }
}
