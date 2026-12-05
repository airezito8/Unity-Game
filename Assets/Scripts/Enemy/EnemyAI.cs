using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyType
{
    Scout,
    Assault,
    Heavy,
    Charger,
    Sniper,
    Boss
}

/// <summary>
/// Soldado inimigo: modelo articulado, patrulha, persegue, mira e atira em rajadas.
/// Arquétipos: batedor, assalto, pesado, carregador (explode ao encostar) e chefe.
/// </summary>
public class EnemyAI : MonoBehaviour
{
    public static readonly List<EnemyAI> All = new List<EnemyAI>();

    /// <summary>Chefe da onda atual (null quando não há nenhum vivo).</summary>
    public static EnemyAI Boss;

    /// <summary>Soldado em exibição no menu principal.</summary>
    public static EnemyAI Showcase;

    public EnemyType type = EnemyType.Assault;
    public float maxHealth = 100f;
    public float health = 100f;
    public float speed = 3.4f;
    public float damage = 9f;
    public float fireInterval = 1.05f;
    public float range = 48f;
    public float accuracy = 0.45f;

    public bool IsDead { get; private set; }
    public bool IsEnraged { get { return enraged; } }
    public float HealthFraction { get { return maxHealth > 0f ? Mathf.Clamp01(health / maxHealth) : 0f; } }

    CharacterController cc;
    Transform target;
    float vy;
    float nextShot;
    float flashT;
    float stuckTimer;
    float strafeTimer;
    float strafeSign = 1f;
    float preferDistance = 13f;
    float nextBeep;

    Material bodyMat;
    Material gearMat;
    Transform muzzle;
    Transform bombCore;
    LineRenderer laser;
    bool firing;

    // partes animadas
    Transform hip;
    Transform body;
    Transform legL;
    Transform legR;
    Transform kneeL;
    Transform kneeR;
    Transform armGroup;
    Transform headPivot;

    float walkPhase;
    float animBlend;
    float moveBlend;
    float idlePhase;
    float headYaw;
    float headPitch;
    float fireKick;
    bool showcase;
    bool enraged;
    OperatorDef operatorLook;
    const float BodyBaseY = 0.98f;

    // ------------------------------------------------------------------ criação

    public static EnemyAI Spawn(Vector3 position, int wave)
    {
        var enemy = Create(position, PickType(wave));
        enemy.ApplyDifficulty(wave);
        return enemy;
    }

    /// <summary>Cria o chefe da onda (sentinela blindada) e o registra para o HUD.</summary>
    public static EnemyAI SpawnBoss(Vector3 position, int wave)
    {
        var enemy = Create(position, EnemyType.Boss);
        enemy.ApplyDifficulty(wave);
        Boss = enemy;
        return enemy;
    }

    /// <summary>Cria um soldado parado para o menu principal (sem IA, fora da lista de inimigos).</summary>
    public static EnemyAI SpawnShowcase(Vector3 position, float yaw)
    {
        var enemy = Create(position, EnemyType.Assault, OperatorCatalog.Current);
        All.Remove(enemy);
        enemy.showcase = true;
        enemy.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        enemy.ApplyDifficulty(6);
        enemy.health = enemy.maxHealth;
        Showcase = enemy;
        return enemy;
    }

    static EnemyAI Create(Vector3 position, EnemyType type, OperatorDef look = null)
    {
        var go = new GameObject("Enemy");
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.5f;
        cc.radius = 0.34f;
        cc.center = new Vector3(0f, 0.75f, 0f);
        cc.stepOffset = 0.45f;
        cc.skinWidth = 0.03f;
        cc.slopeLimit = 50f;

        var enemy = go.AddComponent<EnemyAI>();
        enemy.type = type;
        enemy.operatorLook = look;
        enemy.BuildBody();
        All.Add(enemy);
        return enemy;
    }

    static EnemyType PickType(int wave)
    {
        float r = Random.value;
        if (wave >= 4 && r < 0.12f) return EnemyType.Sniper;
        if (wave >= 2 && r < 0.3f) return EnemyType.Charger;
        if (wave >= 3 && r < 0.48f) return EnemyType.Heavy;
        if (r < 0.68f) return EnemyType.Scout;
        return EnemyType.Assault;
    }

    void ApplyDifficulty(int wave)
    {
        float hpK = 1f;
        float spdK = 1f;
        float dmgK = 1f;
        float accK = 0f;
        float minDist = 9f;
        float maxDist = 18f;

        switch (type)
        {
            case EnemyType.Scout:
                hpK = 0.78f;
                spdK = 1.24f;
                dmgK = 0.85f;
                accK = -0.04f;
                minDist = 6f;
                maxDist = 12f;
                break;

            case EnemyType.Heavy:
                hpK = 2.2f;
                spdK = 0.8f;
                dmgK = 1.35f;
                accK = -0.05f;
                minDist = 11f;
                maxDist = 20f;
                transform.localScale = Vector3.one * 1.13f;
                break;

            case EnemyType.Charger:
                hpK = 0.62f;
                spdK = 1.34f;
                dmgK = 0f;
                break;

            case EnemyType.Sniper:
                hpK = 0.9f;
                spdK = 0.92f;
                dmgK = 1.6f;
                accK = 0.28f;
                minDist = 24f;
                maxDist = 38f;
                break;

            case EnemyType.Boss:
                hpK = 5.6f;
                spdK = 0.86f;
                dmgK = 1.45f;
                accK = 0.14f;
                minDist = 10f;
                maxDist = 22f;
                transform.localScale = Vector3.one * 1.35f;
                break;
        }

        maxHealth = (88f + wave * 13f) * hpK * GameSettings.HealthMultiplier;
        health = maxHealth;
        speed = (3.2f + Mathf.Min(2.2f, wave * 0.1f)) * spdK;
        damage = (8f + Mathf.Min(10f, wave * 0.8f)) * dmgK * GameSettings.DamageMultiplier;
        fireInterval = Mathf.Max(0.45f, 1.15f - wave * 0.05f) *
                        (type == EnemyType.Heavy ? 1.3f : type == EnemyType.Boss ? 0.62f :
                         type == EnemyType.Sniper ? 1.95f : 1f);
        accuracy = Mathf.Clamp01(0.42f + wave * 0.04f + accK);
        preferDistance = Random.Range(minDist, maxDist);

        if (type == EnemyType.Charger) damage = 0f;
    }

