// -----------------------------------------------------------------------------
// SolutionBook.cs
// Reads solutions.json:  { "L1": "UUPPPPURRR...", "L2": "LPRRRR...", ... }
// Used by hints, by the walkthrough screen and by the automatic tests.
// -----------------------------------------------------------------------------
using System.Collections.Generic;

namespace ShiftHappens.Puzzles
{
    public static class SolutionBook
    {
        public static Dictionary<string, string> Parse(string json)
        {
            var result = new Dictionary<string, string>();
            if (!(MiniJson.Parse(json) is Dictionary<string, object> root))
                throw new System.FormatException("solutions.json must be one object { \"L1\": \"...\" }");
            // A non-string value (null, a number...) becomes "" rather than an
            // error: a level with no known solution should still load and play,
            // it just has no hints.
            foreach (var kv in root)
                result[kv.Key] = kv.Value as string ?? "";
            return result;
        }
    }
}
