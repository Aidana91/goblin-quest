using System.Collections.Generic;
using UnityEngine;

// Всё, с чем герой взаимодействует клавишей E.
public abstract class Interactable : MonoBehaviour
{
    public static readonly List<Interactable> All = new List<Interactable>();

    public string prompt = "действие";
    public float reach = 2.6f;

    protected virtual void OnEnable() { All.Add(this); }
    protected virtual void OnDisable() { All.Remove(this); }

    public virtual bool CanInteract { get { return true; } }
    public abstract void Interact();

    public static Interactable Nearest(Vector3 from)
    {
        Interactable best = null;
        float bestD = float.MaxValue;
        for (int i = 0; i < All.Count; i++)
        {
            Interactable it = All[i];
            if (it == null || !it.CanInteract) continue;
            Vector3 d = it.transform.position - from;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist <= it.reach && dist < bestD) { bestD = dist; best = it; }
        }
        return best;
    }
}

// Универсальная точка взаимодействия: поведение задаёт глава через лямбду.
public class Hotspot : Interactable
{
    public System.Action act;
    public System.Func<bool> enabledWhen;

    public override bool CanInteract { get { return enabledWhen == null || enabledWhen(); } }

    public override void Interact()
    {
        if (act != null) act();
    }

    public static Hotspot Add(GameObject go, string prompt, System.Action act, float reach = 2.6f, System.Func<bool> when = null)
    {
        Hotspot h = go.AddComponent<Hotspot>();
        h.prompt = prompt;
        h.act = act;
        h.reach = reach;
        h.enabledWhen = when;
        return h;
    }
}
