// -----------------------------------------------------------------------------
// PuzzleEngine.cs
// THE RULES of the Shift Happens puzzles, in one class.
//
// The engine is a pure function machine:
//     Step(state, action)  ->  StepResult (new state + events)   or  null (not allowed)
// It has no MonoBehaviour, no Update(), no animation and no input. It never
// changes the state it is given. That gives us, almost for free:
//   * undo        = keep the old states on a stack,
//   * hints       = look the current state up in the solution,
//   * a solver    = breadth-first search over states (see PuzzleSolver),
//   * tests       = replay the known solutions and check the puzzle is solved.
//
// THE ORDER OF OPERATIONS MATTERS. The known solutions were found with exactly
// this order; if you change it, solutions may stop working (the tests in
// SolutionTests will tell you). One step does:
//   1. the action itself:
//        move  -> followers trail behind her -> pick up an item -> brush stroke
//        press -> on a switch: line shift (two lines for a double switch) -> colleague answers
//                 elsewhere (Gallery): hang / take down the painting in the frame above her
//                 (or on any side of her with "hang_adjacent"); if there is no frame to use,
//                 with "drop" she puts the painting down on the floor or picks it up again;
//                 with "pick_adjacent" she picks up a painting lying next to her
//        wait  -> nothing (only allowed in rooms with workers)
//   2. the workers' clock ticks (rooms with workers only).
//
// Two kinds of line shift exist and they fail differently:
//   * A shift made by a SWITCH that cannot happen rejects the whole action
//     (Step returns null, nothing changes, no move is counted).
//   * An AUTOMATIC shift (colleague, workers, on_collect, mat_shift) that cannot
//     happen is just skipped: a Skipped event is reported and the action counts.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Puzzles
{
    /// <summary>The result of one allowed action.</summary>
    public sealed class StepResult
    {
        public readonly PuzzleState state;
        public readonly List<PuzzleEvent> events;
        public StepResult(PuzzleState state, List<PuzzleEvent> events) { this.state = state; this.events = events; }
    }

    public sealed class PuzzleEngine
    {
        // ---- the six actions of the player
        public const char MoveUp = 'U', MoveDown = 'D', MoveLeft = 'L', MoveRight = 'R', Press = 'P', Wait = 'W';

        private static readonly Dictionary<char, Cell> Directions = new Dictionary<char, Cell>
        {
            { MoveUp, Cell.Up }, { MoveDown, Cell.Down }, { MoveLeft, Cell.Left }, { MoveRight, Cell.Right },
        };

        public readonly LevelData level;

        // Lookups built once from the level data, so the rules stay fast.
        // The solver calls Step() hundreds of thousands of times per level, so
        // anything that would mean scanning the level on every step is cached here.
        // Objects are referred to by their index in level.objects everywhere in
        // the engine; ids (strings) only appear at the edges (level file, events).
        private readonly Dictionary<string, int> indexOfId = new Dictionary<string, int>();
        private readonly Dictionary<Cell, SwitchDef> switchAt = new Dictionary<Cell, SwitchDef>();
        private readonly List<int> frames = new List<int>(); // object indices of all frames, in level order
        private readonly int cols;

        public PuzzleEngine(LevelData level)
        {
            this.level = level ?? throw new ArgumentNullException(nameof(level));
            cols = LevelData.Cols;
            for (int i = 0; i < level.objects.Count; i++)
            {
                indexOfId[level.objects[i].id] = i;
                if (level.objects[i].kind == ObjectKinds.Frame) frames.Add(i);
            }
            foreach (var sw in level.switches) switchAt[sw.cell] = sw;
        }

        /// <summary>
        /// The actions worth trying in this level, used by the solver. Wait is
        /// listed first in rooms with workers, so that between two equally short
        /// solutions the solver prefers waiting over walking around.
        /// </summary>
        public string Actions => level.rules.workers != null ? "WUDLRP" : "UDLRP";

        public bool AllowsWait => level.rules.workers != null;

        // =====================================================================
        // Starting state
        // =====================================================================
        public PuzzleState Initial()
        {
            var st = new PuzzleState
            {
                player = level.player,
                occ = Enumerable.Repeat(-1, LevelData.Rows * cols).ToArray(),
                frameContent = Enumerable.Repeat(-1, frames.Count).ToArray(),
            };
            for (int i = 0; i < level.objects.Count; i++)
            {
                var o = level.objects[i];
                if (o.hidden) continue;                     // appears later (on_collect.spawn)
                st.occ[o.r * cols + o.c] = i;
                if (o.covered) st.covered.Add(i);
            }
            foreach (var f in level.rules.followers) st.followers.Add(indexOfId[f]);
            for (int fi = 0; fi < frames.Count; fi++)
            {
                string holds = level.objects[frames[fi]].holds;
                if (!string.IsNullOrEmpty(holds)) st.frameContent[fi] = indexOfId[holds];
            }
            return st;
        }

        // =====================================================================
        // One step
        // =====================================================================

        /// <summary>
        /// Applies one action. Returns null if the action is not allowed
        /// (walking into a wall, pressing where there is no switch, a switch
        /// whose shift is blocked, ...). Otherwise returns the new state and the
        /// events, in the order they happened.
        /// </summary>
        public StepResult Step(PuzzleState st, char action)
        {
            var ev = new List<PuzzleEvent>();
            PuzzleState ns;

            if (Directions.TryGetValue(action, out Cell dir))
            {
                Cell target = st.player + dir;
                if (!Walkable(st, target)) return null;
                ns = MovePlayer(st, target, ev);
                if (ns == null) return null;
            }
            else if (action == Press)
            {
                // On a switch the press rotates a line; anywhere else it may hang a painting,
                // and if there is no frame to use, put the painting down or pick it up (rule "drop").
                if (switchAt.TryGetValue(st.player, out SwitchDef sw))
                    ns = PressShift(st, sw, ev);
                else
                {
                    ns = HangOrTakeDown(st, ev);
                    if (ns == null && level.rules.drop) ns = DropOrPickUp(st, ev);
                    if (ns == null && level.rules.pickAdjacent) ns = PickUpNextToHer(st, ev);
                }
                if (ns == null) return null;
            }
            else if (action == Wait)
            {
                if (!AllowsWait) return null;
                ns = st.Clone();
                ev.Add(new PuzzleEvent(PuzzleEventType.Wait));
            }
            else
            {
                return null; // unknown action character
            }

            // Only actions that were accepted get this far, so a rejected move
            // never advances the workers. Keep it that way: the Gallery solutions
            // count on it.
            ns = TickWorkers(ns, ev);
            return new StepResult(ns, ev);
        }

        // =====================================================================
        // Walking
        // =====================================================================

        /// <summary>
        /// Can Felicity step onto this cell? The checks run in this order:
        /// outside the grid, a no-walk row, wall or mat, closed door, stair
        /// void (only once the stairs are built), then whatever object is there:
        /// nothing = yes, an uncovered item/memory = yes (she picks it up),
        /// a painting = yes if the room has the "carry" rule and her hands are
        /// empty (she picks it up), anything else = no. So while she carries a
        /// painting, the other paintings are obstacles.
        /// </summary>
        public bool Walkable(PuzzleState st, Cell cell)
        {
            if (cell.r < 0 || cell.r >= LevelData.Rows || cell.c < 0 || cell.c >= cols) return false;
            if (level.rules.noWalkRows.Contains(cell.r)) return false;
            char t = level.TerrainAt(cell);
            if (t == '#' || t == 'M') return false;
            if (t == 'D' && !DoorOpen(st)) return false;
            int o = At(st, cell);
            if (t == 'v')
            {
                if (StairsReady(st)) return true;
                // A painting standing on a void cell can be walked on. No current
                // level uses this, but the rule exists in the design.
                return o != -1 && level.objects[o].kind == ObjectKinds.Painting;
            }
            if (o == -1) return true;
            string kind = level.objects[o].kind;
            if (ObjectKinds.IsCollectible(kind)) return !st.covered.Contains(o);
            if (kind == ObjectKinds.Painting && level.rules.carry && st.carrying == -1) return true;
            return false;
        }

        /// <summary>The door is open when enough brush strokes were made (or the room has no such rule).</summary>
        public bool DoorOpen(PuzzleState st) =>
            !level.rules.doorAfterStrokes.HasValue || st.strokes >= level.rules.doorAfterStrokes.Value;

        /// <summary>The stairs of the last level exist once every required painting was collected.</summary>
        public bool StairsReady(PuzzleState st) =>
            level.rules.stairs != null && level.rules.stairs.require.All(id => st.inventory.Contains(indexOfId[id]));

        /// <summary>Moves her one cell, drags the trail, then handles pick-up and brush stroke.</summary>
        private PuzzleState MovePlayer(PuzzleState st, Cell target, List<PuzzleEvent> ev)
        {
            var ns = st.Clone();

            // The trail: the first follower takes the cell she just left, the
            // second takes the cell the first one left, and so on (like a snake).
            Cell previous = st.player;
            foreach (int f in ns.followers)
            {
                Cell p = Find(ns, f);
                Set(ns, p, -1);
                Set(ns, previous, f);
                previous = p;
            }
            ns.player = target;

            int o = At(ns, target);
            if (o != -1 && ObjectKinds.IsCollectible(level.objects[o].kind))
            {
                ns = Collect(ns, o, ev);
                if (ns == null) return null;
            }
            else if (o != -1 && level.objects[o].kind == ObjectKinds.Painting && level.rules.carry)
            {
                // Gallery: she lifts the painting and carries it (one at a time).
                Set(ns, target, -1);
                ns.carrying = o;
                ev.Add(new PuzzleEvent(PuzzleEventType.Pickup, level.objects[o].id));
            }

            if (level.rules.deliverByHand)
            {
                ns = DeliverByHand(ns, ev);
            }
            else if (level.TerrainAt(target) == 'B' && !ns.usedBrushes.Contains(target) && ns.followers.Count > 0)
            {
                ns = Brush(ns, target, ev);
            }
            return ns;
        }

        /// <summary>
        /// Rule "deliver_by_hand": a follower is left on its mat only once the
        /// trail has brought it onto an unused brush tile right next to that
        /// mat. It then takes the one step onto the mat. Without the rule the
        /// last follower jumps to its mat from wherever it is as soon as she
        /// herself steps on any brush, which players read as the object going
        /// home on its own.
        /// </summary>
        private PuzzleState DeliverByHand(PuzzleState ns, List<PuzzleEvent> ev)
        {
            foreach (int f in ns.followers.ToList())
            {
                Cell at = Find(ns, f);
                if (level.TerrainAt(at) != 'B' || ns.usedBrushes.Contains(at)) continue;
                Cell mat = level.rules.mats[level.objects[f].id];
                if (Math.Abs(mat.r - at.r) + Math.Abs(mat.c - at.c) != 1) continue;
                ns = LeaveOnMat(ns, f, at, ev);
            }
            return ns;
        }

        /// <summary>Picks up an item or memory, then runs its on_collect events (if any).</summary>
        private PuzzleState Collect(PuzzleState ns, int o, List<PuzzleEvent> ev)
        {
            Set(ns, ns.player, -1);
            ns.inventory.Add(o);
            string id = level.objects[o].id;
            ev.Add(new PuzzleEvent(PuzzleEventType.Collect, id));

            if (level.rules.onCollect.TryGetValue(id, out OnCollectDef oc))
            {
                foreach (var move in oc.shifts)
                {
                    ns = AutoShift(ns, move.line, move.dir, ev);
                    ev.Add(new PuzzleEvent(PuzzleEventType.EventShift, move.line));
                }
                if (oc.spawn != null)
                {
                    int i = indexOfId[oc.spawn];
                    var cell = new Cell(level.objects[i].r, level.objects[i].c);
                    // A designer error would put the spawned object onto something.
                    // We refuse the move rather than lose an object.
                    if (At(ns, cell) != -1 || ns.player == cell) return null;
                    Set(ns, cell, i);
                    ev.Add(new PuzzleEvent(PuzzleEventType.Spawn, oc.spawn));
                }
            }
            return ns;
        }

        /// <summary>
        /// A brush stroke: the LAST follower of the trail leaves it and goes
        /// straight to its mat. Then the mat may shift a line (mat_shift), and if
        /// the door is now open, every remaining brush tile fades (marked used).
        /// </summary>
        private PuzzleState Brush(PuzzleState ns, Cell cell, List<PuzzleEvent> ev) =>
            LeaveOnMat(ns, ns.followers[ns.followers.Count - 1], cell, ev);

        // One brush stroke that sends follower f home: the brush tile is used
        // up, f leaves the trail for its mat, then mat_shift and the door.
        private PuzzleState LeaveOnMat(PuzzleState ns, int f, Cell cell, List<PuzzleEvent> ev)
        {
            ns.usedBrushes.Add(cell);
            ns.strokes++;
            ev.Add(new PuzzleEvent(PuzzleEventType.Stroke));

            ns.followers.Remove(f);
            string id = level.objects[f].id;
            Cell mat = level.rules.mats[id];
            Set(ns, Find(ns, f), -1);
            Set(ns, mat, f); // mats are 'M' tiles, nobody can stand there, so the cell is free
            ev.Add(new PuzzleEvent(PuzzleEventType.Mat, id));

            if (level.rules.matShift.TryGetValue(id, out LineMove ms))
                ns = AutoShift(ns, ms.line, ms.dir, ev);

            if (DoorOpen(ns))
            {
                foreach (var b in level.rules.brushes) ns.usedBrushes.Add(b);
                ev.Add(new PuzzleEvent(PuzzleEventType.DoorOpen));
            }
            return ns;
        }

        // =====================================================================
        // Switches
        // =====================================================================

        /// <summary>
        /// A shift switch: rotates its line (a double switch rotates its two lines
        /// together, all or nothing), then the colleague answers (Office).
        /// </summary>
        private PuzzleState PressShift(PuzzleState st, SwitchDef sw, List<PuzzleEvent> ev)
        {
            var lineIds = sw.line2 == null ? new[] { sw.line } : new[] { sw.line, sw.line2 };

            // She cannot rotate a line while one of her followers stands on it.
            foreach (string lid in lineIds)
            {
                var lineCells = level.lines[lid].cells;
                foreach (int f in st.followers)
                    if (lineCells.Contains(Find(st, f))) return null;
            }

            var ns = st;
            foreach (string lid in lineIds)
            {
                ns = Shift(ns, lid, sw.dir);
                if (ns == null) return null;        // blocked (either line): the whole action is rejected
            }
            foreach (string lid in lineIds)
                ev.Add(new PuzzleEvent(PuzzleEventType.Shift, lid));

            if (level.rules.responder.HasValue)
            {
                var resp = level.rules.responder.Value;
                ns = AutoShift(ns, resp.line, resp.dir, ev);
                ev.Add(new PuzzleEvent(PuzzleEventType.Responder));
            }
            return ns;
        }

        // Rule "hang_adjacent": the frame may be on any side of her. When several frames
        // are next to her, the first one in this order where the press can do something
        // is used: above, below, left, right. Without the rule only "above" counts.
        private static readonly Cell[] HangSides = { Cell.Up, Cell.Down, Cell.Left, Cell.Right };
        private static readonly Cell[] HangAboveOnly = { Cell.Up };

        /// <summary>
        /// Gallery (rule "carry"): pressing while standing right below a frame
        /// (or next to it on any side, with the rule "hang_adjacent"):
        ///   carrying a painting + empty frame   -> she hangs it          (Hang)
        ///   empty hands + frame with a painting -> she takes it back down (TakeDown)
        ///   anything else                        -> not allowed
        /// Taking a painting down lets the player fix a mistake without undo.
        /// </summary>
        private PuzzleState HangOrTakeDown(PuzzleState st, List<PuzzleEvent> ev)
        {
            if (!level.rules.carry) return null;
            foreach (Cell side in level.rules.hangAdjacent ? HangSides : HangAboveOnly)
            {
                Cell cell = st.player + side;
                if (cell.r < 0 || cell.r >= LevelData.Rows || cell.c < 0 || cell.c >= cols) continue;
                int frame = At(st, cell);
                if (frame == -1 || level.objects[frame].kind != ObjectKinds.Frame) continue;
                int fi = frames.IndexOf(frame);

                if (st.carrying != -1 && st.frameContent[fi] == -1)
                {
                    var ns = st.Clone();
                    ns.frameContent[fi] = ns.carrying;
                    ev.Add(new PuzzleEvent(PuzzleEventType.Hang, level.objects[ns.carrying].id));
                    ns.carrying = -1;
                    return ns;
                }
                if (st.carrying == -1 && st.frameContent[fi] != -1)
                {
                    var ns = st.Clone();
                    ns.carrying = ns.frameContent[fi];
                    ns.frameContent[fi] = -1;
                    ev.Add(new PuzzleEvent(PuzzleEventType.TakeDown, level.objects[ns.carrying].id));
                    return ns;
                }
            }
            return null;
        }

        /// <summary>
        /// Gallery (rule "drop"): put the carried painting down on her own cell, or pick it up again.
        ///   carrying + plain floor ('.') with nothing on it + no followers -> it lies there (Drop)
        ///   empty hands + a painting on her cell                            -> she picks it up (Pickup)
        /// The painting stays on that cell when she walks away and moves with a line like any object.
        /// Not while followers trail behind her: the first one would step onto the painting.
        /// Walking onto a painting with empty hands still picks it up, as before.
        /// </summary>
        private PuzzleState DropOrPickUp(PuzzleState st, List<PuzzleEvent> ev)
        {
            int here = At(st, st.player);
            if (st.carrying != -1)
            {
                if (level.TerrainAt(st.player) != '.' || here != -1 || st.followers.Count > 0) return null;
                var ns = st.Clone();
                Set(ns, ns.player, ns.carrying);
                ev.Add(new PuzzleEvent(PuzzleEventType.Drop, level.objects[ns.carrying].id));
                ns.carrying = -1;
                return ns;
            }
            if (here != -1 && level.objects[here].kind == ObjectKinds.Painting)
            {
                var ns = st.Clone();
                Set(ns, ns.player, -1);
                ns.carrying = here;
                ev.Add(new PuzzleEvent(PuzzleEventType.Pickup, level.objects[here].id));
                return ns;
            }
            return null;
        }

        /// <summary>
        /// Gallery (rule "pick_adjacent"): with empty hands, a press picks up a
        /// painting lying on a cell next to her, so she does not have to walk
        /// onto it. The sides are tried in the same order as for hanging: above,
        /// below, left, right. It comes after hanging and after "drop", so a
        /// frame next to her or a painting under her feet still wins.
        /// Walking onto a painting still picks it up too.
        /// </summary>
        private PuzzleState PickUpNextToHer(PuzzleState st, List<PuzzleEvent> ev)
        {
            if (st.carrying != -1) return null;
            foreach (Cell side in HangSides)
            {
                Cell cell = st.player + side;
                if (cell.r < 0 || cell.r >= LevelData.Rows || cell.c < 0 || cell.c >= cols) continue;
                int o = At(st, cell);
                if (o == -1 || level.objects[o].kind != ObjectKinds.Painting) continue;
                var ns = st.Clone();
                Set(ns, cell, -1);
                ns.carrying = o;
                ev.Add(new PuzzleEvent(PuzzleEventType.Pickup, level.objects[o].id));
                return ns;
            }
            return null;
        }

        // =====================================================================
        // Line shifting (the heart of the game)
        // =====================================================================

        /// <summary>
        /// Rotates a line by one cell. dir = +1 moves contents right/down,
        /// dir = -1 moves them left/up. What leaves one end enters at the other.
        /// Returns null if the shift is not possible:
        ///   * Felicity stands on the "edge" cell (the one whose content would
        ///     wrap around), or
        ///   * a person stands on the edge cell.
        /// If Felicity stands on another cell of the line, she is carried along.
        /// Never call this for automatic shifts; use AutoShift.
        /// </summary>
        public PuzzleState Shift(PuzzleState st, string lineId, int dir)
        {
            List<Cell> cells = level.lines[lineId].cells;
            int n = cells.Count;
            Cell edge = dir == 1 ? cells[n - 1] : cells[0];
            if (st.player == edge) return null;
            int eo = At(st, edge);
            if (eo != -1 && level.objects[eo].kind == ObjectKinds.Person) return null;

            // Copy the line out first, then write it back rotated. Doing it in
            // place would overwrite cells we still need to read.
            // Cell i receives what was in cell (i - dir): with dir = +1 every
            // value moves one step towards the end and the last one wraps to 0.
            var ns = st.Clone();
            var values = new int[n];
            for (int i = 0; i < n; i++) values[i] = At(st, cells[i]);
            for (int i = 0; i < n; i++) Set(ns, cells[i], values[Mod(i - dir, n)]); // empty cells (-1) travel too

            int pi = cells.IndexOf(st.player);
            if (pi >= 0) ns.player = cells[pi + dir]; // safe: she is never on the edge here

            Uncover(ns);
            return ns;
        }

        /// <summary>An automatic shift: if it is blocked, it is skipped (Skipped event) instead of failing.</summary>
        public PuzzleState AutoShift(PuzzleState st, string lineId, int dir, List<PuzzleEvent> ev)
        {
            var ns = Shift(st, lineId, dir);
            if (ns == null)
            {
                ev.Add(new PuzzleEvent(PuzzleEventType.Skipped, lineId));
                return st;
            }
            return ns;
        }

        /// <summary>Atelier: anything covered that is now in the column of light loses its sheet for good.</summary>
        private void Uncover(PuzzleState ns)
        {
            if (!level.rules.windowCol.HasValue || ns.covered.Count == 0) return;
            int wc = level.rules.windowCol.Value;
            for (int r = 0; r < LevelData.Rows; r++)
            {
                int o = ns.occ[r * cols + wc];
                if (o != -1) ns.covered.Remove(o);
            }
        }

        /// <summary>Gallery: after every successful action the workers' clock ticks; on 0 they push their line.</summary>
        private PuzzleState TickWorkers(PuzzleState ns, List<PuzzleEvent> ev)
        {
            var w = level.rules.workers;
            if (w == null) return ns;
            ns.workerTick = (ns.workerTick + 1) % w.every; // ns is already our own copy
            if (ns.workerTick == 0)
            {
                ns = AutoShift(ns, w.line, w.dir, ev);
                ev.Add(new PuzzleEvent(PuzzleEventType.Workers));
            }
            return ns;
        }

        // =====================================================================
        // Goal
        // =====================================================================

        /// <summary>
        /// Is the puzzle solved?
        ///   reach  : she stands on goal.cell and has collected every goal.require
        ///   spots  : every spot holds an UNCOVERED object of the right kind
        ///   frames : every listed frame holds its painting
        /// A spots or frames goal can also name an "exit" cell. Then the work in
        /// the room only opens the way out, and the room is solved when she
        /// stands on that cell with the work still in place.
        /// With needMemory = true the optional memory must also be found.
        /// </summary>
        public bool IsSolved(PuzzleState st, bool needMemory = false)
        {
            if (needMemory && !MemoriesFound(st)) return false;
            if (!GoalReady(st)) return false;
            Cell? exit = ExitCell;
            return !exit.HasValue || st.player == exit.Value;
        }

        /// <summary>The cell she leaves the room from, or null when the room has none.</summary>
        public Cell? ExitCell => level.goal.type == "reach" ? level.goal.cell : level.goal.exit;

        /// <summary>
        /// Everything the room asks for is done and only the walk to the way
        /// out is left. The View shows the exit as open while this holds; it can
        /// turn false again when a shift moves a placed object away.
        /// For rooms without an exit cell this is the same as IsSolved.
        /// </summary>
        public bool GoalReady(PuzzleState st)
        {
            var g = level.goal;
            switch (g.type)
            {
                case "reach":
                    // A door that waits for brush strokes only counts in rooms
                    // that have brushes; elsewhere the rule is left unused.
                    if (level.rules.brushes.Count > 0 && !DoorOpen(st)) return false;
                    return g.require.All(id => st.inventory.Contains(indexOfId[id]));
                case "spots":
                    foreach (var s in g.spots)
                    {
                        int o = At(st, s.cell);
                        if (o == -1 || level.objects[o].kind != s.kind || st.covered.Contains(o)) return false;
                    }
                    return true;
                case "frames":
                    foreach (var kv in g.frames)
                    {
                        int fi = frames.IndexOf(indexOfId[kv.Key]);
                        if (st.frameContent[fi] != indexOfId[kv.Value]) return false;
                    }
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// A memory counts as found when it was collected, or (Gallery) when the
        /// memory painting hangs in the hidden frame named by goal.memory_frame.
        /// </summary>
        public bool MemoryFound(PuzzleState st, int objectIndex)
        {
            if (st.inventory.Contains(objectIndex)) return true;
            if (level.goal.memoryFrame != null)
                return st.frameContent[frames.IndexOf(indexOfId[level.goal.memoryFrame])] == objectIndex;
            return false;
        }

        public bool MemoriesFound(PuzzleState st)
        {
            for (int i = 0; i < level.objects.Count; i++)
                if (level.objects[i].memory && !MemoryFound(st, i)) return false;
            return true;
        }

        // =====================================================================
        // Small helpers (public ones are handy for the View)
        // =====================================================================

        /// <summary>Index of the object on a cell, or -1.</summary>
        public int At(PuzzleState st, Cell cell) => st.occ[cell.r * cols + cell.c];

        /// <summary>Cell of an object, or (-1,-1) if it is not in the room (collected / in a frame / hidden).</summary>
        public Cell Find(PuzzleState st, int objectIndex)
        {
            int k = Array.IndexOf(st.occ, objectIndex);
            return k < 0 ? new Cell(-1, -1) : new Cell(k / cols, k % cols);
        }

        /// <summary>Object index from its id (e.g. "laundry"), or -1.</summary>
        public int IndexOf(string objectId) => indexOfId.TryGetValue(objectId, out int i) ? i : -1;

        /// <summary>Index of a frame object among all frames (for PuzzleState.frameContent), or -1.</summary>
        public int FrameSlot(int frameObjectIndex) => frames.IndexOf(frameObjectIndex);

        private void Set(PuzzleState st, Cell cell, int value) => st.occ[cell.r * cols + cell.c] = value;

        // C#'s % keeps the sign of the left side (-1 % 5 == -1), which is no use
        // as an array index. This version always lands in 0 .. m-1.
        private static int Mod(int x, int m) => ((x % m) + m) % m;
    }
}
