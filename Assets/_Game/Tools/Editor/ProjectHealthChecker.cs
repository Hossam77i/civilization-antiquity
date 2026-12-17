#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Tools.Editor
{
    /// <summary>
    /// Automated Project Health Check System.
    /// Validates asset integrity, prefab references, textures, materials, and scenes.
    /// Can be executed from the Unity Editor or via headless command line in CI/CD.
    /// </summary>
    public static class ProjectHealthChecker
    {
        public struct HealthCheckResult
        {
            public string Category;
            public string Item;
            public string Status; // PASS, WARNING, ERROR, NOT CONFIGURED
            public string Message;
        }

        [MenuItem("Tools/Project Health/Run Full Health Check")]
        public static void RunFromMenu()
        {
            var results = ExecuteHealthChecks();
            DisplayResults(results);
        }

        public static void RunHeadless()
        {
            var results = ExecuteHealthChecks();
            bool hasErrors = false;

            Console.WriteLine("==================================================");
            Console.WriteLine("          PROJECT HEALTH CHECK REPORT             ");
            Console.WriteLine("==================================================");

            foreach (var r in results)
            {
                Console.WriteLine($"[{r.Status,-14}] {r.Category,-12} | {r.Item} - {r.Message}");
                if (r.Status == "ERROR") hasErrors = true;
            }

            Console.WriteLine("==================================================");
            EditorApplication.Exit(hasErrors ? 1 : 0);
        }

        public static List<HealthCheckResult> ExecuteHealthChecks()
        {
            var results = new List<HealthCheckResult>();

            ValidateFolderHierarchy(results);
            ValidateTextures(results);
            ValidateMaterials(results);
            ValidatePrefabs(results);
            ValidateScenes(results);
            ValidateAssemblyDefinitions(results);

            return results;
        }

        private static void ValidateFolderHierarchy(List<HealthCheckResult> results)
        {
            string[] requiredDirs = {
                "Assets/_Game/Core",
                "Assets/_Game/Gameplay",
                "Assets/_Game/Player",
                "Assets/_Game/Combat",
                "Assets/_Game/UI",
                "Assets/_Game/Audio",
                "Assets/_Game/Save",
                "Assets/Materials",
                "Assets/Shaders",
                "Assets/Prefabs",
                "Assets/Scenes"
            };

            foreach (var dir in requiredDirs)
            {
                if (Directory.Exists(dir))
                {
                    results.Add(new HealthCheckResult {
                        Category = "Structure",
                        Item = dir,
                        Status = "PASS",
                        Message = "Directory exists."
                    });
                }
                else
                {
                    results.Add(new HealthCheckResult {
                        Category = "Structure",
                        Item = dir,
                        Status = "ERROR",
                        Message = "Required architectural directory is missing."
                    });
                }
            }
        }

        private static void ValidateTextures(List<HealthCheckResult> results)
        {
            string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art", "Assets/Characters", "Assets/Environment" });
            if (textureGuids.Length == 0)
            {
                results.Add(new HealthCheckResult {
                    Category = "Textures",
                    Item = "Texture Inventory",
                    Status = "NOT CONFIGURED",
                    Message = "No content textures present in Assets/Art yet."
                });
                return;
            }

            foreach (var guid in textureGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                if (importer.maxTextureSize > 2048)
                {
                    results.Add(new HealthCheckResult {
                        Category = "Textures",
                        Item = Path.GetFileName(path),
                        Status = "WARNING",
                        Message = $"Texture resolution ({importer.maxTextureSize}) exceeds mobile standard 2048."
                    });
                }
            }
        }

        private static void ValidateMaterials(List<HealthCheckResult> results)
        {
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials" });
            if (matGuids.Length == 0)
            {
                results.Add(new HealthCheckResult {
                    Category = "Materials",
                    Item = "Material Inventory",
                    Status = "NOT CONFIGURED",
                    Message = "No custom materials present in Assets/Materials yet."
                });
                return;
            }

            foreach (var guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                if (mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader")
                {
                    results.Add(new HealthCheckResult {
                        Category = "Materials",
                        Item = Path.GetFileName(path),
                        Status = "ERROR",
                        Message = "Material has missing or broken shader!"
                    });
                }
            }
        }

        private static void ValidatePrefabs(List<HealthCheckResult> results)
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
            if (prefabGuids.Length == 0)
            {
                results.Add(new HealthCheckResult {
                    Category = "Prefabs",
                    Item = "Prefab Inventory",
                    Status = "NOT CONFIGURED",
                    Message = "No prefabs found in Assets/Prefabs yet."
                });
                return;
            }

            foreach (var guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;

                var components = go.GetComponentsInChildren<Component>(true);
                foreach (var c in components)
                {
                    if (c == null)
                    {
                        results.Add(new HealthCheckResult {
                            Category = "Prefabs",
                            Item = Path.GetFileName(path),
                            Status = "ERROR",
                            Message = "Prefab contains missing script reference!"
                        });
                        break;
                    }
                }
            }
        }

        private static void ValidateScenes(List<HealthCheckResult> results)
        {
            string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
            if (sceneGuids.Length == 0)
            {
                results.Add(new HealthCheckResult {
                    Category = "Scenes",
                    Item = "Scene Inventory",
                    Status = "NOT CONFIGURED",
                    Message = "No scenes created in Assets/Scenes yet."
                });
            }
            else
            {
                results.Add(new HealthCheckResult {
                    Category = "Scenes",
                    Item = $"{sceneGuids.Length} Scenes Found",
                    Status = "PASS",
                    Message = "Scene assets detected."
                });
            }
        }

        private static void ValidateAssemblyDefinitions(List<HealthCheckResult> results)
        {
            string[] asmdefGuids = AssetDatabase.FindAssets("t:asmdef", new[] { "Assets/_Game" });
            if (asmdefGuids.Length >= 10)
            {
                results.Add(new HealthCheckResult {
                    Category = "Architecture",
                    Item = $"{asmdefGuids.Length} Assembly Definitions",
                    Status = "PASS",
                    Message = "Modular asmdef architecture intact."
                });
            }
            else
            {
                results.Add(new HealthCheckResult {
                    Category = "Architecture",
                    Item = "Asmdef Count",
                    Status = "WARNING",
                    Message = $"Only {asmdefGuids.Length} assembly definitions detected. Check module setup."
                });
            }
        }

        private static void DisplayResults(List<HealthCheckResult> results)
        {
            int passCount = 0, warnCount = 0, errCount = 0, notConfigCount = 0;
            foreach (var r in results)
            {
                if (r.Status == "PASS") passCount++;
                else if (r.Status == "WARNING") warnCount++;
                else if (r.Status == "ERROR") errCount++;
                else notConfigCount++;

                string logMsg = $"[{r.Status}] {r.Category}: {r.Item} - {r.Message}";
                if (r.Status == "ERROR") Debug.LogError(logMsg);
                else if (r.Status == "WARNING") Debug.LogWarning(logMsg);
                else Debug.Log(logMsg);
            }

            EditorUtility.DisplayDialog("Project Health Check Completed",
                $"Results Summary:\nPASS: {passCount}\nWARNING: {warnCount}\nERROR: {errCount}\nNOT CONFIGURED: {notConfigCount}\n\nCheck the Unity Console for detailed items.",
                "OK");
        }
    }
}
#endif
