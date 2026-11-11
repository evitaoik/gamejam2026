using UnityEngine;
using System;

/*
 * Κρατάει πληροφορίες για ένα κεφάλαιο του παιχνιδιού.
 * Εκθέτει αυτές τις πληροφορίες στα άλλα συστήματα.
 * Καταγράφει την πρόοδο του κεφαλαίου. 
 * Ενημερώνει τα άλλα συστήματα όταν ολοκληρωθεί.
 */

public class Chapter : MonoBehaviour
{
    [Header("Chapter Information")]
    [SerializeField] private int chapterIndex;
    [SerializeField] private string nextChapterSceneName;

    [Header("Connection Points")]
    // Σημεία σύνδεσης του κεφαλαίου με τα άλλα κεφάλαια. 
    [SerializeField] private Transform entryPoint;
    [SerializeField] private Transform exitPoint;

    [Header("Sections")]
    // Τα δυο τμήματα του κεφαλαίου δλδ η σκάλα και το παζλ. 
    [SerializeField] private GameObject stairSection;
    [SerializeField] private GameObject puzzleSection;
    [SerializeField] private StairController stairController;
    private bool isCompleted; // Καταγράφει αν το κεφάλαιο έχει ολοκληρωθεί. 

    // Public properties
    public int ChapterIndex => chapterIndex;
    public string NextChapterSceneName =>nextChapterSceneName;
    public Transform EntryPoint => entryPoint;
    public Transform ExitPoint => exitPoint;
    public GameObject StairSection => stairSection;
    public GameObject PuzzleSection => puzzleSection;
    public bool IsCompleted => isCompleted;

    public event Action<Chapter> ChapterCompleted; // Event για την ολοκλήρωση του κεφαλαίου.

    public void StartChapter(PlayerController player)
    {
        if (player == null)
        {
            Debug.LogError("Player is null. Cannot start chapter.");
            return;
        }

        if (stairController == null)
        {
            Debug.LogError("StairController is not assigned. Cannot start chapter.");
            return;
        }

        stairController.StartStair(player);
        Debug.Log("Chapter started: " + chapterIndex);
    }
    public void CompleteChapter()
    {
        if (isCompleted)
        {
            return;
        }

        isCompleted = true;
        Debug.Log("Chapter completed: " + chapterIndex);

        ChapterCompleted?.Invoke(this); // Ενεργοποιήση του event για την ολοκλήρωση του κεφαλαίου. Ο GameManager ακούει αυτό το event.
    }

    // Βοηθητική μέθοδος για την εμφάνιση των σημείων σύνδεσης στο scene view.
    private void OnDrawGizmos()
    {
        if (entryPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(
                entryPoint.position,
                0.25f
            );
        }

        if (exitPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(
                exitPoint.position,
                0.25f
            );
        }
    }
}