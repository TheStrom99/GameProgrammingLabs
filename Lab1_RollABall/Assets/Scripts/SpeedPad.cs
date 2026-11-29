using UnityEngine;

public class SpeedPad : MonoBehaviour
{
    public float multiplier = 1.75f;
    public float duration = 2.5f;

    private void OnTriggerEnter(Collider other)
    {
        Movement m = other.GetComponent<Movement>();
        if (m != null)
        {
            m.ApplyTemporarySpeed(multiplier, duration);
        }
    }
}
