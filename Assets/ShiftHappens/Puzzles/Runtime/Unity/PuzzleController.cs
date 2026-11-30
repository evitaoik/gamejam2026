// -----------------------------------------------------------------------------
// PuzzleController.cs
// The MonoBehaviour that runs one puzzle room: reads the keyboard, asks the
// PuzzleSession to apply actions, and tells the View what to show.
//
// Setup in a scene:
//   1. An empty GameObject with PuzzleController.
//   2. A component that implements IPuzzleView (RoomPuzzleView in the game),
//      dragged into the "View" field.
//   3. The LevelCatalog asset in "Catalog", and the level to play in "Level Index".
//
// Input is locked while an animation plays, so a fast player can never act on
// a half-animated room (the logical state is always the source of truth).
// The four move keys repeat while held: she keeps walking cell after cell until
// the key is released or something stands in the way. A step is always walked
// to the end; a move key pressed during it, a turn above all, is the very next
// step, even if it was only tapped. Switch and restart need one press each.
//
// Keys:  arrows/WASD move · Space/Enter/E switch · R restart ·
//        F8 play the stored solution
// The team took undo, wait and the hint key out of the game (30/11). The
// engine still has them; only the keys are gone.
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
        [Tooltip("Any component that implements IPuzzleView, e.g. RoomPuzzleView.")]
        [SerializeField] private MonoBehaviour view;
        [Tooltip("Seconds without a move after which the next step of the solution lights up on " +
                 "its own. Only while she is on the known path. 0: never (the game ships with it off).")]
        [SerializeField] private float autoHintSeconds = 0f;   // off in every Chapter since 30/11

        /// <summary>Raised when the room is solved: (level id, memory found).</summary>
        public event Action<string, bool> Solved;
        /// <summary>The player started the room over (R). The state is back to the start.</summary>
        public event Action Restarted;
        /// <summary>The state went one step back. No key does this any more (undo was taken
        /// out of the game); kept so listeners need not change if it comes back.</summary>
#pragma warning disable 0067
        public event Action Undone;
