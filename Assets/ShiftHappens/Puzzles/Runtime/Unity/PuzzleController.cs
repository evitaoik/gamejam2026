// -----------------------------------------------------------------------------
// PuzzleController.cs
// The MonoBehaviour that runs one puzzle room: reads the keyboard, asks the
// PuzzleSession to apply actions, and tells the View what to show.
//
// Setup in a scene:
//   1. An empty GameObject with PuzzleController.
//   2. A component that implements IPuzzleView (DebugGridView to start with),
//      dragged into the "View" field.
//   3. The LevelCatalog asset in "Catalog", and the level to play in "Level Index".
//
// Input is locked while an animation plays, so a fast player can never act on
// a half-animated room (the logical state is always the source of truth).
//
// Keys:  arrows/WASD move · Space/Enter/E switch · Q wait · Z/Backspace undo ·
//        R restart · H hint
// Works with both the new Input System package and the old Input Manager.
// -----------------------------------------------------------------------------
using System;
using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ShiftHappens.Puzzles
{
    public sealed class PuzzleController : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private int levelIndex;
        // Typed as MonoBehaviour because Unity cannot show an interface field in
        // the Inspector. The cast to IPuzzleView happens in the View property
        // below, and Start() complains if the component does not implement it.
        [Tooltip("Any component that implements IPuzzleView, e.g. DebugGridView.")]
        [SerializeField] private MonoBehaviour view;

        /// <summary>Raised when the room is solved: (level id, memory found).</summary>
        public event Action<string, bool> Solved;

        public PuzzleSession Session { get; private set; }
        public LevelCatalog Catalog => catalog;
        public int LevelIndex => levelIndex;
        public LevelData Level { get; private set; }

        private IPuzzleView View => view as IPuzzleView;
        private bool busy;      // an animation is playing
        private bool finished;  // the room is solved

        private void Start()
        {
            if (View == null)
            {
                Debug.LogError("PuzzleController: the View field must hold a component that implements IPuzzleView.", this);
                enabled = false;
                return;
            }
            Load(levelIndex);
        }

        /// <summary>Loads a level by its position in the catalog.</summary>
        public void Load(int index)
        {
            // An animation of the previous room may still be running (e.g. the
            // level switcher was pressed mid-move). Kill it before the View
            // rebuilds, or it would keep moving objects that no longer exist.
            StopAllCoroutines();
            busy = false;
            finished = false;
            levelIndex = index;
            if (catalog == null)
            {
                Debug.LogError("PuzzleController: the Catalog field is empty. Drag LevelCatalog.asset into it.", this);
                enabled = false;
                return;
            }
            try
            {
                Level = catalog.Get(index);
            }
            catch (LevelException e)
            {
                Debug.LogError($"Cannot load level {index}: {e.Message}", this);
                enabled = false;
                return;
            }
            var engine = new PuzzleEngine(Level);
            Session = new PuzzleSession(engine, catalog.SolutionFor(Level.id));
            View.Build(engine, Session.Current);
        }

        private void Update()
        {
            if (busy || Session == null) return;

            // Undo and restart are checked before 'finished' on purpose: after
            // solving, the player can still step back and try for the memory.

            if (Pressed(Cmd.Undo)) { if (Session.Undo()) { finished = false; View.ShowInstant(Session.Current); } return; }
            if (Pressed(Cmd.Restart)) { Session.Restart(); finished = false; View.ShowInstant(Session.Current); return; }
            if (finished) return;
            if (Pressed(Cmd.Hint)) { View.ShowHint(Session.Hint()); return; }

            char? action = ReadAction();
            if (action.HasValue) StartCoroutine(Act(action.Value));
        }

        // The logic step is instant (Session.Do); only the View takes time. busy
        // is raised for the length of the animation so input during it is
        // dropped, not queued. A queue would let the player run several moves
        // ahead of what is on screen, which is confusing in a puzzle.
        private IEnumerator Act(char action)
        {
            var outcome = Session.Do(action);
            if (!outcome.accepted)
            {
                View.PlayBlocked(action);
                yield break;
            }
            busy = true;
            yield return View.Animate(outcome.before, outcome.after, outcome.events);
            busy = false;

            if (Session.IsSolved)
            {
                finished = true;
                bool memory = Session.engine.MemoriesFound(Session.Current);
                View.ShowSolved(memory);
                Solved?.Invoke(Level.id, memory);
            }
        }

        // ------------------------------------------------------------- input
        private enum Cmd { Up, Down, Left, Right, Press, Wait, Undo, Restart, Hint }

        private char? ReadAction()
        {
            if (Pressed(Cmd.Up)) return PuzzleEngine.MoveUp;
            if (Pressed(Cmd.Down)) return PuzzleEngine.MoveDown;
            if (Pressed(Cmd.Left)) return PuzzleEngine.MoveLeft;
            if (Pressed(Cmd.Right)) return PuzzleEngine.MoveRight;
            if (Pressed(Cmd.Press)) return PuzzleEngine.Press;
            if (Pressed(Cmd.Wait)) return PuzzleEngine.Wait;
            return null;
        }

        // wasPressedThisFrame / GetKeyDown: one action per key press, no auto
        // repeat when a key is held. Every move in a puzzle should be a decision.
        // The keyboard is read directly instead of through the project's
        // PlayerInputSystem actions, so the puzzle works in a bare test scene.
        // When the puzzle moves into the Chapters this is the place to switch
        // over to the team's input actions.
#if ENABLE_INPUT_SYSTEM
        private static bool Pressed(Cmd k)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (k)
            {
                case Cmd.Up: return kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
                case Cmd.Down: return kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
                case Cmd.Left: return kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame;
                case Cmd.Right: return kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;
                case Cmd.Press: return kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
                case Cmd.Wait: return kb.qKey.wasPressedThisFrame;
                case Cmd.Undo: return kb.zKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                case Cmd.Restart: return kb.rKey.wasPressedThisFrame;
                case Cmd.Hint: return kb.hKey.wasPressedThisFrame;
                default: return false;
            }
        }
#else
        private static bool Pressed(Cmd k)
        {
            switch (k)
            {
                case Cmd.Up: return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
                case Cmd.Down: return Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
                case Cmd.Left: return Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
                case Cmd.Right: return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
                case Cmd.Press: return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.E);
                case Cmd.Wait: return Input.GetKeyDown(KeyCode.Q);
                case Cmd.Undo: return Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Backspace);
                case Cmd.Restart: return Input.GetKeyDown(KeyCode.R);
                case Cmd.Hint: return Input.GetKeyDown(KeyCode.H);
                default: return false;
            }
        }
#endif
    }
}
