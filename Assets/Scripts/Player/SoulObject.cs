using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class SoulObject : MonoBehaviour
{
    public enum CollectibleType
    {
        Soul,
        Health,
        Shield,
        Stamina,
        Item // NEW
    }

    [Header("Collectible Type")]
    [SerializeField] private CollectibleType collectibleType = CollectibleType.Soul;

    [Header("Soul Settings")]
    [SerializeField] private int minSoulValue = 1;
    [SerializeField] private int maxSoulValue = 5;

    [Header("Item Settings (only if CollectibleType = Item)")]
    [SerializeField] private string itemID;
    [SerializeField] private int itemQuantity = 1;

    [Header("Movement Settings")]
    [SerializeField] private float initialForce = 5f;
    [SerializeField] private float upwardForce = 3f;
    [SerializeField] private float trackingDelay = 1f;
    [SerializeField] private float trackingSpeed = 8f;
    [SerializeField] private float acceleration = 15f;
    [SerializeField] private float maxTrackingSpeed = 25f;
    [SerializeField] private float arcAmplitude = 0.5f; 
    [SerializeField] private float arcFrequency = 2f;   
    [SerializeField] private bool speedVariation = false;

    [Header("Visual Effects")]
    [SerializeField] private List<GameObject> spawnEffectPrefabs;
    [SerializeField] private List<GameObject> collectEffectPrefabs;

    [Header("Audio")]
    [SerializeField] private List<AudioClip> spawnSounds;
    [SerializeField] private List<AudioClip> collectSounds;
    [SerializeField, Range(0f, 1f)] private float audioVolume = 1f;
    [SerializeField] private float audioMaxDistance = 50f;

    [Header("Trail Settings")]
    [SerializeField] private TrailRenderer soulTrail;

    private Transform playerTransform;
    private GameManager gameManager;
    private Rigidbody2D rb;
    private bool isTracking = false;
    private bool isCollected = false;
    private bool canCollect = false;
    private float currentTrackingSpeed;
    private float arcOffsetSeed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();

        rb.gravityScale = 0.5f;
        rb.linearDamping = 1f;

        Collider2D col = GetComponent<Collider2D>();
        if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) playerTransform = playerObj.transform;

        gameManager = FindFirstObjectByType<GameManager>();

        arcOffsetSeed = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Start()
    {
        if (speedVariation)
        {
            float variation = Random.Range(-5f, 5f);
            maxTrackingSpeed += variation;
        }

        InitialBurst();
        PlaySpawnEffects();
        StartCoroutine(StartTrackingAfterDelay());
    }

    private void Update()
    {
        if (isCollected || playerTransform == null) return;
        if (isTracking) TrackPlayerWithArc();
    }

    private void InitialBurst()
    {
        Vector2 randomDirection = new Vector2(
            Random.Range(-1f, 1f),
            Random.Range(0.2f, 1f)
        ).normalized;

        rb.AddForce(randomDirection * initialForce + Vector2.up * upwardForce, ForceMode2D.Impulse);
        rb.angularVelocity = Random.Range(-180f, 180f);
    }

    private IEnumerator StartTrackingAfterDelay()
    {
        yield return new WaitForSeconds(trackingDelay);
        if (!isCollected)
        {
            isTracking = true;
            canCollect = true;
            currentTrackingSpeed = trackingSpeed;
            StartCoroutine(SmoothTransitionToTracking());
        }
    }

    private IEnumerator SmoothTransitionToTracking()
    {
        float transitionTime = 1f;
        float elapsed = 0f;
        float initialGravity = rb.gravityScale;
        float initialDrag = rb.linearDamping;

        while (elapsed < transitionTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / transitionTime);
            rb.gravityScale = Mathf.Lerp(initialGravity, 0f, t);
            rb.linearDamping = Mathf.Lerp(initialDrag, 0f, t);
            yield return null;
        }

        rb.gravityScale = 0f;
        rb.linearDamping = 0f;
    }

    private void TrackPlayerWithArc()
    {
        Vector2 toPlayer = (playerTransform.position - transform.position).normalized;

        Vector2 perpendicular = new Vector2(-toPlayer.y, toPlayer.x);
        float arc = Mathf.Sin(Time.time * arcFrequency + arcOffsetSeed) * arcAmplitude;
        Vector2 curvedDirection = (toPlayer + perpendicular * arc).normalized;

        currentTrackingSpeed = Mathf.Min(currentTrackingSpeed + acceleration * Time.deltaTime, maxTrackingSpeed);
        rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, curvedDirection * currentTrackingSpeed, Time.deltaTime * 5f);
    }

    private void CollectSoul()
    {
        if (isCollected) return;
        isCollected = true;

        switch (collectibleType)
        {
            case CollectibleType.Soul:
                if (gameManager != null)
                    gameManager.AddSouls(Random.Range(minSoulValue, maxSoulValue + 1));
                break;

            case CollectibleType.Health:
                if (gameManager != null)
                    gameManager.HealPlayer(Random.Range(minSoulValue, maxSoulValue + 1));
                break;

            case CollectibleType.Shield:
                if (gameManager != null)
                    gameManager.AddShieldToPlayer(Random.Range(minSoulValue, maxSoulValue + 1));
                break;

            case CollectibleType.Stamina:
                if (gameManager != null)
                    gameManager.AddStaminaToPlayer(Random.Range(minSoulValue, maxSoulValue + 1));
                break;

            case CollectibleType.Item: // NEW
                if (!string.IsNullOrEmpty(itemID))
                {
                    InventoryManager.Instance?.AddItem(itemID, itemQuantity);
                }
                break;

            default:
                Debug.LogWarning("Unhandled collectible type: " + collectibleType);
                break;
        }

        PlayCollectEffects();

        if (GetComponent<Renderer>() != null) GetComponent<Renderer>().enabled = false;
        if (GetComponent<Collider2D>() != null) GetComponent<Collider2D>().enabled = false;

        if (soulTrail != null)
        {
            soulTrail.transform.SetParent(null);
            Destroy(soulTrail.gameObject, soulTrail.time);
        }

        Destroy(gameObject);
    }

    private void PlaySpawnEffects()
    {
        if (spawnEffectPrefabs != null && spawnEffectPrefabs.Count > 0)
            Instantiate(spawnEffectPrefabs[Random.Range(0, spawnEffectPrefabs.Count)], transform.position, Quaternion.identity);

        if (spawnSounds != null && spawnSounds.Count > 0)
            Play3DSoundAtPoint(spawnSounds[Random.Range(0, spawnSounds.Count)], transform.position, audioVolume, audioMaxDistance);
    }

    private void PlayCollectEffects()
    {
        if (collectEffectPrefabs != null && collectEffectPrefabs.Count > 0)
            Instantiate(collectEffectPrefabs[Random.Range(0, collectEffectPrefabs.Count)], transform.position, Quaternion.identity);

        if (collectSounds != null && collectSounds.Count > 0)
            Play3DSoundAtPoint(collectSounds[Random.Range(0, collectSounds.Count)], transform.position, audioVolume, audioMaxDistance);
    }

    private void Play3DSoundAtPoint(AudioClip clip, Vector3 position, float volume, float maxDistance = 50f)
    {
        if (clip == null) return;

        GameObject tempGO = new GameObject("TempAudio");
        tempGO.transform.position = position;

        AudioSource aSource = tempGO.AddComponent<AudioSource>();
        aSource.clip = clip;
        aSource.volume = volume;
        aSource.spatialBlend = 1f;
        aSource.maxDistance = maxDistance;
        aSource.rolloffMode = AudioRolloffMode.Linear;
        aSource.minDistance = 1f;
        aSource.pitch = Time.timeScale;
        aSource.Play();

        Destroy(tempGO, clip.length / Mathf.Max(aSource.pitch, 0.01f));
    }

    public static GameObject SpawnSoul(Vector3 position, GameObject soulPrefab)
    {
        if (soulPrefab == null)
        {
            Debug.LogWarning("SoulObject: No soul prefab provided!");
            return null;
        }
        return Instantiate(soulPrefab, position, Quaternion.identity);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (canCollect && other.CompareTag("Player") && !isCollected)
        {
            CollectSoul();
        }
    }
}
