using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth I;

    public float maxHealth = 100f;
    public float health = 100f;
    public float regenDelay = 6f;
    public float regenRate = 9f;

    public float maxArmor = 100f;
    public float armor;

    float lastHitTime;
    float boostUntil;
    public bool IsDead { get; private set; }

    /// <summary>Bónus de dano temporário da adrenalina.</summary>
    public float DamageMultiplier { get { return Time.time < boostUntil ? 1.3f : 1f; } }
    public bool Boosted { get { return Time.time < boostUntil; } }
    public float BoostSecondsLeft { get { return Mathf.Max(0f, boostUntil - Time.time); } }
    public float ArmorFraction { get { return maxArmor > 0f ? Mathf.Clamp01(armor / maxArmor) : 0f; } }

    void Awake()
    {
        I = this;
        health = maxHealth;
        armor = 0f;
    }

    void Update()
    {
        if (IsDead) return;
        if (GameManager.I == null || GameManager.I.State != GameState.Playing) return;

        if (Time.time - lastHitTime > regenDelay && health < maxHealth)
            health = Mathf.Min(maxHealth, health + regenRate * Time.deltaTime);
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || GameManager.I == null || GameManager.I.State != GameState.Playing) return;

        // a placa balística absorve 60% do dano enquanto tiver carga
        float absorbed = 0f;
        if (armor > 0f)
        {
            absorbed = Mathf.Min(armor, amount * 0.6f);
            armor -= absorbed;
        }

        health -= amount - absorbed;
        lastHitTime = Time.time;

        if (HUD.I != null) HUD.I.FlashDamage(0.55f, amount / 30f);
        if (FPSController.I != null) FPSController.I.AddShake(0.35f);
        if (AudioDirector.I != null) AudioDirector.I.Play(AudioDirector.I.hurt, 0.45f, Random.Range(0.9f, 1.1f));

        if (health <= 0f)
        {
            health = 0f;
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        health = Mathf.Min(maxHealth, health + amount);
    }

    public void HealFull()
    {
        health = maxHealth;
    }

    /// <summary>Adiciona carga à placa balística (item ESCUDO).</summary>
    public void AddArmor(float amount)
    {
        if (IsDead) return;
        armor = Mathf.Min(maxArmor, armor + amount);
    }

    /// <summary>Ativa o bónus de dano da adrenalina durante alguns segundos.</summary>
    public void Adrenaline(float seconds)
    {
        if (IsDead) return;
        boostUntil = Mathf.Max(boostUntil, Time.time + seconds);
    }

    void Die()
    {
        IsDead = true;
        if (AudioDirector.I != null) AudioDirector.I.Play(AudioDirector.I.death, 0.8f);
        if (GameManager.I != null) GameManager.I.GameOver();
    }
}
