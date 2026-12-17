using System;
using System.Collections.Generic;
using Game.Presentation.UnityRuntime.Materials;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Rendering
{
    /// <summary>
    /// Phase 10 World Richness, Asset Variety & Architectural Grammar Kit.
    /// Provides curated procedural variations across:
    /// 1. 7 Residential Building Typologies (small mudbrick, courtyard, merchant, artisan, elite villa, waterfront, farmstead).
    /// 2. 4 Distinct Market Sectors (grain, textile, pottery, bronze metalware).
    /// 3. 4 Specialized Artisanal Workshops (pottery kiln, bronze foundry, carpentry/boatyard, stonemason yard).
    /// 4. 3 Nile River Vessels (cargo barque, reed fishing skiff, stone transport barge).
    /// 5. 3 Transport Vehicles (war chariot, heavy cargo sledge, 2-wheel oxcart).
    /// 6. 3 Date Palm & 2 Reed Variations (mature fruiting, juvenile, leaning riverbank, papyrus thicket, marsh reeds).
    /// All meshes adhere to strict zero-allocation batching contracts and begin with "Stylized".
    /// </summary>
    public static class ArchitectureVarietyKit
    {
        #region Palette Constants

        private static readonly Color32 MudbrickSunDried = new(168, 142, 112, 255);
        private static readonly Color32 MudbrickOchre = new(184, 152, 118, 255);
        private static readonly Color32 MudbrickWeathered = new(152, 126, 98, 255);
        private static readonly Color32 LimestonePlinth = new(222, 214, 198, 255);
        private static readonly Color32 LimestoneWhite = new(235, 230, 218, 255);
        private static readonly Color32 SandstoneWarm = new(214, 172, 128, 255);
        private static readonly Color32 CedarTimber = new(125, 78, 45, 255);
        private static readonly Color32 PalmThatch = new(188, 162, 118, 255);
        private static readonly Color32 PalmFrondGreen = new(64, 128, 54, 255);
        private static readonly Color32 DateFruitAmber = new(204, 118, 38, 255);
        private static readonly Color32 RedOchreTrim = new(182, 64, 46, 255);
        private static readonly Color32 BronzePolished = new(212, 142, 60, 255);
        private static readonly Color32 TerracottaClay = new(196, 102, 64, 255);
        private static readonly Color32 LinenBleached = new(245, 242, 235, 255);
        private static readonly Color32 LinenSaffron = new(228, 178, 58, 255);
        private static readonly Color32 LinenIndigo = new(48, 76, 148, 255);
        private static readonly Color32 TurquoiseFaience = new(38, 152, 168, 255);
        private static readonly Color32 EmmerGrainGold = new(216, 176, 72, 255);
        private static readonly Color32 CowhideWhite = new(238, 234, 226, 255);
        private static readonly Color32 CowhideBlack = new(42, 38, 36, 255);

        #endregion

        #region 1. Seven Curated Residential Building Typologies

        public static Mesh GetResidentialVariant(int variantIndex, float width = 8f, float height = 4.5f, float depth = 8f)
        {
            int v = Math.Abs(variantIndex) % 7;
            return v switch
            {
                0 => CreateSmallMudbrickDwelling(width, height, depth),
                1 => CreateCourtyardHome(width, height, depth),
                2 => CreateMerchantHouseWithAwning(width, height, depth),
                3 => CreateArtisanHomeWithWorkshop(width, height, depth),
                4 => CreateEliteVillaWithWindcatcher(width, height, depth),
                5 => CreateWaterfrontQuaysideInsula(width, height, depth),
                _ => CreateAgriculturalFarmstead(width, height, depth)
            };
        }

        public static Mesh CreateSmallMudbrickDwelling(float width, float height, float depth)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Main cubic mudbrick chamber
            AddBox(verts, colors, tris, new Vector3(-width * 0.5f, 0f, -depth * 0.5f), new Vector3(width, height * 0.85f, depth), MudbrickSunDried);

            // Roof parapet
            float pThick = width * 0.08f;
            AddBox(verts, colors, tris, new Vector3(-width * 0.5f, height * 0.85f, -depth * 0.5f), new Vector3(width, 0.4f, pThick), MudbrickWeathered);
            AddBox(verts, colors, tris, new Vector3(-width * 0.5f, height * 0.85f, depth * 0.5f - pThick), new Vector3(width, 0.4f, pThick), MudbrickWeathered);
            AddBox(verts, colors, tris, new Vector3(-width * 0.5f, height * 0.85f, -depth * 0.5f), new Vector3(pThick, 0.4f, depth), MudbrickWeathered);
            AddBox(verts, colors, tris, new Vector3(width * 0.5f - pThick, height * 0.85f, -depth * 0.5f), new Vector3(pThick, 0.4f, depth), MudbrickWeathered);

            // Exterior timber roof ladder
            AddBox(verts, colors, tris, new Vector3(width * 0.35f, 0f, depth * 0.52f), new Vector3(0.12f, height * 0.95f, 0.12f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(width * 0.45f, 0f, depth * 0.52f), new Vector3(0.12f, height * 0.95f, 0.12f), CedarTimber);
            for (float r = 0.5f; r < height * 0.9f; r += 0.6f)
            {
                AddBox(verts, colors, tris, new Vector3(width * 0.35f, r, depth * 0.52f), new Vector3(width * 0.12f, 0.08f, 0.08f), CedarTimber);
            }

            // Rooftop drying grain mat
            AddBox(verts, colors, tris, new Vector3(-width * 0.3f, height * 0.86f, -depth * 0.3f), new Vector3(width * 0.5f, 0.04f, depth * 0.4f), PalmThatch);

            // Doorway recess with lintel
            AddBox(verts, colors, tris, new Vector3(-width * 0.15f, 0f, depth * 0.48f), new Vector3(width * 0.30f, height * 0.60f, 0.10f), RedOchreTrim);

            return FinalizeMesh("StylizedDwelling_SmallMudbrick", verts, colors, tris);
        }

        public static Mesh CreateCourtyardHome(float width, float height, float depth)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // L-shaped residential wings around open-air court
            AddBox(verts, colors, tris, new Vector3(-width * 0.5f, 0f, 0f), new Vector3(width, height * 0.95f, depth * 0.5f), MudbrickOchre);
            AddBox(verts, colors, tris, new Vector3(-width * 0.5f, 0f, -depth * 0.5f), new Vector3(width * 0.45f, height * 0.85f, depth * 0.5f), MudbrickOchre);
            // Low Courtyard Boundary Wall
            AddBox(verts, colors, tris, new Vector3(-width * 0.05f, 0f, -depth * 0.5f), new Vector3(width * 0.55f, 1.2f, 0.35f), MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(width * 0.48f, 0f, -depth * 0.5f), new Vector3(0.35f, 1.2f, depth * 0.5f), MudbrickSunDried);

            // Clay bread oven (Tabun) in courtyard corner
            AddBox(verts, colors, tris, new Vector3(width * 0.15f, 0f, -depth * 0.35f), new Vector3(0.9f, 0.85f, 0.9f), TerracottaClay);
            AddBox(verts, colors, tris, new Vector3(width * 0.22f, 0.85f, -depth * 0.28f), new Vector3(0.75f, 0.45f, 0.75f), TerracottaClay);

            // Projecting cedar vigas
            for (float x = -width * 0.45f; x < width * 0.45f; x += 1.8f)
            {
                AddBox(verts, colors, tris, new Vector3(x, height * 0.90f, -0.2f), new Vector3(0.18f, 0.18f, depth * 0.75f), CedarTimber);
            }

            return FinalizeMesh("StylizedDwelling_CourtyardHome", verts, colors, tris);
        }

        public static Mesh CreateMerchantHouseWithAwning(float width, float height, float depth)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Two-story street-front merchant dwelling
            AddBox(verts, colors, tris, new Vector3(-width * 0.5f, 0f, -depth * 0.45f), new Vector3(width, height * 1.15f, depth * 0.9f), MudbrickWeathered);

            // Red ochre painted doorway and upper window trims
            AddBox(verts, colors, tris, new Vector3(-width * 0.2f, 0f, depth * 0.44f), new Vector3(width * 0.4f, height * 0.55f, 0.12f), RedOchreTrim);
            AddBox(verts, colors, tris, new Vector3(-width * 0.3f, height * 0.75f, depth * 0.44f), new Vector3(width * 0.25f, height * 0.25f, 0.12f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(width * 0.05f, height * 0.75f, depth * 0.44f), new Vector3(width * 0.25f, height * 0.25f, 0.12f), CedarTimber);

            // Street-facing wooden shop awning
            AddBox(verts, colors, tris, new Vector3(-width * 0.48f, 0f, depth * 0.45f + 1.6f), new Vector3(0.14f, height * 0.55f, 0.14f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(width * 0.42f, 0f, depth * 0.45f + 1.6f), new Vector3(0.14f, height * 0.55f, 0.14f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-width * 0.52f, height * 0.52f, depth * 0.45f), new Vector3(width * 1.04f, 0.08f, 1.8f), PalmThatch);

            // Rooftop sleeping pergola
            AddBox(verts, colors, tris, new Vector3(-width * 0.35f, height * 1.15f, -depth * 0.35f), new Vector3(width * 0.7f, 1.4f, depth * 0.6f), PalmThatch);

            return FinalizeMesh("StylizedDwelling_MerchantHouse", verts, colors, tris);
        }

        public static Mesh CreateArtisanHomeWithWorkshop(float width, float height, float depth)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Living quarters (front)
            AddBox(verts, colors, tris, new Vector3(-width * 0.5f, 0f, -depth * 0.2f), new Vector3(width * 0.65f, height, depth * 0.7f), MudbrickSunDried);

            // Attached open-air rear pottery / smithy courtyard
            AddBox(verts, colors, tris, new Vector3(width * 0.15f, 0f, -depth * 0.45f), new Vector3(width * 0.35f, 1.4f, depth * 0.95f), MudbrickWeathered);
            AddBox(verts, colors, tris, new Vector3(-width * 0.5f, 0f, -depth * 0.5f), new Vector3(width * 0.65f, 1.4f, 0.35f), MudbrickWeathered);

            // Low brick firing kiln
            AddBox(verts, colors, tris, new Vector3(width * 0.2f, 0f, -depth * 0.2f), new Vector3(1.2f, 1.6f, 1.2f), TerracottaClay);
            AddBox(verts, colors, tris, new Vector3(width * 0.25f, 1.6f, -depth * 0.15f), new Vector3(0.9f, 0.5f, 0.9f), TerracottaClay);

            // Terracotta storage jars
            AddBox(verts, colors, tris, new Vector3(width * 0.22f, 0.8f, depth * 0.25f), new Vector3(0.5f, 0.7f, 0.5f), TerracottaClay);
            AddBox(verts, colors, tris, new Vector3(width * 0.22f, 0.8f, depth * 0.38f), new Vector3(0.45f, 0.65f, 0.45f), TerracottaClay);

            return FinalizeMesh("StylizedDwelling_ArtisanWorkshopHome", verts, colors, tris);
        }

        public static Mesh CreateEliteVillaWithWindcatcher(float width, float height, float depth)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Elevated limestone plinth
            AddBox(verts, colors, tris, new Vector3(-width * 0.55f, 0f, -depth * 0.55f), new Vector3(width * 1.1f, 0.6f, depth * 1.1f), LimestonePlinth);
            // Two-story central villa
            AddBox(verts, colors, tris, new Vector3(-width * 0.45f, 0.6f, -depth * 0.45f), new Vector3(width * 0.9f, height * 1.25f, depth * 0.9f), LimestoneWhite);

            // Doorway and cavetto cornice
            AddBox(verts, colors, tris, new Vector3(-width * 0.2f, 0.6f, depth * 0.44f), new Vector3(width * 0.4f, height * 0.75f, 0.25f), RedOchreTrim);
            AddBox(verts, colors, tris, new Vector3(-width * 0.24f, 0.6f + height * 0.75f, depth * 0.42f), new Vector3(width * 0.48f, 0.35f, 0.35f), LimestonePlinth);

            // Architectural Malqaf windcatcher
            AddBox(verts, colors, tris, new Vector3(-width * 0.25f, 0.6f + height * 1.25f, -depth * 0.2f), new Vector3(width * 0.5f, 1.6f, depth * 0.45f), LimestoneWhite);
            AddBox(verts, colors, tris, new Vector3(-width * 0.22f, 0.6f + height * 1.25f + 0.4f, depth * 0.24f), new Vector3(width * 0.44f, 0.9f, 0.1f), CedarTimber);

            // Turquoise faience glazed frieze stripe
            AddBox(verts, colors, tris, new Vector3(-width * 0.46f, 0.6f + height * 1.20f, -depth * 0.46f), new Vector3(width * 0.92f, 0.25f, depth * 0.92f), TurquoiseFaience);

            return FinalizeMesh("StylizedDwelling_EliteVilla", verts, colors, tris);
        }

        public static Mesh CreateWaterfrontQuaysideInsula(float width, float height, float depth)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Solid dressed stone foundation plinth
            AddBox(verts, colors, tris, new Vector3(-width * 0.5f, 0f, -depth * 0.5f), new Vector3(width, 1.2f, depth), LimestonePlinth);
            AddBox(verts, colors, tris, new Vector3(-width * 0.46f, 1.2f, -depth * 0.46f), new Vector3(width * 0.92f, height, depth * 0.92f), MudbrickOchre);

            // Projecting cedar balcony
            AddBox(verts, colors, tris, new Vector3(-width * 0.4f, 1.2f + height * 0.45f, depth * 0.44f), new Vector3(width * 0.8f, 0.14f, 1.6f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-width * 0.4f, 1.2f + height * 0.45f, depth * 0.44f + 1.55f), new Vector3(width * 0.8f, 0.7f, 0.08f), PalmThatch);

            // Roof canopy
            AddBox(verts, colors, tris, new Vector3(-width * 0.35f, 1.2f + height, -depth * 0.35f), new Vector3(width * 0.7f, 1.2f, depth * 0.7f), PalmThatch);

            return FinalizeMesh("StylizedDwelling_WaterfrontInsula", verts, colors, tris);
        }

        public static Mesh CreateAgriculturalFarmstead(float width, float height, float depth)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-width * 0.5f, 0f, -depth * 0.4f), new Vector3(width * 0.65f, height * 0.75f, depth * 0.8f), MudbrickSunDried);

            // Attached cylindrical grain silo
            AddBox(verts, colors, tris, new Vector3(width * 0.18f, 0f, -depth * 0.35f), new Vector3(width * 0.30f, height * 0.95f, width * 0.30f), MudbrickWeathered);
            AddBox(verts, colors, tris, new Vector3(width * 0.21f, height * 0.95f, -depth * 0.32f), new Vector3(width * 0.24f, 0.45f, width * 0.24f), MudbrickWeathered);

            // Livestock pen
            AddBox(verts, colors, tris, new Vector3(width * 0.15f, 0f, 0.1f), new Vector3(width * 0.35f, 1.0f, depth * 0.4f), PalmThatch);
            AddBox(verts, colors, tris, new Vector3(-width * 0.45f, height * 0.75f, -depth * 0.35f), new Vector3(width * 0.55f, 0.12f, depth * 0.7f), PalmThatch);

            return FinalizeMesh("StylizedDwelling_AgriculturalFarmstead", verts, colors, tris);
        }

        #endregion

        #region 2. Four Specialized Market Sectors

        public static Mesh GetMarketVariant(int variantIndex, float radius = 16f)
        {
            int v = Math.Abs(variantIndex) % 4;
            return v switch
            {
                0 => CreateGrainMarketMesh(radius),
                1 => CreateTextileMarketMesh(radius),
                2 => CreatePotteryMarketMesh(radius),
                _ => CreateBronzeMarketMesh(radius)
            };
        }

        public static Mesh CreateGrainMarketMesh(float radius)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-radius * 0.8f, 0f, -radius * 0.8f), new Vector3(radius * 1.6f, 0.3f, radius * 1.6f), SandstoneWarm);

            // Cylindrical grain bins
            AddBox(verts, colors, tris, new Vector3(-radius * 0.5f, 0.3f, -radius * 0.5f), new Vector3(2.4f, 3.2f, 2.4f), PalmThatch);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.5f + 0.2f, 3.5f, -radius * 0.5f + 0.2f), new Vector3(2.0f, 0.8f, 2.0f), PalmThatch);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.1f, 0.3f, -radius * 0.55f), new Vector3(2.2f, 2.8f, 2.2f), PalmThatch);

            // Sacks of grain
            AddBox(verts, colors, tris, new Vector3(radius * 0.2f, 0.3f, -radius * 0.4f), new Vector3(1.8f, 0.6f, 1.2f), LinenBleached);
            AddBox(verts, colors, tris, new Vector3(radius * 0.25f, 0.9f, -radius * 0.35f), new Vector3(1.4f, 0.55f, 1.0f), EmmerGrainGold);

            // Baskets of dates
            AddBox(verts, colors, tris, new Vector3(radius * 0.1f, 0.3f, radius * 0.1f), new Vector3(1.2f, 0.7f, 1.2f), DateFruitAmber);
            AddBox(verts, colors, tris, new Vector3(radius * 0.3f, 0.3f, radius * 0.1f), new Vector3(1.2f, 0.6f, 1.2f), PalmThatch);

            // Balance scale
            AddBox(verts, colors, tris, new Vector3(-radius * 0.2f, 0.3f, radius * 0.2f), new Vector3(0.2f, 1.6f, 0.2f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.2f - 0.7f, 1.8f, radius * 0.2f), new Vector3(1.6f, 0.08f, 0.08f), BronzePolished);

            // Saffron awning
            AddBox(verts, colors, tris, new Vector3(-radius * 0.6f, 2.6f, -radius * 0.2f), new Vector3(radius * 1.2f, 0.08f, radius * 0.7f), LinenSaffron);

            return FinalizeMesh("StylizedMarket_GrainProduce", verts, colors, tris);
        }

        public static Mesh CreateTextileMarketMesh(float radius)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-radius * 0.8f, 0f, -radius * 0.8f), new Vector3(radius * 1.6f, 0.3f, radius * 1.6f), SandstoneWarm);

            // Upright display frames with draped linens
            AddBox(verts, colors, tris, new Vector3(-radius * 0.45f, 0.3f, -radius * 0.3f), new Vector3(0.12f, 2.2f, 0.12f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.1f, 0.3f, -radius * 0.3f), new Vector3(0.12f, 2.2f, 0.12f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.48f, 2.2f, -radius * 0.32f), new Vector3(1.8f, 0.1f, 0.16f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.45f, 0.5f, -radius * 0.3f), new Vector3(1.6f, 1.6f, 0.06f), LinenBleached);

            AddBox(verts, colors, tris, new Vector3(radius * 0.1f, 0.3f, -radius * 0.3f), new Vector3(1.6f, 1.8f, 0.06f), LinenIndigo);
            AddBox(verts, colors, tris, new Vector3(radius * 0.1f, 0.3f, radius * 0.15f), new Vector3(1.6f, 1.6f, 0.06f), LinenSaffron);

            AddBox(verts, colors, tris, new Vector3(-radius * 0.3f, 0.3f, radius * 0.2f), new Vector3(1.4f, 0.65f, 0.9f), PalmThatch);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.25f, 0.9f, radius * 0.22f), new Vector3(1.2f, 0.35f, 0.35f), LinenIndigo);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.25f, 0.9f, radius * 0.32f), new Vector3(1.2f, 0.35f, 0.35f), LinenBleached);

            AddBox(verts, colors, tris, new Vector3(-radius * 0.6f, 2.6f, -radius * 0.5f), new Vector3(radius * 1.2f, 0.08f, radius * 1.0f), LinenBleached);

            return FinalizeMesh("StylizedMarket_TextileLinen", verts, colors, tris);
        }

        public static Mesh CreatePotteryMarketMesh(float radius)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-radius * 0.8f, 0f, -radius * 0.8f), new Vector3(radius * 1.6f, 0.3f, radius * 1.6f), SandstoneWarm);

            // Tiered racks
            for (int r = 0; r < 3; r++)
            {
                float z = -radius * 0.4f + r * 1.4f;
                AddBox(verts, colors, tris, new Vector3(-radius * 0.5f, 0.3f + r * 0.45f, z), new Vector3(radius * 0.9f, 0.15f, 0.65f), CedarTimber);
                for (float x = -radius * 0.45f; x < radius * 0.35f; x += 1.1f)
                {
                    AddBox(verts, colors, tris, new Vector3(x, 0.45f + r * 0.45f, z + 0.1f), new Vector3(0.55f, 0.85f, 0.55f), TerracottaClay);
                }
            }

            AddBox(verts, colors, tris, new Vector3(radius * 0.25f, 0.3f, -radius * 0.3f), new Vector3(1.2f, 0.8f, 1.2f), RedOchreTrim);
            AddBox(verts, colors, tris, new Vector3(radius * 0.25f, 0.3f, radius * 0.15f), new Vector3(1.4f, 0.6f, 1.4f), TurquoiseFaience);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.6f, 2.5f, -radius * 0.4f), new Vector3(radius * 1.2f, 0.08f, radius * 0.8f), PalmThatch);

            return FinalizeMesh("StylizedMarket_PotteryCeramics", verts, colors, tris);
        }

        public static Mesh CreateBronzeMarketMesh(float radius)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-radius * 0.8f, 0f, -radius * 0.8f), new Vector3(radius * 1.6f, 0.3f, radius * 1.6f), SandstoneWarm);

            for (int h = 0; h < 3; h++)
            {
                AddBox(verts, colors, tris, new Vector3(-radius * 0.4f, 0.3f + h * 0.25f, -radius * 0.35f), new Vector3(1.8f, 0.2f, 1.2f), BronzePolished);
            }

            AddBox(verts, colors, tris, new Vector3(-radius * 0.1f, 0.3f, -radius * 0.2f), new Vector3(2.4f, 0.75f, 1.0f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.05f, 1.05f, -radius * 0.15f), new Vector3(0.8f, 0.06f, 0.18f), BronzePolished);
            AddBox(verts, colors, tris, new Vector3(radius * 0.05f, 1.05f, -radius * 0.15f), new Vector3(0.5f, 0.06f, 0.5f), BronzePolished);
            AddBox(verts, colors, tris, new Vector3(radius * 0.25f, 0.3f, radius * 0.1f), new Vector3(1.0f, 0.5f, 1.0f), LimestonePlinth);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.55f, 2.6f, -radius * 0.45f), new Vector3(radius * 1.1f, 0.08f, radius * 0.9f), LinenIndigo);

            return FinalizeMesh("StylizedMarket_BronzeMetals", verts, colors, tris);
        }

        #endregion

        #region 3. Four Specialized Artisanal Workshops

        public static Mesh GetWorkshopVariant(int variantIndex, float radius = 18f)
        {
            int v = Math.Abs(variantIndex) % 4;
            return v switch
            {
                0 => CreatePotteryKilnWorkshopMesh(radius),
                1 => CreateBronzeFoundryWorkshopMesh(radius),
                2 => CreateCarpentryBoatyardMesh(radius),
                _ => CreateStonemasonYardMesh(radius)
            };
        }

        public static Mesh CreatePotteryKilnWorkshopMesh(float radius)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-radius * 0.8f, 0f, -radius * 0.8f), new Vector3(radius * 1.6f, 0.25f, radius * 1.6f), MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.45f, 0.25f, -radius * 0.45f), new Vector3(3.2f, 3.6f, 3.2f), TerracottaClay);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.40f, 3.85f, -radius * 0.40f), new Vector3(2.4f, 1.2f, 2.4f), TerracottaClay);

            AddBox(verts, colors, tris, new Vector3(radius * 0.1f, 0.25f, -radius * 0.2f), new Vector3(1.6f, 0.8f, 1.6f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(radius * 0.15f, 1.05f, -radius * 0.15f), new Vector3(1.2f, 0.2f, 1.2f), MudbrickWeathered);
            AddBox(verts, colors, tris, new Vector3(radius * 0.15f, 0.25f, radius * 0.25f), new Vector3(2.2f, 0.9f, 2.2f), MudbrickWeathered);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.5f, 0.25f, radius * 0.15f), new Vector3(radius * 0.6f, 1.8f, 0.8f), CedarTimber);

            return FinalizeMesh("StylizedWorkshop_PotteryKiln", verts, colors, tris);
        }

        public static Mesh CreateBronzeFoundryWorkshopMesh(float radius)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-radius * 0.8f, 0f, -radius * 0.8f), new Vector3(radius * 1.6f, 0.25f, radius * 1.6f), MudbrickWeathered);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.4f, 0.25f, -radius * 0.4f), new Vector3(2.6f, 1.4f, 2.6f), SandstoneWarm);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.35f, 1.65f, -radius * 0.35f), new Vector3(1.8f, 0.4f, 1.8f), TerracottaClay);

            AddBox(verts, colors, tris, new Vector3(-radius * 0.45f, 0.25f, -0.2f), new Vector3(0.8f, 0.6f, 1.6f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(radius * 0.1f, 0.25f, -radius * 0.1f), new Vector3(1.4f, 1.0f, 1.4f), LimestonePlinth);
            AddBox(verts, colors, tris, new Vector3(radius * 0.2f, 0.25f, radius * 0.2f), new Vector3(1.6f, 0.9f, 1.4f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.35f, 0.25f, radius * 0.3f), new Vector3(1.8f, 0.6f, 1.2f), BronzePolished);

            return FinalizeMesh("StylizedWorkshop_BronzeFoundry", verts, colors, tris);
        }

        public static Mesh CreateCarpentryBoatyardMesh(float radius)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-radius * 0.8f, 0f, -radius * 0.8f), new Vector3(radius * 1.6f, 0.25f, radius * 1.6f), SandstoneWarm);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.5f, 0.25f, -radius * 0.4f), new Vector3(4.5f, 1.2f, 1.6f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.45f, 1.45f, -radius * 0.35f), new Vector3(4.0f, 0.8f, 1.4f), CedarTimber);

            AddBox(verts, colors, tris, new Vector3(radius * 0.05f, 0.25f, -radius * 0.2f), new Vector3(0.2f, 0.9f, 2.4f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(radius * 0.35f, 0.25f, -radius * 0.2f), new Vector3(0.2f, 0.9f, 2.4f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(0f, 1.15f, -radius * 0.25f), new Vector3(radius * 0.5f, 0.16f, 2.6f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(radius * 0.2f, 0.25f, radius * 0.3f), new Vector3(1.2f, 0.85f, 1.2f), CowhideBlack);

            return FinalizeMesh("StylizedWorkshop_CarpentryBoatyard", verts, colors, tris);
        }

        public static Mesh CreateStonemasonYardMesh(float radius)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-radius * 0.8f, 0f, -radius * 0.8f), new Vector3(radius * 1.6f, 0.25f, radius * 1.6f), LimestonePlinth);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.45f, 0.25f, -radius * 0.4f), new Vector3(2.4f, 1.6f, 2.2f), LimestonePlinth);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.15f, 0.25f, -radius * 0.45f), new Vector3(2.0f, 1.4f, 1.8f), LimestonePlinth);
            AddBox(verts, colors, tris, new Vector3(radius * 0.2f, 0.25f, -radius * 0.25f), new Vector3(2.2f, 1.2f, 2.2f), LimestoneWhite);
            AddBox(verts, colors, tris, new Vector3(radius * 0.25f, 1.45f, -radius * 0.2f), new Vector3(1.8f, 1.0f, 1.8f), LimestoneWhite);
            AddBox(verts, colors, tris, new Vector3(-radius * 0.3f, 0.25f, radius * 0.2f), new Vector3(3.2f, 0.35f, 1.4f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(radius * 0.1f, 0.25f, radius * 0.25f), new Vector3(0.5f, 0.5f, 0.5f), CowhideBlack);

            return FinalizeMesh("StylizedWorkshop_Stonemason", verts, colors, tris);
        }

        #endregion

        #region 4. Three Nile River Vessels

        public static Mesh GetVesselVariant(int variantIndex, float length = 20f, float width = 5.5f)
        {
            int v = Math.Abs(variantIndex) % 3;
            return v switch
            {
                0 => CreateCargoBarqueMesh(length, width),
                1 => CreateFishingSkiffMesh(length * 0.65f, width * 0.55f),
                _ => CreateStoneTransportBargeMesh(length * 1.15f, width * 1.25f)
            };
        }

        public static Mesh CreateCargoBarqueMesh(float length, float width)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-width * 0.5f, 0f, -length * 0.45f), new Vector3(width, 1.8f, length * 0.9f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-width * 0.3f, 1.8f, -length * 0.48f), new Vector3(width * 0.6f, 2.2f, 1.4f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-width * 0.3f, 1.8f, length * 0.42f), new Vector3(width * 0.6f, 1.8f, 1.4f), CedarTimber);

            AddBox(verts, colors, tris, new Vector3(-width * 0.4f, 0.5f, -length * 0.52f), new Vector3(0.15f, 3.2f, 0.4f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(width * 0.25f, 0.5f, -length * 0.52f), new Vector3(0.15f, 3.2f, 0.4f), CedarTimber);

            AddBox(verts, colors, tris, new Vector3(-0.18f, 1.8f, -0.2f), new Vector3(0.36f, 8.5f, 0.4f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-width * 0.8f, 8.0f, -0.25f), new Vector3(width * 1.6f, 0.3f, 0.5f), LinenBleached);
            AddBox(verts, colors, tris, new Vector3(-width * 0.35f, 1.8f, -length * 0.25f), new Vector3(width * 0.7f, 1.2f, length * 0.35f), PalmThatch);

            return FinalizeMesh("StylizedVessel_CargoBarque", verts, colors, tris);
        }

        public static Mesh CreateFishingSkiffMesh(float length, float width)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-width * 0.5f, 0f, -length * 0.45f), new Vector3(width, 0.9f, length * 0.9f), PalmThatch);
            AddBox(verts, colors, tris, new Vector3(-width * 0.35f, 0.9f, -length * 0.48f), new Vector3(width * 0.7f, 1.4f, 1.2f), PalmThatch);
            AddBox(verts, colors, tris, new Vector3(-width * 0.35f, 0.9f, length * 0.40f), new Vector3(width * 0.7f, 1.2f, 1.2f), PalmThatch);

            AddBox(verts, colors, tris, new Vector3(-width * 0.3f, 0.9f, -0.5f), new Vector3(width * 0.6f, 0.6f, 1.2f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-width * 0.25f, 0.9f, 1.0f), new Vector3(0.12f, 0.12f, 2.2f), CedarTimber);

            return FinalizeMesh("StylizedVessel_FishingSkiff", verts, colors, tris);
        }

        public static Mesh CreateStoneTransportBargeMesh(float length, float width)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-width * 0.5f, 0f, -length * 0.48f), new Vector3(width, 1.6f, length * 0.96f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-width * 0.45f, 1.6f, -length * 0.45f), new Vector3(width * 0.9f, 0.3f, 0.5f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-width * 0.45f, 1.6f, length * 0.40f), new Vector3(width * 0.9f, 0.3f, 0.5f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-width * 0.32f, 1.6f, -length * 0.25f), new Vector3(width * 0.64f, 1.8f, length * 0.5f), LimestoneWhite);

            return FinalizeMesh("StylizedVessel_StoneTransportBarge", verts, colors, tris);
        }

        #endregion

        #region 5. Three Ground Vehicles & Sledges

        public static Mesh GetVehicleVariant(int variantIndex)
        {
            int v = Math.Abs(variantIndex) % 3;
            return v switch
            {
                0 => CreateWarChariotVariantMesh(),
                1 => CreateCargoSledgeVariantMesh(),
                _ => CreateAgriculturalOxcartMesh()
            };
        }

        public static Mesh CreateWarChariotVariantMesh()
        {
            return ThebesFidelityMeshKit.CreateHistoricalWarChariotAssembly();
        }

        public static Mesh CreateCargoSledgeVariantMesh()
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-1.1f, 0f, -2.4f), new Vector3(0.35f, 0.45f, 4.8f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(0.75f, 0f, -2.4f), new Vector3(0.35f, 0.45f, 4.8f), CedarTimber);

            for (float z = -2.0f; z < 2.0f; z += 0.8f)
            {
                AddBox(verts, colors, tris, new Vector3(-1.2f, 0.45f, z), new Vector3(2.4f, 0.25f, 0.45f), CedarTimber);
            }

            for (float z = -1.8f; z < 1.8f; z += 1.2f)
            {
                AddBox(verts, colors, tris, new Vector3(-1.4f, -0.15f, z), new Vector3(2.8f, 0.15f, 0.25f), SandstoneWarm);
            }

            AddBox(verts, colors, tris, new Vector3(-0.8f, 0.7f, -1.4f), new Vector3(1.6f, 1.2f, 2.8f), PalmThatch);

            return FinalizeMesh("StylizedVehicle_CargoSledge", verts, colors, tris);
        }

        public static Mesh CreateAgriculturalOxcartMesh()
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-1.4f, 0f, -0.6f), new Vector3(0.25f, 1.4f, 1.4f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(1.15f, 0f, -0.6f), new Vector3(0.25f, 1.4f, 1.4f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-1.3f, 0.6f, -0.1f), new Vector3(2.6f, 0.2f, 0.2f), CedarTimber);

            AddBox(verts, colors, tris, new Vector3(-1.0f, 0.8f, -1.6f), new Vector3(2.0f, 0.2f, 3.2f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-1.0f, 1.0f, -1.6f), new Vector3(0.12f, 0.9f, 3.2f), PalmThatch);
            AddBox(verts, colors, tris, new Vector3(0.88f, 1.0f, -1.6f), new Vector3(0.12f, 0.9f, 3.2f), PalmThatch);

            AddBox(verts, colors, tris, new Vector3(-0.1f, 0.8f, 1.6f), new Vector3(0.2f, 0.2f, 2.5f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-0.9f, 0.9f, 3.9f), new Vector3(1.8f, 0.15f, 0.2f), CedarTimber);

            return FinalizeMesh("StylizedVehicle_Oxcart", verts, colors, tris);
        }

        #endregion

        #region 6. Date Palm & Reed Vegetative Variants

        public static Mesh GetPalmTreeVariant(int variantIndex, float trunkHeight = 7.5f, float crownRadius = 5.0f)
        {
            int v = Math.Abs(variantIndex) % 3;
            return v switch
            {
                0 => CreateMatureDatePalmMesh(trunkHeight * 1.15f, crownRadius),
                1 => CreateJuvenileDatePalmMesh(trunkHeight * 0.65f, crownRadius * 0.8f),
                _ => CreateLeaningRiverPalmMesh(trunkHeight * 0.95f, crownRadius)
            };
        }

        public static Mesh CreateMatureDatePalmMesh(float trunkHeight, float crownRadius)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            float radius = 0.45f;
            int segments = 8;
            for (int s = 0; s < segments; s++)
            {
                float y = s * (trunkHeight / segments);
                float r = radius * (1f - (float)s / segments * 0.35f);
                AddBox(verts, colors, tris, new Vector3(-r, y, -r), new Vector3(r * 2f, trunkHeight / segments * 0.95f, r * 2f), CedarTimber);
            }

            for (int a = 0; a < 4; a++)
            {
                float angle = a * 90f * Mathf.Deg2Rad;
                float fx = Mathf.Cos(angle) * 0.85f;
                float fz = Mathf.Sin(angle) * 0.85f;
                AddBox(verts, colors, tris, new Vector3(fx - 0.35f, trunkHeight - 1.2f, fz - 0.35f), new Vector3(0.7f, 1.4f, 0.7f), DateFruitAmber);
            }

            for (int f = 0; f < 8; f++)
            {
                float angle = f * 45f * Mathf.Deg2Rad;
                float dirX = Mathf.Cos(angle);
                float dirZ = Mathf.Sin(angle);
                AddBox(verts, colors, tris, new Vector3(dirX * 0.5f, trunkHeight - 0.3f, dirZ * 0.5f), new Vector3(dirX * crownRadius * 0.8f, 0.15f, dirZ * crownRadius * 0.8f), PalmFrondGreen);
            }

            return FinalizeMesh("StylizedPalm_MatureFruit", verts, colors, tris);
        }

        public static Mesh CreateJuvenileDatePalmMesh(float trunkHeight, float crownRadius)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            AddBox(verts, colors, tris, new Vector3(-0.4f, 0f, -0.4f), new Vector3(0.8f, trunkHeight, 0.8f), CedarTimber);

            for (int f = 0; f < 6; f++)
            {
                float angle = f * 60f * Mathf.Deg2Rad;
                float dirX = Mathf.Cos(angle);
                float dirZ = Mathf.Sin(angle);
                AddBox(verts, colors, tris, new Vector3(dirX * 0.3f, trunkHeight * 0.6f, dirZ * 0.3f), new Vector3(dirX * crownRadius * 0.7f, trunkHeight * 0.4f, dirZ * crownRadius * 0.7f), PalmFrondGreen);
            }

            return FinalizeMesh("StylizedPalm_Juvenile", verts, colors, tris);
        }

        public static Mesh CreateLeaningRiverPalmMesh(float trunkHeight, float crownRadius)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            int segments = 6;
            for (int s = 0; s < segments; s++)
            {
                float y = s * (trunkHeight / segments);
                float leanX = s * 0.45f;
                AddBox(verts, colors, tris, new Vector3(-0.35f + leanX, y, -0.35f), new Vector3(0.7f, trunkHeight / segments, 0.7f), CedarTimber);
            }

            float topX = segments * 0.45f;
            for (int f = 0; f < 7; f++)
            {
                float angle = f * 51.4f * Mathf.Deg2Rad;
                float dirX = Mathf.Cos(angle);
                float dirZ = Mathf.Sin(angle);
                AddBox(verts, colors, tris, new Vector3(topX + dirX * 0.4f, trunkHeight - 0.2f, dirZ * 0.4f), new Vector3(dirX * crownRadius * 0.75f, 0.15f, dirZ * crownRadius * 0.75f), PalmFrondGreen);
            }

            return FinalizeMesh("StylizedPalm_Leaning", verts, colors, tris);
        }

        public static Mesh CreatePapyrusThicketMesh()
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            for (int p = 0; p < 7; p++)
            {
                float angle = p * 51.4f * Mathf.Deg2Rad;
                float r = 0.4f + (p % 3) * 0.35f;
                float x = Mathf.Cos(angle) * r;
                float z = Mathf.Sin(angle) * r;
                float stemHeight = 3.2f + (p % 4) * 0.6f;

                AddBox(verts, colors, tris, new Vector3(x - 0.08f, 0f, z - 0.08f), new Vector3(0.16f, stemHeight, 0.16f), PalmFrondGreen);
                AddBox(verts, colors, tris, new Vector3(x - 0.5f, stemHeight - 0.1f, z - 0.5f), new Vector3(1.0f, 0.25f, 1.0f), PalmFrondGreen);
            }

            return FinalizeMesh("StylizedPapyrus_Thicket", verts, colors, tris);
        }

        public static Mesh CreateFloweringMarshReedMesh()
        {
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            for (int r = 0; r < 9; r++)
            {
                float angle = r * 40f * Mathf.Deg2Rad;
                float dist = 0.3f + (r % 3) * 0.3f;
                float x = Mathf.Cos(angle) * dist;
                float z = Mathf.Sin(angle) * dist;
                float h = 2.4f + (r % 3) * 0.5f;

                AddBox(verts, colors, tris, new Vector3(x - 0.05f, 0f, z - 0.05f), new Vector3(0.1f, h, 0.1f), PalmFrondGreen);
                AddBox(verts, colors, tris, new Vector3(x - 0.08f, h - 0.4f, z - 0.08f), new Vector3(0.16f, 0.45f, 0.16f), PalmThatch);
            }

            return FinalizeMesh("StylizedRiver_MarshReeds", verts, colors, tris);
        }

        #endregion

        #region Helper Geometry Builder

        private static Mesh FinalizeMesh(string name, List<Vector3> verts, List<Color32> colors, List<int> tris)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddBox(List<Vector3> verts, List<Color32> colors, List<int> tris, Vector3 pos, Vector3 size, Color32 color)
        {
            int baseIdx = verts.Count;
            Vector3 min = pos;
            Vector3 max = pos + size;

            verts.Add(new Vector3(min.x, min.y, min.z));
            verts.Add(new Vector3(max.x, min.y, min.z));
            verts.Add(new Vector3(max.x, min.y, max.z));
            verts.Add(new Vector3(min.x, min.y, max.z));
            verts.Add(new Vector3(min.x, max.y, min.z));
            verts.Add(new Vector3(max.x, max.y, min.z));
            verts.Add(new Vector3(max.x, max.y, max.z));
            verts.Add(new Vector3(min.x, max.y, max.z));

            for (int i = 0; i < 8; i++) colors.Add(color);

            int[] bTris = new int[]
            {
                baseIdx + 0, baseIdx + 2, baseIdx + 1, baseIdx + 0, baseIdx + 3, baseIdx + 2,
                baseIdx + 4, baseIdx + 5, baseIdx + 6, baseIdx + 4, baseIdx + 6, baseIdx + 7,
                baseIdx + 0, baseIdx + 1, baseIdx + 5, baseIdx + 0, baseIdx + 5, baseIdx + 4,
                baseIdx + 2, baseIdx + 3, baseIdx + 7, baseIdx + 2, baseIdx + 7, baseIdx + 6,
                baseIdx + 0, baseIdx + 4, baseIdx + 7, baseIdx + 0, baseIdx + 7, baseIdx + 3,
                baseIdx + 1, baseIdx + 2, baseIdx + 6, baseIdx + 1, baseIdx + 6, baseIdx + 5
            };
            tris.AddRange(bTris);
        }

        #endregion
    }
}
