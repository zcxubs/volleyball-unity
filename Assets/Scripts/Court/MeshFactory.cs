using UnityEngine;

namespace Volleyball.Court
{
    public static class MeshFactory
    {
        // Bidang datar menghadap ke atas di Y = 0, berpusat di (0, 0, 0).
        // UV: u sepanjang X, v sepanjang Z, dikali uvRepeat supaya tekstur bisa diulang.
        public static Mesh UpQuad(float width, float length, Vector2 uvRepeat)
        {
            var mesh = new Mesh { name = "UpQuad" };
            float hw = width / 2f;
            float hl = length / 2f;

            mesh.vertices = new[]
            {
                new Vector3(-hw, 0f, -hl),
                new Vector3(-hw, 0f, hl),
                new Vector3(hw, 0f, hl),
                new Vector3(hw, 0f, -hl)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, uvRepeat.y),
                new Vector2(uvRepeat.x, uvRepeat.y),
                new Vector2(uvRepeat.x, 0f)
            };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }

        // Objek bidang datar (visual saja) yang siap dipasang material.
        public static GameObject CreateUpQuad(string name, Transform parent, Vector3 position,
            float width, float length, Vector2 uvRepeat, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.AddComponent<MeshFilter>().sharedMesh = UpQuad(width, length, uvRepeat);
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }
    }
}
