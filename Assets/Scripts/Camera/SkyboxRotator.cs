using UnityEngine;

// Continuously rotation of the skybox material
public class SkyboxRotator : MonoBehaviour
{
    public float degreesPerSecond = 1f;

    Material runtimeSkybox;
    Material originalSkybox;

    void OnEnable()
    {
        originalSkybox =RenderSettings.skybox;
        if (originalSkybox == null) return;

        runtimeSkybox = new Material(originalSkybox);
        RenderSettings.skybox = runtimeSkybox;
    }

    void Update()
    {
        if (runtimeSkybox == null || !runtimeSkybox.HasProperty("_Rotation")) return;

        float rotation = Mathf.Repeat(Time.time * degreesPerSecond, 360f);
        runtimeSkybox.SetFloat("_Rotation", rotation);
    }

    void OnDisable()
    {
        if (originalSkybox != null)RenderSettings.skybox = originalSkybox;
        if (runtimeSkybox != null) Destroy(runtimeSkybox);
    }
}
