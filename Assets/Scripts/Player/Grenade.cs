using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Granada de fragmentação: arremessada com física, apita nos últimos segundos e
/// explode em área, ferindo inimigos e o jogador com queda de dano pela distância.
/// </summary>
public class Grenade : MonoBehaviour
{
    const float Fuse = 3f;
    const float Radius = 6f;

    float life;
    int beeps;

    Material coreMat;
    Light blink;

    public static Grenade Spawn(Vector3 pos, Vector3 velocity)
    {
        var go = new GameObject("Grenade");
        go.transform.position = pos;

        var col = go.AddComponent<SphereCollider>();
        col.radius = 0.1f;

        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.45f;
        rb.linearDamping = 0.05f;
        rb.angularDamping = 0.05f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.linearVelocity = velocity;
        rb.angularVelocity = new Vector3(Random.Range(-9f, 9f), Random.Range(-9f, 9f), Random.Range(-9f, 9f));

        var grenade = go.AddComponent<Grenade>();
        grenade.Build();
        return grenade;
    }

    void Build()
    {
        var bodyMat = Mat.Lit(new Color(0.16f, 0.19f, 0.14f), 0.4f, 0.55f);
        var trimMat = Mat.Lit(new Color(0.09f, 0.1f, 0.09f), 0.5f, 0.7f);
        coreMat = Mat.Glow(new Color(1f, 0.28f, 0.08f));

        var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(body.GetComponent<Collider>());
        body.name = "Body";
        body.transform.SetParent(transform, false);
        body.transform.localScale = new Vector3(0.17f, 0.2f, 0.17f);
        body.GetComponent<Renderer>().sharedMaterial = bodyMat;

        var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(cap.GetComponent<Collider>());
        cap.name = "Cap";
        cap.transform.SetParent(transform, false);
        cap.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        cap.transform.localScale = new Vector3(0.07f, 0.03f, 0.07f);
        cap.GetComponent<Renderer>().sharedMaterial = trimMat;

        var lever = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(lever.GetComponent<Collider>());
        lever.name = "Lever";
        lever.transform.SetParent(transform, false);
        lever.transform.localPosition = new Vector3(0.06f, 0.09f, 0f);
        lever.transform.localScale = new Vector3(0.03f, 0.12f, 0.02f);
        lever.GetComponent<Renderer>().sharedMaterial = trimMat;

        // anel de aviso que pisca
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(ring.GetComponent<Collider>());
        ring.name = "Ring";
        ring.transform.SetParent(transform, false);
        ring.transform.localScale = new Vector3(0.15f, 0.012f, 0.15f);
        var ringRend = ring.GetComponent<Renderer>();
        ringRend.sharedMaterial = coreMat;
        ringRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var lightGO = new GameObject("Blink");
        lightGO.transform.SetParent(transform, false);
        blink = lightGO.AddComponent<Light>();
        blink.type = LightType.Point;
        blink.color = new Color(1f, 0.3f, 0.1f);
        blink.range = 3.2f;
        blink.intensity = 1.1f;
        blink.shadows = LightShadows.None;
    }

    void Update()
    {
        life += Time.deltaTime;

        // bips cada vez mais agudos antes de rebentar
        if (beeps < 3 && life > 0.6f + beeps * 0.75f)
        {
            beeps++;
            if (AudioDirector.I != null)
                AudioDirector.I.PlayAt(AudioDirector.I.chargerBeep, transform.position, 0.4f, 1f + beeps * 0.12f);
        }

        float blinkRate = Mathf.Lerp(7f, 26f, Mathf.Clamp01(life / Fuse));
        float k = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(life * blinkRate));

        if (blink != null) blink.intensity = 0.5f + k * 1.6f;
        if (coreMat != null && coreMat.HasProperty("_EmissionColor"))
        {
            coreMat.EnableKeyword("_EMISSION");
            coreMat.SetColor("_EmissionColor", new Color(1f, 0.25f, 0.06f) * (0.4f + k));
        }

        if (life >= Fuse) Explode();
    }

    void Explode()
    {
        Vector3 center = transform.position;

        if (Effects.I != null) Effects.I.Explosion(center);
        if (AudioDirector.I != null)
            AudioDirector.I.PlayAt(AudioDirector.I.explosion, center, 1f, Random.Range(0.9f, 1.05f));

        var hitEnemies = new HashSet<EnemyAI>();
        bool playerHit = false;

        var overlaps = Physics.OverlapSphere(center, Radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        foreach (var col in overlaps)
        {
            if (col == null) continue;
            if (col.transform == transform || col.transform.IsChildOf(transform)) continue;

            float d = Vector3.Distance(center, col.ClosestPoint(center));
            float falloff = Mathf.Clamp01(1f - d / Radius);
            if (falloff <= 0.02f) continue;

            var player = col.GetComponentInParent<PlayerHealth>();
            if (player != null)
            {
                if (playerHit) continue;
                playerHit = true;
                player.TakeDamage(55f * falloff);
                if (FPSController.I != null) FPSController.I.AddShake(0.4f + falloff * 1.3f);
                if (HUD.I != null && falloff > 0.2f) HUD.I.FlashDamage(0.5f, 1f);
                continue;
            }

            var enemy = col.GetComponentInParent<EnemyAI>();
            if (enemy != null && !enemy.IsDead && hitEnemies.Add(enemy))
            {
                Vector3 dir = (enemy.transform.position - center);
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
                enemy.TakeDamage(130f * falloff, col.ClosestPoint(center), dir.normalized, false);
            }
        }

        Destroy(gameObject);
    }
}
