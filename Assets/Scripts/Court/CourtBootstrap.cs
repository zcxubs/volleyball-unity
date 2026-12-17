using UnityEngine;
using Volleyball.Player;

namespace Volleyball.Court
{
    // Dipanggil otomatis saat game mulai, jadi scene kosong pun langsung berisi
    // lapangan, hall, bola, dan pemain first person.
    public static class CourtBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (Object.FindObjectOfType<CourtBuilder>() != null)
                return;

            GraphicsSetup.Apply();

            var world = new GameObject("VolleyballWorld").transform;

            var court = new GameObject("VolleyballCourt");
            court.transform.SetParent(world, false);
            court.AddComponent<CourtBuilder>().Build();

            var hall = new GameObject("VolleyballHall");
            hall.transform.SetParent(world, false);
            hall.AddComponent<HallBuilder>().Build();

            BallFactory.Spawn(new Vector3(0.4f, 1.6f, -5.5f));

            SpawnPlayer();
        }

        private static void SpawnPlayer()
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.05f, -8f);
            player.AddComponent<CharacterController>();

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
            }

            if (cam.GetComponent<AudioListener>() == null)
                cam.gameObject.AddComponent<AudioListener>();

            cam.transform.SetParent(player.transform, false);
            cam.transform.localPosition = new Vector3(0f, PlayerController.EyeHeight, 0f);
            cam.transform.localRotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(40, 44, 52, 255);
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 120f;
            cam.fieldOfView = 72f;
            cam.allowMSAA = true;

            var blur = cam.gameObject.GetComponent<RotationBlur>();
            if (blur == null)
                blur = cam.gameObject.AddComponent<RotationBlur>();

            var input = player.AddComponent<MobileInput>();
            var controller = player.AddComponent<PlayerController>();
            controller.Init(input, cam, blur);
        }
    }
}
