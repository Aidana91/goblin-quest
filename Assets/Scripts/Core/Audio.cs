using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Все звуки и музыка генерируются кодом: никаких аудиофайлов подключать не нужно.
public static class Sfx
{
    const int SR = 44100;
    static AudioSource src;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    public static void Init(AudioSource s) { src = s; cache.Clear(); }

    static AudioClip Gen(string key, float len, System.Func<float, float> f)
    {
        AudioClip c;
        if (cache.TryGetValue(key, out c) && c != null) return c;
        int n = (int)(len * SR);
        float[] d = new float[n];
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)SR), -1f, 1f);
        c = AudioClip.Create(key, n, 1, SR, false);
        c.SetData(d, 0);
        cache[key] = c;
        return c;
    }

    static void Play(AudioClip c, float vol) { if (src != null && c != null) src.PlayOneShot(c, vol); }
    static float Sin(float f, float t) { return Mathf.Sin(2f * Mathf.PI * f * t); }

    public static void Pickup()
    {
        Play(Gen("pickup", 0.22f, t => Sin(t < 0.09f ? 660f : 990f, t) * Mathf.Exp(-9f * (t % 0.09f)) * 0.6f), 0.8f);
    }

    // idx: 0 малый (высокий), 1 средний, 2 большой (низкий)
    public static void Bell(int idx)
    {
        float f = idx == 0 ? 784f : (idx == 1 ? 587f : 392f);
        Play(Gen("bell" + idx, 1.6f, t => (Sin(f, t) + 0.5f * Sin(f * 2.76f, t) + 0.25f * Sin(f * 5.4f, t)) * Mathf.Exp(-3.2f * t) * 0.5f), 0.9f);
    }

    public static void Wrong()
    {
        Play(Gen("wrong", 0.35f, t => Sin(180f - 60f * t, t) * Mathf.Exp(-6f * t) * 0.7f + Sin(95f, t) * Mathf.Exp(-6f * t) * 0.4f), 0.8f);
    }

    public static void Success()
    {
        float[] notes = { 523f, 659f, 784f, 1047f };
        Play(Gen("success", 0.7f, t =>
        {
            int i = Mathf.Min(3, (int)(t / 0.12f));
            float lt = t - i * 0.12f;
            return Sin(notes[i], lt) * Mathf.Exp(-4f * lt) * 0.6f;
        }), 0.9f);
    }

    public static void Fail()
    {
        Play(Gen("fail", 0.5f, t => Sin(330f - 200f * t, t) * Mathf.Exp(-4f * t) * 0.6f), 0.8f);
    }

    public static void Door()
    {
        System.Random rng = new System.Random(7);
        float lp = 0f;
        Play(Gen("door", 0.9f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.04f;
            return lp * 3f * Mathf.Exp(-2.2f * t) * (0.6f + 0.4f * Sin(7f, t));
        }), 0.9f);
    }

    public static void Thump()
    {
        Play(Gen("thump", 0.4f, t => Sin(110f - 70f * t, t) * Mathf.Exp(-9f * t)), 1f);
    }

    public static void Spawn()
    {
        Play(Gen("spawn", 0.5f, t => Sin(200f + 900f * t, t) * Mathf.Exp(-3f * t) * 0.5f), 0.7f);
    }

    // Писк крысы; v - вариант высоты (0..3)
    public static void Squeak(int v = 0)
    {
        float b = 1250f + v * 260f;
        Play(Gen("squeak" + v, 0.22f, t => Sin(b + 700f * t + 120f * Mathf.Sin(t * 60f), t) * Mathf.Exp(-10f * t) * 0.5f), 0.5f);
    }

    // Свист верёвки и падающей сети
    public static void Whoosh()
    {
        System.Random rng = new System.Random(3);
        float lp = 0f;
        Play(Gen("whoosh", 0.6f, t =>
        {
            float n = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (n - lp) * (0.05f + 0.35f * t);
            return lp * 2.4f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t / 0.6f));
        }), 0.8f);
    }

    // Щёлк мышеловки
    public static void Snap()
    {
        System.Random rng = new System.Random(5);
        Play(Gen("snap", 0.25f, t => ((float)(rng.NextDouble() * 2.0 - 1.0)) * Mathf.Exp(-60f * t) * 0.9f + Sin(140f, t) * Mathf.Exp(-14f * t) * 0.7f), 1f);
    }

    // Волшебный звон (прощение, праздник)
    public static void Chime()
    {
        float[] n = { 784f, 988f, 1175f, 1568f };
        Play(Gen("chime", 1.1f, t =>
        {
            int i = Mathf.Min(3, (int)(t / 0.1f));
            float lt = t - i * 0.1f;
            return (Sin(n[i], t) + 0.3f * Sin(n[i] * 2f, t)) * Mathf.Exp(-3.5f * lt) * 0.4f;
        }), 0.8f);
    }

    // Танец: точное попадание / обычное / промах
    public static void Hit(int grade)
    {
        if (grade == 0) Play(Gen("hit0", 0.25f, t => (Sin(1318f, t) + 0.4f * Sin(2637f, t)) * Mathf.Exp(-12f * t) * 0.5f), 0.7f);
        else if (grade == 1) Play(Gen("hit1", 0.2f, t => Sin(988f, t) * Mathf.Exp(-14f * t) * 0.5f), 0.6f);
        else Play(Gen("hit2", 0.2f, t => Sin(150f - 60f * t, t) * Mathf.Exp(-14f * t) * 0.5f), 0.5f);
    }

    // Короткий «писк» при печати реплики; pitch зависит от говорящего
    public static void Blip(float pitch)
    {
        int key = Mathf.RoundToInt(pitch * 10f);
        float f = 200f + 240f * pitch;
        Play(Gen("blip" + key, 0.05f, t => (Sin(f, t) > 0f ? 0.35f : -0.35f) * Mathf.Exp(-40f * t)), 0.35f);
    }
}

