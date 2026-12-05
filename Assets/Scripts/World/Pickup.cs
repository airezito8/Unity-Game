using UnityEngine;

public enum PickupKind
{
    Health,
    Ammo,
    Armor,
    Adrenaline
}

/// <summary>
/// Item largado pelos inimigos: kit de saúde, caixa de munição, placa de escudo
/// ou dose de adrenalina. Flutua, gira, pisca antes de desaparecer e é coletado
/// ao passar por cima.
/// </summary>
public class Pickup : MonoBehaviour
{
    public PickupKind kind;

    const float Radius = 1.5f;
    const float Lifetime = 26f;

    float t;
    float life;
    Transform visual;

    public static void DropFor(EnemyType type, Vector3 feet)
    {
        if (type == EnemyType.Boss)
        {
            Spawn(PickupKind.Health, feet + Vector3.right * 1.6f);
            Spawn(PickupKind.Ammo, feet);
            Spawn(PickupKind.Armor, feet - Vector3.right * 1.6f);
            if (Random.value < 0.5f) Spawn(PickupKind.Adrenaline, feet + Vector3.forward * 1.4f);
            return;
        }

        float healthChance;
        float ammoChance;
        float armorChance;
        float adrenalineChance;

        switch (type)
        {
            case EnemyType.Heavy:
                healthChance = 0.3f;
                ammoChance = 0.55f;
                armorChance = 0.26f;
                adrenalineChance = 0.1f;
                break;

            case EnemyType.Charger:
                healthChance = 0.12f;
                ammoChance = 0.4f;
                armorChance = 0.06f;
                adrenalineChance = 0.12f;
                break;

            case EnemyType.Scout:
                healthChance = 0.12f;
                ammoChance = 0.3f;
                armorChance = 0.05f;
                adrenalineChance = 0.05f;
                break;

            default:
                healthChance = 0.16f;
                ammoChance = 0.34f;
                armorChance = 0.09f;
                adrenalineChance = 0.07f;
                break;
        }

        if (Random.value < healthChance) Spawn(PickupKind.Health, feet);
        if (Random.value < ammoChance) Spawn(PickupKind.Ammo, feet);
        if (Random.value < armorChance) Spawn(PickupKind.Armor, feet);
        if (Random.value < adrenalineChance) Spawn(PickupKind.Adrenaline, feet);
    }

