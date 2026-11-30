// -----------------------------------------------------------------------------
// LevelParser.cs
// Reads a .shiftlevel file (JSON text) and turns it into a LevelData.
//
// In the file, terrain and objects are drawn as 6 strings of 12 characters,
// and a "legend" says what each object character means:
//
//   "objects": [ "............", "f.ffffffffff", ... ],
//   "legend":  { "f": "furniture",
//                "1": {"id": "laundry", "kind": "follower", "label": "Laundry basket"} }
//
// The parser "expands" this into one ObjectDef per object:
//   * It reads the objects grid row by row, left to right.
//   * A generic legend entry ("f": "furniture") can be used many times. Each
//     copy gets an automatic id: furniture1, furniture2, ... in reading order.
//   * A named entry (one with an "id") may appear only once.
//   * Objects listed in "hidden" are added at the end, in file order.
// The ORDER matters: an object's index in LevelData.objects is its number in
// PuzzleState.occ. Change the order and saved states / signatures change.
//
// After expanding, the parser checks the level and throws a LevelException
// with a clear message (level id, what is wrong, row and column) for the
// usual mistakes. The same checks run when the importer/validator menu runs.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Linq;

namespace ShiftHappens.Puzzles
{
    public static class LevelParser
    {
        public const string Format = "shiftlevel/1";

        // Every character the terrain grid may contain:
        //   .  floor          #  wall            S  switch        D  door
        //   M  mat (Home)     B  brush (Home)    v  stair void    P  last platform
        // Adding a new tile type means adding it here, in PuzzleEngine.Walkable
        // and in the view (RoomPuzzleView.TerrainColor at least).
        private const string TerrainChars = ".#SDMBvP";

        /// <summary>Parses the text of a .shiftlevel file. Throws LevelException on any problem.</summary>
        public static LevelData Parse(string json)
        {
            Dictionary<string, object> root;
            try
            {
                root = MiniJson.Parse(json) as Dictionary<string, object>;
            }
            catch (FormatException e)
            {
                throw new LevelException(e.Message);
            }
            if (root == null) throw new LevelException("the file must contain one JSON object { ... }");

            // Grab the id before anything else so even the very first error can
            // say which level it comes from. "?" if the file has none (that is
            // reported properly a few lines later, as a missing key).
            string id = root.TryGetValue("id", out var idObj) ? idObj as string ?? "?" : "?";
            var p = new Ctx(id);
            return p.Build(root);
        }

        // ---------------------------------------------------------------------
        // All the work happens in this helper, which remembers the level id so
        // that every error message can start with it.
        // ---------------------------------------------------------------------
        private sealed class Ctx
        {
            private readonly string id;
            public Ctx(string id) { this.id = id; }

            private LevelException Fail(string message) => new LevelException($"{id}: {message}");

