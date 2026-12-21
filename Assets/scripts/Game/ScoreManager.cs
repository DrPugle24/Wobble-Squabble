using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager instance;
    public DefeatManager defeatManager;

    [Header("Text")]
    public TMP_Text Player1;
    public TMP_Text Player2;

    int Score1;
    int Score2;
    bool Winner;

    private void Awake()
    {
        instance = this;
    }



    private void Start()
    {
        SetUp();
        Player1.text = Score1.ToString();
        Player2.text = Score2.ToString();
    }


    public void AddPoint(bool Player, int points, int MaxPoints)
    {
        if (!Player)
        {
            Score1 = Score1 + points;
            Player1.text = Score1.ToString();
        }
        if (Player)
        {
            Score2 = Score2 + points;
            Player2.text = Score2.ToString();
        }

        if (Score1 >= MaxPoints)
        {
            Winner = false;
            GameOver();
        }
        else if (Score2 >= MaxPoints)
        {
            Winner = true;
            GameOver();
        }

    }
    public void SetUp()
    {
        Score1 = 0;
        Score2 = 0;
        Player1.text = Score1.ToString();
        Player2.text = Score2.ToString();
    }

    public void GameOver()
    {
        defeatManager.SetUp(Winner);
    }

}
