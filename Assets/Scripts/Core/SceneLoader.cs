using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using Unity.Cinemachine;

/*
 * Διαχειρίζεται τη φόρτωση και την εναλλαγή μεταξύ των Chapters του παιχνιδιού.
 * Παρακολουθεί το τρέχον chapter και ειδοποιεί άλλα συστήματα όταν αλλάζει.
 */

public class SceneLoader : MonoBehaviour
{
    [Header("Starting Chapter")]
    [SerializeField] private string firstChapterScene = "Chapter_01"; // Το πρώτο chapter που θα φορτωθεί. Προς το παρόν είναι το Chapter_01.
    [SerializeField] private string menuSceneName = "MainMenuScene";
    
    [Header("Chapter Transition Settings")]
    [SerializeField] private float chapterTransitionDelay = 1f; // Καθυστέρηση πριν την εναλλαγή chapter.
   
    private CinemachineBrain cinemachineBrain;
    private bool gameHasStarted;

    public Chapter CurrentChapter { get; private set; } 
    public bool IsLoading { get; private set; } // Καταγράφει αν γίνεται φόρτωση chapter.
    public bool MenuHasClosed { get; private set; } // Καταγράφει αν το μενού έχει κλείσει.
    public bool GameHasStarted => gameHasStarted; // Καταγράφει αν το παιχνίδι έχει ξεκινήσει.
    public event Action<Chapter> CurrentChapterChanged; // Event για την αλλαγή του τρέχοντος chapter. O GameManager ακούει αυτό το event.
    public event Action GameStartedAfterMenuClosed; // Event για την εκκίνηση του παιχνιδιού μετά το κλείσιμο του μενού.


    private void Awake()
    {
        Camera mainCamera = Camera.main;

        if (mainCamera == null)
        {
            Debug.LogError("Main Camera was not found.", this);
            return;
        }

        cinemachineBrain =
            mainCamera.GetComponent<CinemachineBrain>();

        if (cinemachineBrain == null)
        {
            Debug.LogError(
                "CinemachineBrain was not found on Main Camera.",
                this);
        }
    }

    public void StartGame()
    {
        if (gameHasStarted) return;
        if (IsLoading) return;
        if (CurrentChapter == null) return;
        StartCoroutine(StartGameCoroutine());
    }

    private IEnumerator StartGameCoroutine()
    {
        gameHasStarted = true;
        IsLoading = true; // Καταγράφει ότι ξεκίνησε η διαδικασία εκκίνησης του παιχνιδιού.

        CurrentChapterChanged?.Invoke(CurrentChapter); // Ειδοποιεί άλλα συστήματα ότι το παιχνίδι ξεκίνησε με το τρέχον chapter.

        yield return null; // Περιμένει ένα frame πριν συνεχίσει.

        Scene menuScene = SceneManager.GetSceneByName(menuSceneName);

        if (menuScene.IsValid() && menuScene.isLoaded)
        {
            AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(menuScene);
            if (unloadOperation != null)
            {
                yield return unloadOperation;
            }
        }
        IsLoading = false; // Τερματίστηκε η διαδικασία εκκίνησης του παιχνιδιού.
        MenuHasClosed = true; // Το μενού έχει κλείσει.
        Debug.Log("Menu scene unloaded successfully.", this);
        GameStartedAfterMenuClosed?.Invoke();
    
    }

    private IEnumerator Start()
    {
        yield return LoadMenuScene();
        yield return LoadInitialChapter(); // Ξεκινάει η φόρτωση του αρχικού chapter.

    }

    private IEnumerator LoadMenuScene()
    {
        Scene menuScene = SceneManager.GetSceneByName(menuSceneName);

        if (menuScene.IsValid() && menuScene.isLoaded) yield break;

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(menuSceneName, LoadSceneMode.Additive);

        if (loadOperation == null)
        {
            Debug.LogError("Failed to start loading the menu scene.",this);
            yield break;
        }
        yield return loadOperation;

        Debug.Log("Menu scene loaded successfully.",this);
    }
    

    private IEnumerator LoadInitialChapter()
    {
        IsLoading = true; // Ξεκινάει η φόρτωση του αρχικού chapter.

        // Φόρτωση της αρχικής σκηνής του chapter. Αποθηκεύουμε το αποτέλεσμα στο CurrentChapter.
        yield return LoadChapterScene(
            firstChapterScene,
            chapter => CurrentChapter = chapter
        );

        IsLoading = false; // Τερματίστηκε η φόρτωση του αρχικού chapter.

        if (CurrentChapter == null)
        {
            Debug.LogError(
                "The first chapter could not be loaded.",
                this
            );
            yield break;
        }

        //CurrentChapterChanged?.Invoke(CurrentChapter); // Ειδοποιεί άλλα συστήματα για την αλλαγή του τρέχοντος chapter.

        Debug.Log(
            $"Current chapter: {CurrentChapter.ChapterIndex}",
            this
        );
    }

    public void LoadNextChapter()
    {
        if (IsLoading)
        {
            return;
        }

        if (CurrentChapter == null)
        {
            Debug.LogError(
                "There is no current chapter.",
                this
            );
            return;
        }

        StartCoroutine(
            SwitchToNextChapter() // Ξεκινάει η εναλλαγή στο επόμενο chapter.
        );
    }


