using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuButtons : MonoBehaviour
{
    public void NewGame()
    {
        SceneManager.LoadScene("SampleScene");
        Debug.Log("New game button pressed");
    }

    public void OpenCredits()
    {
        Debug.Log("Credits button pressed");
    }

    public void ExitGame()
    {
        Debug.Log("Exit game button pressed");
        Application.Quit();
    }
}

