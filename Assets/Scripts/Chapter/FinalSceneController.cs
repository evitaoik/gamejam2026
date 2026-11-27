using UnityEngine;
using System.Collections;


public class FinalSceneController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject creditsObject;

    [Header("Credits Settings")]
    [SerializeField] private float showDelay = 5f;
    [SerializeField] private Transform creditsSpawnPoint;
    

    private Transform playerTarget;

    private IEnumerator Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player == null) yield break;
        if (creditsObject == null) yield break;

        playerTarget = player.transform;
        creditsObject.SetActive(false);
        yield return new WaitForSeconds(showDelay);
        
        ShowCredits();

    }

    private void ShowCredits()
    {
        if (creditsSpawnPoint == null) return;

        Camera mainCamera = Camera.main;
        if (mainCamera == null) return;

        creditsObject.transform.position = creditsSpawnPoint.position;

        Vector3 directionToCamera = mainCamera.transform.position - creditsObject.transform.position;
        directionToCamera.y = 0; 

        if (directionToCamera.sqrMagnitude > 0.001f)
        {
            creditsObject.transform.rotation = Quaternion.LookRotation(directionToCamera, Vector3.up);
            creditsObject.transform.Rotate(0, 180f, 0);
        }


        creditsObject.SetActive(true);
    }
}
