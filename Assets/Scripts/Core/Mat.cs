using UnityEngine;

/// <summary>
/// Helpers para criar materiais em tempo de execução sem depender de assets do projeto.
/// </summary>
public static class Mat
{
    static Shader litShader;
    static Shader unlitShader;

    public static Shader LitShader
    {
        get
        {
            if (litShader == null)
            {
                litShader = Shader.Find("Standard");
                if (litShader == null) litShader = Shader.Find("Universal Render Pipeline/Lit");
                if (litShader == null) litShader = Shader.Find("Legacy Shaders/Diffuse");
                if (litShader == null) litShader = Shader.Find("Sprites/Default");
            }
            return litShader;
        }
    }

    public static Shader UnlitShader
    {
        get
        {
            if (unlitShader == null)
            {
                unlitShader = Shader.Find("Sprites/Default");
                if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");
            }
            return unlitShader;
        }
    }

    public static Material Lit(Color c, float smoothness = 0.25f, float metallic = 0f, Color? emissive = null)
    {
        var m = new Material(LitShader);
        SetColor(m, "_Color", c);
        SetColor(m, "_BaseColor", c);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (emissive.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            SetColor(m, "_EmissionColor", emissive.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        return m;
    }

    public static Material Glow(Color c)
    {
        return Lit(Color.black, 0f, 0f, c);
    }

    /// <summary>Cria uma textura de ruído tileável (asfalto, betão, metal, ferrugem...).</summary>
    public static Texture2D NoiseTexture(Color a, Color b, float patternScale, float grain, int seed, int size = 128)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGB24, true);
        tex.name = "Noise_" + seed;
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 2;

        float ox = seed * 13.37f;
        float oy = seed * 7.71f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;

                float n = Mathf.PerlinNoise(ox + u * patternScale, oy + v * patternScale);
                n = n * 0.68f + Mathf.PerlinNoise(ox + u * patternScale * 4.7f, oy + v * patternScale * 4.7f) * 0.32f;

                float g = Mathf.PerlinNoise(x * 1.37f + seed * 3.1f, y * 1.91f + seed * 5.3f) - 0.5f;
                g *= grain;

                tex.SetPixel(x, y, Color.Lerp(a, b, Mathf.Clamp01(n + g)));
            }
        }

        tex.Apply(true);
        return tex;
    }

    /// <summary>Material com textura procedural, útil para superfícies grandes e realistas.</summary>
    public static Material Textured(Color a, Color b, float patternScale, float grain, int seed,
        float smoothness = 0.2f, float metallic = 0f, float tiling = 3f)
    {
        var m = Lit(Color.white, smoothness, metallic);
        var tex = NoiseTexture(a, b, patternScale, grain, seed);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_MainTex")) m.mainTextureScale = new Vector2(tiling, tiling);
        return m;
    }

    public static Material Unlit(Color c)
    {
        var m = new Material(UnlitShader);
        SetColor(m, "_Color", c);
        SetColor(m, "_BaseColor", c);
        return m;
    }

    static void SetColor(Material m, string prop, Color c)
    {
        if (m.HasProperty(prop)) m.SetColor(prop, c);
    }
}
