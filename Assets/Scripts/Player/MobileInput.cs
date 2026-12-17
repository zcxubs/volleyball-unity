using UnityEngine;
using UnityEngine.UI;

namespace Volleyball.Player
{
    // Kontrol sentuh yang digambar dan dibaca lewat kode:
    //  - setengah layar kiri : analog (muncul di tempat jempol menyentuh)
    //  - setengah layar kanan: geser untuk memutar kamera
    //  - tombol bulat kanan bawah: lompat
    // Di PC (tanpa layar sentuh) dipakai WASD + Shift, klik kanan + mouse, dan Spasi.
    public class MobileInput : MonoBehaviour
    {
        public Vector2 Move { get; private set; }        // -1..1, y positif = maju
        public Vector2 LookDelta { get; private set; }   // piksel sejak frame lalu
        public bool JumpPressed { get; private set; }    // true hanya di frame saat tombol ditekan

        private int moveFinger = -1;
        private int lookFinger = -1;
        private int jumpFinger = -1;

        private Vector2 moveOrigin;
        private Vector2 moveCurrent;

        private float stickRadius;
        private float jumpRadius;
        private Vector2 idleStickCenter;
        private Vector2 jumpCenter;

        private RectTransform stickBase;
        private RectTransform stickKnob;
        private RectTransform jumpButton;
        private Image stickBaseImage;
        private Image stickKnobImage;
        private Image jumpImage;

        private int lastWidth;
        private int lastHeight;

        private void Awake()
        {
            BuildUi();
            Layout();
        }

        private void Update()
        {
            JumpPressed = false;
            LookDelta = Vector2.zero;

            if (Screen.width != lastWidth || Screen.height != lastHeight)
                Layout();

            if (Input.touchSupported)
                ReadTouch();
            else
                ReadKeyboardMouse();

            UpdateVisuals();
        }

        // ---------- Input ----------

        private void ReadTouch()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                Vector2 pos = t.position;

                switch (t.phase)
                {
                    case TouchPhase.Began:
                        if (jumpFinger < 0 && (pos - jumpCenter).sqrMagnitude < Sq(jumpRadius * 1.3f))
                        {
                            jumpFinger = t.fingerId;
                            JumpPressed = true;
                        }
                        else if (moveFinger < 0 && pos.x < Screen.width * 0.5f)
                        {
                            moveFinger = t.fingerId;
                            moveOrigin = ClampOrigin(pos);
                            moveCurrent = pos;
                        }
                        else if (lookFinger < 0 && pos.x >= Screen.width * 0.5f)
                        {
                            lookFinger = t.fingerId;
                        }
                        break;

                    case TouchPhase.Moved:
                    case TouchPhase.Stationary:
                        if (t.fingerId == moveFinger)
                            moveCurrent = pos;
                        else if (t.fingerId == lookFinger)
                            LookDelta += t.deltaPosition;
                        break;

                    case TouchPhase.Ended:
                    case TouchPhase.Canceled:
                        if (t.fingerId == moveFinger) moveFinger = -1;
                        if (t.fingerId == lookFinger) lookFinger = -1;
                        if (t.fingerId == jumpFinger) jumpFinger = -1;
                        break;
                }
            }

