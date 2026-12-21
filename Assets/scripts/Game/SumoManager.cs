using UnityEngine;

public class SumoManager : MonoBehaviour
{
    [Header("player one")]
    public GameObject PlayerONESPAWN;   // prefab
    public Vector3 PlayerOneCoords;

    [Header("player two")]
    public GameObject PlayerTWOSPAWN;   // prefab
    public Vector3 PlayerTwoCoords;

    [Header("Points")]
    public int PointsToWin;
    public int PointsPerKill;

    [SerializeField] private AudioClip StartFX;

    private GameObject playerOneInstance;
    private Vector3 P1Location;
    
    private GameObject playerTwoInstance;
    private Vector3 P2Location;

    public DefeatManager defeatManager;
    

    private void Start()
    {
        SoundEffectManager.Instance.PlayFXClip(StartFX, transform, 1f);
        playerOneInstance = SpawnPlayer(PlayerONESPAWN, PlayerOneCoords);
        playerTwoInstance = SpawnPlayer(PlayerTWOSPAWN, PlayerTwoCoords);
    }

    private GameObject SpawnPlayer(GameObject prefab, Vector3 position)
    {
        return Instantiate(prefab, position, Quaternion.identity);
    }

    private void OnTriggerExit(Collider other)
    {
        Debug.Log("Exit: " + other.name);

        if (playerOneInstance != null && other.transform.IsChildOf(playerOneInstance.transform))
        {
            Debug.Log("P1 out, PointsPerKill = " + PointsPerKill);
            Destroy(playerOneInstance);
            ScoreManager.instance.AddPoint(true, PointsPerKill, PointsToWin);
            playerOneInstance = SpawnPlayer(PlayerONESPAWN, PlayerOneCoords);
        }
        else if (playerTwoInstance != null && other.transform.IsChildOf(playerTwoInstance.transform))
        {
            Debug.Log("P2 out, PointsPerKill = " + PointsPerKill);
            Destroy(playerTwoInstance);
            ScoreManager.instance.AddPoint(false, PointsPerKill, PointsToWin);
            playerTwoInstance = SpawnPlayer(PlayerTWOSPAWN, PlayerTwoCoords);
        }
    }
   



}
