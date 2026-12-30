using System.IO;
using Mumbai.Core;
using Mumbai.Gameplay;
using Mumbai.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Mumbai.Editor
{
    /// <summary>
    /// One-click & batchmode Unity 6 LTS project setup tool.
    /// Generates real version-matched URP Pipeline Assets (Low/Medium/High/Ultra),
    /// configures Android ARM64 IL2CPP + Vulkan/GLES3 + App Icon, builds persistent
    /// MainMenu.unity & MumbaiCity.unity scenes, and sets EditorBuildSettings.
    /// </summary>
    public static class MumbaiProjectBuilder
    {
        private const string SettingsDir = "Assets/Settings";
        private const string ScenesDir = "Assets/Scenes";

        [MenuItem("Mumbai/1. Build Entire Project (URP + Scenes + Android Config)")]
        public static void BuildEntireProject()
        {
            EnsureFolders();
            ConfigurePlayerAndAndroidSettings();
            CreateUrpQualityAssets();
            BuildMainMenuScene();
            BuildCityScene();
            ConfigureBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MumbaiProjectBuilder] Complete Unity 6 LTS URP project setup succeeded!");
        }

        private static void EnsureFolders()
        {
            Directory.CreateDirectory(SettingsDir);
            Directory.CreateDirectory(ScenesDir);
            Directory.CreateDirectory("Builds/Android");
        }

        public static void ConfigurePlayerAndAndroidSettings()
        {
            PlayerSettings.companyName = "MumbaiDreamsStudio";
            PlayerSettings.productName = "Mumbai - City of Dreams";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.mumbaidreams.cityofdreams");

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.gcIncremental = true;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.PreferExternal;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            // Bind generated app icon
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Textures/UI/Mumbai_AppIcon.jpg");
            if (icon != null)
            {
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
                var iconKinds = PlayerSettings.GetSupportedIconKindsForPlatform(BuildTargetGroup.Android);
                if (iconKinds.Length > 0)
                {
                    int[] sizes = PlayerSettings.GetIconSizesForTargetGroup(BuildTargetGroup.Android, iconKinds[0]);
                    var icons = new Texture2D[sizes.Length];
                    for (int i = 0; i < sizes.Length; i++) icons[i] = icon;
                    PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, icons, iconKinds[0]);
                }
            }
        }

        private static void CreateUrpQualityAssets()
        {
            var rendererAsset = ScriptableObject.CreateInstance<UniversalRendererData>();
            rendererAsset.name = "MumbaiUniversalRenderer";
            string rendererPath = $"{SettingsDir}/MumbaiUniversalRenderer.asset";
            AssetDatabase.CreateAsset(rendererAsset, rendererPath);

            var profiles = new[] {
                (name: "Low", scale: 0.72f, shadowDist: 32f, cascades: 1, msaa: 1, hdr: false, shadowRes: 512),
                (name: "Medium", scale: 0.85f, shadowDist: 68f, cascades: 2, msaa: 1, hdr: false, shadowRes: 1024),
                (name: "High", scale: 1.0f, shadowDist: 115f, cascades: 2, msaa: 2, hdr: true, shadowRes: 2048),
                (name: "Ultra", scale: 1.0f, shadowDist: 175f, cascades: 4, msaa: 4, hdr: true, shadowRes: 2048),
            };

            UniversalRenderPipelineAsset mediumAsset = null;
            for (int i = 0; i < profiles.Length; i++)
            {
                var p = profiles[i];
                var urp = UniversalRenderPipelineAsset.Create(rendererAsset);
                urp.name = $"MumbaiURP_{p.name}";
                urp.renderScale = p.scale;
                urp.shadowDistance = p.shadowDist;
                urp.shadowCascadeCount = p.cascades;
                urp.msaaSampleCount = p.msaa;
                urp.supportsHDR = p.hdr;
                urp.mainLightShadowmapResolution = p.shadowRes;
                urp.supportsSoftShadows = i >= 1;
                urp.additionalLightsRenderingMode = LightRenderingMode.PerPixel;
                urp.maxAdditionalLightsCount = i == 0 ? 1 : (i == 1 ? 2 : 4);

                string assetPath = $"{SettingsDir}/MumbaiURP_{p.name}.asset";
                AssetDatabase.CreateAsset(urp, assetPath);

                if (i < QualitySettings.names.Length)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = urp;
                }
                if (i == 1) mediumAsset = urp;
            }

            if (mediumAsset != null)
                GraphicsSettings.defaultRenderPipeline = mediumAsset;
            QualitySettings.SetQualityLevel(1, true);
        }

        private static void BuildMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.063f, 0.071f, 0.086f);
            camGO.AddComponent<AudioListener>();

            var menuGO = new GameObject("MainMenuController");
            menuGO.AddComponent<MainMenuUI>();

            var gmGO = new GameObject("GameManager");
            gmGO.AddComponent<GameManager>();

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/{GameConstants.SceneMainMenu}.unity");
        }

        private static void BuildCityScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sunGO = new GameObject("Directional Light (Sun)");
            var sun = sunGO.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.68f, 0.36f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sunGO.transform.rotation = Quaternion.Euler(14f, -110f, 0f);

            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            camGO.transform.position = new Vector3(-99f, 5.5f, -168f);
            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.75f, 0.45f, 0.25f);
            camGO.AddComponent<AudioListener>();

            var bootGO = new GameObject("MumbaiWorldBootstrap");
            bootGO.AddComponent<MumbaiWorldBootstrap>();

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/{GameConstants.SceneCity}.unity");
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{ScenesDir}/{GameConstants.SceneMainMenu}.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/{GameConstants.SceneCity}.unity", true)
            };
        }
    }
}
