using UnityEngine;
using UnityEngine.InputSystem; // Only needed if you're using the new Input System

public class TimeSlowDash : MonoBehaviour
{
    [Header("References")]
    public PlayerMovement2D playerMovement; // Reference to movement script to read stamina
    public Camera mainCamera;
    private Rigidbody2D rb;

    [Header("Settings")]
    public float minStaminaToActivate = 10f;
    public float staminaDrainPerTick = 0.1f;
    public float tickRate = 0.02f; // How often stamina drains
    public float minTimeScale = 0.1f;
    public float timeScaleLerpSpeed = 4f;
    public float dashForceMultiplier = 50f; // Dash force per stamina used
    public float cameraZoomInSize = 3.5f; // Smaller = zoom in
    public float cameraZoomSpeed = 5f;

    [Header("Effects")]
    public AudioClip timeSlowStartSFX;
    public AudioClip timeSlowEndSFX;
    public GameObject timeSlowStartVFX;
    public GameObject timeSlowEndVFX;

    private AudioSource audioSource;
    private float originalTimeScale = 1f;
    private float originalFixedDeltaTime;
    private float originalCameraSize;
    private bool isHolding = false;
    private float staminaUsed = 0f;
    private float tickTimer = 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        if (!mainCamera) mainCamera = Camera.main;
        audioSource = GetComponent<AudioSource>();
        originalFixedDeltaTime = Time.fixedDeltaTime;
        if (mainCamera.orthographic)
            originalCameraSize = mainCamera.orthographicSize;
    }

    private void Update()
    {
        // Only allow if player can use skills
        if (!PlayerControlManager.Instance.CanUseSkills)
            return;

        if (Mouse.current.rightButton.wasPressedThisFrame)
            TryStartTimeSlow();

        if (isHolding)
        {
            tickTimer += Time.unscaledDeltaTime;
            if (tickTimer >= tickRate)
            {
                tickTimer = 0f;
                if (playerMovement.currentStamina > 0)
                {
                    playerMovement.currentStamina -= staminaDrainPerTick;
                    staminaUsed += staminaDrainPerTick;
                }
                else
                {
                    EndTimeSlowAndDash();
                }
            }

            // Smoothly slow time
            Time.timeScale = Mathf.Lerp(Time.timeScale, minTimeScale, Time.unscaledDeltaTime * timeScaleLerpSpeed);
            Time.fixedDeltaTime = originalFixedDeltaTime * Time.timeScale;

            // Camera zoom
            if (mainCamera.orthographic)
                mainCamera.orthographicSize = Mathf.Lerp(mainCamera.orthographicSize, cameraZoomInSize, Time.unscaledDeltaTime * cameraZoomSpeed);

            // Release
            if (Mouse.current.rightButton.wasReleasedThisFrame)
                EndTimeSlowAndDash();
        }
    }

    private void TryStartTimeSlow()
    {
        if (playerMovement.currentStamina < minStaminaToActivate || isHolding)
            return;

        if (!PlayerControlManager.Instance.CanUseSkills)
            return; // Do not activate if skills are disabled

        isHolding = true;
        staminaUsed = 0f;
        tickTimer = 0f;

        if (timeSlowStartVFX) Instantiate(timeSlowStartVFX, transform.position, Quaternion.identity);
        if (timeSlowStartSFX) audioSource.PlayOneShot(timeSlowStartSFX);
    }

    private void EndTimeSlowAndDash()
    {
        if (!isHolding) return;

        isHolding = false;
        Time.timeScale = originalTimeScale;
        Time.fixedDeltaTime = originalFixedDeltaTime;

        // Reset camera zoom
        if (mainCamera.orthographic)
            mainCamera.orthographicSize = originalCameraSize;

        if (timeSlowEndVFX) Instantiate(timeSlowEndVFX, transform.position, Quaternion.identity);
        if (timeSlowEndSFX) audioSource.PlayOneShot(timeSlowEndSFX);

        // Calculate dash strength
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2 dashDir = (mouseWorldPos - transform.position).normalized;
        float dashStrength = staminaUsed * dashForceMultiplier;

        rb.linearVelocity = Vector2.zero; // Reset velocity before dash
        rb.AddForce(dashDir * dashStrength, ForceMode2D.Impulse);
    }
}
