using System.Collections.Generic;
using UnityEngine;

public class LevelInfo
{
    public readonly List<Vector3> spawnPoints = new List<Vector3>();
    public Vector3 playerSpawn = new Vector3(-14f, 0.2f, -20f);
}

/// <summary>
/// Monta o mapa urbano inteiro por código (sem assets): ruas, praça central,
/// prédios detalhados, contêineres, entulho, veículos, torres e skyline.
/// </summary>
public static class LevelBuilder
{
    static Transform root;
    static int variant;
    static MapDef map;

    static Material asphalt;
    static Material asphaltWorn;
    static Material concrete;
    static Material concreteLight;
    static Material concreteDark;
    static Material curb;
    static Material metal;
    static Material metalDark;
    static Material rust;
    static Material sand;
    static Material wood;
    static Material paint;
    static Material glassGlow;
    static Material glassCool;
    static Material glassDark;
    static Material foliage;
    static Material tarp;
    static Material rubber;
    static Material iron;
    static Material cableMat;

    public static LevelInfo Build()
    {
        return Build(GameSettings.MapIndex);
    }

    public static LevelInfo Build(int mapIndex)
    {
        variant = Mathf.Clamp(mapIndex, 0, MapCatalog.Count - 1);
        map = MapCatalog.Get(variant);

        root = new GameObject("Level").transform;
        var info = new LevelInfo();

        CreateMaterials();
        SetupLighting();

        BuildGround();
        BuildMarkings();
        BuildPerimeter();
        BuildSkyline();
        BuildBuildings();
        BuildCenter();
        BuildCoverRing();
        BuildContainers();
        BuildVehicles();
        BuildProps();
        BuildTowers();
        BuildLamps();
        BuildStreetDetails();
        BuildFireBarrels();
        BuildMapSpecific();
        MapAtmosphere.Build(map.propSet);

        info.spawnPoints.AddRange(new Vector3[]
        {
            new Vector3(28f, 0.2f, 0f),
            new Vector3(20f, 0.2f, 20f),
            new Vector3(0f, 0.2f, 28f),
            new Vector3(-20f, 0.2f, 20f),
            new Vector3(-28f, 0.2f, 0f),
            new Vector3(-20f, 0.2f, -20f),
            new Vector3(0f, 0.2f, -28f),
            new Vector3(20f, 0.2f, -20f)
        });

        return info;
    }

    // ------------------------------------------------------------------ materiais

    static void CreateMaterials()
    {
        // texturas procedurais: cada superfície ganha grão, manchas e variação de tom
        asphalt = Mat.Textured(new Color(0.1f, 0.105f, 0.11f), new Color(0.19f, 0.195f, 0.2f), 5.5f, 0.09f, 11, 0.16f, 0.03f, 8f);
        asphaltWorn = Mat.Textured(new Color(0.16f, 0.16f, 0.17f), new Color(0.25f, 0.25f, 0.26f), 6f, 0.12f, 12, 0.12f, 0f, 2f);
        concrete = Mat.Textured(new Color(0.38f, 0.375f, 0.36f), new Color(0.5f, 0.49f, 0.46f), 7f, 0.1f, 13, 0.14f, 0f, 2f);
        concreteLight = Mat.Textured(new Color(0.5f, 0.49f, 0.47f), new Color(0.63f, 0.62f, 0.58f), 8f, 0.08f, 14, 0.16f, 0f, 2f);
        concreteDark = Mat.Textured(new Color(0.2f, 0.2f, 0.21f), new Color(0.31f, 0.31f, 0.31f), 9f, 0.12f, 15, 0.12f, 0f, 2f);
        curb = Mat.Textured(new Color(0.55f, 0.54f, 0.5f), new Color(0.69f, 0.67f, 0.62f), 10f, 0.07f, 16, 0.18f, 0f, 1.5f);
        metal = Mat.Textured(new Color(0.24f, 0.26f, 0.29f), new Color(0.37f, 0.39f, 0.42f), 3f, 0.08f, 17, 0.55f, 0.85f, 2f);
        metalDark = Mat.Textured(new Color(0.12f, 0.13f, 0.14f), new Color(0.22f, 0.23f, 0.24f), 4f, 0.06f, 18, 0.45f, 0.8f, 2f);
        rust = Mat.Textured(new Color(0.28f, 0.14f, 0.08f), new Color(0.48f, 0.26f, 0.14f), 5f, 0.15f, 19, 0.35f, 0.45f, 2f);
        sand = Mat.Textured(new Color(0.45f, 0.41f, 0.31f), new Color(0.58f, 0.53f, 0.4f), 12f, 0.1f, 20, 0.08f, 0f, 1f);
        wood = Mat.Textured(new Color(0.26f, 0.19f, 0.13f), new Color(0.41f, 0.31f, 0.21f), 9f, 0.12f, 21, 0.1f, 0f, 1f);
        paint = Mat.Textured(new Color(0.68f, 0.68f, 0.63f), new Color(0.82f, 0.82f, 0.78f), 14f, 0.04f, 22, 0.3f, 0f, 1f);
        glassGlow = Mat.Glow(new Color(1f, 0.7f, 0.34f));
        glassCool = Mat.Glow(new Color(0.55f, 0.78f, 1f));
        glassDark = Mat.Lit(new Color(0.09f, 0.11f, 0.13f), 0.8f, 0.35f);
        foliage = Mat.Lit(new Color(0.17f, 0.25f, 0.15f), 0.12f, 0f);
        tarp = Mat.Textured(new Color(0.16f, 0.23f, 0.21f), new Color(0.26f, 0.34f, 0.31f), 6f, 0.08f, 23, 0.18f, 0f, 2f);
        rubber = Mat.Lit(new Color(0.03f, 0.03f, 0.035f), 0.35f, 0f);
        iron = Mat.Lit(new Color(0.14f, 0.14f, 0.15f), 0.42f, 0.55f);
        cableMat = Mat.Unlit(new Color(0.03f, 0.03f, 0.035f));

        ApplyMapTint(map.tint);
    }

    /// <summary>Aplica a paleta do mapa às superfícies texturadas.</summary>
    static void ApplyMapTint(Color t)
    {
        Tint(asphalt, t);
        Tint(asphaltWorn, t);
        Tint(concrete, t);
        Tint(concreteLight, t);
        Tint(concreteDark, t);
        Tint(curb, t);
        Tint(metal, t);
        Tint(metalDark, t);
        Tint(rust, t);
        Tint(sand, t);
        Tint(wood, t);
        Tint(paint, t);
        Tint(tarp, t);
    }

    static void Tint(Material m, Color t)
    {
        if (m == null) return;
        if (m.HasProperty("_Color")) m.SetColor("_Color", t);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", t);
    }

