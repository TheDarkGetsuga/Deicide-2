using UnityEngine;
using UnityEngine.UI;

public class PlayerUI : MonoBehaviour
{
    [Header("Player References")]
    public PlayerHealth playerHealth;

    [Header("UI References")]
    public Image healthBar;
    public Image abyssalCorruptionBar;
    public Image shieldBarHorizontal;
    public Image shieldBarRadial;

    private void Update()
    {
        if (playerHealth == null) return;

        UpdateHealthBar();
        UpdateCorruptionBar();
        UpdateShieldBars();
    }

    private void UpdateHealthBar()
    {
        float effectiveMaxHealth = playerHealth.MaxHealth - playerHealth.AbyssalCorruption;
        effectiveMaxHealth = Mathf.Max(1, effectiveMaxHealth); // Avoid division by 0

        float healthFraction = Mathf.Clamp01((float)playerHealth.CurrentHealth / effectiveMaxHealth);
        if (healthBar != null)
            healthBar.fillAmount = healthFraction;
    }

    private void UpdateCorruptionBar()
    {
        float corruption = playerHealth.AbyssalCorruption;
        float maxHealth = playerHealth.MaxHealth;

        float corruptionFraction = Mathf.Clamp01(corruption / maxHealth);
        if (abyssalCorruptionBar != null)
            abyssalCorruptionBar.fillAmount = corruptionFraction;
    }

    private void UpdateShieldBars()
    {
        bool hasShield = playerHealth.CurrentShield > 0;

        if (shieldBarHorizontal != null)
            shieldBarHorizontal.gameObject.SetActive(hasShield);

        if (shieldBarRadial != null)
            shieldBarRadial.gameObject.SetActive(hasShield);

        if (hasShield)
        {
            float shieldFraction = Mathf.Clamp01((float)playerHealth.CurrentShield / playerHealth.MaxShield);
            if (shieldBarHorizontal != null)
                shieldBarHorizontal.fillAmount = shieldFraction;
            if (shieldBarRadial != null)
                shieldBarRadial.fillAmount = shieldFraction;
        }
    }
}
