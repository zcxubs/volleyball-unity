using UnityEngine;
using UnityEngine.Rendering;

namespace Volleyball.Court
{
    // Dipanggil otomatis saat game mulai, jadi scene kosong pun langsung berisi lapangan.
    public static class CourtBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (Object.FindObjectOfType<CourtBuilder>() != null)
                return;

            new GameObject("VolleyballCourt").AddComponent<CourtBuilder>();

            SetupCamera();
            SetupLight();
        }

        private static void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(86, 98, 122, 255);
            CourtBuilder.ApplyCameraPreset(cam, CourtCameraPreset.BehindBaseline);
        }

        private static void SetupLight()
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
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.62f);
        }
    }
}
