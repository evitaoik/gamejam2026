// -----------------------------------------------------------------------------
// LevelCatalog.cs
// The list of puzzles in play order, as a ScriptableObject asset.
//
// Create it with  Assets > Create > Shift Happens > Level Catalog,
// then drag the level files (L1 ... L6) into "levels" in the order of the
// game, and solutions.json into "solutions".
//
// The level files are imported as TextAssets by ShiftLevelImporter (Editor
// folder), which also checks them for mistakes. Parsing happens here, at
// runtime, the first time a level is requested.
// -----------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace ShiftHappens.Puzzles
{
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "Shift Happens/Level Catalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [Tooltip("The .shiftlevel files, in the order they are played.")]
        public List<TextAsset> levels = new List<TextAsset>();

        [Tooltip("solutions.json: { \"L1\": \"UUPPPP...\", ... }. Used for hints and the walkthrough.")]
        public TextAsset solutions;

        private readonly Dictionary<int, LevelData> parsed = new Dictionary<int, LevelData>();
        private Dictionary<string, string> solutionById;

        public int Count => levels.Count;

        /// <summary>Parsed level at a position in the play order. Throws LevelException if the file is broken.</summary>
        public LevelData Get(int index)
        {
            if (!parsed.TryGetValue(index, out LevelData data))
            {
                data = LevelParser.Parse(levels[index].text);
                parsed[index] = data; // parse once; LevelData is never modified after this
            }
            return data;
        }

        /// <summary>Position of a level id in the play order, or -1.</summary>
        public int IndexOf(string levelId)
        {
            for (int i = 0; i < levels.Count; i++)
                if (Get(i).id == levelId) return i;
            return -1;
        }

        /// <summary>The known solution of a level, or null.</summary>
        public string SolutionFor(string levelId)
        {
            if (solutionById == null)
                solutionById = solutions != null ? SolutionBook.Parse(solutions.text) : new Dictionary<string, string>();
            return solutionById.TryGetValue(levelId, out string s) ? s : null;
        }

        // ScriptableObjects can survive between play sessions in the Editor;
        // clear the caches so edited level files are read again.
        private void OnEnable()
        {
            parsed.Clear();
            solutionById = null;
        }
    }
}
