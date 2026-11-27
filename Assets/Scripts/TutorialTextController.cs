using UnityEngine;
using System.Collections;
using TMPro;

public class TutorialTextController : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [SerializeField] private float fadeDuration = 1f;
    [SerializeField] private bool startHidden = true;
    [SerializeField] private bool fadeInOnStart = false;
    [SerializeField] private float startDelay = 0f;

    private Coroutine fadeCoroutine;

    private void Awake()
    {
        if (text == null)
        {
            text = GetComponent<TMP_Text>();
        }

        if (text != null && startHidden)
        {
            text.alpha = 0f;
        }
    }

    private IEnumerator Start()
    {
        if (!fadeInOnStart) yield break;

        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        FadeIn();
    }
    
    public void FadeIn()
    {
        StartFade(1f);
    }

    public void FadeOut()
    {
        StartFade(0f);
    }

    private void StartFade(float targetAlpha)
    {
        if (text == null) return;

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        if (fadeDuration <= 0f)
        {
            text.alpha = targetAlpha;
            return;
        }

        fadeCoroutine = StartCoroutine(FadeCoroutine(targetAlpha));
    }

    private IEnumerator FadeCoroutine(float targetAlpha)
    {
        float startAlpha = text.alpha;
        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / fadeDuration;
            text.alpha = Mathf.Lerp(startAlpha, targetAlpha, progress);

            yield return null;
        }

        text.alpha = targetAlpha;
        fadeCoroutine = null;
    }
}