    private IEnumerator SwitchToNextChapter()
    {
        string nextSceneName = CurrentChapter.NextChapterSceneName;
        if (string.IsNullOrWhiteSpace(nextSceneName)) // Αν δεν υπάρχει επόμενο chapter, τερματίζουμε τη διαδικασία.
        {
            Debug.Log(
                "There is no next chapter.",
                this
            );

            yield break;
        }
        IsLoading = true;

        Chapter previousChapter = CurrentChapter;
        Chapter nextChapter = null;

        // Φόρτωση της σκηνής του επόμενου chapter. Αποθηκεύουμε το αποτέλεσμα στο nextChapter.
        yield return LoadChapterScene(
            nextSceneName,
            chapter => nextChapter = chapter
        );

        if (nextChapter == null)
        {
            Debug.LogError(
                $"Could not load next chapter: " +
                $"{nextSceneName}",
                this
            );
            IsLoading = false;
            yield break;
        }

        // Συνδέουμε το EntryPoint του επόμενου
        // με το ExitPoint του προηγούμενου.  
        ConnectChapters(previousChapter,nextChapter);

        // Το επόμενο Chapter γίνεται το τρέχον.
        CurrentChapter = nextChapter;
        CurrentChapterChanged?.Invoke(CurrentChapter); // Ειδοποιεί άλλα συστήματα για την αλλαγή του τρέχοντος chapter.

        yield return new WaitForSeconds(chapterTransitionDelay); // Αναμονή για το καθορισμένο διάστημα πριν την αφαίρεση της προηγούμενης σκηνής.

        // Αφαιρούμε την προηγούμενη Scene.
        string previousSceneName = previousChapter.gameObject.scene.name;
        AsyncOperation unloadOperation =
            SceneManager.UnloadSceneAsync(
                previousSceneName
            );

        if (unloadOperation != null)
        {
            yield return unloadOperation;
        }

        IsLoading = false; // Η διαδικασία φόρτωσης ολοκληρώθηκε.

        Debug.Log(
            $"Chapter switched from " +
            $"{previousSceneName} to {nextSceneName}.",
            this
        );
    }

    private IEnumerator LoadChapterScene(string sceneName,System.Action<Chapter> onLoaded)
    {
        AsyncOperation loadOperation =
            SceneManager.LoadSceneAsync(
                sceneName,
                LoadSceneMode.Additive
            );

        if (loadOperation == null)
        {
            Debug.LogError(
                $"Could not start loading scene: " +
                $"{sceneName}",
                this
            );
            yield break;
        }

        yield return loadOperation;

        Scene loadedScene = SceneManager.GetSceneByName(sceneName);

        Chapter loadedChapter =FindChapterInScene(loadedScene);

        if (loadedChapter == null)
        {
            Debug.LogError(
                $"No Chapter component was found " +
                $"inside scene: {sceneName}",
                this
            );
            yield break;
        }

        onLoaded?.Invoke(loadedChapter);

        Debug.Log(
            $"Chapter loaded: {sceneName}",
            this
        );
    }

    // Συνδέει το τρέχον Chapter με το επόμενο Chapter, ευθυγραμμίζοντας τα ExitPoint και EntryPoint.
    // Η μέθοφος προς το παρόν χειρίζεται μόνο τη θέση των Chapters και όχι την περιστροφή τους.
    private void ConnectChapters(Chapter currentChapter,Chapter nextChapter)
    {
        if (currentChapter == null || nextChapter == null)
        {
            Debug.LogError(
                "Current or next Chapter is missing.",
                this
            );
            return;
        }

        Transform currentExit = currentChapter.ExitPoint;
        Transform nextEntry = nextChapter.EntryPoint;
        Transform nextRoot = nextChapter.transform;

        if (currentExit == null || nextEntry == null)
        {
            Debug.LogError(
                "ExitPoint or EntryPoint is missing.",
                this
            );
            return;
        }

        // Υπολογίζουμε την απόσταση του EntryPoint από το root του επόμενου Chapter.
        Vector3 entryOffsetFromRoot = nextEntry.position - nextRoot.position;

        // Μετακινούμε το root του επόμενου Chapter ώστε το EntryPoint να συμπίπτει με το ExitPoint του τρέχοντος Chapter.
        nextRoot.position = currentExit.position - entryOffsetFromRoot;

        float finalDistance = Vector3.Distance(currentExit.position,nextEntry.position);

        Debug.Log(
            $"Current Exit: {currentExit.position}\n" +
            $"Next Entry: {nextEntry.position}\n" +
            $"Final distance: {finalDistance}",
            this
        );
    }

    // Επιστρέφει το Chapter που βρίσκεται μέσα στη δεδομένη σκηνή, αν υπάρχει.
    private Chapter FindChapterInScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return null;
        }

        GameObject[] rootObjects =
            scene.GetRootGameObjects();

        foreach (GameObject rootObject in rootObjects)
        {
            Chapter chapter =
                rootObject.GetComponentInChildren<Chapter>(
                    true
                );

            if (chapter != null)
            {
                return chapter;
            }
        }
        return null;
    }
}