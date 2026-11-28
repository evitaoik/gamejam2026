#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ShiftHappens.Puzzles;

// Photographs every puzzle room from straight above, one picture a chapter
// (Temp/floorprobe/chN.png, 80 pixels a cell, the grid filling the picture),
// and writes the colour in the middle of each cell to colors.txt. Used to
// check a room model against its grid and to pick outline colours that
// stand out on its floor. Persistent is loaded along for the game's lighting.
public static class RoomFromAbove
{
    [MenuItem("Shift Happens/Test/Photograph Rooms From Above")]
    private static void Probe()
    {
        string openBefore = EditorSceneManager.GetActiveScene().path;
        var sb = new StringBuilder();
        Directory.CreateDirectory("Temp/floorprobe");
        for (int i = 0; i <= 6; i++)
        {
            string path = $"Assets/Scenes/GameScenes/Chapter_0{i}.unity";
            EditorSceneManager.OpenScene("Assets/Scenes/Persistent.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            var view = Object.FindFirstObjectByType<RoomPuzzleView>(FindObjectsInactive.Include);
            if (view == null) { sb.AppendLine($"{i} no view"); continue; }
            const int px = 80, cols = 12, rows = 6;
            var go = new GameObject("probe cam");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            float cell = view.transform.lossyScale.x;
            Vector3 centre = view.GridToWorld((rows - 1) * 0.5f, (cols - 1) * 0.5f);
            go.transform.position = centre + Vector3.up * 40f;
            go.transform.rotation = Quaternion.LookRotation(Vector3.down, view.transform.TransformDirection(Vector3.forward));
            cam.orthographicSize = rows * cell * 0.5f;
            cam.aspect = (float)cols / rows;
            cam.cullingMask = ~0; cam.nearClipPlane = 0.1f; cam.farClipPlane = 80f;
            var rt = new RenderTexture(cols * px, rows * px, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes($"Temp/floorprobe/ch{i}.png", tex.EncodeToPNG());
            sb.Append($"{i}:");
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    Vector3 sp = cam.WorldToViewportPoint(view.GridToWorld(r, c));
                    int x = Mathf.Clamp((int)(sp.x * rt.width), 0, rt.width - 1);
                    int y = Mathf.Clamp((int)(sp.y * rt.height), 0, rt.height - 1);
                    var p = tex.GetPixel(x, y);
                    sb.Append($" {ColorUtility.ToHtmlStringRGB(p)}");
                }
                sb.Append(" |");
            }
            sb.AppendLine();
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(rt);
        }
        File.WriteAllText("Temp/floorprobe/colors.txt", sb.ToString());
        if (!string.IsNullOrEmpty(openBefore)) EditorSceneManager.OpenScene(openBefore, OpenSceneMode.Single);
        Debug.Log("Rooms photographed from above: Temp/floorprobe");
    }
}
#endif
