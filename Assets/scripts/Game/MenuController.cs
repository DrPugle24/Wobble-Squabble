using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{

    public void StartTwoPlayer()
    {
        SceneManager.LoadScene("Sumo");
    }
    public void StartSoloPlayer()
    {
        SceneManager.LoadScene("SumoAI");
    }
    public void Exit()
    {
        Application.Quit();
    }

}
