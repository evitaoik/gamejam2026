
using UnityEngine;

public class LightingTrigger : MonoBehaviour
{
    private LightingTransition lightingManager;

    void Start()
    {
        lightingManager = FindFirstObjectByType<LightingTransition>();
    }

    [Header("Skybox Settings")]
    public Color skyboxTint = Color.white;
    [Range(0f, 8f)]
    public float skyboxExposure = 0.6f;

    [Header("Target Lighting")]
    public Color light1Color = Color.white;
    public Color light2Color = Color.white;

    public float light1Intensity = 1f;
    public float light2Intensity = 1f;

    public Color colorFilter = Color.white;

    [Header("Transition")]
    public float transitionDuration = 5f;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (lightingManager == null)
        {
            Debug.LogError("LightingTransition manager not found!", this);
            return;
        }

        lightingManager.ChangeLighting(
            light1Color,
            light2Color,
            light1Intensity,
            light2Intensity,
            colorFilter,
            transitionDuration,
            skyboxTint,
            skyboxExposure
        );
    }
}
