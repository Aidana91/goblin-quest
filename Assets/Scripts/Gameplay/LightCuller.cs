using System.Collections.Generic;
using UnityEngine;

// Выключает точечные источники света, которые далеко от камеры: в пещере их несколько десятков,
// а видны одновременно лишь несколько. Сильно разгружает видеокарту.
public class LightCuller : MonoBehaviour
{
    readonly List<Light> lights = new List<Light>();
    float dist = 38f;
    float next;

    public void Collect(Transform root, float maxDist)
    {
        dist = maxDist;
        lights.Clear();
        foreach (Light l in root.GetComponentsInChildren<Light>())
            if (l != null && l.type != LightType.Directional) lights.Add(l);
    }

    void Update()
    {
        if (Time.time < next) return;
        next = Time.time + 0.25f;
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 cp = cam.transform.position;
        float limit = Settings.Eco ? Mathf.Min(dist, 22f) : dist;
        for (int i = 0; i < lights.Count; i++)
        {
            Light l = lights[i];
            if (l == null) continue;
            Vector3 d = l.transform.position - cp;
            l.enabled = d.sqrMagnitude < limit * limit;
        }
    }
}