    static void SetupLighting()
    {
        var sunGO = new GameObject("Sun");
        sunGO.transform.SetParent(root, false);
        var sun = sunGO.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = map.sunColor;
        sun.intensity = map.sunIntensity;
        sun.shadows = LightShadows.Soft;
        sunGO.transform.rotation = Quaternion.Euler(map.sunPitch, map.sunYaw, 0f);
        RenderSettings.sun = sun;

        var skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            var sky = new Material(skyShader);
            if (sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness", map.atmosphere);
            if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", map.skyTint);
            if (sky.HasProperty("_GroundColor")) sky.SetColor("_GroundColor", new Color(map.skyTint.r * 0.55f, map.skyTint.g * 0.5f, map.skyTint.b * 0.45f));
            if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 1.15f);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1f;
        }
        else
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.5f);
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = map.fogDensity;
        RenderSettings.fogColor = map.fogColor;

        GameSettings.ApplyShadows();
    }

    // ------------------------------------------------------------------ chão

    static void BuildGround()
    {
        Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(92f, 1f, 92f), asphalt);

        // praça central de concreto
        Box("Plaza", new Vector3(0f, 0.015f, 0f), new Vector3(27f, 0.03f, 27f), concreteDark, false);
        Box("PlazaTrim", new Vector3(0f, 0.03f, 0f), new Vector3(27.8f, 0.028f, 27.8f), curb, false);

        // calçamento decorativo no centro
        for (int i = -2; i <= 2; i++)
        {
            Box("PlazaLine", new Vector3(i * 4.4f, 0.05f, 0f), new Vector3(0.12f, 0.02f, 27f), concrete, false);
            Box("PlazaLine", new Vector3(0f, 0.05f, i * 4.4f), new Vector3(27f, 0.02f, 0.12f), concrete, false);
        }

        // manchas de asfalto gasto
        for (int i = 0; i < 14; i++)
        {
            float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float r = Random.Range(18f, 32f);
            var p = new Vector3(Mathf.Cos(a) * r, 0.012f, Mathf.Sin(a) * r);
            var g = Box("Patch", p, new Vector3(Random.Range(3f, 9f), 0.02f, Random.Range(3f, 9f)), asphaltWorn, false);
            g.transform.Rotate(0f, Random.Range(0f, 90f), 0f);
        }

        // poças (material escuro e liso)
        var water = Mat.Lit(new Color(0.06f, 0.08f, 0.1f), 0.92f, 0.2f);
        Vector3[] puddles =
        {
            new Vector3(-6f, 0.06f, 8f), new Vector3(9f, 0.06f, -11f),
            new Vector3(-20f, 0.06f, 12f), new Vector3(21f, 0.06f, 8f),
            new Vector3(-2f, 0.06f, -22f), new Vector3(14f, 0.06f, 23f)
        };
        foreach (var p in puddles)
        {
            var g = Box("Puddle", p, new Vector3(Random.Range(2.4f, 4.6f), 0.02f, Random.Range(2f, 3.6f)), water, false);
            g.transform.Rotate(0f, Random.Range(0f, 90f), 0f);
        }
    }

    static void BuildMarkings()
    {
        // faixas tracejadas do anel viário
        for (int i = -28; i <= 28; i += 4)
        {
            Box("Lane", new Vector3(i, 0.02f, 30.5f), new Vector3(2.2f, 0.02f, 0.3f), paint, false);
            Box("Lane", new Vector3(i, 0.02f, -30.5f), new Vector3(2.2f, 0.02f, 0.3f), paint, false);
            Box("Lane", new Vector3(30.5f, 0.02f, i), new Vector3(0.3f, 0.02f, 2.2f), paint, false);
            Box("Lane", new Vector3(-30.5f, 0.02f, i), new Vector3(0.3f, 0.02f, 2.2f), paint, false);
        }

        // faixas de pedestre nas quatro saídas da praça
        for (int i = 0; i < 5; i++)
        {
            float off = (i - 2) * 0.9f;
            Box("Cross", new Vector3(off * 2f, 0.025f, 17.5f), new Vector3(1.1f, 0.02f, 3.2f), paint, false);
            Box("Cross", new Vector3(off * 2f, 0.025f, -17.5f), new Vector3(1.1f, 0.02f, 3.2f), paint, false);
            Box("Cross", new Vector3(17.5f, 0.025f, off * 2f), new Vector3(3.2f, 0.02f, 1.1f), paint, false);
            Box("Cross", new Vector3(-17.5f, 0.025f, off * 2f), new Vector3(3.2f, 0.02f, 1.1f), paint, false);
        }
    }

    // ------------------------------------------------------------------ perímetro

    static void BuildPerimeter()
    {
        Box("WallN", new Vector3(0f, 4f, 34.5f), new Vector3(72f, 8f, 1.2f), concrete);
        Box("WallS", new Vector3(0f, 4f, -34.5f), new Vector3(72f, 8f, 1.2f), concrete);
        Box("WallE", new Vector3(34.5f, 4f, 0f), new Vector3(1.2f, 8f, 72f), concrete);
        Box("WallW", new Vector3(-34.5f, 4f, 0f), new Vector3(1.2f, 8f, 72f), concrete);

        for (int i = -3; i <= 3; i++)
        {
            Box("Pillar", new Vector3(i * 11f, 4.3f, 34.9f), new Vector3(1.5f, 8.6f, 1.7f), concreteDark);
            Box("Pillar", new Vector3(i * 11f, 4.3f, -34.9f), new Vector3(1.5f, 8.6f, 1.7f), concreteDark);
            Box("Pillar", new Vector3(34.9f, 4.3f, i * 11f), new Vector3(1.7f, 8.6f, 1.5f), concreteDark);
            Box("Pillar", new Vector3(-34.9f, 4.3f, i * 11f), new Vector3(1.7f, 8.6f, 1.5f), concreteDark);
        }

        Box("WallTopN", new Vector3(0f, 8.25f, 34.5f), new Vector3(72f, 0.5f, 1.7f), concreteLight);
        Box("WallTopS", new Vector3(0f, 8.25f, -34.5f), new Vector3(72f, 0.5f, 1.7f), concreteLight);
        Box("WallTopE", new Vector3(34.5f, 8.25f, 0f), new Vector3(1.7f, 0.5f, 72f), concreteLight);
        Box("WallTopW", new Vector3(-34.5f, 8.25f, 0f), new Vector3(1.7f, 0.5f, 72f), concreteLight);

        // arame farpado simplificado
        for (int i = -32; i <= 32; i += 4)
        {
            Box("Wire", new Vector3(i, 9.1f, 34.5f), new Vector3(3.6f, 0.08f, 0.08f), metalDark, false);
            Box("Wire", new Vector3(i, 9.1f, -34.5f), new Vector3(3.6f, 0.08f, 0.08f), metalDark, false);
            Box("Wire", new Vector3(34.5f, 9.1f, i), new Vector3(0.08f, 0.08f, 3.6f), metalDark, false);
            Box("Wire", new Vector3(-34.5f, 9.1f, i), new Vector3(0.08f, 0.08f, 3.6f), metalDark, false);
        }
    }

    static void BuildSkyline()
    {
        var far = Mat.Lit(new Color(0.17f, 0.18f, 0.22f), 0.06f, 0f);
        var farther = Mat.Lit(new Color(0.12f, 0.13f, 0.17f), 0.04f, 0f);

        for (int i = 0; i < 30; i++)
        {
            float a = i * (360f / 30f) + Random.Range(-4f, 4f);
            float r = Random.Range(46f, 78f);
            float h = Random.Range(14f, 46f);
            var p = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * r, h * 0.5f, Mathf.Sin(a * Mathf.Deg2Rad) * r);
            var g = Box("Skyline", p, new Vector3(Random.Range(9f, 18f), h, Random.Range(9f, 18f)),
                (i % 2 == 0) ? far : farther, false);
            g.transform.Rotate(0f, Random.Range(0f, 90f), 0f);
        }

        // luzes distantes
        for (int i = 0; i < 40; i++)
        {
            float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float r = Random.Range(50f, 80f);
            var p = new Vector3(Mathf.Cos(a) * r, Random.Range(6f, 30f), Mathf.Sin(a) * r);
            var g = Box("CityLight", p, Vector3.one * Random.Range(0.6f, 1.4f),
                (i % 3 == 0) ? glassCool : glassGlow, false);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    // ------------------------------------------------------------------ prédios

    static void BuildBuildings()
    {
        BuildBuilding(-16f, 8f, 12f, 12f, 7f, 0.35f);
        BuildBuilding(15f, 12f, 10f, 10f, 10f, 0.55f);
        BuildBuilding(-18f, -10f, 10f, 9f, 5f, 0.2f);
        BuildBuilding(17f, -8f, 12f, 10f, 6f, 0.45f);
        BuildBuilding(0f, 20f, 14f, 8f, 5f, 0.3f);
        BuildBuilding(-2f, -20f, 10f, 8f, 4f, 0.25f);
    }

    static void BuildBuilding(float x, float z, float w, float d, float h, float litChance)
    {
        Box("Building", new Vector3(x, h * 0.5f, z), new Vector3(w, h, d), concrete);

        // faixas de andar
        int floors = Mathf.Max(1, Mathf.FloorToInt(h / 2.6f));
        for (int f = 0; f < floors; f++)
        {
            float y = 0.9f + f * 2.6f;
            Box("FloorBand", new Vector3(x, y, z), new Vector3(w + 0.12f, 0.12f, d + 0.12f), concreteDark, false);
        }

        // laje / platibanda
        Box("RoofSlab", new Vector3(x, h + 0.2f, z), new Vector3(w + 0.6f, 0.4f, d + 0.6f), concreteDark);
        float ph = 0.75f;
        Box("Parapet", new Vector3(x, h + 0.6f, z + d * 0.5f + 0.2f), new Vector3(w + 0.7f, ph, 0.35f), concreteLight, false);
        Box("Parapet", new Vector3(x, h + 0.6f, z - d * 0.5f - 0.2f), new Vector3(w + 0.7f, ph, 0.35f), concreteLight, false);
        Box("Parapet", new Vector3(x + w * 0.5f + 0.2f, h + 0.6f, z), new Vector3(0.35f, ph, d + 0.7f), concreteLight, false);
        Box("Parapet", new Vector3(x - w * 0.5f - 0.2f, h + 0.6f, z), new Vector3(0.35f, ph, d + 0.7f), concreteLight, false);

        // fachada principal virada para a praça + uma lateral
        bool alongX = Mathf.Abs(x) > Mathf.Abs(z);
        float sign;
        if (alongX) sign = Mathf.Sign(x == 0f ? 1f : x);
        else sign = Mathf.Sign(z == 0f ? 1f : z);

        Facade(x, z, w, d, h, alongX, sign, floors, litChance);
        if (alongX) Facade(x, z, w, d, h, false, Mathf.Sign(z == 0f ? 1f : z), floors, litChance);
        else Facade(x, z, w, d, h, true, Mathf.Sign(x == 0f ? 1f : x), floors, litChance);

        // porta na face principal
        Vector3 door = alongX
            ? new Vector3(x + sign * (w * 0.5f + 0.06f), 1.15f, z)
            : new Vector3(x, 1.15f, z + sign * (d * 0.5f + 0.06f));
        Vector3 doorScale = alongX ? new Vector3(0.1f, 2.3f, 1.7f) : new Vector3(1.7f, 2.3f, 0.1f);
        Box("DoorFrame", door, doorScale * 1.16f, concreteLight, false);
        Box("Door", door + (alongX ? new Vector3(sign * 0.04f, 0f, 0f) : new Vector3(0f, 0f, sign * 0.04f)),
            doorScale, glassDark, false);

        // toldo sobre a porta
        Vector3 awning = alongX
            ? new Vector3(x + sign * (w * 0.5f + 0.5f), 2.85f, z)
            : new Vector3(x, 2.85f, z + sign * (d * 0.5f + 0.5f));
        Vector3 awningScale = alongX ? new Vector3(1.4f, 0.12f, 3f) : new Vector3(3f, 0.12f, 1.4f);
        var aw = Box("Awning", awning, awningScale, tarp, false);
        aw.transform.Rotate(alongX ? 0f : 0f, 0f, 0f);

        // detalhes de telhado
        BuildRoofDetails(x, z, w, d, h, floors);
    }

    static void Facade(float x, float z, float w, float d, float h, bool alongX, float sign, int floors, float litChance)
    {
        float span = alongX ? d : w;
        int cols = Mathf.Clamp(Mathf.RoundToInt(span / 3f), 3, 6);
        float limit = span * 0.5f - 1.5f;

        for (int f = 0; f < floors; f++)
        {
            float y = 1.9f + f * 2.6f;
            if (y > h - 1.3f) break;

            for (int c = 0; c < cols; c++)
            {
                float along = cols == 1 ? 0f : Mathf.Lerp(-limit, limit, c / (float)(cols - 1));

                // deixa o vão da porta no andar térreo
                if (f == 0 && Mathf.Abs(along) < 1.1f) continue;

                Vector3 pos = alongX
                    ? new Vector3(x + sign * (w * 0.5f), y, z + along)
                    : new Vector3(x + along, y, z + sign * (d * 0.5f));
                Vector3 nrm = alongX ? new Vector3(sign, 0f, 0f) : new Vector3(0f, 0f, sign);

                Vector3 frameScale = alongX ? new Vector3(0.07f, 1.38f, 1.55f) : new Vector3(1.55f, 1.38f, 0.07f);
                Vector3 paneScale = alongX ? new Vector3(0.06f, 1.1f, 1.28f) : new Vector3(1.28f, 1.1f, 0.06f);

                Box("WindowFrame", pos + nrm * 0.02f, frameScale, concreteDark, false);

                bool lit = Random.value < litChance;
                var pane = Box("Window", pos + nrm * 0.07f, paneScale,
                    lit ? (Random.value < 0.3f ? glassCool : glassGlow) : glassDark, false);
                pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // peitoril
                Box("Sill", pos + nrm * 0.1f + Vector3.down * 0.72f,
                    alongX ? new Vector3(0.2f, 0.09f, 1.62f) : new Vector3(1.62f, 0.09f, 0.2f), concreteLight, false);
            }
        }
    }

    static void BuildRoofDetails(float x, float z, float w, float d, float h, int seed)
    {
        float top = h + 0.4f;

        // ar-condicionado
        int units = 2 + (seed % 3);
        for (int i = 0; i < units; i++)
        {
            var p = new Vector3(x + Random.Range(-w * 0.3f, w * 0.3f), top + 0.55f, z + Random.Range(-d * 0.3f, d * 0.3f));
            Box("AC", p, new Vector3(1.5f, 1.0f, 1.1f), metalDark, false);
            Box("ACVent", p + Vector3.forward * 0.57f, new Vector3(1.1f, 0.7f, 0.06f), metal, false);
        }

        // caixa d'água
        if (seed % 2 == 0)
        {
            var p = new Vector3(x + w * 0.22f, top + 1.6f, z - d * 0.22f);
            Cylinder("Tank", p, new Vector3(1.6f, 1.2f, 1.6f), metal);
            Box("TankLeg", p + new Vector3(-0.6f, -1.1f, 0f), new Vector3(0.12f, 1.4f, 0.12f), metalDark, false);
            Box("TankLeg", p + new Vector3(0.6f, -1.1f, 0f), new Vector3(0.12f, 1.4f, 0.12f), metalDark, false);
        }

        // antena
        var ant = new Vector3(x - w * 0.25f, top, z + d * 0.25f);
        Box("AntennaBase", ant + Vector3.up * 0.2f, new Vector3(0.7f, 0.4f, 0.7f), metalDark, false);
        Cylinder("Antenna", ant + Vector3.up * 1.7f, new Vector3(0.09f, 1.5f, 0.09f), metal);
        Box("AntennaLight", ant + Vector3.up * 3.2f, Vector3.one * 0.16f, glassGlow, false);

        // dutos
        for (int i = 0; i < 2; i++)
        {
            var p = new Vector3(x + Random.Range(-w * 0.3f, w * 0.3f), top + 0.3f, z);
            var g = Cylinder("Vent", p, new Vector3(0.28f, 0.3f, 0.28f), metalDark);
            g.transform.Rotate(0f, Random.Range(0f, 90f), 0f);
        }
    }

    // ------------------------------------------------------------------ centro

    static void BuildCenter()
    {
        Box("Platform", new Vector3(0f, 0.6f, 0f), new Vector3(14f, 1.2f, 14f), concreteDark);
        Box("PlatformTop", new Vector3(0f, 1.22f, 0f), new Vector3(14.2f, 0.06f, 14.2f), concreteLight, false);

        // parapeitos
        Box("ParapetN", new Vector3(0f, 1.9f, 6.7f), new Vector3(14f, 1.05f, 0.5f), concrete);
        Box("ParapetE", new Vector3(6.7f, 1.9f, 0f), new Vector3(0.5f, 1.05f, 14f), concrete);
        Box("ParapetW", new Vector3(-6.7f, 1.9f, 0f), new Vector3(0.5f, 1.05f, 14f), concrete);
        Box("ParapetS1", new Vector3(-4.65f, 1.9f, -6.7f), new Vector3(4.7f, 1.05f, 0.5f), concrete);
        Box("ParapetS2", new Vector3(4.65f, 1.9f, -6.7f), new Vector3(4.7f, 1.05f, 0.5f), concrete);

        // escadas nas duas faces livres
        for (int i = 0; i < 7; i++)
        {
            float height = 0.17f * (i + 1);
            float z = -7.2f - i * 0.55f;
            Box("Step", new Vector3(0f, height * 0.5f, z), new Vector3(4.4f, height, 0.55f), concrete);
        }
        for (int i = 0; i < 7; i++)
        {
            float height = 0.17f * (i + 1);
            float z = 7.2f + i * 0.55f;
            Box("Step", new Vector3(0f, height * 0.5f, z), new Vector3(4.4f, height, 0.55f), concrete);
        }

        // mastro com bandeira
        Cylinder("FlagPole", new Vector3(0f, 5.4f, 0f), new Vector3(0.14f, 3.6f, 0.14f), metal);
        var flag = Box("Flag", new Vector3(0.85f, 8.1f, 0f), new Vector3(1.6f, 0.95f, 0.05f), rust, false);
        flag.transform.Rotate(0f, 0f, -4f);

        // ninhos de sacos de areia na plataforma
        Sandbag(new Vector3(-4.4f, 1.25f, 4.6f), 90f);
        Sandbag(new Vector3(4.4f, 1.25f, -4.6f), 90f);

        // caixas de suprimentos
        Crate(new Vector3(-4.6f, 1.25f, -2.2f), 18f, 1.05f);
        Crate(new Vector3(-3.4f, 1.25f, -1.1f), -22f, 0.85f);
        Crate(new Vector3(3.8f, 1.25f, 3.1f), 40f, 0.95f);

        // projetores da praça
        Vector3[] spots = { new Vector3(-6.2f, 1.25f, 6.2f), new Vector3(6.2f, 1.25f, -6.2f) };
        foreach (var p in spots)
        {
            Cylinder("SpotPole", p + Vector3.up * 1.1f, new Vector3(0.12f, 1.1f, 0.12f), metal);
            Box("SpotHead", p + Vector3.up * 2.3f, new Vector3(0.62f, 0.42f, 0.5f), metalDark, false);
            Box("SpotLens", p + Vector3.up * 2.3f + Vector3.forward * 0.26f, new Vector3(0.46f, 0.3f, 0.05f), glassGlow, false);
        }
    }

    // ------------------------------------------------------------------ cobertura

    static void BuildCoverRing()
    {
        float radius = 11f;
        for (int i = 0; i < 12; i++)
        {
            float a = (i * 30f + 15f) * Mathf.Deg2Rad;
            var pos = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            float rot = -a * Mathf.Rad2Deg;

            if (i % 3 == 0)
            {
                Crate(pos + new Vector3(0.6f, 0f, 0.6f), rot);
                Crate(pos + new Vector3(0.6f, 1.2f, 0.6f), rot + 20f, 0.75f);
                Crate(pos + new Vector3(-0.4f, 0f, 0.9f), rot - 35f, 0.9f);
            }
            else if (i % 3 == 1)
            {
                Sandbag(pos, rot);
            }
            else
            {
                Crate(pos, rot);
                Barrel(pos + new Vector3(1.1f, 0f, 0.5f));
            }
        }
    }

    static void BuildContainers()
    {
        float radius = 26.5f;
        for (int i = 0; i < 6; i++)
        {
            float a = (i * 60f + 25f) * Mathf.Deg2Rad;
            var pos = new Vector3(Mathf.Cos(a) * radius, 1.4f, Mathf.Sin(a) * radius);
            float yaw = -a * Mathf.Rad2Deg + 90f;

            var mat = (i % 2 == 0)
                ? Mat.Lit(new Color(0.18f, 0.28f, 0.34f), 0.3f, 0.5f)
                : rust;

            var go = Box("Container", pos, new Vector3(6f, 2.8f, 2.6f), mat);
            go.transform.Rotate(0f, yaw, 0f);

            var top = Box("ContainerTop", pos + Vector3.up * 1.45f, new Vector3(5.5f, 0.14f, 2.15f), metal, false);
            top.transform.Rotate(0f, yaw, 0f);

            // ripas de reforço
            for (int r = -2; r <= 2; r++)
            {
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * new Vector3(r * 1.2f, 0f, 1.32f);
                var rib = Box("ContainerRib", pos + dir + Vector3.up * 0.05f,
                    new Vector3(0.16f, 2.6f, 0.08f), metalDark, false);
                rib.transform.Rotate(0f, yaw, 0f);
            }

            // portas na ponta
            Vector3 front = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, 0f) + pos + Quaternion.Euler(0f, yaw, 0f) * new Vector3(3f, 0f, 0f);
            Box("ContainerDoor", front, new Vector3(0.12f, 2.4f, 2.2f), metal, false).transform.Rotate(0f, yaw, 0f);
        }
    }

    static void BuildVehicles()
    {
        Car(new Vector3(-22f, 0f, 6f), 28f, new Color(0.22f, 0.26f, 0.3f));
        Car(new Vector3(24f, 0f, 14f), -64f, new Color(0.34f, 0.2f, 0.16f));
        Car(new Vector3(-9f, 0f, -26f), 12f, new Color(0.26f, 0.28f, 0.22f));
    }

    static void Car(Vector3 feet, float yaw, Color color)
    {
        var parent = new GameObject("Wreck");
        parent.transform.SetParent(root, false);
        parent.transform.position = feet;
        parent.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        var bodyMat = Mat.Lit(color, 0.35f, 0.35f);

        var body = Box("Body", feet + Vector3.up * 0.72f, new Vector3(4.4f, 0.75f, 1.95f), bodyMat);
        body.transform.SetParent(parent.transform, true);

        var cabin = Box("Cabin", feet + Vector3.up * 1.42f, new Vector3(2.1f, 0.7f, 1.8f), bodyMat);
        cabin.transform.SetParent(parent.transform, true);

        var glass = Box("Glass", feet + Vector3.up * 1.45f, new Vector3(2.0f, 0.52f, 1.86f), glassDark, false);
        glass.transform.SetParent(parent.transform, true);

        // rodas
        Vector3[] wheels =
        {
            new Vector3(1.5f, 0.42f, 1.0f), new Vector3(-1.5f, 0.42f, 1.0f),
            new Vector3(1.5f, 0.42f, -1.0f), new Vector3(-1.5f, 0.42f, -1.0f)
        };
        foreach (var w in wheels)
        {
            var wheel = Cylinder("Wheel", feet + new Vector3(w.x, w.y, w.z), new Vector3(0.82f, 0.16f, 0.82f), metalDark);
            wheel.transform.SetParent(parent.transform, true);
            wheel.transform.Rotate(90f, 0f, 0f);
        }

        // faróis e placa queimada
        Box("Headlight", feet + new Vector3(2.2f, 0.75f, 0.6f), new Vector3(0.1f, 0.18f, 0.4f), glassGlow, false);
        Box("Headlight", feet + new Vector3(2.2f, 0.75f, -0.6f), new Vector3(0.1f, 0.18f, 0.4f), glassGlow, false);
    }

    // ------------------------------------------------------------------ entulho

    static void BuildProps()
    {
        Vector3[] barrels =
        {
            new Vector3(-10f, 0f, -4f), new Vector3(-9.2f, 0f, -5.1f), new Vector3(9.5f, 0f, 5.5f),
            new Vector3(13f, 0f, -16f), new Vector3(-21f, 0f, 4f), new Vector3(4f, 0f, 14f),
            new Vector3(-4.5f, 0f, 13.5f), new Vector3(20f, 0f, -4f), new Vector3(-14f, 0f, 18f)
        };
        foreach (var b in barrels) Barrel(b);

        Crate(new Vector3(-10.5f, 0f, 2.6f), 10f);
        Crate(new Vector3(-9.4f, 0f, 3.5f), -14f, 0.9f);
        Crate(new Vector3(10.2f, 0f, 7.4f), 22f);
        Crate(new Vector3(11.4f, 0f, 8.1f), -8f, 0.8f);
        Crate(new Vector3(-13.2f, 0f, -5.4f), 35f);
        Crate(new Vector3(11.2f, 0f, -3.2f), -25f);

        Sandbag(new Vector3(-7.5f, 0f, -12f), 0f);
        Sandbag(new Vector3(7.8f, 0f, -11.5f), 0f);
        Sandbag(new Vector3(0f, 0f, 16f), 90f);
        Sandbag(new Vector3(-22f, 0f, -2f), 90f);
        Sandbag(new Vector3(22f, 0f, 3f), 90f);

        // barreiras de concreto (blocos de trânsito)
        Barrier(new Vector3(-4.5f, 0f, 21f), 0f);
        Barrier(new Vector3(4.5f, 0f, 21f), 0f);
        Barrier(new Vector3(12f, 0f, 4f), 90f);
        Barrier(new Vector3(-12.5f, 0f, -2f), 90f);

        // pilhas de pneus
        Tires(new Vector3(6.5f, 0f, -18f));
        Tires(new Vector3(-17f, 0f, 14f));

        // paletes e cones
        Pallet(new Vector3(-6f, 0f, 10.5f), 25f);
        Pallet(new Vector3(18f, 0f, 2f), -15f);
        Cone(new Vector3(2.5f, 0f, 19f));
        Cone(new Vector3(3.4f, 0f, 20.2f));
        Cone(new Vector3(-16f, 0f, -18f));

        // caçamba de entulho
        Box("Dumpster", new Vector3(13.5f, 0.7f, 15.5f), new Vector3(2.6f, 1.4f, 1.6f), metalDark);
        Box("DumpsterLid", new Vector3(13.5f, 1.44f, 15.5f), new Vector3(2.7f, 0.12f, 1.7f), metal, false);

        // carretel de cabos
        var spool = Cylinder("CableSpool", new Vector3(-24f, 0.9f, -14f), new Vector3(1.9f, 0.9f, 1.9f), wood);
        spool.transform.Rotate(0f, 0f, 90f);

        // moitas / vegetação rasteira
        Bushes(new Vector3(-26f, 0f, 20f));
        Bushes(new Vector3(24f, 0f, -24f));
        Bushes(new Vector3(-28f, 0f, -8f));

        // placas de rua
        Sign(new Vector3(-11f, 0f, 19f), 15f);
        Sign(new Vector3(19f, 0f, -14f), -40f);

        // rampa de acesso ao telhado do prédio baixo (z = -20)
        BoxRot("Ramp", new Vector3(-2f, 2.2f, -28f), new Vector3(3.6f, 0.25f, 9.2f),
            new Vector3(-29f, 0f, 0f), concrete);
        Box("RampRailL", new Vector3(-4f, 2.5f, -28f), new Vector3(0.16f, 0.5f, 9.2f), metalDark, false).transform.Rotate(-29f, 0f, 0f);
        Box("RampRailR", new Vector3(0f, 2.5f, -28f), new Vector3(0.16f, 0.5f, 9.2f), metalDark, false).transform.Rotate(-29f, 0f, 0f);
    }

    static void BuildTowers()
    {
        Vector3[] spots =
        {
            new Vector3(-30f, 0f, 30f),
            new Vector3(30f, 0f, 30f),
            new Vector3(30f, 0f, -30f),
            new Vector3(-30f, 0f, -30f)
        };

        foreach (var p in spots)
        {
            for (int i = 0; i < 4; i++)
            {
                float sx = (i == 0 || i == 3) ? -1f : 1f;
                float sz = (i < 2) ? -1f : 1f;
                Box("TowerLeg", p + new Vector3(sx * 1.4f, 3f, sz * 1.4f), new Vector3(0.3f, 6f, 0.3f), metalDark);
            }

            Box("TowerDeck", p + Vector3.up * 6.1f, new Vector3(4.6f, 0.3f, 4.6f), wood);
            Box("TowerRail", p + Vector3.up * 6.9f, new Vector3(4.6f, 0.12f, 0.12f), metal, false);
            Box("TowerRail", p + Vector3.up * 6.9f + new Vector3(0f, 0f, 4.5f), new Vector3(4.6f, 0.12f, 0.12f), metal, false);

            Box("TowerRoof", p + Vector3.up * 8.6f, new Vector3(5.2f, 0.16f, 5.2f), tarp, false);
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0) ? -2.2f : 2.2f;
                float sz = (i < 2) ? -2.2f : 2.2f;
                Box("TowerPost", p + new Vector3(sx, 7.4f, sz), new Vector3(0.14f, 2.4f, 0.14f), metalDark, false);
            }
        }
    }

    static void BuildLamps()
    {
        Vector3[] positions =
        {
            new Vector3(-9.5f, 0f, -9.5f),
            new Vector3(9.5f, 0f, 9.5f),
            new Vector3(-22f, 0f, 22f),
            new Vector3(22f, 0f, -22f),
            new Vector3(-24f, 0f, 10f),
            new Vector3(16f, 0f, -24f)
        };

        foreach (var p in positions)
        {
            Cylinder("LampPole", p + Vector3.up * 2.8f, new Vector3(0.18f, 2.8f, 0.18f), metal);
            Box("LampArm", p + Vector3.up * 5.5f, new Vector3(0.14f, 0.14f, 1.2f), metal, false);
            var head = Box("LampHead", p + Vector3.up * 5.45f + Vector3.forward * 0.6f, new Vector3(0.95f, 0.2f, 0.55f), metalDark, false);
            head.transform.Rotate(12f, 0f, 0f);
            var lens = Box("LampLens", p + Vector3.up * 5.34f + Vector3.forward * 0.6f, new Vector3(0.8f, 0.06f, 0.44f), glassGlow, false);
            lens.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var lightGO = new GameObject("LampLight");
            lightGO.transform.SetParent(root, false);
            lightGO.transform.position = p + Vector3.up * 5.2f + Vector3.forward * 0.6f;
            var l = lightGO.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 20f;
            l.intensity = 5.5f;
            l.color = new Color(1f, 0.84f, 0.62f);
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForceVertex;
        }

        // cabos aéreos entre postes
        for (int i = 0; i + 1 < positions.Length; i += 2)
            Cable(positions[i] + Vector3.up * 5.5f, positions[i + 1] + Vector3.up * 5.5f, 1.1f);
    }

    static void Cable(Vector3 a, Vector3 b, float sag)
    {
        var go = new GameObject("Cable");
        go.transform.SetParent(root, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = cableMat;
        lr.positionCount = 12;
        lr.startWidth = 0.045f;
        lr.endWidth = 0.045f;
        lr.useWorldSpace = true;
        lr.numCapVertices = 0;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        for (int i = 0; i < 12; i++)
        {
            float t = i / 11f;
            Vector3 p = Vector3.Lerp(a, b, t);
            p.y -= Mathf.Sin(t * Mathf.PI) * sag;
            lr.SetPosition(i, p);
        }
    }

    // ------------------------------------------------------------------ detalhes de rua

    static void BuildStreetDetails()
    {
        // marcas de travão no asfalto
        for (int i = 0; i < 10; i++)
        {
            float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float r = Random.Range(19f, 31f);
            var p = new Vector3(Mathf.Cos(a) * r, 0.028f, Mathf.Sin(a) * r);
            var g = Box("Skid", p, new Vector3(Random.Range(2.4f, 5.4f), 0.02f, 0.2f), rubber, false);
            g.transform.Rotate(0f, Random.Range(0f, 360f), 0f);
        }

        // tampas de esgoto
        Vector3[] covers =
        {
            new Vector3(-8f, 0f, 16f), new Vector3(12f, 0f, -9f),
            new Vector3(-19f, 0f, -6f), new Vector3(3f, 0f, 24f)
        };
        foreach (var c in covers)
        {
            var cover = Cylinder("Manhole", c + Vector3.up * 0.026f, new Vector3(1.5f, 0.018f, 1.5f), iron);
            cover.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // cartazes e grafitis desbotados no muro do perímetro
        var posterColors = new[]
        {
            new Color(0.55f, 0.24f, 0.18f), new Color(0.2f, 0.3f, 0.42f),
            new Color(0.6f, 0.52f, 0.3f), new Color(0.25f, 0.38f, 0.28f)
        };

        for (int i = 0; i < 12; i++)
        {
            float x = Random.Range(-26f, 26f);
            float y = Random.Range(1.4f, 4.2f);
            bool north = Random.value > 0.5f;
            float z = north ? 33.88f : -33.88f;
            var g = Box("Poster", new Vector3(x, y, z), new Vector3(Random.Range(0.8f, 2.2f), Random.Range(0.6f, 1.6f), 0.03f),
                Mat.Lit(posterColors[i % posterColors.Length], 0.22f, 0f), false);
            g.transform.Rotate(0f, 0f, Random.Range(-4f, 4f));
        }

        for (int i = 0; i < 8; i++)
        {
            float z = Random.Range(-26f, 26f);
            float y = Random.Range(1.2f, 3.4f);
            bool east = Random.value > 0.5f;
            float x = east ? -33.88f : 33.88f;
            Box("Graffiti", new Vector3(x, y, z), new Vector3(0.03f, Random.Range(0.8f, 1.8f), Random.Range(1.4f, 3.6f)),
                Mat.Lit(posterColors[(i + 1) % posterColors.Length], 0.2f, 0f), false);
        }

        // tubos e cabos aparentes na base dos prédios
        for (int i = 0; i < 18; i++)
        {
            float x = Random.Range(-26f, 26f);
            float z = Random.Range(-26f, 26f);
            if (Mathf.Abs(x) < 8f && Mathf.Abs(z) < 8f) continue;
            if (Random.value > 0.55f)
            {
                var pipe = Cylinder("Pipe", new Vector3(x, 0.35f, z), new Vector3(0.14f, 2.2f, 0.14f), metalDark);
                pipe.transform.Rotate(0f, Random.Range(0f, 90f), 90f);
            }
            else
            {
                Cylinder("Pipe", new Vector3(x, Random.Range(0.4f, 1.2f), z), new Vector3(0.1f, Random.Range(0.8f, 2.6f), 0.1f), metalDark);
            }
        }

        // entulho miúdo: papéis, tijolos e garrafas
        for (int i = 0; i < 70; i++)
        {
            float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float r = Random.Range(9f, 32f);
            Vector3 p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            float kind = Random.value;

            if (kind < 0.5f)
            {
                var paper = Box("Paper", p + Vector3.up * 0.015f, new Vector3(Random.Range(0.16f, 0.34f), 0.008f, Random.Range(0.22f, 0.44f)),
                    Mat.Lit(new Color(0.62f, 0.6f, 0.53f), 0.15f, 0f), false);
                paper.transform.Rotate(0f, Random.Range(0f, 360f), 0f);
            }
            else if (kind < 0.8f)
            {
                var brick = Box("Brick", p + Vector3.up * 0.06f, new Vector3(0.24f, 0.11f, 0.13f),
                    Mat.Lit(new Color(0.4f, 0.22f, 0.16f), 0.15f, 0f), false);
                brick.transform.Rotate(Random.Range(-8f, 8f), Random.Range(0f, 360f), Random.Range(-8f, 8f));
            }
            else
            {
                var bottle = Cylinder("Bottle", p + Vector3.up * 0.12f, new Vector3(0.09f, 0.12f, 0.09f),
                    Mat.Lit(new Color(0.16f, 0.3f, 0.2f), 0.7f, 0.1f));
                bottle.transform.Rotate(90f, Random.Range(0f, 360f), 0f);
            }
        }
    }

    static void BuildFireBarrels()
    {
        Vector3[] spots =
        {
            new Vector3(-13.5f, 0f, 10.5f), new Vector3(15.5f, 0f, -13f),
            new Vector3(-2.5f, 0f, -16.5f), new Vector3(23.5f, 0f, 22f)
        };
        foreach (var p in spots) FireBarrel(p);
    }

    static void FireBarrel(Vector3 feet)
    {
        var body = Cylinder("FireBarrel", feet + Vector3.up * 0.55f, new Vector3(0.72f, 0.55f, 0.72f), rust);
        body.transform.Rotate(0f, Random.Range(0f, 360f), 0f);
        Cylinder("FireBarrelRing", feet + Vector3.up * 0.82f, new Vector3(0.76f, 0.045f, 0.76f), metalDark);

        var flame = Box("Flame", feet + Vector3.up * 1.15f, new Vector3(0.46f, 0.5f, 0.46f),
            Mat.Glow(new Color(1f, 0.42f, 0.08f)), false);
        flame.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var fire = Box("FireCore", feet + Vector3.up * 1.02f, new Vector3(0.3f, 0.3f, 0.3f),
            Mat.Glow(new Color(1f, 0.85f, 0.4f)), false);
        fire.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var lightGO = new GameObject("FireLight");
        lightGO.transform.SetParent(root, false);
        lightGO.transform.position = feet + Vector3.up * 1.4f;
        var l = lightGO.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 11f;
        l.intensity = 3.4f;
        l.color = new Color(1f, 0.62f, 0.28f);
        l.shadows = LightShadows.None;

        var flicker = lightGO.AddComponent<FireFlicker>();
        flicker.lightSource = l;
        flicker.flame = flame.transform;
    }

    // ------------------------------------------------------------------ helpers de props

    static void Crate(Vector3 feetPos, float rotY, float scale = 1f)
    {
        var size = Vector3.one * 1.2f * scale;
        var go = Box("Crate", feetPos + Vector3.up * (size.y * 0.5f), size, wood);
        go.transform.Rotate(0f, rotY, 0f);

        // sarrafos
        var band = Box("CrateBand", feetPos + Vector3.up * (size.y * 0.5f), size * 1.02f, metalDark, false);
        band.transform.localScale = new Vector3(size.x * 1.02f, size.y * 0.12f, size.z * 1.02f);
        band.transform.Rotate(0f, rotY, 0f);
    }

    static void Barrel(Vector3 feetPos)
    {
        var go = Cylinder("Barrel", feetPos + Vector3.up * 0.55f, new Vector3(0.7f, 0.55f, 0.7f), rust);
        go.transform.Rotate(0f, Random.Range(0f, 360f), 0f);
        Cylinder("BarrelRing", feetPos + Vector3.up * 0.78f, new Vector3(0.73f, 0.05f, 0.73f), metalDark);
    }

    static void Sandbag(Vector3 feetPos, float rotY)
    {
        var parent = new GameObject("Sandbags");
        parent.transform.SetParent(root, false);
        parent.transform.position = feetPos;
        parent.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

        for (int row = 0; row < 3; row++)
        {
            int count = row == 2 ? 3 : 4;
            for (int i = 0; i < count; i++)
            {
                float offset = row == 2 ? 0.56f : 0f;
                var bag = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bag.name = "Bag";
                bag.transform.SetParent(parent.transform, false);
                bag.transform.localPosition = new Vector3(i * 1.12f - 1.7f + offset, 0.2f + row * 0.4f, 0f);
                bag.transform.localScale = new Vector3(1.16f, 0.42f, 0.74f);
                bag.transform.localRotation = Quaternion.Euler(0f, Random.Range(-4f, 4f), Random.Range(-3f, 3f));
                bag.GetComponent<Renderer>().sharedMaterial = sand;
            }
        }
    }

    static void Barrier(Vector3 feetPos, float rotY)
    {
        var parent = new GameObject("Barrier");
        parent.transform.SetParent(root, false);
        parent.transform.position = feetPos;
        parent.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

        var baseBox = Box("BarrierBase", Vector3.zero, new Vector3(2.6f, 0.5f, 0.8f), concreteLight);
        baseBox.transform.SetParent(parent.transform, false);
        baseBox.transform.localPosition = new Vector3(0f, 0.25f, 0f);

        var topBox = Box("BarrierTop", Vector3.zero, new Vector3(2.6f, 0.6f, 0.5f), concrete);
        topBox.transform.SetParent(parent.transform, false);
        topBox.transform.localPosition = new Vector3(0f, 0.8f, 0f);

        for (int i = 0; i < 3; i++)
        {
            var stripe = Box("BarrierStripe", Vector3.zero, new Vector3(0.5f, 0.3f, 0.54f), paint, false);
            stripe.transform.SetParent(parent.transform, false);
            stripe.transform.localPosition = new Vector3(-0.8f + i * 0.8f, 0.82f, 0f);
        }
    }

    static void Tires(Vector3 feetPos)
    {
        for (int i = 0; i < 5; i++)
        {
            var t = Cylinder("Tire", feetPos + Vector3.up * (0.18f + i * 0.34f), new Vector3(1.05f, 0.18f, 1.05f), metalDark);
            t.transform.Rotate(Random.Range(-6f, 6f), Random.Range(0f, 360f), Random.Range(-6f, 6f));
        }
    }

    static void Pallet(Vector3 feetPos, float rotY)
    {
        var parent = new GameObject("Pallet");
        parent.transform.SetParent(root, false);
        parent.transform.position = feetPos;
        parent.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

        for (int i = 0; i < 4; i++)
        {
            var plank = Box("Plank", Vector3.zero, new Vector3(1.6f, 0.1f, 0.28f), wood, i == 0);
            plank.transform.SetParent(parent.transform, false);
            plank.transform.localPosition = new Vector3(0f, 0.14f, -0.6f + i * 0.4f);
        }
    }

    static void Cone(Vector3 feetPos)
    {
        var go = Cylinder("Cone", feetPos + Vector3.up * 0.34f, new Vector3(0.42f, 0.34f, 0.42f),
            Mat.Lit(new Color(0.85f, 0.3f, 0.1f), 0.25f, 0f));
        Box("ConeBase", feetPos + Vector3.up * 0.03f, new Vector3(0.55f, 0.06f, 0.55f), metalDark, false);
    }

    static void Bushes(Vector3 feetPos)
    {
        var parent = new GameObject("Bushes");
        parent.transform.SetParent(root, false);
        parent.transform.position = feetPos;

        for (int i = 0; i < 5; i++)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            b.name = "Bush";
            b.transform.SetParent(parent.transform, false);
            b.transform.localPosition = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.25f, 0.55f), Random.Range(-1.4f, 1.4f));
            b.transform.localScale = new Vector3(Random.Range(0.7f, 1.4f), Random.Range(0.5f, 0.9f), Random.Range(0.7f, 1.4f));
            b.GetComponent<Renderer>().sharedMaterial = foliage;
            Object.Destroy(b.GetComponent<Collider>());
        }
    }

    static void Sign(Vector3 feetPos, float rotY)
    {
        var parent = new GameObject("Sign");
        parent.transform.SetParent(root, false);
        parent.transform.position = feetPos;
        parent.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

        var pole = Cylinder("SignPole", Vector3.up * 1.2f, new Vector3(0.1f, 1.2f, 0.1f), metal);
        pole.transform.SetParent(parent.transform, false);
        pole.transform.localPosition = new Vector3(0f, 1.2f, 0f);

        var plate = Box("SignPlate", Vector3.zero, new Vector3(1.3f, 0.5f, 0.08f), paint, false);
        plate.transform.SetParent(parent.transform, false);
        plate.transform.localPosition = new Vector3(0f, 2.4f, 0f);
    }

    // ------------------------------------------------------------------ variações de mapa

    static void BuildMapSpecific()
    {
        switch (map.propSet)
        {
            case 0: BuildPlazaDistrict(); break;
            case 1: BuildDocks(); break;
            case 2: BuildIndustrialYard(); break;
        }
    }

    /// <summary>Praça central: memorial, mobiliário urbano, paragem e quiosque.</summary>
    static void BuildPlazaDistrict()
    {
        const float top = 1.25f;

        // memorial de guerra no centro da plataforma, à volta do mastro
        for (int i = 0; i < 4; i++)
        {
            float sx = (i % 2 == 0) ? -1f : 1f;
            float sz = (i < 2) ? -1f : 1f;
            var p = new Vector3(sx * 3.1f, top + 1.7f, sz * 3.1f);
            Box("MemorialPylon", p, new Vector3(0.52f, 3.4f, 0.52f), concreteLight);
            Box("MemorialCap", p + Vector3.up * 1.8f, new Vector3(0.9f, 0.18f, 0.9f), metalDark, false);
            Box("MemorialLamp", p + Vector3.up * 1.95f, new Vector3(0.24f, 0.14f, 0.24f), glassGlow, false);
        }
        Box("MemorialBeamA", new Vector3(0f, top + 3.35f, 3.1f), new Vector3(6.7f, 0.32f, 0.48f), concrete);
        Box("MemorialBeamB", new Vector3(0f, top + 3.35f, -3.1f), new Vector3(6.7f, 0.32f, 0.48f), concrete);
        Box("MemorialBeamC", new Vector3(3.1f, top + 3.35f, 0f), new Vector3(0.48f, 0.32f, 6.7f), concrete);
        Box("MemorialBeamD", new Vector3(-3.1f, top + 3.35f, 0f), new Vector3(0.48f, 0.32f, 6.7f), concrete);
        Box("MemorialPlaque", new Vector3(0f, top + 0.55f, -3.45f), new Vector3(2.3f, 0.85f, 0.12f), metalDark, false);

        // bancos virados para o memorial
        Bench(new Vector3(-5.5f, top, 0f), 90f);
        Bench(new Vector3(5.5f, top, 0f), -90f);
        Bench(new Vector3(0f, top, -5.5f), 0f);
        Bench(new Vector3(0f, top, 5.5f), 180f);

        // canteiros nos quatro eixos da praça
        Planter(new Vector3(9.5f, 0f, 0f), 0f);
        Planter(new Vector3(-9.5f, 0f, 0f), 0f);
        Planter(new Vector3(0f, 0f, 9.5f), 90f);
        Planter(new Vector3(0f, 0f, -9.5f), 90f);

        // iluminação suspensa entre os canteiros
        StringLights(new Vector3(-9.5f, 4.7f, 0f), new Vector3(9.5f, 4.7f, 0f), 0.55f, 9);
        StringLights(new Vector3(0f, 4.7f, -9.5f), new Vector3(0f, 4.7f, 9.5f), 0.55f, 9);

        // paragem de autocarro a norte
        BusShelter(new Vector3(-13.4f, 0f, 19.6f), 0f);

        // quiosque a sul
        Kiosk(new Vector3(9.6f, 0f, -18.6f), 180f);

        // esplanada a nordeste
        ParasolTable(new Vector3(12.2f, 0f, 22.4f));
        Bench(new Vector3(16.4f, 0f, 23.6f), -110f);

        // passadeira de acesso e floreiras junto ao perímetro
        Box("CurbRamp", new Vector3(0f, 0.06f, 17.4f), new Vector3(6.2f, 0.12f, 2.4f), curb, false);
        Planter(new Vector3(-26f, 0f, -2.5f), 90f);
        Planter(new Vector3(26f, 0f, 2.5f), 90f);

        Debug.Log("[FPS] Mapa: " + map.name);
    }

    /// <summary>Estaleiro: cais, água, navio atracado, armazém, gruas e pilhas de contentores.</summary>
    static void BuildDocks()
    {
        var water = Mat.Lit(new Color(0.05f, 0.09f, 0.11f), 0.94f, 0.3f);

        // espelho de água a norte, protegido por um cais baixo
        Box("QuayWater", new Vector3(0f, 0.035f, 32.6f), new Vector3(62f, 0.02f, 2.6f), water, false);
        Box("QuayWall", new Vector3(0f, 0.32f, 31.2f), new Vector3(62f, 0.64f, 0.5f), concreteDark);
        Box("QuayLip", new Vector3(0f, 0.68f, 31.2f), new Vector3(62f, 0.1f, 0.72f), concreteLight, false);

        // boias e amarrações
        for (int i = -3; i <= 3; i++)
        {
            Cylinder("Buoy", new Vector3(i * 8.6f, 0.26f, 32.4f), new Vector3(0.42f, 0.42f, 0.42f), paint);
            Box("BuoyBand", new Vector3(i * 8.6f, 0.26f, 32.4f), new Vector3(0.46f, 0.14f, 0.46f), rust, false);
            Cable(new Vector3(i * 8.6f, 1.02f, 30.2f), new Vector3(i * 8.6f, 0.5f, 33.2f), 0.25f);
        }

        // cais de madeira a norte e a sudoeste
        for (int i = 0; i < 10; i++)
            Box("DeckPlank", new Vector3(-9f + i * 2f, 0.1f, 27f), new Vector3(1.85f, 0.14f, 7.4f), wood, false);
        for (int i = 0; i < 8; i++)
            Box("DeckPlank", new Vector3(-27f, 0.1f, -8f + i * 2f), new Vector3(6.4f, 0.14f, 1.85f), wood, false);
        for (int i = 0; i < 6; i++)
            Box("DeckPlank", new Vector3(-20f + i * 1.9f, 0.1f, 24.5f), new Vector3(1.75f, 0.14f, 3.2f), wood, false);
        for (int i = 0; i < 6; i++)
            Box("DeckPlank", new Vector3(12f + i * 1.9f, 0.1f, 24.5f), new Vector3(1.75f, 0.14f, 3.2f), wood, false);

        // postes de amarração
        for (int i = -2; i <= 2; i++)
        {
            Cylinder("Bollard", new Vector3(i * 7.5f, 0.5f, 30.2f), new Vector3(0.5f, 0.5f, 0.5f), iron);
            Box("BollardCap", new Vector3(i * 7.5f, 1.02f, 30.2f), new Vector3(0.72f, 0.1f, 0.72f), metalDark, false);
        }
        Cylinder("Bollard", new Vector3(-16f, 0.5f, 30.2f), new Vector3(0.5f, 0.5f, 0.5f), iron);
        Cylinder("Bollard", new Vector3(16f, 0.5f, 30.2f), new Vector3(0.5f, 0.5f, 0.5f), iron);

        // navio atracado ao largo do muro norte (silhueta)
        Box("ShipHull", new Vector3(-4f, 6.4f, 41f), new Vector3(32f, 7.6f, 8f), rust);
        var bow = Box("ShipBow", new Vector3(-21f, 6.0f, 41f), new Vector3(8f, 5.6f, 6.4f), rust);
        bow.transform.Rotate(0f, 0f, 18f);
        Box("ShipDeck", new Vector3(-4f, 10.3f, 41f), new Vector3(32.4f, 0.4f, 8.2f), metalDark);
        Box("ShipBridge", new Vector3(-12f, 12.9f, 41f), new Vector3(7f, 5.2f, 5f), metal);
        Box("ShipBridgeGlass", new Vector3(-12f, 13.9f, 43.3f), new Vector3(5.8f, 1.2f, 0.12f), glassCool, false);
        Box("ShipFunnel", new Vector3(-16.5f, 14.4f, 41.2f), new Vector3(1.6f, 3.4f, 1.8f), metalDark);
        for (int i = 0; i < 3; i++)
            Box("ShipContainer", new Vector3(-0.5f + i * 6.4f, 11.9f, 41f), new Vector3(6f, 2.8f, 2.7f),
                i == 1 ? rust : Mat.Lit(new Color(0.18f, 0.28f, 0.34f), 0.3f, 0.5f));
        Box("ShipMast", new Vector3(-4f, 14.1f, 44.4f), new Vector3(0.2f, 7.4f, 0.2f), metal);
        Box("ShipMastLight", new Vector3(-4f, 17.8f, 44.4f), Vector3.one * 0.32f, glassGlow, false);

        // gruas portuárias
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -25f : 25f;
            Cylinder("CraneMast", new Vector3(x, 7f, 25f), new Vector3(0.7f, 7f, 0.7f), metal);
            Box("CraneArm", new Vector3(x, 13.8f, 18.5f), new Vector3(0.55f, 0.55f, 14f), metal);
            Box("CraneCab", new Vector3(x, 12.4f, 23.4f), new Vector3(2.4f, 2.4f, 2.4f), rust);
            Cylinder("CraneCable", new Vector3(x, 11.4f, 11.6f), new Vector3(0.06f, 3.2f, 0.06f), cableMat);
            Box("CraneHook", new Vector3(x, 9.7f, 11.6f), new Vector3(0.4f, 0.4f, 0.4f), iron, false);
            Box("CraneFoot", new Vector3(x, 0.4f, 25f), new Vector3(3.2f, 0.8f, 3.2f), concreteDark);
        }

        // armazém aberto a poente, encostado ao alinhamento dos prédios
        BuildDockShed(new Vector3(-26.5f, 0f, 9f));

        // pilhas de contentores a criar corredores
        ContainerStack(new Vector3(-27f, 0f, 24f), 90f, 2);
        ContainerStack(new Vector3(27f, 0f, 23f), 90f, 2);
        ContainerStack(new Vector3(-27f, 0f, -25f), 0f, 2);
        ContainerStack(new Vector3(25f, 0f, -26f), 0f, 1);

        // tanques de combustível e pilhas de caixas
        for (int i = 0; i < 2; i++)
            Cylinder("FuelTank", new Vector3(-17f + i * 8f, 1.4f, -27f), new Vector3(3.6f, 1.4f, 3.6f), rust);

        for (int i = 0; i < 7; i++)
        {
            float a = (i * 51f + 12f) * Mathf.Deg2Rad;
            var p = new Vector3(Mathf.Cos(a) * 23f, 0f, Mathf.Sin(a) * 23f);
            Crate(p, -a * Mathf.Rad2Deg, Random.Range(0.85f, 1.15f));
            if (i % 3 == 0) Crate(p + new Vector3(0.8f, 1.15f, 0.2f), Random.Range(0f, 90f), 0.8f);
        }

        // caixas de peixe e redes junto ao cais
        for (int i = 0; i < 4; i++)
        {
            Crate(new Vector3(13.5f + i * 1.35f, 0f, 29.2f), 8f + i * 4f, 0.7f);
            Crate(new Vector3(-14.5f - i * 1.35f, 0f, 29.2f), -8f - i * 3f, 0.7f);
        }
        for (int i = 0; i < 3; i++)
        {
            var net = Box("FishingNet", new Vector3(15f + i * 1.8f, 0.06f, 27.9f), new Vector3(1.9f, 0.05f, 1.6f), tarp, false);
            net.transform.Rotate(0f, 20f + i * 15f, 0f);
            var net2 = Box("FishingNet", new Vector3(-16f - i * 1.8f, 0.06f, 27.9f), new Vector3(1.9f, 0.05f, 1.6f), tarp, false);
            net2.transform.Rotate(0f, -20f - i * 15f, 0f);
        }

        // paletes e sacos de areia na doca
        for (int i = 0; i < 5; i++)
            Box("Pallet", new Vector3(13f + i * 1.6f, 0.12f, -24f), new Vector3(1.35f, 0.14f, 1.35f), wood, false);
        Sandbag(new Vector3(-13f, 0f, 16f), 20f);
        Sandbag(new Vector3(16f, 0f, 12f), -35f);

        // torres de iluminação do cais
        FloodMast(new Vector3(-16f, 0f, 31.2f), 180f, 8.6f, new Color(0.72f, 0.85f, 1f), 6.2f, 26f);
        FloodMast(new Vector3(16f, 0f, 31.2f), 180f, 8.6f, new Color(0.72f, 0.85f, 1f), 6.2f, 26f);

        // poças grandes de água do rio
        Box("DockWater", new Vector3(-27f, 0.055f, 20f), new Vector3(9f, 0.02f, 12f), water, false);
        Box("DockWater", new Vector3(-24f, 0.055f, -18f), new Vector3(11f, 0.02f, 8f), water, false);

        Debug.Log("[FPS] Mapa: " + map.name);
    }

    static void BuildDockShed(Vector3 feet)
    {
        // armazém de três paredes, telhado e interior com carga
        Box("ShedBack", feet + new Vector3(0f, 2.4f, 4f), new Vector3(8f, 4.8f, 0.4f), concrete);
        Box("ShedWest", feet + new Vector3(-4f, 2.4f, 0f), new Vector3(0.4f, 4.8f, 8f), concrete);
        Box("ShedEastTop", feet + new Vector3(4f, 3.8f, 0f), new Vector3(0.4f, 2f, 8f), concrete);
        Box("ShedRoof", feet + new Vector3(0f, 4.95f, 0f), new Vector3(8.6f, 0.25f, 8.6f), metalDark);
        Box("ShedRoofLip", feet + new Vector3(0f, 4.75f, -4.35f), new Vector3(8.8f, 0.22f, 0.5f), rust, false);

        // interior: bancada, caixas e um ponto de luz
        Box("ShedBench", feet + new Vector3(-2.4f, 0.55f, 2.6f), new Vector3(2.6f, 1.1f, 0.9f), wood);
        Crate(feet + new Vector3(1.6f, 0f, 2.4f), 12f, 0.95f);
        Crate(feet + new Vector3(2.4f, 0f, 1.4f), -22f, 0.8f);
        Crate(feet + new Vector3(1.4f, 0f, -1.6f), 30f, 1.05f);
        Barrel(feet + new Vector3(-1.8f, 0f, -1.8f));

        var lightGO = new GameObject("ShedLight");
        lightGO.transform.SetParent(root, false);
        lightGO.transform.position = feet + new Vector3(0f, 3.9f, 0.5f);
        var l = lightGO.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 11f;
        l.intensity = 2.6f;
        l.color = new Color(1f, 0.8f, 0.55f);
        l.shadows = LightShadows.None;
    }

    /// <summary>Pátio industrial: linha férrea, catwalk, ponte de tubagens, depósitos e máquinas.</summary>
    static void BuildIndustrialYard()
    {
        // linha férrea a sul
        RailTrack(0f, -31.5f, 60f);
        // condutas elevadas a norte
        for (int k = 0; k < 3; k++)
        {
            float y = 2.8f + k * 0.95f;
            Box("PipeRack", new Vector3(0f, y, 30f), new Vector3(28f, 0.42f, 0.42f), metal);
            for (int i = -2; i <= 2; i++)
                Box("PipeSupport", new Vector3(i * 7f, y * 0.5f, 30f), new Vector3(0.4f, y, 0.4f), metalDark);
        }
        var longPipe = Cylinder("Pipe", new Vector3(0f, 3.3f, 29f), new Vector3(0.36f, 14f, 0.36f), rust);
        longPipe.transform.Rotate(0f, 0f, 90f);
        var longPipe2 = Cylinder("Pipe", new Vector3(0f, 4.25f, 29f), new Vector3(0.28f, 14f, 0.28f), metalDark);
        longPipe2.transform.Rotate(0f, 0f, 90f);

        // depósitos cilíndricos
        for (int i = 0; i < 3; i++)
        {
            float x = -26f + i * 5f;
            Cylinder("Silo", new Vector3(x, 3.4f, 26f), new Vector3(3.4f, 3.4f, 3.4f), rust);
            Cylinder("SiloTop", new Vector3(x, 6.9f, 26f), new Vector3(3.5f, 0.12f, 3.5f), metal);
            Box("SiloRail", new Vector3(x, 7.6f, 26f), new Vector3(0.12f, 1.2f, 0.12f), metalDark, false);
        }

        // tapete rolante a sul
        Box("Conveyor", new Vector3(0f, 1.15f, -27f), new Vector3(20f, 0.45f, 2.6f), metalDark);
        for (int i = -4; i <= 4; i++)
        {
            Box("ConveyorLeg", new Vector3(i * 2.3f, 0.55f, -27f), new Vector3(0.28f, 1.1f, 0.28f), metal);
            var roller = Cylinder("Roller", new Vector3(i * 2.1f, 1.42f, -27f), new Vector3(0.28f, 1.1f, 0.28f), iron);
            roller.transform.Rotate(0f, 0f, 90f);
        }

        // vedações metálicas e paletes
        for (int i = 0; i < 6; i++)
        {
            float x = -22f + i * 9f;
            Box("Fence", new Vector3(x, 1.1f, -18f), new Vector3(8f, 2.2f, 0.08f), metalDark);
            Box("FencePost", new Vector3(x - 4.1f, 1.2f, -18f), new Vector3(0.16f, 2.4f, 0.16f), metal, false);
        }

        for (int i = 0; i < 6; i++)
            Box("Pallet", new Vector3(18f, 0.12f + i * 0.16f, -22f + i * 0.1f), new Vector3(1.4f, 0.14f, 1.4f), wood, false);

        for (int i = 0; i < 4; i++)
        {
            float a = (i * 88f + 30f) * Mathf.Deg2Rad;
            Barrel(new Vector3(Mathf.Cos(a) * 19f, 0f, Mathf.Sin(a) * 19f));
        }

        Sandbag(new Vector3(-12f, 0f, -12f), 8f);
        Sandbag(new Vector3(12f, 0f, 12f), -20f);

        // passadiço elevado no edifício leste, com escadas de acesso
        Catwalk();

        // ponte de tubagens entre os dois edifícios a norte
        BuildPipeBridge(6.8f);

        // máquinas e carga
        Forklift(new Vector3(7.5f, 0f, -18.5f), 18f);
        Trailer(new Vector3(-12.5f, 0f, 27f), 90f);
        Generator(new Vector3(-29f, 0f, 15f), 90f);

        for (int i = 0; i < 4; i++)
        {
            Barrel(new Vector3(22f, 0f, 20f + i * 1.2f));
            Crate(new Vector3(24.5f, 0f, 19.5f + i * 1.1f), 15f + i * 8f, 0.75f);
        }
        Tires(new Vector3(-8f, 0f, 22f));
        Pallet(new Vector3(2.5f, 0f, -23f), 12f);
        Pallet(new Vector3(2.5f, 1.14f, -23f), -18f);

        // faixas de perigo no tapete rolante
        for (int i = -3; i <= 3; i++)
            Box("Hazard", new Vector3(i * 2.2f, 1.41f, -25.7f), new Vector3(0.9f, 0.03f, 0.5f),
                Mat.Lit(new Color(0.9f, 0.62f, 0.12f), 0.25f, 0f), false);

        // torres de iluminação do pátio
        FloodMast(new Vector3(-20f, 0f, 31f), 180f, 8.2f, new Color(1f, 0.82f, 0.6f), 6.4f, 26f);
        FloodMast(new Vector3(20f, 0f, 31f), 180f, 8.2f, new Color(1f, 0.82f, 0.6f), 6.4f, 26f);

        Debug.Log("[FPS] Mapa: " + map.name);
    }

    static void RailTrack(float x, float z, float length)
    {
        for (int i = 0; i < Mathf.FloorToInt(length / 1.7f); i++)
        {
            float px = x - length * 0.5f + 0.85f + i * 1.7f;
            Box("Sleeper", new Vector3(px, 0.07f, z), new Vector3(0.35f, 0.12f, 2.7f), wood, false);
        }
        Box("Rail", new Vector3(x, 0.14f, z - 0.72f), new Vector3(length, 0.12f, 0.12f), iron, false);
        Box("Rail", new Vector3(x, 0.14f, z + 0.72f), new Vector3(length, 0.12f, 0.12f), iron, false);
        Box("RailBed", new Vector3(x, 0.03f, z), new Vector3(length, 0.05f, 3.2f), asphaltWorn, false);
    }

    static void Catwalk()
    {
        const float deckY = 4.55f;
        const float x = 10.15f;

        Box("CatwalkDeck", new Vector3(x, deckY, -7.6f), new Vector3(1.85f, 0.2f, 9.4f), metal);
        for (int i = 0; i < 4; i++)
        {
            float z = -12f + i * 3f;
            Box("CatwalkPost", new Vector3(x, deckY * 0.5f, z), new Vector3(0.18f, deckY, 0.18f), metalDark);
        }

        // guardas
        Box("CatwalkRail", new Vector3(x - 0.92f, deckY + 1.05f, -7.6f), new Vector3(0.08f, 0.1f, 9.4f), metal, false);
        Box("CatwalkRail", new Vector3(x + 0.92f, deckY + 1.05f, -7.6f), new Vector3(0.08f, 0.1f, 9.4f), metal, false);
        for (int i = 0; i < 7; i++)
        {
            float z = -12f + i * 1.5f;
            Box("CatwalkBar", new Vector3(x - 0.92f, deckY + 0.55f, z), new Vector3(0.08f, 1.1f, 0.08f), metalDark, false);
            Box("CatwalkBar", new Vector3(x + 0.92f, deckY + 0.55f, z), new Vector3(0.08f, 1.1f, 0.08f), metalDark, false);
        }

        // escadas para o piso (degraus de 0,4 m, dentro do stepOffset do jogador)
        for (int i = 0; i < 11; i++)
        {
            float y = deckY - 0.2f - i * 0.4f;
            float z = -2.7f + i * 0.4f;
            Box("CatwalkStep", new Vector3(x, Mathf.Max(0.12f, y), z), new Vector3(1.85f, 0.2f, 0.44f), metalDark);
        }
        Box("CatwalkSupport", new Vector3(x, 1.1f, 1.7f), new Vector3(1.85f, 0.2f, 1.9f), metalDark);
    }

    static void BuildPipeBridge(float y)
    {
        for (int i = 0; i < 3; i++)
        {
            var pipe = Cylinder("BridgePipe", new Vector3(0f, y + i * 0.42f, 10f + i * 0.16f),
                new Vector3(0.3f, 10f, 0.3f), i == 1 ? rust : metal);
            pipe.transform.Rotate(0f, 0f, 90f);
        }
        Box("BridgeValve", new Vector3(-3.2f, y + 0.42f, 10.2f), new Vector3(0.55f, 1.0f, 0.55f), metalDark, false);
        Box("BridgeValveWheel", new Vector3(-3.2f, y + 1.0f, 10.2f), new Vector3(0.9f, 0.1f, 0.9f), iron, false);

        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -9.4f : 9.4f;
            Box("BridgeSupport", new Vector3(x, y * 0.5f, 10f), new Vector3(0.35f, y, 0.35f), metalDark);
        }
    }

    static void Forklift(Vector3 feet, float yaw)
    {
        var parent = new GameObject("Forklift");
        parent.transform.SetParent(root, false);
        parent.transform.position = feet;
        parent.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        var body = Box("ForkliftBody", feet + Vector3.up * 0.75f, new Vector3(2.2f, 1.1f, 1.5f),
            Mat.Lit(new Color(0.85f, 0.62f, 0.12f), 0.3f, 0.4f));
        body.transform.SetParent(parent.transform, true);
        var seat = Box("ForkliftSeat", feet + Vector3.up * 1.42f, new Vector3(0.7f, 0.35f, 0.6f), metalDark);
        seat.transform.SetParent(parent.transform, true);
        Box("ForkliftGuard", feet + Vector3.up * 2.15f, new Vector3(1.8f, 0.12f, 1.5f), metal);
        for (int i = 0; i < 2; i++)
            Box("ForkliftGuardPost", feet + new Vector3(i == 0 ? -0.8f : 0.8f, 1.8f, 0.6f), new Vector3(0.12f, 0.9f, 0.12f), metalDark, false);

        // mastro e forquilhas
        Box("ForkliftMast", feet + new Vector3(1.2f, 1.5f, 0f), new Vector3(0.25f, 2.9f, 0.25f), metalDark);
        Box("ForkliftFork", feet + new Vector3(2.05f, 0.35f, -0.35f), new Vector3(1.6f, 0.12f, 0.22f), iron);
        Box("ForkliftFork", feet + new Vector3(2.05f, 0.35f, 0.35f), new Vector3(1.6f, 0.12f, 0.22f), iron);

        for (int i = 0; i < 4; i++)
        {
            float sx = (i % 2 == 0) ? -0.8f : 0.8f;
            float sz = (i < 2) ? -0.65f : 0.65f;
            var wheel = Cylinder("ForkliftWheel", feet + new Vector3(sx, 0.4f, sz), new Vector3(0.8f, 0.18f, 0.8f), rubber);
            wheel.transform.SetParent(parent.transform, true);
            wheel.transform.Rotate(90f, 0f, 0f);
        }
    }

    static void Trailer(Vector3 feet, float yaw)
    {
        var parent = new GameObject("Trailer");
        parent.transform.SetParent(root, false);
        parent.transform.position = feet;
        parent.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        var box = Box("TrailerBox", feet + Vector3.up * 1.8f, new Vector3(2.6f, 2.8f, 8.5f),
            Mat.Lit(new Color(0.32f, 0.34f, 0.36f), 0.3f, 0.3f));
        box.transform.SetParent(parent.transform, true);
        var cover = Box("TrailerTarp", feet + Vector3.up * 3.25f, new Vector3(2.65f, 0.12f, 8.55f), tarp);
        cover.transform.SetParent(parent.transform, true);

        for (int i = 0; i < 4; i++)
        {
            float sz = -3f + (i / 2) * 6f;
            float sx = (i % 2 == 0) ? -1.2f : 1.2f;
            var wheel = Cylinder("TrailerWheel", feet + new Vector3(sx, 0.52f, sz), new Vector3(0.95f, 0.22f, 0.95f), rubber);
            wheel.transform.SetParent(parent.transform, true);
            wheel.transform.Rotate(0f, 0f, 90f);
        }
        Box("TrailerLeg", feet + new Vector3(0f, 0.45f, -3.9f), new Vector3(0.18f, 0.9f, 0.18f), metalDark, false);
    }

    static void Generator(Vector3 feet, float yaw)
    {
        var parent = new GameObject("Generator");
        parent.transform.SetParent(root, false);
        parent.transform.position = feet;
        parent.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        var body = Box("GeneratorBody", feet + Vector3.up * 1.0f, new Vector3(2.7f, 1.8f, 1.8f), metalDark);
        body.transform.SetParent(parent.transform, true);
        Box("GeneratorVent", feet + Vector3.up * 1.05f, new Vector3(0.9f, 1.2f, 1.85f), metal);
        Box("GeneratorPanel", feet + Vector3.up * 1.35f, new Vector3(1.0f, 0.7f, 1.9f), paint, false);
        Cylinder("GeneratorExhaust", feet + Vector3.up * 2.35f, new Vector3(0.18f, 0.7f, 0.18f), iron);
        Box("GeneratorSkid", feet + Vector3.up * 0.12f, new Vector3(3.1f, 0.24f, 2.2f), metal, false);

        for (int i = 0; i < 4; i++)
            Box("GeneratorFin", feet + new Vector3(-1.15f, 0.55f + i * 0.22f, 0f), new Vector3(0.08f, 0.1f, 1.7f), metal, false);
    }

    // ------------------------------------------------------------------ helpers de mobiliário

    static void Bench(Vector3 feet, float yaw)
    {
        var parent = new GameObject("Bench");
        parent.transform.SetParent(root, false);
        parent.transform.position = feet;
        parent.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        for (int i = 0; i < 3; i++)
        {
            var slat = Box("BenchSeat", Vector3.zero, new Vector3(1.9f, 0.09f, 0.17f), wood, false);
            slat.transform.SetParent(parent.transform, false);
            slat.transform.localPosition = new Vector3(0f, 0.46f, -0.22f + i * 0.22f);
        }
        for (int i = 0; i < 3; i++)
        {
            var back = Box("BenchBack", Vector3.zero, new Vector3(1.9f, 0.16f, 0.08f), wood, false);
            back.transform.SetParent(parent.transform, false);
            back.transform.localPosition = new Vector3(0f, 0.72f + i * 0.18f, -0.36f);
            back.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
        }
        for (int i = 0; i < 2; i++)
        {
            var leg = Box("BenchLeg", Vector3.zero, new Vector3(0.08f, 0.46f, 0.52f), metalDark, false);
            leg.transform.SetParent(parent.transform, false);
            leg.transform.localPosition = new Vector3(i == 0 ? -0.78f : 0.78f, 0.23f, 0f);
        }
    }

    static void Planter(Vector3 feet, float yaw)
    {
        var body = Box("Planter", feet + Vector3.up * 0.45f, new Vector3(2.4f, 0.9f, 1.0f), concrete);
        body.transform.Rotate(0f, yaw, 0f);
        var soil = Box("PlanterSoil", feet + Vector3.up * 0.92f, new Vector3(2.1f, 0.06f, 0.75f),
            Mat.Lit(new Color(0.1f, 0.08f, 0.06f), 0.1f, 0f), false);
        soil.transform.Rotate(0f, yaw, 0f);

        for (int i = 0; i < 4; i++)
        {
            var bush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bush.name = "PlanterBush";
            bush.transform.SetParent(root, false);
            Vector3 local = new Vector3(-0.75f + i * 0.5f, 1.05f, Random.Range(-0.15f, 0.15f));
            bush.transform.position = feet + Quaternion.Euler(0f, yaw, 0f) * local;
            bush.transform.localScale = new Vector3(0.55f, Random.Range(0.4f, 0.62f), 0.55f);
            bush.GetComponent<Renderer>().sharedMaterial = foliage;
            Object.Destroy(bush.GetComponent<Collider>());
        }
    }

    static void StringLights(Vector3 a, Vector3 b, float sag, int bulbs)
    {
        Cable(a, b, sag);
        var bulbMat = Mat.Glow(new Color(1f, 0.78f, 0.45f));
        for (int i = 1; i < bulbs; i++)
        {
            float t = i / (float)bulbs;
            Vector3 p = Vector3.Lerp(a, b, t);
            p.y -= Mathf.Sin(t * Mathf.PI) * sag;
            var bulb = Box("Bulb", p + Vector3.down * 0.12f, Vector3.one * 0.1f, bulbMat, false);
            bulb.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    static void BusShelter(Vector3 feet, float yaw)
    {
        Box("ShelterRoof", feet + new Vector3(0f, 2.7f, 0f), new Vector3(4.6f, 0.16f, 2.0f), metalDark);
        Box("ShelterBack", feet + new Vector3(0f, 1.35f, 0.9f), new Vector3(4.4f, 2.3f, 0.07f), glassDark, false);
        Box("ShelterSide", feet + new Vector3(-2.2f, 1.35f, 0f), new Vector3(0.07f, 2.3f, 1.8f), glassDark, false);
        Box("ShelterSide", feet + new Vector3(2.2f, 1.35f, 0f), new Vector3(0.07f, 2.3f, 1.8f), glassDark, false);
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0) ? -2.15f : 2.15f;
            float z = (i < 2) ? -0.85f : 0.85f;
            Box("ShelterPost", feet + new Vector3(x, 1.35f, z), new Vector3(0.1f, 2.7f, 0.1f), metal);
        }
        Box("ShelterSign", feet + new Vector3(0f, 2.96f, -0.6f), new Vector3(1.4f, 0.34f, 0.08f), paint, false);
        Bench(feet + new Vector3(0f, 0f, 0.35f), 180f);

        var strip = Box("ShelterLight", feet + new Vector3(0f, 2.58f, -0.2f), new Vector3(3.6f, 0.06f, 0.12f), glassGlow, false);
        strip.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static void Kiosk(Vector3 feet, float yaw)
    {
        Box("KioskCounter", feet + new Vector3(0f, 0.55f, 0f), new Vector3(3.4f, 1.1f, 1.1f), wood);
        Box("KioskTop", feet + new Vector3(0f, 1.13f, 0f), new Vector3(3.6f, 0.08f, 1.3f), metalDark, false);
        Box("KioskBack", feet + new Vector3(0f, 1.7f, 1.5f), new Vector3(3.6f, 3.4f, 0.2f), concreteDark);
        Box("KioskSide", feet + new Vector3(-1.8f, 1.7f, 0.2f), new Vector3(0.18f, 3.4f, 2.8f), concreteDark);
        Box("KioskSide", feet + new Vector3(1.8f, 1.7f, 0.2f), new Vector3(0.18f, 3.4f, 2.8f), concreteDark);
        var canopy = Box("KioskCanopy", feet + new Vector3(0f, 3.0f, -0.75f), new Vector3(4.2f, 0.12f, 2.6f), tarp, false);
        canopy.transform.Rotate(-8f, 0f, 0f);
        Box("KioskSign", feet + new Vector3(0f, 3.45f, 1.4f), new Vector3(2.4f, 0.7f, 0.12f), paint, false);

        Crate(feet + new Vector3(2.6f, 0f, -0.6f), 20f, 0.75f);
        Barrel(feet + new Vector3(-2.6f, 0f, -0.7f));
        Bench(feet + new Vector3(0f, 0f, -2.3f), 0f);

        var light = Box("KioskLamp", feet + new Vector3(0f, 2.86f, -0.3f), new Vector3(2.8f, 0.06f, 0.14f), glassGlow, false);
        light.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static void ParasolTable(Vector3 feet)
    {
        Cylinder("ParasolPole", feet + Vector3.up * 1.35f, new Vector3(0.09f, 1.35f, 0.09f), metal);
        var canopy = Cylinder("Parasol", feet + Vector3.up * 2.62f, new Vector3(3.0f, 0.1f, 3.0f), tarp);
        canopy.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Box("TableTop", feet + Vector3.up * 0.78f, new Vector3(1.3f, 0.08f, 1.3f), wood, false);
        Cylinder("TableLeg", feet + Vector3.up * 0.39f, new Vector3(0.12f, 0.39f, 0.12f), metalDark);

        for (int i = 0; i < 3; i++)
        {
            float a = (i * 120f + 30f) * Mathf.Deg2Rad;
            var p = feet + new Vector3(Mathf.Cos(a) * 1.35f, 0f, Mathf.Sin(a) * 1.35f);
            Cylinder("StoolLeg", p + Vector3.up * 0.35f, new Vector3(0.08f, 0.35f, 0.08f), metalDark);
            Cylinder("StoolSeat", p + Vector3.up * 0.72f, new Vector3(0.55f, 0.06f, 0.55f), wood);
        }
    }

    static void FloodMast(Vector3 feet, float yaw, float height, Color color, float intensity, float range)
    {
        Cylinder("FloodPole", feet + Vector3.up * (height * 0.5f), new Vector3(0.24f, height * 0.5f, 0.24f), metal);
        Box("FloodCross", feet + Vector3.up * height, new Vector3(1.9f, 0.16f, 0.16f), metalDark);

        for (int i = -1; i <= 1; i++)
        {
            var head = Box("FloodHead", feet + Vector3.up * (height - 0.15f) + new Vector3(i * 0.75f, 0f, 0.18f),
                new Vector3(0.55f, 0.34f, 0.26f), metalDark, false);
            head.transform.Rotate(18f, 0f, 0f);
            var lens = Box("FloodLens", feet + Vector3.up * (height - 0.2f) + new Vector3(i * 0.75f, 0f, 0.32f),
                new Vector3(0.42f, 0.24f, 0.05f), Mat.Glow(color), false);
            lens.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        var lightGO = new GameObject("FloodLight");
        lightGO.transform.SetParent(root, false);
        lightGO.transform.position = feet + Vector3.up * (height - 0.3f);
        lightGO.transform.rotation = Quaternion.Euler(24f, yaw, 0f);
        var l = lightGO.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }

    static void ContainerStack(Vector3 feet, float yaw, int layers)
    {
        for (int i = 0; i < layers; i++)
        {
            float y = 1.35f + i * 2.72f;
            Material mat = (i % 2 == 0) ? Mat.Lit(new Color(0.16f, 0.27f, 0.35f), 0.28f, 0.5f) : rust;
            var body = Box("CargoContainer", feet + new Vector3(0f, y, 0f), new Vector3(6f, 2.6f, 2.6f), mat);
            body.transform.Rotate(0f, yaw + (i % 2 == 0 ? 0f : 3f), 0f);
            var top = Box("ContainerRibTop", feet + new Vector3(0f, y + 1.34f, 0f), new Vector3(5.8f, 0.12f, 2.4f), metal, false);
            top.transform.Rotate(0f, yaw, 0f);
            for (int r = -2; r <= 2; r++)
            {
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * new Vector3(r * 1.2f, 0f, 1.32f);
                var rib = Box("ContainerRib", feet + dir + new Vector3(0f, y, 0f), new Vector3(0.14f, 2.5f, 0.08f), metalDark, false);
                rib.transform.Rotate(0f, yaw, 0f);
            }
        }
    }

    // ------------------------------------------------------------------ primitivas

    static GameObject Box(string name, Vector3 center, Vector3 size, Material mat, bool collide = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        if (!collide)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
        }
        go.transform.SetParent(root, false);
        go.transform.position = center;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static GameObject BoxRot(string name, Vector3 center, Vector3 size, Vector3 euler, Material mat, bool collide = true)
    {
        var go = Box(name, center, size, mat, collide);
        go.transform.rotation = Quaternion.Euler(euler);
        return go;
    }

    static GameObject Cylinder(string name, Vector3 center, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(root, false);
        go.transform.position = center;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }
}

/// <summary>Luz de fogo que cintila (barris a arder).</summary>
public class FireFlicker : MonoBehaviour
{
    public Light lightSource;
    public Transform flame;

    float seed;
    Vector3 flameBase;

    void Awake()
    {
        seed = Random.Range(0f, 50f);
        if (flame != null) flameBase = flame.localScale;
    }

    void Update()
    {
        float n = Mathf.PerlinNoise(seed + Time.time * 6.5f, 0.37f);

        if (lightSource != null)
        {
            lightSource.intensity = 2.4f + n * 2.4f;
            lightSource.range = 9.5f + n * 3.5f;
        }

        if (flame != null)
        {
            float s = 0.82f + n * 0.4f;
            flame.localScale = new Vector3(flameBase.x * s, flameBase.y * (0.85f + n * 0.5f), flameBase.z * s);
            flame.Rotate(0f, 55f * Time.deltaTime, 0f);
        }
    }
}