// Музыка: пишется нотами прямо в коде и «играется» синтезатором в фоновом потоке,
// поэтому ноутбук не подвисает при смене глав. Файлов с музыкой нет.
public static class Music
{
    class NoteEv { public float beat, len, midi, vol, decay; public int wave; }
    class PercEv { public float beat, vol; public int kind; }
    class Track
    {
        public float bpm, beats;
        public readonly List<NoteEv> notes = new List<NoteEv>();
        public readonly List<PercEv> perc = new List<PercEv>();
    }

    const int SR = 22050;
    const float Vol = 0.32f;

    static AudioSource src;
    static string current = "";     // что должно играть
    static string playing = "";     // что играет сейчас
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static readonly Dictionary<string, float[]> done = new Dictionary<string, float[]>();
    static readonly HashSet<string> busy = new HashSet<string>();
    static readonly object lk = new object();

    public static void Init(AudioSource s)
    {
        src = s;
        current = "";
        playing = "";
        clips.Clear();
        lock (lk) { done.Clear(); busy.Clear(); }
    }

    // Заранее «сыграть» мелодию в фоне, чтобы следующая глава началась сразу с музыкой
    public static void Prewarm(string id) { Queue(id); }

    static void Queue(string id)
    {
        if (string.IsNullOrEmpty(id) || clips.ContainsKey(id)) return;
        lock (lk)
        {
            if (done.ContainsKey(id) || busy.Contains(id)) return;
            busy.Add(id);
        }
        string key = id;
        System.Threading.ThreadPool.QueueUserWorkItem(delegate(object o)
        {
            float[] buf = null;
            try { buf = RenderTrack(key); }
            catch (System.Exception) { buf = null; }
            lock (lk)
            {
                busy.Remove(key);
                if (buf != null) done[key] = buf;
            }
        });
    }

    public static void Play(string id)
    {
        if (src == null || id == current) return;
        current = id;
        if (playing != id)
        {
            src.Stop();
            playing = "";
        }
        Queue(id);
        Tick();
    }

    public static void Stop()
    {
        current = "";
        playing = "";
        if (src != null) src.Stop();
    }

    // Вызывается каждый кадр: забирает готовую музыку из фона и запускает её плавно
    public static void Tick()
    {
        if (src == null) return;

        lock (lk)
        {
            if (done.Count > 0)
            {
                string first = null;
                foreach (KeyValuePair<string, float[]> kv in done) { first = kv.Key; break; }
                float[] buf = done[first];
                done.Remove(first);
                AudioClip c = AudioClip.Create("mus_" + first, buf.Length, 1, SR, false);
                c.SetData(buf, 0);
                clips[first] = c;
            }
        }

        if (current.Length > 0 && playing != current)
        {
            AudioClip c;
            if (clips.TryGetValue(current, out c) && c != null)
            {
                src.clip = c;
                src.loop = true;
                src.volume = 0f;
                src.Play();
                playing = current;
            }
        }
        if (playing.Length > 0 && src.volume < Vol)
            src.volume = Mathf.MoveTowards(src.volume, Vol, Time.unscaledDeltaTime * 0.4f);
    }

