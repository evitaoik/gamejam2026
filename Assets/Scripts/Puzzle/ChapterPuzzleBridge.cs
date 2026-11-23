using System;
using System.Collections;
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
 *      The bridge takes the player away from PlayerController by switching her to
 *      Transition mode, turns her CharacterController off and hands her transform
 *      to the view. She walks onto the start cell and the puzzle keys go on.
 *   3. While the puzzle runs, the view moves her one cell at a time. The bridge
 *      only forwards "walking / not walking" to her animator and plays sounds.
 *   4. PuzzleController raises Solved. The bridge gives the player back in
 *      hallway mode. She is standing at the door, and the player walks her
 *      out through the exit hallway to the Chapter's complete trigger, the
 *      same way every Chapter ends.
 *
 * It is also the place to listen to what happens inside the puzzle. The public
 * events below (MemoryFound, PuzzleSolved, SwitchBlocked, ObjectUncovered,
 * ObjectPlaced) are raised from here, so sound, dialogue or UI scripts can
 * subscribe to them without reading the puzzle code:
 *
 *     bridge.ObjectPlaced += id => AudioManager.Instance.PlaySFX(SFXID.Something);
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

    [Header("When the puzzle is solved")]
    [Tooltip("Off: she gets her hallway movement back at the door and the player walks her through " +
             "the exit hallway to the Chapter's own complete trigger. On: the Chapter is completed " +
             "right away and the next one loads, skipping the exit hallway.")]
    [SerializeField] private bool completeChapterOnSolve = false;
    [Tooltip("Seconds between the last move and handing her back, so the player sees the result.")]
    [SerializeField] private float completeDelay = 1f;

    // ---- What happens in the puzzle, for any script that wants to react ----

    /// <summary>She found the memory of this room. Argument: level id ("L1").</summary>
    public event Action<string> MemoryFound;
    /// <summary>The room is solved. Arguments: level id, and whether the memory was found too.</summary>
    public event Action<string, bool> PuzzleSolved;
    /// <summary>She pressed a switch but its line cannot move (something is in the way).</summary>
    public event Action SwitchBlocked;
    /// <summary>The light fell on a covered object and it lost its sheet. Argument: object id.</summary>
    public event Action<string> ObjectUncovered;
    /// <summary>An object reached the place the room wants it in (a spot, or its frame). Argument: object id.</summary>
    public event Action<string> ObjectPlaced;

    private PlayerController player;
    private PlayerAnimationController playerAnimation;
    private CharacterController playerBody;
    private bool playing;

    private void Awake()
    {
        if (chapter == null) chapter = GetComponentInParent<Chapter>();
        if (puzzle == null) puzzle = GetComponent<PuzzleController>();
        if (view == null) view = GetComponent<RoomPuzzleView>();

        // Awake runs before the controller's Start, so the room appears with its
        // keys already off and a key pressed on the stairs cannot move anything.
        if (puzzle != null) puzzle.InputEnabled = false;
    }

    private void OnEnable()
    {
        if (chapter == null || puzzle == null || view == null)
        {
            Debug.LogError("ChapterPuzzleBridge needs a Chapter, a PuzzleController and a RoomPuzzleView.", this);
            return;
        }
        chapter.PlayerEnterPuzzle += HandlePlayerEnteredPuzzle;
        puzzle.Solved += HandleSolved;
        view.AvatarWalking += HandleAvatarWalking;
        view.EventShown += HandlePuzzleEvent;
        view.StepShown += HandleStep;
        view.Blocked += HandleBlocked;
    }

    private void OnDisable()
    {
        if (chapter != null) chapter.PlayerEnterPuzzle -= HandlePlayerEnteredPuzzle;
        if (puzzle != null) puzzle.Solved -= HandleSolved;
        if (view != null)
        {
            view.AvatarWalking -= HandleAvatarWalking;
            view.EventShown -= HandlePuzzleEvent;
            view.StepShown -= HandleStep;
            view.Blocked -= HandleBlocked;
        }
        // The Chapter scene can be unloaded while the puzzle still holds the
        // player (she lives in the Persistent scene). Never leave her frozen.
        if (playing) ReleasePlayer();
    }

    private void HandlePlayerEnteredPuzzle(Chapter enteredChapter)
    {
        if (playing) return;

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

        playing = true;

        // Both callers of PlayerEnterPuzzle put her in Puzzle mode just before
        // raising the event. Transition is the one mode in which PlayerController
        // does not move her, which is what the grid needs.
        player.ChangeMode(PlayerMode.Transition);

        // A CharacterController that is on overrides direct changes to the
        // transform, and it would also collide with the puzzle furniture.
        if (playerBody != null) playerBody.enabled = false;

        view.AttachAvatar(player.transform, () => puzzle.InputEnabled = true);
    }

    private void HandleSolved(string levelId, bool memoryFound)
    {
        if (!playing) return;
        puzzle.InputEnabled = false;
        PuzzleSolved?.Invoke(levelId, memoryFound);
        Debug.Log($"Puzzle {levelId} solved. Memory found: {memoryFound}", this);
        StartCoroutine(FinishAfterDelay());
    }

    private IEnumerator FinishAfterDelay()
    {
        yield return new WaitForSeconds(completeDelay);
        ReleasePlayer();

        if (completeChapterOnSolve)
        {
            // She stays in Transition: the next Chapter's StartChapter decides
            // her mode (and, for a stair start, her position).
            chapter.CompleteChapter();
        }
        else
        {
            // From the door on it is the team's hallway again: their exit
            // trigger switches the camera, their complete trigger ends the
            // Chapter. Nothing of that is repeated here.
            player.EnterHallwayMode();
        }
    }

    private void ReleasePlayer()
    {
        playing = false;
        if (view != null) view.DetachAvatar();
        if (playerAnimation != null) playerAnimation.SetWalking(false);
        if (playerBody != null) playerBody.enabled = true;
    }

    private void HandleAvatarWalking(bool walking)
    {
        if (playerAnimation != null) playerAnimation.SetWalking(walking);
    }

    // The engine's event list says what was done (a line shifted, something
    // was picked up) but not what it led to. Those results are read off the
    // room itself: whatever is true after the step and was not true before it
    // has just happened.
    private void HandleStep(PuzzleState before, PuzzleState after)
    {
        PuzzleEngine engine = puzzle.Session.engine;
        LevelData level = puzzle.Level;

        if (!engine.MemoriesFound(before) && engine.MemoriesFound(after))
            MemoryFound?.Invoke(level.id);

        foreach (int covered in before.covered)
            if (!after.covered.Contains(covered))
                ObjectUncovered?.Invoke(level.objects[covered].id);

        // Rooms where objects have to stand on marked spots (Atelier).
        foreach (SpotDef spot in level.goal.spots)
        {
            if (!FitsSpot(engine, level, before, spot) && FitsSpot(engine, level, after, spot))
                ObjectPlaced?.Invoke(level.objects[engine.At(after, spot.cell)].id);
        }

        // Rooms where paintings have to hang in their own frames (Gallery).
        foreach (var pair in level.goal.frames)
        {
            int slot = engine.FrameSlot(engine.IndexOf(pair.Key));
            int painting = engine.IndexOf(pair.Value);
            if (slot < 0 || painting < 0) continue;
            if (before.frameContent[slot] != painting && after.frameContent[slot] == painting)
                ObjectPlaced?.Invoke(pair.Value);
        }
    }

    // Same test the goal uses: the right kind of object, and no sheet on it.
    private static bool FitsSpot(PuzzleEngine engine, LevelData level, PuzzleState state, SpotDef spot)
    {
        int index = engine.At(state, spot.cell);
        return index != -1 && level.objects[index].kind == spot.kind && !state.covered.Contains(index);
    }

    private void HandleBlocked(char action)
    {
        // A rejected press counts as a blocked switch only when she really is
        // standing on one; pressing on plain floor is rejected too.
        if (action != PuzzleEngine.Press) return;
        Cell here = puzzle.Session.Current.player;
        foreach (SwitchDef puzzleSwitch in puzzle.Level.switches)
        {
            if (puzzleSwitch.cell != here) continue;
            SwitchBlocked?.Invoke();
            return;
        }
    }

    private void HandlePuzzleEvent(PuzzleEvent puzzleEvent)
    {
        if (AudioManager.Instance == null) return;

        // The SFX library has one puzzle sound so far. Every kind of line
        // movement uses it; add cases here as the audio team adds SFXIDs.
        switch (puzzleEvent.type)
        {
            case PuzzleEventType.Shift:
            case PuzzleEventType.EventShift:
            case PuzzleEventType.Responder:
            case PuzzleEventType.Workers:
                AudioManager.Instance.PlaySFX(SFXID.LineMovement);
                break;
        }
    }
}
