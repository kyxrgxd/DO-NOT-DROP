using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Depot
{
    public static class DepotBuild
    {
        [MenuItem("DO NOT DROP/Build Windows x64")]
        public static void Windows() => Build(false);
        public static void TestPlayer() => Build(true);

        static void Build(bool tests)
        {
            if (PlayerSettings.SplashScreen.show || PlayerSettings.SplashScreen.showUnityLogo)
                throw new InvalidOperationException("Disable the Unity splash and logo before building");
            Debug.Log("DEPOT_SPLASH_OFF " + PlayerSettings.bundleVersion);
            SimulationChecks.Run();
            TicketCatalog.Load();
            VerifyCast();
            Debug.Log("DEPOT_CHECKS_OK");
            IncludeMaterials();
            var version = Version.Parse(PlayerSettings.bundleVersion);
            string edition = $"{version.Major}.{version.Minor}";
            string folder = tests ? $"Builds/Check{version.Major}{version.Minor}" : "Builds/DO-NOT-DROP-" + edition;
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { StationScene.Path },
                locationPathName = folder + "/DO-NOT-DROP.exe",
                target = BuildTarget.StandaloneWindows64,
                extraScriptingDefines = tests ? new[] { "DEPOT_TEST" } : Array.Empty<string>(),
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build failed: " + report.summary.result);
            foreach (string file in Directory.GetFiles("ThirdParty/Fonts", "*.txt"))
                File.Copy(file, Path.Combine(folder, Path.GetFileName(file)), true);
            if (File.Exists("docs/START.txt")) File.Copy("docs/START.txt", Path.Combine(folder, "START.txt"), true);
            Debug.Log("DEPOT_BUILD_OK " + report.summary.totalSize);
        }

        // A bad radius in a procedural model fails at mesh creation, after compilation.
        static void VerifyCast()
        {
            foreach (Contract route in Enum.GetValues(typeof(Contract)))
            {
                var stage = new GameObject("Cast check") { hideFlags = HideFlags.HideAndDontSave };
                try
                {
                    var eye = stage.AddComponent<Camera>();
                    eye.enabled = false;
                    using var cast = new Cast(stage.transform, eye, route);
                    var shift = new Shift(9, contract: route);
                    shift.Join(0);
                    cast.Tick(.02f, shift.State, 0);
                    Debug.Log($"DEPOT_CAST_OK {route}");
                }
                finally { UnityEngine.Object.DestroyImmediate(stage); }
            }
        }

        // Runtime-built models still need the same shader variants in a stripped player.
        public static void IncludeMaterials()
        {
            foreach (string shaderName in new[] { "Lit", "Unlit" })
            {
                string path = "Assets/Depot/Resources/Depot" + shaderName + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path)) continue;
                var mat = new Material(Shader.Find("Universal Render Pipeline/" + shaderName));
                if (shaderName == "Lit")
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Color.white);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                AssetDatabase.CreateAsset(mat, path);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
