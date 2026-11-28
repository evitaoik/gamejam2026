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
//
// A model may come with clips (the seated NPCs do). Idle loops while the
// object stands still. Lean Left / Lean Right are the body tilting to its own
// left or right; when a line slides the object one way, the body leans the
// other way, as it would on a chair that is suddenly pulled. The setup menu
// fills these from the model's file by name ("idle", "left", "right"); they
// can also be set by hand. A model with a Walk clip is a follower that moves
// on its own feet: it loops Walk from cell to cell, keeps facing Felicity and
// plays Done (lying down) when it reaches its place.
//
// A few keys are not puzzle objects but things the room view looks up by name:
//     <kind>_covered   the draped version of a kind ("lamp_covered")
//     sheet            the artists' dust sheet, laid over anything else covered
//     dust             a particle system that puffs as its parent moves
//     felicity         her turn clips: Lean Left / Lean Right = a quarter turn
//                      to her left / right, Done = turning right round
//     switch_off/_on, door_*, <frame id>_full   see RoomPuzzleView
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace ShiftHappens.Puzzles
{
    [CreateAssetMenu(fileName = "PuzzleArtSet", menuName = "Shift Happens/Puzzle Art Set")]
    public sealed class PuzzleArtSet : ScriptableObject
    {
        // One model and how to stand it on a cell.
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
            [Tooltip("Keep the size the model was imported at instead of fitting it to the cell. " +
                     "For characters made to the same scale as Felicity, so they stand next to her " +
                     "in proportion. Footprint and Max Height are then ignored.")]
            public bool keepImportedSize = false;
            [Tooltip("Float, bob, turn and glow like a memory does (settings under Memories on the " +
                     "room view). For other things the player has to find, such as the sketchbook " +
                     "that opens the door in L1. Memories do this anyway.")]
            public bool floatLikeMemory = false;
            [Tooltip("Optional. Loops while the object stands still.")]
            public AnimationClip idle;
            [Tooltip("Optional. The body leaning to its own left. Played once when a line moves " +
                     "the object to its right: the body lags behind the chair.")]
            [FormerlySerializedAs("moveLeft")]
            public AnimationClip leanLeft;
            [Tooltip("Optional. The body leaning to its own right. Played once when a line moves " +
                     "the object to its left.")]
            [FormerlySerializedAs("moveRight")]
            public AnimationClip leanRight;
            [Tooltip("Optional. Played once and held at its last frame, e.g. the door guard " +
                     "letting her through when the exit opens.")]
            public AnimationClip done;
            [Tooltip("Optional. Loops while the object moves from one cell to the next, e.g. the cat " +
                     "that follows her. An object with a walk keeps turning to face Felicity, and " +
                     "plays Done (lying down) when it reaches its place.")]
            public AnimationClip walk;

            public bool HasClips => idle != null || leanLeft != null || leanRight != null || done != null || walk != null;
        }

        public List<Entry> entries = new List<Entry>();

        /// <summary>The entry with this key, for things that are not puzzle objects (the door guard).</summary>
        public Entry FindByKey(string key) => ByKey(key);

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
