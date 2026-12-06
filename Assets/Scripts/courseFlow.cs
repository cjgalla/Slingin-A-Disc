using UnityEngine;
using UnityEngine.SceneManagement;

public class courseFlow : MonoBehaviour
{
    [Header("Scene Progression")]
    public string nextScene;
    public bool isTutorial = false;

    private bool completed = false;
    private int lastHoleStrokes = 0;

    private static int totalStrokes = 0;
    private static int holesCompleted = 0;

    // Saved progression
    public static int CompletedCourses =>
        PlayerPrefs.GetInt("CompletedCourses", 0);

    public static bool UnderstableMidrangeUnlocked =>
        CompletedCourses >= 1;

    public static bool UnderstableDriverUnlocked =>
        CompletedCourses >= 2;

    public void FinishHole(int strokes)
    {
        if (completed)
            return;

        completed = true;
        lastHoleStrokes = strokes;

        if (!isTutorial)
        {
            totalStrokes += strokes;
            holesCompleted++;
        }
    }

    public void ResetHole()
    {
        if (!completed)
            return;

        completed = false;

        if (!isTutorial)
        {
            totalStrokes -= lastHoleStrokes;
            holesCompleted--;
        }

        lastHoleStrokes = 0;
    }

    void OnGUI()
    {
        if (!completed)
            return;

        float width = 360f;
        float height = 225f;

        float x = Screen.width / 2f - width / 2f;
        float y = Screen.height / 2f - height / 2f;

        bool finalHole =
            !isTutorial && string.IsNullOrEmpty(nextScene);

        bool ace = !isTutorial && lastHoleStrokes == 1;

        string title;

        if (ace)
            title = "ACE! HOLE IN ONE!";
        else if (isTutorial)
            title = "TUTORIAL COMPLETE!";
        else if (finalHole)
            title = "COURSE COMPLETE!";
        else
            title = "HOLE COMPLETE!";

        GUI.Box(new Rect(x, y, width, height), title);

        GUI.Label(
            new Rect(x + 40f, y + 45f, 290f, 25f),
            "Strokes This Hole: " + lastHoleStrokes
        );

        if (!isTutorial)
        {
            GUI.Label(
                new Rect(x + 40f, y + 75f, 290f, 25f),
                "Total Strokes: " + totalStrokes
            );
        }

        if (ace)
        {
            GUI.Label(
                new Rect(x + 40f, y + 105f, 290f, 25f),
                "LEGENDARY SHOT!"
            );
        }
        else if (finalHole)
        {
            string reward;

            if (CompletedCourses == 0)
                reward = "Reward: Understable Midrange!";
            else if (CompletedCourses == 1)
                reward = "Reward: Understable Driver!";
            else
                reward = "All discs unlocked!";

            GUI.Label(
                new Rect(x + 40f, y + 105f, 290f, 25f),
                reward
            );
        }

        string buttonText;

        if (isTutorial)
            buttonText = "MAIN MENU";
        else if (finalHole)
            buttonText = "FINISH";
        else
            buttonText = "NEXT HOLE";

        if (GUI.Button(
            new Rect(x + 75f, y + 155f, 210f, 40f),
            buttonText))
        {
            // Award course completion only when finishing
            // the final hole, not when restarting it.
            if (finalHole)
            {
                int newCount = CompletedCourses + 1;

                PlayerPrefs.SetInt(
                    "CompletedCourses",
                    newCount
                );

                PlayerPrefs.Save();

                Debug.Log(
                    "Courses completed: " + newCount
                );
            }

            Time.timeScale = 1f;

            if (!string.IsNullOrEmpty(nextScene))
                SceneManager.LoadScene(nextScene);
            else
                SceneManager.LoadScene("MainMenu");
        }
    }

    public static void ResetCourse()
    {
        totalStrokes = 0;
        holesCompleted = 0;
    }
}