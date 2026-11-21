// -----------------------------------------------------------------------------
// RoomAlignmentProbe.cs   (Editor only)
// Menu "Shift Happens > Write Room Alignment Report". Also runs once by itself
// after every compile while a scene with a room ("... Room" object with a Puzzle child) is open.
// Writes the real, imported positions and sizes of the room model's parts and
// of a few grid cells to  Logs/puzzle_alignment.txt  (project folder), so the
// grid can be fitted to the model from numbers instead of by eye.
// -----------------------------------------------------------------------------
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ShiftHappens.Puzzles.EditorTools
{
    [InitializeOnLoad]
    public static class RoomAlignmentProbe
    {
        static RoomAlignmentProbe()
        {
            EditorApplication.delayCall += () => Write(false);
        }

        [MenuItem("Shift Happens/Write Room Alignment Report")]
        public static void WriteFromMenu() => Write(true);

        private static void Write(bool fromMenu)
        {
            GameObject room = null;
            foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name.Contains("Room") && go.transform.Find("Puzzle") != null) { room = go; break; }
            if (room == null)
            {
                if (fromMenu) Debug.LogWarning("No room object (with a 'Puzzle' child) in the open scene.");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"room pos={V(room.transform.position)} rot={V(room.transform.eulerAngles)} scale={V(room.transform.lossyScale)}");
            foreach (Transform t in room.GetComponentsInChildren<Transform>(true))
            {
                if (t == room.transform) continue;
                var r = t.GetComponent<Renderer>();
                string b = r != null ? $" bounds min={V(r.bounds.min)} max={V(r.bounds.max)}" : "";
                sb.AppendLine($"{Path(t, room.transform)} pos={V(t.position)} rot={V(t.eulerAngles)} lossy={V(t.lossyScale)}{b}");
            }

            var puzzle = room.transform.Find("Puzzle");
            if (puzzle != null)
            {
                sb.AppendLine("--- grid cells (world centre)");
                foreach (var rc in new[] { (0, 0), (0, 5), (0, 10), (0, 11), (1, 3), (3, 11), (5, 0), (5, 11) })
                    sb.AppendLine($"cell {rc} = {V(puzzle.TransformPoint(new Vector3(rc.Item2, 0f, -rc.Item1)))}");
            }

            string path = System.IO.Path.Combine(Directory.GetCurrentDirectory(), "Logs", "puzzle_alignment.txt");
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            File.WriteAllText(path, sb.ToString());
            if (fromMenu) Debug.Log($"Room alignment report written: {path}");
        }

        private static string V(Vector3 v) => $"({v.x:0.00}, {v.y:0.00}, {v.z:0.00})";

        private static string Path(Transform t, Transform root)
        {
            string p = t.name;
            for (var x = t.parent; x != null && x != root; x = x.parent) p = x.name + "/" + p;
            return p;
        }
    }
}
