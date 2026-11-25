using UnityEngine;
using System;
using System.Collections.Generic;

public class StairLaneSafety : MonoBehaviour
{
    [Header("NPC Safety Settings")]
    [SerializeField] private HesitantNPCSpawner hesitantNPCSpawner;
    [SerializeField] private float npcBlockDistance = 3f;

    [Header("Obstacle Safety Settings")]
    [SerializeField] private ObstacleSpawner obstacleSpawner;
    [SerializeField] private float obstacleDangerDistance = 3f;

    private void Awake()
    {
        if (hesitantNPCSpawner == null)
        {
            Debug.LogWarning("Stair NPC Spawner is not assigned");
        }
        if (obstacleSpawner == null)
        {
            Debug.LogWarning("Obstacle Spawner is not assigned");
        }
    }

    // Ελέγχει αν ένα συγκεκριμένο lane είναι μπλοκαρισμένο από ενεργό stairNPC.
    // Εξετάζει μόνο stairNPCs που ανήκουν στο συγκεκριμένο lane και βρίσκονται αρκετά κοντά κατακόρυφα στον Player.
    public bool IsLaneBlockedByNPC(StairLane lane, float playerY)
    {
        if (lane == null) return false;

        StairNPC[] activeNPCs = GetActiveNPCs();

        foreach (StairNPC npc in activeNPCs)
        {
            if (npc == null) continue;
            if (npc.AssignedLane != lane) continue;
            if (npc.BlocksPlayer(playerY, npcBlockDistance)) return true;
        }
        return false;
    }

    // Εξετάζε αν ένα συγκεκριμένο lane είναι ασφαλές για τον παίκτη.
    // Ένα lane δεν θεωρείται ασφαλές όταν:
    // 1. Είναι μπλοκαρισμένο από ενεργό stairNPC.
    // 2. Έχει FallingObstacle που πλησιάζει τον παίκτη από πάνω.
    public bool IsLaneSafe(StairLane lane, float playerY)
    {
        if (lane == null) return false;
        if (hesitantNPCSpawner == null || obstacleSpawner == null) return false;
        if (IsLaneBlockedByNPC(lane, playerY)) return false;

        //if (obstacleSpawner != null && obstacleSpawner.IsLaneDangerous(lane, playerY, obstacleDangerDistance)) return false;
        return true;
    }

    // Ελέγχει αν υπάρχει ασφαλές lane κοντά στον τρέχοντα lane για τον παίκτη.
    // Ένα lane θεωρείται κοντά αν είναι αριστερά ή δεξιά του τρέχοντος lane.
    public bool HasSafeLaneNearby(StairLane[] lanes, int currentLaneIndex, float playerY, StairLane additionalUnsafeLane = null)
    {
        if (lanes == null || lanes.Length == 0) return false;

        int leftLaneIndex = currentLaneIndex - 1;
        int rightLaneIndex = currentLaneIndex + 1;

        bool isLeftSafe = IsLaneIndexSafe(lanes, leftLaneIndex, playerY, additionalUnsafeLane);
        bool isRightSafe = IsLaneIndexSafe(lanes, rightLaneIndex, playerY, additionalUnsafeLane);
        return isLeftSafe || isRightSafe;
    }

    // Προσπαθεί να επιλέξει ένα lane από το οποίο μπορεί να γίνει spawn ένα fallingOsbtacle 
    // χωρίς να κλείσει όλες τις ασφαλείς διαδρομές για τον Player.
    // Επιστρέφει true αν βρεθεί ασφαλές lane για spawn, και επιστρέφει το επιλεγμένο lane μέσω της out παραμέτρου selectedLane.
    public bool TryGetSafeObstacleSpawnLane(StairLane[] lanes, int currentLaneIndex, float playerY, out StairLane selectedLane)
    {
        selectedLane = null;

        if (lanes == null || lanes.Length == 0) return false;

        List<StairLane> safeLanes = new();

        foreach (StairLane lane in lanes)
        {
            if (lane == null) continue;
            if (lane.ObstacleSpawnPoint == null) continue;

            // Προσομοιώνει την επιλογή αυτού του lane για spawn 
            // και ελέγχει αν υπάρχει ασφαλές lane για τον παίκτη μετά από αυτό.
            bool hasSafeEscapeLane = HasSafeLaneNearby(lanes, currentLaneIndex, playerY, lane);
            if (hasSafeEscapeLane) safeLanes.Add(lane);
        }
        if (safeLanes.Count == 0) return false;
        selectedLane = safeLanes[UnityEngine.Random.Range(0, safeLanes.Count)];
        return true;
    }


    // Προσπαθεί να επιλέξει ένα ασφαλές lane κοντά στον τρέχοντα lane για τον παίκτη.
    // Εξετάζει μόνο το ακριβώς αριστερό και δεξί lane από τον τρέχοντα lane.
    // Αν υπάρχουν και αριστερά και δεξιά ασφαλή lanes, επιλέγει τυχαία ένα από αυτά.
    // Επιστρέφει true αν βρεθεί ασφαλές lane, και επιστρέφει το index του επιλεγμένου lane μέσω της out παραμέτρου selectedLaneIndex.
    public bool TryGetSafeLaneNearby(StairLane[] lanes, int currentLaneIndex, float playerY, out int selectedLaneIndex)
    {
        selectedLaneIndex = currentLaneIndex;

        if (lanes == null || lanes.Length == 0) return false;

        List<int> safeLaneIndices = new();

        int leftLaneIndex = currentLaneIndex - 1;
        int rightLaneIndex = currentLaneIndex + 1;

        if (IsLaneIndexSafe(lanes, leftLaneIndex, playerY, null))
        {
            safeLaneIndices.Add(leftLaneIndex);
        }
        if (IsLaneIndexSafe(lanes, rightLaneIndex, playerY, null))
        {
            safeLaneIndices.Add(rightLaneIndex);
        }

        if (safeLaneIndices.Count == 0) return false;

        int randomSafeIndex = UnityEngine.Random.Range(0, safeLaneIndices.Count);
        selectedLaneIndex = safeLaneIndices[randomSafeIndex];
        return true;

    }

    private HesitantNPC[] GetActiveNPCs()
    {
        if (hesitantNPCSpawner == null) return Array.Empty<HesitantNPC>();
        return hesitantNPCSpawner.ActiveNPCs;
    }

    // Ελέγχει αν ένα lane είναι ασφαλές για τον παίκτη.
    // Επιστρέφει false οταν:
    // 1. Το index βρίσκεται εκτός των ορίων του array lanes.
    // 2. Το lane είναι null.
    // 3. Το lane είναι το additionalUnsafeLane.
    // 4. Το lane αποτυγχάνει να θεωρηθεί ασφαλές από τη μέθοδο IsLaneSafe.
    private bool IsLaneIndexSafe(StairLane[] lanes, int laneIndex, float playerY, StairLane additionalUnsafeLane)
    {
        if (laneIndex < 0 || laneIndex >= lanes.Length) return false;
        StairLane lane = lanes[laneIndex];
        if (lane == null) return false;
        if (lane == additionalUnsafeLane) return false;
        return IsLaneSafe(lane, playerY);
    }
}
