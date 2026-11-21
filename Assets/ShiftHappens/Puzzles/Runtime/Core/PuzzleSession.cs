// -----------------------------------------------------------------------------
// PuzzleSession.cs
// One play-through of one puzzle: the current state, the move counter,
// undo / restart, and hints. This is the "Presenter logic" without any Unity
// code, so it can be tested and so the Unity controller stays tiny.
//
// Typical use from a MonoBehaviour:
//     var session = new PuzzleSession(engine, solutionFromSolutionsJson);
//     var outcome = session.Do('U');
//     if (outcome.accepted) view.Animate(outcome.before, outcome.after, outcome.events);
//     else view.PlayBlocked();
//     if (session.IsSolved) ...
//
// UNDO uses snapshots: before every accepted action the current state is
// pushed on a stack. Because the engine never modifies states, the stored
// state is an exact copy of the past. (This is the approach recommended for
// small puzzle boards: the logical state is the source of truth, animation
// only describes it.)
//
// HINTS: we replay the known solution once and remember, for every state on
// the way, which action came next. If the player is in one of those states,
// we can tell her the next move. If she left the solution path, the honest
// hint is "undo until you are back on it" (Hint returns null).
// -----------------------------------------------------------------------------
using System.Collections.Generic;

namespace ShiftHappens.Puzzles
{
    public sealed class PuzzleSession
    {
        public sealed class Outcome
        {
            public bool accepted;              // false = the action was not allowed, nothing changed
            public PuzzleState before, after;  // after == before when not accepted
            public List<PuzzleEvent> events = new List<PuzzleEvent>();
        }

        public readonly PuzzleEngine engine;
        public PuzzleState Current { get; private set; }
        public int Moves { get; private set; }
        public bool IsSolved => engine.IsSolved(Current);
        public bool CanUndo => history.Count > 0;

        private readonly Stack<(PuzzleState state, int moves)> history = new Stack<(PuzzleState, int)>();
        private readonly Dictionary<string, char> nextActionOnSolution = new Dictionary<string, char>();
        private readonly string solution;

        /// <param name="solution">The known solution (from solutions.json), or null if there is none yet.</param>
        public PuzzleSession(PuzzleEngine engine, string solution = null)
        {
            this.engine = engine;
            this.solution = solution;
            Current = engine.Initial();
            BuildHintMap();
        }

        /// <summary>Tries one action ('U','D','L','R','P','W').</summary>
        public Outcome Do(char action)
        {
            var outcome = new Outcome { before = Current, after = Current };
            if (IsSolved) return outcome; // the room is finished, ignore further input
            var res = engine.Step(Current, action);
            if (res == null) return outcome;

            // Moves is stored with the state so that undo also gives the counter
            // back; otherwise undoing would still count as a move.
            history.Push((Current, Moves));
            Current = res.state;
            Moves++;
            outcome.accepted = true;
            outcome.after = Current;
            outcome.events = res.events;
            return outcome;
        }

        /// <summary>Goes back one action. Returns false if there is nothing to undo.</summary>
        public bool Undo()
        {
            if (history.Count == 0) return false;
            var (state, moves) = history.Pop();
            Current = state;
            Moves = moves;
            return true;
        }

        /// <summary>Back to the start of the room.</summary>
        public void Restart()
        {
            // Restart is not undoable on purpose: the history is dropped, the same
            // as reloading the room. If design wants "undo the restart", push the
            // current state instead of clearing.
            history.Clear();
            Current = engine.Initial();
            Moves = 0;
        }

        /// <summary>
        /// The next action of the known solution from the current situation,
        /// or null if the player is off the solution path (suggest Undo) or
        /// no solution is known.
        /// </summary>
        public char? Hint()
        {
            return nextActionOnSolution.TryGetValue(Current.Signature(), out char a) ? a : (char?)null;
        }

        /// <summary>The full solution, for a walkthrough screen.</summary>
        public string Solution => solution;

        private void BuildHintMap()
        {
            if (string.IsNullOrEmpty(solution)) return;
            var st = engine.Initial();
            foreach (char a in solution)
            {
                nextActionOnSolution[st.Signature()] = a;
                var res = engine.Step(st, a);
                if (res == null) break; // the stored solution does not fit this level any more
                st = res.state;
            }
        }
    }
}
