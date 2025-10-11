using UnityEngine;
using System.Collections;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth = 100;

    [Header("Shield Settings")]
    [SerializeField] private int maxShield = 50;
    [SerializeField] private int currentShield = 50;

    [Header("Regeneration Settings")]
    [SerializeField] private float healthRegenDelay = 10f;
    [SerializeField] private float healthRegenRate = 0.2f;
    [SerializeField] private float healthRegenTickTime = 0.1f;

    [Header("Abyssal Corruption")]
    [SerializeField, Range(0, 100)] private int abyssalCorruption = 0;

    private float lastDamageTime;
    private Coroutine regenCoroutine;

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public int MaxShield => maxShield;
    public int CurrentShield => currentShield;
    public int AbyssalCorruption => abyssalCorruption;

    public int EffectiveMaxHealth => Mathf.Max(maxHealth - abyssalCorruption, 1);

    private void Start()
    {
        currentHealth = Mathf.Clamp(currentHealth, 0, EffectiveMaxHealth);
        currentShield = Mathf.Clamp(currentShield, 0, maxShield);
        lastDamageTime = Time.time;
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0) return;

        lastDamageTime = Time.time;

        if (regenCoroutine != null)
        {
            StopCoroutine(regenCoroutine);
            regenCoroutine = null;
        }

        if (currentShield > 0)
        {
            int shieldDamage = Mathf.Min(amount, currentShield);
            currentShield -= shieldDamage;
            amount -= shieldDamage;
        }

        if (amount > 0)
        {
            currentHealth -= amount;
            currentHealth = Mathf.Max(currentHealth, 0);

            if (currentHealth == 0)
            {
                Die();
            }
        }

        regenCoroutine = StartCoroutine(HealthRegenAfterDelay());
    }

    public void Heal(int amount)
    {
        if (amount <= 0) return;

        currentHealth = Mathf.Min(currentHealth + amount, EffectiveMaxHealth);
    }

    private IEnumerator HealthRegenAfterDelay()
    {
        yield return new WaitForSeconds(healthRegenDelay);

        while (currentHealth < EffectiveMaxHealth)
        {
            currentHealth += Mathf.CeilToInt(healthRegenRate);
            currentHealth = Mathf.Min(currentHealth, EffectiveMaxHealth);

            yield return new WaitForSeconds(healthRegenTickTime);
        }

        regenCoroutine = null;
    }

    private void Die()
    {
        Debug.Log("Player died!");
    }

    public void SetMaxHealth(int maxHp)
    {
        maxHealth = maxHp;
        currentHealth = Mathf.Min(currentHealth, EffectiveMaxHealth);
    }

    public void SetCurrentHealth(int currentHp)
    {
        currentHealth = Mathf.Clamp(currentHp, 0, EffectiveMaxHealth);
    }

    public void SetMaxShield(int maxSh)
    {
        maxShield = maxSh;
        currentShield = Mathf.Min(currentShield, maxShield);
    }

    public void SetCurrentShield(int currentSh)
    {
        currentShield = Mathf.Clamp(currentSh, 0, maxShield);
    }

    public void SetAbyssalCorruption(int value)
    {
        abyssalCorruption = Mathf.Clamp(value, 0, maxHealth - 1);
        currentHealth = Mathf.Min(currentHealth, EffectiveMaxHealth);
    }

    public void ModifyAbyssalCorruption(int delta)
    {
        SetAbyssalCorruption(abyssalCorruption + delta);
    }
}