            public LevelData Build(Dictionary<string, object> root)
            {
                foreach (string key in new[] { "id", "player", "terrain", "objects", "legend", "goal" })
                    if (!root.ContainsKey(key)) throw Fail($"missing key \"{key}\"");

                if (root.TryGetValue("format", out var fmt) && fmt as string != Format)
                    throw Fail($"unknown format \"{fmt}\" (expected \"{Format}\")");

                var level = new LevelData
                {
                    id = id,
                    name = root.TryGetValue("name", out var n) ? n as string ?? id : id,
                    terrain = ReadGrid(root["terrain"], "terrain"),
                };
                string[] objectGrid = ReadGrid(root["objects"], "objects");

                // ---- terrain characters
                for (int r = 0; r < LevelData.Rows; r++)
                    for (int c = 0; c < LevelData.Cols; c++)
                        if (TerrainChars.IndexOf(level.terrain[r][c]) < 0)
                            throw Fail($"unknown terrain character '{level.terrain[r][c]}' at ({r},{c})");

                // ---- objects from the grid + legend
                var legend = AsDict(root["legend"], "legend");
                var counts = new Dictionary<string, int>();
                var namedUsed = new HashSet<string>();
                for (int r = 0; r < LevelData.Rows; r++)
                {
                    for (int c = 0; c < LevelData.Cols; c++)
                    {
                        char ch = objectGrid[r][c];
                        if (ch == '.') continue;
                        string key = ch.ToString();
                        if (!legend.TryGetValue(key, out var spec))
                            throw Fail($"object character '{ch}' at ({r},{c}) is not in the legend");
                        char t = level.terrain[r][c];
                        if (t == '#' || t == 'M')
                            throw Fail($"object '{ch}' at ({r},{c}) stands on terrain '{t}'");

                        ObjectDef o = spec is string kindOnly
                            ? new ObjectDef { kind = kindOnly }
                            : ReadObject(AsDict(spec, $"legend '{ch}'"), $"legend '{ch}'", needsCell: false);
                        if (!ObjectKinds.All.Contains(o.kind ?? ""))
                            throw Fail($"legend '{ch}' has unknown kind \"{o.kind}\"");

                        if (!string.IsNullOrEmpty(o.id))
                        {
                            // A named object stands for exactly one thing in the room.
                            if (!namedUsed.Add(key))
                                throw Fail($"legend '{ch}' names one object (\"{o.id}\") but appears more than once");
                        }
                        else
                        {
                            // Generic entry: number the copies per kind, in reading order.
                            // A rule could refer to "easel3", but that number changes as
                            // soon as someone adds an easel earlier in the grid. If a rule
                            // needs the object, give it its own legend entry with an id.
                            counts.TryGetValue(o.kind, out int k);
                            counts[o.kind] = ++k;
                            o.id = o.kind + k;
                        }
                        if (string.IsNullOrEmpty(o.label)) o.label = DefaultLabel(o.kind);
                        o.r = r;
                        o.c = c;
                        level.objects.Add(o);
                    }
                }

                // ---- hidden objects (appear later through on_collect.spawn)
                if (root.TryGetValue("hidden", out var hiddenObj))
                {
                    foreach (var h in AsList(hiddenObj, "hidden"))
                    {
                        var o = ReadObject(AsDict(h, "hidden"), "hidden", needsCell: true);
                        o.hidden = true;
                        if (string.IsNullOrEmpty(o.label)) o.label = DefaultLabel(o.kind);
                        level.objects.Add(o);
                    }
                }

                var ids = new HashSet<string>();
                foreach (var o in level.objects)
                    if (!ids.Add(o.id)) throw Fail($"duplicate object id \"{o.id}\"");

                // ---- player
                level.player = ReadCell(root["player"], "player");
                if (level.TerrainAt(level.player) == '#' || level.TerrainAt(level.player) == 'M' ||
                    objectGrid[level.player.r][level.player.c] != '.')
                    throw Fail($"player start {level.player} is not free floor");

                // ---- lines
                if (root.TryGetValue("lines", out var linesObj))
                {
                    foreach (var lo in AsList(linesObj, "lines"))
                    {
                        var d = AsDict(lo, "lines");
                        var line = new LineDef
                        {
                            id = Str(d, "id", "line"),
                            axis = Str(d, "axis", "line"),
                            index = Int(d, "index", "line"),
                            label = d.TryGetValue("label", out var lab) ? lab as string : null,
                        };
                        if (line.axis != "row" && line.axis != "col")
                            throw Fail($"line \"{line.id}\": axis must be \"row\" or \"col\"");
                        // A line can be a whole row/column or just a stretch of it
                        // (start..end, both inclusive). Only the cells inside the
                        // stretch rotate; whatever is outside stays put.
                        int max = line.axis == "row" ? LevelData.Cols - 1 : LevelData.Rows - 1;
                        line.start = d.ContainsKey("start") ? Int(d, "start", "line") : 0;
                        line.end = d.ContainsKey("end") ? Int(d, "end", "line") : max;
                        if (line.start < 0 || line.end > max || line.start >= line.end)
                            throw Fail($"line \"{line.id}\": start/end out of range");
                        for (int i = line.start; i <= line.end; i++)
                        {
                            var cell = line.axis == "row" ? new Cell(line.index, i) : new Cell(i, line.index);
                            char t = level.TerrainAt(cell);
                            if (t != '.' && t != 'v')
                                throw Fail($"line \"{line.id}\" passes over terrain '{t}' at {cell} (only '.' or 'v' allowed)");
                            line.cells.Add(cell);
                        }
                        if (level.lines.ContainsKey(line.id)) throw Fail($"duplicate line id \"{line.id}\"");
                        level.lines[line.id] = line;
                    }
                }

                // ---- switches (every 'S' needs exactly one entry and vice versa)
                if (root.TryGetValue("switches", out var swObj))
                {
                    foreach (var so in AsList(swObj, "switches"))
                    {
                        var d = AsDict(so, "switches");
                        var sw = new SwitchDef
                        {
                            cell = new Cell(Int(d, "r", "switch"), Int(d, "c", "switch")),
                            name = d.TryGetValue("name", out var nm) ? nm as string : null,
                        };
                        if (d.TryGetValue("type", out var ty) && ty as string != "shift")
                            throw Fail($"switch at {sw.cell} has unknown type \"{ty}\" (only line switches exist)");
                        sw.line = Str(d, "line", "switch");
                        sw.dir = Dir(d, "dir", "switch");
                        if (!level.lines.ContainsKey(sw.line))
                            throw Fail($"switch at {sw.cell} uses unknown line \"{sw.line}\"");
                        if (d.TryGetValue("line2", out var l2) && l2 != null)
                        {
                            // Double switch: one press moves two rows (or two columns) together.
                            sw.line2 = l2 as string;
                            if (sw.line2 == null || !level.lines.ContainsKey(sw.line2))
                                throw Fail($"switch at {sw.cell} uses unknown second line \"{l2}\"");
                            if (sw.line2 == sw.line)
                                throw Fail($"switch at {sw.cell}: line2 must be a different line");
                            if (level.lines[sw.line2].axis != level.lines[sw.line].axis)
                                throw Fail($"switch at {sw.cell}: a double switch moves two rows or two columns, not one of each");
                        }
                        if (!InGrid(sw.cell) || level.TerrainAt(sw.cell) != 'S')
                            throw Fail($"switch at {sw.cell} is not on an 'S' tile");
                        if (level.switches.Any(x => x.cell == sw.cell))
                            throw Fail($"two switches at {sw.cell}");
                        level.switches.Add(sw);
                    }
                }
                for (int r = 0; r < LevelData.Rows; r++)
                    for (int c = 0; c < LevelData.Cols; c++)
                        if (level.terrain[r][c] == 'S' && !level.switches.Any(s => s.cell == new Cell(r, c)))
                            throw Fail($"'S' tile at ({r},{c}) has no entry in \"switches\"");

                // ---- rules and goal
                if (root.TryGetValue("rules", out var rulesObj))
                    level.rules = ReadRules(AsDict(rulesObj, "rules"), level);
                level.goal = ReadGoal(AsDict(root["goal"], "goal"));
                CheckReferences(level, ids);
                return level;
            }

