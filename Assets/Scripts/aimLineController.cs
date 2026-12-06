using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class AimLineController : MonoBehaviour
{
    public Transform throwPoint;
    public Transform player;
    public ThrowController throwController;

    [Header("Aim Line Settings")]
    public float lineLength = 12f;
    public float downwardAngle = 0.08f;

    private LineRenderer line;

    void Start()
    {
        line = GetComponent<LineRenderer>();

        line.positionCount = 2;
        line.useWorldSpace = true;
        line.startWidth = 0.06f;
        line.endWidth = 0.015f;
    }

    void LateUpdate()
    {
        if (throwPoint == null ||
            player == null ||
            throwController == null)
        {
            return;
        }

        // Hide the line after throwing
        line.enabled = !throwController.HasThrown;

        if (!line.enabled)
            return;

        // Start slightly in front of the disc
        Vector3 start =
            throwPoint.position +
            throwController.AimDirection * 0.3f;

        // Extend forward in the aiming direction
        Vector3 end =
            start +
            throwController.AimDirection * lineLength;

        line.SetPosition(0, start);
        line.SetPosition(1, end);
    }
}