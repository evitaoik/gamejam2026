using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ShiftHappens.Puzzles;

/*
 * Editor menu items that put a puzzle room into a Chapter.
 *
 *   Shift Happens > Create or Update Puzzle Art Set
 *       Makes PuzzleArtSet.asset and fills it with the models the team has
 *       made so far. Kinds without a model get an empty line, so it is obvious
 *       what is still missing. Running it again only adds what is not there;
 *       anything edited by hand is left alone.
 *
 *   Shift Happens > Add Puzzle To Selected Chapter
 *       Select the Chapter root (or anything inside it) in an open Chapter
 *       scene and run it. Creates a "Puzzle" object in the Chapter's puzzle
 *       section with PuzzleController, RoomPuzzleView, PuzzleGridGizmo and
 *       ChapterPuzzleBridge, all wired up. The level is chosen from the
 *       Chapter's index (Chapter 1 -> L1).
 *
 *   Shift Happens > Find Furniture In Room Models
 *       Opens every Chapter scene that has a puzzle, looks at the room model
 *       from above and writes down on which grid cells it has furniture. The
 *       puzzle view then leaves out a plain obstacle (drawer, crate, easel,
 *       canvas, chair, lamp) that stands on such a cell, so the room's own
 *       desk or shelf is seen instead of a second one inside it. Run it again
 *       whenever a room model changes.
 *
 *   Shift Happens > Log Trigger Cells Of Selected Chapter
 *       Prints where the Chapter's triggers and its exit point are, measured
 *       in cells of the puzzle grid. Handy when choosing the start cell or the
 *       exit cell of a level: the start should be next to the trigger she
 *       enters through, the exit next to the one that starts the hallway.
 *
 * This file lives here and not in the puzzle package's own Editor folder
 * because it needs both the puzzle types and the game's Chapter type, and
 * only the default editor assembly can see both.
 */
public static class PuzzleChapterSetupMenu
{
    private const string CatalogPath = "Assets/ShiftHappens/Puzzles/LevelCatalog.asset";
    private const string ArtSetPath = "Assets/ShiftHappens/Puzzles/PuzzleArtSet.asset";

    // Same numbers as PrototypeSceneBuilder: the room models are built on a
    // 12 x 6 grid of 1.6 m cells, and Unity's FBX import mirrors X, hence the
    // half turn. Cell (0,0) is the back-left cell as the player sees the room.
    private const float CellSize = 1.6f;
    private static readonly Vector3 Cell00 = new Vector3(8.8f, 0f, -4.0f);

    // key, model path, footprint (cells), max height (cells, 0 = free).
    // A null path is a reminder line: the kind exists in the levels but has
    // no model yet and is drawn as a cube.
    private static readonly (string key, string path, float footprint, float maxHeight)[] KnownArt =
    {
        (ObjectKinds.Canvas,    "Assets/Art/Models/Level Assets/canvas.fbx",  0.80f, 1.10f),
        (ObjectKinds.Painting,  "Assets/Art/Ladder Assets/korniza.fbx", 0.70f, 0.90f),
        (ObjectKinds.Frame,     "Assets/Art/Ladder Assets/korniza.fbx", 0.80f, 1.00f),
        (ObjectKinds.Furniture, "Assets/Art/Ladder Assets/chair.fbx",   0.75f, 1.00f),
        (ObjectKinds.Item,      "Assets/Art/Ladder Assets/book1.fbx",   0.45f, 0.40f),
        (ObjectKinds.Memory,    "Assets/Art/Models/Interactables/sketchpad.fbx", 0.60f, 0.45f),
        (ObjectKinds.Person,    "Assets/Art/Models/npc_ladder.fbx",     0.55f, 1.10f),
        (ObjectKinds.Easel,     "Assets/Art/Models/Level Assets/easel.fbx", 0.80f, 1.20f),
        (ObjectKinds.Drawer,    "Assets/Art/Models/Level Assets/drawers.fbx", 0.80f, 0f),
        (ObjectKinds.Lamp,      "Assets/Art/Models/Level Assets/Floorlamp1.fbx", 0.60f, 0f),
        (ObjectKinds.Crate,     "Assets/Art/Models/Level Assets/crate.fbx", 0.80f, 0f),
        (ObjectKinds.Follower,  null, 0.60f, 0f),
    };

