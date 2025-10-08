using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class MovingObject : MonoBehaviour
{
    [Header("Positions")]
    public Vector2 closedPosition;
    public Vector2 openPosition;
    [System.Serializable]
    public struct PositionEntry
    {
        public Vector2 position;
        public float rotationZ;
    }

    [Tooltip("List of positions (X,Y,RotationZ). First = Closed, Last = Open. Intermediate entries are steps when looping.")]
    public List<PositionEntry> positions = new List<PositionEntry>();

    [Header("Rotation")]
    public bool useRotation = false;
    public float closedRotationZ = 0f;
    public float openRotationZ = 0f;

    [Header("State")]
    public bool startsOpen = false;
    public bool alwaysOpen = false;
    public bool loopWhileOpen = false;
    [Tooltip("When enabled (and when both Always Open and Loop While Open are enabled), toggling the input triggers will reverse the object's movement direction smoothly.")]
    public bool reverseInputs = false;
    public float loopPause = 0.5f;

    [Header("Motion Settings")]
    public float moveSpeed = 5f;
    public float moveAcceleration = 30f;
    public float rotateSpeed = 360f;
    public float rotateAcceleration = 1080f;
    public bool useTweening = true;

    [Header("Player Parenting")]
    public bool carryPlayer = true; // Enable parenting via trigger
    [Tooltip("Multiplier applied to the platform velocity when giving it to the player on dismount.")]
    public float inheritVelocityMultiplier = 1f;

    [Header("Trigger Settings")]
    public List<Trigger> linkedTriggers = new List<Trigger>();
    public List<GameObject> requiredDestroyedObjects = new List<GameObject>();

    // Internal state
    private bool isOpen = false;
    private Coroutine loopCoroutine = null;
    private Coroutine moveCoroutine = null;
    private Coroutine circleCoroutine = null;
    // runtime control for reversing direction smoothly
    private bool requestReverse = false;
    private int loopDirection = 1; // 1 = forward (0..n-1), -1 = backward (n-1..0)
    private bool lastLinkedTriggersSatisfied = false;
    // pause/resume when unpowered
    private bool requestPause = false;
    private bool pausedByPower = false;
    private int pausedTargetIndex = -1;
    private float pausedAngleDeg = 0f;
    private const float positionThreshold = 0.01f;
    private const float rotationThreshold = 0.5f;

    private Vector3 lastPosition;
    private Vector3 currentVelocity;
    private Collider2D myCollider;

    private void Start()
    {
        myCollider = GetComponent<Collider2D>();
        lastPosition = transform.position;

        // Backwards-compat: populate positions list from legacy fields if empty
        if (positions == null || positions.Count == 0)
        {
            positions = new List<PositionEntry>();
            positions.Add(new PositionEntry { position = closedPosition, rotationZ = closedRotationZ });
            positions.Add(new PositionEntry { position = openPosition, rotationZ = openRotationZ });
        }

        if (alwaysOpen)
            SetOpenState(true);
        else
            SetOpenState(startsOpen);

        lastLinkedTriggersSatisfied = linkedTriggers.Count == 0 || AllLinkedTriggersActive();
    }

    private void Update()
    {
        float dt = Mathf.Max(Time.deltaTime, 1f / 60f);
        currentVelocity = (transform.position - lastPosition) / dt;
        lastPosition = transform.position;

        if (alwaysOpen)
        {
            if (!isOpen) SetOpenState(true);
            return;
        }

        bool triggersSatisfied = linkedTriggers.Count == 0 || AllLinkedTriggersActive();
        bool destroyedSatisfied = requiredDestroyedObjects.Count == 0 || AllRequiredDestroyed();
        bool shouldBeOpen = triggersSatisfied && destroyedSatisfied;

        // Normal open/close behavior
        if (shouldBeOpen != isOpen)
            SetOpenState(shouldBeOpen);

        // If configured, detect changes in linked trigger inputs and request a direction reverse
        // This feature only applies when alwaysOpen and loopWhileOpen and reverseInputs are enabled.
        if (alwaysOpen && loopWhileOpen && reverseInputs)
        {
            if (triggersSatisfied != lastLinkedTriggersSatisfied)
            {
                requestReverse = true;
            }
            lastLinkedTriggersSatisfied = triggersSatisfied;
        }
    }

    private bool AllLinkedTriggersActive()
    {
        foreach (var t in linkedTriggers)
            if (t == null || !t.IsActive) return false;
        return true;
    }

    private bool AllRequiredDestroyed()
    {
        foreach (var g in requiredDestroyedObjects)
            if (g != null) return false;
        return true;
    }

    public void SetOpenState(bool open)
    {
        if (isOpen == open) return;

        // remember previous state so we can detect if we were looping when closing
        bool wasLooping = isOpen && loopWhileOpen;

        isOpen = open;

        // If we're being closed while actively looping, request a smooth pause instead of
        // stopping coroutines immediately. The running coroutine will decelerate and set paused state.
        if (!isOpen && wasLooping)
        {
            requestPause = true;
            return;
        }

        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
            moveCoroutine = null;
        }
        if (loopCoroutine != null)
        {
            StopCoroutine(loopCoroutine);
            loopCoroutine = null;
        }

        if (circleCoroutine != null)
        {
            StopCoroutine(circleCoroutine);
            circleCoroutine = null;
        }

        if (isOpen)
        {
            // If we were previously paused by power, resume from that paused state instead of starting fresh
            if (pausedByPower)
            {
                // Resume routine handles starting the correct coroutines
                moveCoroutine = StartCoroutine(ResumeFromPause());
                return;
            }
            if (useCircularMovement)
            {
                circleCoroutine = StartCoroutine(CircleRoutine());
            }
            else if (loopWhileOpen)
            {
                loopCoroutine = StartCoroutine(LoopWhileOpen());
            }
            else
            {
                if (positions != null && positions.Count > 0)
                {
                    var last = positions[positions.Count - 1];
                    moveCoroutine = StartCoroutine(MoveToTargetRoutine(positions.Count - 1, last.position, last.rotationZ));
                }
            }
        }
        else
        {
            // If we were actively looping and the user closed mid-loop, leave the object where it was
            // (this is an intended feature). Only move to the closed position when not interrupting a loop.
            if (!wasLooping)
            {
                if (positions != null && positions.Count > 0)
                {
                    var first = positions[0];
                    moveCoroutine = StartCoroutine(MoveToTargetRoutine(0, first.position, first.rotationZ));
                }
            }
        }
    }

    private IEnumerator LoopWhileOpen()
    {
        if (positions == null || positions.Count == 0)
        {
            loopCoroutine = null;
            yield break;
        }

        // Iterate the list from first to last, waiting between steps. When the last is reached,
        // continue again from the first if still looping.
        while (loopWhileOpen && isOpen)
        {
            if (loopDirection >= 0)
            {
                for (int i = 0; i < positions.Count; i++)
                {
                    if (!loopWhileOpen || !isOpen) break;
                    var entry = positions[i];
                    yield return StartCoroutine(MoveToTargetRoutine(i, entry.position, entry.rotationZ));
                    if (!loopWhileOpen || !isOpen) break;
                    yield return new WaitForSeconds(loopPause);
                    if (requestReverse)
                    {
                        // handle reverse request: switch direction smoothly
                        requestReverse = false;
                        // flip direction
                        loopDirection = -1;
                        break;
                    }
                }
            }
            else
            {
                for (int i = positions.Count - 1; i >= 0; i--)
                {
                    if (!loopWhileOpen || !isOpen) break;
                    var entry = positions[i];
                    yield return StartCoroutine(MoveToTargetRoutine(i, entry.position, entry.rotationZ));
                    if (!loopWhileOpen || !isOpen) break;
                    yield return new WaitForSeconds(loopPause);
                    if (requestReverse)
                    {
                        requestReverse = false;
                        loopDirection = 1;
                        break;
                    }
                }
            }
        }

        loopCoroutine = null;
    }

    private IEnumerator MoveToTargetRoutine(int targetIndex, Vector2 target2D, float targetRotZ)
    {
        Vector3 target = new Vector3(target2D.x, target2D.y, transform.position.z);
        int currentTargetIndex = targetIndex;

        // (PointTurn removed) proceed with normal straight/tweened movement

        if (!useTweening)
        {
            transform.position = target;
            if (useRotation)
                transform.rotation = Quaternion.Euler(0f, 0f, targetRotZ);
            yield break;
        }

        float currentVel = 0f;
        float currentRotVel = 0f;

        while (true)
        {
            Vector3 currentPos = transform.position;
            Vector3 toTarget = target - currentPos;
            float dist = toTarget.magnitude;

            float angleNow = transform.rotation.eulerAngles.z;
            float angleDiff = Mathf.DeltaAngle(angleNow, targetRotZ);
            float absAngleDiff = Mathf.Abs(angleDiff);

            bool posClose = dist <= positionThreshold;
            bool rotClose = !useRotation || absAngleDiff <= rotationThreshold;

            if (posClose && rotClose)
                break;

            if (!posClose)
            {
                float desiredSpeed = Mathf.Min(moveSpeed, Mathf.Sqrt(2f * Mathf.Max(0.0001f, moveAcceleration) * dist));
                currentVel = Mathf.MoveTowards(currentVel, desiredSpeed, moveAcceleration * Time.deltaTime);
                float moveStep = currentVel * Time.deltaTime;

                if (moveStep >= dist)
                    transform.position = target;
                else
                    transform.position = currentPos + toTarget.normalized * moveStep;
            }
            else
            {
                currentVel = Mathf.MoveTowards(currentVel, 0f, moveAcceleration * Time.deltaTime);
            }

            // Handle reverse request: if reversing was requested, decelerate smoothly and exit so
            // the loop controller can flip direction without snapping the object.
            if (requestReverse && alwaysOpen && loopWhileOpen && reverseInputs)
            {
                // Decelerate translation to a stop smoothly
                int oldDir = loopDirection;
                while (Mathf.Abs(currentVel) > 1e-3f)
                {
                    float dt = Mathf.Max(Time.deltaTime, 1f / 60f);
                    currentVel = Mathf.MoveTowards(currentVel, 0f, moveAcceleration * dt);
                    Vector3 step = (toTarget.sqrMagnitude > 1e-6f ? toTarget.normalized : Vector3.zero) * currentVel * dt;
                    transform.position += step;
                    if (useRotation)
                    {
                        currentRotVel = Mathf.MoveTowards(currentRotVel, 0f, rotateAcceleration * dt);
                    }
                    yield return null;
                }

                // consume request, flip loop direction and set new target to the previous index (the source)
                requestReverse = false;
                loopDirection = -oldDir;
                int sourceIndex = currentTargetIndex - oldDir;
                if (positions == null || positions.Count == 0)
                {
                    yield break;
                }
                sourceIndex = Mathf.Clamp(sourceIndex, 0, positions.Count - 1);
                currentTargetIndex = sourceIndex;
                target2D = positions[currentTargetIndex].position;
                targetRotZ = positions[currentTargetIndex].rotationZ;
                target = new Vector3(target2D.x, target2D.y, transform.position.z);
                // continue loop and accelerate toward the new target
            }

            // Handle pause request (power off) — smoothly decelerate and store paused target index so we can resume
            if (requestPause)
            {
                requestPause = false;
                // decelerate to stop
                while (Mathf.Abs(currentVel) > 1e-3f)
                {
                    float dt = Mathf.Max(Time.deltaTime, 1f / 60f);
                    currentVel = Mathf.MoveTowards(currentVel, 0f, moveAcceleration * dt);
                    Vector3 step = (toTarget.sqrMagnitude > 1e-6f ? toTarget.normalized : Vector3.zero) * currentVel * dt;
                    transform.position += step;
                    if (useRotation)
                        currentRotVel = Mathf.MoveTowards(currentRotVel, 0f, rotateAcceleration * dt);
                    yield return null;
                }

                // store paused info
                pausedByPower = true;
                pausedTargetIndex = currentTargetIndex;
                // leave target angle as-is (targetRotZ)
                yield break;
            }

            if (useRotation && !rotClose)
            {
                float desiredRotSpeed = Mathf.Min(rotateSpeed, Mathf.Sqrt(2f * Mathf.Max(0.0001f, rotateAcceleration) * absAngleDiff));
                currentRotVel = Mathf.MoveTowards(currentRotVel, desiredRotSpeed, rotateAcceleration * Time.deltaTime);
                float rotStep = currentRotVel * Time.deltaTime;

                if (rotStep >= absAngleDiff)
                    transform.rotation = Quaternion.Euler(0f, 0f, targetRotZ);
                else
                    transform.rotation = Quaternion.Euler(0f, 0f, angleNow + Mathf.Sign(angleDiff) * rotStep);
            }
            else if (useRotation)
            {
                currentRotVel = Mathf.MoveTowards(currentRotVel, 0f, rotateAcceleration * Time.deltaTime);
            }

            yield return null;
        }

        transform.position = target;
        if (useRotation)
            transform.rotation = Quaternion.Euler(0f, 0f, targetRotZ);

        moveCoroutine = null;
    }

    // (PointTurn/FullTurn logic removed)

    // ───────────────────────────────────────────────
    // PLAYER PARENTING VIA TRIGGER
    // ───────────────────────────────────────────────
    private void OnTriggerEnter2D(Collider2D col)
    {
        if (!carryPlayer) return;
        // Only parent objects tagged as Player or Physics Object
        bool isPlayer = col.CompareTag("Player");
        bool isPhysicsObject = col.CompareTag("LightPhysicsObject") || col.CompareTag("HeavyPhysicsObject");
        if (!isPlayer && !isPhysicsObject) return;

        col.transform.SetParent(transform);
        Debug.Log($"Mounted platform: {col.name} (Player={isPlayer}, PhysicsObject={isPhysicsObject})");
    }

    private void OnTriggerExit2D(Collider2D col)
    {
        if (!carryPlayer) return;
        // Only unparent objects tagged as Player or Physics Object
        bool isPlayer = col.CompareTag("Player");
        bool isPhysicsObject = col.CompareTag("LightPhysicsObject") || col.CompareTag("HeavyPhysicsObject");
        if (!isPlayer && !isPhysicsObject) return;

        // If the object has a Rigidbody2D, give it the platform's world velocity for this frame
        Rigidbody2D rb = col.attachedRigidbody ?? col.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            Vector2 platformVel2D = new Vector2(currentVelocity.x, currentVelocity.y) * inheritVelocityMultiplier;
            Vector2 prevVel = rb.linearVelocity;
            rb.linearVelocity = prevVel + platformVel2D;
            Debug.Log($"Dismounted platform: {col.name} (Player={isPlayer}, PhysicsObject={isPhysicsObject}) — applied platform velocity {platformVel2D}. New vel: {rb.linearVelocity}");
        }
        else
        {
            Debug.Log($"Dismounted platform: {col.name} (Player={isPlayer}, PhysicsObject={isPhysicsObject}) — no Rigidbody2D to apply velocity.");
        }

        // Unparent after transferring velocity
        col.transform.SetParent(null);
        Debug.Log($"Unparented {col.name} from platform.");
    }

    public Vector3 GetPlatformVelocity() => currentVelocity;

    public void Open() => SetOpenState(true);
    public void Close() => SetOpenState(false);
    public void Toggle() => SetOpenState(!isOpen);
    public bool IsOpen => isOpen;

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        // Draw configured positions (if present)
        if (positions != null && positions.Count > 0)
        {
            Gizmos.color = Color.green;
            // draw spheres for each position and lines between them
            for (int i = 0; i < positions.Count; i++)
            {
                var p = positions[i];
                Gizmos.DrawSphere(new Vector3(p.position.x, p.position.y, transform.position.z), 0.1f);
                if (i > 0)
                {
                    var prev = positions[i - 1];
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawLine(new Vector3(prev.position.x, prev.position.y, transform.position.z), new Vector3(p.position.x, p.position.y, transform.position.z));
                    Gizmos.color = Color.green;
                }
            }
        }

        // Draw circular path gizmo if enabled
        if (useCircularMovement && positions != null && positions.Count > 0)
        {
                // Draw an arc of the circle according to arc settings (start angle + sweep)
                float radius = Mathf.Max(0f, circleCircumference / (2f * Mathf.PI));
                Vector2 closed = positions[0].position;
                Vector3 center = new Vector3(closed.x, closed.y - radius, transform.position.z);

                Gizmos.color = Color.cyan;
                int segments = Mathf.Max(8, circleGizmoSegments);
                float startDeg = circleArcStartDegrees;
                float sweepDeg = circleArcSweepDegrees;
                for (int i = 0; i < segments; i++)
                {
                    float t0 = startDeg + (float)i / segments * sweepDeg;
                    float t1 = startDeg + (float)(i + 1) / segments * sweepDeg;
                    float r0 = t0 * Mathf.Deg2Rad;
                    float r1 = t1 * Mathf.Deg2Rad;
                    Vector3 p0 = center + new Vector3(Mathf.Sin(r0) * radius, Mathf.Cos(r0) * radius, 0f);
                    Vector3 p1 = center + new Vector3(Mathf.Sin(r1) * radius, Mathf.Cos(r1) * radius, 0f);
                    Gizmos.DrawLine(p0, p1);
                }
        }
    }
