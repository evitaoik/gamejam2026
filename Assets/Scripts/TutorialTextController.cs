using UnityEngine;
using System.Collections;
using TMPro;

public class TutorialTextController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text text;

    [Header("Activation Settings")]
    [SerializeField] private bool showWhenGameStarts = false;

    [Header("Fade Settings")]
    [SerializeField] private float fadeDuration = 1f;
    [SerializeField] private bool startHidden = true;
    [SerializeField] private float startDelay = 0f;

    private SceneLoader sceneLoader;

    private Coroutine fadeCoroutine;
    private Coroutine showCoroutine;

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

    private void OnEnable()
    {
        
        if (!showWhenGameStarts)
        {
            return;
        }

        sceneLoader = FindFirstObjectByType<SceneLoader>();

        if (sceneLoader == null)
        {
            Debug.LogError("SceneLoader not found in the loaded scenes.", this);

            return;
        }

        sceneLoader.GameStartedAfterMenuClosed +=OnGameStartedAfterMenuClosed;

        if (sceneLoader.MenuHasClosed)
        {
            OnGameStartedAfterMenuClosed();
        }
    }

    private void OnDisable()
    {
        if (sceneLoader != null)
        {
            sceneLoader.GameStartedAfterMenuClosed -=OnGameStartedAfterMenuClosed;
        }

        if (showCoroutine != null)
        {
            StopCoroutine(showCoroutine);
            showCoroutine = null;
        }

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }
    }

    private void OnGameStartedAfterMenuClosed()
    {
        ShowAfterDelay();
    }

    public void ShowAfterDelay()
    {
        if (showCoroutine != null)
        {
            StopCoroutine(showCoroutine);
        }

        showCoroutine = StartCoroutine(ShowTutorialAfterDelay());
    }

    private IEnumerator ShowTutorialAfterDelay()
    {
        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        FadeIn();
        showCoroutine = null;
    }

    public void FadeIn()
    {
        StartFade(1f);
    }

    public void FadeOut()
    {
        StartFade(0f);
    }

    public void HideImmediately()
    {
        if (showCoroutine != null)
        {
            StopCoroutine(showCoroutine);
            showCoroutine = null;
        }

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        if (text != null)
        {
            text.alpha = 0f;
        }
    }

    private void StartFade(float targetAlpha)
    {
        if (text == null)
        {
            return;
        }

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

            float progress =
                Mathf.Clamp01(elapsedTime / fadeDuration);

            text.alpha = Mathf.Lerp(startAlpha,targetAlpha,progress);

            yield return null;
        }

        text.alpha = targetAlpha;
        fadeCoroutine = null;
    }
}