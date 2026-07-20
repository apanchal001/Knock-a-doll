using System;
using UnityEngine;

/// <summary>
/// Put this on the ball prefab (with a Rigidbody + Collider).
/// On hitting a clown: plays a hit sound, then destroys itself and tells
/// the BallSpawner it's gone so the next ball can be spawned.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ClownBall : MonoBehaviour
{
    [SerializeField] private string clownTag = "Clown";

    [Header("Hit Audio")]
    [SerializeField] private AudioClip hitClip;
    [SerializeField] private float volume = 1f;

    private Rigidbody rb;

    /// <summary>
    /// Assigned by BallSpawner right after instantiating, so this ball can
    /// report back when it's destroyed (used up, i.e. hit a clown).
    /// </summary>
    public Action OnBallUsed;

    /// <summary>
    /// Fires once when the ball is grabbed/picked up. Wire this up from your
    /// grab interactable's "Select Entered" event (Meta XR SDK / XR Interaction
    /// Toolkit) to call NotifyPickedUp().
    /// </summary>
    public Action OnBallPickedUp;

    private bool alreadyHit; // guards against double-triggering on multi-collision frames
    private bool alreadyPickedUp; // guards against re-triggering spawn on re-grabs

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    /// <summary>
    /// Call this from your XR grab interactable's "Select Entered" UnityEvent
    /// (drag this ball's GameObject into the event, pick ClownBall.NotifyPickedUp).
    /// </summary>
    public void NotifyPickedUp()
    {
        if (alreadyPickedUp) return;
        alreadyPickedUp = true;

        OnBallPickedUp?.Invoke();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (alreadyHit) return;

        if (collision.collider.CompareTag(clownTag))
        {
            ClownTarget clown = collision.collider.GetComponentInParent<ClownTarget>();
            if (clown != null)
            {
                alreadyHit = true;

                ContactPoint contact = collision.GetContact(0);
                Vector3 hitDirection = rb.linearVelocity.sqrMagnitude > 0.01f
                    ? rb.linearVelocity.normalized
                    : (contact.point - transform.position).normalized;

                clown.Hit(contact.point, hitDirection);

                // Play the hit sound at this position, then destroy the ball
                if (hitClip != null)
                {
                    AudioSource.PlayClipAtPoint(hitClip, contact.point, volume);
                }

                DestroyBall();
            }
        }
    }

    private void DestroyBall()
    {
        OnBallUsed?.Invoke();
        Destroy(gameObject);
    }
}