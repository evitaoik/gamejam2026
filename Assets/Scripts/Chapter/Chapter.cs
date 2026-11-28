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
    [SerializeField] private ChapterStartSection startSection;
    [SerializeField] private string chapterTitle;

    [Header("Connection Points")]
    // Σημεία σύνδεσης του κεφαλαίου με τα άλλα κεφάλαια. 
    [SerializeField] private Transform entryPoint;
    [SerializeField] private Transform exitPoint;

    [Header("Sections")]
    // Τα δυο τμήματα του κεφαλαίου δλδ η σκάλα και το παζλ. 
    [SerializeField] private GameObject stairSection;
    [SerializeField] private GameObject puzzleSection;
    [SerializeField] private GameObject hallwaySection;
    [SerializeField] private StairController stairController;

    [Header("Music")]
    [SerializeField] private MusicID stairMusic;
    [SerializeField] private MusicID puzzleMusic;

    private bool isCompleted; // Καταγράφει αν το κεφάλαιο έχει ολοκληρωθεί. 

    // Public properties
    public int ChapterIndex => chapterIndex;
    public string ChapterTitle => chapterTitle;
    public string NextChapterSceneName =>nextChapterSceneName;
    public Transform EntryPoint => entryPoint;
    public Transform ExitPoint => exitPoint;
    public GameObject StairSection => stairSection;
    public GameObject PuzzleSection => puzzleSection;
    public GameObject HallwaySection => hallwaySection;
    public MusicID StairMusic => stairMusic;
    public MusicID PuzzleMusic => puzzleMusic;

    public event Action<Chapter> ChapterCompleted; // Event για την ολοκλήρωση του κεφαλαίου.
    public event Action<Chapter> PlayerEnterStair; // Event για την έναρξη της σκάλας.
    public event Action<Chapter> PlayerEnterPuzzle; // Event για την έναρξη του παζλ.
    public event Action<Chapter> PlayerEnterHallway; // Event για την έναρξη του διαδρόμου.

    public void RaisePlayerEnteredStair() => PlayerEnterStair?.Invoke(this);
    public void RaisePlayerEnteredPuzzle() => PlayerEnterPuzzle?.Invoke(this);
    public void PlayerEnteredHallway() => PlayerEnterHallway?.Invoke(this);

    public void StartChapter(PlayerController player)
    {
        if (player == null)
        {
            Debug.LogError("Player is null. Cannot start chapter.");
            return;
        }

        switch (startSection)
        {
            case ChapterStartSection.Puzzle:
                PlayerEnterPuzzleSection(player);
                break;
            case ChapterStartSection.Stair:
                PlayerEnterStairSection(player);
                break;
            case ChapterStartSection.Hallway:
                PlayerEnterHallwaySection();
                break;
            default:
                Debug.LogError("Invalid start section: " + startSection);
                return;
        }
        Debug.Log("Chapter started: " + chapterIndex + " | Start Section: " + startSection);
    }

    private void PlayerEnterPuzzleSection(PlayerController player)
    {
        if (puzzleSection == null)
        {
            Debug.LogError("Puzzle section is not assigned. Cannot start puzzle section.");
            return;
        }

        if (hallwaySection != null)
        {
            hallwaySection.SetActive(true);
        }

        if (stairSection != null)
        {
            stairSection.SetActive(false);
        }

        puzzleSection.SetActive(true);
        player.ChangeMode(PlayerMode.Puzzle);
        RaisePlayerEnteredPuzzle();
    }

    private void PlayerEnterStairSection(PlayerController player)
    {
        if (stairController == null)
        {
            Debug.LogError("Stair controller is not assigned. Cannot start stair section.");
            return;
        }

        if (puzzleSection == null || hallwaySection == null || stairSection == null)
        {
            Debug.LogError("One or more sections are not assigned. Cannot start stair section.");
            return;
        }
        
        stairSection.SetActive(true);
        hallwaySection.SetActive(true);
        puzzleSection.SetActive(true);

        stairController.StartStair(player);
        RaisePlayerEnteredStair();
    }

    public void PlayerEnterHallwaySection()
    {
        PlayerEnteredHallway();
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