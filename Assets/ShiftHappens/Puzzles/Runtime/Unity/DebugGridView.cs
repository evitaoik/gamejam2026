// -----------------------------------------------------------------------------
// DebugGridView.cs
// A TEMPORARY view made of coloured cubes, so the puzzles are playable from
// day one, before the real low-poly room exists. Replace it with the art
// team's view later; both implement IPuzzleView, the rules do not change.
//
// It is deliberately simple:
//   * one flat tile per cell, coloured by terrain (walls are tall dark blocks),
//   * one cube per object, coloured by kind (grey = covered by a sheet),
//   * a capsule for Felicity,
//   * objects that are collected or hung in a frame are hidden,
//   * a painting held by a frame is shown as a small cube on top of the frame,
//   * Animate() slides everything from the old to the new position.
// The grid lies on the XZ plane: column -> +X, row -> +Z (row 0 is the back
// wall, so we use z = -row to put it far from a camera looking along +Z).
// Point a camera at (5.5, 0, -2.5) from above and in front to see the room.
//
// Edit-mode preview: outside Play the view also builds the starting state of
// the level chosen in the PuzzleController on the same object, so designers
// see the cubes in the Scene view. The preview is marked DontSave (it is never
// written into the scene file) and is rebuilt when Play starts.
// -----------------------------------------------------------------------------
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftHappens.Puzzles
{
    [ExecuteAlways]
    public sealed class DebugGridView : MonoBehaviour, IPuzzleView
    {
        private const string RoomName = "DebugRoom";

        [SerializeField] private float moveSeconds = 0.12f;
        [Tooltip("Off when a real room model sits under the grid: plain floor and wall cells are not drawn, " +
                 "only the special cells (switches, doors, the goal...) as thin coloured markers.")]
        [SerializeField] private bool showFloorAndWalls = true;
        [Tooltip("Show the starting state of the level in the Scene view, without pressing Play.")]
        [SerializeField] private bool previewInEditMode = true;

        private PuzzleEngine engine;
        private Transform root;
        private readonly Dictionary<int, GameObject> objectViews = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, GameObject> frameContentViews = new Dictionary<int, GameObject>();
        private GameObject player;

        // ------------------------------------------------------------ colours
        private static Color TerrainColor(char t)
        {
            switch (t)
            {
                case '#': return new Color(0.30f, 0.28f, 0.34f);
                case 'S': return new Color(1.00f, 0.82f, 0.40f); // switch
                case 'D': return new Color(0.50f, 0.70f, 0.90f); // door
                case 'M': return new Color(0.80f, 0.72f, 0.96f); // mat
                case 'B': return new Color(1.00f, 0.70f, 0.78f); // brush
                case 'v': return new Color(0.15f, 0.13f, 0.18f); // stair void
                case 'P': return new Color(0.95f, 0.76f, 0.31f); // last platform
                default: return new Color(0.95f, 0.93f, 0.90f);  // floor
            }
        }

        private static Color KindColor(string kind)
        {
            switch (kind)
            {
                case ObjectKinds.Person: return new Color(0.88f, 0.48f, 0.37f);
                case ObjectKinds.Item: return new Color(0.25f, 0.64f, 0.30f);
                case ObjectKinds.Memory: return new Color(0.76f, 0.42f, 0.84f);
                case ObjectKinds.Follower: return new Color(0.31f, 0.56f, 0.85f);
                case ObjectKinds.Frame: return new Color(0.83f, 0.63f, 0.09f);
                case ObjectKinds.Painting: return new Color(0.16f, 0.62f, 0.56f);
                case ObjectKinds.Lamp: return new Color(0.95f, 0.83f, 0.42f);
                case ObjectKinds.Canvas: return new Color(0.91f, 0.88f, 0.82f);
                default: return new Color(0.62f, 0.45f, 0.30f);  // furniture-like obstacles
            }
        }

        // Local space of this object, one unit per cell. Nothing here knows about
        // metres or the room model: the Puzzle object's transform does the fitting
        // (position of cell 0,0, 180 degree turn, scale 1.6). Keep it that way, so
        // the same view works on any room built on the 12 x 6 grid.
        private static Vector3 CellToWorld(Cell cell, float y = 0f) => new Vector3(cell.c, y, -cell.r);

        // ------------------------------------------------------------ IPuzzleView
        public void Build(PuzzleEngine puzzle, PuzzleState state)
        {
            engine = puzzle;
            ClearRoom();
            root = new GameObject(RoomName).transform;
            Flag(root.gameObject);
            root.SetParent(transform, false);

            var level = engine.level;
            for (int r = 0; r < LevelData.Rows; r++)
            {
                for (int c = 0; c < LevelData.Cols; c++)
                {
                    char t = level.terrain[r][c];
                    var cell = new Cell(r, c);
                    bool wall = t == '#';
                    // With a room model underneath, the model already shows floor and
                    // walls; we only draw the special tiles, and flat, so they do not
                    // stick out through the model's furniture.
                    if (!showFloorAndWalls && (wall || t == '.')) continue;
                    if (!showFloorAndWalls) wall = false;
                    var tile = Cube($"Tile {r},{c}", TerrainColor(t));
                    tile.transform.localPosition = CellToWorld(cell, wall ? 0.5f : -0.05f);
                    tile.transform.localScale = wall ? new Vector3(1f, 1f, 1f) : new Vector3(0.96f, 0.1f, 0.96f);
                }
            }
            // The goal cell gets a green marker so testers know where to go.
            if (level.goal.type == "reach")
            {
                var g = Cube("Goal", new Color(0.2f, 0.7f, 0.3f));
                g.transform.localPosition = CellToWorld(level.goal.cell, 0.01f);
                g.transform.localScale = new Vector3(0.5f, 0.02f, 0.5f);
            }
            for (int i = 0; i < level.objects.Count; i++)
            {
                var o = level.objects[i];
                float size = o.kind == ObjectKinds.Item || o.kind == ObjectKinds.Memory ? 0.4f : 0.75f;
                var go = Cube($"{o.id} ({o.kind})", KindColor(o.kind));
                go.transform.localScale = Vector3.one * size;
                objectViews[i] = go;
                if (o.kind == ObjectKinds.Frame)
                {
                    // A frame never moves its painting by itself; the painting cube
                    // is parented to the frame and only switched on/off in ShowInstant.
                    var content = Cube($"{o.id} content", KindColor(ObjectKinds.Painting));
                    content.transform.SetParent(go.transform, false);
                    content.transform.localPosition = new Vector3(0f, 0.7f, 0f);
                    content.transform.localScale = Vector3.one * 0.6f;
                    frameContentViews[i] = content;
                }
            }
            player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Felicity";
            Flag(player);
            player.transform.SetParent(root, false);
            player.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
            SetColor(player, new Color(0.9f, 0.22f, 0.27f));

            ShowInstant(state);
        }

        public void ShowInstant(PuzzleState state)
        {
            foreach (var kv in objectViews)
            {
                Cell cell = engine.Find(state, kv.Key);
                bool inRoom = cell.r >= 0;
                kv.Value.SetActive(inRoom);
                if (!inRoom) continue;
                kv.Value.transform.localPosition = ObjectPosition(kv.Key, cell);
                var kind = engine.level.objects[kv.Key].kind;
                SetColor(kv.Value, state.covered.Contains(kv.Key) ? Color.gray : KindColor(kind));
            }
            foreach (var kv in frameContentViews)
                kv.Value.SetActive(state.frameContent[engine.FrameSlot(kv.Key)] != -1);
            player.transform.localPosition = CellToWorld(state.player, 0.5f);

            // Gallery: the painting she carries floats above her head.
            if (state.carrying != -1)
            {
                var carried = objectViews[state.carrying];
                carried.SetActive(true);
                carried.transform.localPosition = CellToWorld(state.player, 1.4f);
            }
        }

        public IEnumerator Animate(PuzzleState before, PuzzleState after, IReadOnlyList<PuzzleEvent> events)
        {
            // Slide every object that is in the room both before and after.
            // (Real views will use the events: e.g. a "Collect" event plays the
            // pick-up animation, a "Shift" event slides the whole line, etc.)
            var from = new Dictionary<int, Vector3>();
            var to = new Dictionary<int, Vector3>();
            foreach (var kv in objectViews)
            {
                Cell a = engine.Find(before, kv.Key), b = engine.Find(after, kv.Key);
                if (a.r >= 0 && b.r >= 0 && a != b)
                {
                    from[kv.Key] = ObjectPosition(kv.Key, a);
                    to[kv.Key] = ObjectPosition(kv.Key, b);
                }
            }
            Vector3 p0 = CellToWorld(before.player, 0.5f), p1 = CellToWorld(after.player, 0.5f);

            for (float t = 0f; t < moveSeconds; t += Time.deltaTime)
            {
                float k = t / moveSeconds;
                foreach (var kv in from) objectViews[kv.Key].transform.localPosition = Vector3.Lerp(kv.Value, to[kv.Key], k);
                player.transform.localPosition = Vector3.Lerp(p0, p1, k);
                yield return null;
            }
            ShowInstant(after); // always end exactly on the logical state

            foreach (var e in events) Debug.Log($"[Puzzle] {e}");
        }

        public void PlayBlocked(char action) => Debug.Log($"[Puzzle] '{action}' is not allowed here");

        public void ShowHint(char? nextAction) =>
            Debug.Log(nextAction.HasValue ? $"[Puzzle] Hint: next action '{nextAction.Value}'" : "[Puzzle] Hint: undo until you are back on track");

        public void ShowSolved(bool memoryFound) =>
            Debug.Log($"[Puzzle] Solved! Memory found: {memoryFound}");

        // ------------------------------------------------------------ helpers
        private Vector3 ObjectPosition(int index, Cell cell)
        {
            var o = engine.level.objects[index];
            float size = o.kind == ObjectKinds.Item || o.kind == ObjectKinds.Memory ? 0.4f : 0.75f;
            return CellToWorld(cell, size * 0.5f);
        }

        private GameObject Cube(string name, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Flag(go);
            go.transform.SetParent(root, false);
            SetColor(go, color);
            return go;
        }

        // Each cube gets its own material, made from the pipeline's default one.
        // (renderer.material would leak materials and warn in edit mode.)
        private static void SetColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            var m = r.sharedMaterial;
            if (m == null || (m.hideFlags & HideFlags.DontSave) == 0)
            {
                m = new Material(m != null ? m : new Material(Shader.Find("Universal Render Pipeline/Lit")));
                m.hideFlags = HideFlags.DontSave;
                r.sharedMaterial = m;
            }
            m.color = color;
        }

        // Outside Play everything we create is a preview: never saved into the scene.
        private static void Flag(GameObject go)
        {
            if (!Application.isPlaying) go.hideFlags = HideFlags.DontSave;
        }

        // Removes the room built before, including a preview left over from edit mode.
        private void ClearRoom()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name != RoomName) continue;
                foreach (var r in child.GetComponentsInChildren<Renderer>(true))
                    if (r.sharedMaterial != null && (r.sharedMaterial.hideFlags & HideFlags.DontSave) != 0)
                        DestroyNow(r.sharedMaterial);
                DestroyNow(child.gameObject);
            }
            root = null;
            player = null;
            objectViews.Clear();
            frameContentViews.Clear();
        }

        private static void DestroyNow(Object o)
        {
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        // ------------------------------------------------------------ edit-mode preview
#if UNITY_EDITOR
        private LevelCatalog previewCatalog;
        private int previewIndex = -1;
        private bool previewFloorAndWalls;
        private bool previewWanted;

        private void OnEnable()
        {
            if (!Application.isPlaying) UnityEditor.EditorApplication.delayCall += RefreshPreview;
        }

        private void OnDisable()
        {
            if (!Application.isPlaying) ClearRoom();
            previewIndex = -1;
        }

        private void OnValidate()
        {
            if (!Application.isPlaying) UnityEditor.EditorApplication.delayCall += RefreshPreview;
        }

        private void Update()
        {
            if (Application.isPlaying) return;
            var pc = GetComponent<PuzzleController>();
            if (pc == null) return;
            if (pc.Catalog != previewCatalog || pc.LevelIndex != previewIndex ||
                previewFloorAndWalls != showFloorAndWalls || previewWanted != previewInEditMode)
                RefreshPreview();
        }

        private void RefreshPreview()
        {
            if (this == null || Application.isPlaying) return;

            var pc = GetComponent<PuzzleController>();
            previewCatalog = pc != null ? pc.Catalog : null;
            previewIndex = pc != null ? pc.LevelIndex : -1;
            previewFloorAndWalls = showFloorAndWalls;
            previewWanted = previewInEditMode;

            if (!previewInEditMode || !isActiveAndEnabled || previewCatalog == null ||
                previewIndex < 0 || previewIndex >= previewCatalog.Count)
            {
                ClearRoom();
                return;
            }
            try
            {
                var level = previewCatalog.Get(previewIndex);
                var preview = new PuzzleEngine(level);
                Build(preview, new PuzzleSession(preview).Current);
            }
            catch (System.Exception e)
            {
                ClearRoom();
                Debug.LogWarning($"DebugGridView preview: {e.Message}", this);
            }
        }
#endif
    }
}
