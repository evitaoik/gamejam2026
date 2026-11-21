// -----------------------------------------------------------------------------
// LevelToolsMenu.cs   (Editor only)
// Menu  "Shift Happens > Validate and Solve Levels"
//
// For every .shiftlevel file under Assets/Levels it:
//   1. checks the file (same checks as the importer),
//   2. runs the solver to find the shortest solution,
//   3. compares it with solutions.json (if the file exists).
// At the end it prints a ready-to-paste solutions.json to the Console, so a
// designer who changed a level can update the solutions in one copy-paste.
// -----------------------------------------------------------------------------
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ShiftHappens.Puzzles.EditorTools
{
    public static class LevelToolsMenu
    {
        private const string LevelsFolder = "Assets/Levels";
        private const string SolutionsPath = LevelsFolder + "/solutions.json";

        [MenuItem("Shift Happens/Validate and Solve Levels")]
        public static void ValidateAndSolve()
        {
            var known = File.Exists(SolutionsPath)
                ? SolutionBook.Parse(File.ReadAllText(SolutionsPath))
                : new Dictionary<string, string>();
            var found = new SortedDictionary<string, string>();
            int problems = 0;

            var paths = Directory.GetFiles(LevelsFolder, "*.shiftlevel", SearchOption.AllDirectories)
                                 .OrderBy(p => p).ToList();
            foreach (string path in paths)
            {
                LevelData level;
                try
                {
                    level = LevelParser.Parse(File.ReadAllText(path));
                }
                catch (LevelException e)
                {
                    Debug.LogError($"{path}: {e.Message}");
                    problems++;
                    continue;
                }

                var result = PuzzleSolver.Solve(new PuzzleEngine(level));
                if (result.solution == null)
                {
                    string why = result.hitLimit ? "search limit reached (room too open?)" : "NO SOLUTION";
                    Debug.LogError($"{level.id}: {why} after {result.statesVisited} states");
                    problems++;
                    continue;
                }
                found[level.id] = result.solution;
                if (!result.optimal)
                    Debug.LogWarning($"{level.id}: search limit reached, a shorter solution than {result.solution.Length} moves may exist");

                // Compare lengths, not the strings: a level often has several
                // equally short solutions and the solver may find a different one.
                // A different LENGTH means the level itself changed.
                if (known.TryGetValue(level.id, out string stored) && stored.Length != result.solution.Length)
                    Debug.LogWarning($"{level.id}: shortest solution is now {result.solution.Length} moves, solutions.json has {stored.Length}");
                Debug.Log($"{level.id} \"{level.name}\": {result.solution.Length} moves  {result.solution}  ({result.statesVisited} states)");
            }

            // Printed, not written: solutions.json is only replaced when a person
            // decides the new solutions are right.
            var sb = new StringBuilder("{\n");
            sb.Append(string.Join(",\n", found.Select(kv => $"  \"{kv.Key}\": \"{kv.Value}\"")));
            sb.Append("\n}");
            Debug.Log($"Suggested solutions.json:\n{sb}");
            Debug.Log(problems == 0 ? $"All {paths.Count} levels are valid and solvable." : $"{problems} level(s) have problems, see the errors above.");
        }
    }
}
