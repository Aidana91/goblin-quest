using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

// Подписи над персонажами
public static class NameTags
{
    public class Tag { public Transform t; public string text; public float height; public Color col; }
    public static readonly List<Tag> All = new List<Tag>();

    public static void Add(Transform t, string text, float height, Color col)
    {
        All.Add(new Tag { t = t, text = text, height = height, col = col });
    }

    public static void Clear() { All.Clear(); }
}

// Весь интерфейс игры (IMGUI): меню, цель, сообщения, диалоги, допрос, затемнение.
// Работает одинаково в любой версии Unity и любом рендер-пайплайне, без Canvas и шрифтов.
public class Ui : MonoBehaviour
{
    // ---------- что включают главы ----------
    public string Objective = "";
    public string Prompt = "";
    public string Banner = "";
    public string BannerSub = "";
    public bool Hud;
    public bool ShowFragments;
    public bool Menu;
    public bool StartClicked;
    public bool QuitClicked;
    public bool Cinema;                      // кино-режим: чёрные полосы сверху и снизу
    public System.Action<Ui> ExtraGui;       // сюда глава может дорисовать свой интерфейс (танцы)

    public bool Interrogating { get { return brain != null; } }
    public bool LineActive { get { return lineActive; } }
    public bool LineComplete { get { return lineActive && revealed >= lineText.Length; } }

    static readonly Color Gold = new Color(1f, 0.82f, 0.3f);
    static readonly Color Panel = new Color(0.05f, 0.04f, 0.09f, 0.93f);

    string toast = "";
    float toastUntil;

    bool lineActive;
    string lineWho = "", lineText = "";
    float revealF;
    int revealed;
    Color lineColor = Color.white;
    float linePitch = 1f;

    MonsterBrain brain;
    string brainTitle = "";
    string input = "";

    float fade = 1f;
    float cineK;
    readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
    GUIStyle fieldStyle, buttonStyle, bigButtonStyle;
    Texture2D texField, texBtn, texBtnHover;

    // ---------- API для игры ----------

    public void Toast(string s, float secs = 3.2f)
    {
        toast = s;
        toastUntil = Time.unscaledTime + secs;
    }

    public void ShowLine(string who, string text)
    {
        lineActive = true;
        lineWho = who;
        lineText = text;
        revealF = 0f;
        revealed = 0;
        lineColor = SpeakerColor(who);
        linePitch = SpeakerPitch(who);
    }

    public void FinishLine() { revealed = lineText.Length; revealF = revealed; }
    public void HideLine() { lineActive = false; }

    public void BeginInterrogation(MonsterBrain b, string title)
    {
        brain = b;
        brainTitle = title;
        input = "";
    }

    public void EndInterrogation() { brain = null; }

    public void FadeSet(float v) { fade = v; }

    public IEnumerator FadeTo(float target, float secs)
    {
        float start = fade;
        float t = 0f;
        while (t < secs)
        {
            t += Time.unscaledDeltaTime;
            fade = Mathf.Lerp(start, target, Mathf.Clamp01(t / secs));
            yield return null;
        }
        fade = target;
    }

    public void ResetAll()
    {
        lineActive = false;
        brain = null;
        Prompt = "";
        Banner = "";
        BannerSub = "";
        Objective = "";
        toast = "";
        Hud = false;
        ShowFragments = false;
        Menu = false;
        StartClicked = false;
        QuitClicked = false;
        Cinema = false;
        cineK = 0f;
        ExtraGui = null;
        NameTags.Clear();
    }

    public static Color SpeakerColor(string who)
    {
        switch (who)
        {
            case "Герой": return new Color(1f, 0.82f, 0.3f);
            case "Костя": return new Color(0.93f, 0.9f, 0.78f);
            case "Бульк": return new Color(0.45f, 0.9f, 0.35f);
            case "Шуша": return new Color(0.72f, 0.52f, 0.97f);
            case "Принцесса": return new Color(1f, 0.55f, 0.75f);
            case "Сестра": return new Color(0.9f, 0.3f, 0.4f);
            case "Дракоша": return new Color(1f, 0.55f, 0.25f);
            case "Крысиный король": return new Color(0.92f, 0.72f, 0.42f);
            case "Крысы": return new Color(0.78f, 0.78f, 0.82f);
            case "Разговорник": return new Color(0.85f, 0.7f, 0.45f);
            default: return new Color(0.75f, 0.78f, 0.85f);
        }
    }