            // ------------------------------------------------------------- rules
            private RulesDef ReadRules(Dictionary<string, object> d, LevelData level)
            {
                var rules = new RulesDef();
                if (d.TryGetValue("responder", out var resp)) rules.responder = ReadLineMoveObj(resp, "responder");
                if (d.TryGetValue("on_collect", out var oc))
                {
                    foreach (var kv in AsDict(oc, "on_collect"))
                    {
                        var e = AsDict(kv.Value, "on_collect");
                        var def = new OnCollectDef();
                        if (e.TryGetValue("shifts", out var shifts))
                            foreach (var s in AsList(shifts, "on_collect.shifts")) def.shifts.Add(ReadLineMovePair(s, "on_collect.shifts"));
                        if (e.TryGetValue("spawn", out var sp)) def.spawn = sp as string;
                        rules.onCollect[kv.Key] = def;
                    }
                }
                if (d.TryGetValue("followers", out var fol))
                    foreach (var f in AsList(fol, "followers")) rules.followers.Add(f as string);
                if (d.TryGetValue("mats", out var mats))
                    foreach (var kv in AsDict(mats, "mats")) rules.mats[kv.Key] = ReadCell(kv.Value, "mats");
                if (d.TryGetValue("mat_shift", out var ms))
                    foreach (var kv in AsDict(ms, "mat_shift")) rules.matShift[kv.Key] = ReadLineMovePair(kv.Value, "mat_shift");
                if (d.TryGetValue("brushes", out var br))
                {
                    foreach (var b in AsList(br, "brushes"))
                    {
                        var cell = ReadCell(b, "brushes");
                        if (level.TerrainAt(cell) != 'B') throw Fail($"brush {cell} is not on a 'B' tile");
                        rules.brushes.Add(cell);
                    }
                }
                if (d.TryGetValue("door_after_strokes", out var das)) rules.doorAfterStrokes = ToInt(das, "door_after_strokes");
                if (d.TryGetValue("window_col", out var wc)) rules.windowCol = ToInt(wc, "window_col");
                if (d.TryGetValue("workers", out var wk))
                {
                    var w = AsDict(wk, "workers");
                    rules.workers = new WorkersDef { line = Str(w, "line", "workers"), dir = Dir(w, "dir", "workers"), every = Int(w, "every", "workers") };
                    if (rules.workers.every < 1) throw Fail("workers.every must be at least 1");
                }
                if (d.TryGetValue("no_walk_rows", out var nw))
                    foreach (var r in AsList(nw, "no_walk_rows")) rules.noWalkRows.Add(ToInt(r, "no_walk_rows"));
                if (d.TryGetValue("stairs", out var st))
                {
                    var s = AsDict(st, "stairs");
                    rules.stairs = new StairsDef();
                    if (!s.TryGetValue("require", out var req)) throw Fail("stairs needs a \"require\" list");
                    foreach (var x in AsList(req, "stairs.require")) rules.stairs.require.Add(x as string);
                    if (s.TryGetValue("cells", out var cells))
                        foreach (var x in AsList(cells, "stairs.cells")) rules.stairs.cells.Add(ReadCell(x, "stairs.cells"));
                }
                if (d.TryGetValue("carry", out var carry)) rules.carry = carry is bool cb && cb;
                if (d.TryGetValue("drop", out var drop)) rules.drop = drop is bool db && db;
                if (d.TryGetValue("hang_adjacent", out var hadj)) rules.hangAdjacent = hadj is bool hb && hb;
                if (d.TryGetValue("pick_adjacent", out var padj)) rules.pickAdjacent = padj is bool pb && pb;
                if (d.TryGetValue("deliver_by_hand", out var dbh)) rules.deliverByHand = dbh is bool db2 && db2;
                if (rules.drop && !rules.carry)
                    throw Fail("rule \"drop\" needs the rule \"carry\" (she can only put down a painting she carries)");
                if (rules.hangAdjacent && !rules.carry)
                    throw Fail("rule \"hang_adjacent\" needs the rule \"carry\"");
                if (rules.pickAdjacent && !rules.carry)
                    throw Fail("rule \"pick_adjacent\" needs the rule \"carry\"");
                // Unknown keys are an error on purpose. A typo like "windowcol" would
                // otherwise be ignored silently and the level would play with the
                // rule switched off, which is very hard to spot in testing.
                foreach (var key in d.Keys)
                    if (!KnownRuleKeys.Contains(key)) throw Fail($"unknown rule \"{key}\"");
                return rules;
            }

