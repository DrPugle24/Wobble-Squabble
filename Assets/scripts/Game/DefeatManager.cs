using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;


public class DefeatManager : MonoBehaviour
{
    public static DefeatManager Instance;
    public ScoreManager Score;

    public Text Winner;

    private void Awake()
    {
        Instance = this;
    }

    public void SetUp(bool Player)
    {
        gameObject.SetActive(true);
        if (!Player)
        {
            Winner.text = "Player One WON!";
        }
        else
        {
            Winner.text = "Player Two WON!";
        }
    }
    public void Rematch()
    {
        gameObject.SetActive(false);
        Score.SetUp();

    }
    public void ReturnToMenu()
    {
        SceneManager.LoadScene("Menu");
    }
}