    public static float SpeakerPitch(string who)
    {
        switch (who)
        {
            case "Костя": return 1.1f;
            case "Бульк": return 0.6f;
            case "Шуша": return 1.9f;
            case "Принцесса": return 1.5f;
            case "Сестра": return 1.35f;
            case "Дракоша": return 0.4f;
            case "Крысиный король": return 0.7f;
            case "Крысы": return 2.0f;
            case "Герой": return 1.0f;
            default: return 0.85f;
        }
    }

    // ---------- обновление ----------

    void Update()
    {
        cineK = Mathf.MoveTowards(cineK, Cinema ? 1f : 0f, Time.unscaledDeltaTime * 2.2f);
        if (lineActive && revealed < lineText.Length)
        {
            revealF += 55f * Time.unscaledDeltaTime;
            int n = Mathf.Min(lineText.Length, (int)revealF);
            if (n / 3 > revealed / 3) Sfx.Blip(linePitch);
            revealed = n;
        }
    }

    // ---------- рисование ----------

    static Texture2D Tex1(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        t.hideFlags = HideFlags.HideAndDontSave;
        return t;
    }

    GUIStyle Lbl(int size, FontStyle fs, TextAnchor anchor, bool wrap)
    {
        string key = size + "_" + (int)fs + "_" + (int)anchor + "_" + wrap;
        GUIStyle st;
        if (styles.TryGetValue(key, out st)) return st;
        st = new GUIStyle(GUI.skin.label);
        st.fontSize = size;
        st.fontStyle = fs;
        st.alignment = anchor;
        st.wordWrap = wrap;
        st.richText = true;
        st.clipping = TextClipping.Overflow;
        styles[key] = st;
        return st;
    }

    static readonly Regex TagRx = new Regex("<.*?>");

