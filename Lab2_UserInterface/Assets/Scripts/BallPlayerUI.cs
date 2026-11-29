using UnityEngine;
using UnityEngine.UI;

public class BallPlayerUI : MonoBehaviour
{
    public float speed = 11f;
    public int targetPickups = 8;
    public float fallLimitY = -4.5f;
    public int levelIndex = 1;

    public Text scoreText;
    public Text timerText;
    public GameUISystem uiSystem;

    private Rigidbody rb;
    private int collected;
    private float elapsed;
    private bool finished;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void BeginLevel(int level, int totalPickups, Vector3 spawnPos)
    {
        levelIndex = level;
        targetPickups = totalPickups;
        collected = 0;
        elapsed = 0f;
        finished = false;

        transform.position = spawnPos;
        if (rb == null)
            rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        RefreshHud();
    }

    private void Update()
    {
        if (finished || Time.timeScale <= 0.01f)
            return;

        elapsed += Time.deltaTime;
        RefreshHud();

        if (transform.position.y < fallLimitY)
        {
            finished = true;
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            if (uiSystem != null)
                uiSystem.ShowDefeatScreen(elapsed);
        }
    }

    private void FixedUpdate()
    {
        if (finished || rb == null)
            return;

        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        rb.AddForce(new Vector3(h, 0f, v) * speed);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (finished)
            return;

        if (other.GetComponent<SpinPickup>() != null)
        {
            other.gameObject.SetActive(false);
            collected++;
            RefreshHud();

            if (collected >= targetPickups)
            {
                finished = true;
                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                if (uiSystem != null)
                    uiSystem.ShowVictoryScreen(levelIndex, elapsed);
            }
        }
    }

    private void RefreshHud()
    {
        if (scoreText != null)
            scoreText.text = $"Собрано: {collected} / {targetPickups}";
        if (timerText != null)
            timerText.text = $"Время: {elapsed:F1} с";
    }
}

public class SpinPickup : MonoBehaviour
{
    private void Update()
    {
        transform.Rotate(new Vector3(15f, 30f, 45f) * Time.deltaTime);
    }
}

public class CameraTrack : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 8.8f, -9.2f);

    private void LateUpdate()
    {
        if (target != null)
            transform.position = target.position + offset;
    }
}