            private static readonly HashSet<string> KnownRuleKeys = new HashSet<string>
            {
                "responder", "on_collect", "followers", "mats", "mat_shift", "brushes",
                "door_after_strokes", "window_col", "workers", "no_walk_rows", "stairs", "carry",
                "drop", "hang_adjacent", "pick_adjacent", "deliver_by_hand",
            };

            private GoalDef ReadGoal(Dictionary<string, object> d)
            {
                var g = new GoalDef { type = Str(d, "type", "goal") };
                switch (g.type)
                {
                    case "reach":
                        g.cell = ReadCell(d.TryGetValue("cell", out var gc) ? gc : throw Fail("goal \"reach\" needs a \"cell\""), "goal.cell");
                        if (d.TryGetValue("require", out var req))
                            foreach (var x in AsList(req, "goal.require")) g.require.Add(x as string);
                        break;
                    case "spots":
                        foreach (var x in AsList(d.TryGetValue("spots", out var gs) ? gs : throw Fail("goal \"spots\" needs a \"spots\" list"), "goal.spots"))
                        {
                            var s = AsDict(x, "goal.spots");
                            g.spots.Add(new SpotDef { cell = new Cell(Int(s, "r", "spot"), Int(s, "c", "spot")), kind = Str(s, "kind", "spot") });
                        }
                        break;
                    case "frames":
                        foreach (var kv in AsDict(d.TryGetValue("frames", out var gf) ? gf : throw Fail("goal \"frames\" needs a \"frames\" object"), "goal.frames")) g.frames[kv.Key] = kv.Value as string;
                        break;
                    default:
                        throw Fail($"unknown goal type \"{g.type}\" (use reach, spots or frames)");
                }
                if (d.TryGetValue("memory_frame", out var mf)) g.memoryFrame = mf as string;
                // "exit" only makes sense where the goal itself is not a cell.
                if (g.type != "reach" && d.TryGetValue("exit", out var ex)) g.exit = ReadCell(ex, "goal.exit");
                return g;
            }

