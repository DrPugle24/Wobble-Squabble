using UnityEngine;

public class HighlightCopyLoc : MonoBehaviour
{
    public Transform player;

    private void Update()
    {
        transform.position = player.position;
    }

}