    public static float Bpm(string id)
    {
        switch (id)
        {
            case "meadow": return 104f;
            case "cave": return 72f;
            case "escape": return 164f;
            case "rats": return 112f;
            case "tender": return 66f;
            case "ball": return 168f;
            default: return 120f;   // dance
        }
    }

    public static bool IsPlaying(string id) { return src != null && playing == id && src.isPlaying; }

    // Где сейчас мелодия, в долях такта (для танцевальной игры). -1: мелодия ещё не играет.
    public static float BeatPos(string id)
    {
        if (!IsPlaying(id)) return -1f;
        return src.timeSamples / (float)SR * (Bpm(id) / 60f);
    }

    // ---------- мини-секвенсор ----------

    static int NoteSemi(char ch)
    {
        switch (ch)
        {
            case 'C': return 0;
            case 'D': return 2;
            case 'E': return 4;
            case 'F': return 5;
            case 'G': return 7;
            case 'A': return 9;
            default: return 11;
        }
    }

    static float Midi(string name)
    {
        int semi = NoteSemi(name[0]);
        int i = 1;
        if (i < name.Length && name[i] == '#') { semi++; i++; }
        else if (i < name.Length && name[i] == 'b') { semi--; i++; }
        int oct = int.Parse(name.Substring(i), CultureInfo.InvariantCulture);
        return 12 * (oct + 1) + semi;
    }

    // Аккорд по названию: «C», «Am», «Bb», «F#m», «B7» (в третьем элементе всегда квинта)
    static int[] Chord(string name, int oct)
    {
        int semi = NoteSemi(name[0]);
        int i = 1;
        if (i < name.Length && name[i] == '#') { semi++; i++; }
        else if (i < name.Length && name[i] == 'b') { semi--; i++; }
        string q = name.Substring(i);
        int root = 12 * (oct + 1) + semi;
        return new[] { root, root + (q.StartsWith("m") ? 3 : 4), root + 7 };
    }

    static void Add(Track t, float beat, float len, float midi, float vol, int wave, float decay)
    {
        t.notes.Add(new NoteEv { beat = beat, len = len, midi = midi, vol = vol, wave = wave, decay = decay });
    }

    static void P(Track t, float beat, int kind, float vol)
    {
        t.perc.Add(new PercEv { beat = beat, kind = kind, vol = vol });
    }

    // «E5:1 G5:0.5 R:1»: нота:длина в долях, R - пауза. Возвращает конец в долях.
    static float Seq(Track t, float start, string pattern, int wave, float vol, float decay)
    {
        float b = start;
        string[] toks = pattern.Split(new[] { ' ', '\n', '\t', '|' }, System.StringSplitOptions.RemoveEmptyEntries);
        foreach (string tok in toks)
        {
            int colon = tok.IndexOf(':');
            string name = tok.Substring(0, colon);
            float len = float.Parse(tok.Substring(colon + 1), CultureInfo.InvariantCulture);
            if (name != "R") Add(t, b, len, Midi(name), vol, wave, decay);
            b += len;
        }
        return b;
    }

    // Протяжные аккорды (по одному на такт)
    static void Pad(Track t, float start, string[] prog, int bars, float bpb, int oct, int wave, float vol)
    {
        for (int b = 0; b < bars; b++)
        {
            int[] c = Chord(prog[b % prog.Length], oct);
            for (int k = 0; k < 3; k++) Add(t, start + b * bpb, bpb, c[k], vol, wave, 0f);
        }
    }

    // Арпеджио: pat - номера нот аккорда (0,1,2), числа 3 и больше - те же ноты октавой выше
    static void Arp(Track t, float start, string[] prog, int bars, float bpb, int oct, int wave, float vol, float decay, float step, int[] pat)
    {
        int perBar = Mathf.RoundToInt(bpb / step);
        for (int b = 0; b < bars; b++)
        {
            int[] c = Chord(prog[b % prog.Length], oct);
            for (int s = 0; s < perBar; s++)
            {
                int v = pat[s % pat.Length];
                int midi = v < 3 ? c[v] : c[v - 3] + 12;
                Add(t, start + b * bpb + s * step, step, midi, vol, wave, decay);
            }
        }
    }

