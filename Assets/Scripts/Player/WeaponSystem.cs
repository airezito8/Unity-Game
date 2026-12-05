using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponDef
{
    public string name = "RIFLE";
    public bool automatic = true;
    public bool pistol;
    public float damage = 26f;
    public float rpm = 720f;
    public float range = 150f;
    public int magSize = 30;
    public int reserveMax = 240;
    public float spreadHip = 1.9f;
    public float spreadAds = 0.22f;
    public float reloadTime = 2.1f;
    public float recoilPitch = 0.85f;
    public float recoilYaw = 0.35f;
    public float soundPitch = 1f;
    public Color tracerColor = new Color(1f, 0.85f, 0.45f);
    public Color bodyColor = new Color(0.13f, 0.14f, 0.15f);
    public Color accentColor = new Color(0.22f, 0.23f, 0.25f);
    public float modelScale = 1f;
    public int pellets = 1;
}

/// <summary>Sistema de armas: modelos procedurais, tiro hitscan, munição, recarga, mira e troca.</summary>
public class WeaponSystem : MonoBehaviour
{
    public static WeaponSystem I;

    public Camera cam;

    readonly List<WeaponDef> defs = new List<WeaponDef>();
    int[] mags;
    int[] reserves;
    int current = -1;

    Transform viewRoot;
    GameObject[] models;
    Transform[] muzzles;
    float[] kick;

    readonly List<Material> handSleeves = new List<Material>();
    readonly List<Material> handGloves = new List<Material>();
    readonly List<Material> handGloveLights = new List<Material>();

    float nextFire;
    bool reloading;
    bool switching;
    float switchT;
    float adsT;
    float fireKick;
    float swayT;
    Vector2 sway;
    bool triggerWasDown;

    public WeaponDef CurrentDef { get { return current >= 0 ? defs[current] : null; } }
    public int MagAmmo { get { return current >= 0 ? mags[current] : 0; } }
    public int ReserveAmmo { get { return current >= 0 ? reserves[current] : 0; } }
    public bool Reloading { get { return reloading; } }
    public float AdsT { get { return adsT; } }

    public int MaxGrenades = 2;
    public int Grenades = 2;
    public int GrenadeCount { get { return Grenades; } }

    float nextGrenade;

    /// <summary>Abertura atual da mira em graus (usada pelo HUD).</summary>
    public float CurrentSpread
    {
        get
        {
            var d = CurrentDef;
            if (d == null) return 1f;
            float move = FPSController.I != null ? Mathf.Clamp01(FPSController.I.HorizontalSpeed / 8f) : 0f;
            float s = Mathf.Lerp(d.spreadHip, d.spreadAds, adsT);
            s += move * 1.6f * (1f - adsT * 0.6f);
            if (FPSController.I != null && FPSController.I.IsSprinting) s += 2.2f;
            return s;
        }
    }

    void Awake()
    {
        I = this;
        BuildDefs();
        int n = defs.Count;
        mags = new int[n];
        reserves = new int[n];
        models = new GameObject[n];
        muzzles = new Transform[n];
        kick = new float[n];

        for (int i = 0; i < n; i++)
        {
            mags[i] = defs[i].magSize;
            reserves[i] = defs[i].reserveMax;
        }
    }

