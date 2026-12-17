#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Tools.Editor
{
    /// <summary>
    /// Utility to verify and regenerate standard project folder structures.
    /// </summary>
    public static class FolderStructureGenerator
    {
        [MenuItem("Tools/Project Health/Verify & Create Standard Folders")]
        public static void GenerateFolders()
        {
            string[] standardFolders = new[]
            {
                "Assets/_Game/Core",
                "Assets/_Game/Gameplay",
                "Assets/_Game/Player",
                "Assets/_Game/Combat",
                "Assets/_Game/AI",
                "Assets/_Game/Inventory",
                "Assets/_Game/Items",
                "Assets/_Game/Quests",
                "Assets/_Game/World",
                "Assets/_Game/UI",
                "Assets/_Game/Audio",
                "Assets/_Game/Save",
                "Assets/_Game/Networking",
                "Assets/_Game/Tools/Editor",
                "Assets/_Game/Tests/EditMode",
                "Assets/_Game/Tests/PlayMode",
                "Assets/Art",
                "Assets/Characters",
                "Assets/Environment",
                "Assets/Props",
                "Assets/Weapons",
                "Assets/Vehicles",
                "Assets/Materials",
                "Assets/Shaders",
                "Assets/VFX",
                "Assets/Animations",
                "Assets/Audio",
                "Assets/Prefabs",
                "Assets/Scenes",
                "Assets/Addressables"
            };

            int createdCount = 0;
            foreach (var folder in standardFolders)
            {
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                    createdCount++;
                }
            }

            AssetDatabase.Refresh();
            Debug.Log($"Folder verification complete. Created {createdCount} missing folders.");
        }
    }
}
#endif