    // Makes the art set if it is missing and adds a line for every kind in
    // KnownArt that it does not have yet. Lines that exist are never touched,
    // so models and numbers set by hand in the Inspector survive a re-run.
    [MenuItem("Shift Happens/Create or Update Puzzle Art Set")]
    public static PuzzleArtSet CreateOrUpdateArtSet()
    {
        var set = AssetDatabase.LoadAssetAtPath<PuzzleArtSet>(ArtSetPath);
        if (set == null)
        {
            set = ScriptableObject.CreateInstance<PuzzleArtSet>();
            AssetDatabase.CreateAsset(set, ArtSetPath);
        }

        var present = new HashSet<string>();
        foreach (var e in set.entries) present.Add(e.key);

        int added = 0, missing = 0;
        foreach (var known in KnownArt)
        {
            if (present.Contains(known.key)) continue;

            GameObject model = null;
            if (known.path != null)
            {
                model = AssetDatabase.LoadAssetAtPath<GameObject>(known.path);
                if (model == null) Debug.LogWarning($"Puzzle Art Set: model not found at {known.path}");
            }
            if (model == null) missing++;

            set.entries.Add(new PuzzleArtSet.Entry
            {
                key = known.key,
                model = model,
                footprint = known.footprint,
                maxHeight = known.maxHeight,
            });
            added++;
        }

        int clipsFound = FillClips(set);

        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
        Debug.Log($"Puzzle Art Set: {added} line(s) added, {missing} of them still without a model, " +
                  $"{clipsFound} clip(s) filled in. {ArtSetPath}", set);
        return set;
    }

    // Fills the empty clip slots of every entry from the clips inside its
    // model's file, matched by name: "idle", "left", "right", "done", "walk".
    // The artists name them like npc_chair1_left, so no setup is needed when
    // a model arrives. A file with an idle and a walk but no side steps is
    // something that walks on its own (the cat) and gets idle, walk and done.
    // Only files made for the rooms count: those with a left and a right
    // clip (the seated NPCs) or a "done" clip (the door guard). The ladder NPC
    // has an idle too, but it is a pose on the ladder and looks wrong in a
    // room. Slots that already hold a clip are left alone.
    private static int FillClips(PuzzleArtSet set)
    {
        int found = 0;
        foreach (var entry in set.entries)
        {
            if (entry.model == null) continue;
            string path = AssetDatabase.GetAssetPath(entry.model);
            if (string.IsNullOrEmpty(path)) continue;

            AnimationClip idle = null, left = null, right = null, done = null, walk = null;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(asset is AnimationClip clip) || clip.name.StartsWith("__preview__")) continue;
                string n = clip.name.ToLowerInvariant();
                if (n.Contains("idle")) idle = clip;
                else if (n.Contains("left")) left = clip;
                else if (n.Contains("right")) right = clip;
                else if (n.Contains("done")) done = clip;
                else if (n.Contains("walk")) walk = clip;
            }
            bool sideSteps = left != null && right != null;
            // Something that walks on its own (the cat): an idle and a walk, no side steps.
            if (!sideSteps && idle != null && walk != null)
            {
                if (entry.idle == null) { entry.idle = idle; found++; }
                if (entry.walk == null) { entry.walk = walk; found++; }
                if (entry.done == null && done != null) { entry.done = done; found++; }
                continue;
            }
            if (!sideSteps && done == null) continue;

