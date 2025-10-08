using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum TriggerType
{
    Button,
    Lever,
    PressurePlate,
    TriggerBox
}

public class Trigger : MonoBehaviour
{
    public enum ActivationWeight
    {
        Light,
        Heavy
    }

    [Header("Trigger Settings")]
    public TriggerType triggerType;
    public bool singleUse = false;

    [Tooltip("How long the button stays active after pressing.")]
    public float buttonActiveTime = 2f;

    [Tooltip("How far the pressure plate moves down when pressed.")]
    public float plateDepressAmount = 0.1f;

    [Tooltip("Speed of the pressure plate movement.")]
    public float plateMoveSpeed = 5f;

    [Header("Pressure Plate Settings")]
    [Tooltip("Determines which objects can activate this pressure plate. Light: Player, LightPhysicsObject, HeavyPhysicsObject. Heavy: only HeavyPhysicsObject.")]
    public ActivationWeight plateActivationWeight = ActivationWeight.Light;
    [Tooltip("How many combined LightPhysicsObject instances count as one HeavyPhysicsObject for Heavy plates. 0 = disabled.")]
    public int lightToHeavyThreshold = 0;
    [Tooltip("Vertical height above the plate (world units) to include LightPhysicsObject in stacked counts.")]
    public float stackCheckHeight = 1f;
    private Collider2D myTriggerCollider;

    private Vector3 originalPlatePos;
    private bool playerPresent = false;
    private bool active = false;
    private bool locked = false;

    private Coroutine buttonCoroutine = null;
    private Coroutine plateCoroutine = null;

    // for pressure plate multi-contact handling
    private HashSet<Collider2D> plateContacts = new HashSet<Collider2D>();

    public bool IsActive => active;

    private void Start()
    {
        originalPlatePos = transform.position;
        myTriggerCollider = GetComponent<Collider2D>();
    }

    private void FixedUpdate()
    {
        if (triggerType == TriggerType.PressurePlate)
            EvaluatePressurePlate();
    }

    private void Update()
    {
        if (!playerPresent || locked) return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            switch (triggerType)
            {
                case TriggerType.Lever:
                    ToggleLever();
                    break;

                case TriggerType.Button:
                    if (buttonCoroutine == null) // avoid overlapping presses
                        buttonCoroutine = StartCoroutine(ButtonPressRoutine());
                    break;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (locked) return;

        switch (triggerType)
        {
            case TriggerType.Button:
            case TriggerType.Lever:
                if (collision.CompareTag("Player"))
                    playerPresent = true;
                break;

            case TriggerType.PressurePlate:
                // Only count physical objects (non-trigger colliders). Works for rigidbodies/boxes/etc.
                if (!collision.isTrigger)
                {
                    bool allowed = false;
                    // Determine allowed tags based on activation weight
                    if (plateActivationWeight == ActivationWeight.Light)
                    {
                        if (collision.CompareTag("Player") || collision.CompareTag("LightPhysicsObject") || collision.CompareTag("HeavyPhysicsObject"))
                            allowed = true;
                    }
                    else // Heavy
                    {
                        if (collision.CompareTag("HeavyPhysicsObject"))
                            allowed = true;
                    }

                    if (allowed)
                    {
                        plateContacts.Add(collision);
                        // Evaluate activation each time a contact is added
                        EvaluatePressurePlate();
                    }
                }
                break;

            case TriggerType.TriggerBox:
                if (collision.CompareTag("Player"))
                {
                    SetActive(true);
                }
                break;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        switch (triggerType)
        {
            case TriggerType.Button:
            case TriggerType.Lever:
                if (collision.CompareTag("Player"))
                    playerPresent = false;
                break;

            case TriggerType.PressurePlate:
                if (!collision.isTrigger)
                {
                    if (plateContacts.Contains(collision))
                        plateContacts.Remove(collision);

                    // Re-evaluate when a contact is removed
                    EvaluatePressurePlate();
                }
                break;

            case TriggerType.TriggerBox:
                if (collision.CompareTag("Player"))
                {
                    if (!singleUse)
                        SetActive(false);
                }
                break;
        }
    }

    private IEnumerator ButtonPressRoutine()
    {
        SetActive(true);

        if (singleUse)
        {
            // lock and remain active
            yield break;
        }

        yield return new WaitForSeconds(buttonActiveTime);

        SetActive(false);

        buttonCoroutine = null;
    }

    private void ToggleLever()
    {
        if (singleUse && active) return;

        SetActive(!active);
    }

    private IEnumerator PlatePressRoutine()
    {
        Vector3 targetPos = originalPlatePos - new Vector3(0f, plateDepressAmount, 0f);
        while (Vector3.Distance(transform.position, targetPos) > 0.001f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPos, plateMoveSpeed * Time.deltaTime);
            yield return null;
        }

        SetActive(true);

        plateCoroutine = null;
    }

    private IEnumerator PlateReleaseRoutine()
    {
        if (singleUse && active) yield break;

        Vector3 targetPos = originalPlatePos;
        while (Vector3.Distance(transform.position, targetPos) > 0.001f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPos, plateMoveSpeed * Time.deltaTime);
            yield return null;
        }

        SetActive(false);

        plateCoroutine = null;
    }