    // ------------------------------------------------------------------ modelo

    void BuildBody()
    {
        cc = GetComponent<CharacterController>();

        Color uniform;
        Color gearColor;
        Color vestColor;
        Color visorColor;

        switch (type)
        {
            case EnemyType.Scout:
                uniform = new Color(0.19f, 0.25f, 0.2f);
                gearColor = new Color(0.1f, 0.12f, 0.1f);
                vestColor = new Color(0.15f, 0.19f, 0.16f);
                visorColor = new Color(1f, 0.55f, 0.1f);
                break;

            case EnemyType.Heavy:
                uniform = new Color(0.25f, 0.23f, 0.25f);
                gearColor = new Color(0.09f, 0.09f, 0.1f);
                vestColor = new Color(0.17f, 0.16f, 0.17f);
                visorColor = new Color(1f, 0.12f, 0.08f);
                break;

            case EnemyType.Charger:
                uniform = new Color(0.32f, 0.17f, 0.13f);
                gearColor = new Color(0.09f, 0.08f, 0.08f);
                vestColor = new Color(0.55f, 0.24f, 0.06f);
                visorColor = new Color(1f, 0.4f, 0.05f);
                break;

            case EnemyType.Sniper:
                uniform = new Color(0.24f, 0.26f, 0.21f);
                gearColor = new Color(0.09f, 0.1f, 0.09f);
                vestColor = new Color(0.16f, 0.19f, 0.15f);
                visorColor = new Color(0.4f, 0.85f, 1f);
                break;

            case EnemyType.Boss:
                uniform = new Color(0.18f, 0.14f, 0.16f);
                gearColor = new Color(0.06f, 0.06f, 0.07f);
                vestColor = new Color(0.3f, 0.08f, 0.06f);
                visorColor = new Color(1f, 0.08f, 0.04f);
                break;

            default:
                uniform = new Color(0.3f, 0.28f, 0.22f);
                gearColor = new Color(0.11f, 0.11f, 0.1f);
                vestColor = new Color(0.21f, 0.2f, 0.16f);
                visorColor = new Color(1f, 0.28f, 0.08f);
                break;
        }

        // o soldado em exibição no menu veste o avatar escolhido pelo jogador
        if (operatorLook != null)
        {
            uniform = operatorLook.uniform;
            gearColor = operatorLook.gear;
            vestColor = Color.Lerp(operatorLook.uniform, Color.black, 0.35f);
            visorColor = operatorLook.visor;
        }

        float tint = Random.Range(0.94f, 1.06f);
        uniform = new Color(uniform.r * tint, uniform.g * tint, uniform.b * tint);

        bodyMat = Mat.Lit(uniform, 0.26f, 0.05f);
        gearMat = Mat.Lit(gearColor, 0.36f, 0.22f);
        var vestMat = Mat.Lit(vestColor, 0.3f, 0.16f);
        var bootMat = Mat.Lit(new Color(0.07f, 0.07f, 0.08f), 0.32f, 0.15f);
        var weaponMat = Mat.Lit(new Color(0.13f, 0.13f, 0.14f), 0.55f, 0.82f);
        var visor = Mat.Glow(visorColor);
        var strip = Mat.Glow(new Color(0.95f, 0.9f, 0.65f));

        var rootHitbox = gameObject.AddComponent<Hitbox>();
        rootHitbox.owner = this;
        rootHitbox.head = false;

        // acabamentos: tecido, tecido escuro, placa balística, couro, luvas e tiras
        var fabric = bodyMat;
        var fabricDark = Mat.Lit(Mul(uniform, 0.74f), 0.1f, 0f);
        var armor = Mat.Lit(vestColor, 0.26f, 0.18f);
        var armorDark = Mat.Lit(Mul(vestColor, 0.78f), 0.3f, 0.24f);
        var leather = gearMat;
        var glove = operatorLook != null
            ? Mat.Lit(operatorLook.glove, 0.22f, 0f)
            : Mat.Lit(new Color(0.14f, 0.13f, 0.11f), 0.22f, 0f);
        var strap = Mat.Lit(new Color(0.11f, 0.1f, 0.09f), 0.3f, 0f);

        hip = Pivot("Hip", new Vector3(0f, 0.95f, 0f));
        body = Pivot("Body", new Vector3(0f, BodyBaseY, 0f));

        // pernas articuladas (coxa + joelho + canela + bota)
        legL = Pivot("LegL", new Vector3(-0.14f, 0f, 0f), hip);
        legR = Pivot("LegR", new Vector3(0.14f, 0f, 0f), hip);
        kneeL = Pivot("KneeL", new Vector3(0f, -0.44f, 0f), legL);
        kneeR = Pivot("KneeR", new Vector3(0f, -0.44f, 0f), legR);
        BuildLeg(legL, kneeL, fabric, fabricDark, armor, leather, bootMat);
        BuildLeg(legR, kneeR, fabric, fabricDark, armor, leather, bootMat);

        // pelve, cinto e bolsas
        Part(body, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(0.34f, 0.2f, 0.26f), fabricDark);
        Part(body, PrimitiveType.Cube, new Vector3(0f, 0.11f, 0f), new Vector3(0.37f, 0.07f, 0.28f), strap);
        for (int i = -1; i <= 1; i++)
            Part(body, PrimitiveType.Cube, new Vector3(i * 0.12f, 0.06f, 0.16f), new Vector3(0.11f, 0.13f, 0.07f), leather);
        Part(body, PrimitiveType.Cube, new Vector3(0f, 0.04f, -0.17f), new Vector3(0.16f, 0.14f, 0.06f), leather);

        // tronco
        Part(body, PrimitiveType.Cube, new Vector3(0f, 0.33f, 0f), new Vector3(0.42f, 0.46f, 0.26f), fabric);
        Part(body, PrimitiveType.Cube, new Vector3(-0.22f, 0.33f, 0.01f), new Vector3(0.05f, 0.4f, 0.22f), fabricDark);
        Part(body, PrimitiveType.Cube, new Vector3(0.22f, 0.33f, 0.01f), new Vector3(0.05f, 0.4f, 0.22f), fabricDark);

        // colete balístico com placa frontal e carteiras
        Part(body, PrimitiveType.Cube, new Vector3(0f, 0.34f, 0.03f), new Vector3(0.46f, 0.4f, 0.32f), armor);
        Part(body, PrimitiveType.Cube, new Vector3(0f, 0.38f, 0.19f), new Vector3(0.32f, 0.24f, 0.05f), armorDark);
        for (int i = -1; i <= 1; i++)
            Part(body, PrimitiveType.Cube, new Vector3(i * 0.11f, 0.22f, 0.21f), new Vector3(0.09f, 0.13f, 0.06f), leather);

        // alças do colete
        Part(body, PrimitiveType.Cube, new Vector3(-0.14f, 0.5f, 0.14f), new Vector3(0.05f, 0.16f, 0.04f), strap, new Vector3(12f, 0f, 0f));
        Part(body, PrimitiveType.Cube, new Vector3(0.14f, 0.5f, 0.14f), new Vector3(0.05f, 0.16f, 0.04f), strap, new Vector3(12f, 0f, 0f));

        // faixa refletiva no peito
        var stripPart = Part(body, PrimitiveType.Cube, new Vector3(0f, 0.49f, 0.2f), new Vector3(0.28f, 0.035f, 0.02f), strip);
        stripPart.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // ombros blindados
        Part(body, PrimitiveType.Sphere, new Vector3(-0.3f, 0.52f, 0f), new Vector3(0.24f, 0.17f, 0.24f), armor);
        Part(body, PrimitiveType.Sphere, new Vector3(0.3f, 0.52f, 0f), new Vector3(0.24f, 0.17f, 0.24f), armor);

        // mochila, tiras e antena de rádio
        Part(body, PrimitiveType.Cube, new Vector3(0f, 0.3f, -0.2f), new Vector3(0.34f, 0.4f, 0.16f), leather);
        Part(body, PrimitiveType.Cube, new Vector3(0f, 0.34f, -0.29f), new Vector3(0.28f, 0.22f, 0.05f), armorDark);
        Part(body, PrimitiveType.Cube, new Vector3(-0.18f, 0.34f, 0.19f), new Vector3(0.04f, 0.34f, 0.02f), strap);
        Part(body, PrimitiveType.Cube, new Vector3(0.18f, 0.34f, 0.19f), new Vector3(0.04f, 0.34f, 0.02f), strap);
        Part(body, PrimitiveType.Cylinder, new Vector3(0.14f, 0.62f, -0.24f), new Vector3(0.012f, 0.28f, 0.012f), weaponMat);

        // pescoço com gaiter
        Part(body, PrimitiveType.Cylinder, new Vector3(0f, 0.58f, 0f), new Vector3(0.13f, 0.06f, 0.13f), fabricDark);

        // cabeça com hitbox própria (tiro na cabeça)
        headPivot = Pivot("Head", new Vector3(0f, 0.7f, 0f), body);
        var head = Part(headPivot, PrimitiveType.Cube, new Vector3(0f, 0f, 0.01f), new Vector3(0.22f, 0.25f, 0.23f),
            Mat.Lit(new Color(0.1f, 0.1f, 0.1f), 0.1f, 0f));
        var headCol = head.gameObject.AddComponent<SphereCollider>();
        headCol.radius = 0.62f;
        headCol.center = Vector3.zero;
        var headHitbox = head.gameObject.AddComponent<Hitbox>();
        headHitbox.owner = this;
        headHitbox.head = true;

        // capacete com cúpula, aba, suporte NVG e auscultadores
        Part(headPivot, PrimitiveType.Sphere, new Vector3(0f, 0.09f, -0.01f), new Vector3(0.29f, 0.21f, 0.3f), armor);
        Part(headPivot, PrimitiveType.Cube, new Vector3(0f, 0.035f, 0f), new Vector3(0.3f, 0.05f, 0.3f), armor);
        Part(headPivot, PrimitiveType.Cube, new Vector3(0f, 0.14f, 0.13f), new Vector3(0.05f, 0.07f, 0.05f), leather);
        Part(headPivot, PrimitiveType.Cylinder, new Vector3(-0.125f, 0.02f, 0f), new Vector3(0.06f, 0.03f, 0.06f), leather, new Vector3(0f, 0f, 90f));
        Part(headPivot, PrimitiveType.Cylinder, new Vector3(0.125f, 0.02f, 0f), new Vector3(0.06f, 0.03f, 0.06f), leather, new Vector3(0f, 0f, 90f));

        // óculos de proteção + tira
        var goggles = Part(headPivot, PrimitiveType.Cube, new Vector3(0f, 0.025f, 0.13f), new Vector3(0.2f, 0.065f, 0.035f), visor);
        goggles.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Part(headPivot, PrimitiveType.Cube, new Vector3(-0.12f, 0.03f, 0.02f), new Vector3(0.02f, 0.05f, 0.16f), strap);
        Part(headPivot, PrimitiveType.Cube, new Vector3(0.12f, 0.03f, 0.02f), new Vector3(0.02f, 0.05f, 0.16f), strap);

        // máscara facial e microfone
        Part(headPivot, PrimitiveType.Cube, new Vector3(0f, -0.09f, 0.08f), new Vector3(0.16f, 0.09f, 0.1f), Mat.Lit(new Color(0.12f, 0.12f, 0.11f), 0.15f, 0f));
        Part(headPivot, PrimitiveType.Cylinder, new Vector3(0.06f, -0.06f, 0.11f), new Vector3(0.012f, 0.08f, 0.012f), weaponMat, new Vector3(30f, 0f, 0f));

        // braços em posição de pronto (luvas e cotoveleiras)
        armGroup = Pivot("Arms", new Vector3(0f, 0.44f, 0f), body);

        Part(armGroup, PrimitiveType.Cube, new Vector3(-0.3f, -0.14f, 0.02f), new Vector3(0.16f, 0.32f, 0.18f), fabric, new Vector3(-18f, 0f, 6f));
        Part(armGroup, PrimitiveType.Cube, new Vector3(-0.26f, -0.28f, 0.08f), new Vector3(0.15f, 0.12f, 0.16f), armorDark, new Vector3(-30f, 0f, 0f));
        Part(armGroup, PrimitiveType.Cube, new Vector3(-0.24f, -0.33f, 0.16f), new Vector3(0.14f, 0.32f, 0.15f), fabricDark, new Vector3(-62f, 0f, 0f));
        Part(armGroup, PrimitiveType.Cube, new Vector3(-0.18f, -0.4f, 0.33f), new Vector3(0.13f, 0.13f, 0.14f), glove);
        Part(armGroup, PrimitiveType.Cube, new Vector3(-0.18f, -0.38f, 0.42f), new Vector3(0.11f, 0.06f, 0.07f), glove);

        Part(armGroup, PrimitiveType.Cube, new Vector3(0.3f, -0.13f, 0.03f), new Vector3(0.16f, 0.32f, 0.18f), fabric, new Vector3(-14f, 0f, -6f));
        Part(armGroup, PrimitiveType.Cube, new Vector3(0.26f, -0.26f, 0.1f), new Vector3(0.15f, 0.12f, 0.16f), armorDark, new Vector3(-34f, 0f, 0f));
        Part(armGroup, PrimitiveType.Cube, new Vector3(0.24f, -0.31f, 0.2f), new Vector3(0.14f, 0.32f, 0.15f), fabricDark, new Vector3(-70f, 0f, 0f));
        Part(armGroup, PrimitiveType.Cube, new Vector3(0.16f, -0.35f, 0.38f), new Vector3(0.13f, 0.13f, 0.14f), glove);
        Part(armGroup, PrimitiveType.Cube, new Vector3(0.16f, -0.33f, 0.47f), new Vector3(0.11f, 0.06f, 0.07f), glove);

        if (type != EnemyType.Charger)
        {
            // fuzil
            var gunRoot = Pivot("Rifle", new Vector3(0.1f, -0.22f, 0.36f), armGroup);
            Part(gunRoot, PrimitiveType.Cube, new Vector3(0f, 0f, 0.02f), new Vector3(0.07f, 0.11f, 0.42f), weaponMat);
            Part(gunRoot, PrimitiveType.Cube, new Vector3(0f, -0.005f, 0.28f), new Vector3(0.06f, 0.08f, 0.24f), weaponMat);
            Part(gunRoot, PrimitiveType.Cylinder, new Vector3(0f, 0.005f, 0.44f), new Vector3(0.028f, 0.14f, 0.028f), weaponMat, new Vector3(90f, 0f, 0f));
            Part(gunRoot, PrimitiveType.Cube, new Vector3(0f, -0.12f, 0.02f), new Vector3(0.05f, 0.18f, 0.1f), weaponMat, new Vector3(10f, 0f, 0f));
            Part(gunRoot, PrimitiveType.Cube, new Vector3(0f, 0.01f, -0.24f), new Vector3(0.06f, 0.1f, 0.18f), weaponMat);
            Part(gunRoot, PrimitiveType.Cube, new Vector3(0f, 0.085f, 0.02f), new Vector3(0.04f, 0.05f, 0.16f), weaponMat);
            var dot = Part(gunRoot, PrimitiveType.Cube, new Vector3(0f, 0.105f, 0.02f), new Vector3(0.02f, 0.02f, 0.02f), Mat.Glow(new Color(0.95f, 0.2f, 0.1f)));
            dot.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            if (type == EnemyType.Sniper)
            {
                // cano longo, luneta e bipé
                Part(gunRoot, PrimitiveType.Cylinder, new Vector3(0f, 0.005f, 0.68f), new Vector3(0.022f, 0.22f, 0.022f), weaponMat, new Vector3(90f, 0f, 0f));
                Part(gunRoot, PrimitiveType.Cube, new Vector3(0f, 0.095f, 0.06f), new Vector3(0.05f, 0.05f, 0.28f), weaponMat);
                Part(gunRoot, PrimitiveType.Cylinder, new Vector3(0f, 0.095f, 0.2f), new Vector3(0.038f, 0.1f, 0.038f), weaponMat, new Vector3(90f, 0f, 0f));
                Part(gunRoot, PrimitiveType.Cube, new Vector3(0f, -0.15f, 0.04f), new Vector3(0.045f, 0.22f, 0.07f), weaponMat, new Vector3(-6f, 0f, 0f));
                var lens = Part(gunRoot, PrimitiveType.Cube, new Vector3(0f, 0.16f, 0.07f), new Vector3(0.022f, 0.022f, 0.022f), Mat.Glow(new Color(0.4f, 0.85f, 1f)));
                lens.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            muzzle = Pivot("Muzzle", new Vector3(0f, 0.005f, 0.53f), gunRoot);
        }
        else
        {
            // colete explosivo com núcleo pulsante no peito
            var vestMatCharger = Mat.Lit(new Color(0.18f, 0.12f, 0.08f), 0.22f, 0.35f);
            var chargeGlow = Mat.Glow(new Color(1f, 0.45f, 0.08f));

            Part(body, PrimitiveType.Cube, new Vector3(0f, 0.34f, 0.19f), new Vector3(0.34f, 0.3f, 0.09f), vestMatCharger);
            for (int i = 0; i < 3; i++)
                Part(body, PrimitiveType.Cylinder, new Vector3(-0.12f + i * 0.12f, 0.36f, 0.25f), new Vector3(0.05f, 0.13f, 0.05f),
                    Mat.Lit(new Color(0.45f, 0.14f, 0.06f), 0.32f, 0.5f), new Vector3(90f, 0f, 0f));

            bombCore = Pivot("BombCore", new Vector3(0f, 0.36f, 0.27f), body);
            var core = Part(bombCore, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.11f, chargeGlow);
            core.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        if (type == EnemyType.Boss)
        {
            // placas de ombro e núcleo do chefe
            var plateMat = Mat.Lit(new Color(0.1f, 0.09f, 0.1f), 0.45f, 0.72f);
            Part(body, PrimitiveType.Cube, new Vector3(-0.34f, 0.56f, 0f), new Vector3(0.28f, 0.1f, 0.32f), plateMat);
            Part(body, PrimitiveType.Cube, new Vector3(0.34f, 0.56f, 0f), new Vector3(0.28f, 0.1f, 0.32f), plateMat);
            var bossCore = Part(body, PrimitiveType.Sphere, new Vector3(0f, 0.4f, 0.21f), Vector3.one * 0.13f, Mat.Glow(new Color(1f, 0.15f, 0.06f)));
            bossCore.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // mira laser do sniper (telegrafa a linha de tiro)
        if (type == EnemyType.Sniper)
        {
            var laserGO = new GameObject("LaserSight");
            laserGO.transform.SetParent(transform, false);
            laser = laserGO.AddComponent<LineRenderer>();
            laser.positionCount = 2;
            laser.useWorldSpace = true;
            laser.startWidth = 0.014f;
            laser.endWidth = 0.008f;
            laser.alignment = LineAlignment.View;
            laser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            laser.receiveShadows = false;
            laser.startColor = new Color(1f, 0.18f, 0.12f, 0.55f);
            laser.endColor = new Color(1f, 0.18f, 0.12f, 0.02f);

            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Unlit/Color");
            if (sh != null)
            {
                var lm = new Material(sh);
                lm.color = new Color(1f, 0.2f, 0.14f, 0.6f);
                laser.material = lm;
            }

            laser.enabled = false;
        }

        idlePhase = Random.Range(0f, 10f);

        // o corpo não deve colidir com o próprio CharacterController
        foreach (var col in GetComponentsInChildren<Collider>())
        {
            if (col != null && col != cc) Physics.IgnoreCollision(cc, col);
        }
    }

    void BuildLeg(Transform thigh, Transform knee, Material uniformMat, Material uniformDark, Material armorMat,
        Material leatherMat, Material bootMat)
    {
        // coxa com bolsa lateral
        Part(thigh, PrimitiveType.Cube, new Vector3(0f, -0.21f, 0f), new Vector3(0.22f, 0.44f, 0.24f), uniformMat, null, true);
        Part(thigh, PrimitiveType.Cube, new Vector3(0f, -0.2f, -0.13f), new Vector3(0.2f, 0.3f, 0.03f), uniformDark);
        Part(thigh, PrimitiveType.Cube, new Vector3(0.12f, -0.3f, 0.06f), new Vector3(0.07f, 0.14f, 0.12f), leatherMat);

        // joelheira
        Part(knee, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.1f), new Vector3(0.2f, 0.18f, 0.08f), armorMat);

        // canela com placa
        Part(knee, PrimitiveType.Cube, new Vector3(0f, -0.21f, 0f), new Vector3(0.18f, 0.4f, 0.2f), uniformDark, null, true);
        Part(knee, PrimitiveType.Cube, new Vector3(0f, -0.16f, 0.1f), new Vector3(0.15f, 0.22f, 0.03f), armorMat);

        // bota com cano e sola
        Part(knee, PrimitiveType.Cube, new Vector3(0f, -0.4f, 0.02f), new Vector3(0.2f, 0.1f, 0.26f), leatherMat);
        Part(knee, PrimitiveType.Cube, new Vector3(0f, -0.45f, 0.05f), new Vector3(0.21f, 0.08f, 0.32f), bootMat);
        Part(knee, PrimitiveType.Cube, new Vector3(0f, -0.5f, 0.05f), new Vector3(0.22f, 0.04f, 0.33f), leatherMat);
    }

    Transform Pivot(string name, Vector3 localPos, Transform parent = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent == null ? transform : parent, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    Transform Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat,
        Vector3? euler = null, bool hitbox = false)
    {
        var go = GameObject.CreatePrimitive(type);
        var col = go.GetComponent<Collider>();
        if (!hitbox && col != null) Destroy(col);

        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);

        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.layer = 0;

        if (hitbox)
        {
            var hb = go.AddComponent<Hitbox>();
            hb.owner = this;
            hb.head = false;
        }

        return go.transform;
    }

    // ------------------------------------------------------------------ comportamento

    void Update()
    {
        if (IsDead) return;

        if (flashT > 0f)
        {
            flashT -= Time.deltaTime;
            if (bodyMat != null && bodyMat.HasProperty("_EmissionColor"))
            {
                bodyMat.EnableKeyword("_EMISSION");
                bodyMat.SetColor("_EmissionColor", flashT > 0f ? new Color(0.9f, 0.1f, 0.05f) : Color.black);
            }
        }

        // chefe em fúria: brilho vermelho pulsante
        if (enraged && flashT <= 0f && bodyMat != null && bodyMat.HasProperty("_EmissionColor"))
        {
            bodyMat.EnableKeyword("_EMISSION");
            float pulse = 0.5f + 0.28f * Mathf.Sin(Time.time * 6.5f);
            bodyMat.SetColor("_EmissionColor", new Color(0.55f, 0.05f, 0.03f) * pulse);
        }

        Animate();
        UpdateLaser();

        if (showcase)
        {
            moveBlend = 0f;
            return;
        }

        if (GameManager.I == null || GameManager.I.State != GameState.Playing)
        {
            moveBlend = 0f;
            return;
        }

        if (target == null)
        {
            target = FPSController.I != null ? FPSController.I.transform : null;
            if (target == null) return;
        }
        if (cc == null || !cc.enabled) return;

        Vector3 eye = transform.position + Vector3.up * 1.55f;
        Vector3 aimPoint = target.position + Vector3.up * 1.15f;

        // olhar/corpo acompanham o alvo
        Vector3 localAim = transform.InverseTransformPoint(aimPoint);
        float flatAim = Mathf.Sqrt(localAim.x * localAim.x + localAim.z * localAim.z);
        float aimYaw = Mathf.Clamp(Mathf.Atan2(localAim.x, Mathf.Max(0.01f, localAim.z)) * Mathf.Rad2Deg, -70f, 70f);
        float aimPitch = Mathf.Clamp(-Mathf.Atan2(localAim.y - 1.5f, Mathf.Max(0.1f, flatAim)) * Mathf.Rad2Deg, -30f, 30f);
        headYaw = Mathf.Lerp(headYaw, aimYaw * 0.55f, 1f - Mathf.Exp(-7f * Time.deltaTime));
        headPitch = Mathf.Lerp(headPitch, aimPitch, 1f - Mathf.Exp(-7f * Time.deltaTime));

        Vector3 flat = target.position - transform.position;
        flat.y = 0f;
        float dist = flat.magnitude;

        if (type == EnemyType.Charger)
        {
            ChargeAt(flat, dist);
            return;
        }

        bool los = false;
        if (dist < range)
        {
            Vector3 dir = aimPoint - eye;
            float len = dir.magnitude;
            RaycastHit hit;
            if (!Physics.Raycast(eye, dir.normalized, out hit, len, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                los = true;
            else if (hit.collider != null && hit.collider.CompareTag("Player"))
                los = true;
        }

        Vector3 moveDir = Vector3.zero;

        if (los)
        {
            Face(flat, 12f);

            if (dist > preferDistance + 2f) moveDir = flat.normalized;
            else if (dist < preferDistance - 3f) moveDir = -flat.normalized;
            else
            {
                strafeTimer -= Time.deltaTime;
                if (strafeTimer <= 0f)
                {
                    strafeSign = Random.value > 0.5f ? 1f : -1f;
                    strafeTimer = Random.Range(0.8f, 2f);
                }
                moveDir = Vector3.Cross(Vector3.up, flat.normalized) * strafeSign;
            }

            if (!firing && Time.time >= nextShot)
                StartCoroutine(FireBurst(aimPoint));
        }
        else
        {
            Face(flat, 5f);
            moveDir = flat.normalized;
        }

        moveDir = Avoid(moveDir);
        moveDir.y = 0f;
        if (moveDir.sqrMagnitude > 0.001f) moveDir.Normalize();

        if (cc.isGrounded)
        {
            if (vy < 0f) vy = -2f;
        }
        else
        {
            vy -= 24f * Time.deltaTime;
        }

        float spd = los && dist < preferDistance - 1f ? speed * 0.4f : speed;
        cc.Move((moveDir * spd + Vector3.up * vy) * Time.deltaTime);

        Vector3 horizontal = new Vector3(cc.velocity.x, 0f, cc.velocity.z);
        moveBlend = Mathf.Clamp01(horizontal.magnitude / Mathf.Max(1f, speed));

        // destravar se preso
        if (moveDir.sqrMagnitude > 0.01f && cc.velocity.magnitude < 0.25f)
        {
            stuckTimer += Time.deltaTime;
            if (stuckTimer > 0.7f)
            {
                strafeSign = -strafeSign;
                stuckTimer = 0f;
            }
        }
        else stuckTimer = 0f;
    }

    /// <summary>Corre até o jogador e detona a carga ao encostar.</summary>
    void ChargeAt(Vector3 flat, float dist)
    {
        Face(flat, 14f);

        if (bombCore != null)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 10f) * 0.16f;
            bombCore.localScale = Vector3.one * pulse;
        }

        Vector3 moveDir = Avoid(flat.normalized);
        moveDir.y = 0f;
        if (moveDir.sqrMagnitude > 0.001f) moveDir.Normalize();

        if (cc.isGrounded)
        {
            if (vy < 0f) vy = -2f;
        }
        else
        {
            vy -= 26f * Time.deltaTime;
        }

        if (dist < 9f && Time.time >= nextBeep)
        {
            nextBeep = Time.time + Mathf.Lerp(0.25f, 0.7f, dist / 9f);
            if (AudioDirector.I != null)
                AudioDirector.I.PlayAt(AudioDirector.I.chargerBeep, transform.position + Vector3.up * 1.2f, 0.5f, Random.Range(0.95f, 1.06f));
        }

        float spd = speed * (dist < 7f ? 1.18f : 1f);
        cc.Move((moveDir * spd + Vector3.up * vy) * Time.deltaTime);

        Vector3 horizontal = new Vector3(cc.velocity.x, 0f, cc.velocity.z);
        moveBlend = Mathf.Clamp01(horizontal.magnitude / Mathf.Max(1f, spd));

        if (dist < 2.2f) Explode();
    }

    /// <summary>Detona a carga: dano em área no jogador e nos inimigos próximos.</summary>
    public void Explode()
    {
        if (IsDead) return;
        IsDead = true;
        All.Remove(this);

        Vector3 center = transform.position + Vector3.up * 1f;

        if (Effects.I != null) Effects.I.Explosion(center);
        if (AudioDirector.I != null)
            AudioDirector.I.PlayAt(AudioDirector.I.explosion, center, 0.9f, Random.Range(0.9f, 1.05f));

        float radius = 4.8f;
        bool hitPlayer = false;
        var hitEnemies = new HashSet<EnemyAI>();
        var overlaps = Physics.OverlapSphere(center, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        foreach (var col in overlaps)
        {
            if (col == null || col.transform.IsChildOf(transform)) continue;

            float d = Vector3.Distance(center, col.ClosestPoint(center));
            float falloff = Mathf.Clamp01(1f - d / radius);
            if (falloff <= 0f) continue;

            var player = col.GetComponentInParent<PlayerHealth>();
            if (player != null)
            {
                if (hitPlayer) continue;
                hitPlayer = true;
                player.TakeDamage(34f * falloff);
                if (FPSController.I != null) FPSController.I.AddShake(1.2f * falloff);
                continue;
            }

            var other = col.GetComponentInParent<EnemyAI>();
            if (other != null && other != this && hitEnemies.Add(other))
                other.TakeDamage(45f * falloff, center, other.transform.position - center, false);
        }

        foreach (var hb in GetComponentsInChildren<Hitbox>()) hb.enabled = false;
        foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;
        if (cc != null) cc.enabled = false;

        Destroy(gameObject, 0.2f);
    }

    void UpdateLaser()
    {
        if (laser == null) return;

        bool active = !showcase && !IsDead && type == EnemyType.Sniper && target != null &&
                      GameManager.I != null && GameManager.I.State == GameState.Playing;

        laser.enabled = active;
        if (!active) return;

        Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up * 1.35f;
        laser.SetPosition(0, origin);
        laser.SetPosition(1, target.position + Vector3.up * 1.05f);
    }

    void Animate()
    {
        animBlend = Mathf.MoveTowards(animBlend, moveBlend, Time.deltaTime * 6f);
        walkPhase += Time.deltaTime * (5.4f + speed) * Mathf.Max(0.2f, animBlend);
        fireKick = Mathf.MoveTowards(fireKick, 0f, Time.deltaTime * 9f);

        float swing = Mathf.Sin(walkPhase) * 26f * animBlend;

        if (legL != null) legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
        if (legR != null) legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);

        // joelhos dobram durante o passo
        float bendL = Mathf.Max(0f, -Mathf.Sin(walkPhase)) * 38f * animBlend;
        float bendR = Mathf.Max(0f, Mathf.Sin(walkPhase)) * 38f * animBlend;
        if (kneeL != null) kneeL.localRotation = Quaternion.Euler(-bendL, 0f, 0f);
        if (kneeR != null) kneeR.localRotation = Quaternion.Euler(-bendR, 0f, 0f);

        if (body != null)
        {
            float breath = Mathf.Sin((Time.time + idlePhase) * 1.6f) * 0.012f * (1f - animBlend);
            float bob = Mathf.Abs(Mathf.Sin(walkPhase)) * 0.03f * animBlend;
            float side = Mathf.Sin(walkPhase) * 0.018f * animBlend;
            body.localPosition = new Vector3(side, BodyBaseY + breath + bob, 0f);
            // pequeno solavanco ao levar dano
            body.localRotation = Quaternion.Euler(-flashT * 40f, 0f, 0f);
        }

        if (headPivot != null)
            headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation,
                Quaternion.Euler(headPitch, headYaw, 0f), 1f - Mathf.Exp(-9f * Time.deltaTime));

        if (armGroup != null)
        {
            float sway = Mathf.Sin((Time.time + idlePhase) * 0.9f) * 2.5f * (1f - animBlend);
            armGroup.localRotation = Quaternion.Euler(-swing * 0.1f + fireKick * 5f, sway, 0f);
        }
    }