            if (entry.idle == null && idle != null) { entry.idle = idle; found++; }
            if (sideSteps && entry.leanLeft == null) { entry.leanLeft = left; found++; }
            if (sideSteps && entry.leanRight == null) { entry.leanRight = right; found++; }
            if (done != null && entry.done == null) { entry.done = done; found++; }
        }
        return found;
    }

    // Puts a Puzzle object (view, controller, gizmo, bridge) into the open
    // Chapter, fitted on its room model and wired to the Chapter. Safe to
    // run again: a Chapter that already has a puzzle is left as it is.
    [MenuItem("Shift Happens/Add Puzzle To Selected Chapter")]
    public static void AddPuzzleToSelectedChapter()
    {
        Chapter chapter = FindChapter();
        if (chapter == null)
        {
            EditorUtility.DisplayDialog("Add Puzzle To Chapter",
                "Open a Chapter scene and select its Chapter root (or any object inside it) first.", "OK");
            return;
        }

        // One puzzle per Chapter. Running the menu twice selects the one that is there.
        var existing = chapter.GetComponentInChildren<ChapterPuzzleBridge>(true);
        if (existing != null)
        {
            Selection.activeGameObject = existing.gameObject;
            Debug.Log($"Chapter {chapter.ChapterIndex} already has a puzzle. It is selected now.", existing);
            return;
        }

        var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
        if (catalog == null)
        {
            EditorUtility.DisplayDialog("Add Puzzle To Chapter",
                "LevelCatalog.asset is missing. Run  Shift Happens > Create or Update Level Catalog  first.", "OK");
            return;
        }
        var art = CreateOrUpdateArtSet();

        int levelIndex = catalog.IndexOf("L" + chapter.ChapterIndex);
        if (levelIndex < 0)
        {
            Debug.LogWarning($"No level 'L{chapter.ChapterIndex}' in the catalog. Using the first one; " +
                             "change Level Index on the PuzzleController if that is wrong.", chapter);
            levelIndex = 0;
        }

        var puzzleObject = new GameObject("Puzzle");
        Undo.RegisterCreatedObjectUndo(puzzleObject, "Add Puzzle To Chapter");

        // Fit the grid onto the room model if the Chapter has one, then move the
        // object under the puzzle section without changing where it ended up.
        Transform room = FindRoomModel(chapter);
        Transform section = chapter.PuzzleSection != null ? chapter.PuzzleSection.transform : chapter.transform;
        puzzleObject.transform.SetParent(room != null ? room : section, false);
        puzzleObject.transform.localPosition = Cell00;
        puzzleObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        puzzleObject.transform.localScale = Vector3.one * CellSize;
        puzzleObject.transform.SetParent(section, true);

        var view = puzzleObject.AddComponent<RoomPuzzleView>();
        var controller = puzzleObject.AddComponent<PuzzleController>();
        puzzleObject.AddComponent<PuzzleGridGizmo>();
        var bridge = puzzleObject.AddComponent<ChapterPuzzleBridge>();

        var v = new SerializedObject(view);
        v.FindProperty("art").objectReferenceValue = art;
        v.FindProperty("drawFloor").boolValue = room == null; // no model, no floor: draw one
        // The room models already have furniture standing on the blocked cells.
        // A slab drawn on top of it only adds clutter, so the view marks those
        // cells itself only when there is no model to do it.
        v.FindProperty("drawBlockedCells").boolValue = room == null;
        v.ApplyModifiedPropertiesWithoutUndo();
        if (room != null) StoreFurnitureCells(view, room);

        var c = new SerializedObject(controller);
        c.FindProperty("catalog").objectReferenceValue = catalog;
        c.FindProperty("levelIndex").intValue = levelIndex;
        c.FindProperty("view").objectReferenceValue = view;
        c.ApplyModifiedPropertiesWithoutUndo();

        var b = new SerializedObject(bridge);
        b.FindProperty("chapter").objectReferenceValue = chapter;
        b.FindProperty("puzzle").objectReferenceValue = controller;
        b.FindProperty("view").objectReferenceValue = view;
        b.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(puzzleObject.scene);
        Selection.activeGameObject = puzzleObject;

        string where = room != null ? $"fitted on '{room.name}'" : "no room model found, placed at the puzzle section's origin";
        Debug.Log($"Puzzle added to Chapter {chapter.ChapterIndex}: level index {levelIndex}, {where}. " +
                  "Check the grid gizmo against the room and move the Puzzle object if it is off.", puzzleObject);
    }

    // Where Chapter_02's room model sits inside its puzzle section. Every
    // Chapter is built from the same prefab, so a room placed here lines up
    // with the hallway the same way level2 does.
    private static readonly Vector3 RoomInSection = new Vector3(62.5f, 9.96f, 10.68f);

    // For Chapters the level designers have not reached yet: drops the room
    // model level<N>.fbx into the puzzle section.
    [MenuItem("Shift Happens/Add Room Model To Selected Chapter")]
    public static void AddRoomModelToSelectedChapter()
    {
        Chapter chapter = FindChapter();
        if (chapter == null)
        {
            EditorUtility.DisplayDialog("Add Room Model",
                "Open a Chapter scene and select its Chapter root (or any object inside it) first.", "OK");
            return;
        }
        if (FindRoomModel(chapter) is Transform existing && existing.name.ToLowerInvariant() == "level" + chapter.ChapterIndex)
        {
            Selection.activeGameObject = existing.gameObject;
            Debug.Log($"Chapter {chapter.ChapterIndex} already has its room model. It is selected now.", existing);
            return;
        }

        string path = $"Assets/Art/Levels/level{chapter.ChapterIndex}.fbx";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (model == null)
        {
            EditorUtility.DisplayDialog("Add Room Model", $"There is no {path}.", "OK");
            return;
        }

        Transform section = chapter.PuzzleSection != null ? chapter.PuzzleSection.transform : chapter.transform;
        var room = (GameObject)PrefabUtility.InstantiatePrefab(model, section);
        Undo.RegisterCreatedObjectUndo(room, "Add Room Model");
        room.transform.localPosition = RoomInSection;
        room.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        room.transform.localScale = Vector3.one;

        EditorSceneManager.MarkSceneDirty(room.scene);
        Selection.activeGameObject = room;
        Debug.Log($"Room model {model.name} added to Chapter {chapter.ChapterIndex} where Chapter 2 has its room. " +
                  "Add Puzzle To Selected Chapter will now fit the grid onto it.", room);
    }

    // Re-reads every Chapter's room model and stores which cells its furniture
    // covers. Run it after an artist updates a room. It opens and saves each
    // Chapter scene in turn and then restores the scenes that were open.
    [MenuItem("Shift Happens/Find Furniture In Room Models")]
    public static void FindFurnitureInAllChapters()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var setup = EditorSceneManager.GetSceneManagerSetup();

        var report = new System.Text.StringBuilder("Furniture found in the room models:\n");
        foreach (string guid in AssetDatabase.FindAssets("Chapter_ t:Scene", new[] { "Assets/Scenes" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var view = Object.FindFirstObjectByType<RoomPuzzleView>(FindObjectsInactive.Include);
            var chapter = view != null ? view.GetComponentInParent<Chapter>(true) : null;
            Transform room = chapter != null ? FindRoomModel(chapter) : null;
            if (room == null) continue;

            report.AppendLine(StoreFurnitureCells(view, room));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
        Debug.Log(report.ToString());
    }

    // How the room model is read. A vertical ray goes down through a few points
    // of every cell; where it meets a surface between the two heights below the
    // point is above the floor, i.e. on a piece of furniture. A cell counts when
    // enough of its points are, so a chair leg or a cable on the floor does not
    // make a whole cell furniture. Heights are in cells (1 cell = 1.6 m).
    private const float FurnitureMinHeight = 0.15f;
    private const float FurnitureMaxHeight = 1.40f;
    private const int FurnitureMinPoints = 3;
    private static readonly Vector2[] SamplePoints =
    {
        new Vector2(0f, 0f),
        new Vector2(-0.28f, -0.28f), new Vector2(0.28f, -0.28f),
        new Vector2(-0.28f, 0.28f),  new Vector2(0.28f, 0.28f),
        new Vector2(0f, -0.3f), new Vector2(0f, 0.3f),
        new Vector2(-0.3f, 0f), new Vector2(0.3f, 0f),
    };

    // Measures the room model, stores the cells on the view and returns one
    // line per Chapter with a small map of what was found.
    private static string StoreFurnitureCells(RoomPuzzleView view, Transform room)
    {
        const int rows = LevelData.Rows, cols = LevelData.Cols;
        var hits = new int[rows * cols, SamplePoints.Length];

        // Every triangle of the model, moved into the grid's own space, so a
        // cell is the square around (column, -row) and up is +Y.
        Matrix4x4 toGrid = view.transform.worldToLocalMatrix;
        foreach (var filter in room.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = filter.sharedMesh;
            if (mesh == null || filter.transform.IsChildOf(view.transform)) continue;
            Matrix4x4 m = toGrid * filter.transform.localToWorldMatrix;
            Vector3[] vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i] = m.MultiplyPoint3x4(vertices[i]);
            int[] triangles = mesh.triangles;
            for (int t = 0; t < triangles.Length; t += 3)
                MarkTriangle(vertices[triangles[t]], vertices[triangles[t + 1]], vertices[triangles[t + 2]], hits);
        }

        var cells = new List<int>();
        for (int cell = 0; cell < rows * cols; cell++)
        {
            int points = 0;
            for (int p = 0; p < SamplePoints.Length; p++) if (hits[cell, p] > 0) points++;
            if (points >= FurnitureMinPoints) cells.Add(cell);
        }

        var v = new SerializedObject(view);
        var list = v.FindProperty("modelFurnitureCells");
        list.arraySize = cells.Count;
        for (int i = 0; i < cells.Count; i++) list.GetArrayElementAtIndex(i).intValue = cells[i];
        v.ApplyModifiedPropertiesWithoutUndo();

        // The map has one line per row: F = furniture in the model, . = free.
        var map = new System.Text.StringBuilder();
        for (int r = 0; r < rows; r++)
        {
            map.Append("    ");
            for (int c = 0; c < cols; c++) map.Append(cells.Contains(r * cols + c) ? 'F' : '.');
            map.Append('\n');
        }
        return $"  {view.gameObject.scene.name} ({room.name}): {cells.Count} cell(s)\n{map}";
    }

    // Records which sample points of which cells the triangle lies above the
    // floor at. Only the cells under the triangle's outline are looked at.
    private static void MarkTriangle(Vector3 a, Vector3 b, Vector3 c, int[,] hits)
    {
        float minY = Mathf.Min(a.y, b.y, c.y), maxY = Mathf.Max(a.y, b.y, c.y);
        if (maxY < FurnitureMinHeight || minY > FurnitureMaxHeight) return;

        // Cell (r, col) covers x in [col - 0.5, col + 0.5] and z in [-r - 0.5, -r + 0.5].
        int c0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x) + 0.5f));
        int c1 = Mathf.Min(LevelData.Cols - 1, Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) + 0.5f));
        int r0 = Mathf.Max(0, Mathf.FloorToInt(-Mathf.Max(a.z, b.z, c.z) + 0.5f));
        int r1 = Mathf.Min(LevelData.Rows - 1, Mathf.FloorToInt(-Mathf.Min(a.z, b.z, c.z) + 0.5f));

        for (int r = r0; r <= r1; r++)
        {
            for (int col = c0; col <= c1; col++)
            {
                for (int p = 0; p < SamplePoints.Length; p++)
                {
                    float x = col + SamplePoints[p].x, z = -r + SamplePoints[p].y;
                    if (HeightOnTriangle(a, b, c, x, z, out float y) &&
                        y >= FurnitureMinHeight && y <= FurnitureMaxHeight)
                        hits[r * LevelData.Cols + col, p]++;
                }
            }
        }
    }

    // Height of the triangle above the point (x, z), when the point lies under it.
    private static bool HeightOnTriangle(Vector3 a, Vector3 b, Vector3 c, float x, float z, out float y)
    {
        y = 0f;
        float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
        if (Mathf.Abs(d) < 1e-6f) return false; // seen edge-on from above: a wall face
        float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
        float w = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
        if (u < 0f || w < 0f || u + w > 1f) return false;
        y = u * a.y + w * b.y + (1f - u - w) * c.y;
        return true;
    }

    // Where the team's triggers sit, measured in cells of the puzzle grid. The
    // level file decides on which cell she starts; this shows which cell is
    // next to the hallway entrance, so the two can be kept together.
    [MenuItem("Shift Happens/Log Trigger Cells Of Selected Chapter")]
    public static void LogTriggerCells()
    {
        Chapter chapter = FindChapter();
        var view = chapter != null ? chapter.GetComponentInChildren<RoomPuzzleView>(true) : null;
        if (view == null)
        {
            EditorUtility.DisplayDialog("Trigger Cells",
                "Select a Chapter that already has a puzzle (Add Puzzle To Selected Chapter).", "OK");
            return;
        }

        var report = new System.Text.StringBuilder($"Chapter {chapter.ChapterIndex}, positions as (row, column) on the grid:\n");
        foreach (var trigger in chapter.GetComponentsInChildren<Collider>(true))
        {
            if (!trigger.isTrigger) continue;
            Vector3 local = view.transform.InverseTransformPoint(trigger.bounds.center);
            report.AppendLine($"  {trigger.name}: ({-local.z:0.0}, {local.x:0.0})");
        }
        if (chapter.ExitPoint != null)
        {
            Vector3 local = view.transform.InverseTransformPoint(chapter.ExitPoint.position);
            report.AppendLine($"  Exit_Point: ({-local.z:0.0}, {local.x:0.0})");
        }
        Debug.Log(report.ToString(), view);
    }

    // The selected object's Chapter, or the only Chapter in the open scenes.
    private static Chapter FindChapter()
    {
        var selected = Selection.activeGameObject;
        if (selected != null)
        {
            var chapter = selected.GetComponentInParent<Chapter>(true);
            if (chapter == null) chapter = selected.GetComponentInChildren<Chapter>(true);
            if (chapter != null) return chapter;
        }
        var all = Object.FindObjectsByType<Chapter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        return all.Length == 1 ? all[0] : null;
    }

    // Room models are named level0, level1, ... by the art team.
    private static Transform FindRoomModel(Chapter chapter)
    {
        string wanted = "level" + chapter.ChapterIndex;
        Transform anyLevel = null;
        // Usually the model sits inside the Chapter root, but in some scenes it
        // was dropped next to it, so every root of the scene is searched.
        foreach (var sceneRoot in chapter.gameObject.scene.GetRootGameObjects())
        {
            foreach (var t in sceneRoot.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n == wanted) return t;
                if (anyLevel == null && n.StartsWith("level") && n.Length <= 7) anyLevel = t;
            }
        }
        return anyLevel;
    }
}
