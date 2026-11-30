
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;

public class LightingTransition : MonoBehaviour
{
    [Header("Lights")]
    public Light light1;
    public Light light2;

    [Header("Global Volume")]
    public Volume globalVolume;

    private ColorAdjustments colorAdjustments;
    private Coroutine transitionRoutine;

    [Header("Skybox")]
    private Material skyboxMaterial;
    private const string skyboxTintProperty = "_Tint";
    private const string skyboxExposureProperty = "_Exposure";

    void Awake()
    {
        // Find Color Adjustments
        if (globalVolume != null && globalVolume.profile != null)
        {
            if (!globalVolume.profile.TryGet(out colorAdjustments))
            {
                Debug.LogWarning(
                    "Color Adjustments missing from Volume Profile!", this
                );
            }
        }
        else
        {
            Debug.LogWarning("Global Volume or Profile is missing!", this);
        }

        // Check lights
        if (light1 == null)
            Debug.LogError("Light 1 is missing!", this);

        if (light2 == null)
            Debug.LogError("Light 2 is missing!", this);

        // Create runtime copy of skybox material
        if (RenderSettings.skybox != null)
        {
            skyboxMaterial = new Material(RenderSettings.skybox);
            RenderSettings.skybox = skyboxMaterial;

            if (!skyboxMaterial.HasProperty(skyboxTintProperty))
                Debug.LogWarning("Skybox has no _Tint property!", this);

            if (!skyboxMaterial.HasProperty(skyboxExposureProperty))
                Debug.LogWarning("Skybox has no _Exposure property!", this);
        }
        else
        {
            Debug.LogWarning("No Skybox Material assigned!", this);
        }
    }

    public void ChangeLighting(
        Color color1,
        Color color2,
        float intensity1,
        float intensity2,
        Color filter,
        float duration,
        Color skyboxTint,
        float skyboxExposure)
    {
        if (transitionRoutine != null)
            StopCoroutine(transitionRoutine);

        transitionRoutine = StartCoroutine(
            Transition(
                color1,
                color2,
                intensity1,
                intensity2,
                filter,
                duration,
                skyboxTint,
                skyboxExposure
            )
        );
    }

    IEnumerator Transition(
        Color color1,
        Color color2,
        float intensity1,
        float intensity2,
        Color filter,
        float duration,
        Color skyboxTint,
        float skyboxExposure)
    {
        if (light1 == null || light2 == null)
        {
            Debug.LogError("Lights are not assigned!", this);
            yield break;
        }

        // Starting light values
        Color startColor1 = light1.color;
        Color startColor2 = light2.color;

        float startIntensity1 = light1.intensity;
        float startIntensity2 = light2.intensity;

        // Starting color filter
        Color startFilter = Color.white;

        if (colorAdjustments != null)
            startFilter = colorAdjustments.colorFilter.value;

        // Starting skybox values
        Color startSkyboxTint = Color.white;
        float startSkyboxExposure = 1f;

        if (skyboxMaterial != null)
        {
            if (skyboxMaterial.HasProperty(skyboxTintProperty))
                startSkyboxTint = skyboxMaterial.GetColor(skyboxTintProperty);

            if (skyboxMaterial.HasProperty(skyboxExposureProperty))
                startSkyboxExposure = skyboxMaterial.GetFloat(skyboxExposureProperty);
        }

        if (duration <= 0f)
            duration = 0.001f;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);

            // Lights
            light1.color = Color.Lerp(startColor1, color1, t);
            light2.color = Color.Lerp(startColor2, color2, t);

            light1.intensity = Mathf.Lerp(startIntensity1, intensity1, t);
            light2.intensity = Mathf.Lerp(startIntensity2, intensity2, t);

            // Color filter only (NO post exposure)
            if (colorAdjustments != null)
            {
                colorAdjustments.colorFilter.value =
                    Color.Lerp(startFilter, filter, t);
            }

            // Skybox tint
            if (skyboxMaterial != null)
            {
                if (skyboxMaterial.HasProperty(skyboxTintProperty))
                {
                    skyboxMaterial.SetColor(
                        skyboxTintProperty,
                        Color.Lerp(startSkyboxTint, skyboxTint, t)
                    );
                }

                // Skybox exposure ONLY
                if (skyboxMaterial.HasProperty(skyboxExposureProperty))
                {
                    skyboxMaterial.SetFloat(
                        skyboxExposureProperty,
                        Mathf.Lerp(startSkyboxExposure, skyboxExposure, t)
                    );
                }
            }

            yield return null;
        }

        // Final values
        light1.color = color1;
        light2.color = color2;

        light1.intensity = intensity1;
        light2.intensity = intensity2;

        if (colorAdjustments != null)
            colorAdjustments.colorFilter.value = filter;

        if (skyboxMaterial != null)
        {
            if (skyboxMaterial.HasProperty(skyboxTintProperty))
                skyboxMaterial.SetColor(skyboxTintProperty, skyboxTint);

            if (skyboxMaterial.HasProperty(skyboxExposureProperty))
                skyboxMaterial.SetFloat(skyboxExposureProperty, skyboxExposure);
        }

        transitionRoutine = null;
    }
}
