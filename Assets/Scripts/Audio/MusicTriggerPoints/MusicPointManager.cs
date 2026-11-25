using UnityEngine;
using System.Collections.Generic;

public class MusicPointManager : MonoBehaviour
{
    [SerializeField] List<GameObject> musicPoints = new List<GameObject>();
    [SerializeField] GameObject EndPoint;
    [SerializeField] GameObject StartPoint;
    GameObject currentMusicPoint;
    int currentPointIndex = 0;
    GameObject player;
    public float progressPercentage = 0f;
    public bool musicPointDetection = false;


    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player");
    }

    void Update()
    {
        if (musicPointDetection)
        {
            // Implement the logic for music point detection here
            Debug.Log("Detecting music points...");
            CalculateProgressPercentage();
        }
    }

    public void AssignMusicPointsPercentage()
    {
        // Assign percentages to music points based on their order in the list
        for (int i = 0; i < musicPoints.Count; i++)
        {
            float percentage = 100f / (musicPoints.Count +1) * (i + 1); // Calculate percentage based on index
            // Assuming each music point has a script with a SetPercentage method
            PointBehavior pointB = musicPoints[i].GetComponent<PointBehavior>();
            if (pointB != null)
            {
                pointB.SetPercentage(percentage);
            }
        }
    }

    public void EnableMusicPoints()
    {
        foreach (GameObject point in musicPoints)
        {
            point.SetActive(true);
        }
        currentMusicPoint = musicPoints[0]; // Assuming the first music point is the starting point
        currentPointIndex = 0;
    }

    public void DisableMusicPoints()
    {
        foreach (GameObject point in musicPoints)
        {
            point.SetActive(false);
            currentPointIndex = 0;
        }
    }

    /*public void CalculateDistanceToCurrentPoint()
    {
        if (currentMusicPoint != null)
        {
            float distanceToCurrentPoint = Vector3.Distance(
                player.transform.position,
                currentMusicPoint.transform.position
            );

            Debug.Log("Distance to current music point: " + distanceToCurrentPoint);
        }
    }*/

    public void CalculateProgressPercentage()
    {
        if (currentMusicPoint == null || player == null)
            return;

        GameObject previousPoint;

        if (currentPointIndex == 0)
        {
            previousPoint = StartPoint;
        }
        else
        {
            previousPoint = musicPoints[currentPointIndex - 1];
        }

        // Get the percentage of the previous and next points
        float previousPercentage = 0f;
        float nextPercentage = 100f;

        if (currentPointIndex > 0)
        {
            previousPercentage = musicPoints[currentPointIndex - 1]
                .GetComponent<PointBehavior>().GetPercentage();
        }

        if (currentPointIndex < musicPoints.Count)
        {
            nextPercentage = currentMusicPoint
                .GetComponent<PointBehavior>().GetPercentage();
        }

        // Calculate how far the player is along the current segment
        Vector3 start = previousPoint.transform.position;
        Vector3 end = currentMusicPoint.transform.position;

        Vector3 segment = end - start;

        float t = Vector3.Dot(player.transform.position - start, segment)
                / segment.sqrMagnitude;

        t = Mathf.Clamp01(t);

        // Interpolate the percentage
        progressPercentage = Mathf.Lerp(previousPercentage, nextPercentage, t);
        Debug.Log("Hallway Progress: " + progressPercentage + "%");

        AudioManager.Instance.ReadProgressAndBalanceMusic(progressPercentage); //Update the AudioManager with the new progress percentage
    }


    public void ChangeToNextPoint()
    {
        currentPointIndex++;
        if (currentPointIndex < musicPoints.Count)
        {
            currentMusicPoint = musicPoints[currentPointIndex];
            Debug.Log("Changed to next music point: " + currentMusicPoint.name);
        }
        else
        {
            Debug.Log("Already at the last music point.");
            currentMusicPoint = EndPoint; // Assuming EndPoint is the final point after the last music point
        }
    }

    public void ChangeToPreviousPoint()
    {
        currentPointIndex--;
        if (currentPointIndex >= 0)
        {
            currentMusicPoint = musicPoints[currentPointIndex];
            Debug.Log("Changed to previous music point: " + currentMusicPoint.name);
        }
        else
        {
            Debug.Log("Already at the first music point.");
            currentPointIndex = 0; // Reset to the first point if trying to go back from the first point
            currentMusicPoint = musicPoints[0];
        }
    }
}
