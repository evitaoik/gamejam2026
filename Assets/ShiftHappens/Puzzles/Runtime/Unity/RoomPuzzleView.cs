// -----------------------------------------------------------------------------
// RoomPuzzleView.cs
// The view used inside the real game: it shows a puzzle with the team's models
// and moves the game's own Felicity on the grid.
//
// How it differs from DebugGridView:
//   * objects are models from a PuzzleArtSet; whatever has no model yet is
//     still a coloured cube, so half-finished rooms stay playable. A plain
//     obstacle is left out while it stands where the room model already has
//     furniture (see modelFurnitureCells and HiddenInFurniture),
//   * the player is not a capsule made here. The game hands over its own
//     player object with AttachAvatar() and takes it back with DetachAvatar().
//     While attached, this view is the only thing that moves her: one cell per
//     step, turned to face the way she walks,
//   * it raises events (AvatarWalking, EventShown, StepShown, Blocked, Hinted)
//     instead of calling animators or audio. The puzzle assembly cannot see
//     the game's scripts, and it should not: whoever listens decides what a
//     step sounds and looks like. ChapterPuzzleBridge is that listener in the
//     Chapters,
//   * what the room asks for is drawn on the floor: the spots objects have to
//     reach, the column of light, and the exit (red while closed, green once
//     the room is done),
//   * when the room is solved the caller can have her walked out of the grid
//     with WalkAvatarTo(), which is how she gets from the exit cell to the
//     hallway.
//
// Space: same convention as DebugGridView. Local space of this object, one
// unit per cell, column -> +X, row -> -Z. The transform of the object fits the
// grid onto the room model (see PrototypeSceneBuilder: scale 1.6, turned 180).
// Until an avatar is attached nobody stands on the grid: the room is drawn
// and waits for the game to bring Felicity in.
// -----------------------------------------------------------------------------
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace ShiftHappens.Puzzles
{
    public sealed class RoomPuzzleView : MonoBehaviour, IPuzzleView
    {
        private const string RoomName = "PuzzleRoom";

        [Header("Art")]
        [Tooltip("Models per object id / look / kind. Empty = everything is drawn as cubes.")]
        [SerializeField] private PuzzleArtSet art;
        [Tooltip("Draw a tile under every walkable cell. Off when the room model already has a floor.")]
        [SerializeField] private bool drawFloor = false;
        [Tooltip("Draw a low dark slab on blocked cells, so the player can read where she cannot walk. " +
                 "Turn off once the room model has furniture standing on those cells.")]
        [SerializeField] private bool drawBlockedCells = true;
        [Tooltip("Hide a plain obstacle (easel, drawer, crate, canvas, furniture, lamp) while it stands " +
                 "on a cell where the room model already has a piece of furniture. Things the player " +
                 "has to see, such as items, memories, people and anything under a sheet, are always shown.")]
        [FormerlySerializedAs("hideCubesOnModelFurniture")]
        [SerializeField] private bool hideObstaclesOnModelFurniture = true;
        [Tooltip("Cells (row * 12 + column) on which the room model has furniture. Filled by " +
                 "Shift Happens > Find Furniture In Room Models; do not edit by hand.")]
        [SerializeField] private List<int> modelFurnitureCells = new List<int>();

        [Header("Movement")]
        [Tooltip("Seconds for a step in which she does not walk herself (a line shifting, " +
                 "a door opening), and for every step when Avatar Speed is 0.")]
        [SerializeField] private float moveSeconds = 0.18f;
        [Tooltip("Her walking speed on the grid, in world units per second. Keep it equal to " +
                 "Hallway Move Speed on the Player (PlayerHallwayMovement), so she does not change " +
                 "pace when she steps from the hallway onto the puzzle. 0 = use Move Seconds instead.")]
        [SerializeField] private float avatarSpeed = 2f;
        [Tooltip("How fast the avatar turns to face her step, in degrees per second.")]
        [SerializeField] private float turnSpeed = 1080f;
        [Tooltip("On: she keeps the height she had when she stepped onto the grid (the game's own " +
                 "movement already put her feet on the floor). Off: her pivot is placed on the grid plane.")]
        [SerializeField] private bool keepAvatarHeight = true;
        [Tooltip("Added to her height either way, in world units.")]
        [SerializeField] private float avatarLift = 0f;
        [Tooltip("Seconds she takes to walk from wherever she is onto the start cell. " +
                 "Only used when Avatar Speed is 0.")]
        [SerializeField] private float walkInSeconds = 0.6f;

        /// <summary>True while the avatar is moving between cells. Drive the walk animation with it.</summary>
        public event Action<bool> AvatarWalking;
        /// <summary>One puzzle event was just shown (a line shifted, something was collected...).</summary>
        public event Action<PuzzleEvent> EventShown;
        /// <summary>
        /// One accepted action is about to be shown: the room before it and
        /// after it. For listeners that need more than the event list says,
        /// e.g. which object lost its sheet or landed on its spot.
        /// </summary>
        public event Action<PuzzleState, PuzzleState> StepShown;
        /// <summary>The player tried something that is not allowed. The argument is the action she tried.</summary>
        public event Action<char> Blocked;
        /// <summary>A hint was asked for: the next action, or null when off the solution path.</summary>
        public event Action<char?> Hinted;

        private PuzzleEngine engine;
        private PuzzleState shown;          // the state currently on screen
        private Transform root;
        private readonly Dictionary<int, GameObject> objectViews = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, GameObject> sheets = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, GameObject> frameContentViews = new Dictionary<int, GameObject>();
        private readonly HashSet<int> obstacleObjects = new HashSet<int>(); // may be hidden in model furniture
        private HashSet<int> furnitureLookup;                         // modelFurnitureCells, for quick tests
        private Transform avatar;           // the game's player, while attached
        private float avatarFloorY;         // her world height when she was handed over
        private GameObject exitMarker;      // tile on the exit cell, red or green
        private bool exitShownOpen;         // which of the two it shows right now
        private Coroutine walkIn;
        private bool walking;               // the walk animation is currently on
        private float walkStopAt = -1f;     // when to turn it off, -1 = not scheduled

        // How long she may stand between two steps before the walk animation is
        // dropped. Long enough to bridge the gap between two cells of a held
        // key, short enough that a single tap does not leave her walking on the spot.
        private const float WalkLinger = 0.06f;

        // ------------------------------------------------------------ avatar
        /// <summary>
        /// Hands the game's player object to the view. She walks from where she
        /// stands to the puzzle's current cell, then onArrived is called.
        /// The caller must have stopped everything else that moves her first.
        /// </summary>
        public void AttachAvatar(Transform player, Action onArrived = null)
        {
            avatar = player;
            avatarFloorY = player.position.y;
            if (walkIn != null) StopCoroutine(walkIn);
            walkIn = StartCoroutine(WalkIn(onArrived));
        }

        /// <summary>
        /// Walks her in a straight line from where she stands to a point given
        /// in grid units (it may lie outside the grid), then calls onArrived.
        /// Used for the last step out of the room. If her CharacterController
        /// is on she is moved through it, so triggers on the way notice her.
        /// </summary>
        public void WalkAvatarTo(float row, float column, Action onArrived = null)
        {
            if (avatar == null) { onArrived?.Invoke(); return; }
            if (walkIn != null) StopCoroutine(walkIn);
            Vector3 target = GridToWorld(row, column);
            target.y = avatar.position.y;
            walkIn = StartCoroutine(WalkStraight(target, onArrived));
        }

        private IEnumerator WalkStraight(Vector3 target, Action onArrived)
        {
            var body = avatar.GetComponent<CharacterController>();
            float speed = avatarSpeed > 0f ? avatarSpeed : 2f;
            // A wall in the way must not leave her walking against it forever.
            float timeLeft = Vector3.Distance(avatar.position, target) / speed + 1f;

            SetWalking(true);
            while (avatar != null && timeLeft > 0f)
            {
                Vector3 toTarget = target - avatar.position;
                toTarget.y = 0f;
                float step = speed * Time.deltaTime;
                bool last = toTarget.magnitude <= step;
                Vector3 delta = last ? toTarget : toTarget.normalized * step;

                if (body != null && body.enabled) body.Move(delta);
                else avatar.position += delta;
                Face(toTarget);

                if (last) break;
                timeLeft -= Time.deltaTime;
                yield return null;
            }
            SetWalking(false);
            walkIn = null;
            onArrived?.Invoke();
        }

        /// <summary>World position of a point given in grid units; (0, 0) is the centre of the first cell.</summary>
        public Vector3 GridToWorld(float row, float column) =>
            transform.TransformPoint(new Vector3(column, 0f, -row));

        /// <summary>The opposite of GridToWorld: x is the row, y the column.</summary>
        public Vector2 WorldToGrid(Vector3 world)
        {
            Vector3 local = transform.InverseTransformPoint(world);
            return new Vector2(-local.z, local.x);
        }

        /// <summary>Gives the player object back. The view stops moving her at once.</summary>
        public void DetachAvatar()
        {
            if (walkIn != null) { StopCoroutine(walkIn); walkIn = null; }
            SetWalking(false);
            avatar = null;
        }

        // The walk animation is not switched off at the end of every step. With
        // a move key held the next step starts almost at once, and off/on on
        // each cell would restart the animation every time. The stop is only
        // scheduled; a new step cancels it.
        private void SetWalking(bool on)
        {
            walkStopAt = -1f;
            if (walking == on) return;
            walking = on;
            AvatarWalking?.Invoke(on);
        }

        private void Update()
        {
            if (walking && walkStopAt >= 0f && Time.time >= walkStopAt) SetWalking(false);
        }

        private IEnumerator WalkIn(Action onArrived)
        {
            // Build() may not have run yet when the chapter starts on the same
            // frame as this object; wait for the room instead of failing.
            while (shown == null) yield return null;

            Vector3 from = avatar.position;
            Vector3 to = AvatarPosition(shown.player);
            if ((to - from).sqrMagnitude > 0.0001f)
            {
                float seconds = WalkSeconds(from, to, walkInSeconds);
                SetWalking(true);
                for (float t = 0f; t < seconds && avatar != null; t += Time.deltaTime)
                {
                    avatar.position = Vector3.Lerp(from, to, t / seconds);
                    Face(to - from);
                    yield return null;
                }
                SetWalking(false);
            }
            if (avatar != null) avatar.position = to;
            walkIn = null;
            onArrived?.Invoke();
        }

        // Time for her to cover a stretch at walking speed. The grid is scaled
        // to fit the room, so a cell is not one world unit wide; measuring the
        // real distance keeps her pace the same whatever the scale is.
        private float WalkSeconds(Vector3 from, Vector3 to, float fallback)
        {
            if (avatarSpeed <= 0f) return fallback;
            return Mathf.Max(0.01f, Vector3.Distance(from, to) / avatarSpeed);
        }

        // World position of the avatar on a cell. Only her position is taken from
        // the grid; her scale and parent stay whatever the game gave her.
        private Vector3 AvatarPosition(Cell cell)
        {
            Vector3 p = transform.TransformPoint(CellToLocal(cell));
            if (keepAvatarHeight) p.y = avatarFloorY;
            p.y += avatarLift;
            return p;
        }

        private void Face(Vector3 worldDirection)
        {
            worldDirection.y = 0f;
            if (avatar == null || worldDirection.sqrMagnitude < 0.0001f) return;
            var target = Quaternion.LookRotation(worldDirection);
            avatar.rotation = Quaternion.RotateTowards(avatar.rotation, target, turnSpeed * Time.deltaTime);
        }

        // ------------------------------------------------------------ IPuzzleView
        public void Build(PuzzleEngine puzzle, PuzzleState state)
        {
            engine = puzzle;
            ClearRoom();
            root = new GameObject(RoomName).transform;
            root.SetParent(transform, false);

            var level = engine.level;
            for (int r = 0; r < LevelData.Rows; r++)
            {
                for (int c = 0; c < LevelData.Cols; c++)
                {
                    char t = level.terrain[r][c];
                    if (t == '.' && !drawFloor) continue;
                    if (t == '#' && !drawBlockedCells) continue;
                    var tile = Cube($"Tile {r},{c}", TerrainColor(t));
                    // Everything here is thin on purpose: a room model sits under
                    // the grid, and tall blocks would poke through its furniture.
                    bool blocked = t == '#';
                    tile.transform.localPosition = CellToLocal(new Cell(r, c), blocked ? 0.06f : 0.01f);
                    tile.transform.localScale = new Vector3(0.94f, blocked ? 0.12f : 0.02f, 0.94f);
                }
            }
            BuildGoalMarkers(level);

            for (int i = 0; i < level.objects.Count; i++)
            {
                var o = level.objects[i];
                var go = CreateObject(o, out float height);
                objectViews[i] = go;
                if (IsPlainObstacle(o)) obstacleObjects.Add(i);

                if (o.covered)
                {
                    // The sheet is a plain pale box around the object. It belongs
                    // to the object, so it slides with it, and ShowInstant only
                    // switches it on and off.
                    var sheet = Cube($"{o.id} sheet", new Color(0.93f, 0.91f, 0.86f));
                    sheet.transform.SetParent(go.transform, false);
                    sheet.transform.localPosition = new Vector3(0f, height * 0.5f + 0.02f, 0f);
                    sheet.transform.localScale = new Vector3(0.86f, height + 0.06f, 0.86f);
                    sheets[i] = sheet;
                }
                if (o.kind == ObjectKinds.Frame)
                {
                    var content = Cube($"{o.id} content", KindColor(ObjectKinds.Painting));
                    content.transform.SetParent(go.transform, false);
                    content.transform.localPosition = new Vector3(0f, height + 0.3f, 0f);
                    content.transform.localScale = Vector3.one * 0.5f;
                    frameContentViews[i] = content;
                }
            }

            ShowInstant(state);
        }

        public void ShowInstant(PuzzleState state)
        {
            shown = state;
            foreach (var kv in objectViews)
            {
                Cell cell = engine.Find(state, kv.Key);
                bool inRoom = cell.r >= 0;
                kv.Value.SetActive(inRoom && !HiddenInFurniture(kv.Key, cell));
                if (inRoom) kv.Value.transform.localPosition = CellToLocal(cell);
            }
            foreach (var kv in sheets)
                kv.Value.SetActive(state.covered.Contains(kv.Key));
            if (exitMarker != null)
            {
                bool open = engine.GoalReady(state);
                if (open != exitShownOpen)
                {
                    exitShownOpen = open;
                    SetColor(exitMarker, open ? ExitOpenColor : ExitClosedColor);
                }
            }
            foreach (var kv in frameContentViews)
                kv.Value.SetActive(state.frameContent[engine.FrameSlot(kv.Key)] != -1);

            // Gallery: the painting she carries floats above her head.
            if (state.carrying != -1)
            {
                var carried = objectViews[state.carrying];
                carried.SetActive(true);
                carried.transform.localPosition = CellToLocal(state.player, 1.5f);
            }

            // During the walk-in the avatar is still on her way to the grid;
            // snapping her here would make her jump.
            if (avatar != null && walkIn == null) avatar.position = AvatarPosition(state.player);
        }

        public IEnumerator Animate(PuzzleState before, PuzzleState after, IReadOnlyList<PuzzleEvent> events)
        {
            // Sounds and reactions first, so a shifting line is heard as it
            // starts to move and not after it has stopped.
            foreach (var e in events) EventShown?.Invoke(e);
            StepShown?.Invoke(before, after);

            var from = new Dictionary<int, Vector3>();
            var to = new Dictionary<int, Vector3>();
            foreach (var kv in objectViews)
            {
                Cell a = engine.Find(before, kv.Key), b = engine.Find(after, kv.Key);
                if (a.r >= 0 && b.r >= 0 && a != b)
                {
                    from[kv.Key] = CellToLocal(a);
                    to[kv.Key] = CellToLocal(b);
                    // An obstacle that was hidden inside a piece of furniture slides
                    // out of it instead of popping up at the end of the step.
                    // One that slides into furniture stays visible until then;
                    // ShowInstant hides it once it has arrived.
                    if (!HiddenInFurniture(kv.Key, b)) kv.Value.SetActive(true);
                }
            }

            // She can change cell without walking (standing on a line that is
            // shifted), so "moved" is decided by the cells, not by the key pressed.
            bool moved = before.player != after.player;
            Vector3 a0 = AvatarPosition(before.player), a1 = AvatarPosition(after.player);
            bool walks = moved && avatar != null;
            if (walks) SetWalking(true);

            // Whatever moves together with her (a follower, something she
            // pushes) takes the same time, so it stays at her side.
            float seconds = walks ? WalkSeconds(a0, a1, moveSeconds) : moveSeconds;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                foreach (var kv in from) objectViews[kv.Key].transform.localPosition = Vector3.Lerp(kv.Value, to[kv.Key], k);
                if (avatar != null)
                {
                    avatar.position = Vector3.Lerp(a0, a1, k);
                    Face(a1 - a0);
                }
                yield return null;
            }

            if (walking) walkStopAt = Time.time + WalkLinger;
            ShowInstant(after); // always end exactly on the logical state
        }

        public void PlayBlocked(char action) => Blocked?.Invoke(action);

        public void ShowHint(char? nextAction)
        {
            Hinted?.Invoke(nextAction);
            Debug.Log(nextAction.HasValue ? $"[Puzzle] Hint: next action '{nextAction.Value}'" : "[Puzzle] Hint: undo until you are back on track");
        }

        public void ShowSolved(bool memoryFound) =>
            Debug.Log($"[Puzzle] Solved! Memory found: {memoryFound}");

        // ------------------------------------------------------------ goal markers
        // What the room wants is painted on the floor, so it can be read
        // without a tutorial: where things have to stand, where the light
        // falls, and where the way out is.
        private static readonly Color ExitOpenColor = new Color(0.20f, 0.70f, 0.30f);
        private static readonly Color ExitClosedColor = new Color(0.75f, 0.22f, 0.20f);
        private static readonly Color LightColor = new Color(1.00f, 0.95f, 0.70f);

        private void BuildGoalMarkers(LevelData level)
        {
            // The column of light: covered things lose their sheet in it.
            if (level.rules.windowCol.HasValue)
            {
                for (int r = 0; r < LevelData.Rows; r++)
                {
                    var cell = new Cell(r, level.rules.windowCol.Value);
                    if (level.TerrainAt(cell) == '#') continue;
                    var light = Cube($"Light {r}", LightColor);
                    light.transform.localPosition = CellToLocal(cell, 0.004f);
                    light.transform.localScale = new Vector3(0.94f, 0.008f, 0.94f);
                }
            }

            // A spot is a frame in the colour of the kind of object it waits
            // for, with the floor showing through the middle.
            foreach (var spot in level.goal.spots)
            {
                var frame = Cube($"Spot {spot.kind}", KindColor(spot.kind));
                frame.transform.localPosition = CellToLocal(spot.cell, 0.012f);
                frame.transform.localScale = new Vector3(0.90f, 0.024f, 0.90f);
                var middle = Cube($"Spot {spot.kind} middle", TerrainColor('.'));
                middle.transform.localPosition = CellToLocal(spot.cell, 0.014f);
                middle.transform.localScale = new Vector3(0.62f, 0.028f, 0.62f);
            }

            // The way out is red until the room is done and green after.
            // ShowInstant keeps the colour up to date.
            exitMarker = null;
            Cell? exit = engine.ExitCell;
            if (exit.HasValue)
            {
                exitMarker = Cube("Exit", ExitClosedColor);
                exitShownOpen = false;
                exitMarker.transform.localPosition = CellToLocal(exit.Value, 0.03f);
                exitMarker.transform.localScale = new Vector3(0.5f, 0.02f, 0.5f);
            }
        }

        // ------------------------------------------------------------ objects
        // Returns a holder whose origin is the centre of the cell at floor level.
        // 'height' is how tall the thing is in cells; the sheet and the frame's
        // painting are placed with it.
        private GameObject CreateObject(ObjectDef o, out float height)
        {
            var holder = new GameObject($"{o.id} ({o.kind})");
            holder.transform.SetParent(root, false);

            var entry = art != null ? art.Find(o) : null;
            if (entry == null)
            {
                float size = ObjectKinds.IsCollectible(o.kind) ? 0.4f : 0.75f;
                var cube = Cube("cube", KindColor(o.kind));
                cube.transform.SetParent(holder.transform, false);
                cube.transform.localPosition = new Vector3(0f, size * 0.5f, 0f);
                cube.transform.localScale = Vector3.one * size;
                height = size;
                return holder;
            }

            var model = Instantiate(entry.model, holder.transform);
            model.name = entry.model.name;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, entry.yaw, 0f) * model.transform.localRotation;
            // A puzzle object is scenery driven by the view. A collider or a
            // script the model brought along (the falling-obstacle prefabs have
            // both) must not push Felicity around or run on its own.
            foreach (var col in model.GetComponentsInChildren<Collider>()) col.enabled = false;
            foreach (var body in model.GetComponentsInChildren<Rigidbody>()) body.isKinematic = true;
            foreach (var script in model.GetComponentsInChildren<MonoBehaviour>()) script.enabled = false;

            height = FitToCell(holder.transform, model.transform, entry);
            return holder;
        }

        // Scales the model so its widest side on the floor is 'footprint' cells
        // (and no taller than maxHeight), then shifts it so it stands on the
        // floor in the middle of the cell. Models come in whatever size and
        // with whatever pivot the artist exported; this keeps the level files
        // and the art independent of each other.
        private static float FitToCell(Transform holder, Transform model, PuzzleArtSet.Entry entry)
        {
            if (!TryLocalBounds(holder, model, out Bounds b)) return 0.75f;

            float widest = Mathf.Max(b.size.x, b.size.z);
            float k = widest > 0.0001f ? entry.footprint / widest : 1f;
            if (entry.maxHeight > 0f && b.size.y * k > entry.maxHeight) k = entry.maxHeight / b.size.y;

            model.localScale *= k;
            // The model was at the holder's origin, so scaling it by k moved the
            // centre of its bounds to b.center * k. Bring that back over the cell
            // and lift it by half its height.
            model.localPosition = new Vector3(-b.center.x * k, -b.min.y * k, -b.center.z * k);
            return b.size.y * k;
        }

        // Bounds of every renderer under 'model', expressed in the holder's local
        // space (cells). Renderer.bounds is in world space and axis-aligned, so
        // its eight corners are brought back one by one.
        private static bool TryLocalBounds(Transform holder, Transform model, out Bounds result)
        {
            result = new Bounds();
            bool any = false;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                Bounds w = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(
                        (i & 1) == 0 ? w.min.x : w.max.x,
                        (i & 2) == 0 ? w.min.y : w.max.y,
                        (i & 4) == 0 ? w.min.z : w.max.z);
                    Vector3 local = holder.InverseTransformPoint(corner);
                    if (!any) { result = new Bounds(local, Vector3.zero); any = true; }
                    else result.Encapsulate(local);
                }
            }
            return any;
        }

        // ------------------------------------------------------------ helpers
        private static Vector3 CellToLocal(Cell cell, float y = 0f) => new Vector3(cell.c, y, -cell.r);

        // True when the object is a plain obstacle and the room model already
        // shows a piece of furniture on that cell. Drawing both would put a
        // second desk or crate inside the room's own, so the model alone is
        // shown. The rules do not change: the object is still there for the
        // puzzle, and it is shown again as soon as a line moves it off.
        private bool HiddenInFurniture(int objectIndex, Cell cell)
        {
            if (!hideObstaclesOnModelFurniture || !obstacleObjects.Contains(objectIndex)) return false;
            if (furnitureLookup == null) furnitureLookup = new HashSet<int>(modelFurnitureCells);
            return furnitureLookup.Contains(cell.r * LevelData.Cols + cell.c);
        }

        // Objects that only stand in the way. Everything else carries meaning
        // the player needs to read: something to pick up, a person to talk to,
        // a sheet that the light will lift, a frame waiting for its painting,
        // or a follower trailing behind her.
        private static bool IsPlainObstacle(ObjectDef o)
        {
            if (o.covered || o.memory || o.hidden) return false;
            switch (o.kind)
            {
                case ObjectKinds.Easel:
                case ObjectKinds.Drawer:
                case ObjectKinds.Crate:
                case ObjectKinds.Canvas:
                case ObjectKinds.Furniture:
                case ObjectKinds.Lamp:
                    return true;
                default:
                    return false;
            }
        }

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
                // Kinds that have no model yet are cubes; without a colour of
                // their own an easel cannot be told from a crate.
                case ObjectKinds.Easel: return new Color(0.78f, 0.27f, 0.22f);
                case ObjectKinds.Drawer: return new Color(0.40f, 0.48f, 0.60f);
                case ObjectKinds.Furniture: return new Color(0.42f, 0.30f, 0.22f);
                default: return new Color(0.62f, 0.45f, 0.30f);
            }
        }

        private GameObject Cube(string name, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            // Markers are only pictures. Their colliders would sit exactly where
            // the game's CharacterController walks.
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(root, false);
            SetColor(go, color);
            return go;
        }

        private static void SetColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            var m = new Material(r.sharedMaterial != null ? r.sharedMaterial : new Material(Shader.Find("Universal Render Pipeline/Lit")));
            m.color = color;
            r.sharedMaterial = m;
        }

        private void ClearRoom()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name == RoomName) Destroy(child.gameObject);
            }
            root = null;
            shown = null;
            exitMarker = null;
            objectViews.Clear();
            sheets.Clear();
            frameContentViews.Clear();
            obstacleObjects.Clear();
            furnitureLookup = null;
        }
    }
}