    private void SetActive(bool state)
    {
        if (locked) return;

        active = state;

        if (singleUse && state)
        {
            locked = true;
        }
    }

    private void EvaluatePressurePlate()
    {
        if (triggerType != TriggerType.PressurePlate) return;

        // Count direct heavy objects in plateContacts
        int heavyCount = 0;
        int lightCountTouching = 0;

        foreach (var c in plateContacts)
        {
            if (c == null) continue;
            if (c.CompareTag("HeavyPhysicsObject")) heavyCount++;
            else if (c.CompareTag("LightPhysicsObject")) lightCountTouching++;
            else if (c.CompareTag("Player") && plateActivationWeight == ActivationWeight.Light)
            {
                // Player counts as light
                lightCountTouching++;
            }
        }

        // If plate is Light, any heavy or light contact triggers immediately
        if (plateActivationWeight == ActivationWeight.Light)
        {
            if (heavyCount > 0 || lightCountTouching > 0)
            {
                if (!active)
                {
                    if (plateCoroutine != null) StopCoroutine(plateCoroutine);
                    plateCoroutine = StartCoroutine(PlatePressRoutine());
                }
                return;
            }
            else
            {
                if (plateCoroutine != null) StopCoroutine(plateCoroutine);
                plateCoroutine = StartCoroutine(PlateReleaseRoutine());
                return;
            }
        }

        // Heavy-plate logic: direct heavy triggers immediately; otherwise check stacked light objects above the plate
        if (heavyCount > 0)
        {
            if (!active)
            {
                if (plateCoroutine != null) StopCoroutine(plateCoroutine);
                plateCoroutine = StartCoroutine(PlatePressRoutine());
            }
            return;
        }

        // No heavy directly touching: count light objects within a vertical stack region above the plate
        int stackedLightCount = lightCountTouching; // start with ones actually touching

        if (lightToHeavyThreshold > 0 && myTriggerCollider != null)
        {
            // Build an overlap box above the plate that extends stackCheckHeight upward
            Bounds b = myTriggerCollider.bounds;
            Vector2 center = new Vector2(b.center.x, b.center.y + stackCheckHeight * 0.5f);
            Vector2 size = new Vector2(b.size.x, b.size.y + stackCheckHeight);

            Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f);
            foreach (var h in hits)
            {
                if (h == null) continue;
                if (plateContacts.Contains(h)) continue; // already counted
                if (h.CompareTag("LightPhysicsObject")) stackedLightCount++;
                else if (h.CompareTag("Player") && plateActivationWeight == ActivationWeight.Light) stackedLightCount++;
            }
        }

        if (lightToHeavyThreshold > 0 && stackedLightCount >= lightToHeavyThreshold)
        {
            if (!active)
            {
                if (plateCoroutine != null) StopCoroutine(plateCoroutine);
                plateCoroutine = StartCoroutine(PlatePressRoutine());
            }
            return;
        }

        // otherwise release
        if (plateCoroutine != null) StopCoroutine(plateCoroutine);
        plateCoroutine = StartCoroutine(PlateReleaseRoutine());
    }
}
