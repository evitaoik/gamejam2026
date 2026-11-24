// -----------------------------------------------------------------------------
// PrototypeSceneBuilder.cs   (Editor only)
// Menu items so nobody has to wire the puzzle scenes by hand:
//
//   Shift Happens > Create or Update Level Catalog
//       Makes Assets/ShiftHappens/Puzzles/LevelCatalog.asset (or refreshes it)
//       with L0 ... L6 from Assets/Levels in play order, plus solutions.json.
//
//   Shift Happens > Create Puzzle Prototype Scene
//       Makes Assets/Scenes/PuzzlePrototype.unity: a camera, a light and a
//       "Puzzle" object with PuzzleController, DebugGridView (the cube view)
//       and PuzzleLevelSwitcher, all already connected. Open it and press Play.
//       The old flat test scene: one unit per cell, no room model.
//
//   Shift Happens > Create Prototype Scenes For All Levels
//   Shift Happens > Create Level 0 Prototype On Room Model
//       One scene per level in Assets/Scenes/PuzzleLevels, laid out to fit the
//       room models (1.6 m cells, see the notes above CellSize below). Levels
//       with a model get it under their "Room" object; the rest get an empty
//       Room object waiting for the art.
//
// Running a menu again replaces the scenes it made, so do not build anything
// by hand inside them; copy the Puzzle object into your own scene instead.
//
// It never touches the team's scenes (Persistent, Chapter_xx, MainMenu).
// -----------------------------------------------------------------------------
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftHappens.Puzzles.EditorTools
{
    public static class PrototypeSceneBuilder
    {
        private const string CatalogPath = "Assets/ShiftHappens/Puzzles/LevelCatalog.asset";
        private const string ScenePath = "Assets/Scenes/PuzzlePrototype.unity";
        // The order of the catalog is the order of the game. PuzzleController's
        // "Level Index" is a position in this list, not a level id.
        private static readonly string[] PlayOrder = { "L0", "L1", "L2", "L3", "L4", "L5", "L6" };

        [MenuItem("Shift Happens/Create or Update Level Catalog")]
        public static LevelCatalog CreateOrUpdateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<LevelCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            // Rebuilt from scratch every time instead of patched, so the catalog
            // can never drift from PlayOrder (a level dragged in twice, an old
            // file left behind...).
            catalog.levels.Clear();
            foreach (string id in PlayOrder)
            {
                string path = $"Assets/Levels/{id}.shiftlevel";
                var text = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                if (text == null)
                {
                    Debug.LogError($"Level file not found or not imported: {path}");
                    continue;
                }
                catalog.levels.Add(text);
            }
            catalog.solutions = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Levels/solutions.json");
            if (catalog.solutions == null)
                Debug.LogWarning("Assets/Levels/solutions.json not found. Hints (H) will not work.");

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"Level Catalog ready with {catalog.levels.Count} levels: {CatalogPath}", catalog);
            return catalog;
        }

        [MenuItem("Shift Happens/Create Puzzle Prototype Scene")]
        public static void CreatePrototypeScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Puzzle Prototype",
                    $"{ScenePath} already exists. Replace it?", "Replace", "Cancel"))
                return;

            CreateOrUpdateCatalog();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Load the catalog only now. Opening a new scene unloads unused assets,
            // so a reference taken before NewScene ends up empty in the saved scene.
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);

            var puzzle = new GameObject("Puzzle");
            var view = puzzle.AddComponent<DebugGridView>();
            var controller = puzzle.AddComponent<PuzzleController>();
            var switcher = puzzle.AddComponent<PuzzleLevelSwitcher>();

            // The fields are private [SerializeField]s, so they are set the way the
            // Inspector sets them, through SerializedObject. The property names
            // must match the field names in the scripts; rename one there and
            // FindProperty returns null here.
            var c = new SerializedObject(controller);
            c.FindProperty("catalog").objectReferenceValue = catalog;
            c.FindProperty("levelIndex").intValue = 0;
            c.FindProperty("view").objectReferenceValue = view;
            c.ApplyModifiedPropertiesWithoutUndo();

            var s = new SerializedObject(switcher);
            s.FindProperty("catalog").objectReferenceValue = catalog;
            s.FindProperty("startIndex").intValue = 0;
            s.ApplyModifiedPropertiesWithoutUndo();

            // The grid is 12 x 6 on the XZ plane, centred at (5.5, 0, -2.5).
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(5.5f, 10f, -11f);
                cam.transform.LookAt(new Vector3(5.5f, 0f, -2.5f));
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.12f, 0.11f, 0.14f);
                cam.fieldOfView = 50f;
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = puzzle;
            Debug.Log($"Puzzle prototype scene created: {ScenePath}. Press Play.");
        }

        // ---------------------------------------------------------------- one scene per level, room-model layout
        // Every room uses the same layout as level0.fbx, measured from that model:
        // the floor is 19.2 wide (x from -9.6 to 9.6) and one tile is 1.6 x 1.6.
        // The tile joints run through the model's origin in both directions, so
        // the grid is centred on it: six columns each side, three rows each side,
        // and the first row's centre is at z = -4.0 (the back wall starts at -4.8).
        // The door in the back wall is exactly over
        // L0's goal cell (row 0, column 10), the bookcase over (0,5), the table over (1,3).
        // Unity mirrors the X axis of FBX files, so the columns run towards -X and
        // the rows towards +Z (the open front of the room): a 180 degree turn.
        // A room model built on the same 12 x 6 grid can simply be dropped under
        // the "Room" object at position 0 and the puzzle will sit on it.
        private const float CellSize = 1.6f;
        private static readonly Vector3 Cell00 = new Vector3(8.8f, 0f, -4.0f);
        private const string LevelScenesFolder = "Assets/Scenes/PuzzleLevels";

        // Room models that exist so far. Add a line here when the art for a level arrives.
        private static string RoomModelFor(string levelId)
        {
            switch (levelId)
            {
                case "L0": return "Assets/Art/Levels/level0.fbx";
                default: return null;
            }
        }

        [MenuItem("Shift Happens/Create Level 0 Prototype On Room Model")]
        public static void CreateLevel0ArtScene() => CreateLevelScenes(new[] { "L0" }, true);

        [MenuItem("Shift Happens/Create Prototype Scenes For All Levels")]
        public static void CreateAllLevelScenes() => CreateLevelScenes(PlayOrder, true);

        private static void CreateLevelScenes(string[] ids, bool ask)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (ask && !EditorUtility.DisplayDialog("Puzzle Prototype",
                    $"Create (or replace) {ids.Length} scene(s) in {LevelScenesFolder}?", "Create", "Cancel"))
                return;

            CreateOrUpdateCatalog();
            if (!AssetDatabase.IsValidFolder(LevelScenesFolder))
                AssetDatabase.CreateFolder("Assets/Scenes", "PuzzleLevels");

            string last = null;
            foreach (string id in ids)
                last = CreateLevelScene(id) ?? last;

            if (last != null) EditorSceneManager.OpenScene(last);
            AssetDatabase.Refresh();
        }

        private static string CreateLevelScene(string levelId)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            int index = catalog.IndexOf(levelId);
            if (index < 0)
            {
                Debug.LogError($"Level {levelId} is not in the Level Catalog.");
                return null;
            }

            // PrefabUtility (not Object.Instantiate) keeps the link to the .fbx, so
            // when the artist re-exports the model the scene picks up the change.
            string modelPath = RoomModelFor(levelId);
            var model = modelPath != null ? AssetDatabase.LoadAssetAtPath<GameObject>(modelPath) : null;

            GameObject room;
            if (model != null)
            {
                room = (GameObject)PrefabUtility.InstantiatePrefab(model);
                room.name = $"{levelId} Room";
            }
            else
            {
                // No art yet: an empty Room object, so the art can be dropped in later.
                room = new GameObject($"{levelId} Room (no art yet)");
            }
            room.transform.position = Vector3.zero;

            // The puzzle is a child of the room, so it follows the room wherever
            // the model is placed later (for example inside a Chapter).
            var puzzle = new GameObject("Puzzle");
            puzzle.transform.SetParent(room.transform, false);
            puzzle.transform.localPosition = Cell00;
            puzzle.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            puzzle.transform.localScale = Vector3.one * CellSize;

            var view = puzzle.AddComponent<DebugGridView>();
            var controller = puzzle.AddComponent<PuzzleController>();
            var switcher = puzzle.AddComponent<PuzzleLevelSwitcher>();
            puzzle.AddComponent<PuzzleGridGizmo>();

            var v = new SerializedObject(view);
            v.FindProperty("showFloorAndWalls").boolValue = model == null;  // cubes for floor and walls only when there is no model
            v.FindProperty("previewInEditMode").boolValue = true;
            v.ApplyModifiedPropertiesWithoutUndo();

            var c = new SerializedObject(controller);
            c.FindProperty("catalog").objectReferenceValue = catalog;
            c.FindProperty("levelIndex").intValue = index;
            c.FindProperty("view").objectReferenceValue = view;
            c.ApplyModifiedPropertiesWithoutUndo();

            var s = new SerializedObject(switcher);
            s.FindProperty("catalog").objectReferenceValue = catalog;
            s.FindProperty("startIndex").intValue = index;
            s.ApplyModifiedPropertiesWithoutUndo();

            // Look at the room from its open front (+Z), slightly from above.
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 13f, 13f);
                cam.transform.LookAt(new Vector3(0f, 0f, -0.5f));
                cam.fieldOfView = 55f;
                if (model == null)
                {
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.12f, 0.11f, 0.14f);
                }
            }

            string name = catalog.Get(index).name;
            string path = $"{LevelScenesFolder}/{levelId}_{Safe(name)}.unity";
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"Puzzle scene for {levelId} ({name}) created: {path}");
            return path;
        }

        private static string Safe(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char ch in s) sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
            return sb.ToString().Trim('_');
        }
    }
}
