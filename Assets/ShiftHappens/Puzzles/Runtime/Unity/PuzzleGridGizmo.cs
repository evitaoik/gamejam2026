// -----------------------------------------------------------------------------
// PuzzleGridGizmo.cs
// Draws the 12 x 6 puzzle grid in the Scene view, in this object's local space
// (one cell = one local unit, column -> +X, row -> -Z, the same convention as
// RoomPuzzleView). Put it on the "Puzzle" object to see, without pressing Play,
// whether the grid sits correctly on top of the room model.
//
// Cell (0,0) is drawn yellow and the last column red, so it is easy to tell
// which way the grid runs after it has been rotated to fit the model.
//
// With "Show Walls" on, the wall cells (#) of the level chosen in the
// PuzzleController on the same object are drawn as see-through red blocks, so
// any cell where the level and the room model disagree stands out at once:
// red on open floor = the level blocks a cell the model shows as walkable,
// no red on furniture/void = the level lets her walk where the model has none.
// -----------------------------------------------------------------------------
using UnityEngine;

namespace ShiftHappens.Puzzles
{
    public sealed class PuzzleGridGizmo : MonoBehaviour
    {
        [SerializeField] private Color lineColor = new Color(0.2f, 1f, 0.9f, 0.9f);
        [Tooltip("Height of the lines in grid units. Raised a little so uneven floor parts of the model do not hide them.")]
        [SerializeField] private float lineHeight = 0.3f;
        [SerializeField] private bool showWalls = true;
        [SerializeField] private Color wallColor = new Color(1f, 0.1f, 0.1f, 0.35f);
        [Tooltip("Height of the red wall blocks in grid units.")]
        [SerializeField] private float wallHeight = 0.6f;

        private void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            int rows = LevelData.Rows, cols = LevelData.Cols;

            Gizmos.color = lineColor;
            for (int r = 0; r <= rows; r++)
                Gizmos.DrawLine(new Vector3(-0.5f, lineHeight, -r + 0.5f), new Vector3(cols - 0.5f, lineHeight, -r + 0.5f));
            for (int c = 0; c <= cols; c++)
                Gizmos.DrawLine(new Vector3(c - 0.5f, lineHeight, 0.5f), new Vector3(c - 0.5f, lineHeight, -rows + 0.5f));

            if (showWalls) DrawWalls();

            Gizmos.color = Color.yellow;
            Gizmos.DrawCube(new Vector3(0f, lineHeight, 0f), new Vector3(0.9f, 0.02f, 0.9f));
            Gizmos.color = Color.red;
            for (int r = 0; r < rows; r++)
                Gizmos.DrawWireCube(new Vector3(cols - 1, lineHeight, -r), new Vector3(0.9f, 0.02f, 0.9f));
        }

        private void DrawWalls()
        {
            var pc = GetComponent<PuzzleController>();
            if (pc == null || pc.Catalog == null || pc.LevelIndex < 0 || pc.LevelIndex >= pc.Catalog.Count) return;

            LevelData level;
            try { level = pc.Catalog.Get(pc.LevelIndex); }
            catch (LevelException) { return; }

            Gizmos.color = wallColor;
            var size = new Vector3(0.96f, wallHeight, 0.96f);
            for (int r = 0; r < LevelData.Rows; r++)
                for (int c = 0; c < LevelData.Cols; c++)
                    if (level.terrain[r][c] == '#')
                        Gizmos.DrawCube(new Vector3(c, wallHeight * 0.5f, -r), size);
        }
    }
}
