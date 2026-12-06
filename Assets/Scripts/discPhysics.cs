using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class DiscPhysics : MonoBehaviour
{
    [Header("Disc Properties")]
    public float airDensity = 1.225f;
    public float discRadius = 0.105f;

    [Header("Lift Settings")]
    public float baseLiftCoefficient = 0.38f;
    public float liftAngleSensitivity = 1.2f;
    public float maxLiftCoefficient = 0.9f;

    [Header("Drag Settings")]
    public float baseDragCoefficient = 0.08f;
    public float inducedDrag = 0.12f;

    [Header("Flight Settings")]
    public float minimumFlightSpeed = 0.5f;

    [Header("Turn and Fade")]
    public float turnStrength = 0.18f;
    public float fadeStrength = 0.32f;
    public float releaseAngleInfluence = 0.015f;

    private float initialFlightSpeed = 1f;
    private bool forehandFlight = false;
    private float flightReleaseAngle = 0f;

    [Header("Debugging")]
    public bool showDebugInfo = false;

    private Rigidbody rb;
    private bool isFlying = false;
    private bool isGrounded = false;
    public bool IsGrounded => isGrounded;
    private float nextDebugTime = 0f;

    [Header("Wind Physics")]
    public float windInfluence = 0.09f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        if (!isFlying || rb.isKinematic || isGrounded)
            return;

        Vector3 velocity = rb.linearVelocity;
        float speed = velocity.magnitude;

        if (speed < minimumFlightSpeed)
            return;

        // Disc area: A = pi * r^2
        float area = Mathf.PI * discRadius * discRadius;

        // Dynamic pressure: q = 0.5 * rho * V^2
        float dynamicPressure =
            0.5f * airDensity * speed * speed;

        Vector3 airflowDirection = velocity.normalized;

        // Disc normal points out of the top surface
        Vector3 discNormal = transform.up;

        // Angle between the disc's plane and airflow
        // Positive values indicate nose-up orientation
        float angleOfAttack = Mathf.Asin(
            Mathf.Clamp(
                Vector3.Dot(discNormal, -airflowDirection),
                -1f,
                1f
            )
        );

        // Approximate lift coefficient based on angle
        float liftCoefficient = Mathf.Clamp(
            baseLiftCoefficient +
            liftAngleSensitivity * angleOfAttack,
            -0.15f,
            maxLiftCoefficient
        );

        // Lift magnitude
        float liftForce =
            dynamicPressure * area * liftCoefficient;

        // Lift direction is perpendicular to airflow
        // and follows the disc's orientation
        Vector3 liftDirection = Vector3.ProjectOnPlane(
            discNormal,
            airflowDirection
        );

        if (liftDirection.sqrMagnitude > 0.0001f)
        {
            liftDirection.Normalize();

            rb.AddForce(
                liftDirection * liftForce,
                ForceMode.Force
            );
        }

        // Drag grows with lift and opposes movement
        float dragCoefficient =
            baseDragCoefficient +
            inducedDrag * liftCoefficient * liftCoefficient;

        float dragForce =
            dynamicPressure * area * dragCoefficient;

        rb.AddForce(
            -airflowDirection * dragForce,
            ForceMode.Force
        );

        // Apply gentle horizontal wind while flying
        rb.AddForce(
            windController.CurrentWind * windInfluence,
            ForceMode.Acceleration
        );

        // Natural turn and fade
        Vector3 horizontalVelocity = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );

        if (horizontalVelocity.sqrMagnitude > 0.01f)
        {
            float speedRatio = Mathf.Clamp01(
                speed / initialFlightSpeed
            );

            // Turn happens primarily at high speed
            float turnAmount = Mathf.InverseLerp(
                0.65f, 0.95f, speedRatio
            );

            // Fade increases as the disc slows down
            float fadeAmount = 1f - Mathf.InverseLerp(
                0.35f, 0.80f, speedRatio
            );

            // Hyzer reduces turn and increases fade.
            // Anhyzer increases turn and reduces fade.
            float angleModifier =
                flightReleaseAngle * releaseAngleInfluence;

            float turn = turnStrength * turnAmount *
                Mathf.Max(0.25f, 1f - angleModifier);

            float fade = fadeStrength * fadeAmount *
                Mathf.Max(0.25f, 1f + angleModifier);

            // Right of the direction of travel
            Vector3 rightDirection = Vector3.Cross(
                Vector3.up,
                horizontalVelocity.normalized
            );

            // Backhand turns right and fades left.
            // Forehand mirrors the behavior.
            float throwSign = forehandFlight ? -1f : 1f;

            float sidewaysAcceleration =
                (turn - fade) * throwSign;

            rb.AddForce(
                rightDirection * sidewaysAcceleration,
                ForceMode.Acceleration
            );
        }

        // Optional diagnostics, twice per second
        if (showDebugInfo && Time.time >= nextDebugTime)
        {
            Debug.Log(
                "Speed: " + speed.ToString("F2") +
                " m/s | AoA: " +
                (angleOfAttack * Mathf.Rad2Deg).ToString("F1") +
                " deg | Lift: " +
                liftForce.ToString("F2") + " N"
            );

            nextDebugTime = Time.time + 0.5f;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        Debug.Log("DISC COLLIDED WITH: " + collision.gameObject.name);
        CheckGroundContact(collision);
    }

    void OnCollisionStay(Collision collision)
    {
        CheckGroundContact(collision);
    }

    void OnCollisionExit(Collision collision)
    {
        isGrounded = false;
    }

    void CheckGroundContact(Collision collision)
    {
        foreach (ContactPoint contact in collision.contacts)
        {
            if (Vector3.Dot(contact.normal, Vector3.up) > 0.5f)
            {
                isGrounded = true;
                return;
            }
        }
    }

    public void StartFlight(
        float launchSpeed,
        bool isForehand,
        float releaseAngle
    )
    {
        isFlying = true;
        isGrounded = false;

        initialFlightSpeed = Mathf.Max(launchSpeed, 1f);
        forehandFlight = isForehand;
        flightReleaseAngle = releaseAngle;
    }

    public void ResetFlight()
    {
        isFlying = false;
        isGrounded = false;
    }
}