    void BuildDefs()
    {
        defs.Clear();

        var rifle = new WeaponDef
        {
            name = "M4 CARBINE",
            automatic = true,
            damage = 27f,
            rpm = 730f,
            magSize = 30,
            reserveMax = 240,
            spreadHip = 1.7f,
            spreadAds = 0.2f,
            reloadTime = 2.1f,
            recoilPitch = 0.9f,
            recoilYaw = 0.4f,
            tracerColor = new Color(1f, 0.86f, 0.5f),
            bodyColor = new Color(0.12f, 0.13f, 0.14f),
            accentColor = new Color(0.2f, 0.21f, 0.22f),
            modelScale = 1f,
            soundPitch = 1f
        };
        defs.Add(rifle);

        var smg = new WeaponDef
        {
            name = "MP-9",
            automatic = true,
            damage = 19f,
            rpm = 900f,
            magSize = 35,
            reserveMax = 315,
            spreadHip = 2.3f,
            spreadAds = 0.42f,
            reloadTime = 1.85f,
            recoilPitch = 0.62f,
            recoilYaw = 0.5f,
            tracerColor = new Color(1f, 0.8f, 0.35f),
            bodyColor = new Color(0.1f, 0.11f, 0.12f),
            accentColor = new Color(0.28f, 0.14f, 0.1f),
            modelScale = 0.88f,
            soundPitch = 1.12f
        };
        defs.Add(smg);

        var pistol = new WeaponDef
        {
            name = "DESERT .50",
            automatic = false,
            pistol = true,
            damage = 62f,
            rpm = 280f,
            magSize = 7,
            reserveMax = 56,
            spreadHip = 1.6f,
            spreadAds = 0.28f,
            reloadTime = 2.3f,
            recoilPitch = 2.1f,
            recoilYaw = 0.7f,
            tracerColor = new Color(1f, 0.9f, 0.6f),
            bodyColor = new Color(0.17f, 0.18f, 0.2f),
            accentColor = new Color(0.09f, 0.09f, 0.1f),
            modelScale = 0.8f,
            soundPitch = 0.82f
        };
        defs.Add(pistol);

        var shotgun = new WeaponDef
        {
            name = "M-870 BREACHER",
            automatic = false,
            damage = 15f,
            rpm = 78f,
            range = 45f,
            magSize = 6,
            reserveMax = 48,
            spreadHip = 5.4f,
            spreadAds = 3.6f,
            reloadTime = 2.9f,
            recoilPitch = 2.6f,
            recoilYaw = 1.1f,
            tracerColor = new Color(1f, 0.72f, 0.35f),
            bodyColor = new Color(0.14f, 0.13f, 0.12f),
            accentColor = new Color(0.26f, 0.2f, 0.15f),
            modelScale = 1.02f,
            soundPitch = 0.72f,
            pellets = 9
        };
        defs.Add(shotgun);
    }

    void Start()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        viewRoot = new GameObject("Viewmodel").transform;
        viewRoot.SetParent(cam.transform, false);
        viewRoot.localPosition = new Vector3(0.26f, -0.2f, 0.42f);

        for (int i = 0; i < defs.Count; i++)
        {
            models[i] = BuildModel(defs[i], out muzzles[i]);
            models[i].SetActive(false);
        }

