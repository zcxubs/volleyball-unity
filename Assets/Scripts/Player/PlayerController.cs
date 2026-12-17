using UnityEngine;

namespace Volleyball.Player
{
    // Pemain first person: gerak dengan analog, lari kalau analog mentok penuh ke depan,
    // jalan kaki kalau setengah, getaran kamera saat jalan/lari, lompat, dan blur saat kamera digeser.
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public const float EyeHeight = 1.65f;

        private const float WalkSpeed = 1.9f;
        private const float RunSpeed = 5.4f;
        private const float Acceleration = 16f;
        private const float AirAcceleration = 5f;
        private const float Gravity = -22f;
        private const float JumpHeight = 0.9f;

        private const float DeadZone = 0.12f;
        private const float WalkMaxStick = 0.90f;   // di atas ini jalan kaki sudah mentok
        private const float RunEnterStick = 0.95f;  // analog harus mentok sampai sini untuk lari
        private const float RunExitStick = 0.85f;

        private const float LookDegreesPerScreenHeight = 130f;
        private const float MaxPitch = 80f;

        private const float BaseFov = 72f;
        private const float RunFov = 82f;

        private MobileInput controls;
        private Camera cam;
        private RotationBlur blur;
        private CharacterController cc;

        private float yaw;
        private float pitch;
        private float verticalVelocity;
        private Vector3 planarVelocity;
        private bool running;
        private bool wasGrounded = true;
        private float coyoteTimer;
        private float jumpBuffer;

        private float bobPhase;
        private float bobAmount;
        private float runBlend;
        private float landDip;
        private float horizontalSpeed;

        public void Init(MobileInput input, Camera camera, RotationBlur rotationBlur)
        {
            controls = input;
            cam = camera;
            blur = rotationBlur;
        }

        private void Start()
        {
            cc = GetComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.03f;
            cc.minMoveDistance = 0f;

            yaw = transform.eulerAngles.y;
        }

        private void Update()
        {
            if (controls == null || cam == null || cc == null)
                return;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f)
                return;

