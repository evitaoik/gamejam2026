// -----------------------------------------------------------------------------
// PuzzleLevelSwitcher.cs
// Prototype helper only. Lets us jump between the levels of the catalog while
// testing, and writes the current level and the keys in the corner of the
// screen. Not meant for the final game; the Chapter decides the level there.
//
// Keys:  PageDown / N  next level  ·  PageUp / B  previous level
//        0 ... 6       jump straight to that position in the catalog
// -----------------------------------------------------------------------------
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ShiftHappens.Puzzles
{
    [RequireComponent(typeof(PuzzleController))]
    public sealed class PuzzleLevelSwitcher : MonoBehaviour
    {
        // Its own reference to the catalog only to know how many levels there
        // are; PuzzleController does the actual loading. The scene builder
        // fills both fields with the same asset.
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private int startIndex;
        [SerializeField] private bool showHelp = true;

        private PuzzleController controller;
        private int index;
        private string status = "";

        private void Awake()
        {
            controller = GetComponent<PuzzleController>();
            controller.Solved += OnSolved;
            index = startIndex;
        }

        // Unsubscribe, or the controller would keep a reference to a destroyed
        // switcher and call into it after it is gone.
        private void OnDestroy()
        {
            if (controller != null) controller.Solved -= OnSolved;
        }

        private void OnSolved(string levelId, bool memory)
        {
            status = memory ? $"{levelId} solved, memory found" : $"{levelId} solved";
        }

        private void Update()
        {
            if (catalog == null || catalog.Count == 0) return;

            int target = index;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.pageDownKey.wasPressedThisFrame || kb.nKey.wasPressedThisFrame) target = index + 1;
            if (kb.pageUpKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame) target = index - 1;
            Key[] digits = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
                             Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
            for (int i = 0; i < digits.Length; i++)
                if (kb[digits[i]].wasPressedThisFrame) target = i;
#else
            if (Input.GetKeyDown(KeyCode.PageDown) || Input.GetKeyDown(KeyCode.N)) target = index + 1;
            if (Input.GetKeyDown(KeyCode.PageUp) || Input.GetKeyDown(KeyCode.B)) target = index - 1;
            for (int i = 0; i <= 9; i++)
                if (Input.GetKeyDown(KeyCode.Alpha0 + i)) target = i;
#endif
            // Out-of-range digits (e.g. 9 with only 7 levels) are ignored rather
            // than clamped, so a stray key press does nothing surprising.
            if (target == index || target < 0 || target >= catalog.Count) return;

            index = target;
            status = "";
            controller.Load(index);
        }

        // OnGUI (IMGUI) instead of a Canvas: no scene setup, nothing to wire,
        // and it is debug text that will be deleted anyway.
        private void OnGUI()
        {
            if (!showHelp || controller == null || controller.Level == null) return;

            var level = controller.Level;
            string text =
                $"{level.id}  {level.name}   ({index + 1}/{catalog.Count})\n" +
                "Arrows/WASD move   Space/E press   Q wait   Z undo   R restart   H hint\n" +
                "N/B or PageDown/PageUp change level   0-6 jump to level";
            if (status.Length > 0) text += "\n" + status;

            GUI.Box(new Rect(10, 10, 560, status.Length > 0 ? 84 : 66), GUIContent.none);
            GUI.Label(new Rect(18, 14, 550, 80), text);
        }
    }
}
