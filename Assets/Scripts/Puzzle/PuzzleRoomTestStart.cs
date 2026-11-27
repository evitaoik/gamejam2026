#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using ShiftHappens.Puzzles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/*
 * Editor-only shortcut for testing a puzzle room without climbing its stairs
 * first. Menu: Shift Happens > Test > Play Room N.
 *
 * It starts Play from the Persistent scene with Chapter N as the first
 * chapter, then puts her a step outside the room's entry trigger in hallway
 * mode, as if she had just come off the ladder. From there everything is the
 * real game. Nothing is written to a scene: the first chapter is changed on
 * the loaded SceneLoader only, in memory.
 *
 * While such a run lasts, where she is and what the Console says is also
 * written to Temp/puzzle_room_test.log, which is easier to read back than
 * the Console.
 *
 * None of this is compiled into a build.
 */
public static class PuzzleRoomTestStart
{
    private const string ChapterKey = "ShiftHappens.TestRoom";
    private const string PersistentScene = "Assets/Scenes/Persistent.unity";
    private const string LogFile = "Temp/puzzle_room_test.log";

    [MenuItem("Shift Happens/Test/Play Room 0")] private static void Room0() => Play(0);
    [MenuItem("Shift Happens/Test/Play Room 1")] private static void Room1() => Play(1);
    [MenuItem("Shift Happens/Test/Play Room 2")] private static void Room2() => Play(2);
    [MenuItem("Shift Happens/Test/Play Room 3")] private static void Room3() => Play(3);
    [MenuItem("Shift Happens/Test/Play Room 4")] private static void Room4() => Play(4);
    [MenuItem("Shift Happens/Test/Play Room 5")] private static void Room5() => Play(5);
    [MenuItem("Shift Happens/Test/Play Room 6")] private static void Room6() => Play(6);

    private static void Play(int room)
    {
        if (EditorApplication.isPlaying) return;
        SessionState.SetInt(ChapterKey, room);
        // Play from Persistent whatever scene is open; the open scene comes
        // back untouched when Play stops.
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(PersistentScene);
        EditorApplication.isPlaying = true;
    }

    // An ordinary Play afterwards must be an ordinary Play again.
    [InitializeOnLoadMethod]
    private static void ForgetAfterPlay()
    {
        EditorApplication.playModeStateChanged += change =>
        {
            if (change != PlayModeStateChange.EnteredEditMode) return;
            SessionState.EraseInt(ChapterKey);
            EditorSceneManager.playModeStartScene = null;
        };
    }

    // Runs after the Persistent scene's Awake and before its Start, which is
    // where SceneLoader reads the name of the first chapter.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AtPlay()
    {
        int room = SessionState.GetInt(ChapterKey, -1);
        if (room < 0) return;

        var loader = Object.FindFirstObjectByType<SceneLoader>();
        if (loader == null) return;
        typeof(SceneLoader).GetField("firstChapterScene", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(loader, $"Chapter_0{room}");

        var runner = new GameObject("Puzzle room test").AddComponent<Runner>();
        Object.DontDestroyOnLoad(runner.gameObject);
        runner.loader = loader;
    }

    private class Runner : MonoBehaviour
    {
        public SceneLoader loader;
        private PlayerController player;
        private RoomPuzzleView view;
        private PuzzleController puzzle;
        private float nextLine;
        private string lastLine;

        private void OnEnable()
        {
            File.WriteAllText(LogFile, "");
            Application.logMessageReceived += Console;
        }

        private void OnDisable() => Application.logMessageReceived -= Console;

        private void Console(string message, string stack, LogType type) =>
            File.AppendAllText(LogFile, $"{Time.time:0.00} {type}: {message}\n");

        private IEnumerator Start()
        {
            while (loader.CurrentChapter == null) yield return null;
            Chapter chapter = loader.CurrentChapter;
            view = chapter.GetComponentInChildren<RoomPuzzleView>(true);
            puzzle = chapter.GetComponentInChildren<PuzzleController>(true);
            var entry = chapter.GetComponentInChildren<PuzzleStartTrigger>(true);
            player = FindFirstObjectByType<PlayerController>();
            if (view == null || puzzle == null || entry == null || player == null)
            {
                Debug.LogError("Puzzle room test: this chapter has no puzzle room to walk into.");
                yield break;
            }
            while (puzzle.Level == null) yield return null;

            // The shortest solution of this room, worked out fresh, so the run
            // never follows a stale entry of solutions.json.
            var solved = PuzzleSolver.Solve(new PuzzleEngine(puzzle.Level));
            Debug.Log($"Puzzle room test: solution {solved.solution}");

            // A chapter that starts on its stairs: send her to the top at once,
            // the way reaching it would, and wait for the climb-out to put
            // her in the hallway. Moving her before that would be undone.
            yield return new WaitForSeconds(0.5f);
            var stair = chapter.GetComponentInChildren<StairController>(true);
            if (stair != null && stair.IsActive) stair.ReachTop();
            float giveUp = Time.time + 8f;
            while (Time.time < giveUp && (player.CurrentMode == PlayerMode.Stair || player.CurrentMode == PlayerMode.Transition))
                yield return null;
            yield return new WaitForSeconds(0.3f);

            // A step outside the trigger, back the way she would come: towards
            // where the hallway starts, or away from the start cell when the
            // chapter begins in the room itself.
            Vector2 trigger = view.WorldToGrid(entry.GetComponent<Collider>().bounds.center);
            Vector2 start = new Vector2(puzzle.Level.player.r, puzzle.Level.player.c);
            Vector2 cameFrom = view.WorldToGrid(player.transform.position);
            Vector2 spot = trigger + Away(cameFrom - trigger, trigger - start) * 1.3f;
            // Never inside the grid: that is not where anyone comes in from.
            if (OnGrid(spot)) spot = trigger + Away(trigger - start, Vector2.right) * 1.3f;

            var body = player.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;
            player.transform.position = view.GridToWorld(spot.x, spot.y);
            if (body != null) body.enabled = true;
            player.EnterHallwayMode();
            Debug.Log($"Puzzle room test: she stands at grid {spot}, entry trigger at {trigger}, start cell {start}.");
        }

        private static Vector2 Away(Vector2 first, Vector2 otherwise)
        {
            Vector2 d = first.sqrMagnitude > 4f ? first : otherwise;
            return d.sqrMagnitude < 0.04f ? Vector2.right : d.normalized; // x is the row: further down the room
        }

        private static bool OnGrid(Vector2 at) =>
            at.x > -0.5f && at.x < LevelData.Rows - 0.5f && at.y > -0.5f && at.y < LevelData.Cols - 0.5f;

        // Four lines a second while something changes.
        private void Update()
        {
            if (view == null || player == null || Time.time < nextLine) return;
            nextLine = Time.time + 0.25f;
            Vector2 at = view.WorldToGrid(player.transform.position);
            string cell = puzzle.Session != null ? $"{puzzle.Session.Current.player.r},{puzzle.Session.Current.player.c}" : "-";
            string line = $"mode {player.CurrentMode} grid {at.x:0.00},{at.y:0.00} cell {cell} keys {(puzzle.InputEnabled ? "on" : "off")}";
            if (line == lastLine) return;
            lastLine = line;
            File.AppendAllText(LogFile, $"{Time.time:0.00} {line}\n");
        }
    }
}
#endif
