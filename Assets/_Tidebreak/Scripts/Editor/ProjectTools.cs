using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tidebreak.Editor
{
    public static class ProjectTools
    {
        const string Root = "Assets/_Tidebreak/";
        const string ScenePath = Root + "Scenes/Bootstrap.unity";

        [InitializeOnLoadMethod]
        static void WatchBootstrapScene()
        {
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneOpened += OnSceneOpened;
        }

        static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (scene.path == ScenePath) EditorApplication.delayCall += FocusScenePreview;
        }

        [MenuItem("Tidebreak/Focus Scene Preview")]
        public static void FocusScenePreview()
        {
            var view = SceneView.lastActiveSceneView;
            if (!view) view = EditorWindow.GetWindow<SceneView>();
            view.orthographic = true;
            view.rotation = Quaternion.identity;
            view.pivot = Vector3.zero;
            view.size = 22;
            view.drawGizmos = true;
            view.Repaint();
        }

        [MenuItem("Tidebreak/Play Game Preview")]
        public static void PlayGamePreview()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Tidebreak/Setup Project")]
        public static void Setup()
        {
            Directory.CreateDirectory(Root + "Scenes");
            Directory.CreateDirectory("Builds/Android");
            AssetDatabase.Refresh();
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("TIDEBREAK").AddComponent<GameBootstrap>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "Tidebreak";
            PlayerSettings.productName = "TIDEBREAK: Sea & Sky";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.tidebreak.seaandsky");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.forceInternetPermission = false;
            AssetDatabase.SaveAssets();
            FocusScenePreview();
            Debug.Log("TIDEBREAK setup complete. Campaign and Bootstrap scene are ready.");
        }

        [MenuItem("Tidebreak/Validate Project")]
        public static void Validate()
        {
            if (Campaign.Missions == null || Campaign.Missions.Length != 8) throw new System.InvalidOperationException("Campaign must contain eight missions.");
            foreach (var m in Campaign.Missions)
            {
                if (m.map == null || m.map.sites.Length == 0 || m.waves.Length == 0) throw new System.InvalidOperationException("Incomplete mission: " + m.name);
                foreach (var lane in m.map.Sea)
                    for (float distance = 0; distance <= lane.length; distance += .25f)
                    {
                        var p = lane.Sample(distance, out _);
                        if (m.map.Land(p) <= 0) throw new System.InvalidOperationException(m.name + " has a sea lane crossing land at " + p + " (distance " + distance + ")");
                    }
                foreach (var w in m.waves) foreach (var g in w.groups)
                    if (g.count <= 0 || g.interval <= 0 || g.path < -1) throw new System.InvalidOperationException("Invalid wave in " + m.name);
            }
            Debug.Log("TIDEBREAK campaign data is valid: eight missions, wave groups, and sea lanes.");
        }

        [MenuItem("Tidebreak/Build Android APK")]
        public static void BuildAndroid()
        {
            Setup();
            Validate();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new System.InvalidOperationException("Android Build Support is missing for this Unity editor.");
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            Directory.CreateDirectory("Builds/Android");
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Android/Tidebreak-V2.apk",
                target = BuildTarget.Android,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Android APK build failed: " + report.summary.result + " (" + report.summary.totalErrors + " errors).");
            Debug.Log("TIDEBREAK APK built: Builds/Android/Tidebreak-V2.apk");
        }
    }
}