        Equip(0, true);
    }

    GameObject BuildModel(WeaponDef def, out Transform muzzle)
    {
        var root = new GameObject(def.name + "_Model");
        root.transform.SetParent(viewRoot, false);
        root.transform.localScale = Vector3.one * def.modelScale;

        var dark = Mat.Lit(def.bodyColor, 0.35f, 0.55f);
        var mid = Mat.Lit(def.accentColor, 0.3f, 0.35f);
        var glow = Mat.Glow(new Color(1f, 0.15f, 0.1f));

        if (def.pellets > 1)
        {
            // espingarda: cano duplo, guarda-mão deslizante e coronha
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.015f, 0.16f), new Vector3(0.078f, 0.095f, 0.5f), dark);
            Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0.6f), new Vector3(0.03f, 0.24f, 0.03f), mid, new Vector3(90f, 0f, 0f));
            Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.035f, 0.58f), new Vector3(0.026f, 0.2f, 0.026f), dark, new Vector3(90f, 0f, 0f));
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.05f, 0.34f), new Vector3(0.088f, 0.07f, 0.22f), mid);
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.02f, -0.18f), new Vector3(0.082f, 0.12f, 0.3f), mid, new Vector3(-6f, 0f, 0f));
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.1f, -0.36f), new Vector3(0.088f, 0.13f, 0.16f), dark, new Vector3(-14f, 0f, 0f));
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.078f, 0.05f), new Vector3(0.03f, 0.03f, 0.05f), glow);
        }
        else if (!def.pistol)
        {
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0.1f), new Vector3(0.072f, 0.105f, 0.42f), dark);
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0.38f), new Vector3(0.058f, 0.075f, 0.3f), mid);
            Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.005f, 0.58f), new Vector3(0.022f, 0.1f, 0.022f), dark, new Vector3(90f, 0f, 0f));
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.135f, 0.03f), new Vector3(0.055f, 0.17f, 0.1f), mid, new Vector3(12f, 0f, 0f));
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.1f, -0.09f), new Vector3(0.045f, 0.14f, 0.07f), dark, new Vector3(-16f, 0f, 0f));
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.015f, -0.21f), new Vector3(0.05f, 0.085f, 0.2f), mid);
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.085f, 0.06f), new Vector3(0.028f, 0.045f, 0.09f), dark);
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.105f, 0.02f), new Vector3(0.02f, 0.02f, 0.02f), glow);
        }
        else
        {
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.04f, 0.12f), new Vector3(0.05f, 0.06f, 0.3f), mid);
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.06f), new Vector3(0.048f, 0.05f, 0.18f), dark);
            Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.045f, 0.26f), new Vector3(0.018f, 0.015f, 0.018f), dark, new Vector3(90f, 0f, 0f));
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.06f, -0.02f), new Vector3(0.045f, 0.16f, 0.07f), dark, new Vector3(12f, 0f, 0f));
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.075f, 0.24f), new Vector3(0.014f, 0.018f, 0.014f), glow);
        }

        AddHands(root.transform, def);

        muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(root.transform, false);
        muzzle.localPosition = new Vector3(0f, 0.02f, def.pellets > 1 ? 0.8f : (def.pistol ? 0.3f : 0.66f));
        return root;
    }

    /// <summary>Mãos enluvadas e antebraços que seguram a arma (primeira pessoa).</summary>
    void AddHands(Transform root, WeaponDef def)
    {
        var op = OperatorCatalog.Current;
        var sleeve = Mat.Lit(op.uniform, 0.1f, 0f);
        var glove = Mat.Lit(op.glove, 0.25f, 0f);
        var gloveLight = Mat.Lit(op.gloveLight, 0.2f, 0f);
        handSleeves.Add(sleeve);
        handGloves.Add(glove);
        handGloveLights.Add(gloveLight);

        // mão direita no punho + antebraço
        Vector3 grip = def.pistol ? new Vector3(0.02f, -0.055f, -0.02f) : new Vector3(0.02f, -0.135f, 0.03f);
        Part(root, PrimitiveType.Cube, grip, new Vector3(0.075f, 0.1f, 0.09f), glove);
        Part(root, PrimitiveType.Cube, grip + new Vector3(0f, -0.035f, 0.03f), new Vector3(0.06f, 0.05f, 0.06f), gloveLight);
        Part(root, PrimitiveType.Cube, grip + new Vector3(0.035f, -0.13f, -0.1f), new Vector3(0.1f, 0.09f, 0.3f), sleeve, new Vector3(18f, -8f, 0f));

        if (!def.pistol)
        {
            // mão esquerda no guarda-mão
            Vector3 fore = new Vector3(-0.015f, -0.02f, 0.34f);
            Part(root, PrimitiveType.Cube, fore, new Vector3(0.08f, 0.08f, 0.11f), glove);
            Part(root, PrimitiveType.Cube, fore + new Vector3(0f, -0.045f, 0f), new Vector3(0.07f, 0.05f, 0.09f), gloveLight);
            Part(root, PrimitiveType.Cube, fore + new Vector3(-0.02f, -0.11f, -0.14f), new Vector3(0.1f, 0.09f, 0.34f), sleeve, new Vector3(20f, 26f, 0f));
        }
        else
        {
            // empunhadura a duas mãos na pistola
            Vector3 fore = new Vector3(-0.035f, -0.075f, 0f);
            Part(root, PrimitiveType.Cube, fore, new Vector3(0.075f, 0.07f, 0.1f), glove);
            Part(root, PrimitiveType.Cube, fore + new Vector3(-0.02f, -0.1f, -0.13f), new Vector3(0.09f, 0.08f, 0.3f), sleeve, new Vector3(16f, 24f, 0f));
        }
    }

    static Transform Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Vector3? euler = null)
    {
        var go = GameObject.CreatePrimitive(type);
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
        var rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.layer = 2;
        return go.transform;
    }

    void Update()
    {
        if (cam == null || viewRoot == null) return;
        if (GameManager.I == null || GameManager.I.State != GameState.Playing)
        {
            adsT = Mathf.MoveTowards(adsT, 0f, Time.deltaTime * 6f);
            if (FPSController.I != null) FPSController.I.AdsAmount = adsT;
            return;
        }

        HandleSwitch();
        HandleAim();
        HandleReload();
        HandleFire();
        HandleGrenade();
        AnimateViewmodel();
    }

    void HandleSwitch()
    {
        int slot = InputReader.WeaponSlotPressed;
        if (slot > 0 && slot - 1 != current && slot - 1 < defs.Count)
        {
            Equip(slot - 1, false);
            return;
        }

        int scroll = InputReader.ScrollStep;
        if (scroll != 0 && defs.Count > 0)
        {
            int next = current + scroll;
            if (next < 0) next = defs.Count - 1;
            if (next >= defs.Count) next = 0;
            Equip(next, false);
        }
    }

    void HandleAim()
    {
        var def = CurrentDef;
        if (def == null) return;
        bool wantAds = InputReader.AdsHeld && !reloading && !switching && !(FPSController.I != null && FPSController.I.IsSprinting);
        adsT = Mathf.MoveTowards(adsT, wantAds ? 1f : 0f, Time.deltaTime * (wantAds ? 6.5f : 8f));
        if (FPSController.I != null) FPSController.I.AdsAmount = adsT;
    }

    void HandleReload()
    {
        var def = CurrentDef;
        if (def == null || reloading || switching) return;

        if (InputReader.ReloadPressed && mags[current] < def.magSize && reserves[current] > 0)
            StartCoroutine(ReloadRoutine());
        else if (mags[current] <= 0 && InputReader.FireDown)
        {
            if (reserves[current] > 0) StartCoroutine(ReloadRoutine());
            else if (AudioDirector.I != null) AudioDirector.I.Play(AudioDirector.I.dryFire, 0.5f);
        }
    }

    void HandleGrenade()
    {
        if (!InputReader.GrenadePressed || Grenades <= 0) return;
        if (reloading || switching || Time.time < nextGrenade) return;

        Grenades--;
        nextGrenade = Time.time + 0.85f;

        Vector3 origin = cam.transform.position + cam.transform.forward * 0.45f - Vector3.up * 0.08f;
        Vector3 velocity = cam.transform.forward * 13.5f + Vector3.up * 3.2f;
        if (FPSController.I != null)
            velocity += FPSController.I.transform.forward * (FPSController.I.HorizontalSpeed * 0.35f);

        Grenade.Spawn(origin, velocity);

        if (AudioDirector.I != null) AudioDirector.I.Play(AudioDirector.I.reloadOut, 0.3f, 1.3f);
        fireKick = Mathf.Min(1.4f, fireKick + 0.22f);
    }

    /// <summary>Recarrega granadas (máximo limitado).</summary>
    public void AddGrenade(int amount)
    {
        Grenades = Mathf.Min(MaxGrenades, Grenades + amount);
    }

    void HandleFire()
    {
        var def = CurrentDef;
        if (def == null || reloading || switching) return;

        bool wantFire = def.automatic ? InputReader.FireHeld : InputReader.FireDown;

        if (!wantFire)
        {
            if (mags[current] <= 0 && triggerWasDown && reserves[current] > 0) StartCoroutine(ReloadRoutine());
            triggerWasDown = false;
            return;
        }

        triggerWasDown = true;

        if (Time.time < nextFire) return;

        if (mags[current] <= 0)
        {
            if (reserves[current] > 0) StartCoroutine(ReloadRoutine());
            else if (AudioDirector.I != null) AudioDirector.I.Play(AudioDirector.I.dryFire, 0.5f);
            nextFire = Time.time + 0.35f;
            return;
        }

        nextFire = Time.time + 60f / Mathf.Max(30f, def.rpm);
        Shoot(def);
    }

    void Shoot(WeaponDef def)
    {
        mags[current]--;

        Vector3 origin = cam.transform.position;
        Vector3 forward = cam.transform.forward;
        float spread = CurrentSpread;
        Vector3 muzzlePos = muzzles[current].position;

        int pellets = Mathf.Max(1, def.pellets);
        for (int i = 0; i < pellets; i++)
        {
            Vector3 dir = ApplySpread(forward, spread);
            Vector3 endPoint = origin + dir * def.range;

            RaycastHit hit;
            if (Physics.Raycast(origin, dir, out hit, def.range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                endPoint = hit.point;
                var hb = hit.collider.GetComponent<Hitbox>();
                if (hb != null && hb.owner != null && !hb.owner.IsDead)
                {
                    float boost = PlayerHealth.I != null ? PlayerHealth.I.DamageMultiplier : 1f;
                    float dmg = def.damage * boost * (hb.head ? 2.3f : 1f) * Random.Range(0.93f, 1.07f);
                    hb.owner.TakeDamage(dmg, hit.point, dir, hb.head);

                    if (Effects.I != null) Effects.I.Impact(hit.point, hit.normal, true);
                    if (HUD.I != null) HUD.I.Hitmarker(hb.head);
                    if (AudioDirector.I != null)
                        AudioDirector.I.Play(hb.head ? AudioDirector.I.headshot : AudioDirector.I.hitmarker, 0.55f, Random.Range(1f, 1.12f));
                }
                else
                {
                    if (Effects.I != null) Effects.I.Impact(hit.point, hit.normal, false);
                }
            }

            if (i < 2 && Effects.I != null) Effects.I.Tracer(muzzlePos, endPoint, def.tracerColor);
        }

        if (Effects.I != null) Effects.I.MuzzleFlash(muzzlePos, forward, def.pistol ? 0.8f : 1f);

        if (AudioDirector.I != null)
        {
            AudioClip clip = def.pistol ? AudioDirector.I.shotPistol : (def.name == "MP-9" ? AudioDirector.I.shotSmg : AudioDirector.I.shotRifle);
            AudioDirector.I.Play(clip, 0.55f, def.soundPitch * Random.Range(0.96f, 1.04f));
        }


        float adsScale = Mathf.Lerp(1f, 0.62f, adsT);
        if (FPSController.I != null)
        {
            FPSController.I.AddRecoil(def.recoilPitch * adsScale * Random.Range(0.85f, 1.15f),
                                     def.recoilYaw * Random.Range(-1f, 1f));
            FPSController.I.AddShake(def.pistol ? 0.22f : 0.12f);
        }

        fireKick = Mathf.Min(1.4f, fireKick + (def.pistol ? 0.9f : 0.45f));
        sway += new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(0f, 1.8f));
    }

    static Vector3 ApplySpread(Vector3 forward, float degrees)
    {
        float r = degrees * Mathf.Sqrt(Random.value);
        float a = Random.value * Mathf.PI * 2f;
        Vector3 right = Vector3.Cross(forward, Vector3.up).normalized;
        if (right.sqrMagnitude < 0.001f) right = Vector3.right;
        Vector3 up = Vector3.Cross(right, forward).normalized;
        Vector3 dir = forward + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * Mathf.Tan(r * Mathf.Deg2Rad);
        return dir.normalized;
    }

    IEnumerator ReloadRoutine()
    {
        var def = CurrentDef;
        reloading = true;
        if (AudioDirector.I != null) AudioDirector.I.Play(AudioDirector.I.reloadIn, 0.45f, Random.Range(0.95f, 1.05f));

        yield return new WaitForSeconds(def.reloadTime * 0.55f);
        if (AudioDirector.I != null) AudioDirector.I.Play(AudioDirector.I.reloadOut, 0.45f);

        yield return new WaitForSeconds(def.reloadTime * 0.45f);

        int need = def.magSize - mags[current];
        int take = Mathf.Min(need, reserves[current]);
        mags[current] += take;
        reserves[current] -= take;
        reloading = false;
    }

    void Equip(int index, bool instant)
    {
        if (index < 0 || index >= defs.Count || models == null) return;

        if (current >= 0 && models[current] != null) models[current].SetActive(false);
        current = index;
        if (models[current] != null) models[current].SetActive(true);

        reloading = false;
        StopAllCoroutines();

        if (instant)
        {
            switching = false;
            switchT = 0f;
        }
        else
        {
            StartCoroutine(SwitchRoutine());
            if (AudioDirector.I != null) AudioDirector.I.Play(AudioDirector.I.switchWeapon, 0.4f);
        }
    }

    IEnumerator SwitchRoutine()
    {
        switching = true;
        switchT = 0f;
        while (switchT < 0.4f)
        {
            switchT += Time.deltaTime;
            yield return null;
        }
        switching = false;
    }

    void AnimateViewmodel()
    {
        var def = CurrentDef;
        if (def == null) return;

        bool sprinting = FPSController.I != null && FPSController.I.IsSprinting;
        float switchDip = switching ? Mathf.Sin(Mathf.Clamp01(switchT / 0.4f) * Mathf.PI) : 0f;
        float reloadDip = reloading ? 1f : 0f;

        Vector3 hip = new Vector3(0.26f, -0.2f, 0.42f);
        Vector3 ads = new Vector3(0f, -0.145f, 0.34f);
        Vector3 target = Vector3.Lerp(hip, ads, adsT);

        if (sprinting) target += new Vector3(0.05f, -0.12f, -0.1f);
        target.y -= switchDip * 0.28f;
        target.y -= reloadDip * 0.1f;
        target.z -= reloadDip * 0.03f;

        float speed = FPSController.I != null ? FPSController.I.HorizontalSpeed : 0f;
        float bobAmp = Mathf.Lerp(0.014f, 0.004f, adsT);
        Vector3 bob = new Vector3(
            Mathf.Sin(Time.time * 2.4f) * bobAmp * Mathf.Clamp01(speed / 6f),
            Mathf.Abs(Mathf.Sin(Time.time * 4.8f)) * bobAmp * Mathf.Clamp01(speed / 6f),
            0f);

        fireKick = Mathf.MoveTowards(fireKick, 0f, Time.deltaTime * 7f);
        Vector3 kickOffset = new Vector3(0f, fireKick * 0.012f, -fireKick * 0.055f);

        swayT += Time.deltaTime;
        sway = Vector2.Lerp(sway, Vector2.zero, 1f - Mathf.Exp(-6f * Time.deltaTime));

        Vector3 swayOffset = new Vector3(sway.x * 0.0016f, sway.y * 0.0012f, 0f);

        Vector3 targetPos = target + bob + kickOffset + swayOffset;
        viewRoot.localPosition = Vector3.Lerp(viewRoot.localPosition, targetPos, 1f - Mathf.Exp(-14f * Time.deltaTime));

        float sprintTilt = sprinting ? 24f : 0f;
        float reloadTilt = reloadDip * 26f;
        Quaternion targetRot = Quaternion.Euler(
            -fireKick * 5.5f + reloadTilt * 0.5f,
            2.5f + sway.x * 0.4f,
            sprintTilt + switchDip * 20f + reloadTilt * 0.6f);
        viewRoot.localRotation = Quaternion.Slerp(viewRoot.localRotation, targetRot, 1f - Mathf.Exp(-12f * Time.deltaTime));
    }

    /// <summary>Recolore as mãos/antebraços quando o avatar muda no menu.</summary>
    public void ApplyOperatorLook()
    {
        var op = OperatorCatalog.Current;
        for (int i = 0; i < handSleeves.Count; i++) Recolor(handSleeves[i], op.uniform);
        for (int i = 0; i < handGloves.Count; i++) Recolor(handGloves[i], op.glove);
        for (int i = 0; i < handGloveLights.Count; i++) Recolor(handGloveLights[i], op.gloveLight);
    }

    static void Recolor(Material m, Color c)
    {
        if (m == null) return;
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
    }

    public void RefillAll()
    {
        for (int i = 0; i < defs.Count; i++)
        {
            mags[i] = defs[i].magSize;
            reserves[i] = defs[i].reserveMax;
        }

        Grenades = MaxGrenades;
    }

    /// <summary>Adiciona reserva a todas as armas (fração do máximo de cada uma).</summary>
    public void AddReserve(float fraction)
    {
        if (reserves == null || defs.Count == 0) return;
        for (int i = 0; i < defs.Count; i++)
        {
            int add = Mathf.CeilToInt(defs[i].reserveMax * fraction);
            reserves[i] = Mathf.Min(defs[i].reserveMax, reserves[i] + add);
        }
    }
}
