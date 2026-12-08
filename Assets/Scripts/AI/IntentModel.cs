using System;
using System.Collections.Generic;
using System.Globalization;

// Маленькая «своя» модель понимания фраз. Обучена скриптом Tools/IntentTraining/train.py,
// веса лежат в IntentWeights.cs. Никакого интернета, внешних библиотек и заметной нагрузки:
// один ответ считается за доли миллисекунды.
//
// Как это работает: сообщение режется на слова, у каждого слова берутся символьные кусочки по 2-4 буквы
// (поэтому «сыыр», «пармезана», «солнышка» тоже узнаются), считаются веса TF-IDF, и по каждому намерению
// логистическая регрессия выдаёт вероятность от 0 до 1.
// Предобработка (norm и сбор признаков) должна ТОЧНО совпадать с train.py.
public static class IntentModel
{
    public const int MaxChars = 300;
    public const int MaxWord = 24;

    static string[] labels;
    static Dictionary<string, int> index;
    static float[] idf;
    static float[] bias;
    static int[][] wIdx;
    static float[][] wVal;
    static bool ready;

    public static string[] Labels { get { Init(); return labels; } }

    public static int LabelIndex(string label)
    {
        Init();
        for (int i = 0; i < labels.Length; i++) if (labels[i] == label) return i;
        return -1;
    }

    static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

    static void Init()
    {
        if (ready) return;
        labels = IntentWeights.Labels.Split(' ');
        string[] grams = IntentWeights.Grams.Split('|');
        index = new Dictionary<string, int>(grams.Length * 2);
        for (int i = 0; i < grams.Length; i++) index[grams[i]] = i;

        string[] idfS = IntentWeights.Idf.Split(' ');
        idf = new float[idfS.Length];
        for (int i = 0; i < idfS.Length; i++) idf[i] = F(idfS[i]);

        string[] bS = IntentWeights.Bias.Split(' ');
        bias = new float[bS.Length];
        for (int i = 0; i < bS.Length; i++) bias[i] = F(bS[i]);

        wIdx = new int[labels.Length][];
        wVal = new float[labels.Length][];
        for (int k = 0; k < labels.Length; k++)
        {
            string[] pairs = IntentWeights.Weights[k].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            wIdx[k] = new int[pairs.Length];
            wVal[k] = new float[pairs.Length];
            for (int i = 0; i < pairs.Length; i++)
            {
                int c = pairs[i].IndexOf(':');
                wIdx[k][i] = int.Parse(pairs[i].Substring(0, c), CultureInfo.InvariantCulture);
                wVal[k][i] = F(pairs[i].Substring(c + 1));
            }
        }
        ready = true;
    }

    // Строчные буквы без «ё», всё лишнее становится пробелом, слова обрезаются.
    public static List<string> Words(string text)
    {
        List<string> res = new List<string>();
        if (string.IsNullOrEmpty(text)) return res;
        if (text.Length > MaxChars) text = text.Substring(0, MaxChars);
        text = text.ToLowerInvariant().Replace('ё', 'е');
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i <= text.Length; i++)
        {
            char c = i < text.Length ? text[i] : ' ';
            bool ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || (c >= 'а' && c <= 'я');
            if (ok) sb.Append(c);
            else if (sb.Length > 0)
            {
                string w = sb.ToString();
                if (w.Length > MaxWord) w = w.Substring(0, MaxWord);
                res.Add(w);
                sb.Length = 0;
            }
        }
        return res;
    }

    // Вероятности всех намерений (в порядке Labels).
    public static float[] Predict(string text)
    {
        Init();
        Dictionary<int, int> counts = new Dictionary<int, int>();
        foreach (string w in Words(text))
        {
            Add(counts, "#" + w);
            string p = " " + w + " ";
            for (int n = 2; n <= 4; n++)
                for (int i = 0; i + n <= p.Length; i++) Add(counts, p.Substring(i, n));
        }

        // вес признака: (1 + ln(число раз)) * idf, затем делим на длину вектора
        Dictionary<int, float> v = new Dictionary<int, float>(counts.Count);
        double sum = 0;
        foreach (KeyValuePair<int, int> kv in counts)
        {
            float x = (1f + (float)Math.Log(kv.Value)) * idf[kv.Key];
            v[kv.Key] = x;
            sum += (double)x * x;
        }
        float norm = sum > 0 ? (float)Math.Sqrt(sum) : 1f;

        float[] p2 = new float[labels.Length];
        for (int k = 0; k < labels.Length; k++)
        {
            double z = bias[k];
            int[] ix = wIdx[k];
            float[] wv = wVal[k];
            for (int i = 0; i < ix.Length; i++)
            {
                float x;
                if (v.TryGetValue(ix[i], out x)) z += wv[i] * (x / norm);
            }
            p2[k] = (float)(1.0 / (1.0 + Math.Exp(-z)));
        }
        return p2;
    }

    static void Add(Dictionary<int, int> counts, string gram)
    {
        int j;
        if (!index.TryGetValue(gram, out j)) return;
        int c;
        counts.TryGetValue(j, out c);
        counts[j] = c + 1;
    }

    // Удобная проверка: вероятность одного намерения.
    public static float P(float[] probs, string label)
    {
        int i = LabelIndex(label);
        return i < 0 ? 0f : probs[i];
    }
}
