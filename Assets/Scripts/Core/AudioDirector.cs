using UnityEngine;

/// <summary>
/// Todos os sons do jogo são gerados por código (sem assets de áudio).
/// </summary>
[DefaultExecutionOrder(-60)]
public class AudioDirector : MonoBehaviour
{
    public static AudioDirector I;

    const int SampleRate = 44100;

    AudioSource[] pool;
    int next;

    public AudioClip shotRifle;
    public AudioClip shotSmg;
    public AudioClip shotPistol;
    public AudioClip enemyShot;
    public AudioClip hitmarker;
    public AudioClip headshot;
    public AudioClip reloadIn;
    public AudioClip reloadOut;
    public AudioClip dryFire;
    public AudioClip hurt;
    public AudioClip death;
    public AudioClip waveStart;
    public AudioClip waveClear;
    public AudioClip footstep;
    public AudioClip switchWeapon;
    public AudioClip pickup;
    public AudioClip explosion;
    public AudioClip chargerBeep;
    public AudioClip bossSpawn;

    void Awake()
    {
        I = this;

        pool = new AudioSource[16];
        for (int i = 0; i < pool.Length; i++)
        {
            var go = new GameObject("Voice" + i);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            pool[i] = src;
        }

        shotRifle = Gunshot("shot_rifle", 0.32f, 26f, 95f, 14f, 1.0f, 1337);
        shotSmg = Gunshot("shot_smg", 0.24f, 34f, 130f, 20f, 0.85f, 4242);
        shotPistol = Gunshot("shot_pistol", 0.38f, 18f, 70f, 10f, 1.05f, 90210);
        enemyShot = Gunshot("shot_enemy", 0.30f, 30f, 110f, 16f, 0.8f, 777);

        hitmarker = Tone("hitmarker", 0.07f, 2100f, 60f, 0.35f, 0.55f);
        headshot = Tone("headshot", 0.12f, 1750f, 22f, 0.4f, 0.9f);
        dryFire = Click("dry", 0.05f, 0.35f, 8181);

        reloadIn = Mechanical("reload_in", 0.14f, 220f, 0.5f, 1101);
        reloadOut = Mechanical("reload_out", 0.16f, 160f, 0.55f, 2202);
        switchWeapon = Mechanical("switch", 0.12f, 300f, 0.45f, 3303);
        footstep = Mechanical("step", 0.10f, 90f, 0.22f, 4404);

        hurt = Tone("hurt", 0.28f, 120f, 9f, 0.5f, 0.5f);
        death = Tone("death", 1.1f, 70f, 3.2f, 0.55f, 0.5f);

        waveStart = Tone2("wave_start", 0.9f, 220f, 330f, 2.2f, 0.45f);
        waveClear = Tone2("wave_clear", 1.2f, 330f, 495f, 1.6f, 0.4f);

        pickup = Tone2("pickup", 0.2f, 780f, 1320f, 7f, 0.4f);
        chargerBeep = Tone("charger_beep", 0.1f, 1500f, 30f, 0.35f, 0.5f);
        bossSpawn = Tone2("boss_spawn", 1.5f, 95f, 38f, 1.3f, 0.55f);
        explosion = Gunshot("explosion", 0.9f, 4.5f, 42f, 3.2f, 1.2f, 5150);
    }

    static AudioClip Make(string name, float seconds, System.Func<float, int, float> gen)
    {
        int n = Mathf.Max(64, Mathf.RoundToInt(seconds * SampleRate));
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float v = gen(t, i);
            data[i] = Mathf.Clamp(v, -1f, 1f);
        }
        var clip = AudioClip.Create(name, n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Gunshot(string name, float dur, float noiseDecay, float toneHz, float toneDecay, float gain, int seed)
    {
        var rnd = new System.Random(seed);
        float lp = 0f;
        return Make(name, dur, (t, i) =>
        {
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp = Mathf.Lerp(lp, white, 0.55f);
            float body = lp * Mathf.Exp(-t * noiseDecay);
            float crack = white * Mathf.Exp(-t * 120f);
            float thump = Mathf.Sin(2f * Mathf.PI * toneHz * t) * Mathf.Exp(-t * toneDecay);
            return (body * 0.75f + thump * 0.65f + crack * 0.25f) * gain;
        });
    }

    static AudioClip Tone(string name, float dur, float hz, float decay, float amp, float gain)
    {
        return Make(name, dur, (t, i) =>
        {
            float env = Mathf.Exp(-t * decay);
            float s = Mathf.Sin(2f * Mathf.PI * hz * t) * env * amp;
            float click = Mathf.Sin(2f * Mathf.PI * 90f * t) * Mathf.Exp(-t * 40f) * 0.3f;
            return (s + click) * gain;
        });
    }

    static AudioClip Tone2(string name, float dur, float hzA, float hzB, float decay, float gain)
    {
        return Make(name, dur, (t, i) =>
        {
            float f = Mathf.Lerp(hzA, hzB, Mathf.Clamp01(t / dur));
            float env = Mathf.Exp(-t * decay) * Mathf.Clamp01(t * 30f);
            return Mathf.Sin(2f * Mathf.PI * f * t) * env * gain;
        });
    }

    static AudioClip Click(string name, float dur, float gain, int seed)
    {
        var rnd = new System.Random(seed);
        return Make(name, dur, (t, i) =>
        {
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            return white * Mathf.Exp(-t * 300f) * gain;
        });
    }

    static AudioClip Mechanical(string name, float dur, float hz, float gain, int seed)
    {
        var rnd = new System.Random(seed);
        return Make(name, dur, (t, i) =>
        {
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            float env = Mathf.Exp(-t * 55f);
            float clack = Mathf.Sin(2f * Mathf.PI * hz * t) * Mathf.Exp(-t * 90f);
            return (white * 0.5f + clack * 0.8f) * env * gain;
        });
    }

    public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || pool == null) return;
        var src = pool[next];
        next = (next + 1) % pool.Length;
        src.transform.position = Vector3.zero;
        src.spatialBlend = 0f;
        src.clip = clip;
        src.volume = Mathf.Clamp01(volume) * GameSettings.EffectsVolume;
        src.pitch = Mathf.Clamp(pitch, 0.4f, 2.2f);
        src.Play();
    }

    public void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || pool == null) return;
        var src = pool[next];
        next = (next + 1) % pool.Length;
        src.transform.position = position;
        src.spatialBlend = 0.85f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 6f;
        src.maxDistance = 90f;
        src.clip = clip;
        src.volume = Mathf.Clamp01(volume) * GameSettings.EffectsVolume;
        src.pitch = Mathf.Clamp(pitch, 0.4f, 2.2f);
        src.Play();
    }
}
