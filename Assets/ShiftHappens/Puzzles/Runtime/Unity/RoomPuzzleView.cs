// -----------------------------------------------------------------------------
// RoomPuzzleView.cs
// The view used inside the real game: it shows a puzzle with the team's models
// and moves the game's own Felicity on the grid.
//
// What it does, in short:
//   * objects are models from a PuzzleArtSet; whatever has no model yet is
//     still a coloured cube, so half-finished rooms stay playable. A plain
//     obstacle is left out while it stands where the room model already has
//     furniture (see modelFurnitureCells and HiddenInFurniture),
//   * the player is not a capsule made here. The game hands over its own
//     player object with AttachAvatar() and takes it back with DetachAvatar().
//     While attached, this view is the only thing that moves her: one cell per
//     step. She can turn on the spot first, with the turn clips of her own
//     model (see TurnAvatar), though every Chapter now has turnSeconds at 0.
//     On a switch she stands on top of its tile (see MeasureSwitchTop),
//   * it raises events (AvatarWalking, EventShown, StepShown, Blocked, Hinted)
//     instead of calling animators or audio. The puzzle assembly cannot see
//     the game's scripts, and it should not: whoever listens decides what a
//     step sounds and looks like. ChapterPuzzleBridge is that listener in the
//     Chapters,
//   * what the room asks for is drawn on the floor: the spots objects have to
//     reach, each with a see-through copy of the thing it waits for, the
//     column of light, and the exit (red while closed, green once the room
//     is done). The exit's own door stays shut until she gets there. The
//     cells a switch moves are outlined in light, in a colour chosen per
//     room to stand out on that room's floor,
//   * objects are handled, not just moved: they squash when they stop, shrink
//     away when she takes them, raise dust when a line drags them, and a
//     follower with a walk clip (the cat) walks, watches her and lies down at
//     home. All of it is picture only and can be switched off in the
//     Inspector (Object motion),
//   * when the room is solved the caller can have her walked out of the grid
//     with WalkAvatarTo(), which is how she gets from the exit cell to the
//     hallway.
//
// Space: local space of this object, one
// unit per cell, column -> +X, row -> -Z. The transform of the object fits the
// grid onto the room model (scale 1.6, turned 180, set up per Chapter).
// Until an avatar is attached nobody stands on the grid: the room is drawn
// and waits for the game to bring Felicity in.
// -----------------------------------------------------------------------------
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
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
        [Tooltip("Outline the exit cell: a faint grey frame while the exit is closed, a green frame " +
                 "that slowly breathes once it is open. Off: nothing is drawn there. The exit still " +
                 "works the same, and ExitStateChanged is still raised.")]
        [SerializeField] private bool showExitTile = true;
        [SerializeField] private Color exitClosedColor = new Color(0.62f, 0.60f, 0.63f);
        [SerializeField] private Color exitOpenColor = new Color(0.25f, 0.72f, 0.36f);
        [Tooltip("Breaths per second of the open exit's frame.")]
        [SerializeField] private float exitBreathSpeed = 0.5f;
        [Tooltip("Hide a plain obstacle (easel, drawer, crate, canvas, furniture, lamp) while it stands " +
                 "on a cell where the room model already has a piece of furniture. Things the player " +
                 "has to see, such as items, memories, people and anything under a sheet, are always shown.")]
        [FormerlySerializedAs("hideCubesOnModelFurniture")]
        [SerializeField] private bool hideObstaclesOnModelFurniture = true;
        [Tooltip("Cells (row * 12 + column) on which the room model has furniture. Filled by " +
                 "Shift Happens > Find Furniture In Room Models; do not edit by hand.")]
        [SerializeField] private List<int> modelFurnitureCells = new List<int>();

        [Header("Light from the window")]
        [Tooltip("Show the level's column of light (rule window_col) as a spot light shining in " +
                 "from the back wall. Off: pale tiles down that column, and only in a room that has " +
                 "something under a sheet for the light to uncover. Only the picture changes: which " +
                 "column counts as lit is still decided by the level file.")]
        [SerializeField] private bool windowSpotLight = false;
        [Tooltip("Where the light comes from, in cells, measured from the middle of the lit column. " +
                 "X: sideways (+ toward higher columns, - toward column 0). Y: height above the floor. " +
                 "Z: toward the back wall (+) or the front (-). Move it until the light seems to come " +
                 "through the room's window.")]
        [SerializeField] private Vector3 windowLightSource = new Vector3(0f, 2.2f, 3f);
        [SerializeField] private Color windowLightColor = new Color(1.00f, 0.90f, 0.68f);
        [Tooltip("Brightness of the spot light.")]
        [SerializeField] private float windowLightIntensity = 25f;
        [Tooltip("Extra opening of the cone, in degrees, on top of what it needs to reach the " +
                 "first and the last lit cell. Larger values give a softer, wider patch.")]
        [SerializeField] private float windowLightSpread = 6f;
        [Tooltip("Without the spot light: draw the column as sunlight, a warm glow on the floor that " +
                 "breathes slowly and a haze of light falling to it from Window Light Source. Off: " +
                 "plain pale tiles. Either way only in a room with something under a sheet.")]
        [SerializeField] private bool windowSunbeam = true;
        [Tooltip("How strong the haze between the window and the floor is. 0: floor glow only.")]
        [Range(0f, 1f)]
        [SerializeField] private float sunbeamHaze = 0.22f;
        [Tooltip("How strong the glow on the floor is. Raise it on a pale floor, where warm light " +
                 "shows less.")]
        [Range(0.2f, 2.5f)]
        [SerializeField] private float sunbeamGlow = 1f;

        [Header("Guiding the eye")]
        [Tooltip("Switches nobody stands on glow faintly and breathe, so they read as something to step on.")]
        [SerializeField] private bool switchIdleGlow = true;
        [Tooltip("Colour of the glow put on the cell of the next move when a hint is shown " +
                 "(the H key, or on its own after the player has been still for a while).")]
        [SerializeField] private Color hintColor = new Color(1f, 0.97f, 0.85f);
        [Tooltip("Seconds the hint glow stays.")]
        [SerializeField] private float hintSeconds = 3.5f;
        [Tooltip("A faint see-through copy of the object a goal spot waits for stands on that spot, " +
                 "so the player can tell which thing goes where. It goes when the thing arrives.")]
        [SerializeField] private bool spotGhosts = true;
        [SerializeField] private Color spotGhostColor = new Color(0.86f, 0.95f, 1f, 0.7f);

        [Header("Memories")]
        [Tooltip("Height at which a memory floats above the floor, in cells.")]
        [SerializeField] private float memoryHover = 0.25f;
        [Tooltip("How far it bobs up and down around that height, in cells.")]
        [SerializeField] private float memoryBob = 0.06f;
        [Tooltip("Bobs per second.")]
        [SerializeField] private float memoryBobSpeed = 0.8f;
        [Tooltip("Turning speed, in degrees per second.")]
        [SerializeField] private float memorySpin = 45f;
        [Tooltip("A small warm light under the memory. Off by default: in the rooms it read as a " +
                 "halo on the walls, and the floating already makes the memory easy to spot.")]
        [SerializeField] private bool memoryGlow = false;
        [SerializeField] private Color memoryGlowColor = new Color(1.00f, 0.82f, 0.45f);
        [SerializeField] private float memoryGlowIntensity = 0.35f;
        [Tooltip("How far the glow reaches, in cells.")]
        [SerializeField] private float memoryGlowRange = 0.6f;

        [Header("Door guard")]
        [Tooltip("Art set key of a character who stands in front of the exit " +
                 "with its Idle clip while the exit is closed. When the exit opens it plays its Done " +
                 "clip and steps aside to let her through. Empty: no guard.")]
        [SerializeField] private string doorGuard = "";
        [Tooltip("How far from the middle of the exit cell the guard stands, towards the door, in cells. " +
                 "0.5 is the doorway itself; less puts him inside the room, where the camera sees him; " +
                 "more puts him outside, where the room's own wall may hide him.")]
        [SerializeField] private float doorGuardDistance = 0.8f;
        [Tooltip("How far the guard stands along the wall from the middle of the exit cell, in cells, " +
                 "for a room whose door is not straight behind that cell. Positive goes towards higher " +
                 "column numbers on a wall along a row, higher row numbers on a wall along a column.")]
        [SerializeField] private float doorGuardSideways = 0f;
        [Tooltip("How far the guard steps to the side once the exit is open, in cells.")]
        [SerializeField] private float doorGuardStepAside = 0.9f;
        [Tooltip("Seconds the step aside takes. It starts when the Done clip is half way through.")]
        [SerializeField] private float doorGuardStepSeconds = 0.6f;

        [Header("Inner doors")]
        [Tooltip("Art set key of the door put on door cells other than the exit (L3's door that " +
                 "waits for brush strokes). It swings open on its hinge when the rules open it, and " +
                 "shuts again if an undo closes it. Empty: the old blue tile.")]
        [SerializeField] private string innerDoor = "";
        [Tooltip("How far the door swings open, in degrees. Negative swings it the other way.")]
        [SerializeField] private float innerDoorOpenAngle = 100f;
        [Tooltip("Seconds a full swing takes. The exit door uses it too.")]
        [SerializeField] private float innerDoorSwingSeconds = 0.7f;
        [Tooltip("On: the Inner Door model is something that blocks the way (a pile of boxes) instead " +
                 "of a door. It stands in the middle of the door cell and shrinks away when the rules " +
                 "open the door, in the time a swing takes; an undo brings it back.")]
        [SerializeField] private bool innerDoorIsPile = false;

        [Tooltip("Give an inner door that stands where the room model has no frame (a gap between " +
                 "furniture) a casing of its own, so it does not stand loose in the room.")]
        [SerializeField] private bool doorCasing = true;
        [Tooltip("How see-through an inner door's leaf gets while she stands in its doorway or next " +
                 "to it. The leaf swings towards the camera and would hide her. 1 = always solid.")]
        [Range(0f, 1f)]
        [SerializeField] private float innerDoorPassAlpha = 0.3f;
        [Tooltip("Seconds the leaf takes to fade out or back in.")]
        [SerializeField] private float innerDoorFadeSeconds = 0.15f;

        [Header("Exit door")]
        [Tooltip("Art set key of a door hung in the doorway of the exit (L4's door at row 0, " +
                 "column 2). It swings open when the room is done and shuts again if an undo " +
                 "undoes that. Empty: no door.")]
        [SerializeField] private string exitDoor = "";
        [Tooltip("How far the doorway is from the middle of the exit cell, towards the outside, in " +
                 "cells. 0.5 is the edge of the grid; some room models have their wall further out.")]
        [SerializeField] private float exitDoorDistance = 0.5f;
        [Tooltip("How far it swings open, in degrees. Negative swings it the other way.")]
        [SerializeField] private float exitDoorOpenAngle = -100f;
        [Tooltip("Names of objects inside the room model to switch off while the game runs: a door " +
                 "the artist left shut in the doorway, now that the puzzle hangs its own there.")]
        [SerializeField] private List<string> hideRoomObjects = new List<string>();
        [Tooltip("Hang every door, the exit's and the ones inside the room, in the nearest door frame " +
                 "of the room model, if one is this close (in cells) to where the level puts it. The " +
                 "leaf the artist may have left in that frame is switched off. 0: no snapping.")]
        [SerializeField] private float doorFrameSnap = 1.5f;

        [Header("Spotlights on the mats")]
        [Tooltip("A blinking spotlight over every mat a follower has to be put on (L3's dishes and " +
                 "laundry). It goes out once its follower is there, and comes back on an undo.")]
        [SerializeField] private bool matSpotlights = false;
        [SerializeField] private Color matSpotColor = new Color(1.00f, 0.88f, 0.60f);
        [SerializeField] private float matSpotIntensity = 40f;
        [Tooltip("Height of the light above the mat, in cells.")]
        [SerializeField] private float matSpotHeight = 2.2f;
        [Tooltip("Width of the cone, in degrees.")]
        [SerializeField] private float matSpotAngle = 32f;
        [Tooltip("Blinks per second.")]
        [SerializeField] private float matSpotBlinkSpeed = 1.2f;

        [Header("Painting stands")]
        [Tooltip("Colour of the symbol on the floor in front of a painting stand, which says " +
                 "which painting belongs there. The artists drew it in the carpet's own red.")]
        [SerializeField] private Color standSymbolColor = new Color(0.98f, 0.86f, 0.55f);
        [Tooltip("Materials of a stand model whose name starts with this are the symbol. Empty: leave the stands alone.")]
        [SerializeField] private string standSymbolMaterial = "red carpet";
        [Tooltip("How many times bigger the stand's floor symbol is drawn than the model has it. 1: as modelled.")]
        [SerializeField] private float standSymbolScale = 1f;
        [Tooltip("The artist doubled the plate with the symbol on top of the paintings (painting1-4, " +
                 "1/12), but the stand models with their painting still have the old small one. A plate " +
                 "under 30% of its frame's width is drawn this many times bigger, growing upwards from " +
                 "its lower edge, so every painting looks the same. 1: leave them as modelled. Needs the " +
                 "models imported with Read/Write on.")]
        [SerializeField] private float paintingSymbolScale = 2f;

        [Header("Props")]
        [Tooltip("Models put on cells for looks only, such as blocked cells the room model left " +
                 "empty. The rules never see them. Art set key, cell and a turn in degrees.")]
        [SerializeField] private List<CellProp> cellProps = new List<CellProp>();

        [Tooltip("Name of a material of the room model to paint over, such as tiles the artist " +
                 "marked while modelling. Only meshes that also use the material below are touched, " +
                 "and only while the game runs; the model and its materials stay as they are.")]
        [SerializeField] private string paintOverModelMaterial = "";
        [Tooltip("The material of the same mesh that takes its place, usually the plain floor.")]
        [SerializeField] private string paintOverWith = "";

        [Tooltip("Cells where the room model has a hole in its floor but the puzzle needs floor " +
                 "(x = row, y = column). A plain tile is laid over each one.")]
        [SerializeField] private List<Vector2Int> floorPatches = new List<Vector2Int>();
        [Tooltip("Name of the room model's floor material to give the patches, so they match the tiles around them.")]
        [SerializeField] private string floorPatchMaterial = "";
        [Tooltip("Height of the room's floor above the grid, in metres.")]
        [SerializeField] private float floorPatchTop = 0.03f;

        // One line of the Cell Props list. Public only so Unity can serialize it.
        [Serializable]
        public class CellProp
        {
            public int row;
            public int column;
            public string artKey;
            public float yaw;
        }

        [Header("Switches")]
        [Tooltip("Draw each switch as a small floor button with an arrow, show which line it moves " +
                 "while Felicity stands on it, and light a line up while it slides. Off: the old " +
                 "yellow tiles.")]
        [SerializeField] private bool switchButtons = true;
        [Tooltip("Art set keys of the artists' switch tile, up and pressed. Their arrow is turned " +
                 "along the line the switch moves. If the art set has no such models the switch is " +
                 "drawn from primitives, as before.")]
        [SerializeField] private string switchModelOff = "switch_off";
        [SerializeField] private string switchModelOn = "switch_on";
        [Tooltip("Extra turn of the switch models, in degrees, if their arrow points the wrong way.")]
        [SerializeField] private float switchModelYaw = 0f;
        [SerializeField] private Color switchPlateColor = new Color(0.62f, 0.48f, 0.28f);
        [SerializeField] private Color switchButtonColor = new Color(1.00f, 0.80f, 0.35f);
        [SerializeField] private Color switchArrowColor = new Color(0.24f, 0.18f, 0.12f);
        [Tooltip("The button blinks in this colour when the line cannot move.")]
        [SerializeField] private Color switchBlockedColor = new Color(0.90f, 0.20f, 0.18f);
        [Tooltip("Outline of the cells a switch will move, shown while she stands on it.")]
        [SerializeField] private Color linePreviewColor = new Color(1.00f, 0.86f, 0.50f);
        [Tooltip("Outline of a line while it slides.")]
        [SerializeField] private Color lineShiftColor = new Color(1.00f, 0.97f, 0.86f);
        [Tooltip("Draw the line outlines as light: unlit strips with a soft halo and a faint fill, " +
                 "pulsing while she stands on the switch. Off: plain strips that take the room's lighting.")]
        [SerializeField] private bool lineGlow = true;
        [Tooltip("Width of the halo around each outline strip, in cells.")]
        [SerializeField] private float lineHaloWidth = 0.34f;
        [Tooltip("Seconds for one breath of the outline while she stands on a switch.")]
        [SerializeField] private float linePulseSeconds = 1.4f;

        [Header("Covered objects")]
        [Tooltip("Name of the cloth mesh inside the art set's \"sheet\" model. Everything else in that " +
                 "model is left out when the sheet is laid over another object.")]
        [SerializeField] private string sheetMeshName = "sentoni";

        [Header("Turning")]
        [Tooltip("Art set key whose clips are her turns on the spot. Lean Left: a quarter turn to her " +
                 "left. Lean Right: to her right. Done: turning right round.")]
        [SerializeField] private string avatarTurnKey = "felicity";
        [Tooltip("Seconds a turn on the spot takes before she walks on; the clip is sped up to fit. " +
                 "0: no turn clip, she swings round while she walks.")]
        [SerializeField] private float turnSeconds = 0f;
        [Tooltip("Smallest change of direction, in degrees, that plays a turn clip.")]
        [SerializeField] private float turnClipFrom = 60f;
        [Tooltip("On: the clip itself swings her body round, and she is only snapped to the new " +
                 "direction when it ends. Off: the clip is a shuffle on the spot and the view turns her.")]
        [SerializeField] private bool turnClipRotatesBody = true;

        [Tooltip("Fastest a follower with a walk clip (the cat) turns to face her, in degrees a second.")]
        [SerializeField] private float walkerTurnSpeed = 260f;
        [Tooltip("How soon that turn slows down as it lines up with her. Lower: a longer, softer finish.")]
        [SerializeField] private float walkerTurnEase = 5f;

        [Header("Object motion")]
        [Tooltip("Small motions that make the objects feel handled, as in the prototype: a thing she " +
                 "picks up squashes, rises and shrinks away; one that stops after a slide squashes " +
                 "and springs back; one that leaves a line at one end shrinks and pops out at the " +
                 "other; one that appears grows from nothing. Off: they slide and vanish plainly.")]
        [SerializeField] private bool objectMotion = true;
        [Tooltip("How far a landing object flattens, as a part of its size. The prototype used 0.06.")]
        [Range(0f, 0.3f)] [SerializeField] private float landSquash = 0.18f;
        [Tooltip("Seconds a landing squash takes, down and back.")]
        [SerializeField] private float landSquashSeconds = 0.24f;
        [Tooltip("Art set key of the dust the artists made: a particle system that puffs as its parent " +
                 "moves. A heavy object trails it while a line slides it along. Empty: no dust.")]
        [SerializeField] private string slideDustKey = "dust";
        [Tooltip("How far she leans into a wall or a piece of furniture when a step is refused, in " +
                 "cells, before she rocks back. 0: nothing happens, as if the key was not read.")]
        [SerializeField] private float bumpDistance = 0.14f;
        [Tooltip("Colour of the burst of light when she takes a memory.")]
        [SerializeField] private Color memoryFlashColor = new Color(1.00f, 0.78f, 0.92f);
        [Tooltip("How far a picked-up object rises while it shrinks away, in cells.")]
        [SerializeField] private float pickupRise = 0.8f;

        [Header("Movement")]
        [Tooltip("Seconds for a step in which she does not walk herself (a line shifting, " +
                 "a door opening), and for every step when Avatar Speed is 0.")]
        [SerializeField] private float moveSeconds = 0.18f;
        [Tooltip("Her walking speed on the grid, in world units per second. Every room uses the " +
                 "same value so the puzzles feel alike. 0 = use Move Seconds instead.")]
        [SerializeField] private float avatarSpeed = 3.5f;
        [Tooltip("How many times faster she crosses a cell while the run key is held. " +
                 "1 = the run key does nothing in this room.")]
        [SerializeField] private float runSpeedFactor = 1.6f;
        [Tooltip("How fast the avatar turns to face her step, in degrees per second.")]
        [SerializeField] private float turnSpeed = 1080f;
        [Tooltip("On: she keeps the height she had when she stepped onto the grid (the game's own " +
                 "movement already put her feet on the floor). Off: her pivot is placed on the grid plane.")]
        [SerializeField] private bool keepAvatarHeight = true;
        [Tooltip("Added to her height either way, in world units.")]
        [SerializeField] private float avatarLift = 0f;
        [Tooltip("On a switch she stands on its tile: raised by the tile's height plus this, in world units.")]
        [SerializeField] private float switchStandMargin = 0.08f;
        [Tooltip("Seconds she takes to walk from wherever she is onto the start cell. " +
                 "Only used when Avatar Speed is 0.")]
        [SerializeField] private float walkInSeconds = 0.6f;

        /// <summary>True while the avatar is moving between cells. Drive the walk animation with it.</summary>
        public event Action<bool> AvatarWalking;
        /// <summary>True while she runs between cells instead of walking. Never true unless she is walking.</summary>
        public event Action<bool> AvatarRunning;
        /// <summary>
        /// Asked at the start of every step she walks: is the run key down?
        /// The view reads no keys itself. Left unset, she always walks.
        /// </summary>
        public Func<bool> WantsRun;
        /// <summary>One puzzle event was just shown (a line shifted, something was collected...).</summary>
        public event Action<PuzzleEvent> EventShown;
        /// <summary>
        /// One accepted action is about to be shown: the room before it and
        /// after it. For listeners that need more than the event list says,
        /// e.g. which object lost its sheet or landed on its spot.
        /// </summary>
        public event Action<PuzzleState, PuzzleState> StepShown;
        /// <summary>
        /// The exit opened (true) or closed again (false), e.g. after an undo.
        /// Raised once when the room is built if it starts open. Only for rooms
        /// that have an exit cell.
        /// </summary>
        public event Action<bool> ExitStateChanged;
        /// <summary>
        /// The exit door starts to swing open (true) or shut again (false).
        /// Unlike ExitStateChanged this follows the door you see: it waits until
        /// she reaches the exit. Not raised while the room is first drawn, nor
        /// for the final shut once she has left (ShutExitDoor).
        /// </summary>
        public event Action<bool> ExitDoorSwinging;
        /// <summary>The player tried something that is not allowed. The argument is the action she tried.</summary>
        public event Action<char> Blocked;
        /// <summary>A hint was asked for: the next action, or null when off the solution path.</summary>
        public event Action<char?> Hinted;

        private PuzzleEngine engine;
        private PuzzleState shown;          // the state currently on screen
        private Transform root;             // parent of everything Build() makes; destroyed by ClearRoom()
        // The keys below are object indices into level.objects, as the engine uses them.
        private readonly Dictionary<int, GameObject> objectViews = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, GameObject> sheets = new Dictionary<int, GameObject>();            // covered objects only
        private readonly Dictionary<int, GameObject> frameContentViews = new Dictionary<int, GameObject>(); // the painting a frame holds
        private readonly HashSet<int> obstacleObjects = new HashSet<int>(); // may be hidden in model furniture
        private readonly List<MemoryView> memoryViews = new List<MemoryView>(); // floating, glowing memories
        private readonly Dictionary<int, ClipPlayer> clipPlayers = new Dictionary<int, ClipPlayer>(); // objects with clips
        private Transform guard;            // the door guard's holder, null when the room has none
        private ClipPlayer guardClips;
        private Vector3 guardRest, guardAside; // where he blocks the door, and where he lets her by
        private Coroutine guardMove;
        private readonly Dictionary<Cell, SwitchView> switchViews = new Dictionary<Cell, SwitchView>(); // by the switch's cell
        private readonly Dictionary<string, GameObject> lineGlows = new Dictionary<string, GameObject>(); // per line id
        private readonly Dictionary<string, float> lineGlowUntil = new Dictionary<string, float>();   // Time.time the glow goes off
        private readonly Dictionary<Color, Material> markerMaterials = new Dictionary<Color, Material>(); // see Shape()
        private SwitchView previewing;      // the switch whose line is outlined right now
        private GlowLook previewLook, shiftLook; // materials of the glowing outlines, animated in AnimateLineLight
        private GlowLook sunLook;                // the column of light, animated in AnimateLineLight
        private GlowLook idleLook, hintLook;     // resting switches, and the cell a hint points at
        private readonly Dictionary<Cell, GameObject> switchIdle = new Dictionary<Cell, GameObject>();
        private GameObject hintMarker;
        private float hintShownAt = -100f;
        private Material sunHaze;                // the shaft between the window and the floor
        private float shiftFlashAt = -10f;  // Time.time a line last started to slide
        private static Mesh glowStrip;      // flat quad, u across its width, shared by every glow piece
        private static Texture2D haloFade;  // bright in the middle of u, clear at both edges

        // One switch on the floor: its button (pressed and blinked), and the
        // outline of the cells it moves, shown while she stands on it.
        private sealed class SwitchView
        {
            public Transform button;
            public float buttonRestY;
            public Material buttonMaterial;
            public GameObject preview;
            public Coroutine motion;
            public GameObject modelOff, modelOn; // the artists' tile; null when drawn from primitives
        }

        // What makes a memory float: the model inside the object's holder (the
        // holder itself is moved by the puzzle and must stay on its cell), the
        // place the model was put at, and its glow.
        private sealed class MemoryView
        {
            public int index;
            public Transform model;
            public Vector3 rest;
            public Light glow;
            public float phase;
        }
        private HashSet<int> furnitureLookup;                         // modelFurnitureCells, for quick tests
        private Transform avatar;           // the game's player, while attached
        private readonly List<Coroutine> landings = new List<Coroutine>(); // squashes still springing back
        private Coroutine bump;             // her lean into something that would not let her through
        private readonly List<SheetFling> flings = new List<SheetFling>(); // sheets in the air right now
        private static Texture2D ringFade;  // a soft ring, for the memory's burst of light
        private readonly Dictionary<int, ParticleSystem> dustTrails = new Dictionary<int, ParticleSystem>(); // made the first time an object slides
        private Vector3 stairTileScale = Vector3.one; // size of those tiles at rest
        private Coroutine stairsClosing;    // the dark tiles over the stair cells shrinking away
        private PlayableGraph turnGraph;    // plays a turn clip over her own animator; valid only during a turn
        private float avatarFloorY;         // her world height when she was handed over
        private GameObject exitClosedFrame; // outline of the exit cell while it is closed
        private GameObject exitOpenFrame;   // and once it is open; its material breathes
        private Material exitOpenMaterial;  // its own, so the breathing touches nothing else
        private bool? exitReported;         // last state sent through ExitStateChanged, null = none yet
        private bool guardLetsBy;           // the door guard has stepped aside
        private readonly List<Transform> innerDoorHinges = new List<Transform>();
        private readonly List<FadingDoor> fadingDoors = new List<FadingDoor>();
        private readonly List<Transform> innerPiles = new List<Transform>();
        private readonly HashSet<Transform> usedDoorFrames = new HashSet<Transform>();  // one door per frame
        private readonly Dictionary<Transform, float> doorSwingSide = new Dictionary<Transform, float>(); // +1 or -1 per hinge, see HangDoor
        private float exitDoorOut;                      // how far out from the exit cell the exit door really stands, in cells
        private readonly Dictionary<int, GameObject> coveredBodies = new Dictionary<int, GameObject>(); // hidden while the artists' draped model stands in
        private readonly List<MatSpot> matSpots = new List<MatSpot>();
        private sealed class SpotGhost { public Cell cell; public string kind; public GameObject ghost; }
        private readonly List<SpotGhost> ghosts = new List<SpotGhost>();
        private Material ghostMaterial;     // shared by every ghost; its alpha breathes
        private readonly Dictionary<int, StandView> standViews = new Dictionary<int, StandView>(); // by frame object index

        // A painting stand as the artists made it: the bare stand, the same
        // stand with the painting it is meant for, and every other painting
        // of the room standing loose on it for when the player hangs a wrong one.
        private sealed class StandView
        {
            public GameObject empty, full;
            public int ownPainting = -1;
            public readonly Dictionary<int, GameObject> loose = new Dictionary<int, GameObject>();
        }
        private readonly List<GameObject> stairVoidTiles = new List<GameObject>(); // dark tiles over the cells the stairs will fill
        private Transform exitDoorHinge;
        private float exitDoorAngle, exitDoorTarget;
        private bool exitDoorShut;                      // she is out: it stays shut whatever the state says

        // A mat and the light that marks it.
        private class MatSpot
        {
            public Light light;
            public int follower;   // object index of the follower this mat waits for
            public Cell cell;
        }
        private float innerDoorAngle, innerDoorTarget; // all inner doors swing together, the rules open them together
        private Coroutine walkIn;           // the walk onto the start cell, or out of the room; null when idle
        private bool walking;               // the walk animation is currently on
        private bool running;               // ... and it is the run, not the walk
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

        // Same pace as a step on the grid. With the CharacterController on she
        // is moved through it (Move), so the team's triggers on the way fire.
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
            StopTurnClip();
            StopBump();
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
            if (!on) SetRunning(false);
        }

        private void SetRunning(bool on)
        {
            if (running == on) return;
            running = on;
            AvatarRunning?.Invoke(on);
        }

        // Nothing here moves her: steps are driven by Animate(). Update only
        // handles what runs on its own clock.
        private void Update()
        {
            if (walking && walkStopAt >= 0f && Time.time >= walkStopAt) SetWalking(false);
            AnimateMemories();
            UpdateLineGlows();
            WalkersWatchHer();
            AnimateLineLight();
            BreatheExit();
            SwingDoors();
            FadeDoors();
            BlinkMatSpotlights();
            foreach (var clips in clipPlayers.Values) clips.Tick();
            guardClips?.Tick();
        }

        // ------------------------------------------------------------ switches
        // A switch is a small plate with a button and an arrow along the line it
        // moves (the artists' tile where the art set has one), so it reads as
        // a thing in the room. Standing on it outlines the cells it will move,
        // with arrows the way they will go, so the player can see what a press
        // does before pressing. Whenever a line slides, its cells are outlined
        // for a moment. Both outlines are drawn as light (see Line light).
        // All of it is picture only: the rules never look at it.

        // Builds the switch on a cell. False when the level has no switch there
        // (a stray 'S' in the terrain), so the caller draws the old tile.
        private bool BuildSwitch(LevelData level, Cell cell)
        {
            SwitchDef def = null;
            foreach (var s in level.switches) if (s.cell == cell) { def = s; break; }
            if (def == null || !level.lines.TryGetValue(def.line, out LineDef line)) return false;

            var holder = new GameObject($"Switch {cell.r},{cell.c}").transform;
            holder.SetParent(root, false);
            holder.localPosition = CellToLocal(cell);

            Vector3 d = LineDirection(line, def.dir);
            var view = BuildSwitchModels(holder, d);
            if (view == null) view = BuildSwitchShapes(holder, d);

            // What she will move: the line, the second one of a double switch,
            // and the line that answers every press in rooms that have one (the
            // colleague in the Office, the drawers on the last floor). Without
            // it a press would move a line the outline never showed.
            view.preview = new GameObject($"Preview {cell.r},{cell.c}");
            view.preview.transform.SetParent(root, false);
            OutlineCells(view.preview.transform, line.cells, linePreviewColor, d, PreviewLook);
            if (!string.IsNullOrEmpty(def.line2) && level.lines.TryGetValue(def.line2, out LineDef second))
                OutlineCells(view.preview.transform, second.cells, linePreviewColor, LineDirection(second, def.dir), PreviewLook);
            if (level.rules.responder.HasValue && level.lines.TryGetValue(level.rules.responder.Value.line, out LineDef answer)
                && answer.id != def.line && answer.id != def.line2)
                OutlineCells(view.preview.transform, answer.cells, linePreviewColor, LineDirection(answer, level.rules.responder.Value.dir), PreviewLook);
            view.preview.SetActive(false);

            // A faint breathing square on the switch while nobody stands on it.
            if (switchIdleGlow && (idleLook ??= MakeGlowLook(linePreviewColor)) != null)
            {
                var idle = new GameObject($"Switch idle {cell.r},{cell.c}");
                idle.transform.SetParent(root, false);
                GlowOutline(idle.transform, new List<Cell> { cell }, null, idleLook);
                switchIdle[cell] = idle;
            }

            switchViews[cell] = view;
            MeasureSwitchTop(cell, holder);
            return true;
        }

        // How far the switch's tile stands above the floor, so she can stand on
        // top of it instead of with her feet sunk inside it.
        private readonly Dictionary<Cell, float> switchTop = new Dictionary<Cell, float>();

        private void MeasureSwitchTop(Cell cell, Transform holder)
        {
            float floor = transform.TransformPoint(CellToLocal(cell)).y;
            float top = floor;
            foreach (var r in holder.GetComponentsInChildren<Renderer>())
                if (!r.name.StartsWith("Glow")) top = Mathf.Max(top, r.bounds.max.y);
            switchTop[cell] = top - floor;
        }

        // The artists' switch: one tile with an arrow, in an "up" and a
        // "pressed" version. Both sit on the cell and only one shows at a
        // time. Their arrow points along -X once imported, so the holder is
        // turned until that lies along the line's direction. Null when the
        // art set does not have the models.
        private SwitchView BuildSwitchModels(Transform holder, Vector3 d)
        {
            if (art == null) return null;
            var off = art.FindByKey(switchModelOff);
            var on = art.FindByKey(switchModelOn);
            if (off == null || off.model == null || on == null || on.model == null) return null;

            var turned = new GameObject("Model").transform;
            turned.SetParent(holder, false);
            turned.localRotation = Quaternion.Euler(0f, Mathf.Atan2(d.z, -d.x) * Mathf.Rad2Deg + switchModelYaw, 0f);

            var offHolder = new GameObject("Up").transform;
            offHolder.SetParent(turned, false);
            PlaceModel(off, offHolder);
            var onHolder = new GameObject("Pressed").transform;
            onHolder.SetParent(turned, false);
            PlaceModel(on, onHolder);
            onHolder.gameObject.SetActive(false);
            return new SwitchView { modelOff = offHolder.gameObject, modelOn = onHolder.gameObject };
        }

        // The stand-in from before the art arrived: plate, button and arrow.
        private SwitchView BuildSwitchShapes(Transform holder, Vector3 d)
        {
            // A cylinder primitive is two units tall, hence the halved heights.
            var plate = Shape(PrimitiveType.Cylinder, "Plate", switchPlateColor, holder);
            plate.localScale = new Vector3(0.62f, 0.025f, 0.62f);
            plate.localPosition = new Vector3(0f, 0.025f, 0f);

            var button = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            button.name = "Button";
            Destroy(button.GetComponent<Collider>());
            button.transform.SetParent(holder, false);
            button.transform.localScale = new Vector3(0.26f, 0.035f, 0.26f);
            button.transform.localPosition = new Vector3(0f, 0.085f, 0f);
            SetColor(button, switchButtonColor); // its own material: it blinks alone

            const float top = 0.055f; // just above the plate
            Bar(holder, d * 0.205f + Vector3.up * top, d, 0.13f, 0.035f, switchArrowColor);
            Chevron(holder, d * 0.29f + Vector3.up * top, d, 0.12f, 0.035f, switchArrowColor);

            return new SwitchView
            {
                button = button.transform,
                buttonRestY = button.transform.localPosition.y,
                buttonMaterial = button.GetComponent<Renderer>().sharedMaterial,
            };
        }

        // One hidden outline per line, switched on while that line slides,
        // whatever moved it (a switch, a pickup, the colleague, the workers).
        private void BuildLineGlows(LevelData level)
        {
            foreach (var kv in level.lines)
            {
                var glow = new GameObject($"Line glow {kv.Key}");
                glow.transform.SetParent(root, false);
                OutlineCells(glow.transform, kv.Value.cells, lineShiftColor, null, ShiftLook);
                glow.SetActive(false);
                lineGlows[kv.Key] = glow;
            }
        }

        // The way a line's contents travel for a given switch direction, in
        // grid space: a row moves along the columns (+X), a column along the
        // rows, and row + 1 lies at -Z.
        private static Vector3 LineDirection(LineDef line, int dir) =>
            line.axis == "row" ? new Vector3(dir, 0f, 0f) : new Vector3(0f, 0f, -dir);

        // Outlines the line of the switch she stands on, if any; hides the previous one.
        private void ShowSwitchPreview(Cell player)
        {
            switchViews.TryGetValue(player, out var now);
            // The resting glow is off on the switch she stands on, where the
            // line's outline takes over.
            foreach (var kv in switchIdle) if (kv.Value != null) kv.Value.SetActive(kv.Key != player);
            if (now == previewing) return;
            if (previewing != null && previewing.preview != null) previewing.preview.SetActive(false);
            previewing = now;
            if (previewing != null) previewing.preview.SetActive(true);
        }

        // Called once at the start of a step: presses the button she stands on
        // and lights up every line the step's events say has moved.
        private void ShowSwitchFeedback(PuzzleState before, IReadOnlyList<PuzzleEvent> events)
        {
            // The outline would lag behind if she walks off; ShowInstant puts
            // the right one back when the step ends.
            ShowSwitchPreview(new Cell(-1, -1));

            bool pressed = false;
            float until = Time.time + moveSeconds + 0.35f;
            foreach (var e in events)
            {
                if (e.type == PuzzleEventType.Shift) pressed = true;
                bool slides = e.type == PuzzleEventType.Shift || e.type == PuzzleEventType.EventShift ||
                              e.type == PuzzleEventType.Responder || e.type == PuzzleEventType.Workers;
                if (slides && e.id != null && lineGlows.ContainsKey(e.id))
                {
                    lineGlowUntil[e.id] = until;
                    shiftFlashAt = Time.time;
                }
            }
            if (pressed && switchViews.TryGetValue(before.player, out var sw)) RunSwitchMotion(sw, PressButton(sw));
        }

        // Lines stay outlined until the time set in ShowSwitchFeedback.
        private void UpdateLineGlows()
        {
            foreach (var kv in lineGlows)
            {
                bool on = lineGlowUntil.TryGetValue(kv.Key, out float until) && Time.time < until;
                if (kv.Value != null && kv.Value.activeSelf != on) kv.Value.SetActive(on);
            }
        }

        // Whatever trails behind her on its own feet keeps its eyes on her:
        // it turns towards her wherever she stands, also between steps.
        // Once it is home it stays as it lay down.
        private void WalkersWatchHer()
        {
            if (avatar == null || shown == null) return;
            foreach (var kv in clipPlayers)
            {
                if (kv.Value.walk == null || !shown.followers.Contains(kv.Key)) continue;
                if (!objectViews.TryGetValue(kv.Key, out var body) || !body.activeInHierarchy) continue;
                Vector3 toHer = avatar.position - body.transform.position;
                toHer.y = 0f;
                if (toHer.sqrMagnitude < 0.01f) continue;
                // An animal does not swivel like a turntable. It comes round
                // quickly at first and settles as it lines up with her, and
                // it takes steps on the spot while it does, so the feet move
                // with the body instead of sliding over the floor.
                Quaternion want = Quaternion.LookRotation(toHer);
                float off = Quaternion.Angle(body.transform.rotation, want);
                if (off < 0.5f) continue;
                float pace = Mathf.Clamp(off * walkerTurnEase, 40f, walkerTurnSpeed);
                body.transform.rotation = Quaternion.RotateTowards(body.transform.rotation, want, pace * Time.deltaTime);
                if (off > 12f) kv.Value.Walk(Time.time + 0.12f);
            }
        }

        // A press and a blink can overlap on the same button; the newer one wins.
        private void RunSwitchMotion(SwitchView sw, IEnumerator motion)
        {
            if (sw.motion != null) StopCoroutine(sw.motion);
            ResetButton(sw);
            sw.motion = StartCoroutine(motion);
        }

        // Back to rest, whatever a press or a blink left behind.
        private void ResetButton(SwitchView sw)
        {
            ShowPressed(sw, false);
            if (sw.button == null) return;
            var p = sw.button.localPosition;
            sw.button.localPosition = new Vector3(p.x, sw.buttonRestY, p.z);
            sw.buttonMaterial.color = switchButtonColor;
        }

        // Model switches only: swaps the "up" tile for the "pressed" one.
        private static void ShowPressed(SwitchView sw, bool pressed)
        {
            if (sw.modelOff == null) return;
            sw.modelOff.SetActive(!pressed);
            sw.modelOn.SetActive(pressed);
        }

        // Down quickly, a short hold, back up a little slower.
        private IEnumerator PressButton(SwitchView sw)
        {
            if (sw.modelOff != null)
            {
                ShowPressed(sw, true);
                yield return new WaitForSeconds(0.3f);
                ShowPressed(sw, false);
                sw.motion = null;
                yield break;
            }
            const float depth = 0.025f, down = 0.07f, hold = 0.06f, up = 0.14f;
            for (float t = 0f; t < down + hold + up && sw.button != null; t += Time.deltaTime)
            {
                float k = t < down ? t / down : t < down + hold ? 1f : 1f - (t - down - hold) / up;
                var p = sw.button.localPosition;
                sw.button.localPosition = new Vector3(p.x, sw.buttonRestY - depth * k, p.z);
                yield return null;
            }
            ResetButton(sw);
            sw.motion = null;
        }

        // Three short red blinks.
        private IEnumerator BlinkButton(SwitchView sw)
        {
            // The models cannot turn red; a blocked press flickers instead.
            for (int i = 0; i < 3 && sw.modelOff != null; i++)
            {
                ShowPressed(sw, true);
                yield return new WaitForSeconds(0.07f);
                ShowPressed(sw, false);
                yield return new WaitForSeconds(0.07f);
            }
            for (int i = 0; i < 3 && sw.button != null; i++)
            {
                sw.buttonMaterial.color = switchBlockedColor;
                yield return new WaitForSeconds(0.1f);
                sw.buttonMaterial.color = switchButtonColor;
                yield return new WaitForSeconds(0.08f);
            }
            sw.motion = null;
        }

        // A thin frame round every cell of a line, with an arrow in each one
        // when a direction is given.
        private void OutlineCells(Transform parent, List<Cell> cells, Color color, Vector3? direction, GlowLook look = null)
        {
            const float y = 0.012f, edge = 0.44f, width = 0.04f;
            if (look != null)
            {
                GlowOutline(parent, cells, direction, look);
                return;
            }
            foreach (var cell in cells)
            {
                Vector3 c = CellToLocal(cell, y);
                Bar(parent, c + new Vector3(0f, 0f, edge), Vector3.right, 0.92f, width, color);
                Bar(parent, c + new Vector3(0f, 0f, -edge), Vector3.right, 0.92f, width, color);
                Bar(parent, c + new Vector3(edge, 0f, 0f), Vector3.forward, 0.92f, width, color);
                Bar(parent, c + new Vector3(-edge, 0f, 0f), Vector3.forward, 0.92f, width, color);
                if (direction.HasValue) Chevron(parent, c + direction.Value * 0.12f, direction.Value, 0.2f, 0.05f, color);
            }
        }

        // ------------------------------------------------------------ line light
        // The outline of a line drawn as light rather than paint. Three layers
        // per cell, each with its own material so they can breathe apart:
        // a faint fill over the tile, a soft halo along every edge, and the
        // bright strip itself on top. All of them use Sprites/Default, which
        // ignores the room's lights and shadows (the colour stays clean in a
        // dark corner) and is always in the build, so the web version has it.
        private sealed class GlowLook
        {
            public Color color;
            public Material core, halo, fill;
        }

        private GlowLook PreviewLook => lineGlow ? previewLook ??= MakeGlowLook(linePreviewColor) : null;
        private GlowLook ShiftLook => lineGlow ? shiftLook ??= MakeGlowLook(lineShiftColor) : null;

        private GlowLook MakeGlowLook(Color color)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) return null; // falls back to the plain strips
            Material Make(Texture tex, int queue)
            {
                var m = new Material(shader) { mainTexture = tex, renderQueue = queue, color = color };
                return m;
            }
            return new GlowLook
            {
                color = color,
                fill = Make(Texture2D.whiteTexture, 3000),
                halo = Make(HaloFade, 3001),
                core = Make(Texture2D.whiteTexture, 3002),
            };
        }

        private void GlowOutline(Transform parent, List<Cell> cells, Vector3? direction, GlowLook look)
        {
            const float edge = 0.44f, core = 0.05f, length = 0.92f;
            foreach (var cell in cells)
            {
                Vector3 c = CellToLocal(cell, 0f);
                GlowPiece(parent, c + Vector3.up * 0.014f, Vector3.forward, 0.88f, 0.88f, look.fill);
                foreach (var (offset, along) in new[]
                {
                    (new Vector3(0f, 0f, edge), Vector3.right), (new Vector3(0f, 0f, -edge), Vector3.right),
                    (new Vector3(edge, 0f, 0f), Vector3.forward), (new Vector3(-edge, 0f, 0f), Vector3.forward),
                })
                {
                    GlowPiece(parent, c + offset + Vector3.up * 0.016f, along, lineHaloWidth, length + lineHaloWidth * 0.5f, look.halo);
                    GlowPiece(parent, c + offset + Vector3.up * 0.018f, along, core, length, look.core);
                }
                if (!direction.HasValue) continue;
                Vector3 tip = c + direction.Value * 0.12f + Vector3.up * 0.018f;
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 arm = Quaternion.Euler(0f, 135f * side, 0f) * direction.Value;
                    GlowPiece(parent, tip + arm * 0.1f, arm, lineHaloWidth * 0.7f, 0.26f, look.halo);
                    GlowPiece(parent, tip + arm * 0.1f, arm, 0.06f, 0.2f, look.core);
                }
            }
        }

        // A flat quad lying on the floor: 'width' across, 'length' along 'along'.
        private static void GlowPiece(Transform parent, Vector3 centre, Vector3 along, float width, float length, Material material)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centre;
            go.transform.localRotation = Quaternion.LookRotation(along);
            go.transform.localScale = new Vector3(width, 1f, length);
            go.AddComponent<MeshFilter>().sharedMesh = GlowStrip;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static Mesh GlowStrip
        {
            get
            {
                if (glowStrip != null) return glowStrip;
                glowStrip = new Mesh { name = "Glow strip" };
                glowStrip.vertices = new[]
                {
                    new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f),
                    new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f),
                };
                glowStrip.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
                glowStrip.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
                glowStrip.triangles = new[] { 0, 2, 1, 1, 2, 3 };
                return glowStrip;
            }
        }

        private static Texture2D HaloFade
        {
            get
            {
                if (haloFade != null) return haloFade;
                const int size = 64;
                haloFade = new Texture2D(size, 1, TextureFormat.RGBA32, false)
                {
                    name = "Halo fade", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                };
                for (int i = 0; i < size; i++)
                {
                    float t = 1f - Mathf.Abs((i + 0.5f) / size * 2f - 1f); // 0 at the edges, 1 in the middle
                    haloFade.SetPixel(i, 0, new Color(1f, 1f, 1f, t * t));
                }
                haloFade.Apply();
                return haloFade;
            }
        }

        // The switch outline breathes while she stands on it. A sliding line
        // flares up as it starts to move and settles back while it slides.
        private void AnimateLineLight()
        {
            // The spot ghosts breathe slowly, enough to catch the eye without
            // looking like something the player has to react to right now.
            if (ghostMaterial != null)
            {
                float b = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f / 2.2f);
                ghostMaterial.color = new Color(spotGhostColor.r, spotGhostColor.g, spotGhostColor.b, spotGhostColor.a * (0.7f + 0.3f * b));
            }
            if (previewLook != null)
            {
                float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f / Mathf.Max(0.2f, linePulseSeconds));
                SetGlow(previewLook, 0.85f + 0.15f * breath, 0.45f + 0.40f * breath, 0.08f + 0.12f * breath);
            }
            if (idleLook != null)
            {
                float rest = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f / 2.4f);
                SetGlow(idleLook, 0.45f + 0.45f * rest, 0.30f + 0.40f * rest, 0.06f + 0.12f * rest);
            }
            if (hintLook != null && hintMarker != null)
            {
                float age = Time.time - hintShownAt;
                if (age > hintSeconds) { Destroy(hintMarker); hintMarker = null; }
                else
                {
                    // Quick pulses that fade out towards the end.
                    float fade = Mathf.Clamp01((hintSeconds - age) / 0.8f);
                    float pulse = 0.5f + 0.5f * Mathf.Sin(age * Mathf.PI * 2f / 0.7f);
                    SetGlow(hintLook, (0.6f + 0.4f * pulse) * fade, (0.5f + 0.5f * pulse) * fade, (0.15f + 0.2f * pulse) * fade);
                }
            }
            if (sunLook != null)
            {
                // Slower than the switch outline, like sunlight through moving air.
                float sun = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f / 3.2f);
                SetGlow(sunLook, 0f, (0.55f + 0.25f * sun) * sunbeamGlow, (0.30f + 0.12f * sun) * sunbeamGlow);
                if (sunHaze != null)
                {
                    Color c = windowLightColor;
                    sunHaze.color = new Color(c.r, c.g, c.b, sunbeamHaze * (0.8f + 0.2f * sun));
                }
            }
            if (shiftLook != null)
            {
                float flare = Mathf.Exp(-(Time.time - shiftFlashAt) * 4f);
                SetGlow(shiftLook, 1f, 0.6f + 0.4f * flare, 0.12f + 0.2f * flare);
            }
        }

        private static void SetGlow(GlowLook look, float core, float halo, float fill)
        {
            Color c = look.color;
            look.core.color = new Color(c.r, c.g, c.b, core);
            look.halo.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(halo));
            look.fill.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(fill));
        }

        // An arrow head pointing along 'direction' with its tip at 'tip'.
        private void Chevron(Transform parent, Vector3 tip, Vector3 direction, float armLength, float width, Color color)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 arm = Quaternion.Euler(0f, 135f * side, 0f) * direction;
                Bar(parent, tip + arm * (armLength * 0.5f), arm, armLength, width, color);
            }
        }

        // A flat strip lying on the floor, centred on 'centre', running along 'along'.
        private void Bar(Transform parent, Vector3 centre, Vector3 along, float length, float width, Color color)
        {
            var bar = Shape(PrimitiveType.Cube, "Bar", color, parent);
            bar.localPosition = centre;
            bar.localRotation = Quaternion.LookRotation(along);
            bar.localScale = new Vector3(width, 0.01f, length);
        }

        // A primitive without a collider, sharing one material per colour.
        // The outlines are made of many small pieces; one material each would
        // cost a draw call apiece in the web build.
        private Transform Shape(PrimitiveType type, string name, Color color, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<Renderer>();
            if (!markerMaterials.TryGetValue(color, out var m))
            {
                m = new Material(r.sharedMaterial) { color = color };
                markerMaterials[color] = m;
            }
            r.sharedMaterial = m;
            return go.transform;
        }

        // ------------------------------------------------------------ clips
        // Objects whose art set entry has clips are animated through a small
        // PlayableGraph each, so no Animator Controller asset is needed per
        // model. The graph only drives the model's bones; where the object
        // stands is still decided by the puzzle and moved by Animate().
        private sealed class ClipPlayer
        {
            public Transform model;
            public AnimationClip idle, leanLeft, leanRight, done, walk;
            private float walkUntil;   // Time.time the walk hands back to idle
            private PlayableGraph graph;
            private AnimationPlayableOutput output;
            private AnimationClipPlayable playing;
            private AnimationClip playingClip;
            private bool looping;
            private bool holding;   // a one-shot that stays on its last frame instead of going back to idle

            public ClipPlayer(Animator animator, PuzzleArtSet.Entry entry)
            {
                model = animator.transform;
                idle = entry.idle;
                leanLeft = entry.leanLeft;
                leanRight = entry.leanRight;
                done = entry.done;
                walk = entry.walk;
                graph = PlayableGraph.Create($"Puzzle clips {animator.name}");
                // Game time, so a pause that sets timeScale to 0 also stops them.
                graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                output = AnimationPlayableOutput.Create(graph, "Clips", animator);
                Play(idle, true);
                graph.Play();
            }

            // Starts a clip from its first frame. A clip that neither loops nor holds
            // falls back to idle when it ends (see Tick); hold keeps its last pose.
            public void Play(AnimationClip clip, bool loop, bool hold = false)
            {
                if (clip == null) return;
                if (playing.IsValid()) playing.Destroy();
                playing = AnimationClipPlayable.Create(graph, clip);
                playingClip = clip;
                looping = loop;
                holding = hold;
                output.SetSourcePlayable(playing);
            }

            public float Length(AnimationClip clip) => clip != null ? clip.length : 0f;

            // Home: the "done" clip once, held on its last pose (the cat lying
            // in its basket). Back on the trail, after an undo: idle again.
            public void SetHome(bool home)
            {
                if (done == null) return;
                if (home && playingClip != done) Play(done, false, true);
                else if (!home && playingClip == done) Play(idle, true);
            }

            // Keeps the walk going until 'until'. Called once a step, so with a
            // move key held the walk runs on from cell to cell without a restart.
            public void Walk(float until)
            {
                if (walk == null) return;
                if (playingClip != walk) Play(walk, true);
                walkUntil = until;
            }

            // The imported clips are not marked as looping, so idle is wrapped
            // here, and a side step hands back to idle when it has finished.
            public void Tick()
            {
                if (!playing.IsValid() || playingClip == null) return;
                if (playingClip == walk && Time.time >= walkUntil)
                {
                    Play(idle, true);
                    return;
                }
                if (playing.GetTime() < playingClip.length) return;
                if (looping) playing.SetTime(0);
                else if (holding) return; // a clip that is not looping stays on its last pose
                else if (idle != null) Play(idle, true);
            }

            // A PlayableGraph is not garbage collected; it has to be destroyed by hand.
            public void Destroy()
            {
                if (graph.IsValid()) graph.Destroy();
            }
        }

        // Gives an object its clips when the art set has any for it. The model
        // needs an Animator for the graph to drive; FBX files without a rig do
        // not bring one along.
        private void AddClipPlayer(int index, GameObject holder, PuzzleArtSet.Entry entry)
        {
            if (entry == null || !entry.HasClips || holder.transform.childCount == 0) return;
            var model = holder.transform.GetChild(0).gameObject;
            var animator = model.GetComponentInChildren<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            // Movement belongs to the puzzle. Root motion in a clip would make
            // the model drift off its cell.
            animator.applyRootMotion = false;
            clipPlayers[index] = new ClipPlayer(animator, entry);
        }

        // Left and right are the object's own, read from where its model faces,
        // so the yaw set in the art set is taken into account. A line that wraps
        // round sends the object to the far end, so a jump of more than one
        // cell means the opposite direction.
        //
        // The body leans against the motion. The line pulls the chair and the
        // person on it lags behind, so a slide to the right tips the body to
        // the left, and the other way round.
        private void PlaySideStep(ClipPlayer clips, Cell from, Cell to)
        {
            int dc = to.c - from.c, dr = to.r - from.r;
            dc = Mathf.Abs(dc) > 1 ? -Math.Sign(dc) : Math.Sign(dc);
            dr = Mathf.Abs(dr) > 1 ? -Math.Sign(dr) : Math.Sign(dr);
            Vector3 world = root.TransformDirection(new Vector3(dc, 0f, -dr));
            Vector3 local = clips.model.InverseTransformDirection(world);
            if (Mathf.Abs(local.x) <= Mathf.Abs(local.z)) return; // moved forward or back: no clip for that
            clips.Play(local.x > 0f ? clips.leanLeft : clips.leanRight, false);
        }

        // The graphs outlive the objects they animate unless they are destroyed here.
        private void OnDestroy()
        {
            foreach (var clips in clipPlayers.Values) clips.Destroy();
            clipPlayers.Clear();
            guardClips?.Destroy();
            StopTurnClip();
            if (sunHaze != null) Destroy(sunHaze);
            if (ghostMaterial != null) Destroy(ghostMaterial);
            foreach (var look in new[] { previewLook, shiftLook, sunLook, idleLook, hintLook })
            {
                if (look == null) continue;
                Destroy(look.core);
                Destroy(look.halo);
                Destroy(look.fill);
            }
        }

        // ------------------------------------------------------------ door guard
        // A character standing in the doorway of the exit, facing into the room.
        // He is the picture of "the way out is closed": arms crossed (Idle)
        // until she has what the room asks for and walks up to him, then he
        // lets her through (Done) and steps to the side so she does not walk
        // through him. Nothing in the rules knows about him; the view moves
        // him from the state it shows, like everything else in the room.
        private void BuildDoorGuard()
        {
            guard = null;
            guardClips = null;
            if (string.IsNullOrEmpty(doorGuard) || art == null || !engine.ExitCell.HasValue) return;
            var entry = art.FindByKey(doorGuard);
            if (entry == null) { Debug.LogWarning($"Door guard '{doorGuard}' is not in the art set.", this); return; }

            Cell exit = engine.ExitCell.Value;
            Vector3 outward = OutwardFrom(exit);
            if (outward == Vector3.zero) return; // an exit in the middle of the room has no outside

            guard = new GameObject("Door guard").transform;
            guard.SetParent(root, false);
            // Along the wall: +x is the next column, -z the next row.
            Vector3 alongWall = Mathf.Abs(outward.z) > Mathf.Abs(outward.x) ? Vector3.right : Vector3.back;
            guardRest = CellToLocal(exit) + outward * doorGuardDistance + alongWall * doorGuardSideways;
            guardAside = guardRest + GuardStepSide(exit, outward) * doorGuardStepAside;
            guard.localPosition = guardRest;
            guard.localRotation = Quaternion.LookRotation(-outward);

            PlaceModel(entry, guard);
            if (!entry.HasClips || guard.childCount == 0) return;
            var animator = guard.GetChild(0).GetComponentInChildren<Animator>();
            if (animator == null) animator = guard.GetChild(0).gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            guardClips = new ClipPlayer(animator, entry);
        }

        // ------------------------------------------------------------ inner doors
        // A door cell that is not the way out is a door inside the room. It
        // stands across the cell along the wall it belongs to: the blocked
        // cells on either side say which way that wall runs. The leaf hangs
        // on a hinge at one edge, so opening is a turn of the hinge only.
        // False when there is no door model, so the caller draws the tile.
        private bool BuildInnerDoor(LevelData level, Cell cell)
        {
            if (string.IsNullOrEmpty(innerDoor) || art == null) return false;
            var entry = art.FindByKey(innerDoor);
            if (entry == null || entry.model == null) return false;

            var holder = new GameObject($"Door {cell.r},{cell.c}").transform;
            holder.SetParent(root, false);
            bool framed = HangInDoorFrame(holder, CellToLocal(cell));
            if (innerDoorIsPile)
            {
                // The room's own door leaf, if it has one, was switched off by
                // HangInDoorFrame; the frame stays as an empty doorway with the
                // pile standing in it.
                holder.localPosition = CellToLocal(cell);
                var pile = new GameObject("Pile").transform;
                pile.SetParent(holder, false);
                PlaceModel(entry, pile);
                innerPiles.Add(pile);
                return true;
            }
            if (!framed)
            {
                holder.localPosition = CellToLocal(cell);
                // A wall running along the row (blocked cells left and right) needs
                // the door across the columns; otherwise it is turned a quarter.
                bool wallAlongRow = IsWall(level, new Cell(cell.r, cell.c - 1)) || IsWall(level, new Cell(cell.r, cell.c + 1));
                holder.localRotation = Quaternion.Euler(0f, wallAlongRow ? 0f : 90f, 0f);
            }

            Transform hinge = HangDoor(entry, holder);
            innerDoorHinges.Add(hinge);
            if (!framed && doorCasing) BuildDoorCasing(holder, hinge);
            if (hinge != null) fadingDoors.Add(new FadingDoor(cell, hinge.GetComponentsInChildren<Renderer>()));
            return true;
        }

        // A door leaf that can turn see-through. It keeps its own opaque
        // materials and wears transparent copies only while faded, so a door
        // nobody walks through renders exactly as the artists made it.
        private sealed class FadingDoor
        {
            public readonly Cell cell;
            public readonly Renderer[] renderers;
            public readonly Material[][] solid, clear;
            public float alpha = 1f;

            public FadingDoor(Cell cell, Renderer[] renderers)
            {
                this.cell = cell;
                this.renderers = renderers;
                solid = new Material[renderers.Length][];
                clear = new Material[renderers.Length][];
                for (int i = 0; i < renderers.Length; i++)
                {
                    solid[i] = renderers[i].sharedMaterials;
                    clear[i] = new Material[solid[i].Length];
                    for (int k = 0; k < solid[i].Length; k++)
                        clear[i][k] = solid[i][k] != null ? SeeThrough(solid[i][k]) : null;
                }
            }

            public void Show(float a)
            {
                bool wasSolid = alpha >= 1f;
                alpha = a;
                bool isSolid = alpha >= 1f;
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null) continue;
                    if (wasSolid != isSolid) renderers[i].sharedMaterials = isSolid ? solid[i] : clear[i];
                    if (isSolid) continue;
                    foreach (var m in clear[i]) if (m != null) SetAlpha(m, alpha);
                }
            }

            public void Release()
            {
                foreach (var set in clear) foreach (var m in set) if (m != null) Destroy(m);
            }
        }

        // A transparent copy of a URP Lit or Simple Lit material: the same
        // switches the material inspector flips for Surface Type Transparent.
        private static Material SeeThrough(Material solid)
        {
            var m = new Material(solid) { name = solid.name + " (see-through)" };
            if (m.HasProperty("_Surface"))
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetShaderPassEnabled("DepthOnly", false);
            }
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return m;
        }

        private static void SetAlpha(Material m, float alpha)
        {
            string prop = m.HasProperty("_BaseColor") ? "_BaseColor" : m.HasProperty("_Color") ? "_Color" : null;
            if (prop == null) return;
            Color c = m.GetColor(prop);
            c.a = alpha;
            m.SetColor(prop, c);
        }

        // Fades a leaf while she stands in its doorway or on a cell next to
        // it, which covers the step in and the step out.
        private void FadeDoors()
        {
            if (fadingDoors.Count == 0) return;
            float cell = Vector3.Distance(GridToWorld(0, 0), GridToWorld(0, 1));
            float rate = Time.deltaTime / Mathf.Max(0.01f, innerDoorFadeSeconds);
            foreach (var door in fadingDoors)
            {
                bool near = false;
                if (avatar != null)
                {
                    Vector3 off = avatar.position - GridToWorld(door.cell.r, door.cell.c);
                    off.y = 0f;
                    near = off.magnitude < cell * 1.05f;
                }
                float target = near ? innerDoorPassAlpha : 1f;
                if (!Mathf.Approximately(door.alpha, target)) door.Show(Mathf.MoveTowards(door.alpha, target, rate));
            }
        }

        // Some inner doors stand in a gap between two pieces of furniture, where
        // the room model has no wall and so no frame. A leaf on its own in the
        // middle of a room looks like a mistake, so it gets a casing: two jambs
        // and a head, sized from the leaf and in a darker shade of its colour.
        // It stays put while the leaf swings.
        private void BuildDoorCasing(Transform holder, Transform hinge)
        {
            if (hinge == null || !TryLocalBounds(holder, hinge, out Bounds leaf)) return;

            Color shade = new Color(0.45f, 0.36f, 0.30f);
            var leafRenderer = hinge.GetComponentInChildren<Renderer>();
            if (leafRenderer != null && leafRenderer.sharedMaterial != null && leafRenderer.sharedMaterial.HasProperty("_BaseColor"))
                shade = leafRenderer.sharedMaterial.GetColor("_BaseColor") * 0.72f;
            shade.a = 1f;

            const float thick = 0.09f, deep = 0.2f, gap = 0.015f;
            float top = leaf.max.y + gap;
            void Piece(string name, Vector3 centre, Vector3 size)
            {
                var piece = Cube(name, shade);
                piece.transform.SetParent(holder, false);
                piece.transform.localPosition = centre;
                piece.transform.localScale = size;
            }
            Piece("Jamb", new Vector3(leaf.min.x - gap - thick * 0.5f, (top + thick) * 0.5f, leaf.center.z), new Vector3(thick, top + thick, deep));
            Piece("Jamb", new Vector3(leaf.max.x + gap + thick * 0.5f, (top + thick) * 0.5f, leaf.center.z), new Vector3(thick, top + thick, deep));
            Piece("Head", new Vector3(leaf.center.x, top + thick * 0.5f, leaf.center.z), new Vector3(leaf.size.x + 2f * (gap + thick), thick, deep));
        }

        // Puts the door model under the holder, wide along the holder's x, and
        // hangs it on a hinge. Returns the hinge; SwingDoors turns it about y.
        //
        // The hinge goes on the edge the artists hinged the leaf on: they put
        // the model's origin there, so whichever edge of the leaf lies nearer
        // to that origin is the one with the hinges drawn on it. Always using
        // the left edge had some doors turning about their handle side.
        private Transform HangDoor(PuzzleArtSet.Entry entry, Transform holder)
        {
            var leaf = new GameObject("Leaf").transform;
            leaf.SetParent(holder, false);
            PlaceModel(entry, leaf);
            // The model may come wide along either axis.
            if (TryLocalBounds(holder, leaf, out Bounds b) && b.size.z > b.size.x)
            {
                leaf.localRotation = Quaternion.Euler(0f, 90f, 0f);
                TryLocalBounds(holder, leaf, out b);
            }

            float hingeX = b.min.x, side = 1f;
            if (leaf.childCount > 0)
            {
                float origin = holder.InverseTransformPoint(leaf.GetChild(0).position).x;
                if (Mathf.Abs(origin - b.max.x) < Mathf.Abs(origin - b.min.x))
                {
                    hingeX = b.max.x;
                    side = -1f;
                }
            }
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(holder, false);
            hinge.localPosition = new Vector3(hingeX, 0f, b.center.z);
            leaf.SetParent(hinge, true);
            // A leaf hinged on its other edge has to turn the other way to
            // open towards the same side of the wall.
            doorSwingSide[hinge] = side;
            return hinge;
        }

        // Only this Chapter's hierarchy is searched, and nothing is deleted:
        // the objects are switched off for this run of the scene.
        private void HideRoomObjects()
        {
            if (hideRoomObjects.Count == 0) return;
            foreach (var t in transform.root.GetComponentsInChildren<Transform>(true))
                if (hideRoomObjects.Contains(t.name)) t.gameObject.SetActive(false);
        }

        // The exit's own door stands in the doorway, out from the exit cell
        // along the side of the grid the exit opens onto, across that side.
        private void BuildExitDoor()
        {
            if (string.IsNullOrEmpty(exitDoor) || art == null || !engine.ExitCell.HasValue) return;
            var entry = art.FindByKey(exitDoor);
            if (entry == null || entry.model == null)
            {
                Debug.LogWarning($"Exit door '{exitDoor}' has no model in the art set.", this);
                return;
            }
            Cell exit = engine.ExitCell.Value;
            Vector3 outward = OutwardFrom(exit);
            if (outward == Vector3.zero) return;

            var holder = new GameObject("Exit door").transform;
            holder.SetParent(root, false);
            Vector3 doorway = CellToLocal(exit) + outward * exitDoorDistance;
            if (!HangInDoorFrame(holder, doorway))
            {
                holder.localPosition = doorway;
                // A row edge (outward along z) has its wall along x: no turn needed.
                holder.localRotation = Quaternion.Euler(0f, Mathf.Abs(outward.z) > 0.5f ? 0f : 90f, 0f);
            }
            exitDoorHinge = HangDoor(entry, holder);
            // In a frame of the room model the door may stand nearer or
            // further out than the level says; the bridge walks her past
            // where it really is.
            exitDoorOut = Vector3.Dot(holder.localPosition - CellToLocal(exit), outward);
        }

        // The room models come with their door frames, and the level files
        // only say roughly where a door is: a cell, or a distance out from the
        // exit. Measured by cell, the leaf missed its frame by a good part of a
        // metre in some rooms and swung open through the wall beside it. So the
        // door goes into the nearest frame instead, in the middle of it and
        // along it; HangDoor then puts the hinge at the leaf's own edge, which
        // lands on the frame's post.
        // A frame is told from a leaf by its size: a frame is wider than a
        // cell and stands taller than a leaf. Any leaf the artist left in that
        // frame (open or shut) is switched off, or there would be two doors.
        private bool HangInDoorFrame(Transform holder, Vector3 near)
        {
            if (doorFrameSnap <= 0f) return false;

            Transform best = null;
            Bounds bestBounds = default;
            float bestDistance = doorFrameSnap;
            var leaves = new List<(Transform t, Bounds b)>();
            foreach (var r in transform.root.GetComponentsInChildren<Renderer>(true))
            {
                Transform t = r.transform;
                if (t.IsChildOf(root) || !t.name.ToLowerInvariant().StartsWith("door")) continue;
                if (!TryLocalBounds(root, t, out Bounds b)) continue;
                float wide = Mathf.Max(b.size.x, b.size.z), thin = Mathf.Min(b.size.x, b.size.z);
                if (wide < 1.05f || thin > 0.45f)
                {
                    leaves.Add((t, b));
                    continue;
                }
                if (usedDoorFrames.Contains(t)) continue;
                float distance = Vector2.Distance(new Vector2(b.center.x, b.center.z), new Vector2(near.x, near.z));
                if (distance >= bestDistance) continue;
                best = t;
                bestBounds = b;
                bestDistance = distance;
            }
            if (best == null) return false;

            usedDoorFrames.Add(best);
            holder.localPosition = new Vector3(bestBounds.center.x, 0f, bestBounds.center.z);
            holder.localRotation = Quaternion.Euler(0f, bestBounds.size.z > bestBounds.size.x ? 90f : 0f, 0f);
            foreach (var (t, b) in leaves)
            {
                if (Vector2.Distance(new Vector2(b.center.x, b.center.z), new Vector2(bestBounds.center.x, bestBounds.center.z)) < 1.2f)
                    t.gameObject.SetActive(false);
            }
            return true;
        }

        /// <summary>How far out from the exit cell the exit's own door stands, in cells. 0 when the room has none.</summary>
        public float ExitDoorDistance => exitDoorHinge != null ? exitDoorOut : 0f;

        /// <summary>Swings the exit door shut for good. Called once she has left the room.</summary>
        public void ShutExitDoor()
        {
            exitDoorShut = true;
            exitDoorTarget = 0f;
        }

        // On the exit cell or one step from it.
        private bool NearExit(PuzzleState state)
        {
            Cell exit = engine.ExitCell.Value;
            return Mathf.Abs(state.player.r - exit.r) + Mathf.Abs(state.player.c - exit.c) <= 1;
        }

        // Blocked terrain inside the grid; outside the grid counts as open.
        private static bool IsWall(LevelData level, Cell c) =>
            c.r >= 0 && c.r < LevelData.Rows && c.c >= 0 && c.c < LevelData.Cols && level.TerrainAt(c) == '#';

        // Moves every door a little towards open or shut each frame, so a change
        // of mind half way (an undo) simply turns the swing round.
        private void SwingDoors()
        {
            if (innerDoorHinges.Count == 0 && innerPiles.Count == 0 && exitDoorHinge == null) return;
            float speed = Mathf.Abs(innerDoorOpenAngle) / Mathf.Max(0.01f, innerDoorSwingSeconds);
            innerDoorAngle = Mathf.MoveTowards(innerDoorAngle, innerDoorTarget, speed * Time.deltaTime);
            // A pile follows the same open/shut progress as a door would: it
            // shrinks into the floor as the door "opens" and grows back on undo.
            float open = Mathf.Approximately(innerDoorOpenAngle, 0f) ? 0f : Mathf.Clamp01(innerDoorAngle / innerDoorOpenAngle);
            float size = 1f - Mathf.SmoothStep(0f, 1f, open);
            foreach (var pile in innerPiles)
            {
                if (pile == null) continue;
                pile.localScale = Vector3.one * size;
                if (pile.gameObject.activeSelf != size > 0.001f) pile.gameObject.SetActive(size > 0.001f);
            }
            foreach (var hinge in innerDoorHinges)
                if (hinge != null) hinge.localRotation = Quaternion.Euler(0f, innerDoorAngle * SwingSide(hinge), 0f);
            if (exitDoorHinge != null)
            {
                float exitSpeed = Mathf.Abs(exitDoorOpenAngle) / Mathf.Max(0.01f, innerDoorSwingSeconds);
                exitDoorAngle = Mathf.MoveTowards(exitDoorAngle, exitDoorTarget, exitSpeed * Time.deltaTime);
                exitDoorHinge.localRotation = Quaternion.Euler(0f, exitDoorAngle * SwingSide(exitDoorHinge), 0f);
            }
        }

        private float SwingSide(Transform hinge) => doorSwingSide.TryGetValue(hinge, out float side) ? side : 1f;

        // ------------------------------------------------------------ painting stands
        // Where a stand's ledge is on the artists' model, in metres from the
        // middle of its base: up, and back from the front.
        private const float StandLedgeHeight = 0.96f, StandLedgeBack = 0.19f;

        // Uses the art set's "<frame id>_full" model for a frame holding its
        // own painting. False when the frame has no model at all, so the
        // caller falls back to the cube.
        private bool BuildStandPaintings(LevelData level, int frameIndex, ObjectDef frame, GameObject holder, PuzzleArtSet.Entry entry)
        {
            if (entry == null || holder.transform.childCount == 0) return false;

            var stand = new StandView { empty = holder.transform.GetChild(0).gameObject };

            // The painting this frame waits for: the goal names it, and the
            // memory frame takes the room's memory painting.
            string wanted = null;
            if (!level.goal.frames.TryGetValue(frame.id, out wanted) && level.goal.memoryFrame == frame.id)
            {
                foreach (var o in level.objects)
                    if (o.kind == ObjectKinds.Painting && o.memory) wanted = o.id;
            }
            stand.ownPainting = wanted != null ? level.objects.FindIndex(o => o.id == wanted) : -1;

            var full = art.FindByKey(frame.id + "_full");
            if (full != null && full.model != null)
            {
                var fullHolder = new GameObject("With painting").transform;
                fullHolder.SetParent(holder.transform, false);
                PlaceModel(full, fullHolder);
                stand.full = fullHolder.gameObject;
            }

            // Any other painting can be hung here too. It is stood on the
            // ledge, turned the way the stand faces.
            Quaternion facing = Quaternion.Euler(0f, entry.yaw, 0f);
            float metre = 1f / Mathf.Max(0.0001f, holder.transform.lossyScale.x);
            for (int p = 0; p < level.objects.Count; p++)
            {
                if (level.objects[p].kind != ObjectKinds.Painting) continue;
                if (p == stand.ownPainting && stand.full != null) continue;
                var paintingEntry = art.Find(level.objects[p]);
                if (paintingEntry == null) continue;

                var loose = new GameObject($"Loose {level.objects[p].id}").transform;
                loose.SetParent(holder.transform, false);
                loose.localPosition = facing * new Vector3(0f, StandLedgeHeight, -StandLedgeBack) * metre;
                loose.localRotation = Quaternion.Euler(0f, entry.yaw - paintingEntry.yaw, 0f);
                PlaceModel(paintingEntry, loose);
                stand.loose[p] = loose.gameObject;
            }

            RecolourStandSymbol(holder.transform);
            standViews[frameIndex] = stand;
            return true;
        }

        // The stand models draw their symbol with the carpet's material, red on
        // red. Every stand shares one recoloured copy of it; the paintings
        // standing on the ledge use other materials and keep theirs.
        private Material standSymbol;

        private void RecolourStandSymbol(Transform stand)
        {
            if (string.IsNullOrEmpty(standSymbolMaterial)) return;
            foreach (var r in stand.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int k = 0; k < mats.Length; k++)
                {
                    if (mats[k] == null || !mats[k].name.StartsWith(standSymbolMaterial, StringComparison.OrdinalIgnoreCase)) continue;
                    if (standSymbol == null)
                    {
                        standSymbol = new Material(mats[k]) { name = "Stand symbol" };
                        if (standSymbol.HasProperty("_BaseColor")) standSymbol.SetColor("_BaseColor", standSymbolColor);
                        else standSymbol.color = standSymbolColor;
                    }
                    // The modelled symbol keeps the carpet's red and so melts
                    // into the floor; a bigger copy of it is drawn in its place.
                    if (standSymbolScale > 1.01f && EnlargeSymbol(r, k)) continue;
                    mats[k] = standSymbol;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        // Copies the triangles of one submesh (the symbol) into a mesh of its
        // own, spread out from their middle across the symbol's flat side, and
        // lays it a hair above the original. Needs the stand model imported
        // with Read/Write on.
        private bool EnlargeSymbol(Renderer r, int submesh)
        {
            var filter = r.GetComponent<MeshFilter>();
            var source = filter != null ? filter.sharedMesh : null;
            if (source == null || !source.isReadable || submesh >= source.subMeshCount) return false;

            int[] tris = source.GetTriangles(submesh);
            Vector3[] all = source.vertices;
            var map = new Dictionary<int, int>();
            var verts = new List<Vector3>();
            var newTris = new int[tris.Length];
            for (int i = 0; i < tris.Length; i++)
            {
                if (!map.TryGetValue(tris[i], out int n)) { n = verts.Count; map[tris[i]] = n; verts.Add(all[tris[i]]); }
                newTris[i] = n;
            }
            if (verts.Count == 0) return false;

            var b = new Bounds(verts[0], Vector3.zero);
            foreach (var v in verts) b.Encapsulate(v);
            // The thinnest side is the one the symbol lies flat across.
            Vector3 spread = Vector3.one * standSymbolScale, lift = Vector3.zero;
            Vector3 size = b.size;
            int flat = size.x <= size.y && size.x <= size.z ? 0 : (size.y <= size.z ? 1 : 2);
            spread[flat] = 1f;
            lift[flat] = 0.004f / Mathf.Max(0.0001f, r.transform.lossyScale[flat]);
            for (int i = 0; i < verts.Count; i++)
                verts[i] = b.center + Vector3.Scale(verts[i] - b.center, spread) + lift;

            var mesh = new Mesh { name = "Stand symbol (big)" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(newTris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject("Stand symbol (big)");
            go.transform.SetParent(r.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var big = go.AddComponent<MeshRenderer>();
            big.sharedMaterial = standSymbol;
            big.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return true;
        }

        // The paintings carry their symbol (the EMISSION material) on a plate
        // (a material called just "Material") on top of the frame. The artist
        // has since made that plate twice as big in the painting models, but
        // the stand models that show a painting already hung still have the
        // old small one. Those get a bigger copy of the plate and the symbol
        // drawn just in front of the modelled ones, grown upwards so the
        // picture stays clear; a painting with the new plate is left alone.
        private void EnlargePaintingSymbols(Transform under)
        {
            if (under == null || paintingSymbolScale <= 1.01f) return;
            foreach (var r in under.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = r.GetComponent<MeshFilter>();
                var mesh = filter != null ? filter.sharedMesh : null;
                if (mesh == null || !mesh.isReadable) continue;
                var mats = r.sharedMaterials;
                int symbol = -1, plate = -1, frame = -1;
                for (int k = 0; k < mats.Length && k < mesh.subMeshCount; k++)
                {
                    if (mats[k] == null) continue;
                    string n = mats[k].name;
                    if (n.StartsWith("emission", StringComparison.OrdinalIgnoreCase)) symbol = k;
                    else if (n.StartsWith("gold", StringComparison.OrdinalIgnoreCase)) frame = k;
                    else if (n == "Material" || n.StartsWith("Material.", StringComparison.Ordinal) ||
                             n.StartsWith("Material (", StringComparison.Ordinal)) plate = k;
                }
                if (symbol < 0) continue;

                Vector3[] all = mesh.vertices;
                Bounds Box(int sub)
                {
                    int[] t = mesh.GetTriangles(sub);
                    var b = new Bounds(all[t[0]], Vector3.zero);
                    foreach (int i in t) b.Encapsulate(all[i]);
                    return b;
                }
                Bounds group = Box(symbol);
                if (plate >= 0) group.Encapsulate(Box(plate));

                // Old plate or new one: measured against the frame, so the
                // import's unit scale does not matter. Old plates are 18-26%
                // of the frame's width, the new ones 35-52%.
                Vector3 frameSize = frame >= 0 ? Box(frame).size : mesh.bounds.size;
                float plateSide = Mathf.Max(group.size.x, group.size.y, group.size.z);
                float frameSide = Mathf.Max(frameSize.x, frameSize.y, frameSize.z);
                if (frameSide > 0f && plateSide / frameSide >= 0.3f) continue;

                // The plate lies flat across its thinnest side; the symbol is
                // on the side of it that faces the room.
                Vector3 size = group.size;
                int flat = size.x <= size.y && size.x <= size.z ? 0 : (size.y <= size.z ? 1 : 2);
                float front = Mathf.Sign(Box(symbol).center[flat] - mesh.bounds.center[flat]);
                if (front == 0f) front = 1f;

                // Of the two other sides, the one nearest to the world's up
                // grows from its lower end; a painting lying on the floor has
                // none and grows from its middle.
                Vector3 anchor = group.center;
                int up = -1; float best = 0.5f;
                for (int a = 0; a < 3; a++)
                {
                    if (a == flat) continue;
                    Vector3 axis = Vector3.zero; axis[a] = 1f;
                    float y = r.transform.TransformDirection(axis).normalized.y;
                    if (Mathf.Abs(y) > best) { best = Mathf.Abs(y); up = a; anchor[a] = y > 0f ? group.min[a] : group.max[a]; }
                }

                Vector3 spread = Vector3.one * paintingSymbolScale;
                spread[flat] = 1f;
                Vector3 lift = Vector3.zero;
                lift[flat] = front * 0.003f / Mathf.Max(0.0001f, r.transform.lossyScale[flat]);

                var go = new GameObject("Painting symbol (big)");
                go.transform.SetParent(r.transform, false);
                var big = new Mesh { name = "Painting symbol (big)", subMeshCount = plate >= 0 ? 2 : 1 };
                var verts = new List<Vector3>();
                var subs = new List<int[]>();
                var bigMats = new List<Material>();
                foreach (int sub in plate >= 0 ? new[] { plate, symbol } : new[] { symbol })
                {
                    int[] t = mesh.GetTriangles(sub);
                    var map = new Dictionary<int, int>();
                    var tris = new int[t.Length];
                    // The symbol a hair further out than its plate, as modelled.
                    Vector3 extra = sub == symbol ? lift : Vector3.zero;
                    for (int i = 0; i < t.Length; i++)
                    {
                        if (!map.TryGetValue(t[i], out int n))
                        {
                            n = verts.Count; map[t[i]] = n;
                            verts.Add(anchor + Vector3.Scale(all[t[i]] - anchor, spread) + lift + extra);
                        }
                        tris[i] = n;
                    }
                    subs.Add(tris);
                    bigMats.Add(mats[sub]);
                }
                big.SetVertices(verts);
                for (int i = 0; i < subs.Count; i++) big.SetTriangles(subs[i], i);
                big.RecalculateNormals();
                big.RecalculateBounds();
                go.AddComponent<MeshFilter>().sharedMesh = big;
                var view = go.AddComponent<MeshRenderer>();
                view.sharedMaterials = bigMats.ToArray();
                view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // ------------------------------------------------------------ mat spotlights
        // The mats are where the followers end up after a brush stroke. A
        // light blinking over each one tells the player where things belong
        // without any text; it goes out the moment its follower is there.
        private void BuildMatSpotlights(LevelData level)
        {
            if (!matSpotlights) return;
            foreach (var kv in level.rules.mats)
            {
                int follower = level.objects.FindIndex(o => o.id == kv.Key);
                if (follower < 0) continue;

                var holder = new GameObject($"Mat light {kv.Key}");
                holder.transform.SetParent(root, false);
                holder.transform.localPosition = CellToLocal(kv.Value, matSpotHeight);
                holder.transform.rotation = Quaternion.LookRotation(Vector3.down, root.forward);

                var light = holder.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = matSpotColor;
                light.intensity = matSpotIntensity;
                light.spotAngle = matSpotAngle;
                light.innerSpotAngle = matSpotAngle * 0.5f;
                // Range is in world metres; the grid's scale does not reach it.
                light.range = matSpotHeight * root.lossyScale.y * 1.6f;
                light.shadows = LightShadows.None;
                matSpots.Add(new MatSpot { light = light, follower = follower, cell = kv.Value });
            }
        }

        // A soft blink rather than an on/off flicker: it draws the eye without
        // looking like a broken bulb. It never quite reaches zero.
        private void BlinkMatSpotlights()
        {
            if (matSpots.Count == 0) return;
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * matSpotBlinkSpeed * 2f * Mathf.PI);
            float intensity = matSpotIntensity * Mathf.Lerp(0.08f, 1f, wave);
            foreach (var spot in matSpots) spot.light.intensity = intensity;
        }

        // Set dressing. A blocked cell is a wall to the rules whatever stands
        // on it, so these are plain models with no part in the puzzle; they
        // only stop a cell from looking like empty floor you cannot walk on.
        private void BuildCellProps()
        {
            if (art == null) return;
            foreach (var prop in cellProps)
            {
                if (string.IsNullOrEmpty(prop.artKey)) continue;
                var entry = art.FindByKey(prop.artKey);
                if (entry == null || entry.model == null)
                {
                    Debug.LogWarning($"Prop '{prop.artKey}' has no model in the art set.", this);
                    continue;
                }
                var holder = new GameObject($"Prop {prop.artKey} {prop.row},{prop.column}").transform;
                holder.SetParent(root, false);
                holder.localPosition = CellToLocal(new Cell(prop.row, prop.column));
                holder.localRotation = Quaternion.Euler(0f, prop.yaw, 0f);
                PlaceModel(entry, holder);
            }
        }

        // A tile the size of a cell, flush with the room's floor. The material
        // is borrowed from the room model so the patch does not stand out.
        private void BuildFloorPatches()
        {
            if (floorPatches.Count == 0) return;
            Material floor = null;
            if (!string.IsNullOrEmpty(floorPatchMaterial))
            {
                foreach (var renderer in transform.root.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in renderer.sharedMaterials)
                        if (m != null && m.name == floorPatchMaterial) floor = m;
                    if (floor != null) break;
                }
            }

            const float thickness = 0.06f; // cells
            float top = floorPatchTop / Mathf.Max(0.0001f, root.lossyScale.y);
            foreach (var cell in floorPatches)
            {
                var tile = Cube($"Floor patch {cell.x},{cell.y}", TerrainColor('.'));
                tile.transform.localPosition = CellToLocal(new Cell(cell.x, cell.y), top - thickness * 0.5f);
                tile.transform.localScale = new Vector3(1f, thickness, 1f);
                if (floor != null) tile.GetComponent<Renderer>().sharedMaterial = floor;
            }
        }

        // The room model belongs to the artists, so marks in it are covered up
        // here instead of in the file. A renderer's shared materials are its
        // own array; swapping a slot leaves the material assets untouched.
        // The search stays inside this Chapter (the top of this hierarchy).
        private void PaintOverModelMaterial()
        {
            if (string.IsNullOrEmpty(paintOverModelMaterial) || string.IsNullOrEmpty(paintOverWith)) return;
            foreach (var renderer in transform.root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = renderer.sharedMaterials;
                Material with = null;
                foreach (var m in mats) if (m != null && m.name == paintOverWith) with = m;
                if (with == null) continue;

                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].name == paintOverModelMaterial) { mats[i] = with; changed = true; }
                }
                if (changed) renderer.sharedMaterials = mats;
            }
        }

        // Which way along the wall the guard steps once the exit opens. He
        // usually stands just inside the door, so he must not step onto a cell
        // with furniture on it: the side whose neighbour is free floor wins.
        // If both are free (or both taken) he steps towards the middle of the
        // wall and stays in front of the room.
        private Vector3 GuardStepSide(Cell exit, Vector3 outward)
        {
            Vector3 side = new Vector3(outward.z, 0f, -outward.x);
            Vector3 toCentre = new Vector3((LevelData.Cols - 1) * 0.5f, 0f, -(LevelData.Rows - 1) * 0.5f) - CellToLocal(exit);
            if (Vector3.Dot(side, toCentre) < 0f) side = -side;

            // Grid space is (column, 0, -row), so a step of side is this many cells.
            bool towardsCentreFree = IsFreeFloor(new Cell(exit.r - Mathf.RoundToInt(side.z), exit.c + Mathf.RoundToInt(side.x)));
            bool awayFree = IsFreeFloor(new Cell(exit.r + Mathf.RoundToInt(side.z), exit.c - Mathf.RoundToInt(side.x)));
            return !towardsCentreFree && awayFree ? -side : side;
        }

        // Floor with nothing standing on it at the start of the room. Hidden
        // objects count as standing there too, they appear on that cell later.
        private bool IsFreeFloor(Cell cell)
        {
            if (cell.r < 0 || cell.r >= LevelData.Rows || cell.c < 0 || cell.c >= LevelData.Cols) return false;
            var level = engine.level;
            if (level.TerrainAt(cell) == '#') return false;
            foreach (var o in level.objects)
            {
                if (o.r == cell.r && o.c == cell.c) return false;
            }
            return true;
        }

        // The side of the grid an edge cell opens onto, in grid space; zero
        // for a cell that is not on the edge.
        private static Vector3 OutwardFrom(Cell c)
        {
            if (c.r == 0) return new Vector3(0f, 0f, 1f);
            if (c.r == LevelData.Rows - 1) return new Vector3(0f, 0f, -1f);
            if (c.c == 0) return new Vector3(-1f, 0f, 0f);
            if (c.c == LevelData.Cols - 1) return new Vector3(1f, 0f, 0f);
            return Vector3.zero;
        }

        // He waits for her, not for the goal: an open exit only lets her by
        // once she walks up to him (a cell next to the exit, or the exit
        // itself). After that he stays aside while the exit is open, even if
        // she wanders off again; an undo that closes it brings him back.
        private void UpdateDoorGuard(PuzzleState state, bool exitOpen)
        {
            Cell exit = engine.ExitCell.Value;
            bool nextToHim = Mathf.Abs(state.player.r - exit.r) + Mathf.Abs(state.player.c - exit.c) <= 1;
            bool letsBy = exitOpen && (guardLetsBy || nextToHim);
            if (letsBy == guardLetsBy) return;
            guardLetsBy = letsBy;
            ShowDoorGuard(letsBy);
        }

        // Starts the move to the side, or puts him straight back in the doorway.
        private void ShowDoorGuard(bool open)
        {
            if (guard == null) return;
            if (guardMove != null) StopCoroutine(guardMove);
            guardMove = null;
            if (open)
            {
                guardClips?.Play(guardClips.done, false, hold: true);
                guardMove = StartCoroutine(StepGuardAside());
            }
            else
            {
                // An undo closed the exit again: back in front of the door.
                guard.localPosition = guardRest;
                guardClips?.Play(guardClips.idle, true);
            }
        }

        // He opens his arms first and only then moves, so the step reads as
        // "go ahead" and not as him sliding out of the way.
        private IEnumerator StepGuardAside()
        {
            float wait = guardClips != null ? guardClips.Length(guardClips.done) * 0.5f : 0f;
            if (wait > 0f) yield return new WaitForSeconds(wait);
            for (float t = 0f; t < doorGuardStepSeconds && guard != null; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / doorGuardStepSeconds);
                guard.localPosition = Vector3.Lerp(guardRest, guardAside, k);
                yield return null;
            }
            if (guard != null) guard.localPosition = guardAside;
            guardMove = null;
        }

        // ------------------------------------------------------------ memories
        // A memory is the optional find of a room, so it should catch the eye
        // the way collectibles do in a platformer: it floats a little above the
        // floor, bobs, turns slowly and lights the tiles under it. All of this
        // happens to the model inside the holder; the holder is the puzzle's
        // and only ever sits on the memory's cell. Other finds can opt in
        // through floatLikeMemory in the art set (the sketchbook of L1 does).
        private void AddMemoryView(int index, GameObject holder)
        {
            if (holder.transform.childCount == 0) return;
            var view = new MemoryView
            {
                index = index,
                model = holder.transform.GetChild(0),
                phase = index * 1.7f, // two memories in one room do not bob in step
            };
            view.rest = view.model.localPosition;

            if (memoryGlow)
            {
                var lightObject = new GameObject("Memory glow");
                lightObject.transform.SetParent(holder.transform, false);
                lightObject.transform.localPosition = new Vector3(0f, memoryHover + 0.2f, 0f);
                view.glow = lightObject.AddComponent<Light>();
                view.glow.type = LightType.Point;
                view.glow.color = memoryGlowColor;
                view.glow.intensity = memoryGlowIntensity;
                // A light's range is in world units and ignores the grid's scale.
                view.glow.range = memoryGlowRange * transform.lossyScale.x;
                view.glow.shadows = LightShadows.None;
            }
            memoryViews.Add(view);
        }

        // Hover, bob and slow turn. Everything is derived from Time.time, so there
        // is no per-object state to keep in step.
        private void AnimateMemories()
        {
            float t = Time.time;
            foreach (var m in memoryViews)
            {
                if (m.model == null) continue;
                // Under a sheet it is still a secret: it lies still and dark
                // until the light uncovers it.
                bool hidden = sheets.TryGetValue(m.index, out var sheet) && sheet.activeSelf;
                if (m.glow != null) m.glow.enabled = !hidden;
                if (hidden)
                {
                    m.model.localPosition = m.rest;
                    continue;
                }
                float lift = memoryHover + Mathf.Sin((t * memoryBobSpeed + m.phase) * Mathf.PI * 2f) * memoryBob;
                m.model.localPosition = m.rest + Vector3.up * lift;
                m.model.Rotate(0f, memorySpin * Time.deltaTime, 0f, Space.World);
            }
        }

        // From wherever the hallway left her onto the puzzle's start cell.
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
        private float WalkSeconds(Vector3 from, Vector3 to, float fallback, bool runs = false)
        {
            float factor = runs ? Mathf.Max(1f, runSpeedFactor) : 1f;
            if (avatarSpeed <= 0f) return fallback / factor;
            return Mathf.Max(0.01f, Vector3.Distance(from, to) / (avatarSpeed * factor));
        }

        // World position of the avatar on a cell. Only her position is taken from
        // the grid; her scale and parent stay whatever the game gave her.
        private Vector3 AvatarPosition(Cell cell)
        {
            Vector3 p = transform.TransformPoint(CellToLocal(cell));
            if (keepAvatarHeight) p.y = avatarFloorY;
            p.y += avatarLift;
            if (switchTop.TryGetValue(cell, out float step)) p.y += step + switchStandMargin;
            return p;
        }

        // A change of direction on the grid is a turn on the spot before the
        // step. The clip is played straight onto her animator through a
        // graph of its own, on top of whatever the game's controller is
        // doing, so the controller needs no extra states and takes over
        // again by itself the moment the graph is gone.
        private IEnumerator TurnAvatar(Vector3 worldDirection)
        {
            worldDirection.y = 0f;
            if (avatar == null || turnSeconds <= 0f || art == null || worldDirection.sqrMagnitude < 0.0001f) yield break;
            Vector3 facing = avatar.forward;
            facing.y = 0f;
            float angle = Vector3.SignedAngle(facing, worldDirection, Vector3.up); // + is to her right
            if (Mathf.Abs(angle) < turnClipFrom) yield break;

            var clips = art.FindByKey(avatarTurnKey);
            AnimationClip clip = clips == null ? null
                : Mathf.Abs(angle) > 135f ? clips.done
                : angle > 0f ? clips.leanRight : clips.leanLeft;
            var animator = avatar.GetComponentInChildren<Animator>();
            if (clip == null || animator == null) yield break;

            Quaternion from = avatar.rotation, to = Quaternion.LookRotation(worldDirection);
            StopTurnClip();
            turnGraph = PlayableGraph.Create("Puzzle turn");
            turnGraph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var playing = AnimationClipPlayable.Create(turnGraph, clip);
            playing.SetSpeed(clip.length / turnSeconds);
            AnimationPlayableOutput.Create(turnGraph, "Turn", animator).SetSourcePlayable(playing);
            turnGraph.Play();

            for (float t = 0f; t < turnSeconds && avatar != null; t += Time.deltaTime)
            {
                if (!turnClipRotatesBody) avatar.rotation = Quaternion.Slerp(from, to, t / turnSeconds);
                yield return null;
            }
            if (avatar != null) avatar.rotation = to;
            StopTurnClip();
        }

        private void StopTurnClip()
        {
            if (turnGraph.IsValid()) turnGraph.Destroy();
        }

        // Turns her towards where she is going, at turnSpeed, ignoring height.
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
                    // The exit cell gets an outline instead of a filled tile (BuildGoalMarkers).
                    if (engine.ExitCell.HasValue && engine.ExitCell.Value == new Cell(r, c)) continue;
                    if (t == 'S' && switchButtons && BuildSwitch(level, new Cell(r, c))) continue;
                    if (t == 'D' && BuildInnerDoor(level, new Cell(r, c))) continue;
                    var tile = Cube($"Tile {r},{c}", TerrainColor(t));
                    // Everything here is thin on purpose: a room model sits under
                    // the grid, and tall blocks would poke through its furniture.
                    bool blocked = t == '#';
                    tile.transform.localPosition = CellToLocal(new Cell(r, c), blocked ? 0.06f : 0.01f);
                    tile.transform.localScale = new Vector3(0.94f, blocked ? 0.12f : 0.02f, 0.94f);
                    if (t == 'v')
                    {
                        stairVoidTiles.Add(tile);
                        stairTileScale = tile.transform.localScale;
                    }
                }
            }
            BuildGoalMarkers(level);
            if (switchButtons) BuildLineGlows(level);
            BuildDoorGuard();
            BuildCellProps();
            BuildFloorPatches();
            BuildMatSpotlights(level);
            BuildExitDoor();
            HideRoomObjects();
            PaintOverModelMaterial();

            for (int i = 0; i < level.objects.Count; i++)
            {
                var o = level.objects[i];
                var go = CreateObject(o, out float height);
                objectViews[i] = go;
                if (IsPlainObstacle(o)) obstacleObjects.Add(i);
                var entry = art != null ? art.Find(o) : null;
                if (o.kind == ObjectKinds.Memory || (entry != null && entry.floatLikeMemory)) AddMemoryView(i, go);
                AddClipPlayer(i, go, entry);

                if (o.covered)
                {
                    // The sheet belongs to the object, so it slides with it,
                    // and ShowInstant only switches it on and off. Which
                    // sheet it gets, best first:
                    //   1. the artists' covered version of that very thing
                    //      (key "<kind>_covered", the lamp under its sheet),
                    //   2. their one dust sheet (key "sheet") pulled to the
                    //      thing's size, for anything they did not drape,
                    //   3. a plain pale box, when the art set has neither.
                    var draped = art != null ? art.FindByKey(o.kind + "_covered") : null;
                    var cloth = art != null ? art.FindByKey(SheetKey) : null;
                    GameObject sheet;
                    if (draped != null && draped.model != null)
                    {
                        // The draped model is the whole thing under its sheet,
                        // so the bare model must not stand inside it: the lamp
                        // stuck out of the top and the sheet looked as if it
                        // lay at its feet.
                        coveredBodies[i] = HoldBody(o, go);
                        sheet = new GameObject($"{o.id} sheet");
                        sheet.transform.SetParent(go.transform, false);
                        PlaceModel(draped, sheet.transform);
                    }
                    else if (cloth != null && cloth.model != null && go.GetComponentInChildren<Renderer>(true) != null)
                    {
                        var body = HoldBody(o, go);
                        sheet = DrapeSheet(o, go, body, cloth);
                        coveredBodies[i] = body;
                    }
                    else
                    {
                        sheet = Cube($"{o.id} sheet", new Color(0.93f, 0.91f, 0.86f));
                        sheet.transform.SetParent(go.transform, false);
                        sheet.transform.localPosition = new Vector3(0f, height * 0.5f + 0.02f, 0f);
                        sheet.transform.localScale = new Vector3(0.86f, height + 0.06f, 0.86f);
                    }
                    sheets[i] = sheet;
                }
                if (o.kind == ObjectKinds.Frame)
                {
                    if (!BuildStandPaintings(level, i, o, go, entry))
                    {
                        var content = Cube($"{o.id} content", KindColor(ObjectKinds.Painting));
                        content.transform.SetParent(go.transform, false);
                        content.transform.localPosition = new Vector3(0f, height + 0.3f, 0f);
                        content.transform.localScale = Vector3.one * 0.5f;
                        frameContentViews[i] = content;
                    }
                }
            }

            EnlargePaintingSymbols(root);
            ShowInstant(state);
        }

        // Puts everything exactly where 'state' says, with no animation. Used
        // after building, after undo or restart, and at the end of every step.
        public void ShowInstant(PuzzleState state)
        {
            bool firstLook = shown == null;
            shown = state;
            innerDoorTarget = engine.DoorOpen(state) ? innerDoorOpenAngle : 0f;
            foreach (var spot in matSpots)
                spot.light.gameObject.SetActive(engine.Find(state, spot.follower) != spot.cell);
            // A ghost goes as soon as something of its kind stands on its spot,
            // and comes back if an undo takes that thing away again.
            foreach (var g in ghosts)
            {
                if (g.ghost == null) continue;
                bool filled = false;
                for (int i = 0; i < engine.level.objects.Count && !filled; i++)
                    filled = engine.level.objects[i].kind == g.kind && engine.Find(state, i) == g.cell;
                g.ghost.SetActive(!filled);
            }
            // The exit door stays shut, so it can be seen in its frame, until
            // the way out is free and she stands at the exit or right next to it.
            float exitDoorWas = exitDoorTarget;
            exitDoorTarget = !exitDoorShut && engine.ExitCell.HasValue && engine.GoalReady(state)
                             && NearExit(state) ? exitDoorOpenAngle : 0f;
            if (!firstLook && exitDoorTarget != exitDoorWas)
                ExitDoorSwinging?.Invoke(exitDoorTarget != 0f);
            if (firstLook)
            {
                // No swing while the room appears: the doors start the way the state says.
                innerDoorAngle = innerDoorTarget;
                exitDoorAngle = exitDoorTarget;
                SwingDoors();
            }
            // Whatever a motion left half done ends here: full size, in place.
            StopBump();
            StopFlings();
            foreach (var landing in landings) if (landing != null) StopCoroutine(landing);
            landings.Clear();
            foreach (var kv in objectViews)
            {
                Cell cell = engine.Find(state, kv.Key);
                bool inRoom = cell.r >= 0;
                kv.Value.SetActive(inRoom && !HiddenInFurniture(kv.Key, cell));
                kv.Value.transform.localScale = Vector3.one;
                if (inRoom) kv.Value.transform.localPosition = CellToLocal(cell);
            }
            // A walker that has left the trail is home: it lies down there.
            foreach (var kv in clipPlayers)
                if (kv.Value.walk != null) kv.Value.SetHome(!state.followers.Contains(kv.Key));
            foreach (var kv in sheets)
                kv.Value.SetActive(state.covered.Contains(kv.Key));
            foreach (var kv in coveredBodies)
                kv.Value.SetActive(!state.covered.Contains(kv.Key));
            // The exit's state is reported whether or not it is drawn: a sound
            // or a hint may want to know the moment the way out opens.
            if (engine.ExitCell.HasValue)
            {
                bool nowOpen = engine.GoalReady(state);
                if (exitReported != nowOpen)
                {
                    exitReported = nowOpen;
                    ExitStateChanged?.Invoke(nowOpen);
                }
                UpdateDoorGuard(state, nowOpen);
            }
            if (exitClosedFrame != null)
            {
                bool open = engine.GoalReady(state);
                exitClosedFrame.SetActive(!open);
                exitOpenFrame.SetActive(open);
            }
            foreach (var kv in frameContentViews)
                kv.Value.SetActive(state.frameContent[engine.FrameSlot(kv.Key)] != -1);
            // The stair cells are a dark gap until every painting is found;
            // then the gap closes and the room's own floor leads to the exit.
            if (stairVoidTiles.Count > 0)
            {
                bool gap = !engine.StairsReady(state);
                bool wasGap = stairVoidTiles[0].activeSelf;
                if (!gap && wasGap && !firstLook && objectMotion)
                {
                    // The way up appears: the gap closes tile by tile.
                    if (stairsClosing == null) stairsClosing = StartCoroutine(CloseStairGap());
                }
                else if (gap || stairsClosing == null)
                {
                    if (stairsClosing != null) { StopCoroutine(stairsClosing); stairsClosing = null; }
                    foreach (var tile in stairVoidTiles)
                    {
                        tile.transform.localScale = stairTileScale;
                        tile.SetActive(gap);
                    }
                }
            }
            foreach (var kv in standViews)
            {
                int held = state.frameContent[engine.FrameSlot(kv.Key)];
                StandView stand = kv.Value;
                bool own = held != -1 && held == stand.ownPainting && stand.full != null;
                if (stand.full != null) stand.full.SetActive(own);
                stand.empty.SetActive(!own);
                foreach (var loose in stand.loose) loose.Value.SetActive(!own && loose.Key == held);
            }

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
            ShowSwitchPreview(state.player);
        }

        // One accepted action, shown over time. PuzzleController waits for it
        // to finish before it reads the next key.
        private void ClearHint()
        {
            if (hintMarker != null) Destroy(hintMarker);
            hintMarker = null;
        }

        public IEnumerator Animate(PuzzleState before, PuzzleState after, IReadOnlyList<PuzzleEvent> events)
        {
            ClearHint();
            // Sounds and reactions first, so a shifting line is heard as it
            // starts to move and not after it has stopped.
            foreach (var e in events) EventShown?.Invoke(e);
            StepShown?.Invoke(before, after);
            ShowSwitchFeedback(before, events);

            var from = new Dictionary<int, Vector3>();
            var to = new Dictionary<int, Vector3>();
            StopBump();
            var walkers = new List<int>(); // objects that walk there on their own feet (the cat)
            // The prototype's small motions (see Object motion in the Inspector).
            var taken = new List<int>();    // picked up for good: squash, rise, shrink away
            var lifted = new List<int>();   // a painting going up over her head
            var arriving = new List<int>(); // was not in the room: grows from nothing
            var wrapping = new List<int>(); // off one end of a line, in at the other
            var landing = new List<int>();  // squashes as it comes to rest
            var sliding = new List<int>();  // dragged over the floor: raises dust on the way
            foreach (var kv in objectViews)
            {
                Cell a = engine.Find(before, kv.Key), b = engine.Find(after, kv.Key);
                if (objectMotion && !clipPlayers.ContainsKey(kv.Key))
                {
                    string kind = engine.level.objects[kv.Key].kind;
                    bool heavy = kind != ObjectKinds.Follower && kind != ObjectKinds.Person &&
                                 kind != ObjectKinds.Memory && kind != ObjectKinds.Item;
                    if (a.r >= 0 && b.r < 0)
                    {
                        if (after.carrying == kv.Key) lifted.Add(kv.Key);
                        else if (kind != ObjectKinds.Frame) taken.Add(kv.Key);
                        if (engine.level.objects[kv.Key].memory) StartCoroutine(MemoryFlash(CellToLocal(a)));
                    }
                    else if (a.r < 0 && b.r >= 0 && !HiddenInFurniture(kv.Key, b))
                    {
                        arriving.Add(kv.Key);
                        landing.Add(kv.Key);
                        kv.Value.transform.localPosition = CellToLocal(b);
                        kv.Value.transform.localScale = Vector3.one * 0.05f;
                        kv.Value.SetActive(true);
                    }
                    else if (a.r >= 0 && b.r >= 0 && a != b && heavy)
                    {
                        if (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.c - b.c) > 2) wrapping.Add(kv.Key);
                        else if (!HiddenInFurniture(kv.Key, b))
                        {
                            landing.Add(kv.Key);
                            if (kv.Value.activeInHierarchy) sliding.Add(kv.Key);
                        }
                    }
                }
                if (a.r >= 0 && b.r >= 0 && a != b)
                {
                    from[kv.Key] = CellToLocal(a);
                    to[kv.Key] = CellToLocal(b);
                    // An obstacle that was hidden inside a piece of furniture slides
                    // out of it instead of popping up at the end of the step.
                    // One that slides into furniture stays visible until then;
                    // ShowInstant hides it once it has arrived.
                    if (!HiddenInFurniture(kv.Key, b)) kv.Value.SetActive(true);
                    if (clipPlayers.TryGetValue(kv.Key, out var clips))
                    {
                        if (clips.walk != null) walkers.Add(kv.Key); else PlaySideStep(clips, a, b);
                    }
                }
            }

            // She can change cell without walking (standing on a line that is
            // shifted), so "moved" is decided by the cells, not by the key pressed.
            bool moved = before.player != after.player;
            Vector3 a0 = AvatarPosition(before.player), a1 = AvatarPosition(after.player);
            bool walks = moved && avatar != null;
            if (walks) yield return TurnAvatar(a1 - a0);
            if (walks) SetWalking(true);
            // Decided once per step: letting go of the key half way across a
            // cell does not change her pace until the next one.
            bool runs = walks && WantsRun != null && WantsRun();
            if (walks) SetRunning(runs);

            // Whatever moves together with her (a follower, something she
            // pushes) takes the same time, so it stays at her side.
            float seconds = walks ? WalkSeconds(a0, a1, moveSeconds, runs) : moveSeconds;
            foreach (int i in sliding) SetDust(i, true);
            // A walker steps for as long as the slide lasts, and a moment more
            // so the clip does not restart on every cell of a held key.
            foreach (int w in walkers) clipPlayers[w].Walk(Time.time + seconds + WalkLinger);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                foreach (var kv in from)
                {
                    if (wrapping.Contains(kv.Key)) continue; // it does not cross the room, see below
                    objectViews[kv.Key].transform.localPosition = Vector3.Lerp(kv.Value, to[kv.Key], k);
                }
                foreach (int i in wrapping)
                {
                    // Shrinks away where it was, pops out where it is now, a little too big at first.
                    Transform body = objectViews[i].transform;
                    body.localPosition = k < 0.5f ? from[i] : to[i];
                    float size = k < 0.5f ? Mathf.Lerp(1f, 0.05f, k / 0.5f)
                               : k < 0.85f ? Mathf.Lerp(0.05f, 1.1f, (k - 0.5f) / 0.35f)
                               : Mathf.Lerp(1.1f, 1f, (k - 0.85f) / 0.15f);
                    body.localScale = Vector3.one * size;
                }
                foreach (int i in taken)
                {
                    // A quick squash, as if a hand closed on it, then up and away.
                    Transform body = objectViews[i].transform;
                    Vector3 rest = CellToLocal(engine.Find(before, i));
                    if (k < 0.25f)
                    {
                        float press = Mathf.Sin(k / 0.25f * Mathf.PI * 0.5f);
                        body.localScale = new Vector3(1f + 0.25f * press, 1f - 0.35f * press, 1f + 0.25f * press);
                    }
                    else
                    {
                        float away = (k - 0.25f) / 0.75f;
                        float eased = away * away;
                        body.localPosition = rest + Vector3.up * (pickupRise * Mathf.Sin(away * Mathf.PI * 0.5f));
                        body.localScale = Vector3.Lerp(new Vector3(1.25f, 0.65f, 1.25f), Vector3.one * 0.05f, eased);
                    }
                }
                foreach (int i in lifted)
                {
                    Transform body = objectViews[i].transform;
                    float up = Mathf.SmoothStep(0f, 1f, k);
                    body.localPosition = Vector3.Lerp(CellToLocal(engine.Find(before, i)), CellToLocal(after.player, 1.5f), up);
                }
                foreach (int i in arriving)
                {
                    float size = k < 0.8f ? Mathf.Lerp(0.05f, 1.1f, k / 0.8f) : Mathf.Lerp(1.1f, 1f, (k - 0.8f) / 0.2f);
                    objectViews[i].transform.localScale = Vector3.one * size;
                }

                if (avatar != null)
                {
                    avatar.position = Vector3.Lerp(a0, a1, k);
                    Face(a1 - a0);
                }
                yield return null;
            }

            if (walking) walkStopAt = Time.time + WalkLinger;
            foreach (int i in sliding) SetDust(i, false);
            ShowInstant(after); // always end exactly on the logical state
            if (objectMotion)
            {
                foreach (int i in before.covered)
                    if (!after.covered.Contains(i) && sheets.TryGetValue(i, out var sheet) && objectViews[i].activeInHierarchy)
                        FlingSheet(sheet);
            }
            foreach (int i in landing)
                if (objectViews[i].activeInHierarchy) landings.Add(StartCoroutine(Squash(objectViews[i].transform)));
        }

        // The artists' dust is a particle system that emits by distance: it
        // puffs as whatever it hangs on moves. It is only allowed to while a
        // line drags the object over the floor. Left on, an undo or a wrap,
        // which move an object in one jump, would lay a streak of dust across
        // the whole room. The puffs already out finish on their own.
        private void SetDust(int index, bool on)
        {
            if (!dustTrails.TryGetValue(index, out var dust))
            {
                if (!on || art == null) return;
                var entry = art.FindByKey(slideDustKey);
                if (entry == null || entry.model == null) return;
                var made = Instantiate(entry.model, objectViews[index].transform);
                made.name = "Dust";
                made.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                dust = made.GetComponentInChildren<ParticleSystem>();
                dustTrails[index] = dust;
                if (dust == null) return;
            }
            if (dust == null) return;
            var emission = dust.emission;
            emission.enabled = on;
            if (on && !dust.isPlaying) dust.Play();
        }

        // Coming to rest: wider and lower for a moment, then back with a small
        // overshoot, the way something with weight settles.
        private IEnumerator Squash(Transform body)
        {
            float down = landSquashSeconds * 0.35f, back = landSquashSeconds * 0.65f;
            for (float t = 0f; t < down && body != null; t += Time.deltaTime)
            {
                float a = landSquash * Mathf.Sin(t / down * Mathf.PI * 0.5f);
                body.localScale = new Vector3(1f + a, 1f - a, 1f + a);
                yield return null;
            }
            for (float t = 0f; t < back && body != null; t += Time.deltaTime)
            {
                float u = t / back;
                // from fully squashed, through a little too tall, to rest
                float a = landSquash * (1f - u) * Mathf.Cos(u * Mathf.PI * 1.5f);
                body.localScale = new Vector3(1f + a, 1f - a, 1f + a);
                yield return null;
            }
            if (body != null) body.localScale = Vector3.one;
        }

        // The dark tiles over the stair cells shrink away one after another,
        // nearest the room first, and the floor under them shows.
        private IEnumerator CloseStairGap()
        {
            const float each = 0.3f, apart = 0.12f;
            float total = each + apart * (stairVoidTiles.Count - 1);
            for (float t = 0f; t < total; t += Time.deltaTime)
            {
                for (int i = 0; i < stairVoidTiles.Count; i++)
                {
                    float u = Mathf.Clamp01((t - apart * (stairVoidTiles.Count - 1 - i)) / each);
                    var tile = stairVoidTiles[i].transform;
                    tile.localScale = Vector3.Scale(stairTileScale, new Vector3(1f - u, 1f, 1f - u));
                    if (u >= 1f) tile.gameObject.SetActive(false);
                }
                yield return null;
            }
            foreach (var tile in stairVoidTiles)
            {
                tile.SetActive(false);
                tile.transform.localScale = stairTileScale;
            }
            stairsClosing = null;
        }

        // The controller calls this for an action the rules refused.
        public void PlayBlocked(char action)
        {
            // A press that moved nothing: the button under her blinks red.
            if (action == PuzzleEngine.Press && shown != null && switchViews.TryGetValue(shown.player, out var sw))
                RunSwitchMotion(sw, BlinkButton(sw));
            // A step that went nowhere: she leans into whatever is in the way,
            // so the player sees the key was read and the answer was no.
            Vector3 way = action == PuzzleEngine.MoveUp ? Vector3.forward
                        : action == PuzzleEngine.MoveDown ? Vector3.back
                        : action == PuzzleEngine.MoveLeft ? Vector3.left
                        : action == PuzzleEngine.MoveRight ? Vector3.right : Vector3.zero;
            if (way != Vector3.zero && avatar != null && walkIn == null && shown != null && objectMotion && bumpDistance > 0f)
            {
                StopBump();
                bump = StartCoroutine(Bump(transform.TransformDirection(way)));
            }
            Blocked?.Invoke(action);
        }

        // Out and back in a seventh of a second, facing the way she tried to go.
        private IEnumerator Bump(Vector3 worldWay)
        {
            Vector3 rest = AvatarPosition(shown.player);
            Vector3 reach = worldWay.normalized * (bumpDistance * transform.lossyScale.x);
            const float seconds = 0.16f;
            for (float t = 0f; t < seconds && avatar != null; t += Time.deltaTime)
            {
                avatar.position = rest + reach * Mathf.Sin(t / seconds * Mathf.PI);
                Face(worldWay);
                yield return null;
            }
            if (avatar != null) avatar.position = rest;
            bump = null;
        }

        // A real step, an undo or leaving the room ends the lean where it is;
        // whoever calls this puts her where she belongs right after.
        private void StopBump()
        {
            if (bump != null) StopCoroutine(bump);
            bump = null;
        }

        // ------------------------------------------------------------ sheets and memories
        // A sheet that the light lifts does not blink out: it is thrown up and
        // to the side and shrinks as it goes. The object under it is already
        // showing by then; the sheet is switched off when it has gone.
        private sealed class SheetFling
        {
            public Transform sheet;
            public Vector3 restPosition, restScale;
            public Coroutine motion;
        }

        private void FlingSheet(GameObject sheet)
        {
            var fling = new SheetFling
            {
                sheet = sheet.transform,
                restPosition = sheet.transform.localPosition,
                restScale = sheet.transform.localScale,
            };
            sheet.SetActive(true);
            fling.motion = StartCoroutine(Fling(fling));
            flings.Add(fling);
        }

        private IEnumerator Fling(SheetFling fling)
        {
            const float seconds = 0.45f;
            for (float t = 0f; t < seconds && fling.sheet != null; t += Time.deltaTime)
            {
                float u = t / seconds;
                fling.sheet.localPosition = fling.restPosition + new Vector3(0.6f * u, 2.0f * Mathf.Sin(u * Mathf.PI * 0.5f), 0f);
                fling.sheet.localScale = fling.restScale * Mathf.Lerp(1f, 0.1f, u * u);
                yield return null;
            }
            EndFling(fling);
            flings.Remove(fling);
        }

        // Back to how the sheet lies when it covers something, and out of sight.
        private static void EndFling(SheetFling fling)
        {
            if (fling.sheet == null) return;
            fling.sheet.localPosition = fling.restPosition;
            fling.sheet.localScale = fling.restScale;
            fling.sheet.gameObject.SetActive(false);
        }

        private void StopFlings()
        {
            foreach (var fling in flings)
            {
                if (fling.motion != null) StopCoroutine(fling.motion);
                EndFling(fling);
            }
            flings.Clear();
        }

        // Taking a memory is what each room is for, so it gets more than the
        // shrink every other pickup has: a ring of light running out over the
        // floor, a short flash that lights the things around it, and a handful
        // of sparks drifting up. Unlit, like the line outlines, so it reads
        // the same in a dark corner.
        private IEnumerator MemoryFlash(Vector3 localCell)
        {
            var holder = new GameObject("Memory flash").transform;
            holder.SetParent(root, false);
            holder.localPosition = localCell;

            var shader = Shader.Find("Sprites/Default");
            Material ringMaterial = null, sparkMaterial = null;
            Transform ring = null;
            var sparks = new List<(Transform t, Vector3 way)>();
            if (shader != null)
            {
                ringMaterial = new Material(shader) { mainTexture = RingFade, renderQueue = 3003, color = memoryFlashColor };
                var ringObject = new GameObject("Ring");
                ring = ringObject.transform;
                ring.SetParent(holder, false);
                ring.localPosition = new Vector3(0f, 0.03f, 0f);
                ringObject.AddComponent<MeshFilter>().sharedMesh = GlowStrip;
                var ringRenderer = ringObject.AddComponent<MeshRenderer>();
                ringRenderer.sharedMaterial = ringMaterial;
                ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                sparkMaterial = new Material(shader) { color = Color.Lerp(memoryFlashColor, Color.white, 0.5f), renderQueue = 3004 };
                for (int i = 0; i < 12; i++)
                {
                    var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(spark.GetComponent<Collider>());
                    spark.name = "Spark";
                    spark.transform.SetParent(holder, false);
                    spark.GetComponent<Renderer>().sharedMaterial = sparkMaterial;
                    float turn = i / 12f * Mathf.PI * 2f + UnityEngine.Random.value;
                    float out_ = UnityEngine.Random.Range(0.25f, 0.6f);
                    sparks.Add((spark.transform, new Vector3(Mathf.Cos(turn) * out_, UnityEngine.Random.Range(0.9f, 1.6f), Mathf.Sin(turn) * out_)));
                }
            }

            var lightObject = new GameObject("Flash");
            lightObject.transform.SetParent(holder, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            var flash = lightObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = memoryFlashColor;
            flash.range = 3.5f * transform.lossyScale.x;
            flash.shadows = LightShadows.None;

            const float seconds = 0.9f;
            for (float t = 0f; t < seconds && holder != null; t += Time.deltaTime)
            {
                float u = t / seconds;
                flash.intensity = 6f * Mathf.Sin(Mathf.Sqrt(u) * Mathf.PI); // up fast, down slowly
                if (ring != null)
                {
                    float wide = Mathf.Lerp(0.4f, 3.2f, 1f - (1f - u) * (1f - u));
                    ring.localScale = new Vector3(wide, 1f, wide);
                    ringMaterial.color = new Color(memoryFlashColor.r, memoryFlashColor.g, memoryFlashColor.b, 1f - u);
                }
                foreach (var (spark, way) in sparks)
                {
                    spark.localPosition = new Vector3(0f, 0.4f, 0f) + way * (1f - (1f - u) * (1f - u));
                    spark.localScale = Vector3.one * (0.07f * (1f - u));
                }
                yield return null;
            }
            if (holder != null) Destroy(holder.gameObject);
            if (ringMaterial != null) Destroy(ringMaterial);
            if (sparkMaterial != null) Destroy(sparkMaterial);
        }

        private static Texture2D RingFade
        {
            get
            {
                if (ringFade != null) return ringFade;
                const int size = 128;
                ringFade = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "Ring fade", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                };
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float far = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f).magnitude;
                        // nothing in the middle, brightest near the rim, soft on both sides
                        float a = Mathf.Clamp01(1f - Mathf.Abs(far - 0.78f) / 0.2f);
                        ringFade.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                ringFade.Apply();
                return ringFade;
            }
        }

        public void ShowHint(char? nextAction)
        {
            Hinted?.Invoke(nextAction);
            // The cell the next move goes to glows for a moment; a press or a
            // wait lights her own cell. Off the known path there is nothing to show.
            if (nextAction.HasValue && shown != null && (hintLook ??= MakeGlowLook(hintColor)) != null)
            {
                Cell target = shown.player;
                switch (nextAction.Value)
                {
                    case PuzzleEngine.MoveUp: target = shown.player + Cell.Up; break;
                    case PuzzleEngine.MoveDown: target = shown.player + Cell.Down; break;
                    case PuzzleEngine.MoveLeft: target = shown.player + Cell.Left; break;
                    case PuzzleEngine.MoveRight: target = shown.player + Cell.Right; break;
                }
                ClearHint();
                hintMarker = new GameObject("Hint");
                hintMarker.transform.SetParent(root, false);
                GlowOutline(hintMarker.transform, new List<Cell> { target }, null, hintLook);
                hintShownAt = Time.time;
            }
            Debug.Log(nextAction.HasValue ? $"[Puzzle] Hint: next action '{nextAction.Value}'" : "[Puzzle] Hint: undo until you are back on track");
        }

        // The game's reaction to solving lives in ChapterPuzzleBridge; this is
        // only a trace for the Console.
        public void ShowSolved(bool memoryFound) =>
            Debug.Log($"[Puzzle] Solved! Memory found: {memoryFound}");

        // ------------------------------------------------------------ goal markers
        // What the room wants is painted on the floor, so it can be read
        // without a tutorial: where things have to stand, where the light
        // falls, and where the way out is.
        private static readonly Color LightColor = new Color(1.00f, 0.95f, 0.70f);

        // Draws everything the goal of the room needs on the floor.
        // A copy of the first object of the spot's kind, made of the ghost
        // material, standing on the spot. The real object's art is used, bare,
        // so a covered easel shows as the easel it will be once uncovered.
        private void BuildSpotGhost(LevelData level, Cell cell, string kind)
        {
            var source = level.objects.Find(o => o.kind == kind);
            if (source == null) return;
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) return;
            ghostMaterial ??= new Material(shader) { mainTexture = Texture2D.whiteTexture, color = spotGhostColor, renderQueue = 3002 };

            var ghost = CreateObject(source, out _);
            ghost.name = $"Spot ghost {kind}";
            ghost.transform.localPosition = CellToLocal(cell);
            foreach (var r in ghost.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int m = 0; m < mats.Length; m++) mats[m] = ghostMaterial;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            ghosts.Add(new SpotGhost { cell = cell, kind = kind, ghost = ghost });
        }

        private void BuildGoalMarkers(LevelData level)
        {
            // The column of light: covered things lose their sheet in it.
            if (level.rules.windowCol.HasValue && windowSpotLight)
            {
                BuildWindowLight(level, level.rules.windowCol.Value);
            }
            else if (level.rules.windowCol.HasValue && level.objects.Exists(o => o.covered) && windowSunbeam
                     && BuildSunbeam(level, level.rules.windowCol.Value))
            {
                // Drawn as sunlight.
            }
            else if (level.rules.windowCol.HasValue && level.objects.Exists(o => o.covered))
            {
                // Pale tiles down the lit column, where the light matters:
                // only a room with something under a sheet has a use for it.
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
                if (spotGhosts) BuildSpotGhost(level, spot.cell, spot.kind);
            }

            // The way out is a thin frame round its cell, like the outline of
            // a switch's line: faint grey while closed, green once the room is
            // done. The floor of the room shows through. ShowInstant picks the
            // frame, Update makes the green one breathe.
            exitClosedFrame = exitOpenFrame = null;
            Cell? exit = engine.ExitCell;
            if (exit.HasValue && showExitTile)
            {
                var cells = new List<Cell> { exit.Value };
                exitClosedFrame = new GameObject("Exit (closed)");
                exitClosedFrame.transform.SetParent(root, false);
                OutlineCells(exitClosedFrame.transform, cells, exitClosedColor, null);

                exitOpenFrame = new GameObject("Exit (open)");
                exitOpenFrame.transform.SetParent(root, false);
                OutlineCells(exitOpenFrame.transform, cells, exitOpenColor, null);
                exitOpenMaterial = new Material(exitOpenFrame.GetComponentInChildren<Renderer>().sharedMaterial);
                foreach (var r in exitOpenFrame.GetComponentsInChildren<Renderer>()) r.sharedMaterial = exitOpenMaterial;
                exitOpenFrame.SetActive(false);
            }
        }

        // The open exit fades between its green and a paler one, slowly, so
        // it draws the eye without blinking.
        private void BreatheExit()
        {
            if (exitOpenFrame == null || !exitOpenFrame.activeSelf) return;
            float k = (Mathf.Sin(Time.time * exitBreathSpeed * Mathf.PI * 2f) + 1f) * 0.5f;
            exitOpenMaterial.color = Color.Lerp(Color.Lerp(exitOpenColor, Color.white, 0.55f), exitOpenColor, k);
        }

        // The column of light drawn as sunlight, without a real light: a warm
        // glow lying on the floor of the lit cells and a haze joining it to the
        // window, so the player sees where the light comes in and where it
        // lands. All unlit Sprites/Default, which every build has. False when
        // that shader is missing or the column is all wall, so the caller can
        // fall back to the pale tiles.
        private bool BuildSunbeam(LevelData level, int column)
        {
            int first = -1, last = -1;
            for (int r = 0; r < LevelData.Rows; r++)
            {
                if (level.TerrainAt(new Cell(r, column)) == '#') continue;
                if (first < 0) first = r;
                last = r;
            }
            var shader = Shader.Find("Sprites/Default");
            if (first < 0 || shader == null) return false;

            sunLook ??= MakeGlowLook(windowLightColor);
            if (sunLook == null) return false;
            var holder = new GameObject("Sunbeam").transform;
            holder.SetParent(root, false);

            // Floor: one patch per lit cell, so walls inside the run stay dark,
            // with a soft rim along the two long sides of the column.
            for (int r = first; r <= last; r++)
            {
                var cell = new Cell(r, column);
                if (level.TerrainAt(cell) == '#') continue;
                Vector3 c = CellToLocal(cell, 0f);
                GlowPiece(holder, c + Vector3.up * 0.013f, Vector3.forward, 0.96f, 1f, sunLook.fill);
                foreach (float side in new[] { -0.46f, 0.46f })
                    GlowPiece(holder, c + new Vector3(side, 0.015f, 0f), Vector3.forward, lineHaloWidth * 1.6f, 1f, sunLook.halo);
            }

            if (sunbeamHaze <= 0f) return true;

            // Haze: a frustum from the floor strip up to a small patch at the
            // window. Brighter low down, fading towards the window, so it reads
            // as light settling on the floor rather than a solid block.
            float x0 = column - 0.48f, x1 = column + 0.48f;
            float z0 = -first + 0.48f, z1 = -last - 0.48f;
            Vector3 middle = new Vector3(column, 0f, -(first + last) * 0.5f);
            Vector3 top = middle + windowLightSource;
            const float shrink = 0.35f;
            Vector3 Up(Vector3 floor) => top + (floor - middle) * shrink;
            var floorCorners = new[]
            {
                new Vector3(x0, 0.02f, z0), new Vector3(x1, 0.02f, z0),
                new Vector3(x1, 0.02f, z1), new Vector3(x0, 0.02f, z1),
            };
            var vertices = new List<Vector3>();
            var colours = new List<Color>();
            var triangles = new List<int>();
            Color low = new Color(1f, 1f, 1f, 1f), high = new Color(1f, 1f, 1f, 0f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = floorCorners[i], b = floorCorners[(i + 1) % 4];
                int v = vertices.Count;
                vertices.AddRange(new[] { a, b, Up(b), Up(a) });
                colours.AddRange(new[] { low, low, high, high });
                triangles.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 });
            }
            var mesh = new Mesh { name = "Sunbeam haze" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            sunHaze ??= new Material(shader) { mainTexture = Texture2D.whiteTexture, renderQueue = 2999 };
            var go = new GameObject("Haze");
            go.transform.SetParent(holder, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var hazeRenderer = go.AddComponent<MeshRenderer>();
            hazeRenderer.sharedMaterial = sunHaze;
            hazeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            hazeRenderer.receiveShadows = false;
            return true;
        }

        // The column of light drawn as real light. A spot light stands where
        // the room's window is (windowLightSource) and is aimed at the middle
        // of the cells the light reaches. Its cone is opened just wide enough to
        // cover the first and the last of them, so on the floor it reads as a
        // long patch of sun along the column rather than a round spot.
        private void BuildWindowLight(LevelData level, int column)
        {
            int first = -1, last = -1;
            for (int r = 0; r < LevelData.Rows; r++)
            {
                if (level.TerrainAt(new Cell(r, column)) == '#') continue;
                if (first < 0) first = r;
                last = r;
            }
            if (first < 0) return; // the whole column is wall: nothing to light

            // Row r lies at z = -r in grid space, column c at x = c.
            Vector3 target = new Vector3(column, 0f, -(first + last) * 0.5f);
            Vector3 source = target + windowLightSource;
            Vector3 nearEnd = new Vector3(column, 0f, -first + 0.5f);
            Vector3 farEnd = new Vector3(column, 0f, -last - 0.5f);

            var holder = new GameObject("Window light");
            holder.transform.SetParent(root, false);
            holder.transform.localPosition = source;

            // Angles are measured in world space: the grid is scaled to the
            // room, and a light's range and cone do not follow that scale.
            Vector3 from = root.TransformPoint(source);
            Vector3 aim = root.TransformPoint(target) - from;
            holder.transform.rotation = Quaternion.LookRotation(aim);
            float half = Mathf.Max(Vector3.Angle(aim, root.TransformPoint(nearEnd) - from),
                                   Vector3.Angle(aim, root.TransformPoint(farEnd) - from));

            var light = holder.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = windowLightColor;
            light.intensity = windowLightIntensity;
            light.spotAngle = Mathf.Clamp(half * 2f + windowLightSpread, 1f, 179f);
            light.innerSpotAngle = light.spotAngle * 0.6f;
            light.range = Mathf.Max((root.TransformPoint(farEnd) - from).magnitude,
                                    (root.TransformPoint(nearEnd) - from).magnitude) * 1.3f;
            // The project's URP settings give extra lights no shadows anyway;
            // saying so here keeps the web build from trying.
            light.shadows = LightShadows.None;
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

            height = PlaceModel(entry, holder.transform);
            return holder;
        }

        // Puts the entry's model under 'holder', sized and centred on it, and
        // returns its height in cells.
        private float PlaceModel(PuzzleArtSet.Entry entry, Transform holder)
        {
            var model = Instantiate(entry.model, holder);
            model.name = entry.model.name;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, entry.yaw, 0f) * model.transform.localRotation;
            // A puzzle object is scenery driven by the view. A collider or a
            // script the model brought along (the falling-obstacle prefabs have
            // both) must not push Felicity around or run on its own.
            foreach (var col in model.GetComponentsInChildren<Collider>()) col.enabled = false;
            foreach (var body in model.GetComponentsInChildren<Rigidbody>()) body.isKinematic = true;
            foreach (var script in model.GetComponentsInChildren<MonoBehaviour>()) script.enabled = false;

            return FitToCell(holder, model.transform, entry);
        }

        // Scales the model so its widest side on the floor is 'footprint' cells
        // (and no taller than maxHeight), then shifts it so it stands on the
        // floor in the middle of the cell. Models come in whatever size and
        // with whatever pivot the artist exported; this keeps the level files
        // and the art independent of each other.
        private static float FitToCell(Transform holder, Transform model, PuzzleArtSet.Entry entry)
        {
            if (!TryLocalBounds(holder, model, out Bounds b)) return 0.75f;

            float k;
            if (entry.keepImportedSize)
            {
                // The grid is scaled to the room (one cell = 1.6 m), and the
                // holder inherits that. Undo it, so one metre of the model is
                // one metre in the world, the same as Felicity's own model.
                k = 1f / Mathf.Max(0.0001f, holder.lossyScale.x);
            }
            else
            {
                float widest = Mathf.Max(b.size.x, b.size.z);
                k = widest > 0.0001f ? entry.footprint / widest : 1f;
                if (entry.maxHeight > 0f && b.size.y * k > entry.maxHeight) k = entry.maxHeight / b.size.y;
            }

            model.localScale *= k;
            // The model was at the holder's origin, so scaling it by k moved the
            // centre of its bounds to b.center * k. Bring that back over the cell
            // and lift it by half its height.
            model.localPosition = new Vector3(-b.center.x * k, -b.min.y * k, -b.center.z * k);
            return b.size.y * k;
        }

        // Moves everything the object is made of into a holder of its own, so
        // it can be switched off while a sheet hangs over it.
        private static GameObject HoldBody(ObjectDef o, GameObject go)
        {
            var body = new GameObject($"{o.id} body");
            body.transform.SetParent(go.transform, false);
            for (int c = go.transform.childCount - 1; c >= 0; c--)
            {
                var child = go.transform.GetChild(c);
                if (child != body.transform) child.SetParent(body.transform, false);
            }
            return body;
        }

        // The artists made one dust sheet, the one over the Atelier's lamp.
        // Here its cloth alone is taken out of that model and pulled to the
        // width and height of whatever stands under it, so an easel or a
        // canvas is covered by the same cloth instead of a pale box.
        private const string SheetKey = "sheet";

        private GameObject DrapeSheet(ObjectDef o, GameObject go, GameObject body, PuzzleArtSet.Entry cloth)
        {
            var sheet = new GameObject($"{o.id} sheet");
            sheet.transform.SetParent(go.transform, false);
            var model = Instantiate(cloth.model, sheet.transform);
            model.name = cloth.model.name;
            model.transform.localPosition = Vector3.zero;
            foreach (var col in model.GetComponentsInChildren<Collider>()) col.enabled = false;
            // Only the cloth: the lamp that stands under it in the file stays out.
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                if (r.name.IndexOf(sheetMeshName, StringComparison.OrdinalIgnoreCase) < 0) r.gameObject.SetActive(false);

            if (!TryLocalBounds(go.transform, body.transform, out Bounds under) ||
                !TryLocalBounds(go.transform, model.transform, out Bounds over) || over.size.y < 0.0001f)
                return sheet;

            // A little wider than the thing, so the cloth hangs past its edges,
            // and never so small that a brush under it could be overlooked.
            float wide = Mathf.Max(0.6f, Mathf.Max(under.size.x, under.size.z) * 1.25f) / Mathf.Max(0.0001f, Mathf.Max(over.size.x, over.size.z));
            float tall = Mathf.Max(0.45f, under.size.y * 1.04f) / over.size.y;
            model.transform.localScale = Vector3.Scale(model.transform.localScale, new Vector3(wide, tall, wide));
            if (TryLocalBounds(go.transform, model.transform, out over))
                model.transform.localPosition += new Vector3(under.center.x - over.center.x, -over.min.y, under.center.z - over.center.z);
            return sheet;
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

        // Colours of the stand-in tiles, keyed by the terrain letters of the level files.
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

        // Colours of the stand-in cubes, for kinds that have no model yet.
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

        // A coloured box under root, with its own material (it may be recoloured later).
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

        // A fresh material per call: only for the few things that change colour
        // on their own. Everything else shares materials through Shape().
        private static void SetColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            var m = new Material(r.sharedMaterial != null ? r.sharedMaterial : new Material(Shader.Find("Universal Render Pipeline/Lit")));
            m.color = color;
            r.sharedMaterial = m;
        }

        // Removes what the last Build() made, so a level can be loaded again in place.
        private void ClearRoom()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name == RoomName) Destroy(child.gameObject);
            }
            root = null;
            shown = null;
            exitClosedFrame = exitOpenFrame = null;
            if (exitOpenMaterial != null) Destroy(exitOpenMaterial);
            exitOpenMaterial = null;
            objectViews.Clear();
            sheets.Clear();
            coveredBodies.Clear();
            usedDoorFrames.Clear();
            doorSwingSide.Clear();
            frameContentViews.Clear();
            obstacleObjects.Clear();
            memoryViews.Clear();
            foreach (var clips in clipPlayers.Values) clips.Destroy();
            clipPlayers.Clear();
            guardClips?.Destroy();
            guardClips = null;
            guard = null;
            if (guardMove != null) StopCoroutine(guardMove);
            guardMove = null;
            furnitureLookup = null;
            foreach (var sw in switchViews.Values) if (sw.motion != null) StopCoroutine(sw.motion);
            switchViews.Clear();
            switchTop.Clear();
            switchIdle.Clear();
            hintMarker = null;
            lineGlows.Clear();
            lineGlowUntil.Clear();
            previewing = null;
            exitReported = null;
            innerDoorHinges.Clear();
            innerPiles.Clear();
            if (standSymbol != null) { Destroy(standSymbol); standSymbol = null; }
            foreach (var door in fadingDoors) door.Release();
            fadingDoors.Clear();
            exitDoorHinge = null;
            matSpots.Clear();
            ghosts.Clear();
            standViews.Clear();
            stairVoidTiles.Clear();
            dustTrails.Clear();
            StopBump();
            StopFlings();
            if (stairsClosing != null) { StopCoroutine(stairsClosing); stairsClosing = null; }
            foreach (var landing in landings) if (landing != null) StopCoroutine(landing);
            landings.Clear();
            guardLetsBy = false;
        }
    }
}
