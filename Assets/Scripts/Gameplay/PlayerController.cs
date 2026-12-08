using UnityEngine;

// Герой: WASD - ходить относительно камеры, E - действие рядом с объектом.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController I;

    public HumanoidRig rig;
    public CameraRig cam;
    public float speed = 5.2f;
    public float speedMul = 1f;
    public bool canSprint = true;   // можно ли бежать по Shift
    public float stamina = 1f;      // 0..1: на сколько хватит сил бежать
    bool tired;
    float runK = 1f;               // плавный множитель скорости бега
    bool scripted;                 // героя ведёт кат-сцена: управление не трогает позу и ходьбу

    CharacterController cc;
    float vy;

    void Awake()
    {
        I = this;
        cc = GetComponent<CharacterController>();
    }

    void OnDestroy() { if (I == this) I = null; }

    public void Teleport(Vector3 p)
    {
        cc.enabled = false;
        transform.position = p;
        cc.enabled = true;
        vy = 0f;
    }

    // Кат-сцена: герой сам идёт по точкам (шаги через Teleport, чтобы не мешал CharacterController)
    public System.Collections.IEnumerator WalkPath(Vector3[] pts, float spd)
    {
        scripted = true;
        if (Game.I != null) Game.I.ui.Prompt = "";
        for (int i = 0; i < pts.Length; i++)
        {
            Vector3 target = pts[i];
            target.y = transform.position.y;
            while (true)
            {
                Vector3 d = target - transform.position;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist < 0.12f) break;
                Vector3 dir = d / dist;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
                Teleport(transform.position + dir * Mathf.Min(spd * Time.deltaTime, dist));
                if (rig != null) rig.walk = 1f;
                yield return null;
            }
        }
        if (rig != null) rig.walk = 0f;
        scripted = false;
    }

    void Update()
    {
        Game g = Game.I;
        if (g == null) return;
        if (scripted) return;

        if (g.Frozen)
        {
            if (rig != null) rig.walk = Mathf.MoveTowards(rig.walk, 0f, 10f * Time.deltaTime);
            g.ui.Prompt = "";
            return;
        }

        Vector2 m = In.Move();
        Vector3 fwd = Vector3.forward, right = Vector3.right;
        if (cam != null)
        {
            fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
        }
        Vector3 dir = fwd * m.y + right * m.x;
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 12f * Time.deltaTime);

        // бег: Shift ускоряет примерно на половину, силы хватает секунд на пять и они быстро возвращаются
        bool moving = dir.sqrMagnitude > 0.01f;
        bool running = false;
        if (canSprint)
        {
            running = In.SprintHeld() && moving && !tired;
            if (running)
            {
                stamina -= 0.2f * Time.deltaTime;
                if (stamina <= 0f) { stamina = 0f; tired = true; running = false; }
            }
            else
            {
                stamina = Mathf.Min(1f, stamina + (moving ? 0.28f : 0.45f) * Time.deltaTime);
                if (tired && stamina > 0.25f) tired = false;
            }
        }
        runK = Mathf.MoveTowards(runK, running ? 1.55f : 1f, 7f * Time.deltaTime);

        vy = cc.isGrounded ? -2f : vy - 20f * Time.deltaTime;
        cc.Move((dir * speed * speedMul * runK + Vector3.up * vy) * Time.deltaTime);
        if (rig != null) rig.walk = Mathf.MoveTowards(rig.walk, dir.magnitude * (1f + (runK - 1f) * 0.45f), 8f * Time.deltaTime);

        Interactable it = g.busy ? null : Interactable.Nearest(transform.position);
        g.ui.Prompt = it != null ? "[E] " + it.prompt : "";
        if (it != null && In.InteractDown()) it.Interact();
    }
}