            /// <summary>Every id used by rules and goal must exist, every line must exist.</summary>
            private void CheckReferences(LevelData level, HashSet<string> ids)
            {
                void Obj(string what, string refId)
                {
                    if (refId == null || !ids.Contains(refId)) throw Fail($"{what} refers to unknown object \"{refId}\"");
                }
                void Line(string what, string lineId)
                {
                    if (lineId == null || !level.lines.ContainsKey(lineId)) throw Fail($"{what} refers to unknown line \"{lineId}\"");
                }
                var r = level.rules;
                if (r.responder.HasValue) Line("responder", r.responder.Value.line);
                foreach (var kv in r.onCollect)
                {
                    Obj("on_collect", kv.Key);
                    foreach (var s in kv.Value.shifts) Line("on_collect.shifts", s.line);
                    if (kv.Value.spawn != null)
                    {
                        Obj("on_collect.spawn", kv.Value.spawn);
                        if (!level.objects.First(o => o.id == kv.Value.spawn).hidden)
                            throw Fail($"on_collect.spawn \"{kv.Value.spawn}\" must be listed in \"hidden\"");
                    }
                }
                foreach (var f in r.followers)
                {
                    Obj("followers", f);
                    if (!r.mats.ContainsKey(f)) throw Fail($"follower \"{f}\" has no entry in \"mats\"");
                }
                foreach (var kv in r.mats)
                {
                    Obj("mats", kv.Key);
                    if (!InGrid(kv.Value) || level.TerrainAt(kv.Value) != 'M') throw Fail($"mat of \"{kv.Key}\" at {kv.Value} is not an 'M' tile");
                }
                foreach (var kv in r.matShift) { Obj("mat_shift", kv.Key); Line("mat_shift", kv.Value.line); }
                if (r.workers != null) Line("workers", r.workers.line);
                if (r.stairs != null) foreach (var x in r.stairs.require) Obj("stairs.require", x);
                foreach (var x in level.goal.require) Obj("goal.require", x);
                foreach (var kv in level.goal.frames) { Obj("goal.frames", kv.Key); Obj("goal.frames", kv.Value); }
                if (level.goal.memoryFrame != null) Obj("goal.memory_frame", level.goal.memoryFrame);
                foreach (var o in level.objects)
                    if (o.holds != null) Obj($"frame \"{o.id}\" holds", o.holds);
            }

