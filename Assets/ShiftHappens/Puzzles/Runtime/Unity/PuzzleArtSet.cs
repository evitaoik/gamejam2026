// -----------------------------------------------------------------------------
// PuzzleArtSet.cs
// Which model the room view shows for each puzzle object.
//
// Create it with  Assets > Create > Shift Happens > Puzzle Art Set  (or let the
// menu  Shift Happens > Create or Update Puzzle Art Set  fill it with the
// models that already exist under Assets/Art).
//
// One entry = one key + one model. The key is matched against an object in
// this order, first hit wins:
//     1. the object's id      ("sketchbook")   one specific object of one level
//     2. the object's look    ("Boss")         the team's own type, set in the level file
//     3. the object's kind    ("easel")        every object of that kind
// An object with no matching entry (or an entry with an empty model) is drawn
// as a coloured cube, exactly like DebugGridView does, so a room is playable
// while its art is still being made. Adding a model later needs no code.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftHappens.Puzzles
{
    [CreateAssetMenu(fileName = "PuzzleArtSet", menuName = "Shift Happens/Puzzle Art Set")]
    public sealed class PuzzleArtSet : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("Object id, look or kind (checked in that order).")]
            public string key;
            [Tooltip("Model or prefab. Leave empty to keep the coloured cube.")]
            public GameObject model;
            [Tooltip("Widest side of the model on the floor, in cells. The model is scaled to fit.")]
            [Range(0.2f, 1f)] public float footprint = 0.8f;
            [Tooltip("Tallest the model may be, in cells. 0 = no limit.")]
            public float maxHeight = 0f;
            [Tooltip("Extra turn around the vertical axis, in degrees.")]
            public float yaw = 0f;
        }

        public List<Entry> entries = new List<Entry>();

        /// <summary>The entry for an object, or null when it should stay a cube.</summary>
        public Entry Find(ObjectDef o)
        {
            return ByKey(o.id) ?? ByKey(o.look) ?? ByKey(o.kind);
        }

        // A linear search is fine: a set has a dozen entries and this runs only
        // while a room is being built.
        private Entry ByKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            foreach (var e in entries)
                if (e.model != null && string.Equals(e.key, key, StringComparison.OrdinalIgnoreCase))
                    return e;
            return null;
        }
    }
}
