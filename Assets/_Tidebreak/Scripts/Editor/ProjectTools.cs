using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Tidebreak.Editor
{
    public static class ProjectTools
    {
        const string Root="Assets/_Tidebreak/";
        [MenuItem("Tidebreak/Setup Project")]
        public static void Setup()
        {
            Directory.CreateDirectory(Root+"Data"); Directory.CreateDirectory(Root+"Scenes"); AssetDatabase.Refresh();
            string path=Root+"Data/FirstContact.asset";
            var m=AssetDatabase.LoadAssetAtPath<MissionDefinition>(path);
            if(!m)
            {
                m=ScriptableObject.CreateInstance<MissionDefinition>();
                m.route=new[]{new Vector2(-11,-.7f),new Vector2(-7,-.8f),new Vector2(-3,.9f),new Vector2(1,1.1f),new Vector2(4,-.5f),new Vector2(9,-.5f)};
                m.sites=new[]{new Vector2(-7,1),new Vector2(-4,-1.2f),new Vector2(-1,2.4f),new Vector2(1,-.9f),new Vector2(4,1.3f),new Vector2(6,-2)};
                m.defenses=new[]{
                    new DefenseSpec{name="Coastal Cannon",description="Heavy shells against armored surface ships.",cost=100,damage=25,interval=1.1f,range=3.4f,targets=Domain.Surface},
                    new DefenseSpec{name="Channel Repeater",description="Twin rapid guns intercept fast surface swarms.",cost=110,damage=8,interval=.28f,range=2.8f,targets=Domain.Surface}};
                m.enemies=new[]{
                    new EnemySpec{name="Raider Skiff",health=65,speed=.85f,reward=12},
                    new EnemySpec{name="Swarm Boat",health=38,speed=1.3f,reward=8},
                    new EnemySpec{name="Armored Frigate",health=210,speed=.55f,reward=28,armor=.3f}};
                m.waves=new[]{new WaveSpec{enemy=0,count=6,interval=2},new WaveSpec{enemy=1,count=12,interval=.75f},new WaveSpec{enemy=0,count=12,interval=1.2f},new WaveSpec{enemy=2,count=6,interval=2.7f},new WaveSpec{enemy=1,count=24,interval=.5f},new WaveSpec{enemy=2,count=14,interval=1.4f,bonus=50}};
                AssetDatabase.CreateAsset(m,path);
            }
            string scenePath=Root+"Scenes/Bootstrap.unity";
            string materialPath=Root+"Data/SpriteMaterial.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(!material) { material=new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(material,materialPath); }
            if(!File.Exists(scenePath))
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var boot=new GameObject("TIDEBREAK").AddComponent<GameBootstrap>(); boot.mission=m; boot.spriteMaterial=material;
                EditorSceneManager.SaveScene(scene,scenePath);
            }
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};
            PlayerSettings.companyName="Tidebreak"; PlayerSettings.productName="TIDEBREAK"; PlayerSettings.bundleVersion="0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.tidebreak.seaandsky");
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.forceInternetPermission=false;
            AssetDatabase.SaveAssets();
            Debug.Log("TIDEBREAK setup complete. Open Bootstrap and press Play.");
        }
        [MenuItem("Tidebreak/Validate Project")]
        public static void Validate()
        {
            var m=AssetDatabase.LoadAssetAtPath<MissionDefinition>(Root+"Data/FirstContact.asset");
            if(!m||m.route.Length<2||m.sites.Length<1||m.waves.Length!=6) throw new System.InvalidOperationException("Mission content is missing; run Setup Project.");
            foreach(var wave in m.waves) if(wave.count<=0||wave.interval<=0||wave.enemy<0||wave.enemy>=m.enemies.Length) throw new System.InvalidOperationException("Invalid wave definition.");
            Debug.Log("TIDEBREAK mission data valid.");
        }
        [MenuItem("Tidebreak/Build Android APK")]
        public static void BuildAndroid()
        {
            Setup(); Validate();
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android)) throw new System.InvalidOperationException("Install Android Build Support for Unity 6000.3.6f1 through Unity Hub.");
            Directory.CreateDirectory("Builds/Android"); EditorUserBuildSettings.buildAppBundle=false;
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Root+"Scenes/Bootstrap.unity"},locationPathName="Builds/Android/Tidebreak.apk",target=BuildTarget.Android,options=BuildOptions.Development});
            if(result.summary.result!=BuildResult.Succeeded) throw new System.Exception("Android build failed: "+result.summary.result);
        }
    }
}
