using System.Collections;
using UnityEngine;

/// <summary>
/// Attach this to each clown target GameObject.
/// Requires a Rigidbody + Collider tagged "Clown".
///
/// Approach: the clown never moves from its spot. On hit it rotates in place
/// from standing (vertical) to lying flat (horizontal) over a short duration,
/// tipping toward whichever side it was hit from. After a random delay it
/// snaps back to its exact original standing position/rotation.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ClownTarget : MonoBehaviour
{
    public enum State { Standing, Knocked }

    [Header("Respawn Timing")]
    [SerializeField] private float minRespawnDelay = 3f;
    [SerializeField] private float maxRespawnDelay = 6f;

    [Header("Scoring")]
    [SerializeField] private int pointsPerHit = 10;

    [Header("Knockdown Animation")]
    [SerializeField] private float fallDuration = 0.25f; // time to go from standing to flat
    [SerializeField] private Transform basePivot; // optional: an empty child placed at the clown's feet

    public State CurrentState { get; private set; } = State.Standing;

    private Rigidbody rb;
    private Vector3 standPosition;
    private Quaternion standRotation;
    private Vector3 pivotPoint; // world-space point at the base of the clown, computed once
    private Coroutine respawnRoutine;
    private Coroutine fallRoutine;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        standPosition = transform.position;
        standRotation = transform.rotation;

        pivotPoint = CalculatePivotPoint();

        // Always kinematic: the clown is fully controlled by this script's
        // transform manipulation, never by the physics solver. This prevents
        // the ball's collision impulse from twisting/rotating it on impact
        // before the fall coroutine takes over.
        rb.isKinematic = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }

    private Vector3 CalculatePivotPoint()
    {
        if (basePivot != null)
        {
            return basePivot.position;
        }

        // Fallback: use the bottom of the collider's bounds as the "feet"
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            Vector3 bottom = col.bounds.min; // world space
            return new Vector3(transform.position.x, bottom.y, transform.position.z);
        }

        // Last resort: just use the object's own position
        return transform.position;
    }

    /// <summary>
    /// Call this from the ball / projectile script when it collides with this clown.
    /// Pass the world-space hit point / direction so the fall axis makes sense.
    /// </summary>
    public void Hit(Vector3 hitPoint, Vector3 hitDirection)
    {
        if (CurrentState != State.Standing) return; // already down, ignore extra hits
        if (GameManager.Instance != null && !GameManager.Instance.IsGameActive) return;

        KnockDown(hitDirection);
    }

    // Overload for simple calls that don't care about impact direction
    public void Hit()
    {
        Hit(transform.position, transform.forward);
    }

    private void KnockDown(Vector3 hitDirection)
    {
        CurrentState = State.Knocked;

        // Always fall the same way: straight backward relative to the clown's
        // own original standing orientation - not dependent on where the ball
        // hit from, so every fall lands flat/horizontal and consistent.
        Vector3 fallAxis = standRotation * Vector3.right;

        if (fallRoutine != null) StopCoroutine(fallRoutine);
        fallRoutine = StartCoroutine(TipOver(fallAxis));

        GameManager.Instance?.AddScore(pointsPerHit);
        GameManager.Instance?.RegisterClownStateChange();

        // Schedule this specific clown to pop back up after a random delay
        respawnRoutine = StartCoroutine(RespawnAfterDelay());
    }

    private IEnumerator TipOver(Vector3 fallAxis)
    {
        const float targetAngle = 90f;
        float elapsed = 0f;
        float previousAngle = 0f;

        while (elapsed < fallDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fallDuration);
            float currentAngle = Mathf.Lerp(0f, targetAngle, t);
            float delta = currentAngle - previousAngle;

            // Rotating around the base pivot (not transform.position) makes it
            // hinge from the feet instead of spinning through the middle
            transform.RotateAround(pivotPoint, fallAxis, delta);

            previousAngle = currentAngle;
            yield return null;
        }
    }

    private IEnumerator RespawnAfterDelay()
    {
        float delay = Random.Range(minRespawnDelay, maxRespawnDelay);
        yield return new WaitForSeconds(delay);

        StandUp();
    }

    private void StandUp()
    {
        CurrentState = State.Standing;

        // Snap back exactly to the original standing spot and facing
        transform.SetPositionAndRotation(standPosition, standRotation);

        GameManager.Instance?.RegisterClownStateChange();
    }

    /// <summary>
    /// Immediately forces this clown upright, cancelling any pending respawn timer
    /// or in-progress fall animation.
    /// Used by GameManager on game start and the "all clowns down" reset rule.
    /// </summary>
    public void ForceStandUp()
    {
        if (respawnRoutine != null)
        {
            StopCoroutine(respawnRoutine);
            respawnRoutine = null;
        }

        if (fallRoutine != null)
        {
            StopCoroutine(fallRoutine);
            fallRoutine = null;
        }

        StandUp();
    }
}