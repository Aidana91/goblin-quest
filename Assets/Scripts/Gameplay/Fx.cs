using UnityEngine;
using System.Collections.Generic;

// Лёгкие эффекты: искорки и сердечки, поднимающиеся вверх (нежные сцены).
public class Sparkles : MonoBehaviour
{
    class Bit { public Transform t; public float life, age, vy, sway, ph, size; }
    readonly List<Bit> bits = new List<Bit>();
    public float radius = 1.6f;
    public float rate = 14f;
    public bool emitting;
    public Color color = new Color(1f, 0.8f, 0.9f);
    float acc;
    Material mat;

    void Update()
    {
        float dt = Time.deltaTime;
        if (mat == null) mat = Mats.Make(color, 0.1f, 1.2f);
        if (emitting)
        {
            acc += dt * rate;
            while (acc >= 1f && bits.Count < 40)
            {
                acc -= 1f;
                GameObject go = Prims.Cube(null, "Spark", transform.position + new Vector3(Random.Range(-radius, radius), Random.Range(0f, 0.6f), Random.Range(-radius, radius)),
                    Vector3.one * 0.12f, mat);
                go.transform.SetParent(transform, true);
                Bit b = new Bit { t = go.transform, life = Random.Range(1.6f, 2.6f), vy = Random.Range(0.5f, 1.1f), sway = Random.Range(0.8f, 1.8f), ph = Random.value * 6f, size = Random.Range(0.09f, 0.18f) };
                bits.Add(b);
            }
            if (acc >= 1f) acc = 0f;
        }
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            Bit b = bits[i];
            b.age += dt;
            if (b.age >= b.life) { Destroy(b.t.gameObject); bits.RemoveAt(i); continue; }
            Vector3 p = b.t.position;
            p.y += b.vy * dt;
            p.x += Mathf.Sin(Time.time * b.sway + b.ph) * 0.3f * dt;
            b.t.position = p;
            b.t.Rotate(40f * dt, 90f * dt, 0f);
            float k = Mathf.Sin(Mathf.Clamp01(b.age / b.life) * Mathf.PI);
            b.t.localScale = Vector3.one * b.size * k;
        }
    }
}

// Мягкое покачивание (шапочки, бантики, подвесные вещи)
public class Sway : MonoBehaviour
{
    public float amp = 6f, speed = 3f;
    float ph;
    void Start() { ph = Random.value * 6f; }
    void Update() { transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * speed + ph) * amp); }
}
