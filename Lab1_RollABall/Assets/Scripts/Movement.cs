using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Movement : MonoBehaviour
{
    public float speed = 11f;
    public int maxObjects = 8;
    public float fallLimitY = -4.5f;

    public Text scoreText;
    public Text winText;
    public Text timerText;
    public Text levelText;
    public LevelTrackBuilder levelBuilder;

    private Rigidbody rb;
    private int count;
    private float elapsedSeconds;
    private float speedMultiplier = 1f;
    private bool levelCompleted;
    private Coroutine speedRoutine;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        ResetState(maxObjects);
    }

    public void ResetState(int targetCount)
    {
        StopAllCoroutines();
        maxObjects = targetCount;
        count = 0;
        elapsedSeconds = 0f;
        speedMultiplier = 1f;
        levelCompleted = false;

        if (rb == null)
            rb = GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        UpdateScoreText();
        UpdateTimerText();
        if (winText != null)
            winText.text = "";
    }

    private void Update()
    {
        if (!levelCompleted)
        {
            elapsedSeconds += Time.deltaTime;
            UpdateTimerText();

            // падение за пределы платформ перезапускает текущий уровень и обнуляет таймер
            if (transform.position.y < fallLimitY && levelBuilder != null)
            {
                levelBuilder.RestartCurrentLevel();
            }
        }
    }

    private void FixedUpdate()
    {
        if (levelCompleted || rb == null)
            return;

        float moveHorizontal = Input.GetAxis("Horizontal");
        float moveVertical = Input.GetAxis("Vertical");

        Vector3 movement = new Vector3(moveHorizontal, 0.0f, moveVertical);
        rb.AddForce(movement * (speed * speedMultiplier));
    }

    private void OnTriggerEnter(Collider other)
    {
        if (levelCompleted)
            return;

        if (other.gameObject.CompareTag("PickUp") || other.GetComponent<Rotator>() != null)
        {
            other.gameObject.SetActive(false);
            count++;
            UpdateScoreText();

            if (count >= maxObjects)
            {
                levelCompleted = true;
                StartCoroutine(WinCountdownRoutine());
            }
        }
    }

    public void ApplyTemporarySpeed(float multiplier, float duration)
    {
        if (speedRoutine != null)
            StopCoroutine(speedRoutine);
        speedRoutine = StartCoroutine(SpeedModifierRoutine(multiplier, duration));
    }

    private IEnumerator SpeedModifierRoutine(float multiplier, float duration)
    {
        speedMultiplier = multiplier;
        yield return new WaitForSeconds(duration);
        speedMultiplier = 1f;
        speedRoutine = null;
    }

    private IEnumerator WinCountdownRoutine()
    {
        for (int sec = 5; sec >= 0; sec--)
        {
            if (winText != null)
                winText.text = $"Уровень пройден!\nСледующий уровень через: {sec} с";
            if (sec > 0)
                yield return new WaitForSeconds(1f);
        }

        if (levelBuilder != null)
            levelBuilder.LoadNextLevel();
    }

    private void UpdateScoreText()
    {
        if (scoreText != null)
            scoreText.text = $"Собрано: {count} / {maxObjects}";
    }

    private void UpdateTimerText()
    {
        if (timerText != null)
            timerText.text = $"Время: {Mathf.FloorToInt(elapsedSeconds)} с";
    }
}
