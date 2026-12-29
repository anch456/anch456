using System.IO;
using DetectiveFiles.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace DetectiveFiles.Editor
{
    public static class Phase1ProjectSetup
    {
        const string ScenePath = "Assets/DetectiveFiles/Scenes/Boot.unity";
        const string ThemePath = "Assets/DetectiveFiles/UI/DetectiveTheme.uss";
        const string PanelPath = "Assets/DetectiveFiles/UI/DetectivePanelSettings.asset";

        [MenuItem("Detective Files/Setup Phase 1")]
        public static void SetupFromMenu()
        {
            Run();
        }

        public static void Run()
        {
            Directory.CreateDirectory("Assets/DetectiveFiles/Scenes");
            Directory.CreateDirectory("Assets/DetectiveFiles/UI");

            PlayerSettings.companyName = "Night Desk";
            PlayerSettings.productName = "Detective Files: Hidden Truth";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

            AssetDatabase.ImportAsset(ThemePath, ImportAssetOptions.ForceUpdate);
            var theme = AssetDatabase.LoadAssetAtPath<StyleSheet>(ThemePath);
            if (theme == null)
                throw new System.InvalidOperationException("Detective theme stylesheet failed to import.");
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1920, 1080);
                panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                panel.match = 0.5f;
                AssetDatabase.CreateAsset(panel, PanelPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.078f, 0.090f, 0.110f);
            cameraObject.AddComponent<AudioListener>();
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = false;

            var lightObject = new GameObject("Desk Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.77f, 0.70f, 0.55f);
            light.intensity = 0.35f;
            lightObject.transform.rotation = Quaternion.Euler(42f, -30f, 0f);

            var bootstrapObject = new GameObject("GameBootstrap");
            bootstrapObject.AddComponent<PanelRenderer>();
            var bootstrap = bootstrapObject.AddComponent<GameBootstrap>();
            bootstrap.AssignPresentation(theme, panel);
            EditorUtility.SetDirty(bootstrap);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("Boot scene could not be saved.");
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            MobileAssetOptimizer.Optimize();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Detective Files Phase 1 setup complete.");
        }
    }
}