    // Бас: 0 - корень и квинта, 1 - качающие восьмые, 2 - вальс, 3 - полька, остальное - длинная нота
    static void Bass(Track t, float start, string[] prog, int bars, float bpb, int oct, int wave, float vol, int style)
    {
        for (int b = 0; b < bars; b++)
        {
            int[] c = Chord(prog[b % prog.Length], oct);
            float r = c[0], f = c[2];
            float s0 = start + b * bpb;
            switch (style)
            {
                case 0:
                    Add(t, s0, 1.8f, r, vol, wave, 0f);
                    Add(t, s0 + 2f, 1.8f, f, vol, wave, 0f);
                    break;
                case 1:
                    for (int k = 0; k < 8; k++) Add(t, s0 + k * 0.5f, 0.45f, (k == 2 || k == 6) ? r + 12f : r, vol, wave, 6f);
                    break;
                case 2:
                    Add(t, s0, 0.9f, r, vol, wave, 0f);
                    break;
                case 3:
                    Add(t, s0, 0.9f, r, vol, wave, 0f);
                    Add(t, s0 + 1f, 0.9f, f, vol, wave, 0f);
                    Add(t, s0 + 2f, 0.9f, r, vol, wave, 0f);
                    Add(t, s0 + 3f, 0.9f, f, vol, wave, 0f);
                    break;
                default:
                    Add(t, s0, bpb, r, vol, wave, 0f);
                    break;
            }
        }
    }

    // «Па-па» на слабые доли (аккордеон)
    static void Offbeat(Track t, float start, string[] prog, int bars, float bpb, int oct, int wave, float vol)
    {
        for (int b = 0; b < bars; b++)
        {
            int[] c = Chord(prog[b % prog.Length], oct);
            for (int k = 0; k < (int)bpb; k++)
            {
                Add(t, start + b * bpb + k + 0.5f, 0.4f, c[1], vol, wave, 0f);
                Add(t, start + b * bpb + k + 0.5f, 0.4f, c[2], vol, wave, 0f);
            }
        }
    }

    // Вальс: аккорд на второй и третий доли
    static void Waltz(Track t, float start, string[] prog, int bars, int oct, int wave, float vol, float decay)
    {
        for (int b = 0; b < bars; b++)
        {
            int[] c = Chord(prog[b % prog.Length], oct);
            for (int beat = 1; beat <= 2; beat++)
                for (int k = 1; k <= 2; k++) Add(t, start + b * 3f + beat, 0.9f, c[k], vol, wave, decay);
        }
    }

    // Ударные: 0 - мягкий фолк, 1 - погоня, 2 - вальс, 3 - джига, 4 - тихий «тик» (крысы)
    static void Drums(Track t, float start, int bars, float bpb, int style)
    {
        for (int b = 0; b < bars; b++)
        {
            float s0 = start + b * bpb;
            switch (style)
            {
                case 0:
                    P(t, s0, 0, 0.45f);
                    for (int k = 0; k < 8; k++) P(t, s0 + k * 0.5f, 3, 0.10f);
                    break;
                case 1:
                    for (int k = 0; k < 4; k++) P(t, s0 + k, 0, 0.85f);
                    P(t, s0 + 1f, 1, 0.55f);
                    P(t, s0 + 3f, 1, 0.55f);
                    for (int k = 0; k < 8; k++) P(t, s0 + k * 0.5f, 2, 0.14f);
                    break;
                case 2:
                    P(t, s0, 0, 0.30f);
                    P(t, s0 + 1f, 3, 0.10f);
                    P(t, s0 + 2f, 3, 0.10f);
                    break;
                case 3:
                    P(t, s0, 0, 0.70f);
                    P(t, s0 + 2f, 0, 0.70f);
                    P(t, s0 + 1f, 1, 0.40f);
                    P(t, s0 + 3f, 1, 0.40f);
                    for (int k = 0; k < 4; k++) P(t, s0 + k + 0.5f, 2, 0.15f);
                    break;
                default:
                    for (int k = 0; k < 4; k++) P(t, s0 + k + 0.5f, 4, 0.16f);
                    break;
            }
        }
    }

    // ---------- сами мелодии ----------

