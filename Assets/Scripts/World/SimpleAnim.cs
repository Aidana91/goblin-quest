using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Проигрывает анимации из FBX без Animator Controller (через Playables API).
public class SimpleAnim : MonoBehaviour
{
    Animator animator;
    AnimationClip[] clips = new AnimationClip[0];
    PlayableGraph graph;
    AnimationClipPlayable player;
    AnimationClip curClip;
    string curKey = "";
    bool loop;

    public void Init(Animator a, AnimationClip[] all)
    {
        animator = a;
        List<AnimationClip> list = new List<AnimationClip>();
        if (all != null)
            foreach (AnimationClip c in all)
                if (c != null && !c.name.StartsWith("__preview__")) list.Add(c);
        clips = list.ToArray();
    }

    public AnimationClip Find(string key)
    {
        string k = key.ToLowerInvariant();
        foreach (AnimationClip c in clips)
            if (c.name.ToLowerInvariant().Contains(k)) return c;
        return null;
    }

    public bool Has(string key) { return Find(key) != null; }

    // key - часть названия клипа: "idle", "running", "walk", "flying", "attack", "death", "spawn", "hit"
    public bool Play(string key, bool looped = true, float speed = 1f)
    {
        if (animator == null) return false;
        if (key == curKey && graph.IsValid()) return true;
        AnimationClip clip = Find(key);
        if (clip == null) return false;

        DestroyGraph();
        graph = PlayableGraph.Create("GQ_" + gameObject.name);
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Anim", animator);
        player = AnimationClipPlayable.Create(graph, clip);
        player.SetSpeed(speed);
        output.SetSourcePlayable(player);
        graph.Play();
        curClip = clip;
        curKey = key;
        loop = looped;
        return true;
    }

    void Update()
    {
        if (loop && graph.IsValid() && curClip != null && curClip.length > 0.01f)
        {
            double t = player.GetTime();
            if (t >= curClip.length) player.SetTime(t - curClip.length);
        }
    }

    void DestroyGraph()
    {
        if (graph.IsValid()) graph.Destroy();
        curKey = "";
    }

    void OnDestroy() { DestroyGraph(); }
}
