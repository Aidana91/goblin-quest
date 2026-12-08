using System.Collections.Generic;
using UnityEngine;

// Преследователь: идёт по «хлебным крошкам» героя, поэтому не застревает в стенах без NavMesh.
public class Chaser : MonoBehaviour
{
    public Monster mon;
    public List<Vector3> trail;
    public Transform hero;
    public float speed = 5f;
    public int idx;
    public bool active;
    public System.Func<Vector3, float> terrain;   // множитель скорости на местности (лужи)

    void Update()
    {
        if (mon == null) return;
        Game g = Game.I;
        if (!active || hero == null || trail == null || (g != null && g.Frozen))
        {
            mon.SetMoving(false);
            return;
        }

        int guard = 0;
        while (idx < trail.Count && Util.FlatDist(transform.position, trail[idx]) < 0.8f && guard++ < 8) idx++;

        Vector3 target = idx < trail.Count ? trail[idx] : hero.position;
        Vector3 d = target - transform.position;
        d.y = 0f;
        float dist = d.magnitude;
        if (dist < 0.05f) { mon.SetMoving(false); return; }

        float mul = terrain != null ? terrain(transform.position) : 1f;
        Vector3 dir = d / dist;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
        transform.position += dir * Mathf.Min(speed * mul * Time.deltaTime, dist);
        mon.SetMoving(true);
    }

    public void PlaceOnTrail(int index)
    {
        if (trail == null || trail.Count == 0) return;
        idx = Mathf.Clamp(index, 0, trail.Count - 1);
        Vector3 p = trail[idx];
        p.y = transform.position.y;
        transform.position = p;
    }
}
