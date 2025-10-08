using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine; // Cinemachine 3.x

public class PlayerMovement2D : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 12f;
    public float acceleration = 80f;
    public float deceleration = 20f;
    public float jumpForce = 20f;
    public int maxAirJumps = 1;

    [Header("Dash Settings")]
    public float dashPower = 40f;
    public float dashCooldown = 0.2f;
    public int maxAirDashes = 1;

    [Header("Wall Settings")]
    public float wallSlideSpeed = 2f;
    public float wallJumpForceX = 22f;
    public float wallJumpForceY = 20f;

    [Header("Checks")]
    public Transform feetCheck;
    public Transform wallCheck;
    public float checkRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("Visual Effects")]
    public GameObject groundJumpEffectPrefab;
    public GameObject airJumpEffectPrefab;
    public GameObject landEffectPrefab;
    public GameObject groundDashEffectPrefab;
    public GameObject airDashEffectPrefab;
    public GameObject dashGhostPrefab;

    [Header("Camera Shake Settings")]
    public float landShakeThreshold = -15f;

    [Header("Gliding Settings")]
    public float maxStamina = 100f;
    public float staminaDrainPerTick = 0.5f;
    public float glideFallSpeed = -2f;
    public GameObject glideVFXPrefab;
    public List<AudioClip> glideStartSounds;
    public AudioClip glideEndSound;
    [Range(0f, 1f)] public float glideSoundVolume = 1f;

    [Header("Glide UI Settings")]
    public CanvasGroup staminaBarGroup;
    public Image staminaFillImage;
    public float fadeSpeed = 5f;
    public float maxFillAmount = 0.27f;

    [Header("Dash Sound Settings")]
    public List<AudioClip> dashSounds;
    [Range(0f, 1f)] public float dashSoundVolume = 1f;

    [Header("Stamina Costs")]
    public float wallJumpStaminaCost = 15f;
    public float airJumpStaminaCost = 10f;
    public float airDashStaminaCost = 20f;

    [Header("Grapple Settings")]
    public float grappleRange = 15f;
    public float grappleSpeed = 25f;
    public float grappleAccelerationTime = 0.4f;
    public float grappleStaminaCost = 25f;
    public LayerMask grappleLayer;
    public Material grappleRopeMaterial;
    public AnimationCurve grappleAccelerationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Grapple Sound Effects")]
    public AudioClip grappleStartSound;
    public AudioClip grappleEndSound;
    [Range(0f, 1f)] public float grappleSoundVolume = 1f;

    private bool isGrappling;
    private Vector2 grapplePoint;
    private float grappleStartTime;
    private LineRenderer grappleLine;

    private Rigidbody2D rb;
    private bool isGrounded;
    private bool isTouchingWall;
    private bool isWallSliding;
    private bool facingRight = true;

    private int airJumpsRemaining;
    private int airDashesRemaining;
    private bool canDash = true;

    private float wallJumpFacingLockTimer = 0f;
    private Vector2 moveInput;
    private float lastYVelocity;

    private CinemachineImpulseSource impulseSource;
    private CinemachineFollow cinemachineFollow;
    private Vector3 defaultFollowOffset;
    private Coroutine offsetRoutine;

    private bool isGliding = false;
    public float currentStamina;
    private GameObject activeGlideVFX;
    private Vector3 staminaUIOriginalScale;

    // Track nodes temporarily disabled for grapple after collision
    private HashSet<GameObject> disabledGrappleNodes = new HashSet<GameObject>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        impulseSource = GetComponent<CinemachineImpulseSource>();
        currentStamina = maxStamina;

        CinemachineCamera cam = FindFirstObjectByType<CinemachineCamera>();
        if (cam != null)
        {
            cinemachineFollow = cam.GetComponent<CinemachineFollow>();
            if (cinemachineFollow != null)
                defaultFollowOffset = cinemachineFollow.FollowOffset;
        }

        if (staminaBarGroup != null)
            staminaBarGroup.alpha = 0;

        if (staminaFillImage != null)
        {
            staminaFillImage.type = Image.Type.Filled;
            staminaFillImage.fillMethod = Image.FillMethod.Radial360;
            staminaFillImage.fillAmount = 0f;
        }

        if (staminaBarGroup != null)
            staminaUIOriginalScale = staminaBarGroup.transform.localScale;

        // Grapple rope setup
        grappleLine = gameObject.AddComponent<LineRenderer>();
        grappleLine.positionCount = 0;
        grappleLine.material = grappleRopeMaterial;
        grappleLine.startWidth = 0.05f;
        grappleLine.endWidth = 0.05f;
        grappleLine.startColor = Color.green;
        grappleLine.endColor = Color.green;
        grappleLine.sortingLayerName = "Foreground"; // Ensure you have a Foreground sorting layer
        grappleLine.sortingOrder = 10;
    }

    private void Update()
    {
        isGrounded = Physics2D.OverlapCircle(feetCheck.position, checkRadius, groundLayer);
        isTouchingWall = Physics2D.OverlapCircle(wallCheck.position, checkRadius, groundLayer);

        if (isGrounded && lastYVelocity < landShakeThreshold && landEffectPrefab)
            Instantiate(landEffectPrefab, feetCheck.position, Quaternion.identity);

        if (isGrounded)
        {
            airJumpsRemaining = maxAirJumps;
            airDashesRemaining = maxAirDashes;
            StopGlide();

            if (!isGliding)
            {
                currentStamina += 0.2f;
                currentStamina = Mathf.Min(currentStamina, maxStamina);
            }
        }

        // Check if movement is allowed before processing input
        if (CanMove())
        {
            HandleMovementInput();
        }
        else
        {
            // When controls are disabled, clear movement input
            moveInput = Vector2.zero;
            
            // Stop gliding if controls are disabled
            if (isGliding)
                StopGlide();
        }

        // Wall sliding check (still needs to work even when controls disabled for physics)
        isWallSliding = isTouchingWall && !isGrounded && moveInput.x != 0;

        HandleGlideUI();

        // Face mouse handling (only when movement allowed)
        if (wallJumpFacingLockTimer > 0)
            wallJumpFacingLockTimer -= Time.deltaTime;
        else if (CanMove())
            FaceMouse();

        lastYVelocity = rb.linearVelocity.y;
    }

    private void HandleMovementInput()
    {
        // Movement input
        float moveX = 0f;
        if (Input.GetKey(KeyCode.A)) moveX = -1f;
        if (Input.GetKey(KeyCode.D)) moveX = 1f;
        moveInput = new Vector2(moveX, 0f);

        // Grapple trigger
        if (Input.GetKeyDown(KeyCode.E) && !isGrappling && currentStamina >= grappleStaminaCost)
        {
            TryStartGrapple();
        }

        // Jump input
        if (Input.GetKeyDown(KeyCode.W))
        {
            if (isWallSliding)
            {
                if (currentStamina >= wallJumpStaminaCost)
                {
                    currentStamina -= wallJumpStaminaCost;
                    WallJump();
                }
            }
            else if (isGrounded)
            {
                Jump(true);
            }
            else if (airJumpsRemaining > 0)
            {
                if (currentStamina >= airJumpStaminaCost)
                {
                    currentStamina -= airJumpStaminaCost;
                    Jump(false);
                    airJumpsRemaining--;
                }
            }
        }

        // Dash input
        if (Input.GetKeyDown(KeyCode.LeftShift) && canDash)
        {
            if (isGrounded && currentStamina >= airDashStaminaCost)
            {
                currentStamina -= airDashStaminaCost;
                StartCoroutine(DashRoutine());
            }
            else if (airDashesRemaining > 0 && currentStamina >= airDashStaminaCost)
            {
                currentStamina -= airDashStaminaCost;
                StartCoroutine(DashRoutine());
                airDashesRemaining--;
            }
        }

        // Glide input
        if (Input.GetKeyDown(KeyCode.Space) && !isGrounded)
        {
            if (!isGliding && currentStamina > 0)
                StartGlide();
            else if (isGliding)
                StopGlide();
        }

        // Gliding stamina drain (continues even if controls disabled once started)
        if (isGliding)
        {
            currentStamina -= staminaDrainPerTick;
            if (currentStamina <= 0)
            {
                currentStamina = 0;
                StopGlide();
            }
        }
    }

    private bool CanMove()
    {
        // Check if PlayerControlManager exists and allows movement
        return PlayerControlManager.Instance == null || PlayerControlManager.Instance.CanMove;
    }

    private void LateUpdate()
    {
        if (staminaBarGroup != null)
            staminaBarGroup.transform.localScale = staminaUIOriginalScale;
    }

    private void FixedUpdate()
    {
        if (isGrappling)
        {
            UpdateGrappleMovement();
        }
        else if (isGliding)
        {
            // Gliding movement (only apply horizontal input if movement allowed)
            float targetX = CanMove() ? moveInput.x * moveSpeed : 0f;
            float newX = Mathf.MoveTowards(rb.linearVelocity.x, targetX,
                (Mathf.Abs(targetX) > 0.01f ? acceleration : deceleration) * Time.fixedDeltaTime);

            float newY = Mathf.Max(rb.linearVelocity.y, glideFallSpeed);
            rb.linearVelocity = new Vector2(newX, newY);
        }
        else if (!isWallSliding)
        {
            // Normal movement (only if movement allowed)
            float targetX = CanMove() ? moveInput.x * moveSpeed : 0f;
            float newX = Mathf.MoveTowards(rb.linearVelocity.x, targetX,
                (Mathf.Abs(targetX) > 0.01f ? acceleration : deceleration) * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);
        }
        else
        {
            // Wall sliding physics
            if (rb.linearVelocity.y < -wallSlideSpeed)
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, -wallSlideSpeed);
        }
    }

    // Grapple Methods
    private void TryStartGrapple()
    {
        GameObject closestNode = null;
        float closestDist = grappleRange + 1f;
        Collider2D[] nodes = Physics2D.OverlapCircleAll(transform.position, grappleRange, grappleLayer);

        foreach (Collider2D nodeCollider in nodes)
        {
            if (disabledGrappleNodes.Contains(nodeCollider.gameObject))
                continue; // Skip temporarily disabled nodes

            Vector2 dirToNode = (nodeCollider.transform.position - transform.position);
            float dist = dirToNode.magnitude;
            if (dist < closestDist)
            {
                // Check if line of sight is clear (no obstacles in groundLayer)
                RaycastHit2D hit = Physics2D.Raycast(transform.position, dirToNode.normalized, dist, groundLayer);
                if (hit.collider == null)
                {
                    closestDist = dist;
                    closestNode = nodeCollider.gameObject;
                }
            }
        }

        if (closestNode != null)
        {
            grapplePoint = closestNode.transform.position;
            currentStamina -= grappleStaminaCost;
            isGrappling = true;
            grappleStartTime = Time.time;
            rb.gravityScale = 0f;

            grappleLine.positionCount = 2;
            grappleLine.SetPosition(0, transform.position);
            grappleLine.SetPosition(1, grapplePoint);

            Play3DSoundAtPoint(grappleStartSound, transform.position, grappleSoundVolume, 100f);
        }
    }

    private void UpdateGrappleMovement()
    {
        float t = (Time.time - grappleStartTime) / grappleAccelerationTime;
        float accelFactor = grappleAccelerationCurve.Evaluate(Mathf.Clamp01(t));

        Vector2 toPoint = grapplePoint - (Vector2)transform.position;
        float dist = toPoint.magnitude;
        if (dist < 0.5f)
        {
            StopGrapple();
            return;
        }

        Vector2 targetVel = toPoint.normalized * grappleSpeed;
        rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, targetVel, accelFactor * Time.fixedDeltaTime);

        grappleLine.SetPosition(0, transform.position);
        grappleLine.SetPosition(1, grapplePoint);
    }

    private void StopGrapple()
    {
        rb.gravityScale = 8f;
        isGrappling = false;
        grappleLine.positionCount = 0; // Hide rope immediately

        Play3DSoundAtPoint(grappleEndSound, transform.position, grappleSoundVolume, 100f);
    }

    // This should be called by GrappleNode when player touches it
    public void NotifyGrappleNodeHit(GameObject node)
    {
        // Disable node's light if it has one
        Light2D nodeLight = node.GetComponentInChildren<Light2D>();
        if (nodeLight != null)
            nodeLight.enabled = false;

        if (!disabledGrappleNodes.Contains(node))
            StartCoroutine(DisableNodeTemporarily(node, 1.5f));
    }

    private IEnumerator DisableNodeTemporarily(GameObject node, float duration)
    {
        disabledGrappleNodes.Add(node);
        yield return new WaitForSeconds(duration);
        disabledGrappleNodes.Remove(node);

        // Re-enable the node's light
        Light2D nodeLight = node.GetComponentInChildren<Light2D>();
        if (nodeLight != null)
            nodeLight.enabled = true;
    }

    // Movement / Dash / Glide

    private void Jump(bool grounded)
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);

        if (grounded && groundJumpEffectPrefab)
            Instantiate(groundJumpEffectPrefab, feetCheck.position, Quaternion.identity);
        else if (!grounded && airJumpEffectPrefab)
            Instantiate(airJumpEffectPrefab, feetCheck.position, Quaternion.identity);
    }

    private void WallJump()
    {
        wallJumpFacingLockTimer = 0.7f;
        if (isTouchingWall) Flip();
        rb.linearVelocity = new Vector2((facingRight ? 1 : -1) * wallJumpForceX, wallJumpForceY);

        TriggerShake(0.25f);
    }

    private IEnumerator DashRoutine()
    {
        bool isAirDash = !isGrounded;
        canDash = false;

        Vector2 dir = Vector2.zero;
        
        // Only check input direction if movement is allowed
        if (CanMove())
        {
            if (Input.GetKey(KeyCode.A)) dir.x = -1;
            if (Input.GetKey(KeyCode.D)) dir.x = 1;
            if (Input.GetKey(KeyCode.W)) dir.y = 1;
            if (Input.GetKey(KeyCode.S)) dir.y = -1;
        }
        
        if (dir == Vector2.zero) dir = facingRight ? Vector2.right : Vector2.left;
        dir.Normalize();

        rb.linearVelocity = Vector2.zero;
        rb.AddForce(dir * dashPower, ForceMode2D.Impulse);

        if (dashSounds != null && dashSounds.Count > 0)
        {
            AudioClip clip = dashSounds[Random.Range(0, dashSounds.Count)];
            Play3DSoundAtPoint(clip, transform.position, dashSoundVolume, 100f);
        }

        if (isAirDash)
        {
            if (airDashEffectPrefab)
                Instantiate(airDashEffectPrefab, transform.position, Quaternion.identity);
            TriggerShake(1.0f);
        }
        else
        {
            if (groundDashEffectPrefab)
                Instantiate(groundDashEffectPrefab, transform.position, Quaternion.identity);
        }

        if (dashGhostPrefab)
            Instantiate(dashGhostPrefab, transform.position, Quaternion.identity);

        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }

    public void ResetAirActions()
    {
        airJumpsRemaining = maxAirJumps;
        airDashesRemaining = maxAirDashes;
        currentStamina = Mathf.Min(currentStamina + 20f, maxStamina);
    }

    public void BoostAndRestore()
    {
        currentStamina = Mathf.Min(currentStamina + 30f, maxStamina);
    }

    private void StartGlide()
    {
        isGliding = true;
        if (glideStartSounds != null && glideStartSounds.Count > 0)
        {
            AudioClip clip = glideStartSounds[Random.Range(0, glideStartSounds.Count)];
            Play3DSoundAtPoint(clip, transform.position, glideSoundVolume, 100f);
        }
        if (glideVFXPrefab)
            activeGlideVFX = Instantiate(glideVFXPrefab, transform.position, Quaternion.identity, transform);

        ChangeFollowYOffsetSmooth(0f, 0.3f);
    }

    private void StopGlide()
    {
        if (!isGliding) return;
        isGliding = false;
        if (glideEndSound)
            Play3DSoundAtPoint(glideEndSound, transform.position, glideSoundVolume, 100f);
        if (activeGlideVFX)
            Destroy(activeGlideVFX);

        ChangeFollowYOffsetSmooth(defaultFollowOffset.y, 0.3f);
    }

    public void RefreshStaminaAfterLoad()
    {
        if (currentStamina > maxStamina)
        {
            currentStamina = maxStamina;
        }
    
        if (isGrounded)
        {
            airJumpsRemaining = maxAirJumps;
            airDashesRemaining = maxAirDashes;
        }
        else
        {
            airJumpsRemaining = Mathf.Min(airJumpsRemaining, maxAirJumps);
            airDashesRemaining = Mathf.Min(airDashesRemaining, maxAirDashes);
        }
    }

    public PlayerData GetCurrentPlayerData()
    {
        return new PlayerData(this);
    }

    public void ApplyPlayerData(PlayerData data)
    {
        PlayerHealth healthComponent = GetComponent<PlayerHealth>();
        data.ApplyToPlayer(this, healthComponent);
        RefreshStaminaAfterLoad();
    }

    // Public method to force stop all player actions (useful for cutscenes)
    public void ForceStopAllActions()
    {
        if (isGrappling)
            StopGrapple();
        if (isGliding)
            StopGlide();
        
        moveInput = Vector2.zero;
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y); // Keep falling but stop horizontal movement
    }

    // Helpers

    private void ChangeFollowYOffsetSmooth(float targetY, float duration)
    {
        if (cinemachineFollow == null) return;
        if (offsetRoutine != null) StopCoroutine(offsetRoutine);
        offsetRoutine = StartCoroutine(SmoothFollowYOffsetRoutine(targetY, duration));
    }

    private IEnumerator SmoothFollowYOffsetRoutine(float targetY, float duration)
    {
        float startY = cinemachineFollow.FollowOffset.y;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float easedT = Mathf.SmoothStep(0f, 1f, t / duration);
            Vector3 offset = cinemachineFollow.FollowOffset;
            offset.y = Mathf.Lerp(startY, targetY, easedT);
            cinemachineFollow.FollowOffset = offset;
            yield return null;
        }
        Vector3 finalOffset = cinemachineFollow.FollowOffset;
        finalOffset.y = targetY;
        cinemachineFollow.FollowOffset = finalOffset;
    }

    private void HandleGlideUI()
    {
        if (staminaFillImage != null)
        {
            float percent = currentStamina / maxStamina;
            staminaFillImage.fillAmount = percent * maxFillAmount;

            if (percent > 0.5f)
                staminaFillImage.color = Color.Lerp(Color.yellow, Color.white, 1f - ((percent - 0.5f) * 2f));
            else
                staminaFillImage.color = Color.Lerp(Color.red, Color.yellow, percent * 2f);
        }

        float targetAlpha = (currentStamina < maxStamina || isGliding) ? 1f : 0f;
        if (staminaBarGroup != null)
            staminaBarGroup.alpha = Mathf.MoveTowards(staminaBarGroup.alpha, targetAlpha, fadeSpeed * Time.deltaTime);
    }

    private void FaceMouse()
    {
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        if (mouseWorld.x > transform.position.x && !facingRight) Flip();
        else if (mouseWorld.x < transform.position.x && facingRight) Flip();
    }

    private void Flip()
    {
        facingRight = !facingRight;
        Vector3 scale = transform.localScale;
        scale.x *= -1;
        transform.localScale = scale;
    }

    private void TriggerShake(float scale)
    {
        if (impulseSource != null)
            impulseSource.GenerateImpulse(scale);
    }

    private void OnDrawGizmosSelected()
    {
        if (feetCheck != null)
            Gizmos.DrawWireSphere(feetCheck.position, checkRadius);
        if (wallCheck != null)
            Gizmos.DrawWireSphere(wallCheck.position, checkRadius);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, grappleRange);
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

    // Grapple Node collision detection (make sure GrappleNodes have trigger colliders)
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (((1 << collision.gameObject.layer) & grappleLayer) != 0)
        {
            // Notify player this node was touched to disable light and start cooldown
            NotifyGrappleNodeHit(collision.gameObject);

            // End grapple immediately upon contact with node
            if (isGrappling)
                StopGrapple();
        }
    }
}