using UnityEngine;
using UnityEngine.Rendering.Universal; // For Light2D

public class AirResetPickup : MonoBehaviour
{
    public float cooldownTime = 2f;
    public Light2D glowLight; // Assign your URP 2D Light here
    public AudioClip resetSound; // Sound to play when activated
    [Range(0f, 1f)] public float soundVolume = 1f;
    public float soundMaxDistance = 100f; // Max audible distance for 3D sound
    public GameObject resetVFXPrefab; // VFX prefab to spawn on reset

    private bool isActive = true;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActive) return;

        PlayerMovement2D player = other.GetComponent<PlayerMovement2D>();
        if (player != null)
        {
            player.ResetAirActions();

            // Play sound in 3D space
            if (resetSound != null)
            {
                Play3DSoundAtPoint(resetSound, transform.position, soundVolume, soundMaxDistance);
            }

            // Spawn VFX at this object's position
            if (resetVFXPrefab != null)
            {
                Instantiate(resetVFXPrefab, transform.position, Quaternion.identity);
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
