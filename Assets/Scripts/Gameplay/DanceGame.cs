using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Ритм-игра «Королевский танец»: нажимай стрелки (или A/S/W/D) в тот момент, когда ноты долетают до линии.
// Мелодия «dance» играет 120 ударов в минуту, ноты привязаны к долям.
public class DanceGame : MonoBehaviour
{
    class Note { public float beat; public int lane; public bool done; public int grade = -1; }

    const string TrackId = "dance";
    const float FirstBeat = 8f;
    const float Lead = 2.0f;                  // за сколько секунд нота видна до удара
    const float Perfect = 0.12f, Good = 0.25f, Ok = 0.40f;
    public float latency = 0.06f;             // поправка на задержку звука

    readonly List<Note> notes = new List<Note>();
    Game G;
    bool running, finished, skipped;
    float bpm, t0;
    int score, combo, maxCombo, perfect, good, miss, okCount;
    string lastText = "";
    float lastTextT;
    Color lastCol = Color.white;
    float[] flash = new float[4];

    public int Stars
    {
        get
        {
            float max = notes.Count * 100f;
            float r = max > 0f ? score / max : 0f;
            if (skipped) return 0;
            return r >= 0.85f ? 3 : (r >= 0.55f ? 2 : 1);
        }
    }

    public string Summary
    {
        get
        {
            return "Идеально: " + perfect + "   Хорошо: " + good + "   Неплохо: " + okCount + "   Мимо: " + miss + "   Лучшая серия: " + maxCombo;
        }
    }

    void BuildChart()
    {
        notes.Clear();
        System.Random rnd = new System.Random(17);
        int[] pat = { 0, 1, 2, 3, 2, 1, 0, 3, 1, 2, 3, 0 };
        float beat = FirstBeat;
        int pi = 0, last = -1;
        for (int i = 0; i < 52; i++)
        {
            int lane = pat[pi % pat.Length];
            if (rnd.Next(5) == 0) lane = rnd.Next(4);
            if (lane == last) lane = (lane + 1 + rnd.Next(3)) % 4;
            pi++;
            last = lane;
            notes.Add(new Note { beat = beat, lane = lane });
            // ближе к концу танец ускоряется: появляются ноты на половинках
            float step = (i > 20 && i % 4 == 3) ? 0.5f : 1f;
            beat += step;
        }
    }

    // Сколько секунд прошло по мелодии (в долях секунды). Если мелодия ещё не играет, считаем по часам.
    float SongTime()
    {
        float bp = Music.BeatPos(TrackId);
        if (bp >= 0f) return bp * 60f / bpm - latency;
        return Time.time - t0 - latency;
    }

    public IEnumerator Play(Game g, string[] introHint)
    {
        G = g;
        bpm = Music.Bpm(TrackId);
        BuildChart();
        score = combo = maxCombo = perfect = good = miss = okCount = 0;
        finished = false;
        skipped = false;
        running = false;

        G.freeze++;
        Music.Play(TrackId);
        float wait = 0f;
        while (!Music.IsPlaying(TrackId) && wait < 3f) { wait += Time.deltaTime; yield return null; }
        t0 = Time.time;
        running = true;
        G.ui.ExtraGui = Draw;

        float endBeat = notes[notes.Count - 1].beat + 3f;
        while (!finished)
        {
            float st = SongTime();
            if (In.SkipDown()) { skipped = true; break; }

            // нажатия
            for (int lane = 0; lane < 4; lane++)
                if (In.LanePressed(lane)) { Press(lane, st); flash[lane] = 1f; }

            // пропущенные ноты
            for (int i = 0; i < notes.Count; i++)
            {
                Note n = notes[i];
                if (n.done) continue;
                if (st - n.beat * 60f / bpm > Ok) Mark(n, 3);
            }
            for (int i = 0; i < 4; i++) flash[i] = Mathf.MoveTowards(flash[i], 0f, 5f * Time.deltaTime);
            if (st > endBeat * 60f / bpm) finished = true;
            yield return null;
        }
        running = false;
        G.ui.ExtraGui = null;
        G.freeze--;
    }

    void Press(int lane, float st)
    {
        Note best = null;
        float bestD = float.MaxValue;
        for (int i = 0; i < notes.Count; i++)
        {
            Note n = notes[i];
            if (n.done || n.lane != lane) continue;
            float d = Mathf.Abs(st - n.beat * 60f / bpm);
            if (d < bestD) { bestD = d; best = n; }
        }
        if (best == null || bestD > Ok)
        {
            // лишнее нажатие: просто сбрасывает серию
            combo = 0;
            return;
        }
        int grade = bestD <= Perfect ? 0 : (bestD <= Good ? 1 : 2);
        Mark(best, grade);
    }

