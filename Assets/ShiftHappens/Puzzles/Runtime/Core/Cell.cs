// -----------------------------------------------------------------------------
// Cell.cs
// A position on the puzzle grid.
//
// We use (row, column), not (x, y), because the level files and every design
// document speak in rows and columns:
//   row 0    = the back (north) wall of the room, row 5 = closest to the camera
//   column 0 = the left side, column 11 = the right side
// Keeping our own small struct avoids the classic bug of mixing up
// Vector2Int.x / .y with rows / columns. Converting to a world position is
// the View's job. RoomPuzzleView uses new Vector3(cell.c, 0, -cell.r) in its own
// local space, and the "Puzzle" object's transform (scale 1.6, turned 180
// degrees) then fits that onto the room model.
// -----------------------------------------------------------------------------
using System;

namespace ShiftHappens.Puzzles
{
    [Serializable]
    public struct Cell : IEquatable<Cell>
    {
        public int r; // row
        public int c; // column

        public Cell(int r, int c) { this.r = r; this.c = c; }

        // The four move directions. "Up" means toward the back wall (row - 1).
        public static readonly Cell Up = new Cell(-1, 0);
        public static readonly Cell Down = new Cell(1, 0);
        public static readonly Cell Left = new Cell(0, -1);
        public static readonly Cell Right = new Cell(0, 1);

        public static Cell operator +(Cell a, Cell b) => new Cell(a.r + b.r, a.c + b.c);
        public static bool operator ==(Cell a, Cell b) => a.r == b.r && a.c == b.c;
        public static bool operator !=(Cell a, Cell b) => !(a == b);

        public bool Equals(Cell other) => this == other;
        public override bool Equals(object obj) => obj is Cell other && this == other;
        public override int GetHashCode() => (r * 397) ^ c;
        public override string ToString() => $"({r},{c})";
    }
}
