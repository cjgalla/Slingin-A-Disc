using UnityEngine;

public class leafSlowdown : MonoBehaviour
{
    [Header("Leaf Slowdown")]
    [Range(0f, 1f)]
    public float speedMultiplier = 0.70f;

    void OnTriggerEnter(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;

        if (rb == null || rb.isKinematic)
            return;

        if (!rb.CompareTag("Disc"))
            return;

        DiscPhysics physics = rb.GetComponent<DiscPhysics>();

        if (physics == null || physics.IsGrounded)
            return;

        float speedBefore = rb.linearVelocity.magnitude;

        rb.linearVelocity *= speedMultiplier;

        float speedAfter = rb.linearVelocity.magnitude;

        Debug.Log(
            "LEAF HIT! Speed before: " + speedBefore.ToString("F2") +
            " | Speed after: " + speedAfter.ToString("F2")
        );
    }
}