    static Track Compose(string id)
    {
        Track t = new Track();
        t.bpm = Bpm(id);
        switch (id)
        {
            case "meadow":
            {
                // Меню и луг: тёплая сказочная песенка
                t.beats = 64;
                string[] prog = { "C", "G", "Am", "F", "C", "G", "F", "G", "Am", "F", "C", "G", "Am", "F", "G", "C" };
                Seq(t, 0,
                    "E5:1 G5:1 E5:0.5 D5:0.5 C5:1 | D5:1 G5:1 B4:1 D5:1 | E5:1 A5:1 G5:0.5 E5:0.5 C5:1 | F5:1.5 E5:0.5 D5:1 C5:1 | " +
                    "E5:1 G5:1 C6:1 B5:0.5 A5:0.5 | G5:1.5 F5:0.5 D5:1 B4:1 | A5:1 G5:1 F5:1 E5:1 | D5:2 B4:1 D5:1 | " +
                    "C6:1.5 B5:0.5 A5:1 E5:1 | A5:1 C6:1 A5:1 F5:1 | G5:1 E5:1 G5:1 C6:1 | B5:1.5 A5:0.5 G5:1 D5:1 | " +
                    "C6:1 E6:1 D6:0.5 C6:0.5 A5:1 | C6:1 A5:1 F5:1 A5:1 | B5:1 D6:1 G5:1 B5:1 | C6:3 R:1", 6, 0.40f, 0f);
                Arp(t, 0, prog, 16, 4f, 3, 4, 0.22f, 2.6f, 0.5f, new[] { 0, 1, 2, 4, 2, 1, 2, 1 });
                Bass(t, 0, prog, 16, 4f, 2, 1, 0.38f, 0);
                Drums(t, 0, 16, 4f, 0);
                break;
            }
            case "cave":
            {
                // Пещера: таинственная музыкальная шкатулка
                t.beats = 64;
                string[] prog = { "Am", "F", "C", "G", "Am", "F", "Dm", "E", "Am", "F", "C", "G", "Am", "F", "Dm", "E" };
                Pad(t, 0, prog, 16, 4f, 3, 5, 0.20f);
                Arp(t, 0, prog, 16, 4f, 4, 7, 0.20f, 2.2f, 1f, new[] { 0, 1, 2, 4 });
                Bass(t, 0, prog, 16, 4f, 2, 0, 0.36f, 4);
                Seq(t, 0,
                    "R:1 E5:1 A5:2 | R:1 C6:1 A5:2 | G5:1 E5:1 C5:2 | D5:1 G5:1 B5:2 | A5:1 C6:1 E6:2 | C6:1 A5:1 F5:2 | D5:1 F5:1 A5:2 | G#5:1 B5:1 E6:2 | " +
                    "E5:2 A5:1 C6:1 | C6:2 A5:1 F5:1 | G5:2 E5:1 C5:1 | B5:2 D6:1 G5:1 | C6:1 E6:1 A5:2 | A5:1 C6:1 F6:2 | F6:1 D6:1 A5:2 | E6:3 R:1", 7, 0.28f, 1.6f);
                break;
            }
            case "escape":
            {
                // Погоня: быстро, с барабанами
                t.beats = 64;
                string[] prog = { "Em", "C", "G", "D", "Em", "C", "D", "B7", "Em", "C", "G", "D", "Em", "C", "D", "B7" };
                Drums(t, 0, 16, 4f, 1);
                Bass(t, 0, prog, 16, 4f, 2, 2, 0.20f, 1);
                Pad(t, 0, prog, 16, 4f, 3, 5, 0.10f);
                Seq(t, 0,
                    "E5:0.5 E5:0.5 G5:0.5 B5:0.5 A5:1 G5:1 | G5:0.5 G5:0.5 E5:0.5 C5:0.5 D5:1 E5:1 | B4:0.5 D5:0.5 G5:0.5 D5:0.5 B5:1 A5:1 | F#5:0.5 A5:0.5 D6:0.5 A5:0.5 F#5:1 E5:1 | " +
                    "B5:0.5 B5:0.5 E6:0.5 B5:0.5 G5:1 E5:1 | C6:0.5 C6:0.5 G5:0.5 E5:0.5 G5:1 C6:1 | A5:0.5 A5:0.5 D6:0.5 A5:0.5 F#5:1 A5:1 | B5:0.5 A5:0.5 G5:0.5 F#5:0.5 D#5:1 B4:1 | " +
                    "E5:0.5 G5:0.5 B5:0.5 E6:0.5 B5:0.5 G5:0.5 E5:0.5 G5:0.5 | C5:0.5 E5:0.5 G5:0.5 C6:0.5 G5:0.5 E5:0.5 C5:0.5 E5:0.5 | " +
                    "G4:0.5 B4:0.5 D5:0.5 G5:0.5 D5:0.5 B4:0.5 D5:0.5 G5:0.5 | D5:0.5 F#5:0.5 A5:0.5 D6:0.5 A5:0.5 F#5:0.5 A5:0.5 D6:0.5 | " +
                    "E6:1 D6:0.5 B5:0.5 G5:1 B5:1 | C6:1 B5:0.5 G5:0.5 E5:1 G5:1 | D6:1 C6:0.5 A5:0.5 F#5:1 A5:1 | B5:1 D#6:1 F#6:1 B6:1", 8, 0.28f, 0f);
                break;
            }
            case "rats":
            {
                // Логово крыс: крадущиеся шаги и игривая мелодия
                t.beats = 64;
                string bassBars = "A2:1 R:0.5 A2:0.5 C3:1 R:0.5 C3:0.5 | D3:1 R:0.5 D3:0.5 E3:1 R:0.5 G#2:0.5 | ";
                string bassAll = "";
                for (int i = 0; i < 8; i++) bassAll += bassBars;
                Seq(t, 0, bassAll, 4, 0.42f, 7f);
                string m1 = "R:1 A4:0.5 C5:0.5 E5:1 R:1 | R:1 D5:0.5 F5:0.5 A5:1 R:1 | R:1 E5:0.5 G#5:0.5 B5:1 R:1 | A5:0.5 G#5:0.5 A5:0.5 G#5:0.5 A5:1 R:1 | ";
                string m2 = "R:1 C5:0.5 E5:0.5 A5:1 R:1 | R:1 F5:0.5 A5:0.5 D6:1 R:1 | R:1 G#5:0.5 B5:0.5 E6:1 R:1 | E6:0.5 D6:0.5 C6:0.5 B5:0.5 A5:2 | ";
                Seq(t, 0, m1 + m2 + m1 + m2, 7, 0.26f, 3.5f);
                Pad(t, 0, new[] { "Am", "Dm", "E", "Am" }, 16, 4f, 3, 5, 0.09f);
                Drums(t, 0, 16, 4f, 4);
                break;
            }
            case "tender":
            {
                // Прощение: нежное пианино и флейта
                t.beats = 64;
                string[] prog = { "F", "C", "Dm", "Bb", "F", "C", "Bb", "C", "F", "C", "Dm", "Bb", "F", "C", "Bb", "F" };
                Arp(t, 0, prog, 16, 4f, 3, 4, 0.30f, 1.6f, 0.5f, new[] { 0, 1, 2, 4, 2, 1, 2, 1 });
                Pad(t, 0, prog, 16, 4f, 3, 5, 0.16f);
                Bass(t, 0, prog, 16, 4f, 2, 1, 0.30f, 4);
                Seq(t, 0,
                    "C5:1 F5:1.5 A5:0.5 C6:1 | C6:1 B5:0.5 G5:0.5 E5:2 | D5:1 F5:1 A5:1.5 G5:0.5 | F5:1 D5:1 Bb4:2 | " +
                    "A5:1 C6:1.5 A5:0.5 F5:1 | G5:1 E5:1 C5:1 E5:1 | D6:1 C6:1 Bb5:1 F5:1 | G5:2 E5:1 G5:1 | " +
                    "A5:1.5 C6:0.5 F6:2 | E6:1 D6:0.5 C6:0.5 G5:2 | F6:1 A5:1 D6:2 | D6:1 F6:1 Bb5:2 | " +
                    "C6:1 A5:1 C6:1 F6:1 | E6:1 G6:1 E6:1 C6:1 | D6:1 C6:1 Bb5:1 A5:1 | F5:4", 6, 0.40f, 0f);
                break;
            }
            case "ball":
            {
                // Бал: вальс в соль мажоре
                t.beats = 72;
                string[] prog = { "G", "D", "Em", "C", "G", "D", "C", "D", "Em", "Bm", "C", "G", "Am", "D", "G", "D", "G", "D", "Em", "C", "G", "D", "C", "G" };
                Bass(t, 0, prog, 24, 3f, 2, 1, 0.46f, 2);
                Waltz(t, 0, prog, 24, 4, 4, 0.20f, 5f);
                Drums(t, 0, 24, 3f, 2);
                string a = "B5:1.5 D6:0.5 G6:1 | F#6:1 E6:0.5 D6:0.5 A5:1 | G5:1 B5:1 E6:1 | E6:1.5 D6:0.5 C6:1 | B5:1 D6:1 G6:1 | F#6:1.5 A6:0.5 D6:1 | C6:1 E6:1 G6:1 | ";
                string b = "D6:2 R:1 | B5:1 E6:1 G6:1 | D6:1.5 F#6:0.5 B6:1 | G6:1 E6:1 C6:1 | D6:1.5 B5:0.5 G5:1 | C6:1 E6:1 A6:1 | A6:1.5 F#6:0.5 D6:1 | B5:1 D6:1 G6:1 | A5:2 C#6:1 | ";
                Seq(t, 0, a + b + a + "G6:3", 6, 0.40f, 0f);
                break;
            }
            default:
            {
                // Танец на балу (ритм-игра): весёлая джига, 20 тактов, мелодия идёт с 3-го такта
                t.beats = 80;
                string[] cyc = { "D", "G", "A", "D" };
                Drums(t, 0, 20, 4f, 3);
                Bass(t, 0, new[] { "A", "D" }, 2, 4f, 2, 1, 0.42f, 3);
                Bass(t, 8, cyc, 16, 4f, 2, 1, 0.42f, 3);
                Bass(t, 72, new[] { "D" }, 2, 4f, 2, 1, 0.42f, 4);
                Offbeat(t, 8, cyc, 16, 4f, 4, 3, 0.16f);
                string m1 = "F#5:0.5 A5:0.5 D6:1 A5:0.5 F#5:0.5 D5:1 | G5:0.5 B5:0.5 D6:1 B5:0.5 G5:0.5 B5:1 | A5:0.5 C#6:0.5 E6:1 C#6:0.5 A5:0.5 E5:1 | D6:1 A5:0.5 F#5:0.5 D5:2 | ";
                string m2 = "D6:0.5 E6:0.5 F#6:1 E6:0.5 D6:0.5 A5:1 | B5:0.5 D6:0.5 G6:1 F#6:0.5 E6:0.5 D6:1 | E6:0.5 F#6:0.5 A6:1 G6:0.5 F#6:0.5 E6:1 | F#6:1 D6:1 A5:1 D5:1 | ";
                Seq(t, 8, m1 + m2 + m1 + m2, 6, 0.36f, 0f);
                Pad(t, 72, new[] { "D" }, 2, 4f, 3, 5, 0.2f);
                Seq(t, 72, "D6:4 D5:4", 6, 0.3f, 0f);
                break;
            }
        }
        return t;
    }

