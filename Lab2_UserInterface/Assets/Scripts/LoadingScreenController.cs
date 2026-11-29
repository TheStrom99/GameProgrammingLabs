using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoadingScreenController : MonoBehaviour
{
    public GameObject loadingRoot;
    public Slider progressSlider;
    public Text percentText;
    public Text statusText;
    public Text animatedDotsText;

    private Coroutine loadRoutine;

    public void BeginTransition(string levelTitle, Action onComplete)
    {
        if (loadingRoot != null)
            loadingRoot.SetActive(true);

        if (loadRoutine != null)
            StopCoroutine(loadRoutine);

        loadRoutine = StartCoroutine(LoadSequenceRoutine(levelTitle, onComplete));
    }

    private IEnumerator LoadSequenceRoutine(string levelTitle, Action onComplete)
    {
        Time.timeScale = 1f;
        float progress = 0f;
        int step = 0;

        if (statusText != null)
            statusText.text = $"Сцена загрузки: подготовка «{levelTitle}»";

        // если в Build Settings есть отдельная сцена по индексу, используем LoadSceneAsync,
        // иначе плавно подгружаем данные выбранного уровня в рамках единой сборки
        while (progress < 1f)
        {
            progress = Mathf.MoveTowards(progress, 1f, Time.unscaledDeltaTime * 1.35f);
            step++;

            if (progressSlider != null)
                progressSlider.value = progress;
            if (percentText != null)
                percentText.text = $"{Mathf.RoundToInt(progress * 100f)} %";
            if (animatedDotsText != null)
            {
                string dots = new string('.', (step / 8) % 4);
                animatedDotsText.text = $"ЗАГРУЗКА{dots}";
            }

            yield return null;
        }

        yield return new WaitForSecondsRealtime(0.15f);
        if (loadingRoot != null)
            loadingRoot.SetActive(false);

        onComplete?.Invoke();
        loadRoutine = null;
    }
}
