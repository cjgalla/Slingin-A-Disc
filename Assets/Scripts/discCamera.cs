using UnityEngine;

public class DiscCamera : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Transform disc;
    public ThrowController throwController;

    [Header("Camera Settings")]
    public float followDistance = 5f;
    public float cameraHeight = 2.5f;
    public float smoothTime = 0.15f;
    public float shoulderOffset = 1.2f;

    [Header("Collision Avoidance")]
    public float cameraRadius = 0.3f;
    public float collisionPadding = 0.15f;
    public float minimumDistance = 0.5f;
    public LayerMask obstructionLayers = ~0;

    private bool followingDisc = false;

    private Vector3 flightDirection;
    private Vector3 cameraVelocity;

    void Start()
    {
        if (player != null)
        {
            flightDirection = player.forward;
        }
    }

    void LateUpdate()
    {
        if (player == null || disc == null) return;

        Vector3 targetPosition;
        Vector3 lookTarget;
        Vector3 focusPoint;

        if (followingDisc)
        {
            // Follow behind the disc's travel direction
            targetPosition =
                disc.position -
                flightDirection * followDistance +
                Vector3.up * cameraHeight;

            lookTarget =
                disc.position + flightDirection * 3f;

            focusPoint = disc.position + Vector3.up * 0.3f;
        }
        else
        {
            // Stay behind and above the player
            targetPosition =
                player.position -
                player.forward * followDistance +
                player.right * shoulderOffset +
                Vector3.up * cameraHeight;

            if (throwController != null)
            {
                lookTarget =
                    disc.position +
                    throwController.AimDirection * 10f;
            }
            else
            {
                lookTarget =
                    disc.position +
                    player.forward * 10f;
            }

            focusPoint = player.position + Vector3.up * 1.5f;
        }

        // Move closer if scenery blocks the desired position
        targetPosition = AvoidObstacles(focusPoint, targetPosition);

        // Smooth camera movement
        Vector3 smoothPosition = Vector3.SmoothDamp(
            transform.position,
            targetPosition,
            ref cameraVelocity,
            smoothTime
        );

        // Check again so smoothing doesn't move through trees
        transform.position = AvoidObstacles(
            focusPoint,
            smoothPosition
        );

        // Rotate camera toward the target
        Vector3 lookDirection =
            lookTarget - transform.position;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(lookDirection);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                Time.deltaTime * 8f
            );
        }
    }

    Vector3 AvoidObstacles(Vector3 focusPoint, Vector3 desiredPosition)
    {
        Vector3 direction = desiredPosition - focusPoint;
        float distance = direction.magnitude;

        if (distance < 0.001f)
            return desiredPosition;

        direction /= distance;

        RaycastHit[] hits = Physics.SphereCastAll(
            focusPoint,
            cameraRadius,
            direction,
            distance,
            obstructionLayers,
            QueryTriggerInteraction.Ignore
        );

        float nearestDistance = distance;

        foreach (RaycastHit hit in hits)
        {
            Transform hitTransform = hit.collider.transform;

            // Ignore our player, disc, and camera
            if (hitTransform.IsChildOf(player) ||
                hitTransform.IsChildOf(disc) ||
                hitTransform.IsChildOf(transform))
                continue;

            if (hit.distance < nearestDistance)
                nearestDistance = hit.distance;
        }

        if (nearestDistance < distance)
        {
            float safeDistance = Mathf.Max(
                minimumDistance,
                nearestDistance - collisionPadding
            );

            safeDistance = Mathf.Min(safeDistance, distance);

            return focusPoint + direction * safeDistance;
        }

        return desiredPosition;
    }

    public void FollowDisc(Vector3 releaseDirection)
    {
        flightDirection = releaseDirection.normalized;
        followingDisc = true;
    }

    public void FollowPlayer()
    {
        followingDisc = false;
        cameraVelocity = Vector3.zero;
    }
}