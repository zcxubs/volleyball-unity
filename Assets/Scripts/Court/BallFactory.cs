using UnityEngine;

namespace Volleyball.Court
{
    public static class BallFactory
    {
        public const float Diameter = 0.21f;

        public static GameObject Spawn(Vector3 position)
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Volleyball";
            ball.transform.position = position;
            ball.transform.localScale = Vector3.one * Diameter;

            var mat = new Material(Shader.Find("Standard"));
            mat.mainTexture = ProceduralTextures.Ball();
            mat.SetFloat("_Glossiness", 0.55f);
            ball.GetComponent<Renderer>().sharedMaterial = mat;

            var rb = ball.AddComponent<Rigidbody>();
            rb.mass = 0.27f;
            rb.drag = 0.1f;
            rb.angularDrag = 0.4f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            var physics = new PhysicMaterial("Ball")
            {
                bounciness = 0.8f,
                bounceCombine = PhysicMaterialCombine.Maximum,
                dynamicFriction = 0.5f,
                staticFriction = 0.5f,
                frictionCombine = PhysicMaterialCombine.Average
            };
            ball.GetComponent<SphereCollider>().material = physics;

            return ball;
        }
    }
}