    // ---------- синтезатор (работает в фоновом потоке, поэтому только System.Math) ----------

    static float Attack(int wave)
    {
        switch (wave)
        {
            case 5: return 0.22f;
            case 6: return 0.05f;
            case 8: return 0.02f;
            default: return 0.008f;
        }
    }

    static float Release(int wave) { return wave == 5 ? 0.5f : 0.3f; }

    static double Osc(int wave, double freq, double t)
    {
        const double TwoPi = 6.283185307179586;
        double ph = freq * t;
        double p = ph - System.Math.Floor(ph);
        double a = TwoPi * p;
        switch (wave)
        {
            case 0: return System.Math.Sin(a);
            case 1: return 4.0 * System.Math.Abs(p - 0.5) - 1.0;
            case 2: return p < 0.5 ? 0.5 : -0.5;
            case 3: return 0.6 * (System.Math.Sin(a) + 0.4 * System.Math.Sin(2 * a) + 0.2 * System.Math.Sin(3 * a));
            case 4:
                return 0.7 * (System.Math.Sin(a) + 0.5 * System.Math.Sin(2 * a) * System.Math.Exp(-6 * t) + 0.3 * System.Math.Sin(3 * a) * System.Math.Exp(-10 * t));
            case 5:
            {
                double p2 = freq * 1.006 * t;
                p2 -= System.Math.Floor(p2);
                return 0.5 * ((4.0 * System.Math.Abs(p - 0.5) - 1.0) + (4.0 * System.Math.Abs(p2 - 0.5) - 1.0));
            }
            case 6:
            {
                double v = freq * t + freq * 0.0011 * System.Math.Sin(TwoPi * 5.5 * t) * System.Math.Min(1.0, t * 3.0);
                double aa = TwoPi * (v - System.Math.Floor(v));
                return 0.8 * (System.Math.Sin(aa) + 0.22 * System.Math.Sin(2 * aa) + 0.06 * System.Math.Sin(3 * aa));
            }
            case 7:
                return 0.7 * (System.Math.Sin(a) + 0.45 * System.Math.Sin(TwoPi * freq * 2.76 * t) * System.Math.Exp(-2 * t) + 0.25 * System.Math.Sin(TwoPi * freq * 5.4 * t) * System.Math.Exp(-4 * t));
            default:
                return 0.6 * (System.Math.Sin(a) + System.Math.Sin(2 * a) / 2 + System.Math.Sin(3 * a) / 3 + System.Math.Sin(4 * a) / 4);
        }
    }

