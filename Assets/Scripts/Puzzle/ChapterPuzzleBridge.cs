using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ShiftHappens.Puzzles;

/*
 * Connects one puzzle room (PuzzleController + RoomPuzzleView) to the Chapter it
 * belongs to. Nothing in the Chapter / GameManager / Player scripts knows about
 * the puzzle package, and the puzzle package knows nothing about them; this is
 * the only place where the two meet.
 *
 * What it does, in order:
 *   1. The room is built as soon as the scene loads, but its keys are off.
 *   2. Chapter raises PlayerEnterPuzzle (from StartChapter or PuzzleStartTrigger).
 *      She is in Puzzle mode at that point and stays in it for the whole puzzle.
 *      The bridge turns her CharacterController off and hands her transform to
 *      the view. She walks onto the start cell and the puzzle keys go on.
 *      With walkInByHand the player walks her from the door onto the start
 *      cell with the hallway controls, and the grid takes over there; she
 *      never walks into the room on her own.
 *   3. While the puzzle runs, the view moves her one cell at a time. The bridge
 *      only forwards "walking / not walking" to her animator, plays the walk
 *      clip a little faster than in the hallway (walkClipSpeed), and plays
 *      sounds.
 *   4. PuzzleController raises Solved; she is standing on the exit cell.
 *      The bridge walks her out of the room, past its door, shuts the door,
 *      closes the room behind her with invisible walls and gives her back in
 *      hallway mode. A solved room never takes her back onto the grid. From
 *      there the player walks her to the Chapter's complete trigger, the same
 *      way every Chapter ends.
 *
 * It is also the place to listen to what happens inside the puzzle. The public
 * events below (MemoryFound, MemoryLost, PuzzleRestarted, PuzzleSolved,
 * SwitchShifted, SwitchBlocked, LineSkipped, PaintingPickedUp, PaintingPutDown,
 * ObjectUncovered, ObjectPlaced, FollowerJoined, FollowerHome, ExitOpened) are
 * raised from here, so sound, dialogue or UI scripts can subscribe to them
 * without reading the puzzle code (Assets/Scripts/Puzzle/PUZZLE_SOUND_HOOKS.md
 * lists them with the room each one belongs to):
 *
 *     bridge.ObjectPlaced += id => AudioManager.Instance.PlaySFX(SFXID.Something);
 *
 * MemoryFound and MemoryLost always come in turns: an undo or a restart that
 * takes the memory back raises MemoryLost, picking it up again raises
 * MemoryFound again. A counter that follows both never drifts.
 *
 * The two follower sounds (the cat) are the one thing played from here with
 * an AudioSource of its own instead of the AudioManager: they are not in the
 * game's audio library, and adding them there is the audio team's call.
 *
 * Put it on the Puzzle object of a Chapter (menu: Shift Happens > Add Puzzle To
 * Selected Chapter does that and fills the fields).
 */
