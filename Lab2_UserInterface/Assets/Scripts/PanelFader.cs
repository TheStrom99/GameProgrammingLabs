using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class PanelFader : MonoBehaviour
{
    public float duration = 0.28f;
    private CanvasGroup group;
    private Coroutine activeFade;

    private void Awake()
    {
        EnsureComponents();
    }

    private void EnsureComponents()
    {
        if (group == null)
            group = GetComponent<CanvasGroup>();
        if (group == null)
            group = gameObject.AddComponent<CanvasGroup>();
    }

    public void ShowSmooth()
    {
        EnsureComponents();
        gameObject.SetActive(true);
        if (activeFade != null)
            StopCoroutine(activeFade);
        activeFade = StartCoroutine(AnimateRoutine(0f, 1f, 0.94f, 1f, false));
    }

    public void HideSmooth()
    {
        EnsureComponents();
        if (!gameObject.activeInHierarchy)
            return;
        if (activeFade != null)
            StopCoroutine(activeFade);
        activeFade = StartCoroutine(AnimateRoutine(group.alpha, 0f, 1f, 0.95f, true));
    }

    public void SetImmediate(bool visible)
    {
        EnsureComponents();
        if (activeFade != null)
            StopCoroutine(activeFade);
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
        transform.localScale = Vector3.one;
        gameObject.SetActive(visible);
    }

    private IEnumerator AnimateRoutine(float a0, float a1, float s0, float s1, bool deactivateAfter)
    {
        float t = 0f;
        group.alpha = a0;
        group.interactable = false;
        group.blocksRaycasts = true;
        transform.localScale = Vector3.one * s0;

        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            float smooth = k * k * (3f - 2f * k);
            group.alpha = Mathf.Lerp(a0, a1, smooth);
            transform.localScale = Vector3.one * Mathf.Lerp(s0, s1, smooth);
            yield return null;
        }

        group.alpha = a1;
        transform.localScale = Vector3.one * s1;
        group.interactable = !deactivateAfter;
        group.blocksRaycasts = !deactivateAfter;

        if (deactivateAfter)
            gameObject.SetActive(false);
        activeFade = null;
    }
}
