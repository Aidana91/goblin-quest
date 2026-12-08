using UnityEngine;

// Крыса, которая бегает: на место, по кругу или просто бродит вокруг точки. Подпрыгивает на бегу.
public class RatRunner : MonoBehaviour
{
    public enum Mode { Idle, Goto, Orbit, Wander }

    public Mode mode = Mode.Idle;
    public Vector3 target;
    public float speed = 6f;
    public Vector3 center;
    public float radius = 3f;
    public float omega = 2f;          // радиан в секунду (знак - сторона кружения)
    public float ang;
    public float hopHeight = 0.12f;
    public bool arrived;

    Transform body;
    float hopT, waitT;
    Vector3 wanderTo;
    bool inited;

    void Init()
    {
        inited = true;
        body = transform.Find("Body");
        hopT = Random.value * 6f;
        wanderTo = transform.position;
    }

    public void GoTo(Vector3 p, float sp)
    {
        target = p;
        speed = sp;
        arrived = false;
        mode = Mode.Goto;
    }

    public void Circle(Vector3 c, float r, float w, float startAng)
    {
        center = c;
        radius = r;
        omega = w;
        ang = startAng;
        mode = Mode.Orbit;
    }

    public void Roam(Vector3 c, float r)
    {
        center = c;
        radius = r;
        mode = Mode.Wander;
    }

    void Update()
    {
        if (!inited) Init();
        float dt = Time.deltaTime;
        bool moving = false;
        if (mode == Mode.Goto)
        {
            moving = Step(target, speed, dt);
            arrived = !moving;
        }
        else if (mode == Mode.Orbit)
        {
            ang += omega * dt;
            Vector3 p = center + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * radius;
            Vector3 d = p - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 12f * dt);
            p.y = transform.position.y;
            transform.position = p;
            moving = true;
        }
        else if (mode == Mode.Wander)
        {
            if (waitT > 0f) waitT -= dt;
            else
            {
                moving = Step(wanderTo, speed * 0.5f, dt);
                if (!moving)
                {
                    waitT = Random.Range(0.3f, 2.2f);
                    wanderTo = center + new Vector3(Random.Range(-radius, radius), 0f, Random.Range(-radius, radius));
                }
            }
        }

        if (body != null)
        {
            if (moving) hopT += dt * 16f;
            body.localPosition = new Vector3(0f, moving ? Mathf.Abs(Mathf.Sin(hopT)) * hopHeight : 0f, 0f);
        }
    }

    bool Step(Vector3 to, float sp, float dt)
    {
        Vector3 d = to - transform.position;
        d.y = 0f;
        float dist = d.magnitude;
        if (dist < 0.1f) return false;
        Vector3 dir = d / dist;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 12f * dt);
        transform.position += dir * Mathf.Min(sp * dt, dist);
        return true;
    }
}
