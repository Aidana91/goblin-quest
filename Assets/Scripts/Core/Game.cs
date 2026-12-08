using System.Collections;
using UnityEngine;

public enum ChapterId { Menu, Prologue, Cave, Escape, Rats, Ball }

// Главный управляющий объект: переключает главы, показывает диалоги, проводит допросы.
public class Game : MonoBehaviour
{
    public static Game I;

    public Ui ui;
    public Transform worldRoot;
    public Chapter chapter;
    public ChapterId current = ChapterId.Menu;
    public int freeze;      // >0: герой стоит (диалог, допрос)
    public bool busy;       // идёт сюжетное действие, другие действия заблокированы
    public System.Action<string> LineHook;   // вызывается, когда начинается реплика (кто говорит): кат-сцены двигают камеру

    bool transitioning;
    MonsterBrain activeBrain;

    public bool Frozen { get { return freeze > 0; } }

    void Awake()
    {
        I = this;
        Mats.Reset();
        GameState.Reset();
        Interactable.All.Clear();
        NameTags.Clear();
        ui = gameObject.AddComponent<Ui>();
        ui.FadeSet(1f);
        AudioSource sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        AudioSource mus = gameObject.AddComponent<AudioSource>();
        mus.playOnAwake = false;
        Sfx.Init(sfx);
        Music.Init(mus);
    }

    void OnDestroy() { if (I == this) I = null; }

    IEnumerator Start()
    {
        yield return GoTo(ChapterId.Menu);
    }

    void Update()
    {
        Music.Tick();
        if (In.EscapeDown() && !transitioning && current != ChapterId.Menu) Go(ChapterId.Menu);
        if (In.SkipDown() && ui.Interrogating && activeBrain != null) activeBrain.ForceWin();
        if (In.EcoDown())
        {
            Settings.ToggleEco();
            Toast(Settings.Eco ? "Экономный режим: 30 кадров/с" : "Обычный режим: 60 кадров/с");
        }
    }

    // ---------- смена глав ----------

    public Coroutine Go(ChapterId id) { return StartCoroutine(GoTo(id)); }

    public IEnumerator GoTo(ChapterId id)
    {
        if (transitioning) yield break;
        transitioning = true;

        yield return ui.FadeTo(1f, 0.45f);

        ui.ResetAll();
        freeze = 0;
        busy = false;
        activeBrain = null;
        LineHook = null;
        Interactable.All.Clear();
        if (worldRoot != null) Destroy(worldRoot.gameObject);
        yield return null;

        current = id;
        GameObject host = new GameObject("World_" + id);
        worldRoot = host.transform;
        chapter = CreateChapter(id, host);
        chapter.Begin(this);
        Music.Play(chapter.MusicId);
        foreach (string next in chapter.Prewarm) Music.Prewarm(next);   // следующая музыка готовится в фоне

        yield return null;
        yield return ui.FadeTo(0f, 0.6f);
        transitioning = false;
        chapter.StartCoroutine(chapter.Run());
    }

    static Chapter CreateChapter(ChapterId id, GameObject host)
    {
        switch (id)
        {
            case ChapterId.Prologue: return host.AddComponent<ChapterPrologue>();
            case ChapterId.Cave: return host.AddComponent<ChapterCave>();
            case ChapterId.Escape: return host.AddComponent<ChapterEscape>();
            case ChapterId.Rats: return host.AddComponent<ChapterRats>();
            case ChapterId.Ball: return host.AddComponent<ChapterBall>();
            default: return host.AddComponent<ChapterMenu>();
        }
    }

    // ---------- сюжетные действия ----------

    // Запускает сюжетное действие (диалог, допрос) на текущей главе; пока оно идёт, другие действия заблокированы.
    public void Flow(IEnumerator e)
    {
        if (busy || chapter == null) return;
        chapter.StartCoroutine(RunFlow(e));
    }

    IEnumerator RunFlow(IEnumerator e)
    {
        busy = true;
        yield return e;
        busy = false;
    }

    // Показывает реплики «Кто|Что» по очереди (Пробел / Enter / клик - дальше).
    public IEnumerator Say(string[] lines)
    {
        freeze++;
        foreach (string raw in lines)
        {
            int bar = raw.IndexOf('|');
            string who = bar >= 0 ? raw.Substring(0, bar) : "";
            string text = bar >= 0 ? raw.Substring(bar + 1) : raw;
            ui.ShowLine(who, text);
            if (LineHook != null) LineHook(who);
            yield return null;
            while (true)
            {
                if (In.AdvanceDown())
                {
                    if (!ui.LineComplete) ui.FinishLine();
                    else break;
                }
                yield return null;
            }
        }
        ui.HideLine();
        freeze--;
    }

    // Допрос монстра: пока герой не убедит, он начинает заново.
    public IEnumerator Interrogate(MonsterBrain brain, string title, string[] winLines, string[] loseLines)
    {
        while (true)
        {
            brain.Open();
            activeBrain = brain;
            ui.BeginInterrogation(brain, title);
            freeze++;
            while (!brain.Finished) yield return null;
            yield return new WaitForSeconds(2.4f);
            ui.EndInterrogation();
            freeze--;
            activeBrain = null;

            if (brain.Convinced)
            {
                Sfx.Success();
                yield return Say(winLines);
                yield break;
            }
            Sfx.Fail();
            yield return Say(loseLines);
        }
    }

    public void Toast(string s) { ui.Toast(s); }

    // Выход из игры (в редакторе просто останавливает Play)
    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
