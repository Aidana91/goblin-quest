using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Основа каждой главы: строит мир в Build() и ведёт сюжет в Run().
public abstract class Chapter : MonoBehaviour
{
    protected Game G;
    public PlayerController Hero;
    public CameraRig Cam;

    public abstract string MusicId { get; }

    // Мелодии, которые понадобятся дальше: их «играет» синтезатор в фоне заранее
    public virtual string[] Prewarm { get { return new string[0]; } }

    public void Begin(Game g)
    {
        G = g;
        Build();
    }

    protected abstract void Build();
    public abstract IEnumerator Run();

    // Крупная надпись по центру экрана на несколько секунд
    protected IEnumerator ShowBanner(string title, string sub, float secs)
    {
        G.ui.Banner = title;
        G.ui.BannerSub = sub;
        yield return new WaitForSeconds(secs);
        G.ui.Banner = "";
        G.ui.BannerSub = "";
    }

    // ---------- кино-режим ----------

    // Кто в кадре во время реплики: на кого смотреть, на какой высоте и с какого расстояния
    protected class Subject
    {
        public Transform t;
        public float look;     // высота точки, на которую смотрит камера
        public float dist;     // расстояние спереди
        public float side;     // сдвиг вбок (камера чуть сбоку, а не строго в лоб)
        public float up;       // насколько камера выше точки взгляда
    }

    protected static Subject Subj(Transform t, float look, float dist, float side = 1.1f, float up = 0.3f)
    {
        return new Subject { t = t, look = look, dist = dist, side = side, up = up };
    }

    protected void CinemaOn() { G.ui.Cinema = true; }

    protected void CinemaOff()
    {
        G.ui.Cinema = false;
        if (Cam != null) Cam.Release();
    }

    protected void ShotOn(Subject s, bool cut)
    {
        if (Cam == null || s == null || s.t == null) return;
        Vector3 look = s.t.position + Vector3.up * s.look;
        Vector3 pos = s.t.position + s.t.forward * s.dist + s.t.right * s.side + Vector3.up * (s.look + s.up);
        if (cut) Cam.Cut(pos, look);
        else Cam.Pan(pos, look, 3.2f);
    }

    // Кино-диалог: на каждой реплике камера плавно переезжает к говорящему; остальные говорят из общего плана.
    protected IEnumerator CineSay(string[] lines, Dictionary<string, Subject> who, Vector3 widePos, Vector3 wideLook)
    {
        G.LineHook = name =>
        {
            Subject s;
            if (name != null && who != null && who.TryGetValue(name, out s) && s.t != null) ShotOn(s, false);
            else if (Cam != null) Cam.Pan(widePos, wideLook, 2.2f);
        };
        yield return G.Say(lines);
        G.LineHook = null;
    }

    protected static void Lighting(Color ambient, bool fog, Color fogColor, float density)
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        RenderSettings.skybox = null;
        RenderSettings.fog = fog;
        if (fog)
        {
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = density;
        }
    }

    protected Light Sun(Vector3 euler, float intensity, Color col)
    {
        GameObject go = new GameObject("Sun");
        go.transform.SetParent(transform, false);
        go.transform.rotation = Quaternion.Euler(euler);
        Light l = go.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = intensity;
        l.color = col;
        l.shadows = LightShadows.None;
        return l;
    }

    protected Camera MakeCamera(Color background)
    {
        GameObject go = new GameObject("Camera");
        go.transform.SetParent(transform, false);
        go.tag = "MainCamera";
        Camera cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = background;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 400f;
        cam.fieldOfView = 60f;
        go.AddComponent<AudioListener>();
        return cam;
    }

    // Камера от третьего лица, следящая за героем
    protected CameraRig MakeFollowCamera(Color background, float dist, float ceilingY)
    {
        Camera cam = MakeCamera(background);
        CameraRig rig = cam.gameObject.AddComponent<CameraRig>();
        rig.dist = dist;
        rig.ceilingY = ceilingY;
        Cam = rig;
        return rig;
    }

    protected PlayerController MakeHero(Vector3 pos, float yaw, bool lantern)
    {
        GameObject go = new GameObject("Hero");
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.layer = 2;   // «Ignore Raycast»: камера не упирается в героя

        CharacterController cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.3f;
        cc.skinWidth = 0.04f;

        HumanoidRig rig = Characters.Hero(go.transform);
        PlayerController pc = go.AddComponent<PlayerController>();
        pc.rig = rig;
        pc.cam = Cam;

        if (lantern)
            Prims.PointLight(go.transform, new Vector3(0f, 2.4f, 0f), new Color(1f, 0.85f, 0.6f), 1.3f, 11f);

        Hero = pc;
        if (Cam != null)
        {
            Cam.target = go.transform;
            Cam.yaw = yaw;
            Cam.Snap();
        }
        return pc;
    }
}
