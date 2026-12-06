using UnityEngine;
using UnityEngine.InputSystem;

public class ThrowController : MonoBehaviour
{
    public Rigidbody disc;
    public Transform throwPoint;
    public DiscCamera discCamera;

    [Header("Throw Settings")]
    public float throwSpeed = 15f;
    public float upwardSpeed = 3f;
    public float minimumPower = 0.2f;
    public DiscPhysics discPhysics;

    public enum DiscType
    {
        Driver,
        Midrange,
        Putter,
        UnderstableMidrange,
        UnderstableDriver
    }
    [Header("Disc Selection")]
    public DiscType selectedDisc = DiscType.Midrange;

    public Renderer discRenderer;
    public Material driverMaterial;
    public Material midrangeMaterial;
    public Material putterMaterial;
    public Material understableMidrangeMaterial;
    public Material understableDriverMaterial;

    [Header("Throw Style")]
    public bool isForehand = false;

    [Header("Release Angle")]
    [Range(-30f, 30f)]
    public float releaseAngle = 0f;
    public float angleStep = 5f;

    [Header("Power Meter")]
    public float meterSpeed = 1.0f;

    [Header("Mouse Aiming")]
    public float mouseSensitivity = 0.15f;

    private bool hasThrown = false;
    public bool HasThrown => hasThrown;
    private bool meterRunning = false;

    private float currentPower = 0f;
    private float meterDirection = 1f;

    [Header("Vertical Aiming")]
    public float verticalSensitivity = 0.12f;
    public float minAimAngle = -20f;
    public float maxAimAngle = 35f;

    private float aimAngle = 0f;

    [Header("Landing Settings")]
    public float landingSpeed = 0.6f;
    public float landingWaitTime = 1f;

    private float landingTimer = 0f;

    [Header("Out of Bounds")]
    public float minimumDiscHeight = -15f;
    public float maximumThrowDistance = 150f;

    private Vector3 lastThrowPosition;
    private Quaternion lastThrowRotation;

    [Header("Scoring")]
    private int strokes = 0;
    private bool holeComplete = false;
    public basketCatch basketCatch;

    private Vector3 startingPlayerPosition;
    private Quaternion startingPlayerRotation;

    void Start()
    {
        startingPlayerPosition = transform.position;
        startingPlayerRotation = transform.rotation;

        disc.isKinematic = true;
        disc.useGravity = true;

        PositionDisc();

        // A saved scene can start with a disc that is still locked.
        if (!IsDiscUnlocked(selectedDisc))
            selectedDisc = DiscType.Midrange;

        SelectDisc(selectedDisc);
    }

    void Update()
    {
        // Disable gameplay controls while paused
        if (Time.timeScale == 0f)
            return;

        if (Keyboard.current == null)
            return;

        // Select discs before throwing
        if (!hasThrown && !meterRunning && !holeComplete)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame)
                SelectDisc(DiscType.Driver);

            if (Keyboard.current.digit2Key.wasPressedThisFrame)
                SelectDisc(DiscType.Midrange);

            if (Keyboard.current.digit3Key.wasPressedThisFrame)
                SelectDisc(DiscType.Putter);

            if (Keyboard.current.digit4Key.wasPressedThisFrame)
                SelectDisc(DiscType.UnderstableMidrange);

