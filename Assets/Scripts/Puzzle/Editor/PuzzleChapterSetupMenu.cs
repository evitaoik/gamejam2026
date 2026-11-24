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
        (ObjectKinds.Canvas,    "Assets/Art/Ladder Assets/canvas.fbx",  0.80f, 1.10f),
        (ObjectKinds.Painting,  "Assets/Art/Ladder Assets/korniza.fbx", 0.70f, 0.90f),
        (ObjectKinds.Frame,     "Assets/Art/Ladder Assets/korniza.fbx", 0.80f, 1.00f),
        (ObjectKinds.Furniture, "Assets/Art/Ladder Assets/chair.fbx",   0.75f, 1.00f),
        (ObjectKinds.Item,      "Assets/Art/Ladder Assets/book1.fbx",   0.45f, 0.40f),
        (ObjectKinds.Memory,    "Assets/Art/Ladder Assets/paint1.fbx",  0.45f, 0.45f),
        (ObjectKinds.Person,    "Assets/Art/Models/npc_ladder.fbx",     0.55f, 1.10f),
        (ObjectKinds.Easel,     null, 0.80f, 0f),
        (ObjectKinds.Drawer,    null, 0.80f, 0f),
        (ObjectKinds.Lamp,      null, 0.60f, 0f),
        (ObjectKinds.Crate,     null, 0.80f, 0f),
        (ObjectKinds.Follower,  null, 0.60f, 0f),
    };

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

        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
        Debug.Log($"Puzzle Art Set: {added} line(s) added, {missing} of them still without a model. {ArtSetPath}", set);
        return set;
    }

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
        v.ApplyModifiedPropertiesWithoutUndo();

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
