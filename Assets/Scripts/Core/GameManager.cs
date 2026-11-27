using UnityEngine;
using UnityEngine.Audio;

/*
 * Συντονίζει την ροή του παιχνιδιού, διαχειρίζεται την αλλαγή Chapters και την ολοκλήρωση τους.
 */

public class GameManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SceneLoader sceneLoader;
    [SerializeField] private PlayerController player;
    private Chapter currentChapter;

    private void OnEnable() // Καλείται όταν το GameObject ενεργοποιείται. Συνδέει το GameManager με το SceneLoader.
    {
        if (sceneLoader != null)
        {
            // Όταν ο SceneLoader αναφέρει αλλαγή στο τρέχον chapter, καλεί αυτή την μέθοδο για να το χειριστεί ο GameManager.
            sceneLoader.CurrentChapterChanged += HandleCurrentChapterChanged; // Πρακτικά εγγραφή στο event
        }
    }

    private void Start()
    {
        if (sceneLoader == null)
        {
            Debug.LogError(
                "SceneLoader is not assigned.",
                this
            );
            return;
        }

        // Αν το SceneLoader πρόλαβε να φορτώσει το πρώτο Chapter, το συνδέουμε εδώ.
        // Αυτό διασφαλίζει ότι ο GameManager είναι συνδεδεμένος με το πρώτο Chapter ακόμα και αν φορτώθηκε πριν το Start.
        if (sceneLoader.CurrentChapter != null)
        {
            HandleCurrentChapterChanged(sceneLoader.CurrentChapter); 
        }
    }

    private void OnDisable()
    {
        if (sceneLoader != null)
        {
            sceneLoader.CurrentChapterChanged -= HandleCurrentChapterChanged; // Απεγγραφή από το event όταν το GameObject απενεργοποιείται.
        }
        UnsubscribeFromCurrentChapter();
    }

    // Καλείται κάθε φορά που το SceneLoader αναφέρει αλλαγή στο τρέχον Chapter.
    // Απεγγράφει από το προηγούμενο Chapter και εγγράφει στο νέο.
    private void HandleCurrentChapterChanged(Chapter newChapter)
    {
        UnsubscribeFromCurrentChapter(); // Απεγγραφή από το προηγούμενο Chapter πριν συνδεθούμε με το νέο.
        currentChapter = newChapter; // Αποθήκευση του νέου Chapter ως τρέχον.

        if (currentChapter == null)
        {
            Debug.LogError(
                "Current Chapter is null.",
                this
            );
            return;
        }

        currentChapter.ChapterCompleted += HandleChapterCompleted; // Εγγραφή στο event ολοκλήρωσης του Chapter.
        currentChapter.PlayerEnterStair += HandleStairSectionStarted;
        currentChapter.PlayerEnterPuzzle += HandlePuzzleSectionStarted;
        currentChapter.PlayerEnterHallway += HandleHallwaySectionStarted;
        currentChapter.StartChapter(player); // Ξεκινάμε το νέο κεφάλαιο με τον παίκτη.
        
        Debug.Log(
            $"GameManager connected to Chapter " +
            $"{currentChapter.ChapterIndex}.",
            this
        );
    }

    private void HandleStairSectionStarted(Chapter chapter)
    {
    
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.FadeInMusic(chapter.StairMusic);
        }
    }

    private void HandlePuzzleSectionStarted(Chapter chapter)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopMusicTransitions();
            AudioManager.Instance.FadeInMusic(chapter.PuzzleMusic);
            AudioManager.Instance.PlayDialogue(DialogueID.EnteringPuzzle);
            AudioManager.Instance.FadePuzzleFilter(5000f, 6f);
        }
    }
    private void HandleHallwaySectionStarted(Chapter chapter)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.FadeOutMusic();
            AudioManager.Instance.FadePuzzleFilter(100f, 6f);
            AudioManager.Instance.PlayDialogue(DialogueID.AfterLadder);
        }
    }

    private void HandleChapterCompleted(Chapter completedChapter)
    {
        if (completedChapter != currentChapter)
        {
            return;
        }

        Debug.Log(
            $"GameManager received completion of Chapter " +
            $"{completedChapter.ChapterIndex}.",
            this
        );

        sceneLoader.LoadNextChapter(); // Ζητάμε από το SceneLoader να φορτώσει το επόμενο Chapter.
    }

    private void UnsubscribeFromCurrentChapter()
    {
        if (currentChapter == null)
        {
            return;
        }

        currentChapter.ChapterCompleted -= HandleChapterCompleted; // Απεγγραφή από το event ολοκλήρωσης του Chapter.
        currentChapter.PlayerEnterStair -= HandleStairSectionStarted;
        currentChapter.PlayerEnterPuzzle -= HandlePuzzleSectionStarted;
        currentChapter.PlayerEnterHallway -= HandleHallwaySectionStarted;
    }
}