    public static Pickup Spawn(PickupKind kind, Vector3 feet)
    {
        var go = new GameObject("Pickup_" + kind);

        Vector3 pos = feet + Vector3.up * 0.55f;
        RaycastHit hit;
        if (Physics.Raycast(feet + Vector3.up * 1.6f, Vector3.down, out hit, 6f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            pos.y = hit.point.y + 0.55f;

        go.transform.position = pos;

        var pickup = go.AddComponent<Pickup>();
        pickup.kind = kind;
        pickup.Build();
        return pickup;
    }

    void Build()
    {
        Color glowColor;
        Color bodyColor;

        switch (kind)
        {
            case PickupKind.Health:
                glowColor = new Color(0.25f, 1f, 0.45f);
                bodyColor = new Color(0.1f, 0.18f, 0.12f);
                break;
            case PickupKind.Ammo:
                glowColor = new Color(1f, 0.6f, 0.12f);
                bodyColor = new Color(0.16f, 0.14f, 0.1f);
                break;
            case PickupKind.Armor:
                glowColor = new Color(0.35f, 0.72f, 1f);
                bodyColor = new Color(0.1f, 0.14f, 0.2f);
                break;
            default:
                glowColor = new Color(1f, 0.25f, 0.35f);
                bodyColor = new Color(0.2f, 0.1f, 0.12f);
                break;
        }

        var bodyMat = Mat.Lit(bodyColor, 0.4f, 0.2f);
        var glowMat = Mat.Glow(glowColor);

        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);

        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(box.GetComponent<Collider>());
        box.name = "Box";
        box.transform.SetParent(visual, false);
        box.transform.localScale = Vector3.one * 0.3f;
        var boxRend = box.GetComponent<Renderer>();
        boxRend.sharedMaterial = bodyMat;
        boxRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        switch (kind)
        {
            case PickupKind.Health:
                // cruz de saúde
                Part(PrimitiveType.Cube, Vector3.zero, new Vector3(0.1f, 0.26f, 0.32f), glowMat);
                Part(PrimitiveType.Cube, Vector3.zero, new Vector3(0.26f, 0.1f, 0.32f), glowMat);
                break;

            case PickupKind.Ammo:
                // faixas de munição
                Part(PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(0.26f, 0.06f, 0.32f), glowMat);
                Part(PrimitiveType.Cube, new Vector3(0f, -0.08f, 0f), new Vector3(0.12f, 0.05f, 0.32f), glowMat);
                break;

            case PickupKind.Armor:
                // placa balística com rebites
                Part(PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.14f), new Vector3(0.24f, 0.28f, 0.08f), glowMat);
                Part(PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.2f), new Vector3(0.14f, 0.16f, 0.03f), bodyMat);
                Part(PrimitiveType.Cube, new Vector3(-0.16f, 0.02f, 0f), new Vector3(0.08f, 0.22f, 0.3f), bodyMat);
                Part(PrimitiveType.Cube, new Vector3(0.16f, 0.02f, 0f), new Vector3(0.08f, 0.22f, 0.3f), bodyMat);
                break;

            default:
                // dose de adrenalina: ampola e êmbolo
                Part(PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), new Vector3(0.11f, 0.2f, 0.11f), glowMat);
                Part(PrimitiveType.Cylinder, new Vector3(0f, 0.23f, 0f), new Vector3(0.05f, 0.09f, 0.05f), bodyMat);
                Part(PrimitiveType.Cube, new Vector3(0f, -0.24f, 0f), new Vector3(0.2f, 0.03f, 0.2f), bodyMat);
                Part(PrimitiveType.Cube, new Vector3(0f, 0.34f, 0f), new Vector3(0.16f, 0.03f, 0.16f), glowMat);
                break;
        }

        // anel luminoso no chão
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(ring.GetComponent<Collider>());
        ring.name = "Ring";
        ring.transform.SetParent(transform, false);
        ring.transform.localPosition = new Vector3(0f, -0.52f, 0f);
        ring.transform.localScale = new Vector3(0.5f, 0.008f, 0.5f);
        var ringRend = ring.GetComponent<Renderer>();
        ringRend.sharedMaterial = glowMat;
        ringRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    Transform Part(PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(visual, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        var rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null || gm.State != GameState.Playing) return;

        t += Time.deltaTime;
        life += Time.deltaTime;

        if (visual != null)
        {
            visual.localPosition = new Vector3(0f, Mathf.Sin(t * 3.2f) * 0.07f, 0f);
            visual.localRotation = Quaternion.Euler(0f, t * 75f, 0f);
            visual.gameObject.SetActive(life < Lifetime - 5f || Mathf.Sin(t * 18f) > 0f);
        }

        if (life >= Lifetime)
        {
            Destroy(gameObject);
            return;
        }

        var player = FPSController.I;
        if (player == null) return;

        Vector3 flat = player.transform.position - transform.position;
        flat.y = 0f;
        if (flat.sqrMagnitude > Radius * Radius) return;
        if (Mathf.Abs(player.transform.position.y - transform.position.y) > 2.2f) return;

        Collect();
    }

    void Collect()
    {
        var player = PlayerHealth.I;

        switch (kind)
        {
            case PickupKind.Health:
                if (player == null) return;
                // não desperdiça: fica no chão enquanto a vida estiver cheia
                if (player.health >= player.maxHealth - 0.5f) return;
                player.Heal(30f);
                if (HUD.I != null) HUD.I.ShowPickup("+30 SAÚDE");
                break;

            case PickupKind.Ammo:
                if (WeaponSystem.I != null)
                {
                    WeaponSystem.I.AddReserve(0.28f);
                    WeaponSystem.I.AddGrenade(1);
                }
                if (HUD.I != null) HUD.I.ShowPickup("MUNIÇÃO E GRANADA REABASTECIDAS");
                break;

            case PickupKind.Armor:
                if (player == null) return;
                if (player.armor >= player.maxArmor - 0.5f) return;
                player.AddArmor(50f);
                if (HUD.I != null) HUD.I.ShowPickup("+50 ESCUDO");
                break;

            default:
                if (player == null) return;
                player.Adrenaline(12f);
                if (HUD.I != null) HUD.I.ShowPickup("ADRENALINA  +30% DANO · 12s");
                break;
        }

        if (Effects.I != null) Effects.I.SparkBurst(transform.position, 10, 3.2f);
        if (AudioDirector.I != null) AudioDirector.I.Play(AudioDirector.I.pickup, 0.6f, Random.Range(0.97f, 1.06f));

        Destroy(gameObject);
    }
}