            if (Keyboard.current.digit5Key.wasPressedThisFrame)
                SelectDisc(DiscType.UnderstableDriver);
        }

        // Change throw style and release angle before starting power meter
        if (!hasThrown && !meterRunning && !holeComplete)
        {
            if (Keyboard.current.fKey.wasPressedThisFrame)
                isForehand = !isForehand;

            if (Keyboard.current.qKey.wasPressedThisFrame)
                releaseAngle = Mathf.Clamp(releaseAngle + angleStep, -30f, 30f);

            if (Keyboard.current.eKey.wasPressedThisFrame)
                releaseAngle = Mathf.Clamp(releaseAngle - angleStep, -30f, 30f);
        }
        if (!hasThrown && !holeComplete)
        {
            if (!meterRunning)
                AimWithMouse();

            PositionDisc();
        }

        // Cancel the power meter and return to aiming
        if (meterRunning && Keyboard.current.wKey.wasPressedThisFrame)
        {
            meterRunning = false;
            currentPower = 0f;
            meterDirection = 1f;
        }

        // Move power meter
        if (meterRunning)
        {
            currentPower += meterDirection * meterSpeed * Time.deltaTime;

            if (currentPower >= 1f)
            {
                currentPower = 1f;
                meterDirection = -1f;
            }
            else if (currentPower <= 0f)
            {
                currentPower = 0f;
                meterDirection = 1f;
            }
        }

        // Start meter or throw disc
        if (Keyboard.current.spaceKey.wasPressedThisFrame &&
            !hasThrown && !holeComplete)
        {
            if (!meterRunning)
            {
                meterRunning = true;
                currentPower = 0f;
                meterDirection = 1f;
            }
            else
            {
                meterRunning = false;
                ThrowDisc();
            }
        }

        // Reset hole
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            ResetDisc();
        }

        // Return discs that fall off the map or fly too far from the last lie.
        if (hasThrown && !holeComplete)
        {
            Vector3 horizontalTravel = disc.position - lastThrowPosition;
            horizontalTravel.y = 0f;

            if (disc.position.y < minimumDiscHeight ||
                horizontalTravel.magnitude > maximumThrowDistance)
            {
                ReturnToLastLie();
            }
            else
            {
                CheckForLanding();
            }
        }
    }

    bool IsDiscUnlocked(DiscType type)
    {
        if (type == DiscType.UnderstableMidrange)
            return courseFlow.UnderstableMidrangeUnlocked;

        if (type == DiscType.UnderstableDriver)
            return courseFlow.UnderstableDriverUnlocked;

        return true;
    }

    void SelectDisc(DiscType type)
    {
        if (!IsDiscUnlocked(type))
        {
            Debug.Log(type + " is locked. Complete more courses to unlock it.");
            return;
        }

        selectedDisc = type;

        switch (selectedDisc)
        {
            case DiscType.Driver:
                throwSpeed = 25f;

                if (discPhysics != null)
                {
                    discPhysics.baseLiftCoefficient = 0.42f;
                    discPhysics.baseDragCoefficient = 0.07f;
                    discPhysics.turnStrength = 0.18f;
                    discPhysics.fadeStrength = 0.32f;
                }

                if (discRenderer != null && driverMaterial != null)
                    discRenderer.material = driverMaterial;

                break;
                        
            case DiscType.Midrange:
                throwSpeed = 19f;

                if (discPhysics != null)
                {
                    discPhysics.baseLiftCoefficient = 0.43f;
                    discPhysics.baseDragCoefficient = 0.065f;
                    discPhysics.turnStrength = 0.18f;
                    discPhysics.fadeStrength = 0.32f;
                }

                if (discRenderer != null && midrangeMaterial != null)
                    discRenderer.material = midrangeMaterial;

                break;

            case DiscType.Putter:
                throwSpeed = 14f;

                if (discPhysics != null)
                {
                    discPhysics.baseLiftCoefficient = 0.4f;
                    discPhysics.baseDragCoefficient = 0.075f;
                    discPhysics.turnStrength = 0.18f;
                    discPhysics.fadeStrength = 0.32f;
                }

                if (discRenderer != null && putterMaterial != null)
                    discRenderer.material = putterMaterial;

                break;

            case DiscType.UnderstableMidrange:
                throwSpeed = 19f;

                if (discPhysics != null)
                {
                    discPhysics.baseLiftCoefficient = 0.43f;
                    discPhysics.baseDragCoefficient = 0.065f;
                    discPhysics.turnStrength = 0.40f;
                    discPhysics.fadeStrength = 0.18f;
                }

                if (discRenderer != null)
                {
                    Material material = understableMidrangeMaterial != null
                        ? understableMidrangeMaterial : midrangeMaterial;
                    if (material != null)
                        discRenderer.material = material;
                }
                break;

            case DiscType.UnderstableDriver:
                throwSpeed = 25f;

                if (discPhysics != null)
                {
                    discPhysics.baseLiftCoefficient = 0.42f;
                    discPhysics.baseDragCoefficient = 0.07f;
                    discPhysics.turnStrength = 0.52f;
                    discPhysics.fadeStrength = 0.18f;
                }

                if (discRenderer != null)
                {
                    Material material = understableDriverMaterial != null
                        ? understableDriverMaterial : driverMaterial;
                    if (material != null)
                        discRenderer.material = material;
                }
                break;
        }

        Debug.Log("Selected disc: " + selectedDisc);
    }

    
    void AimWithMouse()
    {
        if (Mouse.current == null) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        // Horizontal aiming
        transform.Rotate(
            Vector3.up,
            mouseDelta.x * mouseSensitivity
        );

        // Vertical aiming
        aimAngle -= mouseDelta.y * verticalSensitivity;

        aimAngle = Mathf.Clamp(
            aimAngle,
            minAimAngle,
            maxAimAngle
        );
    }


    void PositionDisc()
    {
        if (throwPoint == null) return;

        disc.position = throwPoint.position;

        float bankDirection = isForehand ? -1f : 1f;

        // Subtle physical banking to avoid overpowering our existing lift
        float bankAngle = releaseAngle * bankDirection * 0.15f;

        disc.rotation = throwPoint.rotation *
            Quaternion.AngleAxis(bankAngle, Vector3.forward);
    }

    void ThrowDisc()
    {
        // Save this lie before releasing the disc.
        lastThrowPosition = transform.position;
        lastThrowRotation = transform.rotation;

        PositionDisc();

        disc.isKinematic = false;

        float power = Mathf.Lerp(
            minimumPower,
            1f,
            currentPower
        );

        Vector3 throwDirection = AimDirection;
        throwDirection = throwDirection * throwSpeed * power;

        disc.AddForce(
            throwDirection,
            ForceMode.VelocityChange
        );

        if (discPhysics != null)
        {
            discPhysics.StartFlight(
                throwDirection.magnitude,
                isForehand,
                releaseAngle
            );
        }

        hasThrown = true;
        strokes++;
        landingTimer = 0f;
        discAudio sound = disc.GetComponent<discAudio>();

        if (sound != null)
            sound.PlayThrow();

        if (discCamera != null)
        {
            discCamera.FollowDisc(AimDirection);
        }
    }

    void ResetDisc()
    {
        if (discPhysics != null)
        {
            discPhysics.ResetFlight();
        }

        // Stop the disc before making it kinematic
        disc.isKinematic = false;
        disc.linearVelocity = Vector3.zero;
        disc.angularVelocity = Vector3.zero;
        disc.isKinematic = true;

        // Return player to tee
        transform.position = startingPlayerPosition;
        transform.rotation = startingPlayerRotation;

        PositionDisc();

        hasThrown = false;
        meterRunning = false;
        currentPower = 0f;
        meterDirection = 1f;
        landingTimer = 0f;

        strokes = 0;
        holeComplete = false;

        if (discCamera != null)
        {
            discCamera.FollowPlayer();
        }

        if (basketCatch != null)
        {
            basketCatch.ResetCatch();
        }

        courseFlow flow = FindAnyObjectByType<courseFlow>();

        if (flow != null)
        {
            flow.ResetHole();
        }
    }

    void ReturnToLastLie()
    {
        if (discPhysics != null)
            discPhysics.ResetFlight();

        // Stop the disc before making it kinematic again.
        disc.isKinematic = false;
        disc.linearVelocity = Vector3.zero;
        disc.angularVelocity = Vector3.zero;
        disc.isKinematic = true;

        transform.position = lastThrowPosition;
        transform.rotation = lastThrowRotation;
        PositionDisc();

        // Keep the stroke from the out-of-bounds throw.
        hasThrown = false;
        meterRunning = false;
        currentPower = 0f;
        meterDirection = 1f;
        landingTimer = 0f;

        if (discCamera != null)
            discCamera.FollowPlayer();

        Debug.Log("OUT OF BOUNDS! Returned to previous lie.");
    }

    void CheckForLanding()
    {
        if (discPhysics == null)
            return;

        bool discStopped =
            discPhysics.IsGrounded &&
            disc.linearVelocity.magnitude < landingSpeed &&
            disc.angularVelocity.magnitude < 2f;

        if (discStopped)
        {
            landingTimer += Time.deltaTime;

            if (landingTimer >= landingWaitTime)
            {
                MoveToNextLie();
            }
        }
        else
        {
            landingTimer = 0f;
        }
    }

    void MoveToNextLie()
    {
        Vector3 landingPosition = disc.position;

        discPhysics.ResetFlight();

        // Stop disc before switching to kinematic
        disc.isKinematic = false;
        disc.linearVelocity = Vector3.zero;
        disc.angularVelocity = Vector3.zero;
        disc.isKinematic = true;

        // Move player to the landing position
        Vector3 movement =
            landingPosition - throwPoint.position;

        movement.y = 0f;

        transform.position += movement;

        PositionDisc();

        hasThrown = false;
        meterRunning = false;
        currentPower = 0f;
        meterDirection = 1f;
        landingTimer = 0f;

        if (discCamera != null)
        {
            discCamera.FollowPlayer();
        }

        Debug.Log("Next lie ready! Strokes: " + strokes);
    }

    public void CompleteHole()
    {
        if (holeComplete)
            return;

        holeComplete = true;
        meterRunning = false;
        landingTimer = 0f;

        discAudio sound = disc.GetComponent<discAudio>();

        if (sound != null)
            sound.PlayBasketCatch();

        if (discPhysics != null)
        {
            discPhysics.ResetFlight();
        }

        disc.isKinematic = false;
        disc.linearVelocity = Vector3.zero;
        disc.angularVelocity = Vector3.zero;
        disc.isKinematic = true;

        Debug.Log(
            "HOLE COMPLETE! Total strokes: " + strokes
        );

        courseFlow flow = FindAnyObjectByType<courseFlow>();
        if (flow != null)
        {
            flow.FinishHole(strokes);
        }
    }

    void OnGUI()
    {
        // Scale the HUD consistently for different screen resolutions.
        const float uiWidth = 1280f;
        const float uiHeight = 720f;

        float scale = Mathf.Min(Screen.width / uiWidth, Screen.height / uiHeight);
        float offsetX = (Screen.width - uiWidth * scale) * 0.5f;
        float offsetY = (Screen.height - uiHeight * scale) * 0.5f;

        Matrix4x4 originalMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(
            new Vector3(offsetX, offsetY, 0f),
            Quaternion.identity,
            new Vector3(scale, scale, 1f)
        ) * originalMatrix;

        try
        {
            DrawHUD(uiWidth, uiHeight);
        }
        finally
        {
            // Restore the GUI matrix for all other UI components.
            GUI.matrix = originalMatrix;
        }
    }

    void DrawHUD(float uiWidth, float uiHeight)
    {
        // Stroke counter
        GUI.Box(
            new Rect(20, 20, 180, 40),
            "Strokes: " + strokes
        );

        // Selected disc
        GUI.Box(
            new Rect(20, 65, 180, 40),
            "Disc: " + selectedDisc
        );

        GUI.Box(
            new Rect(uiWidth - 250f, 20f, 230f, 40f),
            "Throw: " + (isForehand ? "Forehand" : "Backhand")
        );

        // Hole completion message
        if (holeComplete)
        {
            return;
        }

        if (hasThrown) return;

        // Bottom-left release angle panel
        float panelX = 20f;
        float panelY = uiHeight - 185f;
        float panelWidth = 210f;
        float panelHeight = 155f;

        GUI.Box(
            new Rect(panelX, panelY, panelWidth, panelHeight),
            ""
        );

        GUI.Label(
            new Rect(panelX + 50f, panelY + 10f, 150f, 25f),
            "RELEASE ANGLE"
        );

        // Horizontal reference line
        GUI.Box(
            new Rect(panelX + 35f, panelY + 72f, 140f, 2f),
            ""
        );

        // Rotate visual disc based on release angle and throw style
        float visualAngle = releaseAngle * (isForehand ? 1f : -1f);

        Vector2 discCenter = new Vector2(
            panelX + panelWidth / 2f,
            panelY + 73f
        );

        Matrix4x4 oldMatrix = GUI.matrix;

        // Rotate the disc inside the already-scaled HUD
        GUI.matrix = oldMatrix
            * Matrix4x4.Translate(
                new Vector3(discCenter.x, discCenter.y, 0f)
            )
            * Matrix4x4.Rotate(
                Quaternion.Euler(0f, 0f, visualAngle)
            )
            * Matrix4x4.Translate(
                new Vector3(-discCenter.x, -discCenter.y, 0f)
            );

        // Disc graphic
        GUI.Box(
            new Rect(discCenter.x - 53f, discCenter.y - 8f, 106f, 16f),
            ""
        );

        // Restore the HUD scaling
        GUI.matrix = oldMatrix;

        // Angle label
        string angleText = "FLAT 0°";

        if (releaseAngle > 0f)
            angleText = "HYZER " + releaseAngle.ToString("F0") + "°";
        else if (releaseAngle < 0f)
            angleText = "ANHYZER " + Mathf.Abs(releaseAngle).ToString("F0") + "°";

        GUI.Label(
            new Rect(panelX + 45f, panelY + 105f, 160f, 25f),
            angleText
        );

        GUI.Label(
            new Rect(panelX + 58f, panelY + 130f, 150f, 20f),
            "Q / E to adjust"
        );

        // Power meter
        float barWidth = 300f;
        float barHeight = 30f;

        float x = (uiWidth - barWidth) / 2f;
        float y = uiHeight - 100f;

        if (meterRunning)
        {
            GUI.Label(
                new Rect(x, y - 50f, 350f, 25f),
                "SPACE: THROW     W: CANCEL"
            );
        }

        GUI.Box(
            new Rect(x, y, barWidth, barHeight),
            ""
        );

        GUI.Box(
            new Rect(
                x,
                y,
                barWidth * currentPower,
                barHeight
            ),
            ""
        );

        GUI.Label(
            new Rect(x, y - 25f, 350f, 25f),
            "Power: " +
            Mathf.RoundToInt(currentPower * 100f) +
            "%"
        );

        GUI.Label(
            new Rect(x, y + 40f, 400f, 25f),
            "1: Driver   2: Midrange   3: Putter"
        );

        string midrangeStatus = courseFlow.UnderstableMidrangeUnlocked
            ? "4: Understable Midrange" : "4: Locked (finish course once)";
        string driverStatus = courseFlow.UnderstableDriverUnlocked
            ? "5: Understable Driver" : "5: Locked (finish course twice)";

        GUI.Label(
            new Rect(x, y + 62f, 470f, 25f),
            midrangeStatus + "   |   " + driverStatus
        );
    }
    
    public Vector3 AimDirection =>
        Quaternion.AngleAxis(aimAngle, transform.right) *
        transform.forward;
}