    public void Txt(Rect r, string s, int size, Color col, FontStyle fs = FontStyle.Normal,
             TextAnchor anchor = TextAnchor.UpperLeft, bool wrap = false, bool shadow = true)
    {
        GUIStyle st = Lbl(size, fs, anchor, wrap);
        if (shadow)
        {
            st.normal.textColor = new Color(0f, 0f, 0f, 0.75f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), TagRx.Replace(s, ""), st);
        }
        st.normal.textColor = col;
        GUI.Label(r, s, st);
    }

    public static void Fill(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    public static void Border(Rect r, float w, Color c)
    {
        Fill(new Rect(r.x, r.y, r.width, w), c);
        Fill(new Rect(r.x, r.yMax - w, r.width, w), c);
        Fill(new Rect(r.x, r.y, w, r.height), c);
        Fill(new Rect(r.xMax - w, r.y, w, r.height), c);
    }

    void EnsureStyles()
    {
        if (fieldStyle != null) return;
        texField = Tex1(new Color(0.13f, 0.12f, 0.2f, 1f));
        texBtn = Tex1(new Color(0.55f, 0.36f, 0.1f, 1f));
        texBtnHover = Tex1(new Color(0.8f, 0.55f, 0.15f, 1f));

        fieldStyle = new GUIStyle(GUI.skin.textField);
        fieldStyle.fontSize = 26;
        fieldStyle.normal.background = texField;
        fieldStyle.focused.background = texField;
        fieldStyle.hover.background = texField;
        fieldStyle.active.background = texField;
        fieldStyle.normal.textColor = Color.white;
        fieldStyle.focused.textColor = Color.white;
        fieldStyle.hover.textColor = Color.white;
        fieldStyle.alignment = TextAnchor.MiddleLeft;
        fieldStyle.padding = new RectOffset(12, 12, 6, 6);

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 24;
        buttonStyle.fontStyle = FontStyle.Bold;
        buttonStyle.normal.background = texBtn;
        buttonStyle.hover.background = texBtnHover;
        buttonStyle.active.background = texBtnHover;
        buttonStyle.normal.textColor = Color.white;
        buttonStyle.hover.textColor = Color.white;
        buttonStyle.active.textColor = Color.white;

        bigButtonStyle = new GUIStyle(buttonStyle);
        bigButtonStyle.fontSize = 36;
    }

    void OnGUI()
    {
        EnsureStyles();
        float s = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        float offX = (Screen.width - 1280f * s) * 0.5f;
        float offY = (Screen.height - 720f * s) * 0.5f;
        GUI.matrix = Matrix4x4.TRS(new Vector3(offX, offY, 0f), Quaternion.identity, new Vector3(s, s, 1f));

        if (Menu) DrawMenu();
        else
        {
            if (Hud && cineK < 0.5f) DrawHud();
            DrawNameTags(s, offX, offY);
            if (cineK > 0.001f) DrawCinemaBars();
            if (Banner.Length > 0) DrawBanner();
            if (lineActive) DrawDialogue();
            if (brain != null) DrawInterrogation();
            if (ExtraGui != null) ExtraGui(this);
        }

        if (fade > 0.001f) Fill(new Rect(-3000f, -3000f, 7000f, 7000f), new Color(0f, 0f, 0f, fade));
    }

    // ---------- меню ----------

    void DrawMenu()
    {
        Fill(new Rect(-3000f, -3000f, 7000f, 7000f), new Color(0.03f, 0.02f, 0.08f, 0.35f));
        Txt(new Rect(0, 40, 1280, 100), "Гоблин и пещера монстров", 72, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
        Txt(new Rect(0, 140, 1280, 40), "Квест: убеди монстров, что ты настоящий гоблин", 28,
            new Color(0.9f, 0.88f, 0.95f), FontStyle.Normal, TextAnchor.MiddleCenter);

        if (GUI.Button(new Rect(490f, 400f, 300f, 76f), "Играть", bigButtonStyle)) StartClicked = true;
        if (GUI.Button(new Rect(490f, 494f, 300f, 52f), "Выход", buttonStyle)) QuitClicked = true;

        Txt(new Rect(0, 636, 1280, 28),
            "WASD / стрелки: ходить    Shift: бежать    E: действие    Пробел / клик: дальше    ← →  или правая кнопка мыши: камера    Esc: меню",
            18, new Color(0.85f, 0.85f, 0.92f), FontStyle.Normal, TextAnchor.MiddleCenter);
        Txt(new Rect(0, 672, 1280, 24),
            "3D-модели монстров: Animated Monsters by Quaternius (CC0)",
            16, new Color(0.7f, 0.7f, 0.8f), FontStyle.Normal, TextAnchor.MiddleCenter);

    }

    // ---------- HUD ----------

    void DrawHud()
    {
        if (!string.IsNullOrEmpty(Objective))
        {
            GUIStyle body = Lbl(21, FontStyle.Normal, TextAnchor.UpperLeft, true);
            float h = body.CalcHeight(new GUIContent(Objective), 430f) + 44f;
            Rect r = new Rect(20, 20, 470, h);
            Fill(r, new Color(0.05f, 0.04f, 0.09f, 0.78f));
            Border(r, 2, new Color(1f, 0.82f, 0.3f, 0.6f));
            Txt(new Rect(r.x + 16, r.y + 6, 430, 26), "ЦЕЛЬ", 17, Gold, FontStyle.Bold);
            Txt(new Rect(r.x + 16, r.y + 30, 440, h - 34), Objective, 21, Color.white, FontStyle.Normal, TextAnchor.UpperLeft, true);
        }

        if (ShowFragments)
        {
            Rect r = new Rect(1280 - 270, 20, 250, 58);
            Fill(r, new Color(0.05f, 0.04f, 0.09f, 0.78f));
            Border(r, 2, new Color(1f, 0.82f, 0.3f, 0.6f));
            Txt(new Rect(r.x + 12, r.y + 15, 110, 30), "Ключи:", 24, Color.white, FontStyle.Bold);
            for (int i = 0; i < GameState.FragmentsNeeded; i++)
            {
                Rect k = new Rect(r.x + 100 + i * 46, r.y + 13, 34, 32);
                Fill(k, i < GameState.Fragments ? Gold : new Color(0.25f, 0.25f, 0.3f, 1f));
                Border(k, 2, new Color(0f, 0f, 0f, 0.6f));
            }
        }

        if (Time.unscaledTime < toastUntil && toast.Length > 0)
        {
            GUIStyle st = Lbl(26, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            Vector2 sz = st.CalcSize(new GUIContent(TagRx.Replace(toast, "")));
            float w = Mathf.Min(1100f, sz.x + 70f);
            Rect r = new Rect((1280f - w) * 0.5f, 100f, w, 52f);
            Fill(r, new Color(0.05f, 0.04f, 0.09f, 0.88f));
            Border(r, 2, Gold);
            Txt(r, toast, 26, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        if (!lineActive && brain == null && Prompt.Length > 0)
        {
            Rect r = new Rect(440, 628, 400, 52);
            Fill(r, new Color(0.05f, 0.04f, 0.09f, 0.85f));
            Border(r, 2, new Color(1f, 1f, 1f, 0.5f));
            Txt(r, Prompt, 28, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        PlayerController pc = PlayerController.I;
        if (pc != null && pc.canSprint && (pc.stamina < 0.995f || In.SprintHeld()))
        {
            Rect sb = new Rect(20, 662, 230, 14);
            Fill(sb, new Color(0.1f, 0.1f, 0.15f, 0.85f));
            Fill(new Rect(sb.x, sb.y, sb.width * Mathf.Clamp01(pc.stamina), sb.height),
                pc.stamina > 0.3f ? new Color(0.4f, 0.85f, 0.45f) : new Color(0.95f, 0.5f, 0.25f));
            Border(sb, 2, new Color(1f, 1f, 1f, 0.5f));
            Txt(new Rect(sb.xMax + 12, sb.y - 7, 240, 26), "Shift: бежать", 19, Color.white);
        }

        Txt(new Rect(20, 694, 1240, 22), "WASD: ходить    E: действие    ← →  / правая кнопка мыши: камера    колесо: приближение    Esc: меню",
            15, new Color(1f, 1f, 1f, 0.55f));
    }

    void DrawNameTags(float s, float offX, float offY)
    {
        Camera cam = Camera.main;
        if (cam == null || NameTags.All.Count == 0) return;
        for (int i = NameTags.All.Count - 1; i >= 0; i--)
        {
            NameTags.Tag tg = NameTags.All[i];
            if (tg.t == null) { NameTags.All.RemoveAt(i); continue; }
            if (!tg.t.gameObject.activeInHierarchy) continue;
            Vector3 sp = cam.WorldToScreenPoint(tg.t.position + Vector3.up * tg.height);
            if (sp.z < 0.5f || sp.z > 28f) continue;
            float vx = (sp.x - offX) / s;
            float vy = (Screen.height - sp.y - offY) / s;
            Color c = tg.col;
            c.a = Mathf.Clamp01((28f - sp.z) / 8f);
            Txt(new Rect(vx - 150f, vy - 16f, 300f, 32f), tg.text, 22, c, FontStyle.Bold, TextAnchor.MiddleCenter);
        }
    }

    void DrawCinemaBars()
    {
        float h = 56f * cineK;
        Color black = new Color(0f, 0f, 0f, 1f);
        Fill(new Rect(-3000f, h - 3000f, 7000f, 3000f), black);
        Fill(new Rect(-3000f, 720f - h, 7000f, 3000f), black);
    }

    void DrawBanner()
    {
        Txt(new Rect(0, 150, 1280, 110), Banner, 96, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
        if (BannerSub.Length > 0)
            Txt(new Rect(0, 255, 1280, 80), BannerSub, 26, Color.white, FontStyle.Normal, TextAnchor.UpperCenter, true);
    }

    // ---------- диалог ----------

    void DrawDialogue()
    {
        float dy = -40f * cineK;
        Rect box = new Rect(80, 500 + dy, 1120, 190);
        Fill(box, Panel);
        Border(box, 3, lineColor);
        if (lineWho.Length > 0)
        {
            Rect tab = new Rect(100, 468 + dy, Mathf.Max(180f, lineWho.Length * 22f + 50f), 42);
            Fill(tab, lineColor);
            Txt(tab, lineWho, 28, new Color(0.08f, 0.06f, 0.12f), FontStyle.Bold, TextAnchor.MiddleCenter, false, false);
        }
        string shown = lineText.Substring(0, Mathf.Min(revealed, lineText.Length));
        Txt(new Rect(112, 520 + dy, 1056, 150), shown, 28, Color.white, FontStyle.Normal, TextAnchor.UpperLeft, true);
        if (LineComplete && Mathf.Repeat(Time.unscaledTime, 1f) < 0.65f)
            Txt(new Rect(1000, 660 + dy, 190, 26), "Пробел  >>", 20, new Color(1f, 1f, 1f, 0.7f), FontStyle.Normal, TextAnchor.MiddleRight);
    }

    // ---------- допрос ----------

    void SendInput()
    {
        string t = input.Trim();
        if (t.Length == 0 || brain == null) return;
        input = "";
        Game.I.StartCoroutine(brain.Say(t));
    }

    void DrawInterrogation()
    {
        MonsterBrain b = brain;
        Rect panel = new Rect(40, 24, 840, 672);
        Fill(panel, new Color(0.05f, 0.04f, 0.09f, 0.95f));
        Border(panel, 3, new Color(1f, 0.82f, 0.3f, 0.7f));
        Txt(new Rect(70, 34, 780, 46), brainTitle, 34, Gold, FontStyle.Bold);

        // шкала доверия
        Rect bar = new Rect(70, 92, 780, 32);
        Fill(bar, new Color(0.15f, 0.14f, 0.2f, 1f));
        float frac = Mathf.Clamp01(b.Trust / (float)b.TrustToWin);
        Color red = new Color(0.85f, 0.25f, 0.25f), yel = new Color(0.95f, 0.8f, 0.25f), grn = new Color(0.35f, 0.85f, 0.4f);
        Color bc = frac < 0.4f ? Color.Lerp(red, yel, frac / 0.4f) : Color.Lerp(yel, grn, (frac - 0.4f) / 0.6f);
        Fill(new Rect(bar.x, bar.y, bar.width * frac, bar.height), bc);
        Border(bar, 2, new Color(1f, 1f, 1f, 0.4f));
        Txt(bar, "Доверие: " + b.Trust + " / " + b.TrustToWin, 21, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        if (Time.time - b.DeltaTime < 2.5f && b.LastDelta != 0)
            Txt(new Rect(bar.xMax - 120, 60, 120, 30), (b.LastDelta > 0 ? "+" : "") + b.LastDelta, 28,
                b.LastDelta > 0 ? grn : red, FontStyle.Bold, TextAnchor.MiddleRight);

        // лог разговора (новые снизу)
        Rect logRect = new Rect(70, 138, 780, 392);
        Fill(logRect, new Color(0f, 0f, 0f, 0.35f));
        GUI.BeginGroup(logRect);
        GUIStyle chat = Lbl(25, FontStyle.Normal, TextAnchor.UpperLeft, true);
        float w = logRect.width - 24f;
        float y = logRect.height - 8f;
        if (b.Busy)
        {
            int dots = 1 + (int)(Time.unscaledTime * 2.5f) % 3;
            string th = "<i><color=#aaaaaa>" + b.Name + " думает" + new string('.', dots) + "</color></i>";
            float h = chat.CalcHeight(new GUIContent(th), w) + 6f;
            y -= h;
            GUI.Label(new Rect(12, y, w, h), th, chat);
        }
        for (int i = b.Log.Count - 1; i >= 0 && y > -300f; i--)
        {
            ChatLine ln = b.Log[i];
            string safe = ln.text.Replace("<", "‹").Replace(">", "›");
            string txt = ln.player
                ? "<color=#f5d76e><b>Ты:</b></color> " + safe
                : "<color=#ece6d0><b>" + b.Name + ":</b></color> " + safe;
            float h = chat.CalcHeight(new GUIContent(txt), w) + 10f;
            y -= h;
            GUI.Label(new Rect(12, y, w, h), txt, chat);
        }
        GUI.EndGroup();

        // поле ввода
        bool canType = !b.Busy && !b.Finished;
        Event e = Event.current;
        if (canType && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
        {
            SendInput();
            e.Use();
        }
        GUI.enabled = canType;
        GUI.SetNextControlName("ask");
        input = GUI.TextField(new Rect(70, 546, 640, 54), input, 140, fieldStyle);
        if (GUI.Button(new Rect(722, 546, 128, 54), "Сказать", buttonStyle)) SendInput();
        GUI.enabled = true;
        if (canType && Event.current.type == EventType.Repaint && GUI.GetNameOfFocusedControl() != "ask")
            GUI.FocusControl("ask");

        Txt(new Rect(70, 608, 780, 28), "Enter: сказать     реплик осталось: " + b.MessagesLeft + "     F10: пропустить допрос",
            19, new Color(1f, 1f, 1f, 0.6f));
        Txt(new Rect(70, 640, 780, 28), "Подсказка: опирайся на темы из панели справа", 18, new Color(0.85f, 0.75f, 0.45f));

        // боковая панель: что герой знает
        Rect side = new Rect(896, 24, 344, 672);
        Fill(side, new Color(0.05f, 0.04f, 0.09f, 0.95f));
        Border(side, 3, new Color(0.85f, 0.7f, 0.45f, 0.7f));
        Txt(new Rect(916, 38, 310, 34), b.Preset == BrainPreset.Gate ? "Из Разговорника" : (b.Preset == BrainPreset.King ? "О чём любит слушать король" : "Что ты делал в пещере"), 24,
            new Color(0.85f, 0.7f, 0.45f), FontStyle.Bold, TextAnchor.UpperLeft, true);
        float fy = 90f;
        GUIStyle fs = Lbl(22, FontStyle.Normal, TextAnchor.UpperLeft, true);
        foreach (string fact in b.Facts)
        {
            string line = "- " + fact;
            float h = fs.CalcHeight(new GUIContent(line), 300f) + 12f;
            Txt(new Rect(916, fy, 304, h), line, 22, Color.white, FontStyle.Normal, TextAnchor.UpperLeft, true);
            fy += h;
        }
    }
}
