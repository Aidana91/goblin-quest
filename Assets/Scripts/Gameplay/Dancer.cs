using UnityEngine;

// Танцующий монстр: подпрыгивает и кружится на месте.
public class Dancer : MonoBehaviour
{
    public float spin = 60f;
    public float bounce = 0.18f;
    public float speed = 4f;
    float t, baseY;

    void Start()
    {
        baseY = transform.position.y;
        t = Random.value * 6f;
        Monster m = GetComponent<Monster>();
        if (m != null) m.SetMoving(true);
    }

    void Update()
    {
        t += Time.deltaTime * speed;
        Vector3 p = transform.position;
        p.y = baseY + Mathf.Abs(Mathf.Sin(t)) * bounce;
        transform.position = p;
        transform.Rotate(0f, spin * Mathf.Sin(t * 0.25f) * Time.deltaTime, 0f, Space.World);
    }
}

// Гости, кружащиеся парами вокруг центра зала.
public class Orbiter : MonoBehaviour
{
    public Vector3 center;
    public float radius = 8f;
    public float angle;
    public float omega = 0.35f;   // радиан в секунду

    void Update()
    {
        angle += omega * Time.deltaTime;
        Vector3 p = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        Vector3 d = p - transform.position;
        transform.position = p;
        if (d.sqrMagnitude > 0.00001f) transform.rotation = Quaternion.LookRotation(d.normalized);
    }
}

// Конфетти: цветные бумажки падают и кружатся.
public class Confetti : MonoBehaviour
{
    class Bit { public Transform t; public float vy, spin, sway, ph; }
    readonly System.Collections.Generic.List<Bit> bits = new System.Collections.Generic.List<Bit>();
    public float height = 12f;
    public float area = 15f;

    public void Init(int n)
    {
        for (int i = 0; i < n; i++)
        {
            Color c = Color.HSVToRGB(Random.value, 0.8f, 1f);
            GameObject go = Prims.Cube(transform, "Bit", new Vector3(Random.Range(-area, area), Random.Range(0f, height), Random.Range(-area, area)),
                new Vector3(0.18f, 0.02f, 0.1f), Mats.Make(c, 0.2f, 0.4f));
            Bit b = new Bit();
            b.t = go.transform;
            b.vy = Random.Range(0.8f, 1.8f);
            b.spin = Random.Range(60f, 240f);
            b.sway = Random.Range(0.3f, 1.2f);
            b.ph = Random.value * 6f;
            bits.Add(b);
        }
    }

    void Update()
    {
        for (int i = 0; i < bits.Count; i++)
        {
            Bit b = bits[i];
            Vector3 p = b.t.position;
            p.y -= b.vy * Time.deltaTime;
            p.x += Mathf.Sin(Time.time * b.sway + b.ph) * 0.6f * Time.deltaTime;
            if (p.y < 0.05f) p.y = height;
            b.t.position = p;
            b.t.Rotate(b.spin * Time.deltaTime, b.spin * 0.7f * Time.deltaTime, 0f);
        }
    }
}
