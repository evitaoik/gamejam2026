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
 *   4. PuzzleController raises Solved. The bridge gives the player back and
 *      tells the Chapter it is complete; from there the GameManager loads the
 *      next Chapter exactly as it does today.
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
    [Tooltip("On: the Chapter is completed right away. Off: the player gets her free puzzle-room " +
             "movement back and has to walk to the Chapter's own complete trigger.")]
    [SerializeField] private bool completeChapterOnSolve = true;
    [Tooltip("Seconds between the last move and the Chapter completing, so the player sees the result.")]
    [SerializeField] private float completeDelay = 1f;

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
    }

    private void OnDisable()
    {
        if (chapter != null) chapter.PlayerEnterPuzzle -= HandlePlayerEnteredPuzzle;
        if (puzzle != null) puzzle.Solved -= HandleSolved;
        if (view != null)
        {
            view.AvatarWalking -= HandleAvatarWalking;
            view.EventShown -= HandlePuzzleEvent;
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
        //player.ChangeMode(PlayerMode.Transition);

        // A CharacterController that is on overrides direct changes to the
        // transform, and it would also collide with the puzzle furniture.
        if (playerBody != null) playerBody.enabled = false;

        view.AttachAvatar(player.transform, () => puzzle.InputEnabled = true);
    }

    private void HandleSolved(string levelId, bool memoryFound)
    {
        if (!playing) return;
        AudioManager.Instance.PlaySFX(SFXID.OpenDoor);
        puzzle.InputEnabled = false;
        Debug.Log($"Puzzle {levelId} solved. Memory found: {memoryFound}", this);
        StartCoroutine(FinishAfterDelay());
    }

    private IEnumerator FinishAfterDelay()
    {
        yield return new WaitForSeconds(completeDelay);
        ReleasePlayer();

        // if (completeChapterOnSolve)
        // {
        //     // She stays in Transition: the next Chapter's StartChapter decides
        //     // her mode (and, for a stair start, her position).
        //     chapter.CompleteChapter();
        // }
        // else
        // {
        //     player.ChangeMode(PlayerMode.Puzzle);
        // }
        player.EnterHallwayMode();
        chapter.PlayerEnteredHallway();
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

    private void HandlePuzzleEvent(PuzzleEvent puzzleEvent)
    {
        if (AudioManager.Instance == null) return;

        switch (puzzleEvent.type)
        {
            // Line movement
            case PuzzleEventType.Shift:
            case PuzzleEventType.EventShift:
            case PuzzleEventType.Responder:
            case PuzzleEventType.Workers:
                AudioManager.Instance.PlayLineMoving();
                break;

            // Collecting memories or items
            case PuzzleEventType.Collect:
            case PuzzleEventType.Pickup:
                if (puzzleEvent.id != null &&
                    puzzleEvent.id.ToLower().Contains("memory"))
                {
                    AudioManager.Instance.PlaySFX(SFXID.CollectMemory);
                }
                break;
        }
    }
}
