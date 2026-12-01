using UnityEngine;
using System.Collections;
using UnityEngine.UI;



public class FinalSceneController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CreditsTrigger[] creditsSequence;

    [Header("Credits Settings")]
    [SerializeField] private float showDelay = 5f;
    [SerializeField] private float heightOffset = 2f;
    [SerializeField] private float distanceFromPlayer = 30f;
    [SerializeField] private float nextCreditDelay = 4f;
    [SerializeField] private float autoShowDelay = 10f;
    [SerializeField] private Button exitButton;
    

    private Transform playerTarget;
    private int currentCreditIndex = -1;
    private Coroutine autoShowCoroutine;

    private IEnumerator Start()
    {
        if (exitButton != null)
        {
            exitButton.gameObject.SetActive(false);
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player == null) yield break;

        if (creditsSequence == null || creditsSequence.Length == 0) yield break;

        playerTarget = player.transform;
        foreach (CreditsTrigger credits in creditsSequence)
        {
            credits.gameObject.SetActive(false);
        }
        yield return new WaitForSeconds(showDelay);
        
        ShowCredit(0);
    }

    private void ShowCredit(int index)
    {
        if (index < 0 || index >= creditsSequence.Length) return;
        CreditsTrigger credit = creditsSequence[index];

        if (credit == null) return;
        
        Camera mainCamera = Camera.main;

        if (mainCamera == null) return;

        Vector3 spawnPosition = playerTarget.position + playerTarget.forward * distanceFromPlayer + Vector3.up * heightOffset;
        credit.transform.position = spawnPosition;
        
        Vector3 directionToCamera = mainCamera.transform.position - credit.transform.position;
        directionToCamera.y = 0; 

        if (directionToCamera.sqrMagnitude > 0.001f)
        {
            credit.transform.rotation = Quaternion.LookRotation(directionToCamera, Vector3.up);

            credit.transform.Rotate(0f, 180f, 0f);
        }


        currentCreditIndex = index;
        credit.Triggered -= HandleCurrentCreditTriggered;
        credit.Triggered += HandleCurrentCreditTriggered;

        credit.gameObject.SetActive(true);
        if (autoShowCoroutine != null)
        {
            StopCoroutine(autoShowCoroutine);
        }
        autoShowCoroutine = StartCoroutine(AutoShowNextCredit(index));
    }

    private void HandleCurrentCreditTriggered()
    {
        StartCoroutine(HandleCretidTriggeredRoutine());
    }

    private IEnumerator HandleCretidTriggeredRoutine()
    {
        if (autoShowCoroutine != null)
        {
            StopCoroutine(autoShowCoroutine);
            autoShowCoroutine = null;
        }
        if (currentCreditIndex < 0 || currentCreditIndex >= creditsSequence.Length) yield break;

        CreditsTrigger currentCredit = creditsSequence[currentCreditIndex];
        if (currentCredit != null)
        {
            currentCredit.Triggered -= HandleCurrentCreditTriggered;
            currentCredit.gameObject.SetActive(false);
        }

        yield return new WaitForSeconds(nextCreditDelay);

        int nextCreditIndex = currentCreditIndex + 1;

        if (nextCreditIndex >= creditsSequence.Length)
        {
            currentCreditIndex = -1;
            if (exitButton != null)
            {
                exitButton.gameObject.SetActive(true);
            }
            Debug.Log("All credits have been shown.");
            yield break;
        }

        ShowCredit(nextCreditIndex);
    }
    
    private IEnumerator AutoShowNextCredit(int expectedIndex)
    {
        yield return new WaitForSeconds(autoShowDelay);
        if (currentCreditIndex != expectedIndex) yield break;
        
        CreditsTrigger currentCredit = creditsSequence[currentCreditIndex];
        if (currentCredit != null)
        {
            currentCredit.Triggered -= HandleCurrentCreditTriggered;
            currentCredit.gameObject.SetActive(false);
        }
        yield return new WaitForSeconds(nextCreditDelay);

        int nextCreditIndex = currentCreditIndex + 1;
        if (nextCreditIndex >= creditsSequence.Length)
        {
            currentCreditIndex = -1;
            if (exitButton != null)
            {
                exitButton.gameObject.SetActive(true);
            }
            Debug.Log("All credits have been shown.");
            yield break;
        }
        ShowCredit(nextCreditIndex);
    }

    public void OnExitButtonClicked()
    {
        Application.Quit();
        Debug.Log("Exit button clicked.");
    }
}
