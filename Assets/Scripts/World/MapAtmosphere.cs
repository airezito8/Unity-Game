using UnityEngine;

/// <summary>
/// Atmosfera de cada mapa: chuva fina no estaleiro e brasas/sujidade a flutuar
/// no pátio industrial. Partículas geradas por código, sem assets.
/// </summary>
public static class MapAtmosphere
{
    public static void Build(int propSet)
    {
        if (propSet != 1 && propSet != 2) return;

        var parent = new GameObject("Atmosphere").transform;

        if (propSet == 1) Rain(parent);
        else Embers(parent);
    }

    static Material ParticleMat(Color c)
    {
        Shader sh = Shader.Find("Particles/Standard Unlit");
        if (sh == null) sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
        if (sh == null) sh = Shader.Find("Sprites/Default");

        var m = new Material(sh);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        return m;
    }

    static ParticleSystem NewSystem(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.AddComponent<ParticleSystem>();
    }

    /// <summary>Chuva fina e inclinada sobre todo o recinto.</summary>
    static void Rain(Transform parent)
    {
        var ps = NewSystem("Rain", parent);
        ps.transform.position = new Vector3(0f, 27f, 0f);
        ps.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        var main = ps.main;
        main.startLifetime = 1.7f;
        main.startSpeed = 24f;
        main.startSize = 0.05f;
        main.startColor = new Color(0.74f, 0.86f, 1f, 0.45f);
        main.maxParticles = 9000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.5f;

        var emission = ps.emission;
        emission.rateOverTime = 1900f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(76f, 1f, 76f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-1.6f, 1.6f);
        vel.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);

        var rend = ps.GetComponent<ParticleSystemRenderer>();
        rend.material = ParticleMat(new Color(0.8f, 0.9f, 1f, 0.55f));
        rend.renderMode = ParticleSystemRenderMode.Stretch;
        rend.velocityScale = 0.02f;
        rend.lengthScale = 3.4f;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;

        ps.Play();
    }

    /// <summary>Brasas e poeira a subir devagar, com luz quente ténue.</summary>
    static void Embers(Transform parent)
    {
        var ps = NewSystem("Embers", parent);
        ps.transform.position = new Vector3(0f, 1.4f, 0f);

        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.065f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.45f, 0.1f, 0.85f),
            new Color(1f, 0.78f, 0.32f, 0.6f));
        main.maxParticles = 800;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = -0.015f;

        var emission = ps.emission;
        emission.rateOverTime = 40f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(48f, 5f, 48f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.y = new ParticleSystem.MinMaxCurve(0.25f, 0.85f);
        vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);

        var rend = ps.GetComponent<ParticleSystemRenderer>();
        rend.material = ParticleMat(new Color(1f, 0.55f, 0.18f, 0.9f));
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;

        // brilho quente de fundo para o pátio
        var glowGO = new GameObject("YardGlow");
        glowGO.transform.SetParent(parent, false);
        glowGO.transform.position = new Vector3(0f, 9f, 0f);
        var glow = glowGO.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.52f, 0.22f);
        glow.intensity = 0.55f;
        glow.range = 60f;
        glow.shadows = LightShadows.None;

        ps.Play();
    }
}
