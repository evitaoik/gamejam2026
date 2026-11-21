// -----------------------------------------------------------------------------
// PuzzleSolver.cs
// Finds the SHORTEST solution of a level.
//
// How it works, in plain words: start from the initial state, try every
// action, keep every new situation we have never seen (by its Signature),
// and always continue from the most promising situation. "Promising" means
// few moves so far plus a lower bound of the moves still needed:
//   * reach goal : the walking distance to the goal cell (each action moves
//                  her at most one cell, even when a line carries her),
//   * frames goal: every painting still to hang needs at least a move to pick
//                  it up and a press to hang it,
//   * spots goal : no estimate (plain breadth-first search).
// Because the estimate never says more moves than really needed, the first
// solved state found is reached by a shortest possible solution (A* search).
//
// Gallery rooms with the rules "drop" and "hang_adjacent" have very many
// situations (paintings can lie almost anywhere), so for the frames goal the
// solver first finds a quick solution (a greedier search, not always the
// shortest) and then looks for a shorter one. If the limit is reached before
// it can prove there is none, it returns the quick one with optimal = false.
// The Python level editor (level editor 2, shiftpuzzle/solver.py) does the same.
//
// Use it from the Editor (menu "Shift Happens/Validate and Solve Levels") to
// check a new level is solvable and to get its solution for solutions.json.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ShiftHappens.Puzzles
{
    public static class PuzzleSolver
    {
        public sealed class Result
        {
            public string solution;   // e.g. "UPPPPRRUUUU", or null if none was found
            public int statesVisited; // how many different situations were explored
            public bool hitLimit;     // true if the search stopped because of maxStates
            public bool optimal = true; // false: a solution, but a shorter one may exist (limit reached)
        }

        public static Result Solve(PuzzleEngine engine, bool needMemory = false, int maxStates = 2_000_000)
        {
            Func<PuzzleState, int> estimate = Estimate(engine, needMemory);
            if (engine.level.goal.type != "frames")
                return Search(engine, needMemory, maxStates, estimate, 1, int.MaxValue);

            // Gallery: 1) a quick solution, 2) a shorter one if it exists.
            var quick = Search(engine, needMemory, maxStates, estimate, 12, int.MaxValue);
            if (quick.solution == null)
                return Search(engine, needMemory, maxStates, estimate, 1, int.MaxValue);
            var best = Search(engine, needMemory, maxStates, estimate, 1, quick.solution.Length);
            if (best.solution != null) return best;
            quick.statesVisited += best.statesVisited;
            quick.optimal = !best.hitLimit;
            return quick;
        }

        /// <summary>Lower bound of the moves still needed (see the comment at the top).</summary>
        private static Func<PuzzleState, int> Estimate(PuzzleEngine engine, bool needMemory)
        {
            var level = engine.level;
            var memories = needMemory
                ? Enumerable.Range(0, level.objects.Count).Where(i => level.objects[i].memory).ToList()
                : new List<int>();
            switch (level.goal.type)
            {
                case "reach":
                    Cell goal = level.goal.cell;
                    return st => Math.Abs(st.player.r - goal.r) + Math.Abs(st.player.c - goal.c);
                case "frames":
                    var wanted = level.goal.frames
                        .Select(kv => (slot: engine.FrameSlot(engine.IndexOf(kv.Key)), painting: engine.IndexOf(kv.Value)))
                        .ToList();
                    return st =>
                    {
                        int n = 0;
                        foreach (var (slot, painting) in wanted)
                            if (st.frameContent[slot] != painting) n += st.carrying == painting ? 1 : 2;
                        foreach (int i in memories)
                            if (!engine.MemoryFound(st, i))
                                n += (st.carrying == i || level.objects[i].kind != ObjectKinds.Painting) ? 1 : 2;
                        return n;
                    };
                default:
                    return st => 0;
            }
        }

        /// <summary>
        /// weight 1: shortest solution (A*). weight > 1: much faster, not always the shortest.
        /// below: only look for solutions shorter than this many moves.
        /// </summary>
        private static Result Search(PuzzleEngine engine, bool needMemory, int maxStates,
                                     Func<PuzzleState, int> h, int weight, int below)
        {
            var result = new Result();
            var start = engine.Initial();
            if (engine.IsSolved(start, needMemory)) { result.solution = ""; return result; }

            // For every visited signature: the moves so far and how we got there
            // (previous signature + action), so the path can be rebuilt at the end.
            // Keyed by the signature string rather than the state object, because
            // two different PuzzleState instances can describe the same situation.
            // Memory is the real limit here, hence maxStates.
            var cost = new Dictionary<string, int>();
            var cameFrom = new Dictionary<string, (string prev, char action)>();
            string startSig = start.Signature();
            cost[startSig] = 0;
            cameFrom[startSig] = (null, '\0');
            var open = new MinHeap();
            long order = 0;
            open.Push(weight * h(start), order++, start, startSig);

            string actions = engine.Actions;
            while (open.Count > 0)
            {
                var (f, state, sig) = open.Pop();
                int g = cost[sig];
                // We never remove entries from the heap when a shorter way to a
                // situation turns up; we just push it again. The old entry is
                // still in there with a bigger f, and this line throws it away.
                if (f > g + weight * h(state)) continue;           // an old, longer entry of this situation
                if (engine.IsSolved(state, needMemory))
                {
                    result.solution = Rebuild(cameFrom, sig);
                    result.statesVisited = cost.Count;
                    return result;
                }
                foreach (char a in actions)
                {
                    var res = engine.Step(state, a);
                    if (res == null) continue;
                    int ng = g + 1;
                    int hn = h(res.state);
                    if (ng + hn >= below) continue;                 // cannot beat the solution we already have
                    string nsig = res.state.Signature();
                    if (cost.TryGetValue(nsig, out int old) && old <= ng) continue;
                    cost[nsig] = ng;
                    cameFrom[nsig] = (sig, a);
                    open.Push(ng + weight * hn, order++, res.state, nsig);
                }
                if (cost.Count >= maxStates)
                {
                    result.hitLimit = true;
                    result.statesVisited = cost.Count;
                    return result;
                }
            }
            result.statesVisited = cost.Count;
            return result; // explored everything: the level has no solution (or none shorter than 'below')
        }

        private static string Rebuild(Dictionary<string, (string prev, char action)> cameFrom, string sig)
        {
            var path = new StringBuilder();
            while (true)
            {
                var (prev, action) = cameFrom[sig];
                if (prev == null) break;
                path.Insert(0, action);
                sig = prev;
            }
            return path.ToString();
        }

        /// <summary>
        /// A small binary heap ordered by (priority, insertion order). Unity's .NET
        /// profile has no PriorityQueue, so we keep our own. Ties go to the entry
        /// added first, which makes the search behave like breadth-first search.
        /// </summary>
        private sealed class MinHeap
        {
            private readonly List<(int f, long order, PuzzleState state, string sig)> items =
                new List<(int, long, PuzzleState, string)>();

            public int Count => items.Count;

            public void Push(int f, long order, PuzzleState state, string sig)
            {
                items.Add((f, order, state, sig));
                int i = items.Count - 1;
                while (i > 0)
                {
                    int parent = (i - 1) / 2;
                    if (!Less(i, parent)) break;
                    Swap(i, parent);
                    i = parent;
                }
            }

            public (int f, PuzzleState state, string sig) Pop()
            {
                var top = items[0];
                int last = items.Count - 1;
                items[0] = items[last];
                items.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = 2 * i + 1, r = l + 1, m = i;
                    if (l < items.Count && Less(l, m)) m = l;
                    if (r < items.Count && Less(r, m)) m = r;
                    if (m == i) break;
                    Swap(i, m);
                    i = m;
                }
                return (top.f, top.state, top.sig);
            }

            private bool Less(int a, int b) =>
                items[a].f < items[b].f || (items[a].f == items[b].f && items[a].order < items[b].order);

            private void Swap(int a, int b)
            {
                var t = items[a];
                items[a] = items[b];
                items[b] = t;
            }
        }
    }
}
