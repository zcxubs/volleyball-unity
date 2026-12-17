using UnityEngine;
using UnityEngine.Rendering;

namespace Volleyball.Court
{
    // Setting kualitas grafis di runtime: anti-aliasing, bayangan lembut, cahaya, ambient.
    public static class GraphicsSetup
    {
        public static void Apply()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 4;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.shadowDistance = 45f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.pixelLightCount = 2;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.52f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.27f, 0.24f);
            RenderSettings.reflectionIntensity = 0.6f;
            RenderSettings.fog = false;

            SetupSun();
        }

        private static void SetupSun()
        {
            Light sun = null;
            foreach (var l in Object.FindObjectsOfType<Light>())
            {
                if (l.type == LightType.Directional)
                {
                    sun = l;
                    break;
                }
            }

            if (sun == null)
                sun = new GameObject("Directional Light").AddComponent<Light>();

            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            sun.color = new Color(1f, 0.96f, 0.90f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.4f;
        }
    }
}
