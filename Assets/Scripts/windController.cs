using UnityEngine;

public class windController : MonoBehaviour
{
    [Header("References")]
    public Transform player;

    [Header("Normal Wind")]
    public float minWindSpeed = 0.5f;
    public float maxWindSpeed = 2f;

    [Header("Strong Wind")]
    [Range(0f, 1f)]
    public float strongWindChance = 0.05f;
    public float minStrongWind = 5f;
    public float maxStrongWind = 7f;

    public static windController Instance;

    public Vector3 windVelocity;
    private bool strongWind;

    public static Vector3 CurrentWind
    {
        get
        {
            return Instance != null
                ? Instance.windVelocity
                : Vector3.zero;
        }
    }

    void Awake()
    {
        Instance = this;

        // Pick one wind condition for this hole
        strongWind = Random.value < strongWindChance;

        float speed = strongWind
            ? Random.Range(minStrongWind, maxStrongWind)
            : Random.Range(minWindSpeed, maxWindSpeed);

        float angle = Random.Range(0f, 360f);

        Vector3 direction =
            Quaternion.Euler(0f, angle, 0f) * Vector3.forward;

        windVelocity = direction * speed;
    }

    void OnGUI()
    {
        if (player == null)
            return;

        float width = 220f;
        float height = 70f;

        float x = (Screen.width - width) / 2f;
        float y = 15f;

        GUI.Box(new Rect(x, y, width, height), "");

        string windText = strongWind ? "STRONG WIND" : "WIND";

        GUIStyle windStyle = new GUIStyle(GUI.skin.label);
        windStyle.fontSize = 18;
        windStyle.normal.textColor = Color.white;

        GUI.Label(
            new Rect(x + 12f, y + 5f, 155f, 25f),
            windText,
            windStyle
        );

        GUI.Label(
            new Rect(x + 12f, y + 35f, 155f, 25f),
            windVelocity.magnitude.ToString("F1") + " m/s",
            windStyle
        );

        float relativeAngle = Vector3.SignedAngle(
            player.forward,
            windVelocity.normalized,
            Vector3.up
        );

        Vector2 arrowCenter = new Vector2(x + 185f, y + 35f);

        Matrix4x4 oldMatrix = GUI.matrix;

        GUIUtility.RotateAroundPivot(relativeAngle, arrowCenter);

        GUIStyle arrowStyle = new GUIStyle(GUI.skin.label);
        arrowStyle.alignment = TextAnchor.MiddleCenter;
        arrowStyle.fontSize = 36;
        arrowStyle.normal.textColor = Color.white;

        GUI.Label(
            new Rect(
                arrowCenter.x - 24f,
                arrowCenter.y - 24f,
                48f,
                48f
            ),
            "↑",
            arrowStyle
        );

        GUI.matrix = oldMatrix;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}