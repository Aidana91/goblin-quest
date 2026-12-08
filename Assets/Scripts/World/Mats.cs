using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Материалы, которые работают и в Built-in, и в URP/HDRP.
public static class Mats
{
    static Material template;
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

    public static void Reset() { template = null; cache.Clear(); }

    static Material Template()
    {
        if (template != null) return template;

        Material res = Resources.Load<Material>("GQ_BaseMaterial");
        if (res != null && res.shader != null)
        {
            // материал, созданный под другой рендер-пайплайн, не берём
            bool standard = res.shader.name == "Standard";
            bool pipelineOn = GraphicsSettings.currentRenderPipeline != null;
            if (standard != pipelineOn) { template = res; return template; }
        }

        Shader sh = null;
        RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
        if (rp != null) sh = rp.defaultShader;
        if (sh == null) sh = Shader.Find("Standard");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        template = new Material(sh);
        return template;
    }

    static void Tune(Material m, float smooth, float emit, Color c)
    {
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (emit > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * emit);
        }
    }

    public static Material Make(Color c, float smooth = 0.2f, float emit = 0f)
    {
        string key = ColorUtility.ToHtmlStringRGBA(c) + "_" + smooth.ToString("0.00") + "_" + emit.ToString("0.00");
        Material m;
        if (cache.TryGetValue(key, out m) && m != null) return m;
        m = new Material(Template());
        m.color = c;
        Tune(m, smooth, emit, c);
        cache[key] = m;
        return m;
    }

    public static Material Textured(Texture2D tex, Color tint, Vector2 tiling, float smooth = 0.1f)
    {
        Material m = new Material(Template());
        m.color = tint;
        m.mainTexture = tex;
        m.mainTextureScale = tiling;
        Tune(m, smooth, 0f, tint);
        return m;
    }

    // Материалы из FBX в URP/HDRP были бы розовыми: заменяем их на свои с теми же цветами.
    public static void FixImported(GameObject go)
    {
        if (GraphicsSettings.currentRenderPipeline == null) return;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            Material[] arr = r.sharedMaterials;
            for (int i = 0; i < arr.Length; i++)
            {
                Color c = Color.white;
                Material o = arr[i];
                if (o != null)
                {
                    if (o.HasProperty("_Color")) c = o.GetColor("_Color");
                    else if (o.HasProperty("_BaseColor")) c = o.GetColor("_BaseColor");
                }
                arr[i] = Make(c, 0.2f);
            }
            r.sharedMaterials = arr;
        }
    }
}

// Процедурные текстуры
public static class Tex
{
    static float Pn(float x, float y, int seed) { return Mathf.PerlinNoise(100f + seed * 13.7f + x, 100f + seed * 7.1f + y); }

    // Бесшовный шум (камень, земля, трава)
    public static Texture2D Noise(int size, Color a, Color b, float freq, int seed)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Bilinear;
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float n = 0f;
                float amp = 1f, sum = 0f, f = freq;
                for (int o = 0; o < 3; o++)
                {
                    float n1 = Pn(u * f, v * f, seed + o) * (1f - u) * (1f - v)
                             + Pn((u - 1f) * f, v * f, seed + o) * u * (1f - v)
                             + Pn(u * f, (v - 1f) * f, seed + o) * (1f - u) * v
                             + Pn((u - 1f) * f, (v - 1f) * f, seed + o) * u * v;
                    n += n1 * amp;
                    sum += amp;
                    amp *= 0.5f;
                    f *= 2f;
                }
                px[y * size + x] = Color.Lerp(a, b, Mathf.Clamp01(n / sum));
            }
        }
        t.SetPixels(px);
        t.Apply(true);
        return t;
    }

    public static Texture2D Checker(Color a, Color b)
    {
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Point;
        t.SetPixels(new[] { a, b, b, a });
        t.Apply();
        return t;
    }
}
