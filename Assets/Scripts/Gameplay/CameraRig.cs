using UnityEngine;

// Камера от третьего лица: ← → или правая кнопка мыши поворачивают, колесо приближает.
public class CameraRig : MonoBehaviour
{
    public Transform target;
    public float yaw;
    public float pitch = 22f;
    public float dist = 6.5f;
    public float minDist = 3f;
    public float maxDist = 11f;
    public float height = 1.6f;
    public float ceilingY;      // >0: камера не поднимается выше потолка

    // ---------- кино-режим: камеру ведёт сцена ----------
    public bool manual;
    Vector3 mPos, mLook, mCurLook;
    float mRate = 3f;
    float shakeT, shakeAmp;
    public float drift = 0.12f;   // медленный наезд камеры, м/с

    // Мгновенный «монтажный» переход на новый план
    public void Cut(Vector3 pos, Vector3 look)
    {
        manual = true;
        mPos = pos;
        mLook = look;
        mCurLook = look;
        mRate = 3f;
        transform.position = pos;
        Vector3 d = look - pos;
        if (d.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(d);
    }

    // Плавный переезд на новый план (rate: чем больше, тем быстрее)
    public void Pan(Vector3 pos, Vector3 look, float rate = 2.5f)
    {
        if (!manual) mCurLook = look;
        manual = true;
        mPos = pos;
        mLook = look;
        mRate = rate;
    }

    public void Shake(float secs, float amp) { shakeT = secs; shakeAmp = amp; }

    // Вернуть камеру герою
    public void Release()
    {
        manual = false;
        Snap();
    }

    void ManualUpdate()
    {
        float dt = Time.deltaTime;
        Vector3 toLook = mLook - mPos;
        if (toLook.magnitude > 2.5f) mPos += toLook.normalized * drift * dt;
        Vector3 pos = Vector3.Lerp(transform.position, mPos, 1f - Mathf.Exp(-mRate * dt));
        mCurLook = Vector3.Lerp(mCurLook, mLook, 1f - Mathf.Exp(-mRate * 1.3f * dt));
        if (shakeT > 0f)
        {
            shakeT -= dt;
            pos += new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * shakeAmp * Mathf.Clamp01(shakeT * 2f);
        }
        transform.position = pos;
        Vector3 d = mCurLook - pos;
        if (d.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(d);
    }

    public void Snap()
    {
        if (target == null) return;
        transform.position = Desired();
        transform.rotation = Quaternion.LookRotation(Pivot() - transform.position);
    }

    Vector3 Pivot() { return target.position + Vector3.up * height; }

    Vector3 Desired()
    {
        Vector3 pivot = Pivot();
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desired = pivot - rot * Vector3.forward * dist;
        Vector3 dv = desired - pivot;
        float len = dv.magnitude;
        RaycastHit hit;
        if (len > 0.01f && Physics.SphereCast(pivot, 0.25f, dv / len, out hit, len, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            desired = pivot + dv / len * Mathf.Max(0.8f, hit.distance - 0.15f);
        if (ceilingY > 0f) desired.y = Mathf.Min(desired.y, ceilingY - 0.6f);
        return desired;
    }

    void LateUpdate()
    {
        if (manual) { ManualUpdate(); return; }
        if (target == null) return;
        Game g = Game.I;
        if (g != null && !g.ui.Interrogating)
        {
            yaw += In.CamTurn() * 100f * Time.deltaTime;
            if (In.RightMouse())
            {
                Vector2 d = In.LookDelta();
                yaw += d.x * 0.25f;
                pitch = Mathf.Clamp(pitch - d.y * 0.2f, 8f, 55f);
            }
            dist = Mathf.Clamp(dist - In.Scroll() * 0.6f, minDist, maxDist);
        }

        Vector3 desired = Desired();
        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-14f * Time.deltaTime));
        Vector3 look = Pivot() - transform.position;
        if (look.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(look);
    }
}
