using UnityEngine;

// Принцесса бежит рядом с героем, и они держатся за руки.
// Если рядом стена, принцесса переходит на другую сторону.
public class Companion : MonoBehaviour
{
    public Transform hero;
    public HumanoidRig heroRig, rig;
    public MapGrid map;           // карта уровня (чтобы принцесса не заходила в стены); можно не задавать
    public float gap = 1.05f;     // расстояние между героем и принцессой

    int side = 1;                 // +1: принцесса справа от героя, -1: слева
    Transform clasp;
    float swingT;
    bool holding = true;

    public bool Holding
    {
        get { return holding; }
        set
        {
            holding = value;
            if (clasp != null) clasp.gameObject.SetActive(value);
        }
    }

    void Start()
    {
        GameObject c = Prims.Sphere(transform.parent, "Clasp", Vector3.zero, 0.22f, Mats.Make(new Color(0.97f, 0.84f, 0.72f), 0.1f));
        clasp = c.transform;
        clasp.gameObject.SetActive(holding);
    }

    void OnDestroy()
    {
        if (clasp != null) Destroy(clasp.gameObject);
    }

    bool Free(Vector3 p)
    {
        if (map == null) return true;
        return map.IsFloor(Mathf.FloorToInt(p.x / MapGrid.Cell), Mathf.FloorToInt(p.z / MapGrid.Cell));
    }

    Vector3 Target()
    {
        Vector3 outward = hero.right * side;
        Vector3 tgt = hero.position + outward * gap;
        if (!Free(tgt + outward * 0.7f))
        {
            Vector3 other = hero.position - outward * gap;
            if (Free(other - outward * 0.7f)) { side = -side; tgt = other; }
            else tgt = hero.position - hero.forward * gap;
        }
        tgt.y = transform.position.y;
        return tgt;
    }

    // Мгновенно встать рядом (после телепорта героя)
    public void Snap()
    {
        if (hero == null) return;
        transform.position = Target();
        transform.rotation = hero.rotation;
    }

    void LateUpdate()
    {
        if (hero == null || rig == null) return;
        float dt = Time.deltaTime;

        Vector3 tgt = Target();
        transform.position = Vector3.Lerp(transform.position, tgt, 1f - Mathf.Exp(-26f * dt));
        transform.rotation = Quaternion.Slerp(transform.rotation, hero.rotation, 1f - Mathf.Exp(-12f * dt));
        rig.walk = heroRig != null ? heroRig.walk : 0f;

        if (!holding) return;

        // руки тянутся друг к другу (LateUpdate идёт после анимации ходьбы, поэтому перекрывает её)
        float walk = heroRig != null ? heroRig.walk : 0f;
        swingT += dt * (3f + walk * 7f);
        float sw = Mathf.Sin(swingT) * 12f * walk;
        const float reach = 24f;
        Transform heroHand = null, herHand = null;
        if (side > 0)
        {
            if (heroRig != null && heroRig.armR != null) { heroRig.armR.localRotation = Quaternion.Euler(sw, 0f, reach); heroHand = heroRig.armR; }
            if (rig.armL != null) { rig.armL.localRotation = Quaternion.Euler(sw, 0f, -reach); herHand = rig.armL; }
        }
        else
        {
            if (heroRig != null && heroRig.armL != null) { heroRig.armL.localRotation = Quaternion.Euler(sw, 0f, -reach); heroHand = heroRig.armL; }
            if (rig.armR != null) { rig.armR.localRotation = Quaternion.Euler(sw, 0f, reach); herHand = rig.armR; }
        }
        if (clasp != null && heroHand != null && herHand != null)
        {
            Vector3 a = heroHand.TransformPoint(new Vector3(0f, -0.58f, 0f));
            Vector3 b = herHand.TransformPoint(new Vector3(0f, -0.58f, 0f));
            clasp.position = (a + b) * 0.5f;
        }
    }
}
