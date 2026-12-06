using UnityEngine;

public class basketCatch : MonoBehaviour
{
    public ThrowController throwController;

    [Header("Basket Settings")]
    public float catchSpeed = 3f;
    public float chainSlowdown = 0.4f;

    private bool completed = false;

    void OnTriggerEnter(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;

        if (rb == null || !rb.CompareTag("Disc"))
            return;

        if (completed || rb.isKinematic)
            return;

        // Simulate the chains absorbing momentum
        rb.linearVelocity *= chainSlowdown;
    }

    void OnTriggerStay(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;

        if (rb == null || !rb.CompareTag("Disc"))
            return;

        if (completed || rb.isKinematic)
            return;

        if (rb.linearVelocity.magnitude <= catchSpeed)
        {
            completed = true;

            if (throwController != null)
                throwController.CompleteHole();
        }
    }
    public void ResetCatch()
    {
        completed = false;
    }
}
