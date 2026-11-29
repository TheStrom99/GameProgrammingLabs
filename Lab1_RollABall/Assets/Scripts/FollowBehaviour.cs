using UnityEngine;

public class FollowBehaviour : MonoBehaviour
{
    public GameObject player;
    public Vector3 offset = new Vector3(0f, 8.5f, -9.5f);

    private void Start()
    {
        if (player != null && offset == Vector3.zero)
            offset = transform.position - player.transform.position;
    }

    private void LateUpdate()
    {
        if (player != null)
            transform.position = player.transform.position + offset;
    }
}