#endif

    // Circular movement inspector fields
    [Header("Circular Movement")]
    [Tooltip("If enabled, when opened the object will move on a circular path whose top-most point\n is the 'Closed' position (first entry in the positions list). The rest of the positions are ignored.")]
    public bool useCircularMovement = false;
    [Tooltip("Circumference of circle; radius = circumference / (2*pi)")]
    public float circleCircumference = Mathf.PI * 2f;
    [Tooltip("Revolutions per second")]
    public float circleRevolutionsPerSecond = 0.25f;
    public bool circleClockwise = true;
    [Range(8, 128)]
    public int circleGizmoSegments = 48;
    [Tooltip("Start angle in degrees for the arc (0 = top-most point, increasing clockwise when circleArcClockwise=true).")]
    public float circleArcStartDegrees = 0f;
    [Tooltip("Sweep in degrees for the arc. 360 = full circle.")]
    public float circleArcSweepDegrees = 360f;
    [Tooltip("If true, the arc motion will ping-pong between start and end; otherwise it will rotate continuously in the chosen direction.")]
    public bool circleArcPingPong = false;
    [Tooltip("Angular speed in revolutions per second for arc motion (if pingpong=true, controls speed of traversal).")]
    public float circleArcRevolutionsPerSecond = 0.25f;
    public bool circleArcClockwise = true;

    // (PointTurn / FullTurn removed) Circular movement is configurable below.

    private IEnumerator CircleRoutine()
    {
        if (positions == null || positions.Count == 0)
        {
            circleCoroutine = null;
            yield break;
        }

        Vector2 closed = positions[0].position;
        float radius = Mathf.Max(0f, circleCircumference / (2f * Mathf.PI));
        Vector3 center = new Vector3(closed.x, closed.y - radius, transform.position.z);

        // arc parameters
        float startDeg = circleArcStartDegrees;
        float sweepDeg = circleArcSweepDegrees;
        float totalRevsPerSec = circleArcRevolutionsPerSecond;
        bool clockwise = circleArcClockwise;

        // Compute degrees per second for arc traversal. If useTweening is enabled, derive the angular speed
        // from the configured linear moveSpeed so circle motion follows the same tweening feel.
        float degreesPerSec;
        if (useTweening)
        {
            // angular speed (rad/s) = linear_speed / radius -> deg/s = rad/s * Rad2Deg
            degreesPerSec = (moveSpeed / Mathf.Max(1e-6f, radius)) * Mathf.Rad2Deg;
        }
        else
        {
            degreesPerSec = totalRevsPerSec * 360f;
        }

        // If the arc is actually a full circle and no ping-pong, prefer the legacy circleRevolutionsPerSecond when set
        if (!circleArcPingPong && Mathf.Approximately(Mathf.Abs(sweepDeg), 360f) && !Mathf.Approximately(circleRevolutionsPerSecond, 0f))
        {
            degreesPerSec = circleRevolutionsPerSecond * 360f;
        }

        float angleDeg = startDeg;
        float direction = clockwise ? 1f : -1f;
        // angular velocity in deg/s
        float angularVelocity = degreesPerSec * direction;

        while (useCircularMovement && isOpen)
        {
            float dt = Mathf.Max(Time.deltaTime, 1f / 60f);

            // If a reverse request is pending and conditions match, smoothly decelerate and invert angular velocity
            if (requestReverse && alwaysOpen && loopWhileOpen && reverseInputs)
            {
                requestReverse = false; // consume request
                // smoothly decelerate to 0
                while (Mathf.Abs(angularVelocity) > 1e-2f)
                {
                    float ddt = Mathf.Max(Time.deltaTime, 1f / 60f);
                    angularVelocity = Mathf.MoveTowards(angularVelocity, 0f, 360f * dt); // arbitrary decel rate
                    float a2 = angleDeg * Mathf.Deg2Rad;
                    float x2 = radius * Mathf.Sin(a2);
                    float y2 = radius * Mathf.Cos(a2);
                    Vector3 pos2 = center + new Vector3(x2, y2, 0f);
                    pos2.z = transform.position.z;
                    transform.position = pos2;
                    yield return null;
                }

                // invert direction and set angularVelocity to target speed in opposite direction
                direction *= -1f;
                angularVelocity = degreesPerSec * direction;
            }

            // Handle pause request during circular motion
            if (requestPause)
            {
                requestPause = false;
                // decelerate angular velocity to zero and store the current angle
                while (Mathf.Abs(angularVelocity) > 1e-2f)
                {
                    float ddt = Mathf.Max(Time.deltaTime, 1f / 60f);
                    angularVelocity = Mathf.MoveTowards(angularVelocity, 0f, 360f * dt);
                    float a2 = angleDeg * Mathf.Deg2Rad;
                    float x2 = radius * Mathf.Sin(a2);
                    float y2 = radius * Mathf.Cos(a2);
                    Vector3 pos2 = center + new Vector3(x2, y2, 0f);
                    pos2.z = transform.position.z;
                    transform.position = pos2;
                    yield return null;
                }

                pausedByPower = true;
                pausedAngleDeg = angleDeg;
                yield break;
            }

            if (circleArcPingPong)
            {
                // move angle along the sweep back and forth using angularVelocity
                float travelDeg = angularVelocity * dt;
                angleDeg += travelDeg;
                float relative = angleDeg - startDeg;
                if (relative > sweepDeg)
                {
                    angleDeg = startDeg + sweepDeg - (relative - sweepDeg);
                    angularVelocity = -angularVelocity;
                }
                else if (relative < 0f)
                {
                    angleDeg = startDeg - relative;
                    angularVelocity = -angularVelocity;
                }
            }
            else
            {
                float travelDeg = angularVelocity * dt;
                angleDeg += travelDeg;
                // wrap angle back into [startDeg, startDeg + sweepDeg) range
                float rangeStart = startDeg;
                float rangeEnd = startDeg + sweepDeg;
                while (angleDeg >= rangeEnd) angleDeg -= sweepDeg;
                while (angleDeg < rangeStart) angleDeg += sweepDeg;
            }

            float a = angleDeg * Mathf.Deg2Rad;
            float x = radius * Mathf.Sin(a);
            float y = radius * Mathf.Cos(a);
            Vector3 pos = center + new Vector3(x, y, 0f);
            pos.z = transform.position.z;
            transform.position = pos;

            yield return null;
        }

        circleCoroutine = null;
    }

    private IEnumerator ResumeFromPause()
    {
        if (!pausedByPower)
        {
            yield break;
        }

        pausedByPower = false;

        // If circular movement was paused (pausedAngleDeg within circle), resume circular motion
        if (useCircularMovement)
        {
            // start circle and set initial angle to pausedAngleDeg
            float startDeg = circleArcStartDegrees; // param ignored here; we use pausedAngleDeg state
            // small helper to set transform position to pausedAngleDeg
            float radius = Mathf.Max(0f, circleCircumference / (2f * Mathf.PI));
            Vector2 closed = positions[0].position;
            Vector3 center = new Vector3(closed.x, closed.y - radius, transform.position.z);
            float a = pausedAngleDeg * Mathf.Deg2Rad;
            Vector3 pos = center + new Vector3(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius, 0f);
            pos.z = transform.position.z;
            transform.position = pos;
            // now start the circle routine
            circleCoroutine = StartCoroutine(CircleRoutine());
            yield break;
        }

        // Otherwise resume positional movement to pausedTargetIndex
        if (pausedTargetIndex >= 0 && positions != null && pausedTargetIndex < positions.Count)
        {
            var entry = positions[pausedTargetIndex];
            moveCoroutine = StartCoroutine(MoveToTargetRoutine(pausedTargetIndex, entry.position, entry.rotationZ));
            pausedTargetIndex = -1;
        }
    }
}
