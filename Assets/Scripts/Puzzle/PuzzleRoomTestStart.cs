#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using ShiftHappens.Puzzles;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Compilation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/*
 * Editor-only shortcut for testing a puzzle room without climbing its stairs
 * first. Menu: Shift Happens > Test > Play Room N.
 *
 * It starts Play from the Persistent scene with Chapter N as the first
 * chapter, presses Start for the menu scene, then puts her a step outside
 * the room's entry trigger in hallway mode, as if she had just come off the
 * ladder. Where the hallway walls leave no room straight out from the
 * trigger, it looks round it for the nearest free spot with a clear line to
 * it. From there everything is the real game. Nothing is written to a scene: the first chapter is changed on
 * the loaded SceneLoader only, in memory.
 *
 * While such a run lasts, where she is and what the Console says is also
 * written to Temp/puzzle_room_test.log, which is easier to read back than
 * the Console.
 *
 * Remote control, so a run can be driven without touching the editor:
 *   Temp/remote/editor.txt  refresh | play N | stop | menu PATH | open SCENE   (read by the editor)
 *   Temp/remote/game.txt    one command a line, in order    (read during Play)
 *       hold KEY[+KEY] SECONDS   tap KEY   keys UDLRPZQ   wait SECONDS
 *       shot NAME (Temp/remote/NAME.png)   fast | normal (time scale 4 or 1)
 *       burst NAME COUNT GAP  a row of shots   set FIELD VALUE  a float/bool of the room view
 *       step K NAME  the solution up to its step K, then eight shots of that step
 *       solve NAME  plays the solution, shots NAME_preN / NAME_shiftN when outlines show
 *   Temp/remote/status.txt  what the editor is doing, last compile errors
 *   Temp/remote/game_status.txt  idle / busy, and the last command done
 *       dump PREFIX  names, positions and facing of the room's objects, to dump.txt
 * Each command file is deleted once read. The game's menu is skipped
 * during a test run, and the keys are fed to the Input System directly, so
 * the Game view does not need the focus.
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

    public static void Play(int room)
    {
        if (EditorApplication.isPlaying) return;
        SessionState.SetInt(ChapterKey, room);
        // Play from Persistent whatever scene is open; the open scene comes
        // back untouched when Play stops.
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(PersistentScene);
        EditorApplication.isPlaying = true;
    }

    // ------------------------------------------------------------ remote control
    private const string RemoteDir = "Temp/remote";
    private static double nextPoll;
    private static string lastStatus;
    private static readonly List<string> compileErrors = new List<string>();

    [InitializeOnLoadMethod]
    private static void StartRemote()
    {
        Directory.CreateDirectory(RemoteDir);
        EditorApplication.update += PollRemote;
        CompilationPipeline.compilationStarted += _ => compileErrors.Clear();
        CompilationPipeline.assemblyCompilationFinished += (assembly, messages) =>
            compileErrors.AddRange(messages.Where(m => m.type == CompilerMessageType.Error)
                                           .Select(m => $"{m.file}:{m.line} {m.message}"));
    }

    private static void PollRemote()
    {
        if (EditorApplication.timeSinceStartup < nextPoll) return;
        nextPoll = EditorApplication.timeSinceStartup + 0.25;

        string status = $"compiling {EditorApplication.isCompiling} updating {EditorApplication.isUpdating} " +
                        $"playing {EditorApplication.isPlaying} errors {compileErrors.Count}\n" +
                        string.Join("\n", compileErrors);
        if (status != lastStatus)
        {
            lastStatus = status;
            File.WriteAllText($"{RemoteDir}/status.txt", status);
        }

        string file = $"{RemoteDir}/editor.txt";
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string[] lines = TakeCommands(file);
        if (lines == null) return;
        foreach (string raw in lines)
        {
            string[] w = raw.Trim().Split(' ');
            switch (w[0])
            {
                case "refresh": AssetDatabase.Refresh(); break;
                case "play": if (w.Length > 1 && int.TryParse(w[1], out int room)) Play(room); break;
                case "stop": EditorApplication.isPlaying = false; break;
                // menu Shift Happens/Validate and Solve Levels
                case "menu": EditorApplication.ExecuteMenuItem(raw.Trim().Substring(5)); break;
                case "open": EditorSceneManager.OpenScene(raw.Trim().Substring(5), OpenSceneMode.Single); break;
            }
        }
    }

    // Reads and deletes a command file. Null when there is none, or when it is
    // still being written; the next poll picks it up.
    private static string[] TakeCommands(string file)
    {
        if (!File.Exists(file)) return null;
        try
        {
            string[] lines = File.ReadAllLines(file);
            File.Delete(file);
            return lines;
        }
        catch (IOException)
        {
            return null;
        }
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

        private InputSettings.EditorInputBehaviorInPlayMode focusBefore;
        private InputSettings.BackgroundBehavior backgroundBefore;
        private bool backgroundRunBefore;

        private void OnEnable()
        {
            File.WriteAllText(LogFile, "");
            Application.logMessageReceived += Console;
            // Keys fed by the remote reach the game whichever window has the focus.
            focusBefore = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            // The run goes on while another window has the focus.
            backgroundRunBefore = Application.runInBackground;
            Application.runInBackground = true;
            backgroundBefore = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            StartCoroutine(RemoteGame());
        }

        private void OnDisable()
        {
            Application.logMessageReceived -= Console;
            InputSystem.settings.editorInputBehaviorInPlayMode = focusBefore;
            InputSystem.settings.backgroundBehavior = backgroundBefore;
            Application.runInBackground = backgroundRunBefore;
            Time.timeScale = 1f;
        }

        // Older builds showed the main menu as a panel inside Persistent. It is a
        // scene of its own now (see Start), but a panel left over would still
        // sit on top of the picture.
        private void HideMainMenu()
        {
            foreach (var menu in FindObjectsByType<MainMenuButtons>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (menu.mainMenuPanel != null) menu.mainMenuPanel.SetActive(false);
        }

        // Commands from Temp/remote/game.txt, one at a time.
        private IEnumerator RemoteGame()
        {
            string file = $"{RemoteDir}/game.txt", state = $"{RemoteDir}/game_status.txt";
            File.WriteAllText(state, "idle");
            while (true)
            {
                string[] lines = TakeCommands(file);
                if (lines == null) { yield return null; continue; }
                File.WriteAllText(state, "busy");
                string last = "";
                foreach (string raw in lines)
                {
                    string[] w = raw.Trim().Split(' ');
                    if (w[0].Length == 0) continue;
                    last = raw.Trim();
                    switch (w[0])
                    {
                        case "hold":
                            SetKeys(w[1].Split('+').Select(k => KeyOf(k, true)).ToArray()); // hold U+L 0.5
                            yield return new WaitForSecondsRealtime(float.Parse(w[2], System.Globalization.CultureInfo.InvariantCulture));
                            SetKeys();
                            break;
                        case "tap":
                            yield return Tap(KeyOf(w[1]));
                            break;
                        case "keys":
                            foreach (char c in w[1])
                            {
                                yield return Step(c);
                                yield return new WaitForSeconds(0.4f); // let the step's animation end
                            }
                            break;
                        case "step": // step K NAME: the solution up to step K, then a row of shots of step K itself
                        {
                            string moves = PuzzleSolver.Solve(new PuzzleEngine(puzzle.Level)).solution;
                            int upTo = Mathf.Min(int.Parse(w[1]), moves.Length - 1);
                            yield return Tap(Key.R);
                            yield return new WaitForSeconds(0.5f);
                            for (int n = 0; n < upTo; n++)
                            {
                                yield return Step(moves[n]);
                                yield return new WaitForSeconds(0.4f);
                            }
                            yield return new WaitForSeconds(0.4f);
                            yield return Tap(KeyOf(moves[upTo].ToString()));
                            for (int n = 0; n < 8; n++)
                            {
                                yield return Shot($"{w[2]}_{n}");
                                yield return new WaitForSeconds(0.07f);
                            }
                            break;
                        }
                        case "wait":
                            yield return new WaitForSecondsRealtime(float.Parse(w[1], System.Globalization.CultureInfo.InvariantCulture));
                            break;
                        case "shot":
                            ScreenCapture.CaptureScreenshot($"{RemoteDir}/{w[1]}.png");
                            yield return new WaitForEndOfFrame();
                            yield return new WaitForSecondsRealtime(0.3f);
                            break;
                        case "solve":
                            yield return Solve(w.Length > 1 ? w[1] : "solve");
                            break;
                        case "burst": // burst NAME COUNT SECONDS_BETWEEN
                            for (int n = 0; n < int.Parse(w[2]); n++)
                            {
                                yield return Shot($"{w[1]}_{n}");
                                yield return new WaitForSecondsRealtime(float.Parse(w[3], System.Globalization.CultureInfo.InvariantCulture));
                            }
                            break;
                        case "set": // set FIELD VALUE: a float or bool field of the room view, for this run only
                            var field = typeof(RoomPuzzleView).GetField(w[1], BindingFlags.NonPublic | BindingFlags.Instance);
                            if (field == null) Debug.LogWarning($"Puzzle room test: the view has no field {w[1]}.");
                            else if (field.FieldType == typeof(bool)) field.SetValue(view, bool.Parse(w[2]));
                            else field.SetValue(view, float.Parse(w[2], System.Globalization.CultureInfo.InvariantCulture));
                            break;
                        case "dump":
                            File.WriteAllText($"{RemoteDir}/dump.txt", string.Join("\n",
                                view.GetComponentsInChildren<Transform>(true)
                                    .Where(t => t.name.StartsWith(w.Length > 1 ? w[1] : "Switch") )
                                    .Select(t => $"{t.name} active {t.gameObject.activeInHierarchy} parent {t.parent.name} at {t.position:F2} forward {t.forward:F2}")));
                            break;
                        case "pick": // pick X Y: every renderer in the scene whose bounds cover that screen point (0..1 from the top left), with its path
                        {
                            float px = float.Parse(w[1], System.Globalization.CultureInfo.InvariantCulture) * Screen.width;
                            float py = (1f - float.Parse(w[2], System.Globalization.CultureInfo.InvariantCulture)) * Screen.height;
                            var cam = Camera.main; var hits = new List<string>();
                            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                            {
                                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                                var b = r.bounds; Vector3 c = b.center, e = b.extents; float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; bool front = false;
                                for (int k = 0; k < 8; k++)
                                {
                                    var sp = cam.WorldToScreenPoint(c + Vector3.Scale(e, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
                                    if (sp.z > 0) front = true; x0 = Mathf.Min(x0, sp.x); x1 = Mathf.Max(x1, sp.x); y0 = Mathf.Min(y0, sp.y); y1 = Mathf.Max(y1, sp.y);
                                }
                                if (!front || px < x0 || px > x1 || py < y0 || py > y1) continue;
                                string path = r.name; for (var t = r.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
                                hits.Add($"{(x1 - x0) * (y1 - y0) / (Screen.width * Screen.height):F4} {path} size {b.size:F2} at {b.center:F2}");
                            }
                            hits.Sort();
                            File.WriteAllText($"{RemoteDir}/pick.txt", string.Join("\n", hits));
                            break;
                        }
                        case "floors": // floors: per cell, how far the highest surface below (any collider) is from the grid's floor
                        {
                            // The room models carry no colliders: give every mesh outside the puzzle one for the measurement.
                            var temp = new List<MeshCollider>();
                            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                                if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null && !mf.transform.IsChildOf(view.transform) && !mf.transform.IsChildOf(player.transform))
                                    temp.Add(mf.gameObject.AddComponent<MeshCollider>());
                            Physics.SyncTransforms();
                            var sb = new System.Text.StringBuilder();
                            for (int r = 0; r < LevelData.Rows; r++)
                            {
                                for (int c = 0; c < LevelData.Cols; c++)
                                {
                                    Vector3 g = view.GridToWorld(r, c);
                                    var hits = Physics.RaycastAll(g + Vector3.up * 3f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore);
                                    float best = float.NaN; string name = "-";
                                    foreach (var h in hits) { if (h.collider.transform.IsChildOf(player.transform)) continue; if (float.IsNaN(best) || h.point.y > best) { best = h.point.y; name = h.collider.name; } }
                                    sb.Append(float.IsNaN(best) ? "   ---" : (best - g.y).ToString("+0.00;-0.00", System.Globalization.CultureInfo.InvariantCulture).PadLeft(6));
                                }
                                sb.AppendLine();
                            }
                            sb.AppendLine($"player y - grid y: {(player.transform.position.y - view.GridToWorld(0, 0).y).ToString(System.Globalization.CultureInfo.InvariantCulture)}");
                            foreach (var mc in temp) Object.Destroy(mc);
                            File.WriteAllText($"{RemoteDir}/floors.txt", sb.ToString());
                            break;
                        }
                        case "clearance": Clearance(); break;
                        case "kids": // kids NAME: every renderer under the object NAME, where it is on the grid and on screen
                        {
                            var tops = view.GetComponentsInChildren<Transform>(true).Where(t => t.name == raw.Trim().Substring(5)).ToList();
                            var top = tops.FirstOrDefault();
                            File.WriteAllText($"{RemoteDir}/kids.txt", top == null ? "none" : $"found {tops.Count}, first activeSelf {top.gameObject.activeSelf} inHierarchy {top.gameObject.activeInHierarchy} parent {top.parent.name} parent active {top.parent.gameObject.activeInHierarchy}\n" + string.Join("\n",
                                top.GetComponentsInChildren<Renderer>(true).Select(x =>
                                {
                                    Vector3 vp = Camera.main.WorldToViewportPoint(x.bounds.center);
                                    return $"{x.name} self {x.gameObject.activeSelf} enabled {x.enabled} grid {view.WorldToGrid(x.bounds.center):F2} y {x.bounds.center.y:F2} size {x.bounds.size:F2} on {x.enabled && x.gameObject.activeInHierarchy} screen {vp.x:F3},{1f - vp.y:F3} mat {x.sharedMaterial?.name} q {x.sharedMaterial?.renderQueue}";
                                })));
                            break;
                        }
                        case "cells": // where every cell's middle is on screen, 0..1 from the top left
                        {
                            var sb = new System.Text.StringBuilder();
                            for (int r = 0; r < LevelData.Rows; r++)
                                for (int c = 0; c < LevelData.Cols; c++)
                                {
                                    Vector3 vp = Camera.main.WorldToViewportPoint(view.GridToWorld(r, c));
                                    sb.AppendLine($"{r} {c} {vp.x.ToString(System.Globalization.CultureInfo.InvariantCulture)} {(1f - vp.y).ToString(System.Globalization.CultureInfo.InvariantCulture)}");
                                }
                            File.WriteAllText($"{RemoteDir}/cells.txt", sb.ToString());
                            break;
                        }
                        case "tree": // tree PREFIX: every renderer under objects whose name starts with PREFIX, with its material
                            File.WriteAllText($"{RemoteDir}/tree.txt", string.Join("\n",
                                view.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith(w[1]))
                                    .SelectMany(t => t.GetComponentsInChildren<Renderer>(true))
                                    .Select(x => $"{x.transform.parent?.parent?.name}/{x.transform.parent?.name}/{x.name} active {x.gameObject.activeInHierarchy} mat {string.Join(",", x.sharedMaterials.Select(m => m == null ? "-" : m.name + ":" + m.shader.name + (m.HasProperty("_BaseColor") ? " " + m.GetColor("_BaseColor") : "")))} size {x.bounds.size:F2}")));
                            break;
                        case "place": // place R C YAW: shows her on a cell, facing YAW degrees, without playing a step
                        {
                            var st = puzzle.Session.Current.Clone();
                            st.player = new Cell(int.Parse(w[1]), int.Parse(w[2]));
                            ((IPuzzleView)view).ShowInstant(st);
                            if (w.Length > 3) player.transform.rotation = Quaternion.Euler(0f, float.Parse(w[3]), 0f);
                            yield return new WaitForSeconds(0.3f);
                            Vector3 vp = Camera.main.WorldToViewportPoint(player.transform.position + Vector3.up);
                            File.WriteAllText($"{RemoteDir}/place.txt", $"{vp.x:F3} {1f - vp.y:F3}");
                            break;
                        }
                        case "fast": Time.timeScale = 4f; break;
                        case "normal": Time.timeScale = 1f; break;
                    }
                }
                var kb = Keyboard.current;
                File.WriteAllText(state, $"idle {last} | keyboard {(kb == null ? "none" : kb.enabled.ToString())} focused {Application.isFocused}");
            }
        }

        // Plays the room's solution from its start, step by step, and takes a
        // picture the first few times a switch outline or a sliding line shows.
        // Stands a copy of her collider in the middle of every free cell and
        // lists what it touches: walls, furniture in the next cell, props. The
        // room's models mostly have no colliders, so each mesh gets one for the
        // length of the check. "at 0.50" = already hit by a body half as wide.
        private void Clearance()
        {
            var body = player.GetComponent<CharacterController>();
            float scale = player.transform.lossyScale.x;
            float radius = body.radius * scale, height = body.height * scale;
            var added = new List<MeshCollider>();
            foreach (var root in loader.CurrentChapter.gameObject.scene.GetRootGameObjects())
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(false))
                {
                    var shown = filter.GetComponent<MeshRenderer>();
                    if (shown == null || !shown.enabled || filter.sharedMesh == null) continue;
                    if (filter.GetComponent<Collider>() != null || filter.transform.IsChildOf(player.transform)) continue;
                    if (shown.sharedMaterial != null && shown.sharedMaterial.shader.name.StartsWith("Sprites")) continue;
                    var made = filter.gameObject.AddComponent<MeshCollider>();
                    made.sharedMesh = filter.sharedMesh;
                    added.Add(made);
                }
            Physics.SyncTransforms();

            var sb = new System.Text.StringBuilder();
            float feet = player.transform.position.y;
            var skin = player.GetComponentInChildren<SkinnedMeshRenderer>();
            sb.AppendLine($"collider radius {radius:F2} height {height:F2}, cell {Vector3.Distance(view.GridToWorld(0, 0), view.GridToWorld(0, 1)):F2}, " +
                          $"her mesh {(skin != null ? skin.bounds.size.ToString("F2") : "?")}, she stands at grid {view.WorldToGrid(player.transform.position):F2}");
            LevelData level = puzzle.Level;
            PuzzleState now = puzzle.Session.Current;
            float half = Vector3.Distance(view.GridToWorld(0, 0), view.GridToWorld(0, 1)) * 0.5f;
            // Free cells: how wide a body fits in the middle before it touches
            // something, in 0.02 steps up to half a cell.
            for (int r = 0; r < LevelData.Rows; r++)
                for (int c = 0; c < LevelData.Cols; c++)
                {
                    if (level.TerrainAt(new Cell(r, c)) == '#') continue;
                    // A cell with an object on it is checked as if the object had
                    // moved away, which it can: its own model is left out.
                    int o = now.occ[r * LevelData.Cols + c];
                    string own = o >= 0 ? level.objects[o].id + " (" : null;
                    Vector3 at = view.GridToWorld(r, c);
                    at.y = feet;
                    string who = null; float fits = half;
                    for (float rad = 0.04f; rad <= half; rad += 0.02f)
                    {
                        var hits = Physics.OverlapCapsule(at + Vector3.up * (0.3f + rad), at + Vector3.up * Mathf.Max(0.35f + rad, height - rad),
                                                          rad, ~0, QueryTriggerInteraction.Ignore);
                        var hit = hits.FirstOrDefault(h => !h.transform.IsChildOf(player.transform) &&
                            (own == null || !h.GetComponentsInParent<Transform>(true).Any(t => t.name.StartsWith(own))));
                        if (hit == null) continue;
                        fits = rad; who = hit.transform.parent != null ? $"{hit.transform.parent.name}/{hit.name}" : hit.name;
                        break;
                    }
                    sb.AppendLine($"cell {r},{c} fits {fits:F2} {(who ?? "-")}{(own != null ? " (object cell)" : "")}");
                }
            // Objects on the grid: how far their model reaches past their own cell.
            var objects = view.transform.GetComponentsInChildren<Renderer>(false)
                .Where(x => x.enabled && !(x.sharedMaterial != null && x.sharedMaterial.shader.name.StartsWith("Sprites")))
                .GroupBy(x => x.transform.parent == view.transform ? x.transform : x.transform.parent);
            foreach (var g in objects)
            {
                Bounds bb = g.First().bounds;
                foreach (var x in g) bb.Encapsulate(x.bounds);
                Vector2 cell = view.WorldToGrid(bb.center);
                Vector3 mid = view.GridToWorld(Mathf.Round(cell.x), Mathf.Round(cell.y));
                float over = Mathf.Max(Mathf.Abs(bb.min.x - mid.x), Mathf.Abs(bb.max.x - mid.x), Mathf.Abs(bb.min.z - mid.z), Mathf.Abs(bb.max.z - mid.z)) - half;
                sb.AppendLine($"object {g.Key.name} cell {Mathf.Round(cell.x)},{Mathf.Round(cell.y)} off-centre {Vector2.Distance(cell, new Vector2(Mathf.Round(cell.x), Mathf.Round(cell.y))):F2} reach-past-cell {over:F2}");
            }
            foreach (var made in added) Destroy(made);
            File.WriteAllText($"{RemoteDir}/clearance.txt", sb.ToString());
        }

        private IEnumerator Solve(string name)
        {
            var solved = PuzzleSolver.Solve(new PuzzleEngine(puzzle.Level));
            // A restart is dropped while a step still animates (a walk-in key
            // held a little too long): keep pressing R until the room is back
            // at its start.
            string start = puzzle.Session.engine.Initial().Signature();
            for (int attempt = 0; attempt < 10 && puzzle.Session.Current.Signature() != start; attempt++)
            {
                yield return new WaitForSeconds(0.3f);
                yield return Tap(Key.R);
            }
            yield return new WaitForSeconds(0.4f);
            int previews = 0, slides = 0, sheetsOff = 0;
            foreach (char c in solved.solution)
            {
                // A tap can be dropped while the previous step still animates:
                // wait for the state to change, and tap again if it did not.
                var before = puzzle.Session.Current;
                for (int attempt = 0; attempt < 4 && puzzle.Session.Current == before; attempt++)
                {
                    yield return Tap(KeyOf(c.ToString()));
                    float giveUp = Time.time + 0.5f;
                    while (puzzle.Session.Current == before && Time.time < giveUp) yield return null;
                }
                if (puzzle.Session.Current == before) Debug.LogWarning($"Puzzle room test: step '{c}' did not happen.");
                // A sheet came off in this step: a few shots of it in the air.
                if (puzzle.Session.Current.covered.Count < before.covered.Count)
                {
                    yield return new WaitForSeconds(Mathf.Max(0f, 0.3f));
                    for (int n = 0; n < 5; n++)
                    {
                        yield return Shot($"{name}_sheet{sheetsOff}_{n}");
                        yield return new WaitForSeconds(0.08f);
                    }
                    sheetsOff++;
                }
                yield return new WaitForSeconds(0.12f);
                if (slides < 3 && Lit("Line glow")) yield return Shot($"{name}_shift{slides++}");
                yield return new WaitForSeconds(0.3f);
                if (previews < 3 && Lit("Preview ")) yield return Shot($"{name}_pre{previews++}");
            }
        }

        // One key of the puzzle, pressed again if the game was still busy with
        // the step before and dropped it.
        private IEnumerator Step(char c)
        {
            var before = puzzle.Session.Current;
            for (int attempt = 0; attempt < 4 && puzzle.Session.Current == before; attempt++)
            {
                yield return Tap(KeyOf(c.ToString()));
                float giveUp = Time.time + 0.5f;
                while (puzzle.Session.Current == before && Time.time < giveUp) yield return null;
            }
        }

        private bool Lit(string prefix) =>
            view.GetComponentsInChildren<Transform>(false).Any(t => t.name.StartsWith(prefix));

        private static IEnumerator Shot(string name)
        {
            ScreenCapture.CaptureScreenshot($"{RemoteDir}/{name}.png");
            yield return new WaitForEndOfFrame();
        }

        private static IEnumerator Tap(Key key)
        {
            SetKeys(key);
            yield return null;
            yield return null;
            SetKeys();
            yield return null;
        }

        private static void SetKeys(params Key[] keys)
        {
            if (Keyboard.current == null) return;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
        }

        // Puzzle letters as in the solutions (U D L R P Q Z) or a key name.
        // Walking in the hallway (hold) needs WASD, the only keys it listens
        // to; puzzle steps use the arrows.
        private static Key KeyOf(string name) => KeyOf(name, false);

        private static Key KeyOf(string name, bool hallway)
        {
            switch (name.ToUpperInvariant())
            {
                case "U": return hallway ? Key.W : Key.UpArrow;
                case "D": return hallway ? Key.S : Key.DownArrow;
                case "L": return hallway ? Key.A : Key.LeftArrow;
                case "R": return hallway ? Key.D : Key.RightArrow;
                case "P": return Key.Space;
                case "Q": return Key.Q;
                case "Z": return Key.Z;
                case "RESTART": return Key.R;
            }
            return System.Enum.TryParse(name, true, out Key k) ? k : Key.None;
        }

        private void Console(string message, string stack, LogType type) =>
            File.AppendAllText(LogFile, $"{Time.time:0.00} {type}: {message}\n");

        private IEnumerator Start()
        {
            HideMainMenu();
            while (loader.CurrentChapter == null) yield return null;
            HideMainMenu();
            // The game waits on its menu scene until Start is pressed there.
            while (loader.IsLoading) yield return null;
            loader.StartGame();
            while (loader.IsLoading) yield return null;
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

            // At the end of the hallway: a step outside the entry trigger, on
            // the side away from the start cell. The trigger is a thin slab
            // across the way in, so its thin side tells which way she walks
            // through it: along the rows (a door below or above the grid) or
            // along the columns (a door at the side, as in the Office).
            // Where the trigger is in line with the start cell she starts in
            // line with it too.
            Collider gate = entry.GetComponent<Collider>();
            Vector2 trigger = view.WorldToGrid(gate.bounds.center);
            Vector2 start = new Vector2(puzzle.Level.player.r, puzzle.Level.player.c);
            bool alongRows = gate.bounds.size.z <= gate.bounds.size.x; // rows run along world z
            Vector2 spot;
            if (alongRows)
                spot = new Vector2(trigger.x + (trigger.x >= start.x ? 1.3f : -1.3f),
                                   Mathf.Abs(trigger.y - start.y) <= 0.5f ? start.y : trigger.y);
            else
                spot = new Vector2(Mathf.Abs(trigger.x - start.x) <= 0.5f ? start.x : trigger.x,
                                   trigger.y + (trigger.y >= start.y ? 1.3f : -1.3f));

            // The hallways have walls now, and the straight line out from the
            // trigger can lie inside one. Look round the trigger, nearest to
            // straight out first, for a spot with room to stand and a clear
            // line to the trigger.
            Vector2 outward = (spot - trigger).normalized;
            Vector3 gate3 = view.GridToWorld(trigger.x, trigger.y) + Vector3.up * 0.9f;
            foreach (float turn in new[] { 0f, 15f, -15f, 30f, -30f, 45f, -45f, 60f, -60f, 75f, -75f, 90f, -90f })
            {
                float rad = turn * Mathf.Deg2Rad;
                var dir = new Vector2(outward.x * Mathf.Cos(rad) - outward.y * Mathf.Sin(rad),
                                      outward.x * Mathf.Sin(rad) + outward.y * Mathf.Cos(rad));
                Vector2 candidate = trigger + dir * 1.3f;
                if (turn == 0f) candidate = spot;
                Vector3 at3 = view.GridToWorld(candidate.x, candidate.y) + Vector3.up * 0.9f;
                bool blocked = Physics.CheckSphere(at3, 0.45f, ~0, QueryTriggerInteraction.Ignore) ||
                               Physics.Linecast(at3, gate3, ~0, QueryTriggerInteraction.Ignore);
                if (blocked) continue;
                spot = candidate;
                break;
            }

            var body = player.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;
            player.transform.position = view.GridToWorld(spot.x, spot.y);
            Vector3 toRoom = view.GridToWorld(start.x, start.y) - player.transform.position;
            toRoom.y = 0f;
            if (toRoom.sqrMagnitude > 0.0001f) player.transform.rotation = Quaternion.LookRotation(toRoom);
            if (body != null) body.enabled = true;
            player.EnterHallwayMode();
            Debug.Log($"Puzzle room test: she stands at grid {spot}, entry trigger at {trigger}, start cell {start}.");
        }

        // Four lines a second while something changes.
        private void Update()
        {
            // F7 runs the game four times faster and back, to get through a
            // solution played with F8 without waiting for it.
#if ENABLE_INPUT_SYSTEM
            bool fast = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f7Key.wasPressedThisFrame;
#else
            bool fast = Input.GetKeyDown(KeyCode.F7);
#endif
            if (fast) Time.timeScale = Time.timeScale > 1.5f ? 1f : 4f;

            if (view == null || player == null || Time.time < nextLine) return;
            nextLine = Time.time + 0.25f;
            Vector2 at = view.WorldToGrid(player.transform.position);
            string cell = puzzle.Session != null ? $"{puzzle.Session.Current.player.r},{puzzle.Session.Current.player.c}" : "-";
            // Where she is on screen, 0..1 from the bottom left: a camera that
            // has lost her shows it at once.
            var cam = Camera.main;
            Vector3 vp = cam != null ? cam.WorldToViewportPoint(player.transform.position) : Vector3.zero;
            string line = $"mode {player.CurrentMode} grid {at.x:0.00},{at.y:0.00} cell {cell} keys {(puzzle.InputEnabled ? "on" : "off")} screen {vp.x:0.00},{vp.y:0.00}";
            if (line == lastLine) return;
            lastLine = line;
            File.AppendAllText(LogFile, $"{Time.time:0.00} {line}\n");
        }
    }
}
#endif
