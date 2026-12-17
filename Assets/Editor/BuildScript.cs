using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

// Dipanggil GitHub Actions (game-ci/unity-builder) lewat:
//   buildMethod: BuildScript.BuildAndroid
public static class BuildScript
{
    private const string ScenePath = "Assets/Scenes/Main.unity";
    private const string OutputPath = "build/Android/volleyball.apk";

    public static void BuildAndroid()
    {
        ConfigurePlayer();
        EnsureShaders();
        EnsureScene();

        var scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
            scenes = new[] { ScenePath };

        Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;

        Debug.Log($"Build result: {summary.result}, size: {summary.totalSize} bytes, errors: {summary.totalErrors}");

        if (summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    private static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "zcxubs";
        PlayerSettings.productName = "Volleyball";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.zcxubs.volleyball");
        PlayerSettings.bundleVersion = "0.1.0";

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

        // Landscape saja (kiri/kanan boleh), layar ikut berputar sesuai posisi HP.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        // Grafis: ruang warna Linear (pencahayaan lebih realistis), butuh OpenGL ES 3.
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
            new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });

        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildType = AndroidBuildType.Debug;
        EditorUserBuildSettings.development = false;
    }

    // Lapangan dibangun dari kode dan memanggil Shader.Find("Standard") / ("Sprites/Default").
    // Shader yang tidak direferensikan aset bisa ter-strip dari build, jadi masukkan ke Always Included.
    private static void EnsureShaders()
    {
        var graphics = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.GraphicsSettings>(
            "ProjectSettings/GraphicsSettings.asset");
        if (graphics == null)
        {
            Debug.LogWarning("GraphicsSettings.asset tidak ditemukan, lewati Always Included Shaders.");
            return;
        }

        var so = new SerializedObject(graphics);
        var list = so.FindProperty("m_AlwaysIncludedShaders");

        foreach (var shaderName in new[] { "Standard", "Sprites/Default" })
        {
            var shader = Shader.Find(shaderName);
            if (shader == null)
                continue;

            bool found = false;
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
        }

        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    // Kalau belum ada scene sama sekali, bikin scene kosong supaya build tetap jalan.
    private static void EnsureScene()
    {
        if (EditorBuildSettings.scenes.Any(s => s.enabled))
            return;

        if (!File.Exists(ScenePath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }
}
