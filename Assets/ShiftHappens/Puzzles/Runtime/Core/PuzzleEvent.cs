// -----------------------------------------------------------------------------
// PuzzleEvent.cs
// What happened during one step, in the order it happened.
//
// The engine reports events; it never plays sounds or animations itself.
// The View reads the list after each step and decides what to show:
// slide the objects of a shifted line, play the pick-up animation, open the
// door, and so on. Because events are plain data, the rules can be tested
// without any graphics, and the View can be changed without touching the rules.
// -----------------------------------------------------------------------------
namespace ShiftHappens.Puzzles
{
    public enum PuzzleEventType
    {
        Shift,       // a line was rotated by a switch           (id = line id)
        Responder,   // the colleague's line answered (Office)
        Workers,     // the workers pushed their line (Gallery)
        Skipped,     // an automatic shift was blocked and skipped (id = line id)
        Collect,     // she picked something up                  (id = object id)
        EventShift,  // a shift caused by picking something up   (id = line id)
        Spawn,       // a hidden object appeared                 (id = object id)
        Stroke,      // a brush stroke (Home)
        Mat,         // a follower went to its mat               (id = object id)
        DoorOpen,    // the door opened / the brush tiles faded
        Pickup,      // she picked up a painting to carry it (Gallery) (id = painting id)
        Hang,        // she hung the carried painting in a frame (above her, or on any side with "hang_adjacent") (id = painting id)
        TakeDown,    // she took a painting back down from a frame (id = painting id)
        Wait,        // she waited one turn (rooms with workers)
        Drop,        // she put the carried painting down on the floor under her (rule "drop") (id = painting id)
    }

    public readonly struct PuzzleEvent
    {
        public readonly PuzzleEventType type;
        public readonly string id; // line or object id, or null

        public PuzzleEvent(PuzzleEventType type, string id = null)
        {
            this.type = type;
            this.id = id;
        }

        // These strings match the event names of the Python rules (level editor 2).
        // The two engines were compared by diffing these traces, so do not
        // rename them casually.
        /// <summary>Short text such as "shift:R3" or "collect:plans". Handy for logs and tests.</summary>
        public override string ToString()
        {
            switch (type)
            {
                case PuzzleEventType.Shift: return "shift:" + id;
                case PuzzleEventType.Responder: return "responder";
                case PuzzleEventType.Workers: return "workers";
                case PuzzleEventType.Skipped: return "skipped:" + id;
                case PuzzleEventType.Collect: return "collect:" + id;
                case PuzzleEventType.EventShift: return "event_shift:" + id;
                case PuzzleEventType.Spawn: return "spawn:" + id;
                case PuzzleEventType.Stroke: return "stroke";
                case PuzzleEventType.Mat: return "mat:" + id;
                case PuzzleEventType.DoorOpen: return "door_open";
                case PuzzleEventType.Pickup: return "pickup:" + id;
                case PuzzleEventType.Hang: return "hang:" + id;
                case PuzzleEventType.TakeDown: return "take:" + id;
                case PuzzleEventType.Wait: return "wait";
                case PuzzleEventType.Drop: return "drop:" + id;
                default: return type.ToString();
            }
        }
    }
}
