using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class LifeIconAnimator : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField] private Image lifeImage;

    [Header("Animation Frames")]
    [SerializeField] private Sprite[] loopSprites;
    [SerializeField] private Sprite[] hitSprites;

    [Header("Animation Settings")]
    [SerializeField] private float loopFramesPerSecond = 12f;
    [SerializeField] private float hitFramesPerSecond = 18f;

    private Coroutine animationCoroutine;

    private void Awake()
    {
        if (lifeImage == null)
        {
            lifeImage = GetComponent<Image>();
        }
    }


    public void ShowAndPlayLoop()
    {
        gameObject.SetActive(true);
        StopCurrentAnimation();

        if (!gameObject.activeSelf)
        {
            if(lifeImage != null && loopSprites != null && loopSprites.Length > 0)
            {
                lifeImage.sprite = loopSprites[0];
            }
            return;
        }

        animationCoroutine = StartCoroutine(PlayLoopAnimation());
    }

    public void PlayHitAndHide()
    {
        gameObject.SetActive(true);
        StopCurrentAnimation();

          if (!gameObject.activeSelf)
        {
            if(lifeImage != null && hitSprites != null && hitSprites.Length > 0)
            {
                lifeImage.sprite = hitSprites[hitSprites.Length - 1];
            }
            return;
        }


        animationCoroutine = StartCoroutine(PlayHitAnimation());
    }

    public void HideImmediately()
    {
        StopCurrentAnimation();
        gameObject.SetActive(false);
    }

    private IEnumerator PlayLoopAnimation()
    {
        if (lifeImage == null || loopSprites == null || loopSprites.Length == 0)
        {
            yield break;
        }

        float frameDuration = 1f / Mathf.Max(1f, loopFramesPerSecond);

        int frameIndex = 0;

        while (true)
        {
            lifeImage.sprite = loopSprites[frameIndex];
            frameIndex = (frameIndex + 1) % loopSprites.Length;
            yield return new WaitForSeconds(frameDuration);
        }
    }

    private IEnumerator PlayHitAnimation()
    {
        if (lifeImage == null || hitSprites == null || hitSprites.Length == 0)
        {
            yield break;
        }

        float frameDuration = 1f / Mathf.Max(1f, hitFramesPerSecond);

        for (int i = 0; i < hitSprites.Length; i++)
        {
            lifeImage.sprite = hitSprites[i];
            yield return new WaitForSeconds(frameDuration);
        }

        lifeImage.sprite = hitSprites[hitSprites.Length - 1]; // Κρατάμε το τελευταίο frame του hit animation.
        animationCoroutine = null;
    }

    private void StopCurrentAnimation()
    {
        if (animationCoroutine == null)
        {
            return;
        }

        StopCoroutine(animationCoroutine); 
        animationCoroutine = null;
    }
    
    public void ShowLastHitFrame()
    {
        StopCurrentAnimation();
        gameObject.SetActive(true);
        if (lifeImage == null || hitSprites == null || hitSprites.Length == 0)
        {
            return;
        }

        lifeImage.sprite = hitSprites[hitSprites.Length - 1];
    }

    private void OnDisable()
    {
        StopCurrentAnimation();
    }
}