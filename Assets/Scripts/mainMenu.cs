using UnityEngine;
using UnityEngine.SceneManagement;

public class mainMenu : MonoBehaviour
{
    public void PlayGame()
    {
        Time.timeScale = 1f;
        courseFlow.ResetCourse();
        SceneManager.LoadScene("Hole01");
    }

    public void PlayTutorial()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("TutorialRange");
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}