using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    public void PlayGame()
    {
        SceneManager.LoadScene("v1_octogon");
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}