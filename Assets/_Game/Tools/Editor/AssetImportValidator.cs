#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Game.Tools.Editor
{
    /// <summary>
    /// Enforces mobile asset import standards automatically whenever new assets are added to the project.
    /// </summary>
    public sealed class AssetImportValidator : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            var textureImporter = (TextureImporter)assetImporter;
            
            // Apply rules to Art & Content folders
            if (!assetPath.StartsWith("Assets/Art") && 
                !assetPath.StartsWith("Assets/Characters") && 
                !assetPath.StartsWith("Assets/Environment") && 
                !assetPath.StartsWith("Assets/Props"))
                return;

            // Enforce Mipmaps
            textureImporter.mipmapEnabled = true;

            // Default platform settings
            var defaultSettings = textureImporter.GetDefaultPlatformTextureSettings();
            if (defaultSettings.maxTextureSize > 2048)
            {
                defaultSettings.maxTextureSize = 2048;
                textureImporter.SetPlatformTextureSettings(defaultSettings);
            }

            // Android ASTC Platform Settings
            var androidSettings = textureImporter.GetPlatformTextureSettings("Android");
            androidSettings.overridden = true;
            if (androidSettings.maxTextureSize > 2048)
            {
                androidSettings.maxTextureSize = 2048;
            }

            // Normal maps vs Color maps
            if (textureImporter.textureType == TextureImporterType.NormalMap)
            {
                androidSettings.format = TextureImporterFormat.ASTC_4x4; // High fidelity for normals
            }
            else
            {
                androidSettings.format = TextureImporterFormat.ASTC_6x6; // Balanced fidelity for albedo/masks
            }

            textureImporter.SetPlatformTextureSettings(androidSettings);
        }

        private void OnPreprocessModel()
        {
            var modelImporter = (ModelImporter)assetImporter;
            if (!assetPath.StartsWith("Assets/")) return;

            // Disable Read/Write to save RAM
            modelImporter.isReadable = false;
            // Optimize mesh data
            modelImporter.meshOptimizationFlags = MeshOptimizationFlags.Everything;
        }

        private void OnPreprocessAudio()
        {
            var audioImporter = (AudioImporter)assetImporter;
            if (!assetPath.StartsWith("Assets/Audio")) return;

            var defaultSettings = audioImporter.defaultSampleSettings;
            // Force mono where spatialization is used to halve memory footprint
            if (assetPath.Contains("SFX_3D"))
            {
                audioImporter.forceToMono = true;
            }
            audioImporter.defaultSampleSettings = defaultSettings;
        }
    }
}
#endif
