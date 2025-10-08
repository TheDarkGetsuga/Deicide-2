using UnityEngine;
using UnityEngine.Rendering.Universal; // For Light2D

public class AirBoosterPickup : MonoBehaviour
{
    [Header("Booster Settings")]
    public float boostForce = 25f;         // Upward boost force applied to player
    public float cooldownTime = 2f;

    [Header("Visual & Audio")]
    public Light2D glowLight;               // Assign your URP 2D Light here
    public AudioClip boostSound;            // Sound to play when activated
    [Range(0f, 1f)] public float soundVolume = 1f;
    public float soundMaxDistance = 100f;   // Max audible distance for 3D sound
    public GameObject boostVFXPrefab;       // VFX prefab to spawn on boost

    private bool isActive = true;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActive) return;

        PlayerMovement2D player = other.GetComponent<PlayerMovement2D>();
        if (player != null)
        {
            // Apply upward boost by setting velocity
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                Vector2 velocity = rb.linearVelocity;
                velocity.y = boostForce;
                rb.linearVelocity = velocity;
            }

            // Restore stamina via BoostAndRestore
            player.BoostAndRestore();

            // Play boost sound
            if (boostSound != null)
            {
                Play3DSoundAtPoint(boostSound, transform.position, soundVolume, soundMaxDistance);
            }

            // Spawn VFX at this object's position
            if (boostVFXPrefab != null)
            {
                Instantiate(boostVFXPrefab, transform.position, Quaternion.identity);
            }

            StartCoroutine(CooldownRoutine());
        }
    }

    private System.Collections.IEnumerator CooldownRoutine()
    {
        isActive = false;
        if (glowLight != null) glowLight.enabled = false;

        yield return new WaitForSeconds(cooldownTime);

        isActive = true;
        if (glowLight != null) glowLight.enabled = true;
    }

    // --- 3D sound helper ---
    private void Play3DSoundAtPoint(AudioClip clip, Vector3 position, float volume, float maxDistance = 50f)
    {
        if (clip == null) return;

        GameObject tempGO = new GameObject("TempAudio");
        tempGO.transform.position = position;

        AudioSource aSource = tempGO.AddComponent<AudioSource>();
        aSource.clip = clip;
        aSource.volume = volume;
        aSource.spatialBlend = 1f; // Fully 3D
        aSource.maxDistance = maxDistance;
        aSource.rolloffMode = AudioRolloffMode.Linear;
        aSource.minDistance = 1f;
        aSource.pitch = Time.timeScale;

        aSource.Play();
        Destroy(tempGO, clip.length / Mathf.Max(aSource.pitch, 0.01f));
    }
}
