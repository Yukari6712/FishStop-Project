using System;
using UnityEngine;

public class SurvivalStats : MonoBehaviour
{
    [Header("Health (หน่วย)")]
    [Min(1)] public int maxHealth = 5;

    [Header("Max values")]
    public float maxStamina = 100f;

    [Header("Stamina")]
    public float staminaRegen = 14f;
    public float staminaRegenDelay = 1f;
    public float exhaustionRecoverAt = 25f;

    public int Health { get; private set; }
    public float Stamina { get; private set; }
    public bool IsDead { get; private set; }

    public int MaxHealth => maxHealth;
    public float Health01 => (float)Health / maxHealth;
    public float Stamina01 => Stamina / maxStamina;
    public bool CanSprint => !exhausted && Stamina > 0f;

    public event Action<int> OnDamaged;
    public event Action OnDied;

    bool exhausted;
    float lastDrainTime = -999f;

    void Awake()
    {
        Health = maxHealth;
        Stamina = maxStamina;
    }

    void Update()
    {
        if (IsDead) return;

        if (Time.time - lastDrainTime > staminaRegenDelay)
            Stamina = Mathf.Min(maxStamina, Stamina + staminaRegen * Time.deltaTime);

        if (exhausted && Stamina >= exhaustionRecoverAt)
            exhausted = false;
    }

    public void DrainStamina(float amount)
    {
        Stamina = Mathf.Max(0f, Stamina - amount);
        lastDrainTime = Time.time;
        if (Stamina <= 0f) exhausted = true;
    }

    public void Damage(int units = 1)
    {
        if (IsDead || units <= 0) return;
        Health = Mathf.Max(0, Health - units);
        OnDamaged?.Invoke(units);
        SfxBank.Play(SfxId.Hurt);
        if (Health <= 0)
        {
            IsDead = true;
            OnDied?.Invoke();
        }
    }

    public void Restore(int health, float stamina)
    {
        if (IsDead) return;
        Health = Mathf.Clamp(Health + health, 0, maxHealth);
        Stamina = Mathf.Clamp(Stamina + stamina, 0f, maxStamina);
    }

    public void LoadState(int savedHealth)
    {
        Health = Mathf.Clamp(savedHealth, 1, maxHealth);
        Stamina = maxStamina;
        exhausted = false;
    }
}