            if (moveFinger >= 0)
                Move = Vector2.ClampMagnitude((moveCurrent - moveOrigin) / stickRadius, 1f);
            else
                Move = Vector2.zero;
        }

        private void ReadKeyboardMouse()
        {
            var k = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            float strength = Input.GetKey(KeyCode.LeftShift) ? 1f : 0.5f;
            Move = k.sqrMagnitude > 0f ? k.normalized * strength : Vector2.zero;

            if (Input.GetMouseButton(1))
                LookDelta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 14f;

            JumpPressed = Input.GetKeyDown(KeyCode.Space);
        }

        private Vector2 ClampOrigin(Vector2 pos)
        {
            float margin = stickRadius * 1.15f;
            float x = Mathf.Clamp(pos.x, margin, Mathf.Max(margin, Screen.width * 0.5f - stickRadius * 0.3f));
            float y = Mathf.Clamp(pos.y, margin, Mathf.Max(margin, Screen.height - margin));
            return new Vector2(x, y);
        }

        private static float Sq(float v)
        {
            return v * v;
        }

        // ---------- Tampilan ----------

        private void UpdateVisuals()
        {
            bool stickActive = moveFinger >= 0;
            Vector2 center = stickActive ? moveOrigin : idleStickCenter;
            Vector2 knob = stickActive ? center + Move * stickRadius : center;

            stickBase.anchoredPosition = center;
            stickKnob.anchoredPosition = knob;

            stickBaseImage.color = new Color(1f, 1f, 1f, stickActive ? 0.85f : 0.40f);
            stickKnobImage.color = new Color(1f, 1f, 1f, stickActive ? 0.95f : 0.55f);
            jumpImage.color = new Color(1f, 1f, 1f, jumpFinger >= 0 ? 1f : 0.60f);
        }

        private void Layout()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            float h = Screen.height;

            stickRadius = h * 0.13f;
            jumpRadius = h * 0.095f;
            idleStickCenter = new Vector2(h * 0.28f, h * 0.26f);
            jumpCenter = new Vector2(Screen.width - h * 0.20f, h * 0.26f);

            stickBase.sizeDelta = Vector2.one * stickRadius * 2f;
            stickKnob.sizeDelta = Vector2.one * stickRadius * 0.95f;
            jumpButton.sizeDelta = Vector2.one * jumpRadius * 2f;
            jumpButton.anchoredPosition = jumpCenter;
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("TouchUI", typeof(Canvas));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            stickBaseImage = MakeImage(canvasGo.transform, "StickBase", MakeSprite(256, RingAlpha));
            stickKnobImage = MakeImage(canvasGo.transform, "StickKnob", MakeSprite(256, KnobAlpha));
            jumpImage = MakeImage(canvasGo.transform, "JumpButton", MakeSprite(256, JumpAlpha));

            stickBase = stickBaseImage.rectTransform;
            stickKnob = stickKnobImage.rectTransform;
            jumpButton = jumpImage.rectTransform;
        }

        private static Image MakeImage(Transform parent, string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;

            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            return img;
        }

        // ---------- Sprite bulat yang dibuat lewat kode ----------

        private static Sprite MakeSprite(int size, System.Func<Vector2, float> alphaAt)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    byte a = (byte)(Mathf.Clamp01(alphaAt(p)) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private const float Aa = 0.03f;

        private static float RingAlpha(Vector2 p)
        {
            float r = p.magnitude;
            float outer = Mathf.Clamp01((1f - r) / Aa);
            float ring = Mathf.Clamp01((r - 0.90f) / Aa);
            return outer * Mathf.Lerp(0.22f, 0.95f, ring);
        }

        private static float KnobAlpha(Vector2 p)
        {
            return Mathf.Clamp01((1f - p.magnitude) / Aa) * 0.9f;
        }

        private static float JumpAlpha(Vector2 p)
        {
            float baseAlpha = RingAlpha(p);
            float outer = Mathf.Clamp01((1f - p.magnitude) / Aa);
            float chevron = Mathf.Max(Chevron(p, 0.22f), Chevron(p, -0.12f));
            return Mathf.Max(baseAlpha, chevron * outer);
        }

        // Tanda panah ke atas (^) dengan puncak di ketinggian apex.
        private static float Chevron(Vector2 p, float apex)
        {
            if (Mathf.Abs(p.x) > 0.46f)
                return 0f;

            float lineY = apex - Mathf.Abs(p.x) * 0.8f;
            float d = Mathf.Abs(p.y - lineY) * 0.78f;
            return Mathf.Clamp01((0.075f - d) / Aa);
        }
    }
}
