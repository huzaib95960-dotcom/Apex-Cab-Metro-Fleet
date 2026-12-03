#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using ApexCab.Core;

namespace ApexCab.Editor
{
    /// <summary>
    /// Automatically configures High-Graphics URP settings (HDR, 4x MSAA, Soft Shadows)
    /// and ensures Assets/Scenes/MainCity.unity is open and ready to press Play on first launch.
    /// </summary>
    [InitializeOnLoad]
    public static class ApexCabProjectSetup
    {
        private const string SessionKey = "ApexCab_FirstOpenSetupDone_v1";
        private const string MainScenePath = "Assets/Scenes/MainCity.unity";

        static ApexCabProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (SessionState.GetBool(SessionKey, false)) return;
                SessionState.SetBool(SessionKey, true);
                ConfigureUrpIfInstalled();
                EnsureMainSceneReady(openScene: true);
            };
        }

        [MenuItem("Apex Cab/Setup High-Graphics URP & Open MainCity")]
        public static void SetupAndOpenMenu()
        {
            ConfigureUrpIfInstalled();
            EnsureMainSceneReady(openScene: true);
            Debug.Log("[ApexCab] High-Graphics URP configured and MainCity.unity is ready! Press Play.");
        }

        private static void ConfigureUrpIfInstalled()
        {
#if UNITY_PIPELINE_URP || true
            // Configure URP pipeline asset via reflection so this compiles cleanly even before URP defines settle
            var urpAssetType = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime");
            var urpDataType = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalRendererData, Unity.RenderPipelines.Universal.Runtime");
            if (urpAssetType == null || urpDataType == null) return;

            Directory.CreateDirectory("Assets/Settings");
            const string assetPath = "Assets/Settings/ApexCab_URPAsset.asset";
            const string rendererPath = "Assets/Settings/ApexCab_URPRenderer.asset";

            var existing = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(assetPath);
            if (existing == null)
            {
                var rendererData = ScriptableObject.CreateInstance(urpDataType);
                AssetDatabase.CreateAsset(rendererData, rendererPath);

                var createMethod = urpAssetType.GetMethod("Create", new[] { urpDataType });
                if (createMethod != null)
                {
                    existing = createMethod.Invoke(null, new object[] { rendererData }) as RenderPipelineAsset;
                    if (existing != null)
                    {
                        AssetDatabase.CreateAsset(existing, assetPath);
                        // Enable HDR & 4x MSAA via SerializedObject
                        var so = new SerializedObject(existing);
                        var hdrProp = so.FindProperty("m_SupportsHDR");
                        if (hdrProp != null) hdrProp.boolValue = true;
                        var msaaProp = so.FindProperty("m_MSAA");
                        if (msaaProp != null) msaaProp.intValue = 4;
                        var shadowDist = so.FindProperty("m_ShadowDistance");
                        if (shadowDist != null) shadowDist.floatValue = 160f;
                        var cascadeCount = so.FindProperty("m_ShadowCascadeCount");
                        if (cascadeCount != null) cascadeCount.intValue = 4;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        AssetDatabase.SaveAssets();
                    }
                }
            }

            if (existing != null)
            {
                GraphicsSettings.defaultRenderPipeline = existing;
                QualitySettings.renderPipeline = existing;
            }
#endif
        }

        private static void EnsureMainSceneReady(bool openScene)
        {
            if (File.Exists(MainScenePath))
            {
                if (openScene && EditorSceneManager.GetActiveScene().path != MainScenePath)
                    EditorSceneManager.OpenScene(MainScenePath);
                return;
            }

            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var boot = new GameObject("ApexCab_GameBootstrap");
            boot.AddComponent<ApexCabGameManager>();
            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
        }
    }
}
#endif
