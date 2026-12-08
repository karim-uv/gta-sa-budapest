using System.IO;
using System.Linq;
using CesiumForUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GangsterNeni.EditorTools
{
    // Deterministic, batch-mode-safe world builder. Never hand-edit the scene YAML: re-run this.
    public static class BuildWorld
    {
        const string ScenePath = "Assets/Scenes/Budapest.unity";

        [MenuItem("Tools/Gangster Neni/Build World")]
        public static void Build()
        {
            EnsureLayers();
            EnsureURP();
            EnsureMissionAsset();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera"); cam.tag = "MainCamera"; var c = cam.AddComponent<Camera>(); c.farClipPlane = 30000; cam.AddComponent<AudioListener>(); cam.AddComponent<UniversalAdditionalCameraData>();
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(9, 228, 0);
            var geo = new GameObject("CesiumGeoreference").AddComponent<CesiumGeoreference>();
            geo.SetOriginLongitudeLatitudeHeight(Geo.OriginLon, Geo.OriginLat, Geo.OriginHeight);
            var tsGo = new GameObject("Google Photorealistic 3D Tiles"); tsGo.transform.SetParent(geo.transform, false); tsGo.layer = 8;
            var ts = tsGo.AddComponent<Cesium3DTileset>(); ts.tilesetSource = CesiumDataSource.FromCesiumIon; ts.ionAssetID = 2275207; ts.showCreditsOnScreen = true;
            new GameObject("Game").AddComponent<Game>();
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "Devin x Unity Budapest"; PlayerSettings.productName = "Gangster Neni Budapest";
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.runInBackground = true; PlayerSettings.defaultIsNativeResolution = true; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            AssetDatabase.SaveAssets();
            Debug.Log("[GN] Build World done: " + ScenePath);
        }

        static void EnsureLayers()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            string[] names = { "Tiles", "Roads", "Walls", "Vehicle", "Player", "Ped" };
            for (int i = 0; i < names.Length; i++) layers.GetArrayElementAtIndex(8 + i).stringValue = names[i];
            tm.ApplyModifiedProperties();
        }

        static void EnsureURP()
        {
            Directory.CreateDirectory("Assets/Settings");
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/GN_URP.asset");
            if (!urp)
            {
                var rd = ScriptableObject.CreateInstance<UniversalRendererData>();
                rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(rd, "Assets/Settings/GN_Renderer.asset");
                urp = UniversalRenderPipelineAsset.Create(rd);
                urp.supportsHDR = true; urp.shadowDistance = 250f; urp.msaaSampleCount = 2;
                AssetDatabase.CreateAsset(urp, "Assets/Settings/GN_URP.asset");
            }
            GraphicsSettings.defaultRenderPipeline = urp;
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = urp; }
            var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var arr = gs.FindProperty("m_AlwaysIncludedShaders");
            foreach (var sn in new[] { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit", "Universal Render Pipeline/Particles/Unlit", "Skybox/Procedural", "GUI/Text Shader" })
            {
                var sh = Shader.Find(sn); if (!sh) continue; bool has = false;
                for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) has = true;
                if (!has) { arr.InsertArrayElementAtIndex(arr.arraySize); arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh; }
            }
            gs.ApplyModifiedProperties();
        }

        static void EnsureMissionAsset()
        {
            Directory.CreateDirectory("Assets/GangsterNeni/Resources/Missions");
            const string p = "Assets/GangsterNeni/Resources/Missions/Cukor.asset";
            AssetDatabase.DeleteAsset(p);
            AssetDatabase.CreateAsset(Missions.BuildSugar(), p);
        }

        public static void PlayNow()
        {
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        [MenuItem("Tools/Gangster Neni/Play Auto Demo")]
        public static void PlayAutoDemo()
        {
            PlayerPrefs.SetInt("GN_AutoDemo", 1); PlayerPrefs.Save();
            if (!EditorApplication.isPlaying) PlayNow();
        }

        static string[] Scenes => new[] { ScenePath };

        [MenuItem("Tools/Gangster Neni/Build Mac (Mono)")]
        public static void BuildMac() => Report(BuildPipeline.BuildPlayer(Scenes, "Builds/Mac/GangsterNeniBudapest.app", BuildTarget.StandaloneOSX, BuildOptions.None));
        [MenuItem("Tools/Gangster Neni/Build Windows")]
        public static void BuildWin() => Report(BuildPipeline.BuildPlayer(Scenes, "Builds/Win/GangsterNeniBudapest.exe", BuildTarget.StandaloneWindows64, BuildOptions.None));
        static void Report(UnityEditor.Build.Reporting.BuildReport r) { Debug.Log("[GN] Build " + r.summary.result + " " + r.summary.outputPath + " " + r.summary.totalSize / 1048576 + "MB"); if (Application.isBatchMode && r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1); }
    }
}
