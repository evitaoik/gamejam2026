// -----------------------------------------------------------------------------
// ShiftLevelImporter.cs   (Editor only)
// Teaches Unity the ".shiftlevel" file type.
//
// Unity calls OnImportAsset every time a .shiftlevel file is added or changed.
// We import it as a normal TextAsset (so LevelCatalog can reference it) and,
// at the same moment, run the level checks. A broken level shows a red error
// in the Console right away, with the level id, the problem and the cell,
// long before anyone presses Play.
//
// Why our own extension and not ".json"?  A ScriptedImporter cannot take over
// an extension Unity already handles, and .json is already a TextAsset.
// Increase the version number in the attribute when you change this code, so
// Unity re-imports every level.
// -----------------------------------------------------------------------------
using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace ShiftHappens.Puzzles.EditorTools
{
    [ScriptedImporter(1, "shiftlevel")]
    public sealed class ShiftLevelImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            string text = File.ReadAllText(ctx.assetPath);
            var asset = new TextAsset(text);
            ctx.AddObjectToAsset("level", asset);
            ctx.SetMainObject(asset);

            try
            {
                LevelParser.Parse(text); // only to validate; the catalog parses again at runtime
            }
            catch (LevelException e)
            {
                ctx.LogImportError($"{ctx.assetPath}: {e.Message}");
            }
        }
    }
}