    static void RenderNote(float[] buf, NoteEv e, float spb)
    {
        double freq = 440.0 * System.Math.Pow(2.0, (e.midi - 69.0) / 12.0);
        float hold = e.len * spb;
        float atkT = Attack(e.wave);
        float rel = Release(e.wave);
        float total = e.decay > 0f ? System.Math.Min(3f, 5f / e.decay) : hold + rel;
        int start = (int)(e.beat * spb * SR);
        int count = (int)(total * SR);
        int n = buf.Length;
        for (int i = 0; i < count; i++)
        {
            double t = i / (double)SR;
            double atk = t < atkT ? t / atkT : 1.0;
            double env = e.decay > 0f
                ? atk * System.Math.Exp(-e.decay * t)
                : atk * (t < hold ? 1.0 : System.Math.Max(0.0, 1.0 - (t - hold) / rel));
            buf[(start + i) % n] += (float)(Osc(e.wave, freq, t) * env * e.vol);
        }
    }

    static void RenderPerc(float[] buf, PercEv p, float spb, System.Random rng)
    {
        const double TwoPi = 6.283185307179586;
        float len = p.kind == 0 ? 0.26f : (p.kind == 1 ? 0.2f : (p.kind == 4 ? 0.04f : 0.09f));
        int start = (int)(p.beat * spb * SR);
        int count = (int)(len * SR);
        int n = buf.Length;
        double ph = 0.0, last = 0.0;
        for (int i = 0; i < count; i++)
        {
            double t = i / (double)SR;
            double noise = rng.NextDouble() * 2.0 - 1.0;
            double v;
            switch (p.kind)
            {
                case 0:
                    ph += (52.0 + 100.0 * System.Math.Exp(-t * 30.0)) / SR;
                    v = System.Math.Sin(TwoPi * ph) * System.Math.Exp(-t * 10.0);
                    break;
                case 1:
                    v = noise * System.Math.Exp(-t * 20.0) * 0.6 + System.Math.Sin(TwoPi * 190.0 * t) * System.Math.Exp(-t * 24.0) * 0.5;
                    break;
                case 2:
                    v = (noise - last) * System.Math.Exp(-t * 75.0) * 0.5;
                    last = noise;
                    break;
                case 3:
                    v = (noise - last) * System.Math.Exp(-t * 28.0) * 0.5;
                    last = noise;
                    break;
                default:
                    v = System.Math.Sin(TwoPi * 1900.0 * t) * System.Math.Exp(-t * 110.0);
                    break;
            }
            buf[(start + i) % n] += (float)(v * p.vol);
        }
    }

    static float[] RenderTrack(string id)
    {
        Track t = Compose(id);
        float spb = 60f / t.bpm;
        int n = (int)(t.beats * spb * SR);
        float[] buf = new float[n];
        foreach (NoteEv e in t.notes) RenderNote(buf, e, spb);
        System.Random rng = new System.Random(id.Length * 31 + 7);
        foreach (PercEv p in t.perc) RenderPerc(buf, p, spb, rng);

        // одинаковая громкость у всех мелодий, пики мягко срезаются
        double sum = 0.0;
        for (int i = 0; i < n; i++) sum += buf[i] * buf[i];
        double rms = System.Math.Sqrt(sum / n) + 1e-6;
        double g = 0.17 / rms;
        for (int i = 0; i < n; i++) buf[i] = (float)System.Math.Tanh(buf[i] * g);
        return buf;
    }
}
