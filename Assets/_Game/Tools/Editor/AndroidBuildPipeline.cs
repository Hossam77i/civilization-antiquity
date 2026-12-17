using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Tools.Editor
{
    public static class AndroidBuildPipeline
    {
        public const string OutputDirectory = "build/android_rc_real";
        public const string BundleVersion = "1.4.1";
        public const int BundleVersionCode = 1443;
        public const string ApkFileName = "com.civilization.antiquity-v1.4.1-release-candidate.apk";
        public const string AabFileName = "com.civilization.antiquity-v1.4.1-release-candidate.aab";
        public const string ScenePath = "Assets/Scenes/WorldScene.unity";

        private const string EnvKeystorePath = "CIV_ANDROID_KEYSTORE_PATH";
        private const string EnvKeystorePass = "CIV_ANDROID_KEYSTORE_PASS";
        private const string EnvKeyaliasName = "CIV_ANDROID_KEYALIAS_NAME";
        private const string EnvKeyaliasPass = "CIV_ANDROID_KEYALIAS_PASS";

        [MenuItem("Build/Build Android Release (ARM64 IL2CPP)")]
        public static void BuildAndroidApk()
        {
            BuildReleaseAndroid();
        }

        public static void BuildReleaseAndroid()
        {
            bool buildAab = HasCliFlag("-buildAab") || IsTruthyEnv("CIV_ANDROID_BUILD_AAB");
            bool requireReleaseSigning = buildAab || HasCliFlag("-requireReleaseSigning") || IsTruthyEnv("CIV_ANDROID_REQUIRE_RELEASE_SIGNING");
            ExecuteAndroidBuild(buildAppBundle: buildAab, requireReleaseSigning: requireReleaseSigning);
        }

        [MenuItem("Build/Build Android Store App Bundle (.aab, Requires Release Keystore)")]
        public static void BuildStoreAppBundle()
        {
            ExecuteAndroidBuild(buildAppBundle: true, requireReleaseSigning: true);
        }

        private static void ExecuteAndroidBuild(bool buildAppBundle, bool requireReleaseSigning)
        {
            Debug.Log($"[AndroidBuildPipeline] Starting Android Build (v{BundleVersion} b{BundleVersionCode}, format={(buildAppBundle ? "AAB" : "APK")}, requireReleaseSigning={requireReleaseSigning})...");

            // Configure SDK / NDK / JDK in EditorPrefs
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

            // Ensure runtime procedural shaders are always included in the build
            var graphicsSettingsObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.GraphicsSettings>("ProjectSettings/GraphicsSettings.asset");
            if (graphicsSettingsObj != null)
            {
                var serializedObj = new SerializedObject(graphicsSettingsObj);
                var arrayProp = serializedObj.FindProperty("m_AlwaysIncludedShaders");
                string[] shaderNames = new string[]
                {
                    "Custom/MobileCivilizationLit",
                    "Custom/MobileTerrainBlend",
                    "Custom/MobileNileWater"
                };

                foreach (var sName in shaderNames)
                {
                    var shader = Shader.Find(sName);
                    if (shader != null)
                    {
                        bool alreadyPresent = false;
                        for (int i = 0; i < arrayProp.arraySize; i++)
                        {
                            if (arrayProp.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                            {
                                alreadyPresent = true;
                                break;
                            }
                        }
                        if (!alreadyPresent)
                        {
                            int newIndex = arrayProp.arraySize;
                            arrayProp.InsertArrayElementAtIndex(newIndex);
                            arrayProp.GetArrayElementAtIndex(newIndex).objectReferenceValue = shader;
                            Debug.Log($"[AndroidBuildPipeline] Added always-included shader: {sName}");
                        }
                    }
                }
                serializedObj.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
            }

            // 1. Ensure output directory (preserving all prior APKs/AABs)
            if (!Directory.Exists(OutputDirectory))
            {
                Directory.CreateDirectory(OutputDirectory);
            }

            string customOutput = GetCliOrEnv("-outputArtifact", "CIV_ANDROID_OUTPUT_ARTIFACT");
            string artifactName = !string.IsNullOrWhiteSpace(customOutput)
                ? Path.GetFileName(customOutput.Trim())
                : (buildAppBundle ? AabFileName : ApkFileName);
            string fullOutputPath = Path.Combine(OutputDirectory, artifactName);

            // 2. Validate & Configure Keystore Signing (NEVER invent or silently reuse a placeholder keystore)
            if (!TryConfigureSigning(requireReleaseSigning, out string signingFailure))
            {
                Debug.LogError($"[AndroidBuildPipeline] RELEASE SIGNING VALIDATION FAILED: {signingFailure}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(2);
                }
                return;
            }

            // 3. Configure Player Settings for Android
            EditorUserBuildSettings.selectedBuildTargetGroup = BuildTargetGroup.Android;
            EditorUserBuildSettings.buildAppBundle = buildAppBundle;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.civilization.antiquity");
            PlayerSettings.productName = "Civilization: Antiquity";
            PlayerSettings.bundleVersion = BundleVersion;
            PlayerSettings.Android.bundleVersionCode = BundleVersionCode;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;

            // IL2CPP & ARM64 configuration
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Medium);

            // 4. Setup Scenes
            string[] scenes = new string[] { ScenePath };

            // 5. Build Player Options
            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = fullOutputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            Debug.Log($"[AndroidBuildPipeline] Building {(buildAppBundle ? "AAB" : "APK")} to: {fullOutputPath}");
            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            BuildSummary summary = report.summary;

            Debug.Log($"[AndroidBuildPipeline] Build result: {summary.result}");
            Debug.Log($"[AndroidBuildPipeline] Total time: {summary.totalTime.TotalSeconds:F1}s");
            Debug.Log($"[AndroidBuildPipeline] Total size: {summary.totalSize} bytes");
            Debug.Log($"[AndroidBuildPipeline] Total warnings: {summary.totalWarnings}");
            Debug.Log($"[AndroidBuildPipeline] Total errors: {summary.totalErrors}");

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[AndroidBuildPipeline] BUILD SUCCEEDED!");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[AndroidBuildPipeline] BUILD FAILED with {summary.totalErrors} errors.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static bool TryConfigureSigning(bool requireReleaseSigning, out string failureReason)
        {
            failureReason = string.Empty;
            string keystorePath = GetCliOrEnv("-keystorePath", EnvKeystorePath);
            string keystorePass = GetCliOrEnv("-keystorePass", EnvKeystorePass);
            string keyaliasName = GetCliOrEnv("-keyaliasName", EnvKeyaliasName);
            string keyaliasPass = GetCliOrEnv("-keyaliasPass", EnvKeyaliasPass);

            bool anyProvided = !string.IsNullOrWhiteSpace(keystorePath) ||
                               !string.IsNullOrWhiteSpace(keystorePass) ||
                               !string.IsNullOrWhiteSpace(keyaliasName) ||
                               !string.IsNullOrWhiteSpace(keyaliasPass);

            if (!anyProvided)
            {
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = string.Empty;
                PlayerSettings.Android.keystorePass = string.Empty;
                PlayerSettings.Android.keyaliasName = string.Empty;
                PlayerSettings.Android.keyaliasPass = string.Empty;

                if (requireReleaseSigning)
                {
                    failureReason =
                        $"Store/release signing requires explicit production keystore credentials via CLI (-keystorePath/-keystorePass/-keyaliasName/-keyaliasPass) " +
                        $"or env vars ({EnvKeystorePath}, {EnvKeystorePass}, {EnvKeyaliasName}, {EnvKeyaliasPass}). Refusing to fall back to Android Debug or invent a keystore.";
                    return false;
                }

                Debug.Log(
                    "[AndroidBuildPipeline] NOTICE: No explicit production keystore provided via CLI/env vars. " +
                    "Proceeding with internal debug-signed APK for local device testing only (NOT store-submittable).");
                return true;
            }

            if (string.IsNullOrWhiteSpace(keystorePath) ||
                string.IsNullOrWhiteSpace(keystorePass) ||
                string.IsNullOrWhiteSpace(keyaliasName) ||
                string.IsNullOrWhiteSpace(keyaliasPass))
            {
                failureReason = "Incomplete keystore credentials: all four of keystorePath, keystorePass, keyaliasName, and keyaliasPass must be provided.";
                return false;
            }

            string resolvedPath = Path.GetFullPath(keystorePath.Trim());
            string fileNameLower = Path.GetFileName(resolvedPath).ToLowerInvariant();
            if (fileNameLower == "debug.keystore" || fileNameLower == "rc_release.keystore")
            {
                failureReason = $"Rejected disallowed/placeholder keystore '{fileNameLower}'. Provide an authentic production upload/release keystore.";
                return false;
            }

            if (!File.Exists(resolvedPath))
            {
                failureReason = $"Specified keystore file does not exist: '{resolvedPath}'.";
                return false;
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = resolvedPath;
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasName = keyaliasName.Trim();
            PlayerSettings.Android.keyaliasPass = keyaliasPass;
            Debug.Log($"[AndroidBuildPipeline] Configured explicit production keystore '{resolvedPath}' (alias='{keyaliasName.Trim()}').");
            return true;
        }

        private static bool HasCliFlag(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static string GetCliOrEnv(string cliFlag, string envVar)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], cliFlag, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return Environment.GetEnvironmentVariable(envVar) ?? string.Empty;
        }

        private static bool IsTruthyEnv(string envVar)
        {
            string val = Environment.GetEnvironmentVariable(envVar);
            return string.Equals(val, "1", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(val, "true", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(val, "yes", StringComparison.OrdinalIgnoreCase);
        }
    }
}
