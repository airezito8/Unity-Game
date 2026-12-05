using System.Collections.Generic;
using UnityEngine;

/// <summary>Tracers, impactos, sangue, decais e clarão do cano (todos baratos, sem assets).</summary>
[DefaultExecutionOrder(-40)]
public class Effects : MonoBehaviour
{
    public static Effects I;

    Material tracerMat;
    Material sparkMat;
    Material bloodMat;
    Material flashMat;
    Material decalMat;
    Material smokeMat;

    Light flashLight;
    float flashTimer;

    readonly List<GameObject> decals = new List<GameObject>();

    void Awake()
    {
        I = this;

        tracerMat = Mat.Unlit(Color.white);
        sparkMat = Mat.Glow(new Color(1f, 0.75f, 0.3f));
        bloodMat = Mat.Glow(new Color(0.7f, 0.06f, 0.06f));
        flashMat = Mat.Glow(new Color(1f, 0.85f, 0.45f));
        smokeMat = Mat.Unlit(new Color(0.7f, 0.7f, 0.7f, 0.35f));
        decalMat = Mat.Unlit(new Color(0.02f, 0.02f, 0.02f, 0.85f));

        var lightGO = new GameObject("MuzzleLight");
        lightGO.transform.SetParent(transform, false);
        flashLight = lightGO.AddComponent<Light>();
        flashLight.type = LightType.Point;
        flashLight.range = 12f;
        flashLight.color = new Color(1f, 0.82f, 0.5f);
        flashLight.intensity = 0f;
        flashLight.enabled = false;
        flashLight.shadows = LightShadows.None;
    }

