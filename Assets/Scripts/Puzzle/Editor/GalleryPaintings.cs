#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/*
 * Shift Happens > Hang Gallery Paintings In Chapter 5
 *
 * The gallery's room model has four empty frames on its walls. The artists
 * delivered what hangs in them as four separate files, each a flat picture
 * with its own baked texture, exported in the room's own coordinates. This
 * puts them into Chapter_05 next to the room model, with the same position,
 * turn and scale, so each lands in its frame, and gives each a material
 * with its texture. Running it again replaces what it made before.
 */
public static class GalleryPaintings
{
    private const string Scene = "Assets/Scenes/GameScenes/Chapter_05.unity";
    private const string Room = "Assets/Art/Levels/level5.fbx";
    private const string Folder = "Assets/Art/Levels/Level5 Paintings";
    private const string HolderName = "Gallery paintings";

    [MenuItem("Shift Happens/Hang Gallery Paintings In Chapter 5")]
    private static void Hang()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != Scene) scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);

        Transform room = null;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) &&
                    AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject)) == Room)
                    room = t;
        if (room == null)
        {
            Debug.LogError("Gallery paintings: Chapter_05 has no level5 room model.");
            return;
        }

        var old = room.parent != null ? room.parent.Find(HolderName) : null;
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var holder = new GameObject(HolderName).transform;
        holder.SetParent(room.parent, false);
        holder.localPosition = room.localPosition;
        holder.localRotation = room.localRotation;
        holder.localScale = room.localScale;

        Directory.CreateDirectory($"{Folder}/Materials");
        for (int i = 1; i <= 4; i++)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/lvl5_pinakas{i}.fbx");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/pinakas{i}_bake.png");
            if (model == null || texture == null)
            {
                Debug.LogWarning($"Gallery paintings: painting {i} or its texture is missing in {Folder}.");
                continue;
            }

            string materialPath = $"{Folder}/Materials/pinakas{i}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0f);
            // A flat picture: seen from both sides, whichever way its face was exported.
            material.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(material);

            var painting = (GameObject)PrefabUtility.InstantiatePrefab(model, holder);
            foreach (var r in painting.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Gallery paintings: four paintings hung in Chapter_05.");
    }
}
#endif
