using UnityEngine;

public class Rotator : MonoBehaviour
{
    public Vector3 angularSpeed = new Vector3(15f, 30f, 45f);

    private void Update()
    {
        transform.Rotate(angularSpeed * Time.deltaTime);
    }
}