#pragma warning restore 0067

        public PuzzleSession Session { get; private set; }
        public LevelCatalog Catalog => catalog;
        public int LevelIndex => levelIndex;
        public LevelData Level { get; private set; }

        /// <summary>
        /// Off = the room is built and shown, but key presses are ignored.
        /// A stand-alone test scene never touches this. Inside a Chapter the
        /// bridge keeps it off until Felicity has walked onto the grid, and
        /// turns it off again once the room is solved.
        /// </summary>
        public bool InputEnabled
        {
            get => inputEnabled;
            set
            {
                // She arrives from the hallway with a move key usually still
                // held. That key belongs to the walk that brought her here, not
                // to the puzzle, so it must not carry her on into the room.
                if (value && !inputEnabled) ignoreHeldMoves = true;
                if (value && !inputEnabled) NoteActivity();
                inputEnabled = value;
            }
        }
        private bool inputEnabled = true;
        private bool ignoreHeldMoves;   // until every move key has been let go, or a new one pressed

        /// <summary>
        /// Turns the keys on and lets a move key that is already held carry
        /// on into the puzzle. For a player who walked her in by hand, the key
        /// still down is a decision about the room, and dropping it made her
        /// stop dead on the start cell until the key was pressed again.
        /// </summary>
        public void EnableInputKeepingHeldMove()
        {
            inputEnabled = true;
            ignoreHeldMoves = false;
        }

        private IPuzzleView View => view as IPuzzleView;
        private bool busy;      // an animation is playing
        private bool finished;  // the room is solved
        private Cmd lastMove = Cmd.Up; // the move key pressed most recently
        private Cmd? pendingMove;      // a move key pressed while a step was still playing

        // The View can be any component implementing IPuzzleView, which is why
        // the field is a plain Component and checked here.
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

        // One action per frame at most, and none while the view is still showing
        // the previous one.
        private void Update()
        {
            // The pause menu stops game time but not Update, and it shares keys
            // with the puzzle (R, Enter, the arrows). Nothing is read while paused.
            if (Time.timeScale == 0f) return;

            // Runs even while an animation plays, so a change of direction in
            // the middle of a step is remembered for the next one.
            TrackLastMove();

            if (busy || Session == null || !InputEnabled) return;

            // Still for a while: show the way once, until the next move.
            if (!finished && !autoHinted && autoHintSeconds > 0f && Time.time - lastActivity > autoHintSeconds)
            {
                autoHinted = true;
                char? next = Session.Hint();
                if (next.HasValue) View.ShowHint(next);
            }

            // Restart is checked before 'finished' on purpose: after solving,
            // the player can still start over and try for the memory.
            if (Pressed(Cmd.Restart)) { NoteActivity(); Session.Restart(); finished = false; View.ShowInstant(Session.Current); Restarted?.Invoke(); return; }
            if (Pressed(Cmd.PlaySolution)) { NoteActivity(); StartCoroutine(PlaySolution()); return; }
            if (finished) return;

            char? action = ReadAction(out bool freshPress);
            if (action.HasValue) StartCoroutine(Act(action.Value, freshPress));
        }

        // The logic step is instant (Session.Do); only the View takes time. busy
        // is raised for the length of the animation so input during it is
        // dropped, not queued. A queue would let the player run several moves
        // ahead of what is on screen, which is confusing in a puzzle.
        //
        // With a move key held the next step starts from inside this loop, on
        // the frame the previous one ends. Going back through Update() would
        // leave her standing still for one frame on every cell, and the walk
        // would look like a stutter instead of one continuous movement.
        private float lastActivity;     // Time.time of the last move, restart or F8
        private bool autoHinted;        // the idle hint has been shown since then

        private void NoteActivity()
        {
            lastActivity = Time.time;
            autoHinted = false;
        }

        private IEnumerator Act(char action, bool freshPress)
        {
            NoteActivity();
            while (true)
            {
                var outcome = Session.Do(action);
                if (!outcome.accepted)
                {
                    // Only a real key press gets the "blocked" feedback. A key
                    // that is simply still held against a wall would otherwise
                    // fire it on every frame.
                    if (freshPress) View.PlayBlocked(action);
                    break;
                }
                busy = true;
                pendingMove = null;
                yield return View.Animate(outcome.before, outcome.after, outcome.events);

                if (Session.IsSolved)
                {
                    AnnounceSolved();
                    break;
                }

                // A key still held decides the next step, the one pressed last
                // first. Failing that, a key tapped during the step: a quick
                // tap to turn must not be lost just because it was let go
                // before she reached the next cell.
                char? next = null;
                freshPress = false;
                if (InputEnabled)
                {
                    next = HeldMove();
                    if (!next.HasValue && pendingMove.HasValue)
                    {
                        next = ToAction(pendingMove.Value);
                        freshPress = true;
                    }
                }
                pendingMove = null;
                if (!next.HasValue) break;
                action = next.Value;
            }
            busy = false;
        }

        // Called once per solve. A restart after solving clears 'finished', so
        // the player can go back for the memory and solve again.
        private void AnnounceSolved()
        {
            finished = true;
            bool memory = Session.engine.MemoriesFound(Session.Current);
            View.ShowSolved(memory);
            Solved?.Invoke(Level.id, memory);
        }

        // F8, for a player who is stuck (the hallway text offers it) and for
        // testing what comes after a puzzle. Starts the room over and plays
        // the solution from solutions.json, one move after the other, exactly
        // as if the keys had been pressed.
        private IEnumerator PlaySolution()
        {
            string solution = Session.Solution;
            if (string.IsNullOrEmpty(solution))
            {
                Debug.LogWarning($"[Puzzle] No stored solution for {Level.id}.", this);
                yield break;
            }

            busy = true;
            finished = false;
            Session.Restart();
            Restarted?.Invoke();
            View.ShowInstant(Session.Current);

            foreach (char action in solution)
            {
                var outcome = Session.Do(action);
                if (!outcome.accepted)
                {
                    Debug.LogWarning($"[Puzzle] The stored solution of {Level.id} is out of date: '{action}' was refused.", this);
                    break;
                }
                yield return View.Animate(outcome.before, outcome.after, outcome.events);
            }

            busy = false;
            if (Session.IsSolved) AnnounceSolved();
        }

        // ------------------------------------------------------------- input

        /// <summary>
        /// Either Shift is down. It changes nothing in the puzzle itself, only
        /// how fast the view shows her crossing a cell, so it is not a Cmd.
        /// </summary>
        public bool RunHeld => InputEnabled && Time.timeScale != 0f && ShiftDown();

        private enum Cmd { Up, Down, Left, Right, Press, Restart, PlaySolution }

        private static readonly Cmd[] MoveCmds = { Cmd.Up, Cmd.Down, Cmd.Left, Cmd.Right };

        // freshPress tells Act() whether the key went down on this frame or was
        // already held from an earlier step.
        private char? ReadAction(out bool freshPress)
        {
            freshPress = true;
            if (Pressed(Cmd.Press)) return PuzzleEngine.Press;

            char? move = HeldMove();
            if (move.HasValue) freshPress = Pressed(lastMove);
            return move;
        }

        // Remembers the most recent move key pressed, even mid-step (see HeldMove).
        // One pressed while a step plays is also kept for the next step (see Act).
        private void TrackLastMove()
        {
            foreach (var c in MoveCmds)
                if (Pressed(c))
                {
                    lastMove = c;
                    if (busy && InputEnabled && !finished) pendingMove = c;
                }
        }

        // With two move keys down the one pressed last wins, so tapping a new
        // direction while still holding the old one turns her right away.
        private char? HeldMove()
        {
            if (ignoreHeldMoves)
            {
                bool anyHeld = false, anyNew = false;
                foreach (var c in MoveCmds)
                {
                    anyHeld |= Held(c);
                    anyNew |= Pressed(c);
                }
                // A fresh press is a decision made in the puzzle: honour it.
                // Otherwise she stands still until the old key is released.
                if (anyNew || !anyHeld) ignoreHeldMoves = false;
                if (!anyNew) return null;
            }
            if (Held(lastMove)) return ToAction(lastMove);
            foreach (var c in MoveCmds)
                if (Held(c)) return ToAction(c);
            return null;
        }

        // Key command to the engine's action letter.
        private static char ToAction(Cmd move)
        {
            switch (move)
            {
                case Cmd.Up: return PuzzleEngine.MoveUp;
                case Cmd.Down: return PuzzleEngine.MoveDown;
                case Cmd.Left: return PuzzleEngine.MoveLeft;
                default: return PuzzleEngine.MoveRight;
            }
        }

        // Pressed = went down on this frame (wasPressedThisFrame / GetKeyDown),
        // Held = is down right now. Only the move keys are ever asked for Held.
        // The keyboard is read directly instead of through the project's
        // PlayerInputSystem actions, so the same controller works in a bare
        // test scene and inside a Chapter. If the puzzle should ever follow
        // the team's input actions (rebinding, gamepad), this is the one place
        // to change.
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
                case Cmd.Restart: return kb.rKey.wasPressedThisFrame;
                case Cmd.PlaySolution: return kb.f8Key.wasPressedThisFrame;
                default: return false;
            }
        }

        private static bool ShiftDown()
        {
            var kb = Keyboard.current;
            return kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
        }

        private static bool Held(Cmd k)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (k)
            {
                case Cmd.Up: return kb.upArrowKey.isPressed || kb.wKey.isPressed;
                case Cmd.Down: return kb.downArrowKey.isPressed || kb.sKey.isPressed;
                case Cmd.Left: return kb.leftArrowKey.isPressed || kb.aKey.isPressed;
                case Cmd.Right: return kb.rightArrowKey.isPressed || kb.dKey.isPressed;
                default: return false;
            }
        }
#else
        // Same keys through the old Input Manager, for projects without the Input System.
        private static bool Pressed(Cmd k)
        {
            switch (k)
            {
                case Cmd.Up: return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
                case Cmd.Down: return Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
                case Cmd.Left: return Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
                case Cmd.Right: return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
                case Cmd.Press: return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.E);
                case Cmd.Restart: return Input.GetKeyDown(KeyCode.R);
                case Cmd.PlaySolution: return Input.GetKeyDown(KeyCode.F8);
                default: return false;
            }
        }

        private static bool ShiftDown() => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        // The same question for the legacy Input Manager.
        private static bool Held(Cmd k)
        {
            switch (k)
            {
                case Cmd.Up: return Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
                case Cmd.Down: return Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S);
                case Cmd.Left: return Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
                case Cmd.Right: return Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
                default: return false;
            }
        }
#endif
    }
}