public class ChapterPuzzleBridge : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Chapter chapter;
    [SerializeField] private PuzzleController puzzle;
    [SerializeField] private RoomPuzzleView view;

    [Header("Entering the room")]
    [Tooltip("Off: the moment she comes through the door she is walked onto the start cell on her own " +
             "and held there; the puzzle keys work once she stands on it. On: she keeps her hallway walk " +
             "and the player walks her in, and the grid takes her over on the start cell.")]
    [SerializeField] private bool walkInByHand = false;
    [Tooltip("How close to the middle of the start cell she has to be walked, in cells, before the grid " +
             "takes her. 0.5 is the edge of the cell.")]
    [SerializeField] private float startCellReach = 0.35f;
    [Tooltip("Floor of the room outside the puzzle grid that she may walk on before the grid " +
             "takes her, as cells (x = row, y = column; rows past the last one and negative " +
             "columns are fine). Anything else is a wall or the void. Empty: she may only walk " +
             "the straight way from the door to the start cell.")]
    [SerializeField] private List<Vector2Int> walkInArea = new List<Vector2Int>();
    [Tooltip("Half the width of that straight way, in cells, when no area is given.")]
    [SerializeField] private float walkInHalfWidth = 0.45f;
    [Tooltip("How far, in cells, she keeps from the edge of the floor: about half her width.")]
    [SerializeField] private float walkInBodyRadius = 0.15f;

    [Header("When the puzzle is solved")]
    [Tooltip("Off: she gets her hallway movement back at the door and the player walks her through " +
             "the exit hallway to the Chapter's own complete trigger. On: the Chapter is completed " +
             "right away and the next one loads, skipping the exit hallway.")]
    [SerializeField] private bool completeChapterOnSolve = false;
    [Tooltip("Seconds between the last move and handing her back, so the player sees the result.")]
    [SerializeField] private float completeDelay = 1f;
    [Tooltip("How many cells past the exit she is walked before the player gets her back. " +
             "If the Chapter has a hallway trigger just outside the exit she is walked through it.")]
    [SerializeField] private float stepOutCells = 1f;
    [Tooltip("Once she is out, close the room with invisible walls on all four sides, so she " +
             "cannot walk back into it, not even round the side of the exit.")]
    [SerializeField] private bool closeRoomBehindHer = true;
    [Tooltip("How far past the exit's own door she is walked, in cells, when the room has one. " +
             "Enough for her to stand clear of it once it has shut.")]
    [SerializeField] private float clearOfDoorCells = 0.4f;

    [Header("Debugging")]
    [Tooltip("Write every event below to the Console as it is raised. Editor only; a build never logs them.")]
    [SerializeField] private bool logEvents = true;

    [Header("Follower sounds")]
    [Tooltip("Played once when the room's follower starts to trail behind her (the cat's hello). Empty: no sound.")]
    [SerializeField] private AudioClip followerJoinSound;
    [Tooltip("Played when a follower reaches its place (the cat in its basket). Empty: no sound.")]
    [SerializeField] private AudioClip followerHomeSound;
    [Range(0f, 1f)] [SerializeField] private float followerSoundVolume = 0.8f;

    [Tooltip("How fast her walk clip plays while she walks on the grid (1 = as in the hallway). " +
             "Only the animation is quicker; her walking speed stays avatarSpeed.")]
    [SerializeField] private float walkClipSpeed = 1.4f;

    // ---- What happens in the puzzle, for any script that wants to react ----

    /// <summary>She found the memory of this room. Argument: level id ("L1").</summary>
    public event Action<string> MemoryFound;
    /// <summary>
    /// The memory she had found is gone again, because the player undid the
    /// step or started the room over. Argument: level id. A counter that went
    /// up on MemoryFound goes back down here.
    /// </summary>
    public event Action<string> MemoryLost;
    /// <summary>The player started the room over (R). Argument: level id. Raised after MemoryLost, if any.</summary>
    public event Action<string> PuzzleRestarted;
    /// <summary>The room is solved. Arguments: level id, and whether the memory was found too.</summary>
    public event Action<string, bool> PuzzleSolved;
    /// <summary>She pressed a switch and its line moved. Argument: line id ("R3"). A double switch raises it once per line.</summary>
    public event Action<string> SwitchShifted;
    /// <summary>She pressed a switch but its line cannot move (something is in the way).</summary>
    public event Action SwitchBlocked;
    /// <summary>
    /// A line that moves on its own (the colleague's answer in the Office, the
    /// workers in the Gallery) could not move this time: she or a person stands
    /// on the cell at its end. The turn goes on without it. Argument: line id.
    /// </summary>
    public event Action<string> LineSkipped;
    /// <summary>Gallery: she lifted a painting, off the floor or down from a frame. Argument: painting id.</summary>
    public event Action<string> PaintingPickedUp;
    /// <summary>
    /// Gallery: she put the painting she carried down, into a frame or onto the
    /// floor, right or wrong. ObjectPlaced follows when it was its own frame.
    /// Argument: painting id.
    /// </summary>
    public event Action<string> PaintingPutDown;
    /// <summary>The light fell on a covered object and it lost its sheet. Argument: object id.</summary>
    public event Action<string> ObjectUncovered;
    /// <summary>An object reached the place the room wants it in (a spot, or its frame). Argument: object id.</summary>
    public event Action<string> ObjectPlaced;
    /// <summary>Something started to trail behind her (the cat on the last floor). Argument: object id.</summary>
    public event Action<string> FollowerJoined;
    /// <summary>A follower reached its place (the cat in its basket, the dishes on their mat). Argument: object id.</summary>
    public event Action<string> FollowerHome;
    /// <summary>
    /// The way out of the room just opened: the goal is done and she may walk
    /// out. In rooms whose exit is open from the start it is raised as soon as
    /// she enters. Raised again if an undo closes the exit and it opens anew.
    /// </summary>
    public event Action ExitOpened;
    /// <summary>She stands on the start cell and the puzzle keys have just gone on.</summary>
    public event Action GridTookHer;
    /// <summary>The room is solved and she has just been given back in hallway mode.</summary>
    public event Action HandedBackToHallway;

    public PuzzleController Puzzle => puzzle;
    public RoomPuzzleView View => view;
    /// <summary>Felicity, once she has entered the puzzle; null before.</summary>
    public Transform PlayerTransform => player != null ? player.transform : null;

    private GameObject roomWalls;                       // made once she has left the room
    private bool solved;                                // set for good once the room is solved
    private PlayerController player;                    // found when she enters the puzzle
    private PlayerAnimationController playerAnimation;
    private CharacterController playerBody;
    private Animator playerAnimator;                    // its footstep events are muted on the grid
    private bool avatarWalking, avatarRunning;           // what the view last said, for the walk clip's pace
    private PlayerAudio playerAudio;                    // plays one footstep per cell instead
    private bool stepWasPressOrWait;                    // set by the events of the step being shown
    private bool playing;                               // true from the moment she enters until she is handed back
    private bool walkingIn;                             // the player walks her from the door to the grid
    private Vector2 walkInFrom;                         // where she stood when she came in, in grid units
    private Vector2 lastGoodSpot;                       // her last place on the walk-in floor, in grid units
    private bool exitOpen;                              // the view's last word on the exit
    private bool memoryHeld;
    private AudioSource ownSounds;      // for the few sounds that are not in the game's audio library
    private bool followerGreeted;       // the follower has made its sound for this attempt                            // the memory as last reported: found and not taken back
    private bool doorSoundPlayed;                       // the door was heard for the current opening
    private const string TutorialLevelId = "L0";

    // The fields are filled by the setup menu; the lookups only cover a
    // Puzzle object that was put together by hand.
    private void Awake()
    {
        if (chapter == null) chapter = GetComponentInParent<Chapter>();
        if (puzzle == null) puzzle = GetComponent<PuzzleController>();
        if (view == null) view = GetComponent<RoomPuzzleView>();

        // Awake runs before the controller's Start, so the room appears with its
        // keys already off and a key pressed on the stairs cannot move anything.
        if (puzzle != null) puzzle.InputEnabled = false;
    }

    // Subscriptions live between OnEnable and OnDisable, so a Chapter that is
    // switched off and on again does not end up listening twice.
    private void OnEnable()
    {
        if (chapter == null || puzzle == null || view == null)
        {
            Debug.LogError("ChapterPuzzleBridge needs a Chapter, a PuzzleController and a RoomPuzzleView.", this);
            return;
        }
        chapter.PlayerEnterPuzzle += HandlePlayerEnteredPuzzle;
        puzzle.Solved += HandleSolved;
        puzzle.Restarted += HandleRestarted;
        puzzle.Undone += HandleUndone;
        view.AvatarWalking += HandleAvatarWalking;
        view.AvatarRunning += HandleAvatarRunning;
        view.WantsRun = () => puzzle.RunHeld;
        view.EventShown += HandlePuzzleEvent;
        view.StepShown += HandleStep;
        view.Blocked += HandleBlocked;
        view.ExitStateChanged += HandleExitState;
        view.ExitDoorSwinging += HandleExitDoorSwinging;
    }

    private void OnDisable()
    {
        if (chapter != null) chapter.PlayerEnterPuzzle -= HandlePlayerEnteredPuzzle;
        if (puzzle != null)
        {
            puzzle.Solved -= HandleSolved;
            puzzle.Restarted -= HandleRestarted;
            puzzle.Undone -= HandleUndone;
        }
        if (view != null)
        {
            view.AvatarWalking -= HandleAvatarWalking;
            view.AvatarRunning -= HandleAvatarRunning;
            view.WantsRun = null;
            view.EventShown -= HandlePuzzleEvent;
            view.StepShown -= HandleStep;
            view.Blocked -= HandleBlocked;
            view.ExitStateChanged -= HandleExitState;
            view.ExitDoorSwinging -= HandleExitDoorSwinging;
        }
        // The Chapter scene can be unloaded while the puzzle still holds the
        // player (she lives in the Persistent scene). Never leave her frozen.
        if (playing) ReleasePlayer();
    }

    // Chapter's signal that she has reached the room. From here to ReleasePlayer
    // the bridge is responsible for her.
    private void HandlePlayerEnteredPuzzle(Chapter enteredChapter)
    {
        // A solved room is finished. If she reaches the entry trigger again
        // (a gap in the hallway's bounds, say), she must not be put back on a
        // grid where nothing can move any more.
        if (playing || solved) return;

        // The player belongs to the Persistent scene, so she cannot be dragged
        // into a field of a Chapter scene. There is exactly one in the game.
        player = FindFirstObjectByType<PlayerController>();
        if (player == null)
        {
            Debug.LogError("ChapterPuzzleBridge: no PlayerController in the loaded scenes.", this);
            return;
        }
        playerAnimation = player.GetComponent<PlayerAnimationController>();
        playerBody = player.GetComponent<CharacterController>();
        playerAnimator = player.GetComponentInChildren<Animator>();
        playerAudio = player.GetComponentInChildren<PlayerAudio>();

        playing = true;

        // The room was built while she was still on the stairs. If its exit was
        // open from the start, now is the moment the player can hear about it.
        if (exitOpen) RaiseExitOpened();

        if (walkInByHand)
        {
            // Chapter has just put her in Puzzle mode, which freezes her. Give
            // the hallway walk back until she reaches the start cell herself.
            player.EnterHallwayMode();
            StartCoroutine(WaitForStartCell());
            return;
        }
        TakeOverOnGrid();
    }

    // Runs while the player walks her in by hand. The trigger that started the
    // puzzle sits in the doorway, so the start cell is a few steps away.
    private IEnumerator WaitForStartCell()
    {
        while (playing && puzzle.Level == null) yield return null;
        walkInFrom = view.WorldToGrid(player.transform.position);
        lastGoodSpot = walkInFrom;
        walkingIn = true;
        Log($"Walking in by hand from grid {walkInFrom}, start cell {puzzle.Level.player}");
        while (playing && !ReachedTheGrid()) yield return null;
        walkingIn = false;
        if (playing) TakeOverOnGrid();
    }

    // While she walks in by hand she has the hallway walk, which knows nothing
    // of the room: no gravity and no walls of its own. So she is kept on the
    // room's floor here: the cells of walkInArea and the start cell of the
    // grid. A step that would leave that floor is taken back. Runs after PlayerController has moved her for
    // this frame.
    private void LateUpdate()
    {
        if (!walkingIn || player == null) return;

        Vector2 at = view.WorldToGrid(player.transform.position);
        Vector2 kept;
        if (walkInArea.Count == 0)
        {
            kept = KeepOnStraightWay(at);
        }
        else if (OnWalkInFloor(at))
        {
            kept = at;
        }
        else
        {
            // She comes in standing in the doorway, which is not floor of the
            // room yet. From there any step towards the start cell is fine,
            // or she could never get in.
            Vector2 start = new Vector2(puzzle.Level.player.r, puzzle.Level.player.c);
            bool cameFromDoor = !OnWalkInFloor(lastGoodSpot);
            kept = cameFromDoor && (at - start).sqrMagnitude < (lastGoodSpot - start).sqrMagnitude ? at : lastGoodSpot;
        }
        lastGoodSpot = kept;
        if ((kept - at).sqrMagnitude < 0.000001f) return;

        Vector3 world = view.GridToWorld(kept.x, kept.y);
        world.y = player.transform.position.y;
        // A CharacterController that is on puts her back where it thinks she
        // is, so it is switched off for the move.
        bool bodyOn = playerBody != null && playerBody.enabled;
        if (bodyOn) playerBody.enabled = false;
        player.transform.position = world;
        if (bodyOn) playerBody.enabled = true;
    }

    // Her middle and four points round it, a body radius away, must all be on
    // floor: an area cell or a cell of the grid.
    private bool OnWalkInFloor(Vector2 at)
    {
        float r = walkInBodyRadius;
        return IsWalkInCell(at) && IsWalkInCell(at + new Vector2(r, 0f)) && IsWalkInCell(at - new Vector2(r, 0f))
            && IsWalkInCell(at + new Vector2(0f, r)) && IsWalkInCell(at - new Vector2(0f, r));
    }

    // The cell a point falls in is the nearest whole row and column. Of the
    // grid only the start cell is open to her: that is where the puzzle
    // begins, and she has to be walked onto it.
    private bool IsWalkInCell(Vector2 at)
    {
        var cell = new Vector2Int(Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.y));
        Cell start = puzzle.Level.player;
        return (cell.x == start.r && cell.y == start.c) || walkInArea.Contains(cell);
    }

    // Without an area: the straight way from where she came in to the start
    // cell, a little under a cell wide.
    private Vector2 KeepOnStraightWay(Vector2 at)
    {
        Cell start = puzzle.Level.player;
        Vector2 a = walkInFrom, b = new Vector2(start.r, start.c);
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector2.Dot(at - a, ab) / ab.sqrMagnitude) : 0f;
        Vector2 onPath = a + ab * t;
        Vector2 off = at - onPath;
        return off.magnitude <= walkInHalfWidth ? at : onPath + off.normalized * walkInHalfWidth;
    }

    // The grid takes her once the player has walked her inside the start
    // cell and close enough to its middle along the way she came in. Sideways
    // she only has to be inside the cell. Players rarely walk in dead straight,
    // and the walk-in lets her stray almost half a cell to the side, so asking
    // for the middle on both axes left some of them standing on the cell with
    // the puzzle never starting (seen in the Atelier, whose door is at the side).
    // What is left for the view is to straighten her up on the cell, a short
    // step, so she is never seen walking into the room on her own.
    //
    // The last test is a safety net. LateUpdate keeps her off every other
    // cell of the grid, but should she end up on one anyway she is taken at
    // once: free walking must never go on inside the room, where the hallway
    // walk knows nothing of the walls or the switches.
    private bool ReachedTheGrid()
    {
        Cell start = puzzle.Level.player;
        Vector2 at = view.WorldToGrid(player.transform.position); // x is the row, y the column
        float offRow = Mathf.Abs(at.x - start.r), offCol = Mathf.Abs(at.y - start.c);

        // She came in along the rows when the door is further off in rows than in columns.
        bool alongRows = Mathf.Abs(walkInFrom.x - start.r) >= Mathf.Abs(walkInFrom.y - start.c);
        float ahead = alongRows ? offRow : offCol, aside = alongRows ? offCol : offRow;
        bool onStart = ahead <= startCellReach && aside <= 0.5f;

        bool onGrid = at.x > -0.5f && at.x < LevelData.Rows - 0.5f && at.y > -0.5f && at.y < LevelData.Cols - 0.5f;
        bool onAnotherCell = onGrid && (offRow > 0.5f || offCol > 0.5f);
        return onStart || onAnotherCell;
    }

    // From here on the grid moves her and the player's keys go to the puzzle.
    private void TakeOverOnGrid()
    {
        Log($"Grid takes her at {view.WorldToGrid(player.transform.position)}");
        player.ChangeMode(PlayerMode.Puzzle);

        // Footsteps. The walk clip calls WalkingSound twice per loop, once per
        // foot. In the hallway she walks without stopping and that is right.
        // On the grid she walks one cell and stops, and a cell takes long
        // enough for both feet to fire, so a single move sounded like two
        // steps. While she is on the grid the clip's events are muted and
        // HandleStep plays exactly one footstep for every cell she walks.
        SetAnimationFootsteps(false);

        // She stays in Puzzle mode until she is handed back. PlayerController
        // does not move her in Puzzle mode, so the grid is the only thing that does.

        // A CharacterController that is on overrides direct changes to the
        // transform, and it would also collide with the puzzle furniture.
        if (playerBody != null) playerBody.enabled = false;

        // Walked in by hand, a move key still held is the player walking on
        // into the room, so it carries on as the first step on the grid.
        // Walked in on her own, the key held belongs to the hallway and is
        // ignored until it is let go.
        if (walkInByHand) view.AttachAvatar(player.transform, () => { puzzle.EnableInputKeepingHeldMove(); GridTookHer?.Invoke(); });
        else view.AttachAvatar(player.transform, () => { puzzle.InputEnabled = true; GridTookHer?.Invoke(); });
    }

    // The room is solved. The keys go off at once, so nothing can be moved
    // any more; the walk out of the room follows after a short pause.
    private void HandleSolved(string levelId, bool memoryFound)
    {
        if (!playing) return;
        solved = true;
        puzzle.InputEnabled = false;
        // Normally the door was heard as it swung open beside her; this only
        // covers a room whose exit opens without her walking up to it.
        if (!doorSoundPlayed) PlayDoorSound();
        PuzzleSolved?.Invoke(levelId, memoryFound);

        Log($"PuzzleSolved {levelId}, memory found: {memoryFound}");
        Debug.Log($"Puzzle {levelId} solved. Memory found: {memoryFound}", this);

        StartCoroutine(FinishAfterDelay());
    }

    // The audio team wanted the line a moment after the door, not on top of it.

    // One place for the door sound, so it can never play twice for one opening.
    private void PlayDoorSound()
    {
        doorSoundPlayed = true;
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(SFXID.OpenDoor);
    }

    // Runs once per solve: pause, step out through the exit, close the room,
    // give her back. completeChapterOnSolve skips the hallway instead.
    private IEnumerator FinishAfterDelay()
    {
        yield return new WaitForSeconds(completeDelay);

        // Out of the room first: one step through the exit, onto the start of
        // the hallway. Only then is she the player's again.
        Cell? exit = puzzle.Session.engine.ExitCell;
        if (!completeChapterOnSolve && exit.HasValue && TryOutward(exit.Value, out Cell outward))
        {
            // Her CharacterController goes back on for this walk. The team's
            // triggers only react to it, and the one behind the exit is what
            // switches the camera to the hallway.
            if (playerBody != null) playerBody.enabled = true;
            // The walk out of the room is ordinary walking: the clip's own
            // footsteps are right again.
            SetAnimationFootsteps(true);

            float cells = StepOutDistance(exit.Value, outward);
            bool arrived = false;
            view.WalkAvatarTo(exit.Value.r + outward.r * cells, exit.Value.c + outward.c * cells, () => arrived = true);
            while (!arrived) yield return null;

            if (closeRoomBehindHer)
            {
                CloseRoom(exit.Value, outward, cells);
                view.ShutExitDoor();
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFX(SFXID.CloseDoor);
            }
        }

        ReleasePlayer();

        if (completeChapterOnSolve)
        {
            // She stays in Puzzle mode: the next Chapter's StartChapter decides
            // her mode (and, for a stair start, her position).
            chapter.CompleteChapter();
        }
        else
        {
            // She stands on the start of the hallway now. The Chapter is told
            // so, and its complete trigger at the far end does the rest.
            player.EnterHallwayMode();
            chapter.PlayerEnteredHallway();
            HandedBackToHallway?.Invoke();
        }
    }

    // Which way is "out" from an exit cell: away from the edge it lies on.
    // An exit in the middle of the room has no such direction.
    private static bool TryOutward(Cell exit, out Cell outward)
    {
        if (exit.r == 0) outward = Cell.Up;
        else if (exit.r == LevelData.Rows - 1) outward = Cell.Down;
        else if (exit.c == 0) outward = Cell.Left;
        else if (exit.c == LevelData.Cols - 1) outward = Cell.Right;
        else { outward = default; return false; }
        return true;
    }

    // Normally stepOutCells. When the Chapter has a hallway trigger a little
    // further out behind the exit, she is taken just past it, so the hallway
    // camera is on by the time the player can move her.
    private float StepOutDistance(Cell exit, Cell outward)
    {
        float cells = stepOutCells;

        // Some rooms have their door a cell or more out from the grid (the
        // Atelier has a strip of floor between the two). Stopping short of it
        // would hand her back while she is still inside the room.
        if (view.ExitDoorDistance > 0f)
            cells = Mathf.Max(cells, view.ExitDoorDistance + clearOfDoorCells);

        foreach (var trigger in chapter.GetComponentsInChildren<HallwayStartTrigger>(true))
        {
            var area = trigger.GetComponent<Collider>();
            if (area == null) continue;

            Vector2 at = view.WorldToGrid(area.bounds.center);
            float dRow = at.x - exit.r, dCol = at.y - exit.c;
            float along = dRow * outward.r + dCol * outward.c;
            float aside = Mathf.Abs(dRow * outward.c - dCol * outward.r);
            if (along > 0f && along <= 2.5f && aside <= 1.5f)
                cells = Mathf.Max(cells, along + 0.4f);
        }
        return cells;
    }

    // Invisible walls round the whole grid, put up once she is outside. The
    // room models have no colliders of their own, so a wall on the exit side
    // alone let her walk round its end and in through the side of the room.
    // They live under the Puzzle object, in grid units (cell c spans x from
    // c - 0.5 to c + 0.5, row r spans z from -r - 0.5 to -r + 0.5), and go away
    // with the Chapter scene. They stand on the inner side of the grid's edge,
    // over the outer half of the outer cells: she has been walked a full cell
    // past the exit, so her capsule is clear of them, and nobody walks on the
    // grid any more.
    //
    // A fifth wall goes up right behind her, across the doorway. The grid's
    // own wall on that side stands half a cell further in, which left the
    // doorway itself, and any floor between the grid and the door, open to her.
    private void CloseRoom(Cell exit, Cell outward, float walkedOut)
    {
        if (roomWalls != null) return;

        roomWalls = new GameObject("Room walls");
        roomWalls.transform.SetParent(view.transform, false);

        const float thickness = 0.5f, height = 4f;
        float left = -0.5f, right = LevelData.Cols - 0.5f;   // x of the outer edges
        float back = 0.5f, front = -LevelData.Rows + 0.5f;   // z of the outer edges
        float midX = (left + right) * 0.5f, midZ = (back + front) * 0.5f;
        float width = right - left, depth = back - front;

        AddWall(new Vector3(midX, height * 0.5f, back - thickness * 0.5f), new Vector3(width, height, thickness));
        AddWall(new Vector3(midX, height * 0.5f, front + thickness * 0.5f), new Vector3(width, height, thickness));
        AddWall(new Vector3(left + thickness * 0.5f, height * 0.5f, midZ), new Vector3(thickness, height, depth));
        AddWall(new Vector3(right - thickness * 0.5f, height * 0.5f, midZ), new Vector3(thickness, height, depth));

        // Its outer face stops a little short of her capsule (radius plus
        // skin is about 0.3 of a cell), so it can never be built on top of her.
        const float behindHer = 0.45f, doorWall = 0.2f, pastTheSides = 3f;
        float face = walkedOut - behindHer;
        if (face <= 0.5f) return; // she was not walked past the edge of the grid

        // Grid to local: a column is x, a row is -z.
        float middle = face - doorWall * 0.5f;
        var centre = new Vector3(exit.c + outward.c * middle, height * 0.5f, -(exit.r + outward.r * middle));
        if (outward.r != 0)
        {
            centre.x = midX;
            AddWall(centre, new Vector3(width + pastTheSides * 2f, height, doorWall));
        }
        else
        {
            centre.z = midZ;
            AddWall(centre, new Vector3(doorWall, height, depth + pastTheSides * 2f));
        }
    }

    // One invisible box of the closed room, in the grid's own space.
    private void AddWall(Vector3 centre, Vector3 size)
    {
        var wall = roomWalls.AddComponent<BoxCollider>();
        wall.center = centre;
        wall.size = size;
    }

    // Gives her back to the game: the view lets go of her transform, the walk
    // animation is reset and her CharacterController works again. Which mode
    // she is in afterwards is decided by the caller.
    private void ReleasePlayer()
    {
        playing = false;
        walkingIn = false;
        if (view != null) view.DetachAvatar();
        if (playerAnimation != null)
        {
            playerAnimation.SetWalking(false);
            playerAnimation.SetRunning(false);
        }
        avatarWalking = avatarRunning = false;
        if (playerAnimator != null) playerAnimator.speed = 1f;
        if (playerBody != null) playerBody.enabled = true;
        SetAnimationFootsteps(true);
    }

    // Mutes or restores every animation event of her animator. Only the
    // footsteps matter on the grid; she does not climb there.
    private void SetAnimationFootsteps(bool on)
    {
        if (playerAnimator != null) playerAnimator.fireEvents = on;
    }

    // The view only says whether she is walking; the animator is the game's.
    private void HandleAvatarWalking(bool walking)
    {
        avatarWalking = walking;
        if (playerAnimation != null) playerAnimation.SetWalking(walking);
        PaceWalkClip();
    }

    // Same animator, the state the hallway uses for Shift.
    private void HandleAvatarRunning(bool running)
    {
        avatarRunning = running;
        if (playerAnimation != null) playerAnimation.SetRunning(running);
        PaceWalkClip();
    }

    // On the grid her steps are short and quick, so the walk clip plays
    // faster than in the hallway; how far she moves is not touched. The run
    // clip and standing still keep the animator's own pace.
    private void PaceWalkClip()
    {
        if (playerAnimator == null) return;
        playerAnimator.speed = playing && avatarWalking && !avatarRunning ? walkClipSpeed : 1f;
    }

    // The engine's event list says what was done (a line shifted, something
    // was picked up) but not what it led to. Those results are read off the
    // room itself: whatever is true after the step and was not true before it
    // has just happened.
    private void HandleStep(PuzzleState before, PuzzleState after)
    {
        PuzzleEngine engine = puzzle.Session.engine;
        LevelData level = puzzle.Level;

        // One footstep per cell she walks. A press or a wait can move her too
        // (she stands on the line that shifts), but she does not step then.
        bool walked = before.player != after.player && !stepWasPressOrWait;
        stepWasPressOrWait = false;
        if (walked && playerAudio != null && AudioManager.Instance != null) playerAudio.WalkingSound();

        ReportMemory(engine.MemoriesFound(after));

        // The first step she takes with something trailing behind her: it
        // has joined her, and says so.
        if (!followerGreeted && before.followers.Count > 0 && before.player != after.player)
        {
            followerGreeted = true;
            PlayOwnSound(followerJoinSound);
            string joined = level.objects[before.followers[0]].id;
            FollowerJoined?.Invoke(joined);
            Log($"FollowerJoined {joined}");
        }

        foreach (int covered in before.covered)
        {
            if (after.covered.Contains(covered)) continue;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(SFXID.ItemLightChange);
            ObjectUncovered?.Invoke(level.objects[covered].id);
            Log($"ObjectUncovered {level.objects[covered].id}");
        }

        // Rooms where objects have to stand on marked spots (Atelier).
        foreach (SpotDef spot in level.goal.spots)
        {
            if (FitsSpot(engine, level, before, spot) || !FitsSpot(engine, level, after, spot)) continue;
            string placed = level.objects[engine.At(after, spot.cell)].id;
            ObjectPlaced?.Invoke(placed);
            Log($"ObjectPlaced {placed}");
        }

        // Rooms where paintings have to hang in their own frames (Gallery).
        foreach (var pair in level.goal.frames)
        {
            int slot = engine.FrameSlot(engine.IndexOf(pair.Key));
            int painting = engine.IndexOf(pair.Value);
            if (slot < 0 || painting < 0) continue;
            if (before.frameContent[slot] == painting || after.frameContent[slot] != painting) continue;
            ObjectPlaced?.Invoke(pair.Value);
            Log($"ObjectPlaced {pair.Value}");
        }
    }

    // Same test the goal uses: the right kind of object, and no sheet on it.
    private static bool FitsSpot(PuzzleEngine engine, LevelData level, PuzzleState state, SpotDef spot)
    {
        int index = engine.At(state, spot.cell);
        return index != -1 && level.objects[index].kind == spot.kind && !state.covered.Contains(index);
    }

    // Undo and restart put the state back without a step, so HandleStep never
    // sees them. The memory is checked again here, which is what lets a
    // memory counter in the UI go back down.
    private void HandleUndone()
    {
        ReportMemory(puzzle.Session.engine.MemoriesFound(puzzle.Session.Current));
    }

    private void HandleRestarted()
    {
        followerGreeted = false;
        ReportMemory(puzzle.Session.engine.MemoriesFound(puzzle.Session.Current));
        PuzzleRestarted?.Invoke(puzzle.Level.id);
        Log($"PuzzleRestarted {puzzle.Level.id}");
    }

    // Raises MemoryFound or MemoryLost when the memory changes hands, never
    // twice in a row for the same thing. In the Gallery a step can also hang
    // the memory painting back up and take it down again, which is covered
    // the same way.
    private void ReportMemory(bool found)
    {
        if (found == memoryHeld) return;
        memoryHeld = found;
        if (found)
        {
            MemoryFound?.Invoke(puzzle.Level.id);
            Log($"MemoryFound {puzzle.Level.id}");
        }
        else
        {
            MemoryLost?.Invoke(puzzle.Level.id);
            Log($"MemoryLost {puzzle.Level.id}");
        }
    }

    // The view reports every refused action; only a refused switch is news.
    private void HandleBlocked(char action)
    {
        // A rejected press counts as a blocked switch only when she really is
        // standing on one; pressing on plain floor is rejected too.
        if (action != PuzzleEngine.Press) return;
        Cell here = puzzle.Session.Current.player;
        foreach (SwitchDef puzzleSwitch in puzzle.Level.switches)
        {
            if (puzzleSwitch.cell != here) continue;
            if (AudioManager.Instance != null)
                //AudioManager.Instance.VoiceWrongButton();
                AudioManager.Instance.PlaySFX(SFXID.SwitchPress);
                AudioManager.Instance.PlaySFX(SFXID.NotMoving);
            SwitchBlocked?.Invoke();
            Log("SwitchBlocked");
            return;
        }
    }

    // The view reports the exit as it changes, also while she is still outside
    // the room. Only an opening seen during the puzzle is passed on.
    private void HandleExitState(bool open)
    {
        bool wasOpen = exitOpen;
        exitOpen = open;
        if (open && !wasOpen && playing)
        {
            RaiseExitOpened();
            // No door sound here: the way out is free, but the door itself only
            // swings once she reaches it (HandleExitDoorSwinging).
        }
        // An undo shut it again: the next opening is heard again.
        if (!open) doorSoundPlayed = false;
    }

    // The door you see swings: open as she reaches the exit, shut if she
    // walks away or an undo blocks the way again. The final shut after she
    // leaves has its own sound in FinishAfterDelay.
    private void HandleExitDoorSwinging(bool opening)
    {
        if (!playing || AudioManager.Instance == null) return;
        Log(opening ? "ExitDoor opens" : "ExitDoor shuts");
        if (opening) PlayDoorSound();
        else
        {
            doorSoundPlayed = false;
            AudioManager.Instance.PlaySFX(SFXID.CloseDoor);
        }
    }

    // Both callers (entering an open room, and the exit opening) come through here.
    private void RaiseExitOpened()
    {
        ExitOpened?.Invoke();
        Log("ExitOpened");
    }

    // The team's Console is busy, so the lines carry a tag to filter on.
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    private void Log(string what)
    {
        if (logEvents) Debug.Log("[PuzzleBridge] " + what, this);
    }

    // A sound of the puzzle's own, outside the game's audio library. The
    // listener's volume, which the options menu sets, still applies to it.
    private void PlayOwnSound(AudioClip clip)
    {
        if (clip == null) return;
        if (ownSounds == null)
        {
            ownSounds = gameObject.AddComponent<AudioSource>();
            ownSounds.playOnAwake = false;
            ownSounds.spatialBlend = 0f;
        }
        ownSounds.PlayOneShot(clip, followerSoundVolume);
    }

    // The public events that follow one rule event each. They come at the
    // moment the step starts to show, together with its first frame.
    private void RaiseEventHooks(PuzzleEvent puzzleEvent)
    {
        switch (puzzleEvent.type)
        {
            case PuzzleEventType.Shift:
                SwitchShifted?.Invoke(puzzleEvent.id);
                Log($"SwitchShifted {puzzleEvent.id}");
                break;
            case PuzzleEventType.Skipped:
                LineSkipped?.Invoke(puzzleEvent.id);
                Log($"LineSkipped {puzzleEvent.id}");
                break;
            case PuzzleEventType.Pickup:
            case PuzzleEventType.TakeDown:
                PaintingPickedUp?.Invoke(puzzleEvent.id);
                Log($"PaintingPickedUp {puzzleEvent.id}");
                break;
            case PuzzleEventType.Hang:
            case PuzzleEventType.Drop:
                PaintingPutDown?.Invoke(puzzleEvent.id);
                Log($"PaintingPutDown {puzzleEvent.id}");
                break;
            case PuzzleEventType.Mat:
                FollowerHome?.Invoke(puzzleEvent.id);
                Log($"FollowerHome {puzzleEvent.id}");
                break;
        }
    }

    // Sounds for what the rules report, played the moment the step starts.
    private void HandlePuzzleEvent(PuzzleEvent puzzleEvent)
    {
        // A step's events arrive just before the step itself (HandleStep).
        // Shift only follows a press, Wait only a wait: neither is a walk.
        if (puzzleEvent.type == PuzzleEventType.Shift || puzzleEvent.type == PuzzleEventType.Wait)
            stepWasPressOrWait = true;

        RaiseEventHooks(puzzleEvent);

        // The follower has reached its place (the cat is in its basket).
        if (puzzleEvent.type == PuzzleEventType.Mat) PlayOwnSound(followerHomeSound);

        if (AudioManager.Instance == null) return;

        switch (puzzleEvent.type)
        {
            // Line movement
            case PuzzleEventType.Shift:
                //AudioManager.Instance.PlaySFX(SFXID.SwitchPress);
                AudioManager.Instance.PlayLineMoving();
                break;
            case PuzzleEventType.Pickup:
                AudioManager.Instance.PlaySFX(SFXID.PickUpPainting);
                break;
            case PuzzleEventType.Hang:
                AudioManager.Instance.PlaySFX(SFXID.PutUpPainting);
                break;
            case PuzzleEventType.TakeDown:
                AudioManager.Instance.PlaySFX(SFXID.PickUpPainting);
                break;
            case PuzzleEventType.Mat:
                AudioManager.Instance.PlaySFX(SFXID.BucketRemoval);
                break;
            case PuzzleEventType.EventShift:
                break;
            case PuzzleEventType.Responder:
                break;
            case PuzzleEventType.Workers:
                break;


            // Collecting memories or items
            case PuzzleEventType.Collect:
                if (puzzleEvent.id != null &&
                    puzzleEvent.id.ToLower().Contains("memory"))
                {
                    AudioManager.Instance.PlaySFX(SFXID.CollectMemory);
                }
                else
                {
                    AudioManager.Instance.PlaySFX(SFXID.CollectMemory);
                }
                break;
        }
    }
}
