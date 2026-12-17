using System.Collections.Generic;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Materials
{
    /// <summary>
    /// Central manager for materials, palettes, and shaders used by the Unity runtime presentation.
    /// Manages material pooling and property blocks to ensure batching and avoid per-frame allocations.
    /// </summary>
    public sealed class MaterialLibrary
    {
        private static MaterialLibrary _instance;
        public static MaterialLibrary Instance => _instance ??= new MaterialLibrary();

        private readonly Dictionary<string, Material> _materialCache = new();
        private readonly MaterialPropertyBlock _sharedPropertyBlock = new();

        public MaterialPropertyBlock SharedPropertyBlock
        {
            get
            {
                _sharedPropertyBlock.Clear();
                return _sharedPropertyBlock;
            }
        }

        // Palette Colors for Historical Egyptian Setting
        public static readonly Color32 ColorDesertSand = new(228, 198, 142, 255);
        public static readonly Color32 ColorNileSilt = new(78, 62, 45, 255);
        public static readonly Color32 ColorFertileGreen = new(92, 148, 68, 255);
        public static readonly Color32 ColorGoldenHarvest = new(218, 172, 58, 255);
        public static readonly Color32 ColorDroughtStressed = new(175, 140, 75, 255);
        public static readonly Color32 ColorMudbrick = new(142, 112, 86, 255);
        public static readonly Color32 ColorLimestone = new(225, 218, 202, 255);
        public static readonly Color32 ColorSandstone = new(210, 180, 135, 255);
        public static readonly Color32 ColorGranite = new(135, 120, 115, 255);
        public static readonly Color32 ColorNileWater = new(52, 118, 142, 220);
        public static readonly Color32 ColorFloodWater = new(84, 82, 64, 230);
        public static readonly Color32 ColorBronze = new(184, 115, 51, 255);
        public static readonly Color32 ColorWood = new(120, 85, 52, 255);
        public static readonly Color32 ColorGold = new(235, 195, 45, 255);
        public static readonly Color32 ColorPlasterWhite = new(240, 235, 225, 255);
        public static readonly Color32 ColorTurquoise = new(64, 175, 165, 255);
        public static readonly Color32 ColorScaffolding = new(145, 110, 70, 255);

        public Material GetOrCreateMaterial(string key, Color color, string shaderName = "Custom/MobileCivilizationLit")
        {
            if (_materialCache.TryGetValue(key, out var mat) && mat != null) return mat;

            Shader shader = null;
            if (!string.IsNullOrEmpty(shaderName))
            {
                shader = Shader.Find(shaderName);
            }

            shader ??= Shader.Find("Custom/MobileCivilizationLit")
                    ?? Shader.Find("Custom/MobileTerrainBlend")
                    ?? Shader.Find("Custom/MobileNileWater")
                    ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                    ?? Shader.Find("Universal Render Pipeline/Lit")
                    ?? Shader.Find("Universal Render Pipeline/Unlit")
                    ?? Shader.Find("Mobile/Diffuse")
                    ?? Shader.Find("Standard")
                    ?? Shader.Find("Sprites/Default");

            if (shader != null)
            {
                mat = new Material(shader)
                {
                    name = key,
                    color = color
                };
            }
            else
            {
                UnityEngine.Debug.LogWarning($"[MaterialLibrary] Failed to locate shader '{shaderName}'.");
            }

            if (mat != null)
            {
                _materialCache[key] = mat;
            }

            return mat;
        }

        public Material DesertTerrainMaterial
        {
            get
            {
                var cat = VisualAssetCatalog.Instance;
                if (cat != null && cat.terrainBlendMaterial != null) return cat.terrainBlendMaterial;
                var m = GetOrCreateMaterial("Mat_DesertTerrain", Color.white, "Custom/MobileTerrainBlend");
                if (m != null && cat != null)
                {
                    if (cat.sandDiffuse != null) m.SetTexture("_SandTex", cat.sandDiffuse);
                    if (cat.siltDiffuse != null) m.SetTexture("_SiltTex", cat.siltDiffuse);
                    if (cat.soilDiffuse != null) m.SetTexture("_SoilTex", cat.soilDiffuse);
                    if (cat.rockDiffuse != null) m.SetTexture("_RockTex", cat.rockDiffuse);
                    if (cat.grassDiffuse != null) m.SetTexture("_GrassTex", cat.grassDiffuse);
                }
                return m;
            }
        }

        public Material NileWaterMaterial
        {
            get
            {
                var cat = VisualAssetCatalog.Instance;
                if (cat != null && cat.nileWaterMaterial != null) return cat.nileWaterMaterial;
                var m = GetOrCreateMaterial("Mat_NileWater", ColorNileWater, "Custom/MobileNileWater");
                if (m != null && cat != null && cat.mudNormal != null)
                    m.SetTexture("_NormalMap", cat.mudNormal);
                return m;
            }
        }

        public Material MudbrickMaterial => VisualAssetCatalog.Instance?.mudbrickMaterial ?? GetOrCreateMaterial("Mat_Mudbrick", ColorMudbrick);
        public Material LimestoneMaterial => VisualAssetCatalog.Instance?.limestoneMaterial ?? GetOrCreateMaterial("Mat_Limestone", ColorLimestone);
        public Material SandstoneMaterial => VisualAssetCatalog.Instance?.sandstoneMaterial ?? GetOrCreateMaterial("Mat_Sandstone", ColorSandstone);
        public Material GraniteMaterial => GetOrCreateMaterial("Mat_Granite", ColorGranite);
        public Material CropGreenMaterial => GetOrCreateMaterial("Mat_CropGreen", ColorFertileGreen);
        public Material CropHarvestMaterial => GetOrCreateMaterial("Mat_CropHarvest", ColorGoldenHarvest);
        public Material CropStressedMaterial => GetOrCreateMaterial("Mat_CropStressed", ColorDroughtStressed);
        public Material RoadMaterial => VisualAssetCatalog.Instance?.roadStoneMaterial ?? GetOrCreateMaterial("Mat_Road", ColorMudbrick);
        public Material BronzeMaterial => GetOrCreateMaterial("Mat_Bronze", ColorBronze);
        public Material WoodMaterial => VisualAssetCatalog.Instance?.cedarWoodMaterial ?? GetOrCreateMaterial("Mat_Wood", ColorWood);
        public Material GoldMaterial => VisualAssetCatalog.Instance?.goldLapisMaterial ?? GetOrCreateMaterial("Mat_Gold", ColorGold);
        public Material PlasterWhiteMaterial => GetOrCreateMaterial("Mat_PlasterWhite", ColorPlasterWhite);
        public Material TurquoiseMaterial => GetOrCreateMaterial("Mat_Turquoise", ColorTurquoise);
        public Material ScaffoldingMaterial => GetOrCreateMaterial("Mat_Scaffolding", ColorScaffolding);

        public void Clear()
        {
            _materialCache.Clear();
        }
    }
}
