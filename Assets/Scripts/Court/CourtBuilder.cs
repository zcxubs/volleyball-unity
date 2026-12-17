using System.Collections.Generic;
using UnityEngine;

namespace Volleyball.Court
{
    public enum CourtCameraPreset
    {
        BehindBaseline,
        NetCloseUp,
        TopCorner
    }

    // Membangun lapangan voli indoor (ukuran resmi FIVB) dari primitif Unity.
    // Sumbu: panjang lapangan sepanjang Z (-9..9), lebar sepanjang X (-4.5..4.5), net di Z = 0.
    // Satuan meter, permukaan lantai di Y = 0.
    public class CourtBuilder : MonoBehaviour
    {
        public const float CourtLength = 18f;
        public const float CourtWidth = 9f;
        public const float FreeZone = 3f;
        public const float LineWidth = 0.05f;
        public const float AttackLineDistance = 3f;
        public const float NetHeight = 2.43f;
        public const float NetBandHeight = 1f;
        public const float PostOffset = 0.5f;
        public const float PostHeight = 2.55f;
        public const float AntennaLength = 1.8f;
        public const float AntennaAboveNet = 0.8f;

        private static readonly Color32 CourtColor = new Color32(217, 119, 43, 255);
        private static readonly Color32 FreeZoneColor = new Color32(38, 89, 150, 255);
        private static readonly Color32 LineColor = new Color32(245, 245, 245, 255);
        private static readonly Color32 PostColor = new Color32(60, 63, 68, 255);
        private static readonly Color32 AntennaRed = new Color32(200, 30, 35, 255);

        private readonly Dictionary<Color32, Material> materials = new Dictionary<Color32, Material>();
        private Transform root;

        private readonly List<GameObject> staticObjects = new List<GameObject>();

        private void Start()
        {
            // Bootstrap biasanya sudah memanggil Build(); jangan bangun dua kali.
            if (root == null)
                Build();
        }

        public void Build()
        {
            if (root != null)
                Destroy(root.gameObject);

            root = new GameObject("Court").transform;
            root.SetParent(transform, false);
            staticObjects.Clear();

            BuildFloor();
            BuildLines();
            BuildNet();
            BuildPosts();
            BuildAntennas();

            // Gabungkan benda statis (lantai, garis, tiang, antena) supaya draw call sedikit.
            StaticBatchingUtility.Combine(staticObjects.ToArray(), root.gameObject);
        }

        // ---------- Lantai ----------

        private void BuildFloor()
        {
            float fullW = CourtWidth + FreeZone * 2f;
            float fullL = CourtLength + FreeZone * 2f;

            // Free zone: lantai biru, permukaan atas di Y = 0 (punya collider buat bola).
            Box("FreeZone", new Vector3(0f, -0.1f, 0f), new Vector3(fullW, 0.2f, fullL), FreeZoneColor, true);

            // Area main: papan kayu beraksen oranye, 1 cm di atas free zone supaya tidak z-fighting.
            // Papan memanjang searah panjang lapangan (Z); 1 tile tekstur = 0,96 m x 3 m.
            var tex = ProceduralTextures.Planks(CourtColor, 8, 512, 7);
            var mat = new Material(Shader.Find("Standard"));
            mat.mainTexture = tex;
            mat.color = Color.white;
            mat.SetFloat("_Glossiness", 0.5f);

            var play = MeshFactory.CreateUpQuad("PlayArea", root, new Vector3(0f, 0.01f, 0f),
                CourtWidth, CourtLength, new Vector2(CourtWidth / 0.96f, CourtLength / 3f), mat);
            staticObjects.Add(play);
        }

        // ---------- Garis ----------

        private void BuildLines()
        {
            float halfW = CourtWidth / 2f;
            float halfL = CourtLength / 2f;
            float lw = LineWidth;

            // Garis samping (sideline) dan garis belakang (endline), sisi luarnya = batas lapangan.
            Line("SideLineLeft", -(halfW - lw / 2f), 0f, lw, CourtLength);
            Line("SideLineRight", halfW - lw / 2f, 0f, lw, CourtLength);
            Line("EndLineNear", 0f, -(halfL - lw / 2f), CourtWidth, lw);
            Line("EndLineFar", 0f, halfL - lw / 2f, CourtWidth, lw);

            // Garis tengah (di bawah net).
            Line("CenterLine", 0f, 0f, CourtWidth, lw);

            // Garis serang 3 m: sisi belakang garis tepat 3 m dari sumbu tengah.
            float attackZ = AttackLineDistance - lw / 2f;
            Line("AttackLineNear", 0f, -attackZ, CourtWidth, lw);
            Line("AttackLineFar", 0f, attackZ, CourtWidth, lw);

            // Perpanjangan garis serang: 5 garis putus-putus 15 cm, jarak 20 cm, total 1,75 m.
            for (int i = 0; i < 5; i++)
            {
                float offset = halfW + 0.2f + i * 0.35f + 0.075f;
                Line("AttackDashNL" + i, -offset, -attackZ, 0.15f, lw);
                Line("AttackDashNR" + i, offset, -attackZ, 0.15f, lw);
                Line("AttackDashFL" + i, -offset, attackZ, 0.15f, lw);
                Line("AttackDashFR" + i, offset, attackZ, 0.15f, lw);
            }
        }

