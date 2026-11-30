// -----------------------------------------------------------------------------
// IPuzzleView.cs
// What the puzzle controller needs from "the thing that draws the room".
//
// The controller talks to the View only through this interface. That way:
//   * the view can be swapped without touching anything else (the first
//     prototype drew coloured cubes; the game uses RoomPuzzleView),
//   * the rules and the controller never depend on models, materials or
//     animators, and the art team can work without touching the rules.
// It has no UnityEngine types on purpose; IEnumerator works as a coroutine.
// -----------------------------------------------------------------------------
using System.Collections;
using System.Collections.Generic;

namespace ShiftHappens.Puzzles
{
    public interface IPuzzleView
    {
        /// <summary>Build the room for a new level (floor, walls, objects, player) and show the state.</summary>
        void Build(PuzzleEngine engine, PuzzleState state);

        /// <summary>Show a state immediately, without animation (after undo / restart).</summary>
        void ShowInstant(PuzzleState state);

        /// <summary>
        /// Animate one accepted action. Return a coroutine; the controller
        /// blocks input until it finishes. Use the events to choose what to play
        /// (slide a line, pick-up animation, door opening, sounds...).
        /// At the end, the View must show exactly 'after'.
        /// </summary>
        // Rule of thumb for implementers: animate from 'before' to 'after' however
        // you like, then snap to 'after' at the end (ShowInstant does that). If the
        // animation and the logic ever disagree, the logic wins and nobody notices.
        IEnumerator Animate(PuzzleState before, PuzzleState after, IReadOnlyList<PuzzleEvent> events);

        /// <summary>The action was not allowed (walked into a wall, blocked switch...).</summary>
        void PlayBlocked(char action);

        /// <summary>Show a hint: the next action, or null when the player is off the solution path.</summary>
        void ShowHint(char? nextAction);

        /// <summary>The puzzle is solved.</summary>
        void ShowSolved(bool memoryFound);
    }
}