    Vector3 Avoid(Vector3 desired)
    {
        if (desired.sqrMagnitude < 0.01f) return desired;

        Vector3 origin = transform.position + Vector3.up * 0.9f + desired.normalized * 0.45f;
        RaycastHit hit;
        if (Physics.SphereCast(origin, 0.42f, desired, out hit, 1.7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Vector3 right = Quaternion.Euler(0f, 60f, 0f) * desired;
            Vector3 left = Quaternion.Euler(0f, -60f, 0f) * desired;
            bool rightClear = !Physics.SphereCast(origin, 0.42f, right, out hit, 1.7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool leftClear = !Physics.SphereCast(origin, 0.42f, left, out hit, 1.7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            if (rightClear) return (right + desired * 0.2f);
            if (leftClear) return (left + desired * 0.2f);

            Vector3 back = Quaternion.Euler(0f, 140f, 0f) * desired;
            return back;
        }
        return desired;
    }

    void Face(Vector3 flat, float speed)
    {
        if (flat.sqrMagnitude < 0.01f) return;
        var rot = Quaternion.LookRotation(new Vector3(flat.x, 0f, flat.z));
        transform.rotation = Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-speed * Time.deltaTime));
    }

    IEnumerator FireBurst(Vector3 aimPoint)
    {
        firing = true;
        int shots = Random.Range(2, 4);

        for (int i = 0; i < shots; i++)
        {
            if (IsDead || target == null) break;
            FireOnce();
            yield return new WaitForSeconds(0.1f);
        }

        nextShot = Time.time + fireInterval + Random.Range(-0.15f, 0.35f);
        firing = false;
    }

    void FireOnce()
    {
        Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up * 1.2f;
        Vector3 aim = target.position + Vector3.up * 1.1f;
        Vector3 dir = (aim - origin).normalized;

        float spread = Mathf.Lerp(6f, 0.8f, accuracy);
        dir = ApplySpread(dir, spread);

        fireKick = 1f;

        if (Effects.I != null) Effects.I.MuzzleFlash(origin, dir, 0.8f);
        if (AudioDirector.I != null) AudioDirector.I.PlayAt(AudioDirector.I.enemyShot, origin, 0.5f, Random.Range(0.92f, 1.08f));

        RaycastHit hit;
        Vector3 end = origin + dir * range;
        if (Physics.Raycast(origin, dir, out hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            end = hit.point;
            if (hit.collider != null && hit.collider.CompareTag("Player"))
            {
                if (PlayerHealth.I != null) PlayerHealth.I.TakeDamage(damage * Random.Range(0.85f, 1.15f));
                if (Effects.I != null) Effects.I.Impact(hit.point, hit.normal, true);
            }
            else if (Effects.I != null)
            {
                Effects.I.Impact(hit.point, hit.normal, false);
            }
        }

        if (Effects.I != null) Effects.I.Tracer(origin, end, new Color(1f, 0.35f, 0.2f), 0.03f);
    }

    static Color Mul(Color c, float k)
    {
        return new Color(c.r * k, c.g * k, c.b * k, c.a);
    }

    static Vector3 ApplySpread(Vector3 forward, float degrees)
    {
        float r = degrees * Mathf.Sqrt(Random.value);
        float a = Random.value * Mathf.PI * 2f;
        Vector3 right = Vector3.Cross(forward, Vector3.up).normalized;
        if (right.sqrMagnitude < 0.001f) right = Vector3.right;
        Vector3 up = Vector3.Cross(right, forward).normalized;
        return (forward + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * Mathf.Tan(r * Mathf.Deg2Rad)).normalized;
    }

    // ------------------------------------------------------------------ dano e morte

    public void TakeDamage(float amount, Vector3 point, Vector3 dir, bool head)
    {
        if (IsDead) return;

        health -= amount;
        flashT = 0.12f;

        if (!enraged && type == EnemyType.Boss && health > 0f && health <= maxHealth * 0.4f)
            Enrage();

        if (health <= 0f) Die(point, dir, head);
    }

    /// <summary>Fase de fúria do chefe: acelera, dispara mais depressa e bate mais forte.</summary>
    void Enrage()
    {
        enraged = true;
        speed *= 1.22f;
        fireInterval *= 0.78f;
        damage *= 1.15f;

        if (HUD.I != null) HUD.I.ShowBanner("SENTINELA EM FÚRIA", 2.6f);
        if (AudioDirector.I != null)
            AudioDirector.I.Play(AudioDirector.I.bossSpawn, 0.7f, 0.85f);
    }

    void Die(Vector3 point, Vector3 dir, bool head)
    {
        IsDead = true;
        All.Remove(this);
        if (Boss == this) Boss = null;

        if (GameManager.I != null) GameManager.I.OnEnemyKilled(head, type == EnemyType.Boss);

        foreach (var hb in GetComponentsInChildren<Hitbox>())
            hb.enabled = false;

        foreach (var col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        if (cc != null) cc.enabled = false;

        Pickup.DropFor(type, transform.position);

        if (legL != null) legL.localRotation = Quaternion.Euler(16f, 0f, 0f);
        if (legR != null) legR.localRotation = Quaternion.Euler(-8f, 0f, 0f);
        if (armGroup != null) armGroup.localRotation = Quaternion.Euler(26f, 0f, 0f);

        StartCoroutine(FallRoutine(dir));
    }

    IEnumerator FallRoutine(Vector3 dir)
    {
        Vector3 axis = Vector3.Cross(Vector3.up, dir.normalized);
        if (axis.sqrMagnitude < 0.01f) axis = Vector3.right;
        axis.Normalize();

        Quaternion start = transform.rotation;
        Quaternion end = Quaternion.AngleAxis(84f, axis) * start;

        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(start, end, Mathf.Clamp01(t / 0.5f));
            yield return null;
        }

        yield return new WaitForSeconds(5f);

        Vector3 scale0 = transform.localScale;
        float k = 0f;
        while (k < 1f)
        {
            k += Time.deltaTime * 2.2f;
            transform.localScale = Vector3.Lerp(scale0, new Vector3(scale0.x, 0.02f, scale0.z), k);
            yield return null;
        }

        Destroy(gameObject);
    }

    void OnDestroy()
    {
        All.Remove(this);
        if (Boss == this) Boss = null;
    }
}
