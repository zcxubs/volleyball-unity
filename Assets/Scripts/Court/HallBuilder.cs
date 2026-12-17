using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Volleyball.Court
{
    // Hall indoor di sekeliling lapangan: lantai kayu, dinding, plafon dengan lampu, tribun, papan iklan.
    public class HallBuilder : MonoBehaviour
    {
        public const float HalfWidth = 16f;
        public const float HalfLength = 22f;
        public const float Height = 9f;

        private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private readonly List<GameObject> staticObjects = new List<GameObject>();
        private Transform root;

        public void Build()
        {
            if (root != null)
                Destroy(root.gameObject);

            root = new GameObject("Hall").transform;
            root.SetParent(transform, false);
            staticObjects.Clear();

            BuildFloor();
            BuildWalls();
            BuildCeiling();
            BuildStands();
            BuildBoards();

            StaticBatchingUtility.Combine(staticObjects.ToArray(), root.gameObject);
        }

        // ---------- Lantai ----------

        private void BuildFloor()
        {
            float w = HalfWidth * 2f;
            float l = HalfLength * 2f;

            var tex = ProceduralTextures.Planks(new Color32(150, 112, 80, 255), 8, 512, 11);
            var mat = TexturedMaterial("HallFloor", tex, 0.35f);

            // Puncak lantai hall di Y = -0.02 supaya tidak z-fighting dengan free zone (puncak di Y = 0).
            var floor = MeshFactory.CreateUpQuad("HallFloor", root, new Vector3(0f, -0.02f, 0f),
                w, l, new Vector2(w / 0.96f, l / 3f), mat);
            var box = floor.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -0.5f, 0f);
            box.size = new Vector3(w, 1f, l);
            staticObjects.Add(floor);
        }

        // ---------- Dinding ----------

        private void BuildWalls()
        {
            var wall = Mat(new Color32(226, 222, 212, 255), 0.05f);
            var pad = Mat(new Color32(30, 58, 120, 255), 0.15f);
            var window = Mat(new Color32(205, 228, 255, 255), 0.0f, true, 0.9f);

            float t = 0.5f;
            float lenX = HalfLength * 2f + t * 2f;
            float lenZ = HalfWidth * 2f + t * 2f;

            // Dinding samping (X = -16 dan 16) dan dinding ujung (Z = -22 dan 22).
            foreach (float s in new[] { -1f, 1f })
            {
                Box("WallSide" + s, new Vector3(s * (HalfWidth + t / 2f), Height / 2f, 0f),
                    new Vector3(t, Height, lenX), wall, true, false);
                Box("WallEnd" + s, new Vector3(0f, Height / 2f, s * (HalfLength + t / 2f)),
                    new Vector3(lenZ, Height, t), wall, true, false);

                // Matras pelindung di bagian bawah dinding.
                Box("PadSide" + s, new Vector3(s * (HalfWidth - 0.1f), 1.1f, 0f),
                    new Vector3(0.2f, 2.2f, HalfLength * 2f), pad, false, false);
                Box("PadEnd" + s, new Vector3(0f, 1.1f, s * (HalfLength - 0.1f)),
                    new Vector3(HalfWidth * 2f, 2.2f, 0.2f), pad, false, false);

                // Jendela tinggi di dinding samping.
                Box("WindowSide" + s, new Vector3(s * (HalfWidth - 0.03f), 6.6f, 0f),
                    new Vector3(0.06f, 1.6f, 34f), window, false, false);
            }
        }

        // ---------- Plafon ----------

        private void BuildCeiling()
        {
            var ceiling = Mat(new Color32(200, 202, 206, 255), 0.0f);
            var truss = Mat(new Color32(70, 74, 82, 255), 0.3f);
            var light = Mat(new Color32(255, 250, 235, 255), 0.0f, true, 1.0f);

            Box("Ceiling", new Vector3(0f, Height + 0.2f, 0f),
                new Vector3(HalfWidth * 2f, 0.4f, HalfLength * 2f), ceiling, true, false);

            for (float z = -18f; z <= 18.01f; z += 6f)
            {
                Box("Truss" + z, new Vector3(0f, Height - 0.35f, z),
                    new Vector3(HalfWidth * 2f, 0.3f, 0.3f), truss, false, false);

                foreach (float x in new[] { -8f, 0f, 8f })
                {
                    Box("LightPanel", new Vector3(x, Height - 0.06f, z + 1.5f),
                        new Vector3(2.4f, 0.08f, 0.9f), light, false, false);
                }
            }
        }

        // ---------- Tribun ----------

        private void BuildStands()
        {
            var seatA = Mat(new Color32(35, 70, 140, 255), 0.2f);
            var seatB = Mat(new Color32(210, 214, 222, 255), 0.2f);

            foreach (float s in new[] { -1f, 1f })
            {
                for (int i = 0; i < 5; i++)
                {
                    float h = 0.45f * (i + 1);
                    float x = s * (9.6f + i * 1.0f + 0.5f);
                    Box("Stand" + s + "_" + i, new Vector3(x, h / 2f, 0f),
                        new Vector3(1.0f, h, 30f), i % 2 == 0 ? seatA : seatB, true, true);
                }
            }
        }

        // ---------- Papan iklan di tepi free zone ----------

        private void BuildBoards()
        {
            var white = Mat(new Color32(235, 235, 238, 255), 0.25f);
            var red = Mat(new Color32(190, 35, 40, 255), 0.25f);
            var navy = Mat(new Color32(25, 45, 95, 255), 0.25f);
            var mats = new[] { navy, white, red, white };

            float edgeX = CourtBuilder.CourtWidth / 2f + CourtBuilder.FreeZone + 0.2f;
            float edgeZ = CourtBuilder.CourtLength / 2f + CourtBuilder.FreeZone + 0.2f;

            // Sisi panjang: 8 segmen @3 m, sisi pendek: 5 segmen @3 m.
            for (int i = 0; i < 8; i++)
            {
                float z = -10.5f + i * 3f;
                Box("BoardL" + i, new Vector3(-edgeX, 0.5f, z), new Vector3(0.12f, 1.0f, 3f), mats[i % 4], true, true);
                Box("BoardR" + i, new Vector3(edgeX, 0.5f, z), new Vector3(0.12f, 1.0f, 3f), mats[(i + 2) % 4], true, true);
            }

            for (int i = 0; i < 5; i++)
            {
                float x = -6f + i * 3f;
                Box("BoardN" + i, new Vector3(x, 0.5f, -edgeZ), new Vector3(3f, 1.0f, 0.12f), mats[i % 4], true, true);
                Box("BoardF" + i, new Vector3(x, 0.5f, edgeZ), new Vector3(3f, 1.0f, 0.12f), mats[(i + 2) % 4], true, true);
            }
        }

        // ---------- Helper ----------

        private GameObject Box(string name, Vector3 position, Vector3 size, Material material,
            bool keepCollider, bool castShadow)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.position = position;
            go.transform.localScale = size;

            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;

            if (!keepCollider)
                Destroy(go.GetComponent<Collider>());

            staticObjects.Add(go);
            return go;
        }

        private Material Mat(Color32 color, float smoothness, bool emissive = false, float emission = 1f)
        {
            string key = color.r + "_" + color.g + "_" + color.b + "_" + smoothness + "_" + emissive;
            if (materials.TryGetValue(key, out var cached))
                return cached;

            var mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            mat.SetFloat("_Glossiness", smoothness);
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", ((Color)color).linear * emission);
            }

            materials[key] = mat;
            return mat;
        }

        private Material TexturedMaterial(string key, Texture2D texture, float smoothness)
        {
            if (materials.TryGetValue(key, out var cached))
                return cached;

            var mat = new Material(Shader.Find("Standard"));
            mat.mainTexture = texture;
            mat.color = Color.white;
            mat.SetFloat("_Glossiness", smoothness);
            materials[key] = mat;
            return mat;
        }
    }
}
