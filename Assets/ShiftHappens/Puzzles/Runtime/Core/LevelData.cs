// -----------------------------------------------------------------------------
// LevelData.cs
// Everything about a level that NEVER changes while it is played:
// terrain, the starting objects, lines, switches, special rules and the goal.
//
// What DOES change (player position, where objects are, what was collected...)
// lives in PuzzleState. Keeping the two apart is what makes undo, hints and
// automatic tests simple: a PuzzleState is just a value you can copy.
//
// LevelData is produced by LevelParser from a .shiftlevel file. It is plain
// C# (no UnityEngine), so the puzzle rules can be tested outside Unity.
// -----------------------------------------------------------------------------
using System.Collections.Generic;

namespace ShiftHappens.Puzzles
{
    /// <summary>One object of the level, after the legend has been expanded.</summary>
    public sealed class ObjectDef
    {
        public string id;        // unique in the level, e.g. "easel3" or "laundry"
        public string kind;      // see ObjectKinds
        public string label;     // name shown to the player (English)
        public int r, c;         // starting cell (for hidden objects: where they appear)
        public bool covered;     // starts under a sheet (Atelier, rule "window_col")
        public bool memory;      // counts as the optional memory of the level
        public bool hidden;      // not in the room at the start, appears with on_collect.spawn
        public string holds;     // frames only: id of a painting the frame starts with
        public string look;      // optional: the team's own object type (e.g. "Boss"); the View picks the model by it.
                                 // The behaviour always comes from 'kind', so the rules never depend on 'look'.
    }

    /// <summary>The object kinds the rules know about.</summary>
    public static class ObjectKinds
    {
        public const string Easel = "easel", Drawer = "drawer", Furniture = "furniture", Crate = "crate",
                            Canvas = "canvas", Lamp = "lamp", Person = "person", Item = "item",
                            Memory = "memory", Follower = "follower", Frame = "frame", Painting = "painting";

        public static readonly HashSet<string> All = new HashSet<string>
            { Easel, Drawer, Furniture, Crate, Canvas, Lamp, Person, Item, Memory, Follower, Frame, Painting };

        /// <summary>Kinds the player picks up by walking onto them.</summary>
        public static bool IsCollectible(string kind) => kind == Item || kind == Memory;
    }

    /// <summary>A row or column segment that switches can rotate.</summary>
    public sealed class LineDef
    {
        public string id;
        public string axis;      // "row" or "col"
        public int index;        // which row / column
        public int start, end;   // first and last cell along the line (inclusive)
        public string label;
        public List<Cell> cells = new List<Cell>(); // filled by the parser, smallest index first
    }

    /// <summary>A switch tile ('S' in the terrain).</summary>
    public sealed class SwitchDef
    {
        public Cell cell;
        public string line;           // the line this switch rotates
        public string line2;          // optional: a second row (or column) that moves together with 'line' (double switch)
        public int dir;               // +1 (right/down) or -1 (left/up)
        public string name;
    }

    /// <summary>A reference to "rotate this line in this direction".</summary>
    public struct LineMove
    {
        public string line;
        public int dir;
        public LineMove(string line, int dir) { this.line = line; this.dir = dir; }
    }

    public sealed class OnCollectDef
    {
        public List<LineMove> shifts = new List<LineMove>(); // automatic shifts, in order
        public string spawn;                                  // id of a hidden object to show
    }

    public sealed class WorkersDef
    {
        public string line;
        public int dir;
        public int every; // the workers push their line after every N successful actions
    }

    public sealed class StairsDef
    {
        public List<string> require = new List<string>(); // items needed to build the stairs
        public List<Cell> cells = new List<Cell>();         // stair cells, bottom step first (for the View)
    }

    /// <summary>The optional special rules of a room. Null / empty means "not used".</summary>
    public sealed class RulesDef
    {
        public LineMove? responder;                                     // Office: answers every switch shift
        public Dictionary<string, OnCollectDef> onCollect = new Dictionary<string, OnCollectDef>();
        public List<string> followers = new List<string>();             // Home: starting trail, first = right behind her
        public Dictionary<string, Cell> mats = new Dictionary<string, Cell>();
        public Dictionary<string, LineMove> matShift = new Dictionary<string, LineMove>();
        public List<Cell> brushes = new List<Cell>();
        public int? doorAfterStrokes;
        public int? windowCol;                                          // Atelier: column of light
        public WorkersDef workers;                                      // Gallery
        public HashSet<int> noWalkRows = new HashSet<int>();
        public StairsDef stairs;                                        // Memories
        public bool carry;                                              // Gallery: she carries paintings and hangs them
        public bool drop;                                               // Gallery (with carry): she can put a painting down on the floor
        public bool hangAdjacent;                                       // Gallery (with carry): the frame may be on any side of her, not only above
        public bool deliverByHand;                                      // Living Room: a follower is left on its mat only when the trail brings it to the brush tile next to it
        public bool pickAdjacent;                                       // Gallery (with carry): a press picks up a painting lying next to her
    }

    public sealed class SpotDef
    {
        public Cell cell;
        public string kind;
    }

    public sealed class GoalDef
    {
        public string type;                                   // "reach", "spots" or "frames"
        public Cell cell;                                     // reach
        public List<string> require = new List<string>();     // reach
        public List<SpotDef> spots = new List<SpotDef>();     // spots
        public Dictionary<string, string> frames = new Dictionary<string, string>(); // frames: frame id -> painting id
        public string memoryFrame;                            // Gallery: frame that holds the memory painting
        public Cell? exit;                                    // spots / frames: optional way out, see PuzzleEngine.IsSolved
    }

    public sealed class LevelData
    {
        // Every room is 6 x 12. The level files, the editor, the solver's state
        // layout (PuzzleState.occ) and the room models (1.6 m cells, 19.2 x 9.6 m
        // floor) all assume this size, so changing it is not a one-line change.
        public const int Rows = 6, Cols = 12;

        public string id;
        public string name;
        public Cell player;
        public string[] terrain;                   // Rows strings of Cols characters
        public List<ObjectDef> objects = new List<ObjectDef>(); // the index in this list is the object's number in PuzzleState
        public Dictionary<string, LineDef> lines = new Dictionary<string, LineDef>();
        public List<SwitchDef> switches = new List<SwitchDef>();
        public RulesDef rules = new RulesDef();
        public GoalDef goal = new GoalDef();

        public char TerrainAt(Cell cell) => terrain[cell.r][cell.c];
    }

    /// <summary>A level file is invalid. The message says what and where.</summary>
    public sealed class LevelException : System.Exception
    {
        public LevelException(string message) : base(message) { }
    }
}
