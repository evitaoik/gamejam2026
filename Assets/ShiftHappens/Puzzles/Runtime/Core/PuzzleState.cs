// -----------------------------------------------------------------------------
// PuzzleState.cs
// Everything about a puzzle that CHANGES while it is played.
//
// Rules of thumb:
//   * The engine never modifies a state it was given. It clones it, changes
//     the clone and returns the clone. So an old state is a perfect snapshot:
//     undo is "go back to the previous state", nothing more.
//   * Objects are referred to by their index in LevelData.objects.
//   * The player is NOT stored in occ. She has her own field.
//   * An object that was collected or hung in a frame is NOT in occ any more.
// -----------------------------------------------------------------------------
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ShiftHappens.Puzzles
{
    public sealed class PuzzleState
    {
        /// <summary>Felicity's cell.</summary>
        public Cell player;

        /// <summary>
        /// Occupancy: for every cell (index = row * 12 + column) the index of the
        /// object standing there, or -1 for an empty cell.
        /// </summary>
        public int[] occ;

        /// <summary>Objects she has collected (items, memories).</summary>
        public HashSet<int> inventory = new HashSet<int>();

        /// <summary>Objects still under a sheet (Atelier).</summary>
        public HashSet<int> covered = new HashSet<int>();

        /// <summary>Objects following her, in trail order. [0] is right behind her.</summary>
        public List<int> followers = new List<int>();

        /// <summary>Brush strokes made so far (Home). Opens the door.</summary>
        public int strokes;

        /// <summary>Brush tiles already used. A brush tile works once.</summary>
        public HashSet<Cell> usedBrushes = new HashSet<Cell>();

        /// <summary>For every frame (in level order) the painting it holds, or -1.</summary>
        public int[] frameContent;

        /// <summary>Counts successful actions for the workers, 0 .. every-1 (rule "workers").</summary>
        public int workerTick;

        /// <summary>The painting she is carrying (Gallery), or -1 when her hands are empty.</summary>
        public int carrying = -1;

        /// <summary>A deep copy. Every collection is copied, so the two states share nothing.</summary>
        // Clone cost is what limits the solver's speed, so if you add a field
        // here keep it small, and add it to Signature() too or the solver will
        // treat two different situations as the same one.
        public PuzzleState Clone()
        {
            return new PuzzleState
            {
                player = player,
                occ = (int[])occ.Clone(),
                inventory = new HashSet<int>(inventory),
                covered = new HashSet<int>(covered),
                followers = new List<int>(followers),
                strokes = strokes,
                usedBrushes = new HashSet<Cell>(usedBrushes),
                frameContent = (int[])frameContent.Clone(),
                workerTick = workerTick,
                carrying = carrying,
            };
        }

        /// <summary>
        /// A text that is the same for two states if and only if they are the
        /// same puzzle situation. Used as a dictionary key by the solver and by
        /// the hint system ("in this situation, the next move of the solution is X").
        /// Format: row,col | occ | inventory | covered | followers | strokes | frames | workerTick | used brushes | carrying
        /// (sets are sorted so that the text does not depend on insertion order).
        /// </summary>
        // Strings are not the fastest key, but they are easy to print, compare
        // and paste into a bug report, and the solver is fast enough with them.
        public string Signature()
        {
            var sb = new StringBuilder(256);
            sb.Append(player.r).Append(',').Append(player.c).Append('|');
            sb.Append(string.Join(",", occ)).Append('|');
            sb.Append(string.Join(",", inventory.OrderBy(x => x))).Append('|');
            sb.Append(string.Join(",", covered.OrderBy(x => x))).Append('|');
            sb.Append(string.Join(",", followers)).Append('|');
            sb.Append(strokes).Append('|');
            sb.Append(string.Join(",", frameContent)).Append('|');
            sb.Append(workerTick).Append('|');
            sb.Append(string.Join(";", usedBrushes.OrderBy(b => b.r).ThenBy(b => b.c).Select(b => b.r + "," + b.c))).Append('|');
            sb.Append(carrying);
            return sb.ToString();
        }
    }
}
