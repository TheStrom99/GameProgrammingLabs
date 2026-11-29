using UnityEngine;

public class WindZoneArea : MonoBehaviour
{
    public Vector3 windDirection = Vector3.right;
    public float windForce = 7.5f;

    private void OnTriggerStay(Collider other)
    {
        if (other.attachedRigidbody != null && other.GetComponent<Movement>() != null)
        {
            other.attachedRigidbody.AddForce(windDirection.normalized * windForce, ForceMode.Force);
        }
    }
}
