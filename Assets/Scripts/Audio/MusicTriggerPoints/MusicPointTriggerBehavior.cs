using UnityEngine;
using System.Collections.Generic;

public class MusicPointTriggerBehavior : MonoBehaviour
{
    protected GameObject player;
    [SerializeField] protected MusicPointManager musicPointManager;
    

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player");
        musicPointManager.AssignMusicPointsPercentage();
    }

    public void StartMusicPointDetection()
    {
        musicPointManager.EnableMusicPoints();
        musicPointManager.musicPointDetection = true;
        Debug.Log("Music point detection started.");
    }

    public void StopMusicPointDetection()
    {
        musicPointManager.musicPointDetection = false;
        Debug.Log("Music point detection stopped.");
        musicPointManager.DisableMusicPoints();
    }
}