        private void Line(string name, float x, float z, float sizeX, float sizeZ)
        {
            Box(name, new Vector3(x, 0.012f, z), new Vector3(sizeX, 0.004f, sizeZ), LineColor, false);
        }

        // ---------- Net, tiang, antena ----------

        private void BuildNet()
        {
            float netWidth = (CourtWidth / 2f + PostOffset) * 2f - 0.1f;
            Texture2D tex = CreateNetTexture(netWidth);

            var net = GameObject.CreatePrimitive(PrimitiveType.Quad);
            net.name = "Net";
            net.transform.SetParent(root, false);
            net.transform.position = new Vector3(0f, NetHeight - NetBandHeight / 2f, 0f);
            net.transform.localScale = new Vector3(netWidth, NetBandHeight, 1f);

            // Quad bawaan pakai MeshCollider; ganti dengan box tipis supaya bola memantul di net.
            Destroy(net.GetComponent<MeshCollider>());
            var box = net.AddComponent<BoxCollider>();
            box.size = new Vector3(1f, 1f, 0.05f);

            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = tex;
            net.GetComponent<Renderer>().sharedMaterial = mat;
        }

        // Texture jaring: sel 10 cm, pita putih 7 cm di atas dan 5 cm di bawah.
        private static Texture2D CreateNetTexture(float netWidth)
        {
            const int cell = 16;
            int cols = Mathf.RoundToInt(netWidth / 0.1f);
            int rows = Mathf.RoundToInt(NetBandHeight / 0.1f);
            int w = cols * cell;
            int h = rows * cell;

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            var mesh = new Color32(25, 25, 28, 255);
            var gap = new Color32(25, 25, 28, 0);
            var band = new Color32(250, 250, 250, 255);

            var pixels = new Color32[w * h];
            int topBand = Mathf.RoundToInt(h * 0.07f);
            int bottomBand = Mathf.RoundToInt(h * 0.05f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color32 c;
                    if (y >= h - topBand || y < bottomBand)
                        c = band;
                    else if (x % cell < 2 || y % cell < 2)
                        c = mesh;
                    else
                        c = gap;
                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 8;
            tex.Apply(true);
            return tex;
        }

        private void BuildPosts()
        {
            float x = CourtWidth / 2f + PostOffset;
            Post("PostLeft", -x);
            Post("PostRight", x);
        }

        private void Post(string name, float x)
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = name;
            post.transform.SetParent(root, false);
            // Cylinder bawaan tingginya 2 (dari -1 sampai 1).
            post.transform.position = new Vector3(x, PostHeight / 2f, 0f);
            post.transform.localScale = new Vector3(0.1f, PostHeight / 2f, 0.1f);
            post.GetComponent<Renderer>().sharedMaterial = GetMaterial(PostColor, 0.4f);
            staticObjects.Add(post);
        }

        private void BuildAntennas()
        {
            float x = CourtWidth / 2f;
            Antenna("AntennaLeft", -x);
            Antenna("AntennaRight", x);
        }

        // Antena 1,8 m, belang merah-putih tiap 10 cm, 80 cm di atas net.
        private void Antenna(string name, float x)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(root, false);

            float bottom = NetHeight + AntennaAboveNet - AntennaLength;
            int segments = Mathf.RoundToInt(AntennaLength / 0.1f);
            for (int i = 0; i < segments; i++)
            {
                var seg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                seg.name = "Seg" + i;
                seg.transform.SetParent(holder, false);
                seg.transform.position = new Vector3(x, bottom + 0.05f + i * 0.1f, 0.03f);
                seg.transform.localScale = new Vector3(0.01f, 0.05f, 0.01f);
                Destroy(seg.GetComponent<Collider>());
                seg.GetComponent<Renderer>().sharedMaterial =
                    GetMaterial(i % 2 == 0 ? AntennaRed : LineColor, 0.2f);
                staticObjects.Add(seg);
            }
        }

        // ---------- Helper ----------

        private GameObject Box(string name, Vector3 position, Vector3 size, Color32 color, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = GetMaterial(color, 0.15f);
            if (!keepCollider)
                Destroy(go.GetComponent<Collider>());
            staticObjects.Add(go);
            return go;
        }

        private Material GetMaterial(Color32 color, float smoothness)
        {
            if (materials.TryGetValue(color, out var cached))
                return cached;

            var mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            mat.SetFloat("_Glossiness", smoothness);
            materials[color] = mat;
            return mat;
        }

        // ---------- Kamera ----------

        public static void ApplyCameraPreset(Camera cam, CourtCameraPreset preset)
        {
            Vector3 pos;
            Vector3 target;
            float fov = 60f;

            switch (preset)
            {
                case CourtCameraPreset.NetCloseUp:
                    pos = new Vector3(0f, 2.2f, -7.5f);
                    target = new Vector3(0f, 1.6f, 0f);
                    fov = 55f;
                    break;
                case CourtCameraPreset.TopCorner:
                    pos = new Vector3(-9f, 9f, -14f);
                    target = new Vector3(0f, 0f, 0f);
                    break;
                default:
                    pos = new Vector3(0f, 5.5f, -15f);
                    target = new Vector3(0f, 0.5f, 0.5f);
                    break;
            }

            cam.transform.position = pos;
            cam.transform.LookAt(target);
            cam.fieldOfView = fov;
        }
    }
}
