#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Tools.Editor
{
    public static class VisualAssetInspectAndUrpFix
    {
        public static void RunUrpFixAndInspectAssets()
        {
            FixUrpAndQualitySettings();
            ConfigureTextures();
            InspectImportedModels();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VisualRebuild] UrpFixAndInspect completed.");
        }

        public static void FixUrpAndQualitySettings()
        {
            var urpType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime");
            var rendererDataType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRendererData, Unity.RenderPipelines.Universal.Runtime");
            if (urpType == null || rendererDataType == null)
            {
                Debug.LogError("[VisualRebuild] URP types not found!");
                return;
            }

            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
                AssetDatabase.CreateFolder("Assets", "Settings");

            string rendererPath = "Assets/Settings/URP-Renderer.asset";
            string pipelinePath = "Assets/Settings/URP-Mobile.asset";

            // Copy the official URP Package default UniversalRendererData & PostProcessData references cleanly!
            string pkgRendererPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/UniversalRendererData.asset";
            var pkgRenderer = AssetDatabase.LoadAssetAtPath<ScriptableObject>(pkgRendererPath);
            if (pkgRenderer != null)
            {
                AssetDatabase.DeleteAsset(rendererPath);
                AssetDatabase.CopyAsset(pkgRendererPath, rendererPath);
            }
            else
            {
                var rData = ScriptableObject.CreateInstance(rendererDataType);
                AssetDatabase.DeleteAsset(rendererPath);
                AssetDatabase.CreateAsset(rData, rendererPath);
            }

            var rendererAsset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(rendererPath);
            // Ensure ResourceReloader reloads any package shader references on rendererAsset
            var reloaderType = Type.GetType("UnityEngine.Rendering.Universal.ResourceReloader, Unity.RenderPipelines.Universal.Runtime")
                            ?? Type.GetType("UnityEditor.Rendering.Universal.ResourceReloader, Unity.RenderPipelines.Universal.Editor")
                            ?? Type.GetType("UnityEngine.Rendering.ResourceReloader, Unity.RenderPipelines.Core.Runtime");
            var pkgPathField = urpType.GetProperty("packagePath", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            string pkgPath = pkgPathField?.GetValue(null) as string ?? "Packages/com.unity.render-pipelines.universal";
            if (reloaderType != null && rendererAsset != null)
            {
                var reload = reloaderType.GetMethod("ReloadAllNullIn", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                reload?.Invoke(null, new object[] { rendererAsset, pkgPath });
            }

            var createMethod = urpType.GetMethod("Create", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            var urpAsset = createMethod.Invoke(null, new object[] { rendererAsset }) as RenderPipelineAsset;
            AssetDatabase.DeleteAsset(pipelinePath);
            AssetDatabase.CreateAsset(urpAsset, pipelinePath);
            urpAsset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(pipelinePath);

            // Configure mobile URP quality properties cleanly via SerializedObject
            if (urpAsset != null)
            {
                var so = new SerializedObject(urpAsset);
                SetProp(so, "m_MainLightRenderingMode", 1); // PerPixel
                SetProp(so, "m_MainLightShadowsSupported", 1);
                SetProp(so, "m_MainLightShadowmapResolution", 2048);
                SetProp(so, "m_AdditionalLightsRenderingMode", 1);
                SetProp(so, "m_AdditionalLightsPerObjectLimit", 4);
                SetProp(so, "m_ShadowDistance", 180f);
                SetProp(so, "m_ShadowCascadeCount", 2);
                SetProp(so, "m_SoftShadowsSupported", 1);
                SetProp(so, "m_SoftShadowQuality", 1);
                SetProp(so, "m_SupportsHDR", 0); // LDR Crisp Mobile + Zero RenderTarget Blit issues on emulators/phones
                SetProp(so, "m_MSAA", 2);
                SetProp(so, "m_RenderScale", 1.0f);
                SetProp(so, "m_UseSRPBatcher", 1);
                SetProp(so, "m_RequireDepthTexture", 1);
                SetProp(so, "m_RequireOpaqueTexture", 0);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(urpAsset);
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            // Ensure QualitySettings has valid levels and assigns urpAsset to every level
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }
            QualitySettings.SetQualityLevel(Mathf.Min(1, QualitySettings.names.Length - 1), true);

            // Fix QualitySettings Android default index in YAML safely via SerializedObject
            var qsObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/QualitySettings.asset");
            if (qsObj != null)
            {
                var qso = new SerializedObject(qsObj);
                var perPlat = qso.FindProperty("m_PerPlatformDefaultQuality");
                if (perPlat != null && perPlat.isArray)
                {
                    for (int i = 0; i < perPlat.arraySize; i++)
                    {
                        var el = perPlat.GetArrayElementAtIndex(i);
                        var first = el.FindPropertyRelative("first");
                        var second = el.FindPropertyRelative("second");
                        if (first != null && second != null && second.intValue >= QualitySettings.names.Length)
                        {
                            second.intValue = Mathf.Max(0, QualitySettings.names.Length - 1);
                        }
                    }
                }
                qso.ApplyModifiedProperties();
            }

            // Ensure core & custom shaders are always included in release APK
            var gsAsset = AssetDatabase.LoadAssetAtPath<GraphicsSettings>("ProjectSettings/GraphicsSettings.asset");
            if (gsAsset != null)
            {
                var gso = new SerializedObject(gsAsset);
                var arr = gso.FindProperty("m_AlwaysIncludedShaders");
                string[] alwaysShaders = {
                    "Universal Render Pipeline/Lit",
                    "Universal Render Pipeline/Simple Lit",
                    "Universal Render Pipeline/Unlit",
                    "Universal Render Pipeline/Particles/Unlit",
                    "UI/Default",
                    "Sprites/Default",
                    "Custom/MobileCivilizationLit",
                    "Custom/MobileTerrainBlend",
                    "Custom/MobileNileWater"
                };
                foreach (var sName in alwaysShaders)
                {
                    var s = Shader.Find(sName);
                    if (s == null) { Debug.LogWarning($"[VisualRebuild] Shader missing: {sName}"); continue; }
                    bool exists = false;
                    for (int i = 0; i < arr.arraySize; i++)
                    {
                        if (arr.GetArrayElementAtIndex(i).objectReferenceValue == s) { exists = true; break; }
                    }
                    if (!exists)
                    {
                        int idx = arr.arraySize;
                        arr.InsertArrayElementAtIndex(idx);
                        arr.GetArrayElementAtIndex(idx).objectReferenceValue = s;
                    }
                }
                gso.ApplyModifiedProperties();
            }

            Debug.Log("[VisualRebuild] URP Pipeline, Renderer, QualitySettings, and AlwaysIncludedShaders repaired.");
        }

        private static void SetProp(SerializedObject so, string name, int val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = val;
        }
        private static void SetProp(SerializedObject so, string name, float val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.floatValue = val;
        }

        public static void ConfigureTextures()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art", "Assets/Characters" });
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                bool changed = false;
                if (path.EndsWith("_nor_gl.jpg", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith("_nor_gl.png", StringComparison.OrdinalIgnoreCase) ||
                    path.IndexOf("normal", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (ti.textureType != TextureImporterType.NormalMap)
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        changed = true;
                    }
                }
                else if (path.StartsWith("Assets/Art/UI/", StringComparison.OrdinalIgnoreCase))
                {
                    if (ti.textureType != TextureImporterType.Sprite)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        ti.spriteImportMode = SpriteImportMode.Single;
                        ti.mipmapEnabled = false;
                        changed = true;
                    }
                }
                else if (path.IndexOf("colormap", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         path.IndexOf("hexagons_", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (ti.wrapMode != TextureWrapMode.Clamp)
                    {
                        ti.wrapMode = TextureWrapMode.Clamp;
                        changed = true;
                    }
                }

                if (ti.maxTextureSize > 1024 && path.Contains("TerrainTextures"))
                {
                    ti.maxTextureSize = 1024;
                    changed = true;
                }

                if (changed) ti.SaveAndReimport();
            }
            Debug.Log($"[VisualRebuild] Configured {guids.Length} imported textures.");
        }

        public static void InspectImportedModels()
        {
            var sb = new StringBuilder();
            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Art", "Assets/Characters" });
            sb.AppendLine($"=== MODEL INSPECTION ({modelGuids.Length} models) ===");
            foreach (var guid in modelGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;

                Bounds b = new Bounds(Vector3.zero, Vector3.zero);
                bool hasBounds = false;
                var renderers = go.GetComponentsInChildren<Renderer>(true);
                int submeshes = 0;
                foreach (var r in renderers)
                {
                    if (!hasBounds) { b = r.bounds; hasBounds = true; }
                    else b.Encapsulate(r.bounds);
                    if (r is MeshRenderer mr)
                    {
                        var mf = mr.GetComponent<MeshFilter>();
                        if (mf != null && mf.sharedMesh != null) submeshes += mf.sharedMesh.subMeshCount;
                    }
                    else if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                    {
                        submeshes += smr.sharedMesh.subMeshCount;
                    }
                }

                var clips = new List<string>();
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (obj is AnimationClip ac && !ac.name.StartsWith("__preview__"))
                        clips.Add($"{ac.name}({ac.length:F1}s)");
                }

                sb.AppendLine($"{path} | size=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2}) minY={b.min.y:F2} renderers={renderers.Length} sub={submeshes} clips=[{string.Join(",", clips)}]");
            }
            File.WriteAllText("Logs/asset_inspection.txt", sb.ToString());
            Debug.Log($"[VisualRebuild] Wrote Logs/asset_inspection.txt ({modelGuids.Length} models).");
        }
    }
}
#endif
