using UnityEngine;

namespace Volleyball.Player
{
    // Efek blur saat kamera digeser. Komponen ini mati saat kamera diam supaya tidak makan performa,
    // dan dinyalakan otomatis oleh Drive() ketika ada gerakan kamera.
    [RequireComponent(typeof(Camera))]
    public class RotationBlur : MonoBehaviour
    {
        private const float Shutter = 0.9f;      // seberapa panjang blur relatif ke gerakan per frame
        private const float MaxLength = 0.09f;   // batas panjang blur (fraksi layar)
        private const float Smooth = 22f;
        private const float Threshold = 0.0012f;

        private Material material;
        private Vector2 current;
        private Camera cam;

        private void Awake()
        {
            cam = GetComponent<Camera>();

            var shader = Resources.Load<Shader>("Shaders/RotationBlur");
            if (shader != null && shader.isSupported)
            {
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            else
            {
                Debug.LogWarning("Shader RotationBlur tidak ditemukan/didukung, blur dimatikan.");
            }

            enabled = false;
        }

        // yawDeg: putaran kanan-kiri frame ini (derajat, kanan positif).
        // lookUpDeg: putaran atas-bawah frame ini (derajat, atas positif).
        public void Drive(float yawDeg, float lookUpDeg, float dt)
        {
            if (material == null || cam == null)
                return;

            float vFov = cam.fieldOfView;
            float hFov = 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(vFov * Mathf.Deg2Rad * 0.5f) * cam.aspect);

            var target = new Vector2(yawDeg / hFov, lookUpDeg / vFov) * Shutter;
            target = Vector2.ClampMagnitude(target, MaxLength);

            current = Vector2.Lerp(current, target, 1f - Mathf.Exp(-Smooth * dt));
            enabled = current.sqrMagnitude > Threshold * Threshold;
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null)
            {
                Graphics.Blit(source, destination);
                return;
            }

            material.SetVector("_BlurVec", new Vector4(current.x, current.y, 0f, 0f));
            Graphics.Blit(source, destination, material);
        }

        private void OnDestroy()
        {
            if (material != null)
                Destroy(material);
        }
    }
}