    void Mark(Note n, int grade)
    {
        n.done = true;
        n.grade = grade;
        lastTextT = Time.time;
        switch (grade)
        {
            case 0: perfect++; combo++; score += 100; lastText = "ИДЕАЛЬНО!"; lastCol = new Color(1f, 0.9f, 0.3f); Sfx.Hit(0); break;
            case 1: good++; combo++; score += 60; lastText = "Хорошо"; lastCol = new Color(0.5f, 1f, 0.6f); Sfx.Hit(1); break;
            case 2: okCount++; combo++; score += 25; lastText = "Неплохо"; lastCol = new Color(0.6f, 0.8f, 1f); Sfx.Hit(1); break;
            default: miss++; combo = 0; lastText = "Мимо"; lastCol = new Color(1f, 0.5f, 0.5f); break;
        }
        if (combo > maxCombo) maxCombo = combo;
    }

    // ---------- рисование ----------

    static readonly Color[] LaneCol =
    {
        new Color(1f, 0.45f, 0.6f), new Color(0.45f, 0.85f, 1f), new Color(0.6f, 1f, 0.5f), new Color(1f, 0.85f, 0.35f)
    };
    static readonly string[] Arrow = { "←", "↓", "↑", "→" };
    static readonly string[] KeyHint = { "A", "S", "W", "D" };

    void Draw(Ui ui)
    {
        if (!running) return;
        const float laneW = 92f, left = 640f - laneW * 2f, hitY = 598f, top = 120f;
        float st = SongTime();

        Rect panel = new Rect(left - 14f, top - 20f, laneW * 4f + 28f, hitY - top + 96f);
        Ui.Fill(panel, new Color(0.04f, 0.03f, 0.1f, 0.62f));
        Ui.Border(panel, 3f, new Color(1f, 0.85f, 0.45f, 0.8f));

        for (int l = 0; l < 4; l++)
        {
            float x = left + l * laneW;
            Ui.Fill(new Rect(x + 3f, top, laneW - 6f, hitY - top + 40f), new Color(1f, 1f, 1f, 0.05f));
            Color c = LaneCol[l];
            float f = flash[l];
            Rect target = new Rect(x + 10f, hitY - 36f, laneW - 20f, 72f);
            Ui.Fill(target, new Color(c.r, c.g, c.b, 0.28f + 0.55f * f));
            Ui.Border(target, 3f, c);
            ui.Txt(target, Arrow[l], 44, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, false, false);
            ui.Txt(new Rect(x, hitY + 40f, laneW, 24f), KeyHint[l], 18, new Color(1f, 1f, 1f, 0.55f), FontStyle.Normal, TextAnchor.MiddleCenter, false, false);
        }

        // ноты
        for (int i = 0; i < notes.Count; i++)
        {
            Note n = notes[i];
            float nt = n.beat * 60f / bpm;
            float dt = nt - st;
            if (dt > Lead || dt < -0.5f) continue;
            if (n.done && n.grade != 3) continue;      // сыгранные пропадают
            float y = Mathf.Lerp(hitY, top, Mathf.Clamp01(dt / Lead));
            Color c = LaneCol[n.lane];
            float a = n.done ? Mathf.Clamp01(1f + dt * 2f) * 0.5f : 1f;
            Rect r = new Rect(left + n.lane * laneW + 12f, y - 26f, laneW - 24f, 52f);
            Ui.Fill(r, new Color(c.r, c.g, c.b, a));
            Ui.Border(r, 3f, new Color(1f, 1f, 1f, 0.9f * a));
            ui.Txt(r, Arrow[n.lane], 34, new Color(0.1f, 0.05f, 0.15f, a), FontStyle.Bold, TextAnchor.MiddleCenter, false, false);
        }

        // счёт, серия, оценка последней ноты
        ui.Txt(new Rect(left - 330f, 150f, 300f, 40f), "Очки: " + score, 34, Color.white, FontStyle.Bold, TextAnchor.UpperRight);
        if (combo >= 3)
            ui.Txt(new Rect(left - 330f, 200f, 300f, 40f), "Серия x" + combo, 30, new Color(1f, 0.9f, 0.4f), FontStyle.Bold, TextAnchor.UpperRight);
        if (Time.time - lastTextT < 0.7f && lastText.Length > 0)
        {
            float a = 1f - (Time.time - lastTextT) / 0.7f;
            ui.Txt(new Rect(left + laneW * 4f + 30f, 330f, 320f, 50f), lastText, 36, new Color(lastCol.r, lastCol.g, lastCol.b, a), FontStyle.Bold, TextAnchor.UpperLeft);
        }
        ui.Txt(new Rect(left - 14f, hitY + 66f, laneW * 4f + 28f, 26f), "Стрелки или A S W D: бей в такт.   F10: пропустить", 18, new Color(1f, 1f, 1f, 0.6f), FontStyle.Normal, TextAnchor.MiddleCenter, false, false);
    }
}
