using System;
using System.Collections.Generic;
using Game.Presentation.UnityRuntime.Materials;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Rendering
{
    /// <summary>
    /// Phase 4 Premium Commercial-Grade Visual Fidelity Mesh Kit for Thebes.
    /// Provides high-quality articulated 3D character castes (12 distinct Egyptian societal roles),
    /// domestic working animals, sacred Nile waterfowl, sloughi hunting hounds, fully rigged Nile ships,
    /// 2-horse Maryannu war chariots, market bazaars, urban connecting roads, authentic multi-tier residential
    /// insulae, temple ceremonial passages with 18m Lebanese cedar flagstaffs, and palace royal gardens.
    /// Strictly guarantees zero per-frame garbage collection and optimal mobile batching.
    /// </summary>
    public static class ThebesFidelityMeshKit
    {
        #region Palette Constants

        private static readonly Color32 SkinEgyptian = new(182, 115, 78, 255);
        private static readonly Color32 SkinPriest = new(195, 130, 92, 255);
        private static readonly Color32 SkinNoble = new(198, 138, 98, 255);
        private static readonly Color32 LinenBleached = new(245, 242, 235, 255);
        private static readonly Color32 LinenNatural = new(218, 205, 182, 255);
        private static readonly Color32 LeatherBrown = new(135, 88, 52, 255);
        private static readonly Color32 BronzePolished = new(212, 142, 60, 255);
        private static readonly Color32 GoldPharaonic = new(248, 202, 48, 255);
        private static readonly Color32 LapisBlue = new(28, 56, 128, 255);
        private static readonly Color32 TurquoiseFaience = new(38, 152, 168, 255);
        private static readonly Color32 MalachiteGreen = new(42, 138, 72, 255);
        private static readonly Color32 CedarTimber = new(125, 78, 45, 255);
        private static readonly Color32 PalmWicker = new(188, 162, 118, 255);
        private static readonly Color32 TerracottaClay = new(196, 102, 64, 255);
        private static readonly Color32 CowhideWhite = new(235, 230, 222, 255);
        private static readonly Color32 CowhideBlack = new(42, 38, 36, 255);
        private static readonly Color32 HorseDun = new(172, 112, 70, 255);
        private static readonly Color32 HorseBlack = new(38, 34, 32, 255);
        private static readonly Color32 PlumeRed = new(210, 48, 42, 255);
        private static readonly Color32 TurquoiseAwning = new(52, 165, 172, 255);
        private static readonly Color32 RedOchreAwning = new(188, 62, 45, 255);
        private static readonly Color32 LimestonePaved = new(222, 214, 198, 255);
        private static readonly Color32 MudbrickSunDried = new(168, 142, 112, 255);

        #endregion

        #region 1. Articulated 3D Human Population (12 Core Egyptian Roles)

        public static Mesh CreatePriestMesh(float height = 1.8f)
        {
            var mesh = new Mesh { name = "StylizedHeroPriest" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 1. Shaved Head / Cranial Contour (stepped anatomical scalp)
            AddBox(verts, colors, tris, new Vector3(-0.15f, 1.48f, -0.15f), new Vector3(0.30f, 0.28f, 0.30f), SkinPriest);
            AddBox(verts, colors, tris, new Vector3(-0.13f, 1.74f, -0.13f), new Vector3(0.26f, 0.08f, 0.26f), SkinPriest); // Cranial dome
            AddBox(verts, colors, tris, new Vector3(-0.12f, 1.42f, 0.08f), new Vector3(0.24f, 0.22f, 0.10f), SkinPriest); // Face plane
            AddBox(verts, colors, tris, new Vector3(-0.03f, 1.48f, 0.16f), new Vector3(0.06f, 0.10f, 0.05f), SkinPriest); // Nose bridge
            AddBox(verts, colors, tris, new Vector3(-0.08f, 1.34f, -0.08f), new Vector3(0.16f, 0.14f, 0.16f), SkinPriest); // Neck taper

            // 2. Wesekh Broad Collar (concentric gold, turquoise faience, and lapis rings)
            AddBox(verts, colors, tris, new Vector3(-0.26f, 1.32f, -0.22f), new Vector3(0.52f, 0.05f, 0.44f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(-0.24f, 1.28f, -0.20f), new Vector3(0.48f, 0.05f, 0.40f), TurquoiseFaience);
            AddBox(verts, colors, tris, new Vector3(-0.22f, 1.24f, -0.18f), new Vector3(0.44f, 0.05f, 0.36f), LapisBlue);

            // 3. Torso with Ceremonial Leopard Pelt Sash
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.82f, -0.15f), new Vector3(0.44f, 0.44f, 0.30f), SkinPriest);
            // Leopard skin sash draped over left shoulder across chest
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.80f, -0.17f), new Vector3(0.14f, 0.54f, 0.34f), LeatherBrown);
            AddBox(verts, colors, tris, new Vector3(-0.18f, 0.90f, 0.15f), new Vector3(0.10f, 0.12f, 0.04f), CowhideBlack); // Leopard spot rosette
            AddBox(verts, colors, tris, new Vector3(-0.16f, 1.12f, 0.15f), new Vector3(0.08f, 0.10f, 0.04f), CowhideBlack); // Leopard spot rosette
            // Dangling leopard paw with bronze claws at hip
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.70f, 0.12f), new Vector3(0.10f, 0.14f, 0.08f), LeatherBrown);
            AddBox(verts, colors, tris, new Vector3(-0.21f, 0.67f, 0.14f), new Vector3(0.08f, 0.04f, 0.04f), BronzePolished); // Claws

            // 4. Bleached Pleated Linen Shendyt Kilt with Folded Front Apron
            AddBox(verts, colors, tris, new Vector3(-0.24f, 0.42f, -0.18f), new Vector3(0.48f, 0.42f, 0.36f), LinenBleached);
            AddBox(verts, colors, tris, new Vector3(-0.10f, 0.38f, 0.14f), new Vector3(0.20f, 0.44f, 0.06f), LinenNatural); // Front fan drape

            // 5. Anatomical Legs & Papyrus Woven Sandals
            // Thighs
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.22f, -0.12f), new Vector3(0.16f, 0.22f, 0.24f), SkinPriest);
            AddBox(verts, colors, tris, new Vector3(0.04f, 0.22f, -0.12f), new Vector3(0.16f, 0.22f, 0.24f), SkinPriest);
            // Muscular calves with ankle taper
            AddBox(verts, colors, tris, new Vector3(-0.19f, 0.04f, -0.11f), new Vector3(0.14f, 0.20f, 0.22f), SkinPriest);
            AddBox(verts, colors, tris, new Vector3(0.05f, 0.04f, -0.11f), new Vector3(0.14f, 0.20f, 0.22f), SkinPriest);
            // Sandals: woven papyrus sole + thong straps
            AddBox(verts, colors, tris, new Vector3(-0.21f, 0.0f, -0.14f), new Vector3(0.18f, 0.04f, 0.30f), PalmWicker);
            AddBox(verts, colors, tris, new Vector3(0.03f, 0.0f, -0.14f), new Vector3(0.18f, 0.04f, 0.30f), PalmWicker);
            AddBox(verts, colors, tris, new Vector3(-0.14f, 0.04f, 0.02f), new Vector3(0.04f, 0.06f, 0.04f), LeatherBrown); // Sandal strap
            AddBox(verts, colors, tris, new Vector3(0.10f, 0.04f, 0.02f), new Vector3(0.04f, 0.06f, 0.04f), LeatherBrown); // Sandal strap

            // 6. Raised Arms Presenting Spouted Bronze Libation Cup (Heqa)
            AddBox(verts, colors, tris, new Vector3(-0.32f, 1.05f, 0.02f), new Vector3(0.10f, 0.32f, 0.12f), SkinPriest); // Left arm
            AddBox(verts, colors, tris, new Vector3(0.22f, 1.05f, 0.02f), new Vector3(0.10f, 0.32f, 0.12f), SkinPriest);  // Right arm
            AddBox(verts, colors, tris, new Vector3(-0.24f, 1.25f, 0.14f), new Vector3(0.14f, 0.10f, 0.16f), SkinPriest); // Hands
            AddBox(verts, colors, tris, new Vector3(0.10f, 1.25f, 0.14f), new Vector3(0.14f, 0.10f, 0.16f), SkinPriest);
            // Bronze libation bowl & pouring spout
            AddBox(verts, colors, tris, new Vector3(-0.12f, 1.28f, 0.22f), new Vector3(0.24f, 0.12f, 0.20f), BronzePolished);
            AddBox(verts, colors, tris, new Vector3(-0.04f, 1.32f, 0.40f), new Vector3(0.08f, 0.06f, 0.10f), BronzePolished); // Spout
            AddBox(verts, colors, tris, new Vector3(-0.02f, 1.18f, 0.44f), new Vector3(0.04f, 0.16f, 0.04f), TurquoiseFaience); // Sacred water stream

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateScribeMesh(float height = 1.3f)
        {
            var mesh = new Mesh { name = "StylizedHeroScribe" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 1. Cross-legged Seated Base with Natural Linen Folds
            AddBox(verts, colors, tris, new Vector3(-0.36f, 0.0f, -0.32f), new Vector3(0.72f, 0.26f, 0.64f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(-0.38f, 0.04f, -0.15f), new Vector3(0.18f, 0.20f, 0.38f), LinenBleached); // Left knee fold
            AddBox(verts, colors, tris, new Vector3(0.20f, 0.04f, -0.15f), new Vector3(0.18f, 0.20f, 0.38f), LinenBleached);  // Right knee fold

            // 2. Upright Torso & Neck
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.26f, -0.16f), new Vector3(0.44f, 0.50f, 0.30f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.08f, 0.72f, -0.08f), new Vector3(0.16f, 0.12f, 0.16f), SkinEgyptian); // Neck
            // Beaded pectoral necklace
            AddBox(verts, colors, tris, new Vector3(-0.16f, 0.68f, -0.14f), new Vector3(0.32f, 0.06f, 0.28f), TurquoiseFaience);

            // 3. Tiered Black Egyptian Bob Wig with Ear Cutouts & Face
            AddBox(verts, colors, tris, new Vector3(-0.18f, 0.80f, -0.20f), new Vector3(0.36f, 0.34f, 0.38f), HorseBlack);
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.76f, -0.12f), new Vector3(0.40f, 0.22f, 0.26f), HorseBlack); // Flared side locks
            AddBox(verts, colors, tris, new Vector3(-0.13f, 0.80f, 0.08f), new Vector3(0.26f, 0.24f, 0.12f), SkinEgyptian); // Face
            AddBox(verts, colors, tris, new Vector3(-0.03f, 0.86f, 0.18f), new Vector3(0.06f, 0.08f, 0.04f), SkinEgyptian); // Nose wedge
            AddBox(verts, colors, tris, new Vector3(-0.11f, 0.90f, 0.14f), new Vector3(0.22f, 0.04f, 0.05f), HorseBlack);   // Kohl eye paint line

            // 4. Unrolled Papyrus Scroll across Lap with Hieratic Text Lines
            AddBox(verts, colors, tris, new Vector3(-0.28f, 0.27f, 0.04f), new Vector3(0.56f, 0.04f, 0.28f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(-0.31f, 0.27f, 0.04f), new Vector3(0.04f, 0.06f, 0.28f), CedarTimber); // Left scroll roll
            AddBox(verts, colors, tris, new Vector3(0.27f, 0.27f, 0.04f), new Vector3(0.04f, 0.06f, 0.28f), CedarTimber);  // Right scroll roll
            // Hieratic black & red ink column entries
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.29f, 0.08f), new Vector3(0.12f, 0.01f, 0.18f), HorseBlack);
            AddBox(verts, colors, tris, new Vector3(-0.04f, 0.29f, 0.08f), new Vector3(0.10f, 0.01f, 0.18f), PlumeRed);
            AddBox(verts, colors, tris, new Vector3(0.10f, 0.29f, 0.08f), new Vector3(0.12f, 0.01f, 0.18f), HorseBlack);

            // 5. Right Arm Extended Holding Reed Stylus
            AddBox(verts, colors, tris, new Vector3(0.14f, 0.36f, 0.08f), new Vector3(0.20f, 0.10f, 0.12f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(0.28f, 0.33f, 0.14f), new Vector3(0.08f, 0.08f, 0.10f), SkinEgyptian); // Hand
            AddBox(verts, colors, tris, new Vector3(0.29f, 0.31f, 0.12f), new Vector3(0.03f, 0.03f, 0.18f), CedarTimber);  // Reed stylus

            // 6. Wooden Scribal Ink Palette & Ink Cakes
            AddBox(verts, colors, tris, new Vector3(0.38f, 0.02f, -0.12f), new Vector3(0.14f, 0.06f, 0.36f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(0.40f, 0.07f, -0.08f), new Vector3(0.09f, 0.03f, 0.09f), PlumeRed);   // Red pigment cake
            AddBox(verts, colors, tris, new Vector3(0.40f, 0.07f, 0.08f), new Vector3(0.09f, 0.03f, 0.09f), HorseBlack); // Carbon black pigment cake

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateInfantrySoldierMesh(float height = 1.8f)
        {
            var mesh = new Mesh { name = "StylizedHeroSoldier" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 1. Bronze Skullcap Helmet with Temporal Flaps
            AddBox(verts, colors, tris, new Vector3(-0.16f, 1.48f, -0.16f), new Vector3(0.32f, 0.30f, 0.32f), BronzePolished);
            AddBox(verts, colors, tris, new Vector3(-0.18f, 1.44f, -0.06f), new Vector3(0.03f, 0.18f, 0.14f), BronzePolished); // Left ear flap
            AddBox(verts, colors, tris, new Vector3(0.15f, 1.44f, -0.06f), new Vector3(0.03f, 0.18f, 0.14f), BronzePolished);  // Right ear flap
            AddBox(verts, colors, tris, new Vector3(-0.13f, 1.42f, 0.06f), new Vector3(0.26f, 0.22f, 0.12f), SkinEgyptian);    // Face
            AddBox(verts, colors, tris, new Vector3(-0.03f, 1.47f, 0.16f), new Vector3(0.06f, 0.09f, 0.05f), SkinEgyptian);    // Nose

            // 2. Muscular Torso with Crossed Rawhide Harness & Central Bronze Medallion
            AddBox(verts, colors, tris, new Vector3(-0.24f, 0.84f, -0.16f), new Vector3(0.48f, 0.58f, 0.32f), SkinEgyptian);
            // Crossed leather straps
            AddBox(verts, colors, tris, new Vector3(-0.25f, 0.98f, -0.17f), new Vector3(0.50f, 0.10f, 0.34f), LeatherBrown);
            AddBox(verts, colors, tris, new Vector3(-0.08f, 0.95f, 0.16f), new Vector3(0.16f, 0.16f, 0.04f), BronzePolished); // Central chest disc

            // 3. Stiff Triangular Linen Groin Guard Kilt with Hardened Leather Sporran
            AddBox(verts, colors, tris, new Vector3(-0.24f, 0.44f, -0.18f), new Vector3(0.48f, 0.44f, 0.36f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(-0.14f, 0.40f, 0.16f), new Vector3(0.28f, 0.44f, 0.08f), LeatherBrown); // Hardened leather flap
            AddBox(verts, colors, tris, new Vector3(-0.08f, 0.48f, 0.22f), new Vector3(0.16f, 0.10f, 0.04f), BronzePolished); // Studded rim

            // 4. Muscular Combat Legs & Calves
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.22f, -0.12f), new Vector3(0.16f, 0.24f, 0.24f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(0.06f, 0.22f, -0.12f), new Vector3(0.16f, 0.24f, 0.24f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.21f, 0.04f, -0.11f), new Vector3(0.14f, 0.20f, 0.22f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(0.07f, 0.04f, -0.11f), new Vector3(0.14f, 0.20f, 0.22f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.0f, -0.14f), new Vector3(0.16f, 0.04f, 0.28f), LeatherBrown);
            AddBox(verts, colors, tris, new Vector3(0.06f, 0.0f, -0.14f), new Vector3(0.16f, 0.04f, 0.28f), LeatherBrown);

            // 5. Arched Cowhide Tower Shield (Nguni pattern) with Bronze Boss & Rim
            AddBox(verts, colors, tris, new Vector3(-0.48f, 0.44f, -0.06f), new Vector3(0.08f, 1.05f, 0.54f), CowhideWhite);
            AddBox(verts, colors, tris, new Vector3(-0.49f, 0.65f, 0.02f), new Vector3(0.08f, 0.40f, 0.36f), CowhideBlack); // Dark hide dapple
            AddBox(verts, colors, tris, new Vector3(-0.50f, 0.88f, 0.14f), new Vector3(0.06f, 0.18f, 0.18f), BronzePolished); // Conical boss
            AddBox(verts, colors, tris, new Vector3(-0.49f, 1.42f, -0.06f), new Vector3(0.08f, 0.06f, 0.54f), BronzePolished); // Top rim

            // 6. Socketed Bronze Spear in Right Hand (length 2.5m)
            AddBox(verts, colors, tris, new Vector3(0.32f, 0.0f, 0.15f), new Vector3(0.06f, 2.45f, 0.06f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(0.28f, 2.45f, 0.12f), new Vector3(0.14f, 0.40f, 0.12f), BronzePolished); // Socketed leaf blade
            AddBox(verts, colors, tris, new Vector3(0.22f, 0.95f, 0.10f), new Vector3(0.14f, 0.12f, 0.14f), SkinEgyptian);   // Gripping hand

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreatePharaohMesh(float height = 1.9f)
        {
            var mesh = new Mesh { name = "StylizedHeroPharaoh" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 1. Carved Stepped Limestone Dais Plinth
            AddBox(verts, colors, tris, new Vector3(-0.50f, 0.0f, -0.50f), new Vector3(1.0f, 0.08f, 1.0f), LimestonePaved);
            AddBox(verts, colors, tris, new Vector3(-0.44f, 0.08f, -0.44f), new Vector3(0.88f, 0.06f, 0.88f), LimestonePaved);

            // 2. Sculpted Anatomical Legs & Royal Golden Sandals with Upturned Curls
            // Thighs
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.30f, -0.12f), new Vector3(0.18f, 0.26f, 0.24f), SkinNoble);
            AddBox(verts, colors, tris, new Vector3(0.04f, 0.30f, -0.12f), new Vector3(0.18f, 0.26f, 0.24f), SkinNoble);
            // Muscular calves with ankle contour
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.16f, -0.11f), new Vector3(0.15f, 0.18f, 0.22f), SkinNoble);
            AddBox(verts, colors, tris, new Vector3(0.05f, 0.16f, -0.11f), new Vector3(0.15f, 0.18f, 0.22f), SkinNoble);
            // Golden sandals with toe curls
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.14f, -0.13f), new Vector3(0.18f, 0.04f, 0.30f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(0.04f, 0.14f, -0.13f), new Vector3(0.18f, 0.04f, 0.30f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(-0.16f, 0.18f, 0.14f), new Vector3(0.06f, 0.05f, 0.06f), GoldPharaonic); // Left toe curl
            AddBox(verts, colors, tris, new Vector3(0.10f, 0.18f, 0.14f), new Vector3(0.06f, 0.05f, 0.06f), GoldPharaonic);  // Right toe curl

            // 3. Golden Pleated Shendyt Apron, Cartouche Buckle & Bull's Tail
            AddBox(verts, colors, tris, new Vector3(-0.26f, 0.54f, -0.18f), new Vector3(0.52f, 0.44f, 0.36f), GoldPharaonic);
            // Flared triangular front apron
            AddBox(verts, colors, tris, new Vector3(-0.12f, 0.48f, 0.16f), new Vector3(0.24f, 0.48f, 0.06f), GoldPharaonic);
            // Turquoise cartouche belt buckle
            AddBox(verts, colors, tris, new Vector3(-0.07f, 0.92f, 0.17f), new Vector3(0.14f, 0.08f, 0.04f), TurquoiseFaience);
            // Golden bull tail hanging behind kilt
            AddBox(verts, colors, tris, new Vector3(-0.04f, 0.24f, -0.22f), new Vector3(0.08f, 0.44f, 0.06f), GoldPharaonic);

            // 4. Majestic Torso with 4-Tier Wesekh Collar (Gold, Carnelian, Turquoise, Lapis)
            AddBox(verts, colors, tris, new Vector3(-0.25f, 0.98f, -0.16f), new Vector3(0.50f, 0.52f, 0.32f), SkinNoble);
            AddBox(verts, colors, tris, new Vector3(-0.31f, 1.44f, -0.23f), new Vector3(0.62f, 0.05f, 0.46f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(-0.29f, 1.39f, -0.21f), new Vector3(0.58f, 0.05f, 0.42f), PlumeRed); // Carnelian
            AddBox(verts, colors, tris, new Vector3(-0.27f, 1.34f, -0.19f), new Vector3(0.54f, 0.05f, 0.38f), TurquoiseFaience);
            AddBox(verts, colors, tris, new Vector3(-0.25f, 1.29f, -0.17f), new Vector3(0.50f, 0.05f, 0.34f), LapisBlue);

            // 5. Head, Winged Nemes Headdress, Divine Braided Beard & Golden Uraeus
            AddBox(verts, colors, tris, new Vector3(-0.15f, 1.52f, 0.06f), new Vector3(0.30f, 0.26f, 0.12f), SkinNoble); // Face
            AddBox(verts, colors, tris, new Vector3(-0.03f, 1.58f, 0.16f), new Vector3(0.06f, 0.10f, 0.06f), SkinNoble); // Nose
            // Divine curved braided false beard
            AddBox(verts, colors, tris, new Vector3(-0.04f, 1.36f, 0.15f), new Vector3(0.08f, 0.20f, 0.06f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(-0.04f, 1.32f, 0.18f), new Vector3(0.08f, 0.06f, 0.06f), LapisBlue);

            // Nemes Crown Dome (Lapis)
            AddBox(verts, colors, tris, new Vector3(-0.22f, 1.62f, -0.22f), new Vector3(0.44f, 0.36f, 0.40f), LapisBlue);
            // Outward-Flaring Trapezoidal Nemes Wings (left and right)
            AddBox(verts, colors, tris, new Vector3(-0.38f, 1.50f, -0.16f), new Vector3(0.16f, 0.32f, 0.30f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(0.22f, 1.50f, -0.16f), new Vector3(0.16f, 0.32f, 0.30f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(-0.40f, 1.54f, -0.12f), new Vector3(0.04f, 0.24f, 0.22f), LapisBlue);
            AddBox(verts, colors, tris, new Vector3(0.36f, 1.54f, -0.12f), new Vector3(0.04f, 0.24f, 0.22f), LapisBlue);
            // Front Nemes Lapels Draping over Chest
            AddBox(verts, colors, tris, new Vector3(-0.26f, 1.32f, 0.10f), new Vector3(0.12f, 0.34f, 0.08f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(0.14f, 1.32f, 0.10f), new Vector3(0.12f, 0.34f, 0.08f), GoldPharaonic);
            // Golden Uraeus Cobra Crest with Expanded Hood
            AddBox(verts, colors, tris, new Vector3(-0.04f, 1.88f, 0.14f), new Vector3(0.08f, 0.14f, 0.06f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(-0.06f, 1.94f, 0.16f), new Vector3(0.12f, 0.08f, 0.04f), PlumeRed); // Cobra hood flare

            // 6. Cross-Armed Regalia: Royal Crook (Heka) & Flail (Nekhakha)
            AddBox(verts, colors, tris, new Vector3(-0.26f, 1.15f, 0.12f), new Vector3(0.22f, 0.14f, 0.14f), SkinNoble);
            AddBox(verts, colors, tris, new Vector3(0.04f, 1.15f, 0.12f), new Vector3(0.22f, 0.14f, 0.14f), SkinNoble);
            // Golden Crook (Heka) in right hand
            AddBox(verts, colors, tris, new Vector3(0.12f, 1.05f, 0.24f), new Vector3(0.05f, 0.44f, 0.05f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(0.12f, 1.49f, 0.24f), new Vector3(0.14f, 0.12f, 0.05f), LapisBlue); // Crook bend
            AddBox(verts, colors, tris, new Vector3(0.23f, 1.41f, 0.24f), new Vector3(0.05f, 0.10f, 0.05f), GoldPharaonic);
            // Flail (Nekhakha) in left hand
            AddBox(verts, colors, tris, new Vector3(-0.16f, 1.05f, 0.24f), new Vector3(0.05f, 0.40f, 0.05f), BronzePolished);
            AddBox(verts, colors, tris, new Vector3(-0.24f, 1.38f, 0.24f), new Vector3(0.14f, 0.20f, 0.06f), GoldPharaonic); // Beaded flail head

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateArtisanMesh(float height = 1.6f)
        {
            var mesh = new Mesh { name = "StylizedHeroArtisan" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Seated blacksmith craftsman on low wooden stool
            AddBox(verts, colors, tris, new Vector3(-0.25f, 0.0f, -0.20f), new Vector3(0.50f, 0.32f, 0.40f), CedarTimber);
            // Torso bent forward over work
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.32f, -0.10f), new Vector3(0.44f, 0.46f, 0.28f), SkinEgyptian);
            // Coarse leather work apron
            AddBox(verts, colors, tris, new Vector3(-0.24f, 0.28f, 0.10f), new Vector3(0.48f, 0.40f, 0.12f), LeatherBrown);
            // Cropped black hair
            AddBox(verts, colors, tris, new Vector3(-0.16f, 0.78f, -0.05f), new Vector3(0.32f, 0.26f, 0.28f), HorseBlack);
            AddBox(verts, colors, tris, new Vector3(-0.13f, 0.76f, 0.15f), new Vector3(0.26f, 0.22f, 0.10f), SkinEgyptian);

            // Dark diorite stone anvil block
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.0f, 0.35f), new Vector3(0.40f, 0.42f, 0.35f), CowhideBlack);
            // Right arm raised holding bronze hammer
            AddBox(verts, colors, tris, new Vector3(0.22f, 0.65f, 0.15f), new Vector3(0.14f, 0.32f, 0.14f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(0.26f, 0.90f, 0.20f), new Vector3(0.08f, 0.18f, 0.28f), BronzePolished); // Hammer head
            // Left arm holding bronze khopesh blade blank on the anvil
            AddBox(verts, colors, tris, new Vector3(-0.25f, 0.40f, 0.20f), new Vector3(0.16f, 0.12f, 0.24f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.08f, 0.43f, 0.40f), new Vector3(0.16f, 0.04f, 0.32f), BronzePolished);

            // Small clay smelting crucible bowl beside anvil with hot coals
            AddBox(verts, colors, tris, new Vector3(0.28f, 0.0f, 0.40f), new Vector3(0.24f, 0.20f, 0.24f), TerracottaClay);
            AddBox(verts, colors, tris, new Vector3(0.31f, 0.18f, 0.43f), new Vector3(0.18f, 0.04f, 0.18f), PlumeRed); // Glowing ember

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateMerchantMesh(float height = 1.7f)
        {
            var mesh = new Mesh { name = "StylizedHeroMerchant" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Standing posture behind trade stand
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.0f, -0.12f), new Vector3(0.16f, 0.48f, 0.24f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(0.04f, 0.0f, -0.12f), new Vector3(0.16f, 0.48f, 0.24f), SkinEgyptian);
            // Fine natural linen kilt with turquoise sash
            AddBox(verts, colors, tris, new Vector3(-0.24f, 0.48f, -0.18f), new Vector3(0.48f, 0.46f, 0.36f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(-0.25f, 0.88f, -0.19f), new Vector3(0.50f, 0.08f, 0.38f), TurquoiseFaience);
            // Torso and beaded collar
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.94f, -0.15f), new Vector3(0.44f, 0.48f, 0.30f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.24f, 1.34f, -0.18f), new Vector3(0.48f, 0.10f, 0.36f), GoldPharaonic);
            // Styled black wig
            AddBox(verts, colors, tris, new Vector3(-0.18f, 1.44f, -0.18f), new Vector3(0.36f, 0.30f, 0.36f), HorseBlack);
            AddBox(verts, colors, tris, new Vector3(-0.14f, 1.42f, 0.08f), new Vector3(0.28f, 0.24f, 0.10f), SkinEgyptian);

            // Left hand holding up a bronze balance scale
            AddBox(verts, colors, tris, new Vector3(-0.35f, 1.10f, 0.15f), new Vector3(0.14f, 0.28f, 0.14f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.48f, 1.36f, 0.20f), new Vector3(0.36f, 0.04f, 0.04f), BronzePolished); // Beam
            AddBox(verts, colors, tris, new Vector3(-0.48f, 1.20f, 0.18f), new Vector3(0.10f, 0.04f, 0.10f), BronzePolished); // Left pan
            AddBox(verts, colors, tris, new Vector3(-0.22f, 1.20f, 0.18f), new Vector3(0.10f, 0.04f, 0.10f), BronzePolished); // Right pan

            // Wooden merchandise bench in front with silver debens
            AddBox(verts, colors, tris, new Vector3(-0.40f, 0.0f, 0.35f), new Vector3(0.80f, 0.65f, 0.35f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-0.25f, 0.66f, 0.42f), new Vector3(0.18f, 0.04f, 0.18f), LinenBleached); // Silver coil
            AddBox(verts, colors, tris, new Vector3(0.08f, 0.66f, 0.40f), new Vector3(0.22f, 0.12f, 0.22f), TerracottaClay); // Scent jar

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateArcherMesh(float height = 1.8f)
        {
            var mesh = new Mesh { name = "StylizedHeroArcher" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 1. Dynamic Shooting Stance (left foot advanced forward, right foot braced back)
            // Left leg
            AddBox(verts, colors, tris, new Vector3(-0.24f, 0.22f, -0.24f), new Vector3(0.16f, 0.26f, 0.24f), SkinEgyptian); // Thigh
            AddBox(verts, colors, tris, new Vector3(-0.23f, 0.04f, -0.22f), new Vector3(0.14f, 0.20f, 0.22f), SkinEgyptian); // Muscular calf
            AddBox(verts, colors, tris, new Vector3(-0.25f, 0.0f, -0.26f), new Vector3(0.16f, 0.04f, 0.28f), LeatherBrown);  // Sandal
            // Right leg
            AddBox(verts, colors, tris, new Vector3(0.08f, 0.22f, 0.08f), new Vector3(0.16f, 0.26f, 0.24f), SkinEgyptian);  // Thigh
            AddBox(verts, colors, tris, new Vector3(0.09f, 0.04f, 0.09f), new Vector3(0.14f, 0.20f, 0.22f), SkinEgyptian);  // Calf
            AddBox(verts, colors, tris, new Vector3(0.08f, 0.0f, 0.08f), new Vector3(0.16f, 0.04f, 0.28f), LeatherBrown);   // Sandal

            // 2. Short Archer Kilt with Dyed Red Border & Turquoise Belt Sash
            AddBox(verts, colors, tris, new Vector3(-0.24f, 0.46f, -0.18f), new Vector3(0.48f, 0.42f, 0.36f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(-0.25f, 0.44f, -0.19f), new Vector3(0.50f, 0.08f, 0.38f), PlumeRed);
            AddBox(verts, colors, tris, new Vector3(-0.25f, 0.84f, -0.19f), new Vector3(0.50f, 0.06f, 0.38f), TurquoiseFaience); // Belt

            // 3. Tanned Torso with Diagonal Rawhide Quiver Strap
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.88f, -0.15f), new Vector3(0.44f, 0.52f, 0.30f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.24f, 0.94f, -0.16f), new Vector3(0.48f, 0.10f, 0.32f), LeatherBrown); // Diagonal harness
            AddBox(verts, colors, tris, new Vector3(-0.06f, 0.98f, 0.15f), new Vector3(0.12f, 0.08f, 0.04f), BronzePolished); // Copper buckle

            // 4. Archer Hair Wig, Forehead Headband & Facial Features
            AddBox(verts, colors, tris, new Vector3(-0.16f, 1.42f, -0.16f), new Vector3(0.32f, 0.30f, 0.32f), HorseBlack);
            AddBox(verts, colors, tris, new Vector3(-0.17f, 1.58f, -0.17f), new Vector3(0.34f, 0.06f, 0.34f), PlumeRed);
            AddBox(verts, colors, tris, new Vector3(-0.13f, 1.40f, 0.08f), new Vector3(0.26f, 0.24f, 0.12f), SkinEgyptian); // Face
            AddBox(verts, colors, tris, new Vector3(-0.03f, 1.45f, 0.18f), new Vector3(0.06f, 0.08f, 0.05f), SkinEgyptian); // Nose

            // 5. Left Arm Extended Holding Composite Recurve Bow (with horn tips & string)
            AddBox(verts, colors, tris, new Vector3(0.18f, 1.15f, 0.14f), new Vector3(0.34f, 0.11f, 0.12f), SkinEgyptian); // Arm
            AddBox(verts, colors, tris, new Vector3(0.40f, 1.13f, 0.13f), new Vector3(0.10f, 0.13f, 0.14f), LeatherBrown); // Leather bracer
            AddBox(verts, colors, tris, new Vector3(0.50f, 1.12f, 0.15f), new Vector3(0.08f, 0.10f, 0.08f), SkinEgyptian); // Left hand
            // Composite recurve bow stave
            AddBox(verts, colors, tris, new Vector3(0.53f, 0.70f, 0.18f), new Vector3(0.05f, 0.95f, 0.05f), CedarTimber); // Central cedar limb
            AddBox(verts, colors, tris, new Vector3(0.52f, 1.62f, 0.22f), new Vector3(0.06f, 0.16f, 0.06f), CowhideBlack); // Upper horn recurve tip
            AddBox(verts, colors, tris, new Vector3(0.52f, 0.56f, 0.22f), new Vector3(0.06f, 0.16f, 0.06f), CowhideBlack); // Lower horn recurve tip
            AddBox(verts, colors, tris, new Vector3(0.51f, 0.60f, 0.12f), new Vector3(0.01f, 1.14f, 0.01f), LinenBleached); // Bowstring

            // 6. Right Arm Drawn Back in Full Draw Anchor
            AddBox(verts, colors, tris, new Vector3(-0.28f, 1.20f, 0.02f), new Vector3(0.18f, 0.12f, 0.12f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.12f, 1.22f, 0.12f), new Vector3(0.10f, 0.08f, 0.08f), SkinEgyptian); // Gripping hand at cheek
            AddBox(verts, colors, tris, new Vector3(-0.04f, 1.24f, 0.14f), new Vector3(0.56f, 0.02f, 0.02f), CedarTimber);  // Nocked arrow shaft
            AddBox(verts, colors, tris, new Vector3(0.51f, 1.24f, 0.14f), new Vector3(0.06f, 0.04f, 0.03f), BronzePolished); // Bronze arrowhead

            // 7. Cylindrical Leather Arrow Quiver Strapped on Back with 6 Fletched Arrows
            AddBox(verts, colors, tris, new Vector3(-0.14f, 0.82f, -0.34f), new Vector3(0.18f, 0.64f, 0.18f), LeatherBrown);
            AddBox(verts, colors, tris, new Vector3(-0.12f, 1.44f, -0.32f), new Vector3(0.03f, 0.16f, 0.03f), CedarTimber);  // Arrow 1 shaft
            AddBox(verts, colors, tris, new Vector3(-0.06f, 1.44f, -0.32f), new Vector3(0.03f, 0.16f, 0.03f), CedarTimber);  // Arrow 2 shaft
            AddBox(verts, colors, tris, new Vector3(-0.09f, 1.44f, -0.26f), new Vector3(0.03f, 0.16f, 0.03f), CedarTimber);  // Arrow 3 shaft
            AddBox(verts, colors, tris, new Vector3(-0.13f, 1.54f, -0.33f), new Vector3(0.05f, 0.10f, 0.05f), CowhideWhite); // White fletching 1
            AddBox(verts, colors, tris, new Vector3(-0.07f, 1.54f, -0.33f), new Vector3(0.05f, 0.10f, 0.05f), PlumeRed);     // Red fletching 2
            AddBox(verts, colors, tris, new Vector3(-0.10f, 1.54f, -0.27f), new Vector3(0.05f, 0.10f, 0.05f), CowhideWhite); // White fletching 3

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateSailorMesh(float height = 1.75f)
        {
            var mesh = new Mesh { name = "StylizedHeroSailor" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Muscular river sailor braced on barge deck
            AddBox(verts, colors, tris, new Vector3(-0.24f, 0.0f, -0.14f), new Vector3(0.18f, 0.46f, 0.26f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(0.06f, 0.0f, -0.14f), new Vector3(0.18f, 0.46f, 0.26f), SkinEgyptian);
            // Coarse rush waistcloth
            AddBox(verts, colors, tris, new Vector3(-0.25f, 0.44f, -0.18f), new Vector3(0.50f, 0.38f, 0.36f), PalmWicker);
            // Weathered muscular torso
            AddBox(verts, colors, tris, new Vector3(-0.24f, 0.82f, -0.16f), new Vector3(0.48f, 0.54f, 0.32f), SkinEgyptian);
            // Sun headcloth (linen kerchief tied at nape)
            AddBox(verts, colors, tris, new Vector3(-0.16f, 1.36f, -0.18f), new Vector3(0.32f, 0.32f, 0.36f), LinenBleached);
            AddBox(verts, colors, tris, new Vector3(-0.13f, 1.34f, 0.08f), new Vector3(0.26f, 0.24f, 0.10f), SkinEgyptian);

            // Both hands gripping 3.8-meter cedar steering sweep oar angled into water
            AddBox(verts, colors, tris, new Vector3(-0.18f, 1.05f, 0.15f), new Vector3(0.36f, 0.14f, 0.14f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.06f, -0.30f, 0.20f), new Vector3(0.12f, 2.20f, 0.12f), CedarTimber); // Oar loom
            AddBox(verts, colors, tris, new Vector3(-0.12f, -0.65f, 0.22f), new Vector3(0.24f, 0.45f, 0.06f), CedarTimber); // Oar blade

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateBuilderMesh(float height = 1.75f)
        {
            var mesh = new Mesh { name = "StylizedHeroBuilder" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Stonemason bending over dressed limestone block
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.0f, -0.16f), new Vector3(0.16f, 0.44f, 0.26f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(0.06f, 0.0f, -0.16f), new Vector3(0.16f, 0.44f, 0.26f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.24f, 0.42f, -0.18f), new Vector3(0.48f, 0.40f, 0.36f), LinenNatural);
            // Inclined forward torso
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.78f, -0.05f), new Vector3(0.44f, 0.48f, 0.32f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.16f, 1.20f, 0.05f), new Vector3(0.32f, 0.28f, 0.30f), HorseBlack);

            // Dressed limestone ashlar block being shaped
            AddBox(verts, colors, tris, new Vector3(-0.45f, 0.0f, 0.30f), new Vector3(0.90f, 0.55f, 0.55f), LimestonePaved);
            // Left hand holding copper chisel on edge
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.60f, 0.25f), new Vector3(0.14f, 0.14f, 0.20f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.10f, 0.55f, 0.40f), new Vector3(0.04f, 0.16f, 0.04f), BronzePolished);
            // Right hand raised holding wooden mason's mallet
            AddBox(verts, colors, tris, new Vector3(0.18f, 0.75f, 0.20f), new Vector3(0.14f, 0.28f, 0.14f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(0.15f, 1.02f, 0.25f), new Vector3(0.18f, 0.14f, 0.14f), CedarTimber);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateNobleMesh(float height = 1.8f)
        {
            var mesh = new Mesh { name = "StylizedHeroNoble" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Noble standing in elegant posture
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.0f, -0.12f), new Vector3(0.16f, 0.45f, 0.24f), SkinNoble);
            AddBox(verts, colors, tris, new Vector3(0.04f, 0.0f, -0.12f), new Vector3(0.16f, 0.45f, 0.24f), SkinNoble);
            // Flowing sheer white pleated linen tunic reaching calves
            AddBox(verts, colors, tris, new Vector3(-0.28f, 0.35f, -0.22f), new Vector3(0.56f, 0.95f, 0.44f), LinenBleached);
            // Broad multi-colored faience wesekh collar
            AddBox(verts, colors, tris, new Vector3(-0.30f, 1.25f, -0.20f), new Vector3(0.60f, 0.16f, 0.40f), TurquoiseFaience);
            AddBox(verts, colors, tris, new Vector3(-0.26f, 1.28f, -0.18f), new Vector3(0.52f, 0.10f, 0.36f), GoldPharaonic);

            // Elaborate shoulder-length black curled wig
            AddBox(verts, colors, tris, new Vector3(-0.22f, 1.38f, -0.22f), new Vector3(0.44f, 0.42f, 0.42f), HorseBlack);
            AddBox(verts, colors, tris, new Vector3(-0.14f, 1.40f, 0.10f), new Vector3(0.28f, 0.24f, 0.10f), SkinNoble);
            // Scented ungual wax cone on crown of wig
            AddBox(verts, colors, tris, new Vector3(-0.08f, 1.80f, -0.08f), new Vector3(0.16f, 0.16f, 0.16f), LinenBleached);

            // Tall papyrus staff of nobility in right hand (height 2.0m)
            AddBox(verts, colors, tris, new Vector3(0.28f, 0.0f, 0.20f), new Vector3(0.05f, 2.0f, 0.05f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(0.25f, 1.95f, 0.17f), new Vector3(0.11f, 0.14f, 0.11f), MalachiteGreen); // Lotus capital

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateLaborerMesh(float height = 1.75f)
        {
            var mesh = new Mesh { name = "StylizedHeroLaborer" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Muscular worker striding forward with shoulder yoke
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.0f, -0.18f), new Vector3(0.18f, 0.46f, 0.24f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(0.06f, 0.0f, 0.05f), new Vector3(0.18f, 0.46f, 0.24f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.25f, 0.44f, -0.18f), new Vector3(0.50f, 0.38f, 0.36f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(-0.24f, 0.82f, -0.16f), new Vector3(0.48f, 0.52f, 0.32f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.16f, 1.34f, -0.16f), new Vector3(0.32f, 0.30f, 0.32f), HorseBlack);

            // Heavy cedar shoulder yoke beam across upper back (length 1.6m)
            AddBox(verts, colors, tris, new Vector3(-0.80f, 1.28f, -0.12f), new Vector3(1.60f, 0.08f, 0.12f), CedarTimber);
            // Two hanging mudbrick molds loaded with sun-dried bricks
            AddBox(verts, colors, tris, new Vector3(-0.85f, 0.45f, -0.18f), new Vector3(0.32f, 0.40f, 0.28f), MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(0.53f, 0.45f, -0.18f), new Vector3(0.32f, 0.40f, 0.28f), MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(-0.72f, 0.85f, -0.10f), new Vector3(0.04f, 0.45f, 0.04f), PalmWicker); // Rope
            AddBox(verts, colors, tris, new Vector3(0.68f, 0.85f, -0.10f), new Vector3(0.04f, 0.45f, 0.04f), PalmWicker); // Rope

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateFellahFarmerMesh()
        {
            var mesh = new Mesh { name = "StylizedHeroFarmer" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 1. Dynamic Forward Hoeing Stance
            // Left leg forward
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.22f, -0.20f), new Vector3(0.16f, 0.24f, 0.24f), SkinEgyptian); // Thigh
            AddBox(verts, colors, tris, new Vector3(-0.19f, 0.04f, -0.19f), new Vector3(0.14f, 0.20f, 0.22f), SkinEgyptian); // Calf
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.0f, -0.22f), new Vector3(0.16f, 0.04f, 0.26f), PalmWicker);    // Papyrus sandal
            // Right leg braced back
            AddBox(verts, colors, tris, new Vector3(0.04f, 0.22f, 0.06f), new Vector3(0.16f, 0.24f, 0.24f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(0.05f, 0.04f, 0.07f), new Vector3(0.14f, 0.20f, 0.22f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(0.04f, 0.0f, 0.05f), new Vector3(0.16f, 0.04f, 0.26f), PalmWicker);

            // 2. Coarse Woven Loincloth with Knotted Rope Belt & Gourd Canteen
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.42f, -0.18f), new Vector3(0.44f, 0.36f, 0.36f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(-0.23f, 0.74f, -0.19f), new Vector3(0.46f, 0.05f, 0.38f), PalmWicker); // Rope belt
            // Dried gourd water canteen hanging at right hip
            AddBox(verts, colors, tris, new Vector3(0.20f, 0.52f, -0.06f), new Vector3(0.10f, 0.16f, 0.10f), TerracottaClay);
            AddBox(verts, colors, tris, new Vector3(0.22f, 0.67f, -0.04f), new Vector3(0.06f, 0.06f, 0.06f), CedarTimber); // Wooden stopper

            // 3. Tanned Bent Muscular Torso & Scapula Contours
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.74f, -0.08f), new Vector3(0.40f, 0.46f, 0.28f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.16f, 0.90f, -0.12f), new Vector3(0.32f, 0.24f, 0.08f), SkinEgyptian); // Back shoulder contours

            // 4. Straw Woven Sun Hat & Headband with Neck Protection
            AddBox(verts, colors, tris, new Vector3(-0.14f, 1.18f, 0.02f), new Vector3(0.28f, 0.26f, 0.28f), HorseBlack);
            AddBox(verts, colors, tris, new Vector3(-0.16f, 1.34f, -0.02f), new Vector3(0.32f, 0.08f, 0.34f), PalmWicker); // Hat brim
            AddBox(verts, colors, tris, new Vector3(-0.12f, 1.41f, 0.02f), new Vector3(0.24f, 0.08f, 0.24f), PalmWicker);  // Hat crown
            AddBox(verts, colors, tris, new Vector3(-0.12f, 1.14f, 0.18f), new Vector3(0.24f, 0.20f, 0.10f), SkinEgyptian); // Face
            AddBox(verts, colors, tris, new Vector3(-0.02f, 1.20f, 0.26f), new Vector3(0.05f, 0.08f, 0.04f), SkinEgyptian); // Nose

            // 5. Dual Arms Gripping Adze-Form Wooden Agricultural Hoe
            // Left arm reaching down
            AddBox(verts, colors, tris, new Vector3(-0.24f, 0.70f, 0.12f), new Vector3(0.12f, 0.32f, 0.12f), SkinEgyptian);
            // Right arm guiding upper shaft
            AddBox(verts, colors, tris, new Vector3(0.12f, 0.85f, 0.16f), new Vector3(0.12f, 0.32f, 0.12f), SkinEgyptian);
            // Curved cedar hoe handle angled into soil
            AddBox(verts, colors, tris, new Vector3(-0.10f, 0.08f, 0.30f), new Vector3(0.06f, 1.40f, 0.06f), CedarTimber);
            // Angled triangular cedar blade (adze-form)
            AddBox(verts, colors, tris, new Vector3(-0.16f, 0.02f, 0.42f), new Vector3(0.18f, 0.24f, 0.05f), CedarTimber);
            // Twisted rope truss cross-lashing connecting blade to handle
            AddBox(verts, colors, tris, new Vector3(-0.12f, 0.18f, 0.34f), new Vector3(0.10f, 0.12f, 0.08f), PalmWicker);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateHarborPorterMesh()
        {
            var mesh = new Mesh { name = "StylizedHeroPorter" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Forward-striding harbor porter
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.0f, -0.16f), new Vector3(0.16f, 0.46f, 0.24f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(0.04f, 0.0f, 0.06f), new Vector3(0.16f, 0.46f, 0.24f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.44f, -0.18f), new Vector3(0.44f, 0.36f, 0.36f), PalmWicker);
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.80f, -0.14f), new Vector3(0.40f, 0.50f, 0.28f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.15f, 1.30f, -0.14f), new Vector3(0.30f, 0.28f, 0.30f), HorseBlack);

            // Large woven palm-fiber grain basket carried on right shoulder
            AddBox(verts, colors, tris, new Vector3(0.10f, 1.15f, -0.15f), new Vector3(0.46f, 0.42f, 0.46f), PalmWicker);
            // Grain spilling slightly from top
            AddBox(verts, colors, tris, new Vector3(0.14f, 1.55f, -0.11f), new Vector3(0.38f, 0.08f, 0.38f), GoldPharaonic);
            // Right arm raised supporting basket
            AddBox(verts, colors, tris, new Vector3(0.24f, 0.95f, -0.05f), new Vector3(0.14f, 0.32f, 0.14f), SkinEgyptian);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        #endregion

        #region 2. Domestic Working Animals & Nile Fauna

        public static Mesh CreatePlowingOxMesh()
        {
            var mesh = new Mesh { name = "StylizedHeroOx" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Barrel body (robust piebald cattle)
            AddBox(verts, colors, tris, new Vector3(-0.65f, 0.55f, -1.30f), new Vector3(1.30f, 1.10f, 2.60f), CowhideWhite);
            AddBox(verts, colors, tris, new Vector3(-0.66f, 0.85f, -0.40f), new Vector3(1.32f, 0.65f, 1.20f), LeatherBrown); // Patch
            // Muscular neck and shoulder hump
            AddBox(verts, colors, tris, new Vector3(-0.45f, 0.95f, 1.05f), new Vector3(0.90f, 0.85f, 0.85f), CowhideWhite);
            AddBox(verts, colors, tris, new Vector3(-0.35f, 1.55f, 0.70f), new Vector3(0.70f, 0.45f, 0.65f), LeatherBrown); // Hump
            // Broad bovine head with black muzzle
            AddBox(verts, colors, tris, new Vector3(-0.38f, 1.05f, 1.70f), new Vector3(0.76f, 0.65f, 0.85f), CowhideWhite);
            AddBox(verts, colors, tris, new Vector3(-0.32f, 1.00f, 2.35f), new Vector3(0.64f, 0.42f, 0.35f), CowhideBlack);
            // Curved forward horns
            AddBox(verts, colors, tris, new Vector3(-0.75f, 1.55f, 1.80f), new Vector3(0.38f, 0.14f, 0.45f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(0.37f, 1.55f, 1.80f), new Vector3(0.38f, 0.14f, 0.45f), LinenNatural);
            // 4 sturdy legs
            AddBox(verts, colors, tris, new Vector3(-0.60f, 0.0f, 0.75f), new Vector3(0.32f, 0.65f, 0.36f), CowhideWhite);
            AddBox(verts, colors, tris, new Vector3(0.28f, 0.0f, 0.75f), new Vector3(0.32f, 0.65f, 0.36f), CowhideWhite);
            AddBox(verts, colors, tris, new Vector3(-0.60f, 0.0f, -1.05f), new Vector3(0.32f, 0.65f, 0.36f), CowhideWhite);
            AddBox(verts, colors, tris, new Vector3(0.28f, 0.0f, -1.05f), new Vector3(0.32f, 0.65f, 0.36f), CowhideWhite);
            // Carved cedar double yoke across withers
            AddBox(verts, colors, tris, new Vector3(-1.10f, 1.60f, 0.85f), new Vector3(2.20f, 0.16f, 0.22f), CedarTimber);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreatePackDonkeyMesh()
        {
            var mesh = new Mesh { name = "StylizedHeroDonkey" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Slender donkey body
            AddBox(verts, colors, tris, new Vector3(-0.35f, 0.45f, -0.80f), new Vector3(0.70f, 0.65f, 1.60f), LinenNatural);
            // Neck and head
            AddBox(verts, colors, tris, new Vector3(-0.22f, 0.85f, 0.55f), new Vector3(0.44f, 0.55f, 0.50f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.95f, 0.90f), new Vector3(0.40f, 0.40f, 0.60f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(-0.16f, 0.92f, 1.40f), new Vector3(0.32f, 0.26f, 0.22f), CowhideBlack);
            // Long erect donkey ears
            AddBox(verts, colors, tris, new Vector3(-0.22f, 1.35f, 0.85f), new Vector3(0.12f, 0.42f, 0.10f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(0.10f, 1.35f, 0.85f), new Vector3(0.12f, 0.42f, 0.10f), LinenNatural);
            // 4 slender legs
            AddBox(verts, colors, tris, new Vector3(-0.32f, 0.0f, 0.45f), new Vector3(0.18f, 0.52f, 0.20f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(0.14f, 0.0f, 0.45f), new Vector3(0.18f, 0.52f, 0.20f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(-0.32f, 0.0f, -0.65f), new Vector3(0.18f, 0.52f, 0.20f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(0.14f, 0.0f, -0.65f), new Vector3(0.18f, 0.52f, 0.20f), LinenNatural);
            // Twin laden wicker panniers loaded with terracotta grain amphorae
            AddBox(verts, colors, tris, new Vector3(-0.68f, 0.50f, -0.45f), new Vector3(0.34f, 0.50f, 0.90f), PalmWicker);
            AddBox(verts, colors, tris, new Vector3(0.34f, 0.50f, -0.45f), new Vector3(0.34f, 0.50f, 0.90f), PalmWicker);
            AddBox(verts, colors, tris, new Vector3(-0.62f, 0.95f, -0.25f), new Vector3(0.22f, 0.32f, 0.22f), TerracottaClay);
            AddBox(verts, colors, tris, new Vector3(0.40f, 0.95f, -0.25f), new Vector3(0.22f, 0.32f, 0.22f), TerracottaClay);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateNileWaterfowlMesh()
        {
            var mesh = new Mesh { name = "StylizedHeroWaterfowl" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Sacred White Ibis / Nile Goose
            // Body with white plumage
            AddBox(verts, colors, tris, new Vector3(-0.16f, 0.28f, -0.30f), new Vector3(0.32f, 0.26f, 0.60f), LinenBleached);
            // Black flight feather tail tip
            AddBox(verts, colors, tris, new Vector3(-0.12f, 0.34f, -0.45f), new Vector3(0.24f, 0.16f, 0.22f), CowhideBlack);
            // Slender curved neck and head
            AddBox(verts, colors, tris, new Vector3(-0.08f, 0.45f, 0.20f), new Vector3(0.16f, 0.42f, 0.16f), CowhideBlack);
            // Long downward-curved ibis bill (length 0.35m)
            AddBox(verts, colors, tris, new Vector3(-0.04f, 0.65f, 0.35f), new Vector3(0.08f, 0.08f, 0.35f), CowhideBlack);
            // Slender wading legs
            AddBox(verts, colors, tris, new Vector3(-0.10f, 0.0f, -0.05f), new Vector3(0.04f, 0.30f, 0.04f), LeatherBrown);
            AddBox(verts, colors, tris, new Vector3(0.06f, 0.0f, -0.05f), new Vector3(0.04f, 0.30f, 0.04f), LeatherBrown);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateFatTailedSheepMesh()
        {
            var mesh = new Mesh { name = "StylizedHeroSheep" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Ancient Egyptian spiral-horned fat-tailed ram
            // Woolly off-white body
            AddBox(verts, colors, tris, new Vector3(-0.35f, 0.38f, -0.65f), new Vector3(0.70f, 0.62f, 1.30f), CowhideWhite);
            // Distinct fat tail pad hanging behind
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.42f, -0.85f), new Vector3(0.40f, 0.38f, 0.25f), CowhideWhite);
            // Head in grazing posture
            AddBox(verts, colors, tris, new Vector3(-0.20f, 0.40f, 0.60f), new Vector3(0.40f, 0.38f, 0.45f), LinenNatural);
            // Horizontal spiral horns curling out
            AddBox(verts, colors, tris, new Vector3(-0.50f, 0.68f, 0.62f), new Vector3(0.32f, 0.12f, 0.16f), LeatherBrown);
            AddBox(verts, colors, tris, new Vector3(0.18f, 0.68f, 0.62f), new Vector3(0.32f, 0.12f, 0.16f), LeatherBrown);
            // 4 legs
            AddBox(verts, colors, tris, new Vector3(-0.30f, 0.0f, 0.35f), new Vector3(0.14f, 0.40f, 0.16f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(0.16f, 0.0f, 0.35f), new Vector3(0.14f, 0.40f, 0.16f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(-0.30f, 0.0f, -0.50f), new Vector3(0.14f, 0.40f, 0.16f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(0.16f, 0.0f, -0.50f), new Vector3(0.14f, 0.40f, 0.16f), LinenNatural);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateEgyptianHoundMesh()
        {
            var mesh = new Mesh { name = "StylizedHeroHound" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Sloughi / Pharaoh Hound (sleek hunting dog)
            // Sleek tan/fawn body
            AddBox(verts, colors, tris, new Vector3(-0.16f, 0.38f, -0.45f), new Vector3(0.32f, 0.36f, 0.90f), LeatherBrown);
            // Deep chest and arched waist
            AddBox(verts, colors, tris, new Vector3(-0.18f, 0.42f, 0.05f), new Vector3(0.36f, 0.38f, 0.35f), LeatherBrown);
            // Slender neck and pointed muzzle
            AddBox(verts, colors, tris, new Vector3(-0.12f, 0.68f, 0.32f), new Vector3(0.24f, 0.40f, 0.28f), LeatherBrown);
            AddBox(verts, colors, tris, new Vector3(-0.10f, 0.78f, 0.58f), new Vector3(0.20f, 0.18f, 0.35f), LeatherBrown);
            // Large erect triangular ears
            AddBox(verts, colors, tris, new Vector3(-0.14f, 1.05f, 0.36f), new Vector3(0.08f, 0.25f, 0.10f), LeatherBrown);
            AddBox(verts, colors, tris, new Vector3(0.06f, 1.05f, 0.36f), new Vector3(0.08f, 0.25f, 0.10f), LeatherBrown);
            // Curled tail
            AddBox(verts, colors, tris, new Vector3(-0.04f, 0.65f, -0.55f), new Vector3(0.08f, 0.28f, 0.12f), LeatherBrown);
            // 4 athletic slender legs
            AddBox(verts, colors, tris, new Vector3(-0.18f, 0.0f, 0.25f), new Vector3(0.10f, 0.45f, 0.12f), LeatherBrown);
            AddBox(verts, colors, tris, new Vector3(0.08f, 0.0f, 0.25f), new Vector3(0.10f, 0.45f, 0.12f), LeatherBrown);
            AddBox(verts, colors, tris, new Vector3(-0.18f, 0.0f, -0.40f), new Vector3(0.10f, 0.45f, 0.12f), LeatherBrown);
            AddBox(verts, colors, tris, new Vector3(0.08f, 0.0f, -0.40f), new Vector3(0.10f, 0.45f, 0.12f), LeatherBrown);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        #endregion

        #region 3. Naval & River Vessels

        public static Mesh CreateNileCargoBargeWithSailMesh(float length = 22f, float width = 6.5f)
        {
            var mesh = new Mesh { name = "StylizedHeroNileCargoBarge" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Spoon-shaped hull with curved Lebanese cedar planking
            AddBatteredBox(verts, colors, tris, new Vector3(-length * 0.5f, 0f, -width * 0.5f), new Vector3(length, 2.2f, width), 0.85f, CedarTimber);
            // Upturned papyriform bow terminal
            AddBox(verts, colors, tris, new Vector3(length * 0.48f, 1.2f, -width * 0.25f), new Vector3(2.4f, 2.8f, width * 0.5f), CedarTimber);
            // Upturned stern terminal
            AddBox(verts, colors, tris, new Vector3(-length * 0.54f, 1.2f, -width * 0.25f), new Vector3(2.0f, 2.4f, width * 0.5f), CedarTimber);

            // Bipod central mast (height 12m)
            AddBox(verts, colors, tris, new Vector3(-0.4f, 1.5f, -width * 0.28f), new Vector3(0.8f, 12.0f, 0.35f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-0.4f, 1.5f, width * 0.28f - 0.35f), new Vector3(0.8f, 12.0f, 0.35f), CedarTimber);
            // Upper and lower cedar yards (length 11m)
            AddBox(verts, colors, tris, new Vector3(-0.35f, 12.8f, -5.5f), new Vector3(0.7f, 0.4f, 11.0f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-0.35f, 4.5f, -5.0f), new Vector3(0.7f, 0.35f, 10.0f), CedarTimber);
            // Billowing square bleached linen sail
            AddBox(verts, colors, tris, new Vector3(0.25f, 4.7f, -4.8f), new Vector3(0.15f, 8.0f, 9.6f), LinenBleached);

            // Double steering sweeps over stern quarter
            AddBox(verts, colors, tris, new Vector3(-length * 0.56f, 0.6f, -width * 0.35f), new Vector3(0.35f, 5.2f, 0.35f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-length * 0.56f, 0.6f, width * 0.35f), new Vector3(0.35f, 5.2f, 0.35f), CedarTimber);

            // Deck cargo: Stacked amphora jars and grain crates
            AddBox(verts, colors, tris, new Vector3(-4.0f, 2.2f, -1.8f), new Vector3(3.5f, 1.6f, 3.6f), PalmWicker);
            AddBox(verts, colors, tris, new Vector3(2.0f, 2.2f, -1.5f), new Vector3(4.0f, 1.4f, 3.0f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-3.5f, 3.8f, -1.2f), new Vector3(2.5f, 1.1f, 2.4f), TerracottaClay);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        #endregion

        #region 4. Military War Vehicles & Formations

        public static Mesh CreateHistoricalWarChariotAssembly()
        {
            var mesh = new Mesh { name = "StylizedHeroWarChariotAssembly" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 1. Chariot Cab (curved wood with bronze bindings, open rear)
            AddBox(verts, colors, tris, new Vector3(-0.95f, 0.55f, -0.65f), new Vector3(1.90f, 0.85f, 1.30f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-0.98f, 0.58f, 0.60f), new Vector3(1.96f, 0.80f, 0.12f), BronzePolished);
            AddBox(verts, colors, tris, new Vector3(-0.98f, 0.58f, -0.68f), new Vector3(1.96f, 0.80f, 0.12f), BronzePolished);

            // 2. 6-Spoke Bronze Wheels on Transverse Axle (diameter 1.1m)
            AddBox(verts, colors, tris, new Vector3(-1.18f, 0.12f, -0.06f), new Vector3(0.18f, 1.05f, 0.12f), BronzePolished);
            AddBox(verts, colors, tris, new Vector3(1.00f, 0.12f, -0.06f), new Vector3(0.18f, 1.05f, 0.12f), BronzePolished);
            AddBox(verts, colors, tris, new Vector3(-1.10f, 0.58f, -0.08f), new Vector3(2.20f, 0.12f, 0.16f), CedarTimber);

            // 3. Central Draft Pole reaching forward to horse yoke (length 4.0m)
            AddBox(verts, colors, tris, new Vector3(-0.07f, 0.65f, 0.50f), new Vector3(0.14f, 0.14f, 3.80f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-1.10f, 1.25f, 3.90f), new Vector3(2.20f, 0.14f, 0.18f), CedarTimber); // Yoke

            // 4. Two Galloping Steeds (dun and black coats with ostrich feather plumes)
            AddBox(verts, colors, tris, new Vector3(-1.15f, 0.55f, 2.40f), new Vector3(0.85f, 0.95f, 2.20f), HorseDun);
            AddBox(verts, colors, tris, new Vector3(-0.95f, 1.15f, 4.30f), new Vector3(0.55f, 0.85f, 0.75f), HorseDun);
            AddBox(verts, colors, tris, new Vector3(-0.85f, 1.95f, 4.60f), new Vector3(0.35f, 0.45f, 0.35f), PlumeRed);

            AddBox(verts, colors, tris, new Vector3(0.30f, 0.55f, 2.40f), new Vector3(0.85f, 0.95f, 2.20f), HorseBlack);
            AddBox(verts, colors, tris, new Vector3(0.40f, 1.15f, 4.30f), new Vector3(0.55f, 0.85f, 0.75f), HorseBlack);
            AddBox(verts, colors, tris, new Vector3(0.50f, 1.95f, 4.60f), new Vector3(0.35f, 0.45f, 0.35f), PlumeRed);

            // 5. Chariot Crew: Charioteer Driver and Maryannu Archer
            AddBox(verts, colors, tris, new Vector3(-0.45f, 1.40f, 0.0f), new Vector3(0.36f, 0.85f, 0.32f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(-0.48f, 1.85f, -0.02f), new Vector3(0.42f, 0.40f, 0.36f), BronzePolished);

            AddBox(verts, colors, tris, new Vector3(0.12f, 1.45f, -0.05f), new Vector3(0.38f, 0.90f, 0.32f), SkinEgyptian);
            AddBox(verts, colors, tris, new Vector3(0.10f, 1.92f, -0.07f), new Vector3(0.42f, 0.40f, 0.36f), BronzePolished);
            AddBox(verts, colors, tris, new Vector3(0.45f, 1.65f, 0.15f), new Vector3(0.08f, 1.25f, 0.08f), CedarTimber); // Bow

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        #endregion

        #region 5. Urban Infrastructure & Monumental Architecture

        public static Mesh CreateThebesUrbanRoadNetworkMesh()
        {
            var mesh = new Mesh { name = "StylizedHeroUrbanRoadNetwork" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            Color32 pavedStone = LimestonePaved;
            Color32 troddenSilt = new(108, 86, 64, 255);

            // 1. Grand Ceremonial Dromos Avenue (from Karnak Temple toward River Harbor)
            AddBox(verts, colors, tris, new Vector3(-32f, 0.04f, -4f), new Vector3(45f, 0.12f, 8f), pavedStone);
            AddBox(verts, colors, tris, new Vector3(-32f, 0.16f, -4.4f), new Vector3(45f, 0.18f, 0.4f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-32f, 0.16f, 4.0f), new Vector3(45f, 0.18f, 0.4f), CedarTimber);

            // 2. North-South Thoroughfare (Palace -> Market -> Granaries -> Garrison)
            AddBox(verts, colors, tris, new Vector3(12f, 0.03f, -40f), new Vector3(6f, 0.08f, 80f), troddenSilt);

            // 3. East-West Secondary Alleyways connecting residential insulae
            AddBox(verts, colors, tris, new Vector3(18f, 0.02f, 2f), new Vector3(30f, 0.06f, 4.5f), troddenSilt);
            AddBox(verts, colors, tris, new Vector3(18f, 0.02f, 32f), new Vector3(28f, 0.06f, 5.0f), troddenSilt);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateMarketBazaarDistrictMesh(float width = 36f, float length = 28f)
        {
            var mesh = new Mesh { name = "StylizedHeroMarketBazaar" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 6 market stalls arranged along commercial thoroughfare
            float[] stallX = { -12f, 0f, 12f, -12f, 0f, 12f };
            float[] stallZ = { -8f, -8f, -8f, 8f, 8f, 8f };
            Color32[] awnings = { TurquoiseAwning, RedOchreAwning, GoldPharaonic, LinenBleached, TurquoiseAwning, RedOchreAwning };

            for (int i = 0; i < 6; i++)
            {
                Vector3 basePos = new Vector3(stallX[i], 0f, stallZ[i]);
                // Timber corner posts with top lintels
                AddBox(verts, colors, tris, basePos + new Vector3(-3.2f, 0f, -2.2f), new Vector3(0.25f, 3.5f, 0.25f), CedarTimber);
                AddBox(verts, colors, tris, basePos + new Vector3(3.0f, 0f, -2.2f), new Vector3(0.25f, 3.5f, 0.25f), CedarTimber);
                AddBox(verts, colors, tris, basePos + new Vector3(-3.2f, 0f, 2.0f), new Vector3(0.25f, 3.0f, 0.25f), CedarTimber);
                AddBox(verts, colors, tris, basePos + new Vector3(3.0f, 0f, 2.0f), new Vector3(0.25f, 3.0f, 0.25f), CedarTimber);
                // Roof crossbeams
                AddBox(verts, colors, tris, basePos + new Vector3(-3.25f, 3.45f, -2.25f), new Vector3(6.5f, 0.15f, 0.25f), CedarTimber);
                AddBox(verts, colors, tris, basePos + new Vector3(-3.25f, 2.95f, 1.95f), new Vector3(6.5f, 0.15f, 0.25f), CedarTimber);

                // Slanted colored linen awning canopy with front fringe overhang
                AddBox(verts, colors, tris, basePos + new Vector3(-3.5f, 3.1f, -2.5f), new Vector3(7.0f, 0.12f, 5.0f), awnings[i]);
                AddBox(verts, colors, tris, basePos + new Vector3(-3.5f, 2.7f, 2.45f), new Vector3(7.0f, 0.40f, 0.05f), awnings[i]); // Front fringe flap

                // Wooden sales counter
                AddBox(verts, colors, tris, basePos + new Vector3(-2.8f, 0f, -0.6f), new Vector3(5.6f, 1.1f, 1.5f), CedarTimber);

                // Trade wares on counter:
                // Bronze balance scale & weights
                AddBox(verts, colors, tris, basePos + new Vector3(-2.2f, 1.1f, -0.4f), new Vector3(0.04f, 0.65f, 0.04f), BronzePolished);
                AddBox(verts, colors, tris, basePos + new Vector3(-2.6f, 1.65f, -0.4f), new Vector3(0.80f, 0.04f, 0.04f), BronzePolished);
                AddBox(verts, colors, tris, basePos + new Vector3(-2.6f, 1.35f, -0.4f), new Vector3(0.22f, 0.04f, 0.22f), BronzePolished); // Pan 1
                AddBox(verts, colors, tris, basePos + new Vector3(-2.0f, 1.35f, -0.4f), new Vector3(0.22f, 0.04f, 0.22f), BronzePolished); // Pan 2
                // Faience cosmetic pots & perfume jars
                AddBox(verts, colors, tris, basePos + new Vector3(-0.6f, 1.1f, -0.4f), new Vector3(0.35f, 0.45f, 0.35f), TurquoiseFaience);
                AddBox(verts, colors, tris, basePos + new Vector3(-0.1f, 1.1f, -0.3f), new Vector3(0.28f, 0.38f, 0.28f), LapisBlue);
                // Bleached linen cloth bolt
                AddBox(verts, colors, tris, basePos + new Vector3(0.6f, 1.1f, -0.4f), new Vector3(1.2f, 0.35f, 0.8f), LinenBleached);
                // Gold/silver coiled bullion debens
                AddBox(verts, colors, tris, basePos + new Vector3(2.0f, 1.1f, -0.3f), new Vector3(0.40f, 0.12f, 0.40f), GoldPharaonic);

                // Goods at base of stall:
                // 1. Terracotta Amphora Cluster in wooden rack
                AddBox(verts, colors, tris, basePos + new Vector3(-3.0f, 0.0f, 0.6f), new Vector3(1.8f, 0.40f, 1.2f), CedarTimber); // Rack cradle
                AddBox(verts, colors, tris, basePos + new Vector3(-2.8f, 0.2f, 0.8f), new Vector3(0.6f, 1.20f, 0.6f), TerracottaClay);
                AddBox(verts, colors, tris, new Vector3(basePos.x - 2.8f, 1.4f, basePos.z + 0.8f), new Vector3(0.3f, 0.15f, 0.3f), MudbrickSunDried); // Stopper
                AddBox(verts, colors, tris, basePos + new Vector3(-2.0f, 0.2f, 0.8f), new Vector3(0.6f, 1.20f, 0.6f), TerracottaClay);
                AddBox(verts, colors, tris, new Vector3(basePos.x - 2.0f, 1.4f, basePos.z + 0.8f), new Vector3(0.3f, 0.15f, 0.3f), MudbrickSunDried);

                // 2. Woven Wicker Baskets with Grain & Dates
                AddBox(verts, colors, tris, basePos + new Vector3(1.6f, 0.0f, 0.6f), new Vector3(1.2f, 0.65f, 1.2f), PalmWicker);
                AddBox(verts, colors, tris, basePos + new Vector3(1.7f, 0.65f, 0.7f), new Vector3(1.0f, 0.15f, 1.0f), GoldPharaonic); // Emmer wheat
                AddBox(verts, colors, tris, basePos + new Vector3(2.4f, 0.0f, -1.8f), new Vector3(0.9f, 0.55f, 0.9f), PalmWicker);
                AddBox(verts, colors, tris, basePos + new Vector3(2.5f, 0.55f, -1.7f), new Vector3(0.7f, 0.12f, 0.7f), LeatherBrown); // Dried dates

                // 3. Copper/Bronze Oxhide Ingot Stack (on alternating stalls)
                if (i % 2 == 0)
                {
                    AddBox(verts, colors, tris, basePos + new Vector3(-3.2f, 0.0f, -1.6f), new Vector3(1.6f, 0.15f, 1.2f), CedarTimber); // Dunnage
                    AddBox(verts, colors, tris, basePos + new Vector3(-3.1f, 0.15f, -1.5f), new Vector3(1.4f, 0.12f, 1.0f), BronzePolished);
                    AddBox(verts, colors, tris, basePos + new Vector3(-3.0f, 0.27f, -1.4f), new Vector3(1.2f, 0.12f, 0.8f), BronzePolished);
                }
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateThebesTempleCeremonialPassageMesh()
        {
            var mesh = new Mesh { name = "StylizedHeroTempleCeremonialPassage" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 4 Lebanese Cedar Flagstaff Masts (height 18m) mounted in pylon facade grooves
            float[] mastX = { -16f, -6f, 6f, 16f };
            for (int i = 0; i < 4; i++)
            {
                // Cedar flagstaff pole
                AddBox(verts, colors, tris, new Vector3(mastX[i] - 0.25f, 0f, -0.25f), new Vector3(0.50f, 18.0f, 0.50f), CedarTimber);
                // Gilded bronze top finial
                AddBox(verts, colors, tris, new Vector3(mastX[i] - 0.40f, 17.8f, -0.40f), new Vector3(0.80f, 0.80f, 0.80f), GoldPharaonic);
                // Billowing scarlet and gold festival linen pennants
                Color32 pennantCol = (i % 2 == 0) ? PlumeRed : GoldPharaonic;
                AddBox(verts, colors, tris, new Vector3(mastX[i] + 0.25f, 14.5f, -0.05f), new Vector3(3.5f, 2.8f, 0.10f), pennantCol);
            }

            // Gilded Amun-Ra Sacred Barque (Userhat-Amun) on elevated limestone shrine plinth
            AddBox(verts, colors, tris, new Vector3(-2.5f, 0.0f, 15f), new Vector3(5.0f, 1.2f, 8.0f), LimestonePaved);
            // Sacred Barque hull with ram heads of Amun on prow and stern
            AddBatteredBox(verts, colors, tris, new Vector3(-1.8f, 1.2f, 16f), new Vector3(3.6f, 1.4f, 6.0f), 0.35f, GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(-1.2f, 2.6f, 17.5f), new Vector3(2.4f, 1.8f, 3.0f), GoldPharaonic); // Naos pavilion
            AddBox(verts, colors, tris, new Vector3(-0.4f, 2.0f, 22.2f), new Vector3(0.8f, 1.2f, 0.8f), GoldPharaonic); // Ram prow
            AddBox(verts, colors, tris, new Vector3(-0.4f, 2.0f, 15.0f), new Vector3(0.8f, 1.2f, 0.8f), GoldPharaonic); // Ram stern

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreatePalaceRoyalGardensMesh()
        {
            var mesh = new Mesh { name = "StylizedHeroPalaceRoyalGardens" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Sunken rectangular formal reflection pool (turquoise faience lining)
            AddBox(verts, colors, tris, new Vector3(-10f, 0.01f, -6f), new Vector3(20f, 0.08f, 12f), LimestonePaved);
            AddBox(verts, colors, tris, new Vector3(-8.5f, 0.05f, -4.5f), new Vector3(17f, 0.04f, 9f), TurquoiseFaience);

            // Water lily pads on the reflection pool
            AddBox(verts, colors, tris, new Vector3(-5f, 0.09f, -2f), new Vector3(1.2f, 0.02f, 1.2f), MalachiteGreen);
            AddBox(verts, colors, tris, new Vector3(2f, 0.09f, 1f), new Vector3(1.4f, 0.02f, 1.4f), MalachiteGreen);
            AddBox(verts, colors, tris, new Vector3(4f, 0.09f, -2.5f), new Vector3(1.0f, 0.02f, 1.0f), MalachiteGreen);

            // Royal Pharaonic Throne Dais Canopy
            AddBox(verts, colors, tris, new Vector3(-3.5f, 0.0f, 10f), new Vector3(7.0f, 0.8f, 6.0f), LimestonePaved); // 3-step dais
            // 4 Gilded lotus canopy columns (height 6.5m)
            AddBox(verts, colors, tris, new Vector3(-3.2f, 0.8f, 10.2f), new Vector3(0.45f, 5.5f, 0.45f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(2.75f, 0.8f, 10.2f), new Vector3(0.45f, 5.5f, 0.45f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(-3.2f, 0.8f, 15.3f), new Vector3(0.45f, 5.5f, 0.45f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(2.75f, 0.8f, 15.3f), new Vector3(0.45f, 5.5f, 0.45f), GoldPharaonic);
            // Gilded cavetto canopy roof with winged sun disk
            AddBox(verts, colors, tris, new Vector3(-3.6f, 6.3f, 9.8f), new Vector3(7.2f, 0.65f, 6.4f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(-1.2f, 6.9f, 9.7f), new Vector3(2.4f, 0.50f, 0.4f), PlumeRed); // Sun disk

            // Palace Sentry Guard Boxes
            AddBox(verts, colors, tris, new Vector3(-14f, 0.0f, 0f), new Vector3(2.5f, 4.5f, 2.5f), MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(11.5f, 0.0f, 0f), new Vector3(2.5f, 4.5f, 2.5f), MudbrickSunDried);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateAuthenticResidentialQuarterMesh()
        {
            var mesh = new Mesh { name = "StylizedHeroAuthenticResidential" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Block of 4 organic mudbrick dwellings with varied heights and authored irregularity
            // House 1: Two-story official's house with triangular malqaf windcatcher (NW orientation)
            AddBatteredBox(verts, colors, tris, new Vector3(-18f, 0f, -14f), new Vector3(14f, 7.2f, 12f), 0.35f, MudbrickSunDried);
            // Triangular Malqaf Windcatcher
            AddBox(verts, colors, tris, new Vector3(-16f, 7.2f, -10f), new Vector3(4.5f, 2.2f, 4.0f), LimestonePaved);
            // Exterior wooden dogleg stairs to roof
            AddBox(verts, colors, tris, new Vector3(-19.5f, 0f, -8f), new Vector3(1.4f, 4.0f, 5.0f), CedarTimber);

            // House 2: Courtyard artisan dwelling with palm-reed shade pergola
            AddBatteredBox(verts, colors, tris, new Vector3(2f, 0f, -14f), new Vector3(15f, 4.8f, 13f), 0.25f, MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(4f, 4.8f, -12f), new Vector3(8f, 0.15f, 7f), PalmWicker); // Roof pergola
            // Clay bread-baking dome oven (tabun) in courtyard
            AddBox(verts, colors, tris, new Vector3(12f, 0f, -4f), new Vector3(2.2f, 1.8f, 2.2f), TerracottaClay);

            // House 3: Three-story merchant tower dwelling
            AddBatteredBox(verts, colors, tris, new Vector3(-18f, 0f, 4f), new Vector3(12f, 8.8f, 11f), 0.45f, MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(-16f, 8.8f, 6f), new Vector3(4.0f, 2.0f, 3.5f), LimestonePaved); // Windcatcher

            // House 4: Low worker insula with flat sleeping roof and drying amphorae
            AddBatteredBox(verts, colors, tris, new Vector3(-2f, 0f, 3f), new Vector3(18f, 4.2f, 12f), 0.20f, MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(2f, 4.2f, 5f), new Vector3(1.5f, 0.8f, 1.5f), TerracottaClay);
            AddBox(verts, colors, tris, new Vector3(5f, 4.2f, 6f), new Vector3(1.2f, 0.7f, 1.2f), TerracottaClay);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }


        public static Mesh CreateArtisanWorkshopQuarterMesh()
        {
            var mesh = new Mesh { name = "StylizedHeroArtisanWorkshop" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Metalworking bronze forge enclosure
            AddBox(verts, colors, tris, new Vector3(-10f, 0f, -6f), new Vector3(8f, 3.5f, 7f), MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(-8f, 0f, -4f), new Vector3(4f, 1.5f, 3f), TerracottaClay); // Smelting hearth
            AddBox(verts, colors, tris, new Vector3(-7f, 1.5f, -3f), new Vector3(2f, 0.3f, 1.5f), PlumeRed); // Hot coals
            AddBox(verts, colors, tris, new Vector3(-6f, 3.5f, -3f), new Vector3(1.5f, 3.0f, 1.5f), TerracottaClay); // Chimney stack

            // Domed pottery kiln with cooling amphora racks
            AddBox(verts, colors, tris, new Vector3(4f, 0f, -6f), new Vector3(6f, 4.2f, 6f), TerracottaClay);
            AddBox(verts, colors, tris, new Vector3(6f, 4.2f, -4f), new Vector3(2f, 2.5f, 2f), TerracottaClay); // Kiln flute
            AddBox(verts, colors, tris, new Vector3(11f, 0f, -5f), new Vector3(4f, 1.2f, 2f), CedarTimber); // Drying bench
            AddBox(verts, colors, tris, new Vector3(11.5f, 1.2f, -4.5f), new Vector3(0.8f, 1.1f, 0.8f), TerracottaClay);
            AddBox(verts, colors, tris, new Vector3(13.0f, 1.2f, -4.5f), new Vector3(0.8f, 1.1f, 0.8f), TerracottaClay);

            // Carpentry yard with Lebanese cedar logs and beams
            AddBox(verts, colors, tris, new Vector3(-8f, 0f, 4f), new Vector3(16f, 0.8f, 1.2f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-7f, 0.8f, 4.2f), new Vector3(14f, 0.8f, 1.0f), CedarTimber);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }



        #endregion

        public static Mesh CreateCriosphinxAvenueMesh()
        {
            var mesh = new Mesh { name = "StylizedCriosphinxAvenue" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Pairs of ram-headed criosphinxes flanking the processional avenue
            float[] sphinxX = { -22f, -8f, 6f, -22f, -8f, 6f };
            float[] sphinxZ = { -7.5f, -7.5f, -7.5f, 7.5f, 7.5f, 7.5f };

            for (int i = 0; i < 6; i++)
            {
                Vector3 basePos = new Vector3(sphinxX[i], 0f, sphinxZ[i]);
                float rotSign = (i < 3) ? 1f : -1f;

                // 1. Dressed limestone plinth dais
                AddBox(verts, colors, tris, basePos + new Vector3(-1.8f, 0f, -0.9f), new Vector3(3.6f, 0.45f, 1.8f), LimestonePaved);

                // 2. Recumbent lion body
                AddBatteredBox(verts, colors, tris, basePos + new Vector3(-1.4f, 0.45f, -0.7f), new Vector3(2.8f, 1.1f, 1.4f), 0.12f, LimestonePaved);

                // 3. Ram head and chest
                AddBox(verts, colors, tris, basePos + new Vector3(0.6f, 1.2f, -0.55f), new Vector3(1.1f, 1.0f, 1.1f), LimestonePaved);

                // 4. Curved golden ram horns curving down beside the jaws
                AddBox(verts, colors, tris, basePos + new Vector3(0.7f, 1.6f, -0.75f), new Vector3(0.35f, 0.55f, 0.25f), GoldPharaonic);
                AddBox(verts, colors, tris, basePos + new Vector3(0.7f, 1.6f, 0.50f), new Vector3(0.35f, 0.55f, 0.25f), GoldPharaonic);

                // 5. Small royal pharaoh statuette protected between the recumbent paws
                AddBox(verts, colors, tris, basePos + new Vector3(1.4f, 0.45f, -0.2f), new Vector3(0.35f, 0.95f, 0.4f), GoldPharaonic);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateQuaysideCargoStockpileMesh()
        {
            var mesh = new Mesh { name = "StylizedQuaysideCargoStockpile" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 1. Stacked Terracotta Wine & Olive Oil Amphorae Pyramids in Wooden Cradles
            AddBox(verts, colors, tris, new Vector3(-31f, 0f, -8.5f), new Vector3(4.5f, 0.25f, 3.2f), CedarTimber); // Base cradle
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 2; c++)
                {
                    AddBox(verts, colors, tris, new Vector3(-30.5f + r * 1.2f, 0.25f, -8f + c * 1.2f), new Vector3(0.9f, 1.4f, 0.9f), TerracottaClay);
                    AddBox(verts, colors, tris, new Vector3(-30.3f + r * 1.2f, 1.65f, -7.8f + c * 1.2f), new Vector3(0.5f, 0.18f, 0.5f), MudbrickSunDried); // Clay seal
                }
            }
            // Upper pyramid layer
            AddBox(verts, colors, tris, new Vector3(-29.9f, 1.65f, -7.4f), new Vector3(0.9f, 1.3f, 0.9f), TerracottaClay);
            AddBox(verts, colors, tris, new Vector3(-28.7f, 1.65f, -7.4f), new Vector3(0.9f, 1.3f, 0.9f), TerracottaClay);

            // 2. Byblos Lebanese Cedar Timber Log Stack with Dunnage Skids
            AddBox(verts, colors, tris, new Vector3(-34.5f, 0f, 5.5f), new Vector3(0.6f, 0.3f, 3.5f), CedarTimber); // Skid 1
            AddBox(verts, colors, tris, new Vector3(-26.5f, 0f, 5.5f), new Vector3(0.6f, 0.3f, 3.5f), CedarTimber); // Skid 2
            AddBox(verts, colors, tris, new Vector3(-34f, 0.3f, 6.0f), new Vector3(8.5f, 0.7f, 1.4f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-34f, 0.3f, 7.6f), new Vector3(8.5f, 0.7f, 1.4f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-33.5f, 1.0f, 6.4f), new Vector3(7.8f, 0.7f, 1.3f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-33.5f, 1.0f, 7.8f), new Vector3(7.8f, 0.7f, 1.3f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-33.0f, 1.7f, 7.0f), new Vector3(7.2f, 0.65f, 1.2f), CedarTimber);
            // Cut log end grain accents
            AddBox(verts, colors, tris, new Vector3(-34.05f, 0.4f, 6.1f), new Vector3(0.06f, 0.5f, 1.2f), LeatherBrown);
            AddBox(verts, colors, tris, new Vector3(-25.55f, 0.4f, 6.1f), new Vector3(0.06f, 0.5f, 1.2f), LeatherBrown);

            // 3. Woven Esparto Grain Sacks & Bleached Linen Bales
            AddBox(verts, colors, tris, new Vector3(-28f, 0f, 10f), new Vector3(1.8f, 1.0f, 1.4f), PalmWicker);
            AddBox(verts, colors, tris, new Vector3(-27.8f, 1.0f, 10.1f), new Vector3(1.4f, 0.9f, 1.2f), PalmWicker);
            AddBox(verts, colors, tris, new Vector3(-27.6f, 1.9f, 10.2f), new Vector3(1.1f, 0.15f, 1.0f), GoldPharaonic); // Tied neck
            AddBox(verts, colors, tris, new Vector3(-25.5f, 0f, 9.5f), new Vector3(2.2f, 1.2f, 1.5f), LinenNatural);
            AddBox(verts, colors, tris, new Vector3(-25.2f, 1.2f, 9.7f), new Vector3(1.9f, 1.0f, 1.3f), LinenBleached);
            AddBox(verts, colors, tris, new Vector3(-24.5f, 0.6f, 9.4f), new Vector3(0.3f, 0.3f, 0.1f), PlumeRed); // Clay trade seal

            // 4. Stacks of Bronze & Copper Oxhide Ingots on Heavy Dunnage
            AddBox(verts, colors, tris, new Vector3(-32.5f, 0f, -2.2f), new Vector3(3.2f, 0.25f, 2.2f), CedarTimber); // Dunnage
            // Tier 1 (2 ingots parallel)
            AddBox(verts, colors, tris, new Vector3(-32.0f, 0.25f, -2.0f), new Vector3(2.4f, 0.16f, 0.9f), BronzePolished);
            AddBox(verts, colors, tris, new Vector3(-32.0f, 0.25f, -0.9f), new Vector3(2.4f, 0.16f, 0.9f), BronzePolished);
            // Tier 2 (cross-hatch orientation)
            AddBox(verts, colors, tris, new Vector3(-31.6f, 0.41f, -1.9f), new Vector3(0.9f, 0.16f, 2.0f), BronzePolished);
            AddBox(verts, colors, tris, new Vector3(-30.5f, 0.41f, -1.9f), new Vector3(0.9f, 0.16f, 2.0f), BronzePolished);
            // Tier 3
            AddBox(verts, colors, tris, new Vector3(-31.4f, 0.57f, -1.6f), new Vector3(1.8f, 0.16f, 1.4f), BronzePolished);

            // 5. Heavy Cargo Transport Sledge on Wooden Rollers
            AddBox(verts, colors, tris, new Vector3(-25.0f, 0f, -4.5f), new Vector3(0.2f, 0.2f, 3.8f), CedarTimber); // Roller 1
            AddBox(verts, colors, tris, new Vector3(-23.0f, 0f, -4.5f), new Vector3(0.2f, 0.2f, 3.8f), CedarTimber); // Roller 2
            AddBox(verts, colors, tris, new Vector3(-25.5f, 0.2f, -4.2f), new Vector3(3.5f, 0.35f, 0.4f), CedarTimber); // Sledge runner left
            AddBox(verts, colors, tris, new Vector3(-25.5f, 0.2f, -1.2f), new Vector3(3.5f, 0.35f, 0.4f), CedarTimber); // Sledge runner right
            AddBox(verts, colors, tris, new Vector3(-25.2f, 0.55f, -4.0f), new Vector3(3.0f, 0.15f, 3.0f), CedarTimber); // Sledge deck bed

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateMudbrickDryingYardMesh()
        {
            var mesh = new Mesh { name = "StylizedMudbrickDryingYard" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            Color32 wetSilt = new(65, 52, 40, 255);

            // 1. Straw and alluvial silt puddling pit (shallow depression)
            AddBox(verts, colors, tris, new Vector3(0f, 0.02f, 0f), new Vector3(7.5f, 0.12f, 6.0f), wetSilt);
            AddBox(verts, colors, tris, new Vector3(-0.2f, 0.12f, -0.2f), new Vector3(7.9f, 0.25f, 0.4f), CedarTimber); // Curb
            AddBox(verts, colors, tris, new Vector3(-0.2f, 0.12f, 5.8f), new Vector3(7.9f, 0.25f, 0.4f), CedarTimber);

            // 2. Wooden 4-brick molding frames
            AddBox(verts, colors, tris, new Vector3(9f, 0.05f, 1f), new Vector3(2.2f, 0.35f, 1.8f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(9f, 0.05f, 3.5f), new Vector3(2.2f, 0.35f, 1.8f), CedarTimber);

            // 3. Rows of sun-drying mudbricks laid out on the ground in regular rows
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 6; c++)
                {
                    AddBox(verts, colors, tris, new Vector3(12.5f + c * 1.5f, 0.02f, -1f + r * 1.8f), new Vector3(1.1f, 0.28f, 0.65f), MudbrickSunDried);
                }
            }

            // 4. Stacks of cured mudbricks ready for transport
            AddBox(verts, colors, tris, new Vector3(22.5f, 0f, 0f), new Vector3(3.2f, 1.8f, 2.5f), MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(22.5f, 0f, 3.5f), new Vector3(3.0f, 1.6f, 2.2f), MudbrickSunDried);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateCeremonialBraziersMesh()
        {
            var mesh = new Mesh { name = "StylizedCeremonialBraziers" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 4 Monumental bronze tripod braziers with glowing coals:
            // 2 flanking Temple Pylon Entrance, 2 flanking Palace Gate
            Vector3[] brazierPositions = new Vector3[]
            {
                new(-6f, 0f, -38f),
                new(6f, 0f, -38f),
                new(28f, 0f, -18f),
                new(42f, 0f, -18f)
            };

            for (int b = 0; b < brazierPositions.Length; b++)
            {
                Vector3 p = brazierPositions[b];

                // Square limestone base pedestal
                AddBox(verts, colors, tris, p + new Vector3(-0.6f, 0f, -0.6f), new Vector3(1.2f, 0.5f, 1.2f), LimestonePaved);

                // 3 Tripod bronze legs
                AddBox(verts, colors, tris, p + new Vector3(-0.45f, 0.5f, -0.45f), new Vector3(0.12f, 1.4f, 0.12f), BronzePolished);
                AddBox(verts, colors, tris, p + new Vector3(0.35f, 0.5f, -0.45f), new Vector3(0.12f, 1.4f, 0.12f), BronzePolished);
                AddBox(verts, colors, tris, p + new Vector3(-0.05f, 0.5f, 0.35f), new Vector3(0.12f, 1.4f, 0.12f), BronzePolished);

                // Bronze brazier fire bowl (width 1.1m)
                AddBox(verts, colors, tris, p + new Vector3(-0.55f, 1.9f, -0.55f), new Vector3(1.1f, 0.35f, 1.1f), BronzePolished);

                // Glowing coals & embers (PlumeRed triggers emissive glow in MobileCivilizationLit shader!)
                AddBox(verts, colors, tris, p + new Vector3(-0.45f, 2.1f, -0.45f), new Vector3(0.9f, 0.18f, 0.9f), PlumeRed);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreatePerimeterEnclosureMesh()
        {
            var mesh = new Mesh { name = "StylizedPerimeterEnclosure" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // Authentic battered mudbrick enclosure wall segments defining the temenos
            // North Temenos Wall segment (length 60m, height 5.5m, batter inset 0.4m)
            AddBatteredBox(verts, colors, tris, new Vector3(-20f, 0f, -48f), new Vector3(55f, 5.5f, 3.2f), 0.40f, MudbrickSunDried);
            // Coping parapet along top
            AddBox(verts, colors, tris, new Vector3(-20.2f, 5.4f, -48.2f), new Vector3(55.4f, 0.45f, 3.6f), LimestonePaved);

            // Eastern Temenos Wall segment (length 80m, height 5.5m)
            AddBatteredBox(verts, colors, tris, new Vector3(52f, 0f, -48f), new Vector3(3.2f, 5.5f, 95f), 0.40f, MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(51.8f, 5.4f, -48.2f), new Vector3(3.6f, 0.45f, 95.4f), LimestonePaved);

            // Corner Bastion Tower at NE perimeter corner
            AddBatteredBox(verts, colors, tris, new Vector3(50f, 0f, -50f), new Vector3(6.5f, 7.2f, 6.5f), 0.45f, MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(49.8f, 7.0f, -50.2f), new Vector3(6.9f, 0.5f, 6.9f), LimestonePaved);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        #region 6. Regional Biome Architecture & Macro-World Landmarks

        public static Mesh CreateDeltaPalaceCompoundMesh()
        {
            var mesh = new Mesh { name = "StylizedDeltaPalaceCompound" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 1. Raised dressed limestone podium (width 38m, length 26m, height 1.8m)
            AddBox(verts, colors, tris, new Vector3(-19f, 0f, -13f), new Vector3(38f, 1.8f, 26f), LimestonePaved);

            // 2. Central Turquoise Faience Palace of Ramses II (Pi-Ramesse)
            AddBatteredBox(verts, colors, tris, new Vector3(-12f, 1.8f, -8f), new Vector3(24f, 9.5f, 18f), 0.35f, TurquoiseFaience);

            // 3. Golden Cavetto Cornice and Winged Sun Disk over Portal
            AddBox(verts, colors, tris, new Vector3(-12.4f, 11.2f, -8.4f), new Vector3(24.8f, 0.8f, 18.8f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(-3.0f, 11.6f, -8.6f), new Vector3(6.0f, 0.8f, 0.6f), PlumeRed); // Sun disk

            // 4. 8 Lotus-bud papyrus columns (height 8.5m)
            for (int c = 0; c < 4; c++)
            {
                float colX = -9f + c * 6f;
                AddBox(verts, colors, tris, new Vector3(colX - 0.45f, 1.8f, -9.5f), new Vector3(0.9f, 8.5f, 0.9f), TurquoiseFaience);
                AddBox(verts, colors, tris, new Vector3(colX - 0.65f, 9.8f, -9.7f), new Vector3(1.3f, 1.2f, 1.3f), GoldPharaonic);
            }

            // 5. Royal Chariotry Stables Wing
            AddBox(verts, colors, tris, new Vector3(14f, 0f, -10f), new Vector3(18f, 4.5f, 22f), MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(15f, 0f, -8f), new Vector3(16f, 3.2f, 4f), CedarTimber); // Stable stalls

            // 6. Colossal Enthroned Pharaoh Statues flanking palace portal
            AddBox(verts, colors, tris, new Vector3(-6f, 1.8f, -9.8f), new Vector3(1.8f, 4.5f, 1.8f), GoldPharaonic);
            AddBox(verts, colors, tris, new Vector3(4.2f, 1.8f, -9.8f), new Vector3(1.8f, 4.5f, 1.8f), GoldPharaonic);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateDeltaMarshVillageMesh()
        {
            var mesh = new Mesh { name = "StylizedDeltaMarshVillage" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 1. 3 Woven reed barrel-vaulted dwellings on earth hummocks
            AddBatteredBox(verts, colors, tris, new Vector3(-14f, 0f, -6f), new Vector3(8f, 3.8f, 6.5f), 0.25f, PalmWicker);
            AddBatteredBox(verts, colors, tris, new Vector3(-2f, 0f, -8f), new Vector3(9f, 4.2f, 7.0f), 0.25f, PalmWicker);
            AddBatteredBox(verts, colors, tris, new Vector3(10f, 0f, -5f), new Vector3(8f, 3.6f, 6.0f), 0.25f, PalmWicker);

            // 2. Timber stilt fishing pier extending over water channel
            AddBox(verts, colors, tris, new Vector3(-16f, 0.2f, 4f), new Vector3(36f, 0.25f, 2.5f), CedarTimber);
            for (int p = 0; p < 7; p++)
            {
                AddBox(verts, colors, tris, new Vector3(-15f + p * 5.5f, -0.8f, 4.8f), new Vector3(0.3f, 1.4f, 0.3f), CedarTimber);
            }

            // 3. 2 Moored papyrus reed skiffs (djeme)
            AddBox(verts, colors, tris, new Vector3(-8f, 0.05f, 7f), new Vector3(6.5f, 0.45f, 1.8f), PalmWicker);
            AddBox(verts, colors, tris, new Vector3(6f, 0.05f, 7.5f), new Vector3(7.0f, 0.50f, 2.0f), PalmWicker);

            // 4. Fish drying racks with sun-cured mullet
            AddBox(verts, colors, tris, new Vector3(-12f, 0f, 0f), new Vector3(5f, 1.8f, 0.2f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-11.5f, 0.8f, 0.1f), new Vector3(4f, 0.8f, 0.2f), LinenBleached);

            // 5. Clumps of giant papyrus reeds (height 4.5m)
            for (int r = 0; r < 5; r++)
            {
                AddBox(verts, colors, tris, new Vector3(-18f + r * 8.5f, 0f, 9.5f), new Vector3(1.2f, 4.5f, 1.2f), MalachiteGreen);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateFayumOasisCompoundMesh()
        {
            var mesh = new Mesh { name = "StylizedFayumOasisCompound" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 1. Temple of Sobek (Crocodile God Naos & Sacred Pool)
            AddBox(verts, colors, tris, new Vector3(-12f, 0f, -8f), new Vector3(16f, 1.2f, 16f), LimestonePaved);
            AddBatteredBox(verts, colors, tris, new Vector3(-9f, 1.2f, -6f), new Vector3(10f, 7.5f, 12f), 0.35f, LimestonePaved);
            // Sacred pool lining
            AddBox(verts, colors, tris, new Vector3(6f, 0.05f, -6f), new Vector3(10f, 0.15f, 12f), TurquoiseFaience);
            // Black granite crocodile cult statue on dais
            AddBox(verts, colors, tris, new Vector3(9f, 0.2f, -1.5f), new Vector3(4.2f, 0.9f, 1.6f), CowhideBlack);
            AddBox(verts, colors, tris, new Vector3(9.5f, 0.9f, -1.2f), new Vector3(1.2f, 0.6f, 1.0f), GoldPharaonic); // Golden crown

            // 2. Bahr Yussef Sluice Gate Regulator & Earthen Dikes
            AddBox(verts, colors, tris, new Vector3(-20f, 0f, 10f), new Vector3(32f, 2.5f, 3.5f), MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(-6f, 0f, 9.5f), new Vector3(6f, 4.2f, 4.5f), LimestonePaved); // Gate portal
            AddBox(verts, colors, tris, new Vector3(-5.5f, 0.8f, 9.8f), new Vector3(5f, 3.0f, 0.3f), CedarTimber); // Sluice weir beam

            // 3. Lake Moeris Quayside & Papyrus Staging Wharf
            AddBox(verts, colors, tris, new Vector3(18f, 0f, 2f), new Vector3(8f, 0.8f, 14f), LimestonePaved);
            AddBox(verts, colors, tris, new Vector3(20f, 0.8f, 4f), new Vector3(4f, 1.5f, 3f), PalmWicker); // Papyrus bundles

            // 4. Date Palm & Pomegranate Shade Pergola
            AddBox(verts, colors, tris, new Vector3(-18f, 0f, -6f), new Vector3(5f, 3.2f, 6f), CedarTimber);
            AddBox(verts, colors, tris, new Vector3(-18.5f, 3.1f, -6.5f), new Vector3(6f, 0.2f, 7f), PalmWicker);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateMemphisStepMonumentSilhouetteMesh()
        {
            var mesh = new Mesh { name = "StylizedMemphisStepMonument" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 6-step monumental limestone pyramid / mastaba silhouette (total height 38m)
            float[] stepSizes = { 60f, 50f, 40f, 30f, 20f, 12f };
            float[] stepHeights = { 7.0f, 6.5f, 6.0f, 5.5f, 5.0f, 4.5f };

            float currentY = 0f;
            for (int s = 0; s < 6; s++)
            {
                float sz = stepSizes[s];
                float h = stepHeights[s];
                AddBatteredBox(verts, colors, tris, new Vector3(-sz * 0.5f, currentY, -sz * 0.5f), new Vector3(sz, h, sz), 0.40f, LimestonePaved);
                currentY += h;
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateDesertCliffEscarpmentMesh()
        {
            var mesh = new Mesh { name = "StylizedDesertCliffEscarpment" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            // 3-tier stepped horizontal limestone escarpment ridge (length 110m, height 26m)
            AddBatteredBox(verts, colors, tris, new Vector3(-55f, 0f, -14f), new Vector3(110f, 10f, 28f), 1.2f, MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(-56f, 9.5f, -15f), new Vector3(112f, 1.2f, 30f), LimestonePaved); // Strata 1

            AddBatteredBox(verts, colors, tris, new Vector3(-45f, 10.7f, -10f), new Vector3(90f, 9f, 20f), 1.0f, MudbrickSunDried);
            AddBox(verts, colors, tris, new Vector3(-46f, 19.4f, -11f), new Vector3(92f, 1.2f, 22f), LimestonePaved); // Strata 2

            AddBatteredBox(verts, colors, tris, new Vector3(-35f, 20.6f, -6f), new Vector3(70f, 6f, 12f), 0.8f, LimestonePaved);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        #endregion

        #region Helper Geometry Builders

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

        private static void AddBatteredBox(List<Vector3> verts, List<Color32> colors, List<int> tris, Vector3 pos, Vector3 size, float inset, Color32 color)
        {
            int baseIdx = verts.Count;
            Vector3 min = pos;
            Vector3 max = pos + size;

            verts.Add(new Vector3(min.x, min.y, min.z));
            verts.Add(new Vector3(max.x, min.y, min.z));
            verts.Add(new Vector3(max.x, min.y, max.z));
            verts.Add(new Vector3(min.x, min.y, max.z));

            verts.Add(new Vector3(min.x + inset, max.y, min.z + inset));
            verts.Add(new Vector3(max.x - inset, max.y, min.z + inset));
            verts.Add(new Vector3(max.x - inset, max.y, max.z - inset));
            verts.Add(new Vector3(min.x + inset, max.y, max.z - inset));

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
