using System;
using System.IO;
using System.Linq;
using Game.MerchantSlice;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tools.Editor
{
    /// <summary>
    /// Dedicated build pipeline for the Civilization: Antiquity — 3D Merchant Vertical Slice.
    /// Outputs strictly to build/merchant_vertical_slice/ without modifying WorldScene.unity,
    /// EditorBuildSettings, or existing v1.4.1 (build 1443) release artifacts.
    /// </summary>
    public static class MerchantSliceBuildPipeline
    {
        public const string ScenePath = "Assets/Scenes/MerchantVerticalSlice.unity";
        public const string RootOutputDirectory = "build/merchant_vertical_slice";
        public const string WindowsOutputDirectory = "build/merchant_vertical_slice/Windows";
        public const string WindowsExeName = "CivilizationAntiquityMerchant.exe";
        public const string AndroidOutputDirectory = "build/merchant_vertical_slice/Android";
        public const string AndroidApkName = "CivilizationAntiquity-MerchantSlice.apk";

        [MenuItem("Build/Merchant Vertical Slice/Create or Update Scene")]
        public static void CreateOrUpdateScene()
        {
            ConfigureAudioImportSettings();
            EnsureMerchantPlayerAnimator();

            string sceneDir = Path.GetDirectoryName(ScenePath);
            if (!string.IsNullOrEmpty(sceneDir) && !Directory.Exists(sceneDir))
            {
                Directory.CreateDirectory(sceneDir);
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("MerchantSliceRoot");
            root.AddComponent<MerchantSliceBootstrap>();

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.66f, 0.82f, 0.94f, 1f);
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 800f;
            cam.fieldOfView = 58f;
            camGo.transform.position = new Vector3(-24f, 8f, -12f);
            camGo.transform.LookAt(new Vector3(-16f, 2f, 10f));
            camGo.AddComponent<AudioListener>();

            // Set clean Bronze Age daytime sky ambient defaults; MerchantWorldBuilder refines sun/fog at runtime.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.56f, 0.48f);

            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[MerchantSliceBuildPipeline] Scene saved={saved} at {ScenePath}");
            if (!saved)
            {
                throw new InvalidOperationException($"Failed to save scene at {ScenePath}");
            }
        }

        private static void ConfigureAudioImportSettings()
        {
            const string audioRoot = "Assets/Resources/Audio";
            if (!Directory.Exists(audioRoot)) return;

            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { audioRoot });
            int updated = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                string norm = path.Replace('\\', '/');
                bool isLongLoop = norm.Contains("/Music/")
                                  || norm.Contains("/Ambience/")
                                  || norm.Contains("/Water/NileFlow")
                                  || norm.Contains("/Water/FloodSurge")
                                  || norm.Contains("/Settlement/MarketBazaar")
                                  || norm.Contains("/Settlement/CrowdMurmur");

                AudioClipLoadType targetLoad = isLongLoop
                    ? AudioClipLoadType.CompressedInMemory
                    : AudioClipLoadType.DecompressOnLoad;
                float targetQuality = isLongLoop ? 0.50f : 0.60f;

                var settings = importer.defaultSampleSettings;
                bool changed = settings.loadType != targetLoad
                               || settings.compressionFormat != AudioCompressionFormat.Vorbis
                               || Mathf.Abs(settings.quality - targetQuality) > 0.02f;

                if (changed)
                {
                    settings.loadType = targetLoad;
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    settings.quality = targetQuality;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                    updated++;
                }
            }
            if (updated > 0)
            {
                Debug.Log($"[MerchantSliceBuildPipeline] Updated AudioImporter settings for {updated} CC0 clips.");
            }
        }

        private static void EnsureMerchantPlayerAnimator()
        {
            const string sourceController = "Assets/Animations/CitizenMale.controller";
            const string targetController = "Assets/Resources/MerchantPlayerAnimator.controller";
            const string characterFbx = "Assets/Characters/Quaternius/CitizenMale_Linen.fbx";

            if (!File.Exists(sourceController)) return;

            if (!File.Exists(targetController))
            {
                AssetDatabase.CopyAsset(sourceController, targetController);
                AssetDatabase.ImportAsset(targetController);
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(targetController);
            if (controller == null || controller.layers.Length == 0) return;

            if (!controller.parameters.Any(p => p.name == "IsSeated"))
            {
                controller.AddParameter("IsSeated", AnimatorControllerParameterType.Bool);
            }

            AnimationClip sitClip = AssetDatabase.LoadAllAssetsAtPath(characterFbx)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => c.name.IndexOf("Man_Sitting", StringComparison.OrdinalIgnoreCase) >= 0);

            if (sitClip == null)
            {
                Debug.LogWarning($"[MerchantSliceBuildPipeline] Seated animation clip not found in {characterFbx}");
                return;
            }

            var sm = controller.layers[0].stateMachine;
            ChildAnimatorState? existingSit = sm.states.Cast<ChildAnimatorState?>()
                .FirstOrDefault(s => s.HasValue && s.Value.state.name == "Sit");

            AnimatorState sitState = existingSit.HasValue ? existingSit.Value.state : sm.AddState("Sit");
            sitState.motion = sitClip;

            bool hasAnyToSit = sm.anyStateTransitions.Any(t => t.destinationState == sitState);
            if (!hasAnyToSit)
            {
                var tEnter = sm.AddAnyStateTransition(sitState);
                tEnter.hasExitTime = false;
                tEnter.duration = 0.12f;
                tEnter.canTransitionToSelf = false;
                tEnter.AddCondition(AnimatorConditionMode.If, 0f, "IsSeated");
            }

            AnimatorState idleState = sm.defaultState ?? sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Idle");
            if (idleState != null && !sitState.transitions.Any(t => t.destinationState == idleState))
            {
                var tExit = sitState.AddTransition(idleState);
                tExit.hasExitTime = false;
                tExit.duration = 0.12f;
                tExit.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSeated");
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[MerchantSliceBuildPipeline] Verified MerchantPlayerAnimator with seated clip '{sitClip.name}'.");
        }

        [MenuItem("Build/Merchant Vertical Slice/Build Windows (Win64 Mono)")]
        public static void BuildWindowsPlayer()
        {
            CreateOrUpdateScene();
            bool ok = ExecuteWindowsBuild();
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        [MenuItem("Build/Merchant Vertical Slice/Build Android (ARM64 IL2CPP)")]
        public static void BuildAndroidApk()
        {
            CreateOrUpdateScene();
            bool ok = ExecuteAndroidBuild();
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        [MenuItem("Build/Merchant Vertical Slice/Build All Platforms (Windows + Android)")]
        public static void BuildAllPlatforms()
        {
            CreateOrUpdateScene();
            bool winOk = ExecuteWindowsBuild();
            bool andOk = ExecuteAndroidBuild();
            if (Application.isBatchMode)
            {
                EditorApplication.Exit((winOk && andOk) ? 0 : 1);
            }
        }

        private static bool ExecuteWindowsBuild()
        {
            Directory.CreateDirectory(WindowsOutputDirectory);
            string fullOutputPath = Path.Combine(WindowsOutputDirectory, WindowsExeName);

            var prevBackend = PlayerSettings.GetScriptingBackend(BuildTargetGroup.Standalone);
            var prevArch = EditorUserBuildSettings.selectedStandaloneTarget;
            try
            {
                EditorUserBuildSettings.selectedBuildTargetGroup = BuildTargetGroup.Standalone;
                EditorUserBuildSettings.selectedStandaloneTarget = BuildTarget.StandaloneWindows64;
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = fullOutputPath,
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.None
                };

                Debug.Log($"[MerchantSliceBuildPipeline] Building Windows x64 player to: {fullOutputPath}");
                BuildReport report = BuildPipeline.BuildPlayer(options);
                LogSummary("Windows", report.summary);
                return report.summary.result == BuildResult.Succeeded;
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, prevBackend);
                EditorUserBuildSettings.selectedStandaloneTarget = prevArch;
            }
        }

        private static bool ExecuteAndroidBuild()
        {
            Directory.CreateDirectory(AndroidOutputDirectory);
            string fullOutputPath = Path.Combine(AndroidOutputDirectory, AndroidApkName);

            string sdkPath = "/home/aclies/Android/Sdk";
            string ndkPath = "/home/aclies/Android/Sdk/ndk/23.1.7779620";
            string jdkPath = "/opt/Unity/Editor/2022.3.40f1/Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK";

            EditorPrefs.SetString("AndroidSdkRoot", sdkPath);
            EditorPrefs.SetString("AndroidNdkRootR23B", ndkPath);
            EditorPrefs.SetString("AndroidNdkRoot", ndkPath);
            EditorPrefs.SetString("Jdk11Path", jdkPath);
            EditorPrefs.SetString("JdkPath", jdkPath);
            EditorPrefs.SetBool("JdkUseEmbedded", true);
            EditorPrefs.SetBool("SdkUseEmbedded", false);
            EditorPrefs.SetBool("NdkUseEmbedded", false);

            var prevBundleSetting = EditorUserBuildSettings.buildAppBundle;
            var prevSubtarget = EditorUserBuildSettings.androidBuildSubtarget;
            var prevCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            try
            {
                EditorUserBuildSettings.selectedBuildTargetGroup = BuildTargetGroup.Android;
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
                PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Medium);

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = fullOutputPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None
                };

                Debug.Log($"[MerchantSliceBuildPipeline] Building Android ARM64 APK to: {fullOutputPath}");
                BuildReport report = BuildPipeline.BuildPlayer(options);
                LogSummary("Android", report.summary);
                return report.summary.result == BuildResult.Succeeded;
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = prevBundleSetting;
                EditorUserBuildSettings.androidBuildSubtarget = prevSubtarget;
                PlayerSettings.Android.useCustomKeystore = prevCustomKeystore;
            }
        }

        private static void LogSummary(string label, BuildSummary summary)
        {
            Debug.Log($"[MerchantSliceBuildPipeline] {label} result={summary.result}, time={summary.totalTime.TotalSeconds:F1}s, size={summary.totalSize} bytes, warnings={summary.totalWarnings}, errors={summary.totalErrors}");
        }
    }
}