    void Update()
    {
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f) flashLight.enabled = false;
        }
    }

    public void Tracer(Vector3 from, Vector3 to, Color color, float width = 0.035f)
    {
        var go = new GameObject("Tracer");
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = tracerMat;
        lr.positionCount = 2;
        lr.SetPosition(0, from);
        lr.SetPosition(1, to);
        lr.startWidth = width;
        lr.endWidth = width * 0.35f;
        lr.useWorldSpace = true;
        lr.numCapVertices = 0;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.startColor = color;
        lr.endColor = new Color(color.r, color.g, color.b, 0.15f);
        go.AddComponent<LineFader>().life = 0.07f;
    }

    public void Impact(Vector3 point, Vector3 normal, bool blood)
    {
        if (!blood)
        {
            SpawnDecal(point + normal * 0.012f, normal);
        }

        int count = blood ? 7 : 5;
        for (int i = 0; i < count; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = blood ? "Blood" : "Spark";
            go.transform.position = point;
            go.transform.localScale = Vector3.one * Random.Range(0.018f, 0.05f);
            go.transform.rotation = Random.rotation;
            go.GetComponent<Renderer>().sharedMaterial = blood ? bloodMat : sparkMat;
            var mover = go.AddComponent<SparkMover>();
            Vector3 dir = (normal + Random.insideUnitSphere * 0.85f).normalized;
            mover.vel = dir * Random.Range(1.5f, 6.5f);
            mover.life = Random.Range(0.18f, 0.42f);
        }
    }

    /// <summary>Faíscas rápidas sem decal (usado por coletáveis e explosões).</summary>
    public void SparkBurst(Vector3 position, int count, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = "Spark";
            go.transform.position = position;
            go.transform.localScale = Vector3.one * Random.Range(0.02f, 0.05f);
            go.transform.rotation = Random.rotation;
            go.GetComponent<Renderer>().sharedMaterial = sparkMat;
            var mover = go.AddComponent<SparkMover>();
            mover.vel = Random.onUnitSphere * Random.Range(speed * 0.35f, speed) + Vector3.up * 1.6f;
            mover.life = Random.Range(0.2f, 0.45f);
        }
    }

    /// <summary>Explosão: núcleo luminoso, fumaça, faíscas, decal queimado e clarão.</summary>
    public void Explosion(Vector3 position)
    {
        for (int i = 0; i < 4; i++)
            Smoke(position + Random.insideUnitSphere * 0.7f, Random.onUnitSphere);

        SparkBurst(position, 24, 9f);

        Vector3 scorch = position + Vector3.down * 0.9f + Random.insideUnitSphere * 0.3f;
        scorch.y = position.y - 0.94f;
        SpawnDecal(scorch, Vector3.up);

        var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(core.GetComponent<Collider>());
        core.name = "ExplosionCore";
        core.transform.position = position;
        core.transform.localScale = Vector3.one * 0.8f;
        var rend = core.GetComponent<Renderer>();
        rend.sharedMaterial = flashMat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        core.AddComponent<ExplosionFlash>().life = 0.26f;

        flashLight.transform.position = position + Vector3.up * 0.5f;
        flashLight.range = 22f;
        flashLight.intensity = 8f;
        flashLight.enabled = true;
        flashTimer = 0.18f;
    }

    public void MuzzleFlash(Vector3 position, Vector3 direction, float scale = 1f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(go.GetComponent<Collider>());
        go.name = "MuzzleFlash";
        go.transform.position = position + direction * 0.07f;
        go.transform.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        go.transform.localScale = Vector3.one * Random.Range(0.16f, 0.26f) * scale;
        var rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = flashMat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(go, 0.045f);

        flashLight.transform.position = position + direction * 0.35f;
        flashLight.range = 12f;
        flashLight.intensity = 3.5f * scale;
        flashLight.enabled = true;
        flashTimer = 0.045f;
    }

    public void Smoke(Vector3 position, Vector3 normal)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(go.GetComponent<Collider>());
        go.transform.position = position + normal * 0.02f;
        go.transform.rotation = Quaternion.LookRotation(normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        go.transform.localScale = Vector3.one * Random.Range(0.25f, 0.5f);
        var rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = smokeMat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.AddComponent<SparkMover>().life = 0.45f;
    }

    void SpawnDecal(Vector3 position, Vector3 normal)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(go.GetComponent<Collider>());
        go.name = "Decal";
        go.transform.position = position;
        go.transform.rotation = Quaternion.LookRotation(normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        go.transform.localScale = Vector3.one * Random.Range(0.08f, 0.16f);
        var rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = decalMat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(go, 9f);

        decals.Add(go);
        if (decals.Count > 60)
        {
            if (decals[0] != null) Destroy(decals[0]);
            decals.RemoveAt(0);
        }
    }
}

public class LineFader : MonoBehaviour
{
    public float life = 0.07f;
    float t;
    LineRenderer lr;
    Color startCol;
    Color endCol;
    bool cached;

    void Update()
    {
        if (lr == null)
        {
            lr = GetComponent<LineRenderer>();
            if (lr != null)
            {
                startCol = lr.startColor;
                endCol = lr.endColor;
                cached = true;
            }
        }

        t += Time.deltaTime;
        float k = Mathf.Clamp01(1f - t / Mathf.Max(0.01f, life));

        if (lr != null && cached)
        {
            var a = startCol;
            a.a *= k;
            lr.startColor = a;
            var b = endCol;
            b.a *= k;
            lr.endColor = b;
        }

        if (t >= life) Destroy(gameObject);
    }
}

public class ExplosionFlash : MonoBehaviour
{
    public float life = 0.26f;
    float t;

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / Mathf.Max(0.01f, life));
        float ease = 1f - (1f - k) * (1f - k);
        transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 5.5f, ease);
        if (t >= life) Destroy(gameObject);
    }
}

public class SparkMover : MonoBehaviour
{
    public Vector3 vel;
    public float life = 0.35f;
    float t;
    bool gravity = true;

    void Update()
    {
        t += Time.deltaTime;
        if (gravity) vel += Vector3.down * 16f * Time.deltaTime;
        transform.position += vel * Time.deltaTime;
        transform.Rotate(420f * Time.deltaTime, 320f * Time.deltaTime, 0f);
        if (t >= life) Destroy(gameObject);
    }
}