            UpdateLook(dt);
            UpdateMovement(dt);
            UpdateCameraFeel(dt);
        }

        // ---------- Kamera putar ----------

        private void UpdateLook(float dt)
        {
            Vector2 look = controls.LookDelta;
            float scale = LookDegreesPerScreenHeight / Mathf.Max(1f, Screen.height);

            float yawDelta = look.x * scale;
            float oldPitch = pitch;
            pitch = Mathf.Clamp(pitch - look.y * scale, -MaxPitch, MaxPitch);
            float lookUpDelta = -(pitch - oldPitch);   // pitch negatif = melihat ke atas

            yaw += yawDelta;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (blur != null)
                blur.Drive(yawDelta, lookUpDelta, dt);
        }

        // ---------- Gerak ----------

        private void UpdateMovement(float dt)
        {
            Vector2 stick = controls.Move;
            float m = stick.magnitude;

            // Lari hanya kalau analog mentok penuh dan mengarah ke depan.
            float forwardFraction = m > 0.001f ? stick.y / m : 0f;
            if (!running && m >= RunEnterStick && forwardFraction >= 0.5f)
                running = true;
            else if (running && (m < RunExitStick || forwardFraction < 0.3f))
                running = false;

            Vector3 desired = Vector3.zero;
            if (m > DeadZone)
            {
                float targetSpeed = running
                    ? RunSpeed
                    : WalkSpeed * Mathf.Clamp01((m - DeadZone) / (WalkMaxStick - DeadZone));

                Vector3 dir = transform.right * (stick.x / m) + transform.forward * (stick.y / m);
                desired = dir.normalized * targetSpeed;
            }

            bool grounded = cc.isGrounded;
            float accel = grounded ? Acceleration : AirAcceleration;
            planarVelocity = Vector3.MoveTowards(planarVelocity, desired, accel * dt);

            // Lompat dengan sedikit toleransi (buffer dan coyote time).
            if (grounded)
                coyoteTimer = 0.1f;
            else
                coyoteTimer -= dt;

            if (controls.JumpPressed)
                jumpBuffer = 0.12f;
            else
                jumpBuffer -= dt;

            if (jumpBuffer > 0f && coyoteTimer > 0f)
            {
                verticalVelocity = Mathf.Sqrt(2f * -Gravity * JumpHeight);
                jumpBuffer = 0f;
                coyoteTimer = 0f;
            }
            else if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity += Gravity * dt;

            float fallSpeedBeforeMove = verticalVelocity;
            CollisionFlags flags = cc.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);

            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
                verticalVelocity = 0f;

            bool nowGrounded = cc.isGrounded;
            if (nowGrounded && !wasGrounded)
            {
                float impact = Mathf.Clamp01(-fallSpeedBeforeMove / 9f);
                landDip = Mathf.Max(landDip, impact * 0.10f);
            }
            wasGrounded = nowGrounded;

            Vector3 v = cc.velocity;
            v.y = 0f;
            horizontalSpeed = v.magnitude;
        }

        // ---------- Getaran kamera ----------

        private void UpdateCameraFeel(float dt)
        {
            bool onGround = wasGrounded;

            float walkT = Mathf.Clamp01(horizontalSpeed / WalkSpeed);
            float runT = Mathf.Clamp01((horizontalSpeed - WalkSpeed) / (RunSpeed - WalkSpeed));

            bobAmount = Mathf.Lerp(bobAmount, onGround ? walkT : 0f, 1f - Mathf.Exp(-10f * dt));
            runBlend = Mathf.Lerp(runBlend, runT, 1f - Mathf.Exp(-6f * dt));
            landDip = Mathf.Lerp(landDip, 0f, 1f - Mathf.Exp(-8f * dt));

            // Frekuensi langkah naik seiring kecepatan.
            float cyclesPerSecond = Mathf.Lerp(1.6f, 2.7f, Mathf.Clamp01(horizontalSpeed / RunSpeed));
            if (onGround)
                bobPhase += dt * cyclesPerSecond * Mathf.PI * 2f;

            // Jalan: getaran halus. Lari: goyangan lebih besar + getar halus tambahan.
            float ampY = Mathf.Lerp(0.012f, 0.045f, runBlend) * bobAmount;
            float ampX = Mathf.Lerp(0.008f, 0.028f, runBlend) * bobAmount;
            float rollDeg = Mathf.Lerp(0.25f, 1.0f, runBlend) * bobAmount;
            float shake = Mathf.Lerp(0.0012f, 0.006f, runBlend) * bobAmount;

            float t = Time.time * 28f;
            float shakeX = (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f * shake;
            float shakeY = (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * shake;

            var offset = new Vector3(
                Mathf.Cos(bobPhase) * ampX + shakeX,
                Mathf.Sin(bobPhase * 2f) * ampY + shakeY - landDip,
                0f);

            cam.transform.localPosition = new Vector3(0f, EyeHeight, 0f) + offset;
            cam.transform.localRotation = Quaternion.Euler(pitch, 0f, Mathf.Cos(bobPhase) * rollDeg);

            float targetFov = Mathf.Lerp(BaseFov, RunFov, runBlend);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 1f - Exp(8f, dt));
        }

        private static float Exp(float rate, float dt)
        {
            return Mathf.Exp(-rate * dt);
        }

        // Dorong bola kalau pemain menabraknya.
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            Rigidbody rb = hit.collider.attachedRigidbody;
            if (rb == null || rb.isKinematic)
                return;

            Vector3 dir = hit.moveDirection;
            if (dir.y < -0.3f)
                return;

            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f)
                return;
            dir.Normalize();

            float speed = Mathf.Max(horizontalSpeed * 1.25f, 1.2f);
            rb.velocity = new Vector3(dir.x * speed, Mathf.Max(rb.velocity.y, 1.0f), dir.z * speed);
        }
    }
}
