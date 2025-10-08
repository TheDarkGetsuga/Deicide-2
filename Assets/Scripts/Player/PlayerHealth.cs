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
    [SerializeField] private float healthRegenDelay = 10f;    // Seconds after last damage to start regen
    [SerializeField] private float healthRegenRate = 0.2f;    // Health per tick
    [SerializeField] private float healthRegenTickTime = 0.1f; // Time between regen ticks

    [Header("Abyssal Corruption")]
    [SerializeField, Range(0, 100)] private int abyssalCorruption = 0; // Reduces effective max health

    private float lastDamageTime;
    private Coroutine regenCoroutine;

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public int MaxShield => maxShield;
    public int CurrentShield => currentShield;
    public int AbyssalCorruption => abyssalCorruption;

    /// <summary>
    /// Effective maximum health after applying abyssal corruption
    /// </summary>
    public int EffectiveMaxHealth => Mathf.Max(maxHealth - abyssalCorruption, 1);

    private void Start()
    {
        currentHealth = Mathf.Clamp(currentHealth, 0, EffectiveMaxHealth);
        currentShield = Mathf.Clamp(currentShield, 0, maxShield);
        lastDamageTime = Time.time;
    }

    /// <summary>
    /// Apply damage to the shield first, then health.
    /// </summary>
    /// <param name="amount">Amount of damage</param>
    public void TakeDamage(int amount)
    {
        if (amount <= 0) return;

        lastDamageTime = Time.time;

        // Stop regen if running
        if (regenCoroutine != null)
        {
            StopCoroutine(regenCoroutine);
            regenCoroutine = null;
        }

        // Damage shield first
        if (currentShield > 0)
        {
            int shieldDamage = Mathf.Min(amount, currentShield);
            currentShield -= shieldDamage;
            amount -= shieldDamage;
        }

        // Damage health if any damage left
        if (amount > 0)
        {
            currentHealth -= amount;
            currentHealth = Mathf.Max(currentHealth, 0);

            if (currentHealth == 0)
            {
                Die();
            }
        }

        // Start regen coroutine after delay
        regenCoroutine = StartCoroutine(HealthRegenAfterDelay());
    }

    /// <summary>
    /// Heals the player by a certain amount (only to health).
    /// </summary>
    public void Heal(int amount)
    {
        if (amount <= 0) return;

        currentHealth = Mathf.Min(currentHealth + amount, EffectiveMaxHealth);
    }

    /// <summary>
    /// Starts health regeneration after delay
    /// </summary>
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
        // Implement player death logic here (respawn, game over, etc)
        Debug.Log("Player died!");
    }

    // Setters for PlayerData apply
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

    /// <summary>
    /// Sets the Abyssal Corruption value and clamps current health accordingly
    /// </summary>
    public void SetAbyssalCorruption(int value)
    {
        abyssalCorruption = Mathf.Clamp(value, 0, maxHealth - 1);
        currentHealth = Mathf.Min(currentHealth, EffectiveMaxHealth);
    }

    /// <summary>
    /// Adds a certain amount of Abyssal Corruption (positive or negative)
    /// </summary>
    public void ModifyAbyssalCorruption(int delta)
    {
        SetAbyssalCorruption(abyssalCorruption + delta);
    }
}
