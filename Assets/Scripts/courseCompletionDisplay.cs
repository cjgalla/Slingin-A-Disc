using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class courseCompletionDisplay : MonoBehaviour
{
    private TMP_Text completionText;

    void Awake()
    {
        completionText = GetComponent<TMP_Text>();
    }

    void OnEnable()
    {
        UpdateDisplay();
    }

    void Start()
    {
        UpdateDisplay();
    }

    void UpdateDisplay()
    {
        if (completionText == null)
            completionText = GetComponent<TMP_Text>();

        completionText.text =
            "Courses Completed: " + courseFlow.CompletedCourses;
    }
}