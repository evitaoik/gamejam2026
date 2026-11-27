# Shift Happens – puzzle code for Unity

The complete puzzle rules of Shift Happens in C#, ready to drop into Unity,
plus the 6 levels, their solutions, a temporary cube view to play them from
day one, Editor tools and automatic tests.

## What was verified (and what was not)

* **The rules are verified.** The C# engine was compared step by step with
  the reference rules on 4,800 random play-throughs (over 404,000 steps):
  the accepted moves, the events and the full state after every step are
  identical. All 14 tests pass, including "every level is solved by its
  solution" and "no level has a shorter solution".
* **The Unity-side scripts compile** against stand-ins for the Unity API
  (with both the new Input System and the old Input Manager), but they have
  **not been run inside the Unity Editor**. If something small fails there
  (an API difference, the asmdef setup), it will be in `Runtime/Unity`,
  `Editor` or the `.asmdef` files, never in the rules.
* Requires **Unity 2021.3 or newer** (C# 9, `UnityEditor.AssetImporters`).

## Install

1. Copy the folder `ShiftHappensPuzzles` into your project, e.g. to
   `Assets/ShiftHappens/Puzzles/`.
2. Copy the level files to **`Assets/Levels/`** (the `.shiftlevel` files and
   `solutions.json`). The tests and the Editor menu look there.
3. Using the new Input System? Nothing to do. Not using it? Open
   `Runtime/Unity/ShiftHappens.Puzzles.asmdef` and remove the
   `Unity.InputSystem` reference if Unity complains about it.
4. `Assets > Create > Shift Happens > Level Catalog`. Drag the 6 levels into
   **Levels** in play order (L1 ... L6) and `solutions.json`
   into **Solutions**.

## Play a level right away

1. New scene. Create an empty GameObject `Puzzle`.
2. Add **PuzzleController** and **DebugGridView** to it.
3. In PuzzleController: Catalog = your catalog, Level Index = 0..5,
   View = the DebugGridView component.
4. Place the camera above and in front of the grid, looking at about
   (5.5, 0, -2.5). Press Play.

Keys: arrows/WASD move · Space/Enter/E switch, hang/take a painting, or put it down/pick it up ·
Q wait · Z/Backspace undo · R restart · H hint (written to the Console).

## Check the levels and run the tests

* Menu **Shift Happens > Validate and Solve Levels**: checks every level,
  finds the shortest solution, and prints a ready-to-paste `solutions.json`.
* A broken `.shiftlevel` file shows a red error in the Console as soon as it
  is saved (ShiftLevelImporter), with the level id, the problem and the cell.
* **Window > General > Test Runner > EditMode > Run All**. `SolutionTests`
  replays every solution; `RuleTests` tests each rule on a tiny room.

## Files

| Folder | What | Unity code? |
|---|---|---|
| `Runtime/Core` | The rules (`PuzzleEngine`), state, level parser, solver, session (undo/hints), view interface | No, pure C# (asmdef has `noEngineReferences`) |
| `Runtime/Unity` | `LevelCatalog`, `PuzzleController`, `DebugGridView` | Yes |
| `Editor` | `.shiftlevel` importer, validate/solve menu | Editor only |
| `Tests/EditMode` | `SolutionTests`, `RuleTests` | Unity Test Framework |

## Where to start reading

1. `PuzzleEngine.cs` – the header comment explains the order of operations,
   then `Step()` reads top to bottom.
2. `PuzzleSession.cs` – how undo and hints work.
3. `IPuzzleView.cs` – the only thing the art/scene team has to implement to
   replace the cube view with the real room.

## Rules added for the final levels (November 2026)

The same rules as `shiftpuzzle/rules.py` of level editor 2 (Python). The two engines were compared
step by step on 2,800 random games of the final levels (about 392,000 steps): zero differences.

* **Double switch** (`"line2"` in a switch): one press moves two rows, or two columns, together and in
  the same direction. All or nothing: if either line is blocked, the press is rejected. Used by L3 and L5.
* **`"hang_adjacent": true`** (needs `carry`): the frame may be above, below, left or right of her, not
  only above. With several frames next to her, the first one where the press can do something is used,
  in the order above, below, left, right. Used by L5.
* **`"drop": true`** (needs `carry`): pressing on a free floor cell (`.`) puts the carried painting down
  under her (event `Drop`), pressing there again picks it up (event `Pickup`). Not on switches, doors,
  brushes or stairs, and not while followers trail behind her. A dropped painting moves with its line.
  On a switch the press still presses the switch; next to a frame it still hangs. Used by L5.
* **`"deliver_by_hand": true`** (Living Room): a follower goes onto its mat only when the trail itself
  brings it onto an unused brush tile right next to that mat; it then takes the one step onto the mat.
  Without the rule the last follower jumps to its mat as soon as she steps on any brush. Used by L3.
  Unity only for now, like `pick_adjacent`.
* **`"pick_adjacent": true`** (needs `carry`): with empty hands, pressing picks up a painting lying on a
  cell next to her (above, below, left, right, tried in that order), so she need not walk onto it. Comes
  after hanging and `drop`. Walking onto a painting still picks it up. Used by L5. Unity only for now:
  the Python editor does not know this rule yet.
* **Solver**: A* instead of plain breadth-first search (same shortest lengths, far fewer states). For the
  Gallery it first finds a quick solution and then a shorter one; if the limit is reached first,
  `Result.optimal` is false.

## Custom object types (`look`)

An object in a `.shiftlevel` file may carry `"look": "Boss"`. It is the name of a team made type
from the level editor (`rules/level editor`, saved in `object_types.json`). The view can use it to
pick a model or sprite; the rules never read it, the behaviour always comes from `kind`.