            // ----------------------------------------------------- small readers
            private ObjectDef ReadObject(Dictionary<string, object> d, string where, bool needsCell)
            {
                var o = new ObjectDef
                {
                    id = d.TryGetValue("id", out var i) ? i as string : null,
                    kind = d.TryGetValue("kind", out var k) ? k as string : null,
                    label = d.TryGetValue("label", out var l) ? l as string : null,
                    covered = d.TryGetValue("covered", out var cv) && cv is bool b1 && b1,
                    memory = d.TryGetValue("memory", out var me) && me is bool b2 && b2,
                    holds = d.TryGetValue("holds", out var h) ? h as string : null,
                    look = d.TryGetValue("look", out var lk) ? lk as string : null,
                };
                if (!ObjectKinds.All.Contains(o.kind ?? "")) throw Fail($"{where}: unknown kind \"{o.kind}\"");
                if (needsCell)
                {
                    if (string.IsNullOrEmpty(o.id)) throw Fail($"{where}: every hidden object needs an \"id\"");
                    o.r = Int(d, "r", where);
                    o.c = Int(d, "c", where);
                    if (!InGrid(new Cell(o.r, o.c))) throw Fail($"{where}: \"{o.id}\" is outside the grid");
                }
                return o;
            }

            private string[] ReadGrid(object value, string name)
            {
                var rows = AsList(value, name);
                if (rows.Count != LevelData.Rows) throw Fail($"\"{name}\" must have {LevelData.Rows} rows, it has {rows.Count}");
                var result = new string[LevelData.Rows];
                for (int r = 0; r < rows.Count; r++)
                {
                    if (!(rows[r] is string row)) throw Fail($"\"{name}\" row {r} must be a string");
                    if (row.Length != LevelData.Cols)
                        throw Fail($"\"{name}\" row {r} must have {LevelData.Cols} characters, it has {row.Length}: \"{row}\"");
                    result[r] = row;
                }
                return result;
            }

            private Cell ReadCell(object value, string where)
            {
                var l = AsList(value, where);
                if (l.Count != 2) throw Fail($"{where}: a cell is written [row, column]");
                var cell = new Cell(ToInt(l[0], where), ToInt(l[1], where));
                if (!InGrid(cell)) throw Fail($"{where}: cell {cell} is outside the grid");
                return cell;
            }

            // ["R1", -1]
            private LineMove ReadLineMovePair(object value, string where)
            {
                var l = AsList(value, where);
                if (l.Count != 2 || !(l[0] is string line)) throw Fail($"{where}: expected [\"line\", direction]");
                int dir = ToInt(l[1], where);
                if (dir != 1 && dir != -1) throw Fail($"{where}: direction must be 1 or -1");
                return new LineMove(line, dir);
            }

            // {"line": "K", "dir": 1}
            private LineMove ReadLineMoveObj(object value, string where)
            {
                var d = AsDict(value, where);
                return new LineMove(Str(d, "line", where), Dir(d, "dir", where));
            }

            private Dictionary<string, object> AsDict(object v, string where) =>
                v as Dictionary<string, object> ?? throw Fail($"{where} must be an object {{ ... }}");

            private List<object> AsList(object v, string where) =>
                v as List<object> ?? throw Fail($"{where} must be a list [ ... ]");

            private string Str(Dictionary<string, object> d, string key, string where) =>
                d.TryGetValue(key, out var v) && v is string s ? s : throw Fail($"{where}: missing text \"{key}\"");

            private int Int(Dictionary<string, object> d, string key, string where) =>
                d.TryGetValue(key, out var v) ? ToInt(v, $"{where}.{key}") : throw Fail($"{where}: missing number \"{key}\"");

            private int Dir(Dictionary<string, object> d, string key, string where)
            {
                int v = Int(d, key, where);
                if (v != 1 && v != -1) throw Fail($"{where}: \"{key}\" must be 1 or -1");
                return v;
            }

            // MiniJson gives every number back as a double (JSON has no int type),
            // so "3" arrives as 3.0. Accept it only if it really is a whole number.
            private int ToInt(object v, string where)
            {
                if (v is double x && Math.Abs(x - Math.Round(x)) < 1e-9) return (int)Math.Round(x);
                throw Fail($"{where} must be a whole number");
            }

            private static bool InGrid(Cell c) => c.r >= 0 && c.r < LevelData.Rows && c.c >= 0 && c.c < LevelData.Cols;
        }

        /// <summary>Label used when the file gives none. The game shows labels in English.</summary>
        public static string DefaultLabel(string kind)
        {
            if (string.IsNullOrEmpty(kind)) return "";
            return char.ToUpperInvariant(kind[0]) + kind.Substring(1);
        }
    }
}
