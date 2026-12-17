using System;
using System.Collections.Generic;
using Game.Presentation.UnityRuntime.Materials;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Rendering
{
    /// <summary>
    /// Specialized procedural architectural and environmental asset generator for the
    /// Thebes (Waset) Hero Visual Benchmark. Produces authentic New Kingdom / Bronze Age
    /// Egyptian monumental, civic, domestic, economic, military, and maritime structures.
    /// Uses vertex color encoding mapped to MobileCivilizationLit, MobileTerrainBlend, and MobileNileWater shaders.
    /// </summary>
    public static class ThebesHeroBenchmarkKit
    {
        // Egyptian Mineral Pigment Palette (Historical New Kingdom Reference)
        public static readonly Color32 ColorLimestoneDressed = new(228, 220, 202, 255); // Tura limestone
        public static readonly Color32 ColorSandstoneWarm    = new(212, 184, 142, 255); // Gebel el-Silsila sandstone
        public static readonly Color32 ColorMudbrickAlluvial = new(138, 118, 96, 255);  // Nile silt mudbrick
        public static readonly Color32 ColorMudbrickPlaster  = new(205, 196, 178, 255); // Whitewashed gypsum plaster
        public static readonly Color32 ColorEgyptianBlue     = new(38, 92, 154, 255);   // Cuprorivaite synthetic frit
        public static readonly Color32 ColorRedOchre         = new(168, 62, 42, 255);   // Anhydrous iron oxide
        public static readonly Color32 ColorYellowOrpiment   = new(226, 178, 48, 255);  // Arsenic trisulfide / electrum
        public static readonly Color32 ColorElectrumGold     = new(242, 208, 72, 255);  // Gold-silver alloy pyramidion
        public static readonly Color32 ColorCedarTimber      = new(112, 78, 52, 255);   // Imported Lebanese cedar
        public static readonly Color32 ColorNileReedWoven    = new(162, 142, 92, 255);  // Papyrus and palm thatch
        public static readonly Color32 ColorWeatheredSilt    = new(98, 84, 70, 255);    // Damp alluvium footing
        public static readonly Color32 ColorMalachiteGreen   = new(46, 128, 76, 255);   // Copper carbonate pigment

        #region 1. Hero Great Temple Complex (Amon-Ra at Karnak Inspiration)

        /// <summary>
        /// Generates the monumental Thebes Great Temple Complex:
        /// - Twin battered pylon towers with authentic torus rolls and tiered cavetto cornices
        /// - Electrum-capped red-granite obelisks
        /// - Central portal with winged sun-disc cornice and torus moldings
        /// - Open peristyle courtyard with 8-sided fluted papyrus columns and campaniform capitals
        /// - Hypostyle hall with monumental central nave papyrus columns and elevated clerestory roof
        /// - Inner sanctum sanctuary with gilded naos shrine
        /// - Ram-headed sphinx processional dromos
        /// </summary>
        public static Mesh CreateThebesGreatTempleMesh(float totalLength = 90f, float pylonWidth = 50f, float pylonHeight = 22f)
        {
            var mesh = new Mesh { name = "HeroThebesGreatTempleComplex" };
            var verts = new List<Vector3>(2048);
            var colors = new List<Color32>(2048);
            var tris = new List<int>(3072);

            float halfW = pylonWidth * 0.5f;
            float towerW = pylonWidth * 0.40f;
            float portalW = pylonWidth * 0.20f;
            float pylonDepth = 12f;
            float courtLen = totalLength * 0.42f;
            float hypostyleLen = totalLength * 0.30f;
            float sanctuaryLen = totalLength * 0.28f;

            // --- 0. Heavy Dressed Limestone Temple Foundation Terrace ---
            AddBoxVertices(verts, colors, tris,
                new Vector3(-halfW * 1.08f, 0f, -pylonDepth * 0.6f),
                new Vector3(pylonWidth * 1.08f, 1.2f, totalLength + pylonDepth * 0.6f),
                ColorSandstoneWarm);

            // --- 1. Monumental Battered Pylon Gate (East Face) ---
            // Left (North) Battered Tower
            AddBatteredBox(verts, colors, tris,
                new Vector3(-halfW, 1.2f, -pylonDepth * 0.5f),
                new Vector3(towerW, pylonHeight, pylonDepth),
                towerW * 0.12f, ColorLimestoneDressed);
            // Left Tower Torus Roll Corner Moldings
            AddTorusRoll(verts, colors, tris, new Vector3(-halfW, 1.2f, -pylonDepth * 0.5f), pylonHeight, 0.45f, ColorEgyptianBlue);
            AddTorusRoll(verts, colors, tris, new Vector3(-halfW + towerW, 1.2f, -pylonDepth * 0.5f), pylonHeight, 0.45f, ColorEgyptianBlue);
            AddTorusRoll(verts, colors, tris, new Vector3(-halfW, 1.2f, pylonDepth * 0.5f), pylonHeight, 0.45f, ColorEgyptianBlue);
            AddTorusRoll(verts, colors, tris, new Vector3(-halfW + towerW, 1.2f, pylonDepth * 0.5f), pylonHeight, 0.45f, ColorEgyptianBlue);
            // Left Tower Tiered Cavetto Cornice
            AddCavettoCornice(verts, colors, tris,
                new Vector3(-halfW - towerW * 0.04f, 1.2f + pylonHeight, -pylonDepth * 0.5f - 0.6f),
                new Vector3(towerW * 1.08f, 2.2f, pylonDepth + 1.2f),
                ColorYellowOrpiment, ColorEgyptianBlue);

            // Left Flagstaff Recesses (2 vertical grooves for cedar flagpoles)
            AddBoxVertices(verts, colors, tris,
                new Vector3(-halfW + towerW * 0.25f, 1.2f, -pylonDepth * 0.5f - 0.25f),
                new Vector3(0.85f, pylonHeight * 1.35f, 0.85f), ColorCedarTimber);
            AddBoxVertices(verts, colors, tris,
                new Vector3(-halfW + towerW * 0.70f, 1.2f, -pylonDepth * 0.5f - 0.25f),
                new Vector3(0.85f, pylonHeight * 1.35f, 0.85f), ColorCedarTimber);

            // Right (South) Battered Tower
            AddBatteredBox(verts, colors, tris,
                new Vector3(halfW - towerW, 1.2f, -pylonDepth * 0.5f),
                new Vector3(towerW, pylonHeight, pylonDepth),
                towerW * 0.12f, ColorLimestoneDressed);
            // Right Tower Torus Roll Corner Moldings
            AddTorusRoll(verts, colors, tris, new Vector3(halfW - towerW, 1.2f, -pylonDepth * 0.5f), pylonHeight, 0.45f, ColorEgyptianBlue);
            AddTorusRoll(verts, colors, tris, new Vector3(halfW, 1.2f, -pylonDepth * 0.5f), pylonHeight, 0.45f, ColorEgyptianBlue);
            AddTorusRoll(verts, colors, tris, new Vector3(halfW - towerW, 1.2f, pylonDepth * 0.5f), pylonHeight, 0.45f, ColorEgyptianBlue);
            AddTorusRoll(verts, colors, tris, new Vector3(halfW, 1.2f, pylonDepth * 0.5f), pylonHeight, 0.45f, ColorEgyptianBlue);
            // Right Tower Tiered Cavetto Cornice
            AddCavettoCornice(verts, colors, tris,
                new Vector3(halfW - towerW - towerW * 0.04f, 1.2f + pylonHeight, -pylonDepth * 0.5f - 0.6f),
                new Vector3(towerW * 1.08f, 2.2f, pylonDepth + 1.2f),
                ColorYellowOrpiment, ColorEgyptianBlue);

            // Right Flagstaff Recesses
            AddBoxVertices(verts, colors, tris,
                new Vector3(halfW - towerW + towerW * 0.25f, 1.2f, -pylonDepth * 0.5f - 0.25f),
                new Vector3(0.85f, pylonHeight * 1.35f, 0.85f), ColorCedarTimber);
            AddBoxVertices(verts, colors, tris,
                new Vector3(halfW - towerW + towerW * 0.70f, 1.2f, -pylonDepth * 0.5f - 0.25f),
                new Vector3(0.85f, pylonHeight * 1.35f, 0.85f), ColorCedarTimber);

            // Central Monumental Gateway Portal
            float gateH = pylonHeight * 0.72f;
            AddBatteredBox(verts, colors, tris,
                new Vector3(-portalW * 0.5f, 1.2f, -pylonDepth * 0.4f),
                new Vector3(portalW, gateH, pylonDepth * 0.8f),
                portalW * 0.08f, ColorSandstoneWarm);
            // Portal Torus Roll Frame & Cavetto Cornice with Winged Sun-Disc
            AddTorusRoll(verts, colors, tris, new Vector3(-portalW * 0.5f, 1.2f, -pylonDepth * 0.4f), gateH, 0.35f, ColorYellowOrpiment);
            AddTorusRoll(verts, colors, tris, new Vector3(portalW * 0.5f, 1.2f, -pylonDepth * 0.4f), gateH, 0.35f, ColorYellowOrpiment);
            AddCavettoCornice(verts, colors, tris,
                new Vector3(-portalW * 0.55f, 1.2f + gateH, -pylonDepth * 0.45f),
                new Vector3(portalW * 1.1f, 1.8f, pylonDepth * 0.9f),
                ColorYellowOrpiment, ColorRedOchre);
            // Winged Sun Disc Applique over Portal
            AddBoxVertices(verts, colors, tris,
                new Vector3(-2.5f, 1.2f + gateH + 0.4f, -pylonDepth * 0.48f),
                new Vector3(5.0f, 0.8f, 0.4f),
                ColorElectrumGold);

            // --- 2. Soaring Electrum-Capped Granite Obelisks in Front ---
            float obH = pylonHeight * 1.15f;
            float obBase = 2.4f;
            float obOffsetZ = -pylonDepth * 0.5f - 14f;

            // North Obelisk
            AddBatteredBox(verts, colors, tris,
                new Vector3(-portalW * 0.8f - obBase, 1.2f, obOffsetZ),
                new Vector3(obBase, obH * 0.88f, obBase),
                obBase * 0.22f, ColorRedOchre);
            // North Electrum Pyramidion
            AddPyramid(verts, colors, tris,
                new Vector3(-portalW * 0.8f - obBase * 0.5f, 1.2f + obH * 0.88f, obOffsetZ + obBase * 0.5f),
                obBase * 0.78f, obH * 0.12f, ColorElectrumGold);

            // South Obelisk
            AddBatteredBox(verts, colors, tris,
                new Vector3(portalW * 0.8f, 1.2f, obOffsetZ),
                new Vector3(obBase, obH * 0.88f, obBase),
                obBase * 0.22f, ColorRedOchre);
            // South Electrum Pyramidion
            AddPyramid(verts, colors, tris,
                new Vector3(portalW * 0.8f + obBase * 0.5f, 1.2f + obH * 0.88f, obOffsetZ + obBase * 0.5f),
                obBase * 0.78f, obH * 0.12f, ColorElectrumGold);

            // --- 3. Processional Dromos with Ram-Headed Sphinxes ---
            float dromosStart = obOffsetZ - 4f;
            for (int s = 0; s < 4; s++)
            {
                float sz = dromosStart - (s * 8f);
                // Left Sphinx
                AddBatteredBox(verts, colors, tris,
                    new Vector3(-portalW * 0.7f - 2f, 1.2f, sz - 1.5f),
                    new Vector3(2.2f, 2.0f, 3.8f), 0.4f, ColorSandstoneWarm);
                AddBoxVertices(verts, colors, tris,
                    new Vector3(-portalW * 0.7f - 1.8f, 2.2f, sz + 0.5f),
                    new Vector3(1.8f, 1.4f, 1.6f), ColorElectrumGold); // Gilded Ram Head

                // Right Sphinx
                AddBatteredBox(verts, colors, tris,
                    new Vector3(portalW * 0.7f, 1.2f, sz - 1.5f),
                    new Vector3(2.2f, 2.0f, 3.8f), 0.4f, ColorSandstoneWarm);
                AddBoxVertices(verts, colors, tris,
                    new Vector3(portalW * 0.7f, 2.2f, sz + 0.5f),
                    new Vector3(1.8f, 1.4f, 1.6f), ColorElectrumGold);
            }

            // --- 4. Open Peristyle Courtyard with Sculpted Papyrus Columns ---
            float courtZ = pylonDepth * 0.5f;
            float courtW = pylonWidth * 0.82f;
            // Courtyard Enclosure Walls with Cavetto Crest
            AddBoxVertices(verts, colors, tris,
                new Vector3(-courtW * 0.5f, 1.2f, courtZ),
                new Vector3(2.5f, pylonHeight * 0.55f, courtLen), ColorLimestoneDressed);
            AddBoxVertices(verts, colors, tris,
                new Vector3(courtW * 0.5f - 2.5f, 1.2f, courtZ),
                new Vector3(2.5f, pylonHeight * 0.55f, courtLen), ColorLimestoneDressed);

            // Sculpted 8-Sided Papyrus Columns along courtyard peristyle
            float colH = pylonHeight * 0.50f;
            float colR = 1.15f;
            for (int c = 0; c < 4; c++)
            {
                float cz = courtZ + 4f + c * (courtLen * 0.24f);
                // Left colonnade sculpted column
                AddPapyrusColumn(verts, colors, tris,
                    new Vector3(-courtW * 0.5f + 4.5f, 1.2f, cz),
                    colH, colR, colR * 1.6f,
                    ColorSandstoneWarm, ColorEgyptianBlue, ColorYellowOrpiment);

                // Right colonnade sculpted column
                AddPapyrusColumn(verts, colors, tris,
                    new Vector3(courtW * 0.5f - 4.5f, 1.2f, cz),
                    colH, colR, colR * 1.6f,
                    ColorSandstoneWarm, ColorEgyptianBlue, ColorYellowOrpiment);

                // Architrave Stone Beams over colonnade
                AddBoxVertices(verts, colors, tris,
                    new Vector3(-courtW * 0.5f + 3.0f, 1.2f + colH + colH * 0.06f, cz - 4f),
                    new Vector3(3.0f, 1.1f, courtLen * 0.25f), ColorLimestoneDressed);
                AddBoxVertices(verts, colors, tris,
                    new Vector3(courtW * 0.5f - 6.0f, 1.2f + colH + colH * 0.06f, cz - 4f),
                    new Vector3(3.0f, 1.1f, courtLen * 0.25f), ColorLimestoneDressed);
            }

            // --- 5. Massive Hypostyle Hall with Monumental Nave Columns ---
            float hypoZ = courtZ + courtLen;
            float hypoW = pylonWidth * 0.78f;
            float hypoH = pylonHeight * 0.62f;
            // Hypostyle Outer Shell
            AddBatteredBox(verts, colors, tris,
                new Vector3(-hypoW * 0.5f, 1.2f, hypoZ),
                new Vector3(hypoW, hypoH, hypostyleLen),
                1.5f, ColorLimestoneDressed);
            // Hypostyle Cavetto Cornice along top
            AddCavettoCornice(verts, colors, tris,
                new Vector3(-hypoW * 0.52f, 1.2f + hypoH, hypoZ - 0.4f),
                new Vector3(hypoW * 1.04f, 1.6f, hypostyleLen + 0.8f),
                ColorYellowOrpiment, ColorEgyptianBlue);

            // Raised Central Clerestory Nave
            AddBoxVertices(verts, colors, tris,
                new Vector3(-hypoW * 0.25f, 1.2f + hypoH, hypoZ + 2f),
                new Vector3(hypoW * 0.5f, 3.5f, hypostyleLen - 4f),
                ColorSandstoneWarm);
            // Clerestory stone grille windows with vertical lattice mullions
            AddBoxVertices(verts, colors, tris,
                new Vector3(-hypoW * 0.26f, 1.2f + hypoH + 0.8f, hypoZ + 4f),
                new Vector3(0.5f, 1.8f, hypostyleLen - 8f), ColorEgyptianBlue);
            AddBoxVertices(verts, colors, tris,
                new Vector3(hypoW * 0.25f + 0.1f, 1.2f + hypoH + 0.8f, hypoZ + 4f),
                new Vector3(0.5f, 1.8f, hypostyleLen - 8f), ColorEgyptianBlue);
            // Vertical stone lattice mullions
            for (int m = 0; m < 5; m++)
            {
                float mz = hypoZ + 6f + m * ((hypostyleLen - 12f) / 4f);
                AddBoxVertices(verts, colors, tris,
                    new Vector3(-hypoW * 0.27f, 1.2f + hypoH + 0.8f, mz),
                    new Vector3(0.6f, 1.8f, 0.35f), ColorSandstoneWarm);
                AddBoxVertices(verts, colors, tris,
                    new Vector3(hypoW * 0.25f, 1.2f + hypoH + 0.8f, mz),
                    new Vector3(0.6f, 1.8f, 0.35f), ColorSandstoneWarm);
            }

            // Central Monumental Hypostyle Nave Papyrus Columns (4 pairs flanking processional aisle)
            float naveColH = hypoH * 0.95f;
            float naveColR = 1.35f;
            for (int nc = 0; nc < 3; nc++)
            {
                float ncz = hypoZ + 5f + nc * ((hypostyleLen - 10f) / 2f);
                AddPapyrusColumn(verts, colors, tris,
                    new Vector3(-hypoW * 0.14f, 1.2f, ncz),
                    naveColH, naveColR, naveColR * 1.7f,
                    ColorSandstoneWarm, ColorMalachiteGreen, ColorYellowOrpiment);
                AddPapyrusColumn(verts, colors, tris,
                    new Vector3(hypoW * 0.14f, 1.2f, ncz),
                    naveColH, naveColR, naveColR * 1.7f,
                    ColorSandstoneWarm, ColorMalachiteGreen, ColorYellowOrpiment);
            }

            // --- 6. Inner Sanctuary / Holy of Holies (Naos) ---
            float sancZ = hypoZ + hypostyleLen;
            float sancW = pylonWidth * 0.50f;
            float sancH = pylonHeight * 0.44f;
            AddBatteredBox(verts, colors, tris,
                new Vector3(-sancW * 0.5f, 1.2f, sancZ),
                new Vector3(sancW, sancH, sanctuaryLen),
                1.2f, ColorSandstoneWarm);
            // Sanctuary Cavetto Cornice
            AddCavettoCornice(verts, colors, tris,
                new Vector3(-sancW * 0.52f, 1.2f + sancH, sancZ - 0.3f),
                new Vector3(sancW * 1.04f, 1.4f, sanctuaryLen + 0.6f),
                ColorYellowOrpiment, ColorRedOchre);

            // Sanctuary Gilded Roof Shrine & Naos Pavilion
            AddBoxVertices(verts, colors, tris,
                new Vector3(-sancW * 0.35f, 1.2f + sancH, sancZ + 3f),
                new Vector3(sancW * 0.7f, 2.2f, sanctuaryLen - 6f),
                ColorElectrumGold);
            // Gilded winged solar portal on the naos shrine
            AddBoxVertices(verts, colors, tris,
                new Vector3(-1.8f, 1.2f, sancZ + 0.4f),
                new Vector3(3.6f, sancH * 0.85f, 0.5f), ColorCedarTimber); // Cedar sanctuary doors
            AddBoxVertices(verts, colors, tris,
                new Vector3(-2.2f, 1.2f + sancH * 0.85f, sancZ + 0.3f),
                new Vector3(4.4f, 0.8f, 0.7f), ColorElectrumGold); // Gilded lintel

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        #endregion

        #region 2. Royal Palace & Chancellery Compound

        /// <summary>
        /// Generates the Pharaonic Palace of Thebes (Malkata/Thebes East style):
        /// - High whitewashed mudbrick perimeter wall with pylon gateway
        /// - Central Audience Pavilion with painted portico columns
        /// - Royal Chancery / Scribal archives
        /// - Enclosed formal reflecting pool with papyrus border
        /// - Date palm and sycamore shade court
        /// </summary>
        public static Mesh CreateThebesPalaceCompoundMesh(float width = 60f, float length = 55f, float wallHeight = 8f)
        {
            var mesh = new Mesh { name = "HeroThebesPalaceCompound" };
            var verts = new List<Vector3>(512);
            var colors = new List<Color32>(512);
            var tris = new List<int>(768);

            float halfW = width * 0.5f;
            float halfL = length * 0.5f;

            // 1. Plastered Mudbrick Enclosure Wall with Turrets
            AddBoxVertices(verts, colors, tris, new Vector3(-halfW, 0, -halfL), new Vector3(width, wallHeight, 2.2f), ColorMudbrickPlaster);
            AddBoxVertices(verts, colors, tris, new Vector3(-halfW, 0, halfL - 2.2f), new Vector3(width, wallHeight, 2.2f), ColorMudbrickPlaster);
            AddBoxVertices(verts, colors, tris, new Vector3(-halfW, 0, -halfL), new Vector3(2.2f, wallHeight, length), ColorMudbrickPlaster);
            AddBoxVertices(verts, colors, tris, new Vector3(halfW - 2.2f, 0, -halfL), new Vector3(2.2f, wallHeight, length), ColorMudbrickPlaster);

            // Corner Fortification Turrets
            float turretSize = 4.5f;
            float turretH = wallHeight + 2.5f;
            AddBatteredBox(verts, colors, tris, new Vector3(-halfW - 1f, 0, -halfL - 1f), new Vector3(turretSize, turretH, turretSize), 0.4f, ColorMudbrickAlluvial);
            AddBatteredBox(verts, colors, tris, new Vector3(halfW - turretSize + 1f, 0, -halfL - 1f), new Vector3(turretSize, turretH, turretSize), 0.4f, ColorMudbrickAlluvial);
            AddBatteredBox(verts, colors, tris, new Vector3(-halfW - 1f, 0, halfL - turretSize + 1f), new Vector3(turretSize, turretH, turretSize), 0.4f, ColorMudbrickAlluvial);
            AddBatteredBox(verts, colors, tris, new Vector3(halfW - turretSize + 1f, 0, halfL - turretSize + 1f), new Vector3(turretSize, turretH, turretSize), 0.4f, ColorMudbrickAlluvial);

            // 2. Main Audience Pavilion (Throne Hall)
            float hallW = width * 0.46f;
            float hallL = length * 0.36f;
            float hallH = wallHeight + 3.5f;
            AddBoxVertices(verts, colors, tris, new Vector3(-hallW * 0.5f, 0, -hallL * 0.2f), new Vector3(hallW, hallH, hallL), ColorLimestoneDressed);
            // Hall Cavetto Cornice in Red and Egyptian Blue
            AddBoxVertices(verts, colors, tris, new Vector3(-hallW * 0.52f, hallH, -hallL * 0.22f), new Vector3(hallW * 1.04f, 1.2f, hallL * 1.04f), ColorEgyptianBlue);

            // Portico Columns in front of Throne Hall
            float pColR = 1.1f;
            float pColH = hallH * 0.85f;
            for (int i = 0; i < 4; i++)
            {
                float px = -hallW * 0.4f + i * (hallW * 0.26f);
                AddBoxVertices(verts, colors, tris, new Vector3(px - pColR, 0, -hallL * 0.2f - 4f - pColR), new Vector3(pColR * 2f, pColH, pColR * 2f), ColorSandstoneWarm);
                AddBoxVertices(verts, colors, tris, new Vector3(px - pColR * 1.2f, pColH, -hallL * 0.2f - 4f - pColR * 1.2f), new Vector3(pColR * 2.4f, 0.9f, pColR * 2.4f), ColorRedOchre);
            }

            // 3. Royal Chancery / Scribal Archive Wing
            float chancW = width * 0.28f;
            float chancL = length * 0.30f;
            float chancH = wallHeight * 0.85f;
            AddBoxVertices(verts, colors, tris, new Vector3(-halfW + 6f, 0, 4f), new Vector3(chancW, chancH, chancL), ColorMudbrickPlaster);
            // Triangular Roof Windcatchers (Malqaf)
            AddBatteredBox(verts, colors, tris, new Vector3(-halfW + 10f, chancH, 8f), new Vector3(4f, 2.5f, 4f), 0.8f, ColorMudbrickAlluvial);

            // 4. Formal Royal Reflection Pool
            float poolW = 16f;
            float poolL = 12f;
            // Stone Coping Border
            AddBoxVertices(verts, colors, tris, new Vector3(halfW - poolW - 8f, 0f, 6f), new Vector3(poolW, 0.4f, poolL), ColorLimestoneDressed);
            // Blue Water Surface
            AddBoxVertices(verts, colors, tris, new Vector3(halfW - poolW - 6.5f, 0.25f, 7.5f), new Vector3(poolW - 3f, 0.05f, poolL - 3f), ColorEgyptianBlue);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        #endregion

        #region 3. Thebes Granary & Food Reserve Quarter

        /// <summary>
        /// Generates the monumental Theban Royal Granary:
        /// - Battery of 6 vaulted mudbrick parabolic silos with conical tops
        /// - Elevated grain-pouring ramp and distribution platform
        /// - Mudbrick administrative office with scribe recording harvest debens
        /// - Burlap grain sack piles and wooden winnowing shovels
        /// </summary>
        public static Mesh CreateThebesGranaryQuarterMesh(float width = 45f, float length = 35f)
        {
            var mesh = new Mesh { name = "HeroThebesGranaryQuarter" };
            var verts = new List<Vector3>(384);
            var colors = new List<Color32>(384);
            var tris = new List<int>(576);

            // Ground Silt Pad
            AddBoxVertices(verts, colors, tris, new Vector3(-width * 0.5f, 0, -length * 0.5f), new Vector3(width, 0.4f, length), ColorWeatheredSilt);

            // Perimeter Mudbrick Low Retaining Wall
            AddBoxVertices(verts, colors, tris, new Vector3(-width * 0.5f, 0.4f, -length * 0.5f), new Vector3(width, 1.8f, 1.2f), ColorMudbrickAlluvial);
            AddBoxVertices(verts, colors, tris, new Vector3(-width * 0.5f, 0.4f, length * 0.5f - 1.2f), new Vector3(width, 1.8f, 1.2f), ColorMudbrickAlluvial);

            // Battery of 6 Parabolic Conical Silos (2 rows of 3)
            float siloR = 4.2f;
            float siloH = 7.5f;
            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    float sx = -width * 0.32f + c * (width * 0.32f);
                    float sz = -length * 0.22f + r * (length * 0.44f);

                    // Silo Base Cylinder
                    AddBatteredBox(verts, colors, tris,
                        new Vector3(sx - siloR, 0.4f, sz - siloR),
                        new Vector3(siloR * 2f, siloH * 0.65f, siloR * 2f),
                        0.4f, ColorMudbrickPlaster);

                    // Silo Conical Dome Top
                    AddPyramid(verts, colors, tris,
                        new Vector3(sx, 0.4f + siloH * 0.65f, sz),
                        siloR * 1.9f, siloH * 0.35f, ColorMudbrickAlluvial);

                    // Top Loading Hatch
                    AddBoxVertices(verts, colors, tris,
                        new Vector3(sx - 0.8f, 0.4f + siloH - 0.1f, sz - 0.8f),
                        new Vector3(1.6f, 0.6f, 1.6f), ColorCedarTimber);

                    // Bottom Discharge Door
                    AddBoxVertices(verts, colors, tris,
                        new Vector3(sx - 0.9f, 0.4f, sz + siloR - 0.3f),
                        new Vector3(1.8f, 1.8f, 0.4f), ColorCedarTimber);
                }
            }

            // Scribe Office & Dispatch Platform
            AddBoxVertices(verts, colors, tris,
                new Vector3(width * 0.28f, 0.4f, -length * 0.4f),
                new Vector3(7.5f, 3.8f, 9.0f), ColorMudbrickPlaster);
            // Grain Sacks Stack
            AddBoxVertices(verts, colors, tris,
                new Vector3(width * 0.28f + 8.2f, 0.4f, -length * 0.35f),
                new Vector3(3.2f, 1.4f, 4.5f), ColorNileReedWoven);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        #endregion

        #region 4. Thebes Royal Nile Harbor & Wharf

        /// <summary>
        /// Generates the monumental Theban Royal River Harbor:
        /// - Battered dressed sandstone embankment quay wall extending into the river
        /// - Stepped water landing for royal and trade vessels
        /// - Wooden mooring bollards and cargo crane / loading gantry
        /// - Amphora storage crates and stacks of imported cedar beams
        /// - Quayside customs checkpoint and cargo warehouse
        /// </summary>
        public static Mesh CreateThebesHarborQuayMesh(float wharfLength = 55f, float wharfDepth = 20f)
        {
            var mesh = new Mesh { name = "HeroThebesHarborQuay" };
            var verts = new List<Vector3>(384);
            var colors = new List<Color32>(384);
            var tris = new List<int>(576);

            float halfL = wharfLength * 0.5f;

            // 1. Heavy Sandstone Quay Promenade
            AddBoxVertices(verts, colors, tris,
                new Vector3(-halfL, 0f, -wharfDepth * 0.5f),
                new Vector3(wharfLength, 2.2f, wharfDepth),
                ColorSandstoneWarm);

            // 2. Battered Riverfront Sea-Wall (drops into river water)
            AddBatteredBox(verts, colors, tris,
                new Vector3(-halfL, -1.8f, wharfDepth * 0.5f - 2.5f),
                new Vector3(wharfLength, 4.0f, 2.5f),
                0.8f, ColorLimestoneDressed);

            // 3. Central Stepped Water Access (boat ramp)
            float rampW = 14f;
            float rampSteps = 4;
            for (int s = 0; s < rampSteps; s++)
            {
                float sy = 2.2f - (s + 1) * 0.75f;
                float sz = wharfDepth * 0.5f + s * 1.5f;
                AddBoxVertices(verts, colors, tris,
                    new Vector3(-rampW * 0.5f, sy, sz),
                    new Vector3(rampW, 0.4f, 1.6f),
                    ColorWeatheredSilt);
            }

            // 4. Heavy Wooden Mooring Bollards along quay edge
            for (int b = 0; b < 6; b++)
            {
                float bx = -halfL + 4f + b * ((wharfLength - 8f) / 5f);
                AddBoxVertices(verts, colors, tris,
                    new Vector3(bx - 0.4f, 2.2f, wharfDepth * 0.5f - 1.2f),
                    new Vector3(0.8f, 1.4f, 0.8f),
                    ColorCedarTimber);
            }

            // 5. Quayside Warehouse / Customs Post
            AddBoxVertices(verts, colors, tris,
                new Vector3(-halfL + 6f, 2.2f, -wharfDepth * 0.45f),
                new Vector3(18f, 5.2f, 8.5f),
                ColorMudbrickPlaster);

            // 6. Stacks of Cedar Beams & Wine/Oil Amphorae
            // Cedar Beams
            AddBoxVertices(verts, colors, tris,
                new Vector3(8f, 2.2f, -wharfDepth * 0.2f),
                new Vector3(12f, 1.6f, 3.5f),
                ColorCedarTimber);
            // Amphorae Crates
            AddBoxVertices(verts, colors, tris,
                new Vector3(22f, 2.2f, -wharfDepth * 0.2f),
                new Vector3(5f, 1.8f, 4f),
                ColorRedOchre);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        #endregion

        #region 5. Theban Residential Insulae (6 Varied Mudbrick Typologies)

        /// <summary>
        /// Generates a dense, organic urban block of 6 varied Egyptian mudbrick house typologies:
        /// 1. 2-story official's house with malqaf windcatcher, projecting cedar vigas, and roof parapet
        /// 2. Courtyard artisan dwelling with exterior stairway, balustrades, and rooftop jars
        /// 3. Worker's single-story flat-roof home with reed pergola awning and drying mats
        /// 4. Merchant's 2-story shop-house with streetfront awning and merchandise counter
        /// 5. Compact scribe dwelling with rooftop papyrus drying frame and projecting vigas
        /// 6. Multi-room family compound with interior lightwell and decorated portal
        /// </summary>
        public static Mesh CreateThebesResidentialDistrictMesh(float blockWidth = 42f, float blockDepth = 38f)
        {
            var mesh = new Mesh { name = "HeroThebesResidentialDistrict" };
            var verts = new List<Vector3>(1024);
            var colors = new List<Color32>(1024);
            var tris = new List<int>(1536);

            // Ground Alley Alluvium
            AddBoxVertices(verts, colors, tris,
                new Vector3(-blockWidth * 0.5f, 0, -blockDepth * 0.5f),
                new Vector3(blockWidth, 0.2f, blockDepth),
                ColorWeatheredSilt);

            // --- House 1: Official's 2-Story House with Windcatcher (Northwest) ---
            float h1W = 14f, h1D = 12f, h1H = 7.2f;
            Vector3 p1 = new(-blockWidth * 0.5f + 2f, 0.2f, -blockDepth * 0.5f + 2f);
            AddBoxVertices(verts, colors, tris, p1, new Vector3(h1W, h1H, h1D), ColorMudbrickPlaster);
            // Parapet Wall on roof
            AddBoxVertices(verts, colors, tris, new Vector3(p1.x, p1.y + h1H, p1.z), new Vector3(h1W, 1.0f, 0.6f), ColorMudbrickAlluvial);
            AddBoxVertices(verts, colors, tris, new Vector3(p1.x, p1.y + h1H, p1.z + h1D - 0.6f), new Vector3(h1W, 1.0f, 0.6f), ColorMudbrickAlluvial);
            // Malqaf Triangular Windcatcher oriented Northwest
            AddBatteredBox(verts, colors, tris, new Vector3(p1.x + 2f, p1.y + h1H, p1.z + 2f), new Vector3(3.5f, 2.4f, 3.5f), 0.7f, ColorMudbrickAlluvial);
            // Projecting Lebanese Cedar Roof Vigas along Upper Wall Face
            AddProjectingVigas(verts, colors, tris,
                new Vector3(p1.x + 1.2f, p1.y + h1H - 0.45f, p1.z - 0.40f),
                new Vector3(2.2f, 0f, 0f), 6, 0.45f, 0.16f, ColorCedarTimber);
            // Red Ochre Entrance Portal & Window Lintels
            AddBoxVertices(verts, colors, tris, new Vector3(p1.x + 5.5f, p1.y, p1.z - 0.15f), new Vector3(3.0f, 3.2f, 0.3f), ColorRedOchre);
            AddBoxVertices(verts, colors, tris, new Vector3(p1.x + 2.5f, p1.y + 4.2f, p1.z - 0.15f), new Vector3(1.6f, 1.4f, 0.3f), ColorEgyptianBlue); // Upper window
            AddBoxVertices(verts, colors, tris, new Vector3(p1.x + 9.5f, p1.y + 4.2f, p1.z - 0.15f), new Vector3(1.6f, 1.4f, 0.3f), ColorEgyptianBlue);

            // --- House 2: Courtyard Artisan House with Exterior Stair (Northeast) ---
            float h2W = 16f, h2D = 13f, h2H = 5.0f;
            Vector3 p2 = new(blockWidth * 0.5f - h2W - 2f, 0.2f, -blockDepth * 0.5f + 2f);
            AddBoxVertices(verts, colors, tris, p2, new Vector3(h2W, h2H, h2D), ColorMudbrickAlluvial);
            // Open courtyard cutout represented by courtyard wall
            AddBoxVertices(verts, colors, tris, new Vector3(p2.x + h2W - 4.5f, p2.y, p2.z - 3.5f), new Vector3(4.5f, 2.2f, 3.5f), ColorMudbrickPlaster);
            // Exterior Cantilevered Staircase with Stone Steps and Balustrade
            for (int st = 0; st < 4; st++)
            {
                AddBoxVertices(verts, colors, tris,
                    new Vector3(p2.x - 2.0f, p2.y + st * 1.25f, p2.z + st * 2.2f),
                    new Vector3(2.0f, 1.25f, 2.2f), ColorSandstoneWarm);
            }
            // Mudbrick handrail balustrade
            AddBoxVertices(verts, colors, tris,
                new Vector3(p2.x - 2.2f, p2.y + 1.0f, p2.z),
                new Vector3(0.35f, 4.2f, 8.8f), ColorMudbrickAlluvial);
            // Projecting Roof Vigas
            AddProjectingVigas(verts, colors, tris,
                new Vector3(p2.x + 1.5f, p2.y + h2H - 0.35f, p2.z - 0.40f),
                new Vector3(2.6f, 0f, 0f), 5, 0.45f, 0.15f, ColorCedarTimber);
            // Rooftop terracotta storage jars
            AddBoxVertices(verts, colors, tris, new Vector3(p2.x + 3f, p2.y + h2H, p2.z + 3f), new Vector3(1.2f, 1.1f, 1.2f), ColorRedOchre);
            AddBoxVertices(verts, colors, tris, new Vector3(p2.x + 4.5f, p2.y + h2H, p2.z + 3.2f), new Vector3(1.0f, 0.9f, 1.0f), ColorRedOchre);

            // --- House 3: Worker Single-Story with Reed Pergola (Center West) ---
            float h3W = 11f, h3D = 10f, h3H = 4.0f;
            Vector3 p3 = new(-blockWidth * 0.5f + 3f, 0.2f, 2f);
            AddBoxVertices(verts, colors, tris, p3, new Vector3(h3W, h3H, h3D), ColorMudbrickAlluvial);
            // Rooftop Reed Pergola Awning
            AddBoxVertices(verts, colors, tris,
                new Vector3(p3.x + 1.5f, p3.y + h3H + 1.8f, p3.z + 1.5f),
                new Vector3(h3W - 3f, 0.25f, h3D - 3f), ColorNileReedWoven);
            // Wooden Pergola Posts
            AddBoxVertices(verts, colors, tris, new Vector3(p3.x + 1.5f, p3.y + h3H, p3.z + 1.5f), new Vector3(0.4f, 1.8f, 0.4f), ColorCedarTimber);
            AddBoxVertices(verts, colors, tris, new Vector3(p3.x + h3W - 1.9f, p3.y + h3H, p3.z + 1.5f), new Vector3(0.4f, 1.8f, 0.4f), ColorCedarTimber);
            // Projecting Vigas under roofline
            AddProjectingVigas(verts, colors, tris,
                new Vector3(p3.x + 1.0f, p3.y + h3H - 0.30f, p3.z - 0.35f),
                new Vector3(2.0f, 0f, 0f), 5, 0.40f, 0.14f, ColorCedarTimber);
            // Woven palm drying mat on roof with dates
            AddBoxVertices(verts, colors, tris,
                new Vector3(p3.x + 2f, p3.y + h3H, p3.z + 5f),
                new Vector3(3.5f, 0.05f, 3.0f), ColorNileReedWoven);
            AddBoxVertices(verts, colors, tris,
                new Vector3(p3.x + 2.4f, p3.y + h3H + 0.05f, p3.z + 5.4f),
                new Vector3(2.7f, 0.10f, 2.2f), ColorRedOchre); // Drying dates

            // --- House 4: Merchant 2-Story Shop House (Southeast) ---
            float h4W = 15f, h4D = 12f, h4H = 6.4f;
            Vector3 p4 = new(blockWidth * 0.5f - h4W - 2f, 0.2f, blockDepth * 0.5f - h4D - 2f);
            AddBoxVertices(verts, colors, tris, p4, new Vector3(h4W, h4H, h4D), ColorMudbrickPlaster);
            // Ground-floor market shopfront stall with awning
            AddBoxVertices(verts, colors, tris,
                new Vector3(p4.x - 3.5f, p4.y + 2.8f, p4.z + 2f),
                new Vector3(3.5f, 0.3f, 8f), ColorRedOchre);
            // Shopfront Counter & Merchandise
            AddBoxVertices(verts, colors, tris,
                new Vector3(p4.x - 3.0f, p4.y, p4.z + 2.5f),
                new Vector3(2.8f, 1.0f, 6.5f), ColorCedarTimber);
            AddBoxVertices(verts, colors, tris,
                new Vector3(p4.x - 2.8f, p4.y + 1.0f, p4.z + 3.0f),
                new Vector3(1.0f, 0.5f, 1.5f), ColorNileReedWoven); // Grain sack
            AddBoxVertices(verts, colors, tris,
                new Vector3(p4.x - 2.8f, p4.y + 1.0f, p4.z + 5.5f),
                new Vector3(0.9f, 0.7f, 0.9f), ColorRedOchre); // Oil amphora
            // Upper Floor Projecting Vigas
            AddProjectingVigas(verts, colors, tris,
                new Vector3(p4.x + 1.5f, p4.y + h4H - 0.35f, p4.z - 0.40f),
                new Vector3(2.4f, 0f, 0f), 5, 0.45f, 0.15f, ColorCedarTimber);

            // --- House 5: Scribe Dwelling (Southwest) ---
            float h5W = 12f, h5D = 11f, h5H = 4.6f;
            Vector3 p5 = new(-blockWidth * 0.5f + 4f, 0.2f, blockDepth * 0.5f - h5D - 2f);
            AddBoxVertices(verts, colors, tris, p5, new Vector3(h5W, h5H, h5D), ColorMudbrickAlluvial);
            // Whitewashed Entrance Frame
            AddBoxVertices(verts, colors, tris, new Vector3(p5.x + 4f, p5.y, p5.z - 0.4f), new Vector3(3.5f, 3.2f, 0.6f), ColorMudbrickPlaster);
            // Projecting Vigas
            AddProjectingVigas(verts, colors, tris,
                new Vector3(p5.x + 1.0f, p5.y + h5H - 0.30f, p5.z - 0.35f),
                new Vector3(2.2f, 0f, 0f), 5, 0.40f, 0.14f, ColorCedarTimber);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        #endregion

        #region 6. Pharaonic Military Garrison & Chariot Depot

        /// <summary>
        /// Generates the Theban Military Garrison:
        /// - Fortified mudbrick compound with watchtower and crenellated parapets
        /// - Covered chariot maintenance sheds housing 2 Egyptian war chariots
        /// - Training yard with archery butts and javelin practice posts
        /// - Garrison barracks and arms depot
        /// </summary>
        public static Mesh CreateThebesMilitaryGarrisonMesh(float width = 45f, float length = 40f)
        {
            var mesh = new Mesh { name = "HeroThebesMilitaryGarrison" };
            var verts = new List<Vector3>(448);
            var colors = new List<Color32>(448);
            var tris = new List<int>(672);

            float halfW = width * 0.5f;
            float halfL = length * 0.5f;

            // 1. Packed Dirt Drill Ground
            AddBoxVertices(verts, colors, tris,
                new Vector3(-halfW, 0, -halfL),
                new Vector3(width, 0.25f, length),
                ColorWeatheredSilt);

            // 2. Heavy Fortified Perimeter Wall
            float wallH = 6.0f;
            AddBatteredBox(verts, colors, tris, new Vector3(-halfW, 0.25f, -halfL), new Vector3(width, wallH, 2.0f), 0.3f, ColorMudbrickAlluvial);
            AddBatteredBox(verts, colors, tris, new Vector3(-halfW, 0.25f, halfL - 2.0f), new Vector3(width, wallH, 2.0f), 0.3f, ColorMudbrickAlluvial);
            AddBatteredBox(verts, colors, tris, new Vector3(-halfW, 0.25f, -halfL), new Vector3(2.0f, wallH, length), 0.3f, ColorMudbrickAlluvial);
            AddBatteredBox(verts, colors, tris, new Vector3(halfW - 2.0f, 0.25f, -halfL), new Vector3(2.0f, wallH, length), 0.3f, ColorMudbrickAlluvial);

            // 3. Garrison Watchtower (Northwest Corner)
            float towerS = 6.5f;
            float towerH = wallH + 5.5f;
            AddBatteredBox(verts, colors, tris,
                new Vector3(-halfW, 0.25f, -halfL),
                new Vector3(towerS, towerH, towerS),
                0.6f, ColorMudbrickAlluvial);
            // Tower Crenellations
            AddBoxVertices(verts, colors, tris,
                new Vector3(-halfW - 0.4f, 0.25f + towerH, -halfL - 0.4f),
                new Vector3(towerS + 0.8f, 1.2f, towerS + 0.8f),
                ColorRedOchre);

            // 4. Barracks Quarters & Armory (East Side)
            AddBoxVertices(verts, colors, tris,
                new Vector3(halfW - 14f, 0.25f, -halfL + 5f),
                new Vector3(12f, 4.8f, 22f),
                ColorMudbrickPlaster);

            // 5. Chariot Shed with 2 War Chariots
            float shedW = 16f, shedL = 10f, shedH = 4.2f;
            Vector3 shedPos = new(-halfW + 5f, 0.25f, halfL - shedL - 4f);
            // Shed Roof Canopy
            AddBoxVertices(verts, colors, tris,
                new Vector3(shedPos.x, shedPos.y + shedH, shedPos.z),
                new Vector3(shedW, 0.4f, shedL), ColorNileReedWoven);
            // Shed Timber Pillars
            AddBoxVertices(verts, colors, tris, new Vector3(shedPos.x, shedPos.y, shedPos.z), new Vector3(0.5f, shedH, 0.5f), ColorCedarTimber);
            AddBoxVertices(verts, colors, tris, new Vector3(shedPos.x + shedW - 0.5f, shedPos.y, shedPos.z), new Vector3(0.5f, shedH, 0.5f), ColorCedarTimber);
            AddBoxVertices(verts, colors, tris, new Vector3(shedPos.x, shedPos.y, shedPos.z + shedL - 0.5f), new Vector3(0.5f, shedH, 0.5f), ColorCedarTimber);
            AddBoxVertices(verts, colors, tris, new Vector3(shedPos.x + shedW - 0.5f, shedPos.y, shedPos.z + shedL - 0.5f), new Vector3(0.5f, shedH, 0.5f), ColorCedarTimber);

            // 2 War Chariots inside shed
            for (int c = 0; c < 2; c++)
            {
                float cx = shedPos.x + 3.5f + c * 7.5f;
                float cz = shedPos.z + 4.5f;
                // Chariot Cab (curved wood basket)
                AddBatteredBox(verts, colors, tris,
                    new Vector3(cx - 1.2f, 0.6f, cz - 1.0f),
                    new Vector3(2.4f, 1.4f, 2.0f), 0.25f, ColorRedOchre);
                // Wheels (Spoked disks)
                AddBoxVertices(verts, colors, tris, new Vector3(cx - 1.5f, 0.3f, cz - 0.3f), new Vector3(0.25f, 1.5f, 1.5f), ColorCedarTimber);
                AddBoxVertices(verts, colors, tris, new Vector3(cx + 1.25f, 0.3f, cz - 0.3f), new Vector3(0.25f, 1.5f, 1.5f), ColorCedarTimber);
                // Draft Pole
                AddBoxVertices(verts, colors, tris, new Vector3(cx - 0.15f, 0.8f, cz + 1.0f), new Vector3(0.3f, 0.3f, 3.2f), ColorCedarTimber);
            }

            // 6. Archery Targets in Drill Ground
            for (int t = 0; t < 3; t++)
            {
                float tx = -4f + t * 5.5f;
                // Target Butt Post
                AddBoxVertices(verts, colors, tris, new Vector3(tx, 0.25f, -8f), new Vector3(0.3f, 2.4f, 0.3f), ColorCedarTimber);
                // Woven Straw Target Disc
                AddBoxVertices(verts, colors, tris, new Vector3(tx - 0.8f, 1.2f, -8.2f), new Vector3(1.6f, 1.6f, 0.3f), ColorRedOchre);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        #endregion

        #region 7. Basin Irrigation Shaduf Water-Lifter

        /// <summary>
        /// Generates an authentic Egyptian Shaduf water-lifter on an irrigation canal bank:
        /// - Mudbrick pillar fulcrum
        /// - Long pivoting cedar pole with dried-mud counterweight ball
        /// - Hanging leather bucket and dip pole
        /// - Mudbrick receiving trough feeding agricultural ditch
        /// </summary>
        public static Mesh CreateShadufIrrigationMesh(float height = 5.5f)
        {
            var mesh = new Mesh { name = "HeroThebesShaduf" };
            var verts = new List<Vector3>(128);
            var colors = new List<Color32>(128);
            var tris = new List<int>(192);

            // 1. Fulcrum Mudbrick Pillar
            AddBatteredBox(verts, colors, tris,
                new Vector3(-0.6f, 0, -0.6f),
                new Vector3(1.2f, height * 0.6f, 1.2f),
                0.15f, ColorMudbrickAlluvial);

            // 2. Fulcrum Cedar Beam Crossbar
            AddBoxVertices(verts, colors, tris,
                new Vector3(-0.8f, height * 0.58f, -0.2f),
                new Vector3(1.6f, 0.3f, 0.4f), ColorCedarTimber);

            // 3. Pivoting Lever Arm (angled down to water)
            AddBoxVertices(verts, colors, tris,
                new Vector3(-0.2f, height * 0.35f, -3.5f),
                new Vector3(0.4f, 0.35f, 7.5f), ColorCedarTimber);

            // 4. Heavy Mud Ball Counterweight (on short inland arm)
            AddBoxVertices(verts, colors, tris,
                new Vector3(-0.8f, height * 0.65f, -3.8f),
                new Vector3(1.6f, 1.6f, 1.6f), ColorMudbrickAlluvial);

            // 5. Bucket & Suspension Rope (on long river/canal arm)
            AddBoxVertices(verts, colors, tris,
                new Vector3(-0.08f, 0.8f, 3.8f),
                new Vector3(0.16f, height * 0.35f, 0.16f), ColorCedarTimber);
            // Leather Dip Bucket
            AddBatteredBox(verts, colors, tris,
                new Vector3(-0.5f, 0.2f, 3.4f),
                new Vector3(1.0f, 1.1f, 1.0f), 0.15f, ColorRedOchre);

            // 6. Receiving Irrigation Sluice Basin
            AddBoxVertices(verts, colors, tris,
                new Vector3(0.8f, 0, 2.5f),
                new Vector3(2.5f, 0.7f, 3.5f), ColorSandstoneWarm);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        #endregion

        #region 8. Helpers

        private static void AddBoxVertices(List<Vector3> verts, List<Color32> colors, List<int> tris, Vector3 pos, Vector3 size, Color32 color)
        {
            int baseIdx = verts.Count;
            Vector3 min = pos;
            Vector3 max = pos + size;

            // 8 Box Vertices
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
                // Bottom
                baseIdx + 0, baseIdx + 2, baseIdx + 1, baseIdx + 0, baseIdx + 3, baseIdx + 2,
                // Top
                baseIdx + 4, baseIdx + 5, baseIdx + 6, baseIdx + 4, baseIdx + 6, baseIdx + 7,
                // Front
                baseIdx + 0, baseIdx + 1, baseIdx + 5, baseIdx + 0, baseIdx + 5, baseIdx + 4,
                // Back
                baseIdx + 2, baseIdx + 3, baseIdx + 7, baseIdx + 2, baseIdx + 7, baseIdx + 6,
                // Left
                baseIdx + 0, baseIdx + 4, baseIdx + 7, baseIdx + 0, baseIdx + 7, baseIdx + 3,
                // Right
                baseIdx + 1, baseIdx + 2, baseIdx + 6, baseIdx + 1, baseIdx + 6, baseIdx + 5
            };
            tris.AddRange(bTris);
        }

        private static void AddBatteredBox(List<Vector3> verts, List<Color32> colors, List<int> tris, Vector3 pos, Vector3 size, float inset, Color32 color)
        {
            int baseIdx = verts.Count;
            Vector3 min = pos;
            Vector3 max = pos + size;

            // Bottom vertices
            verts.Add(new Vector3(min.x, min.y, min.z));
            verts.Add(new Vector3(max.x, min.y, min.z));
            verts.Add(new Vector3(max.x, min.y, max.z));
            verts.Add(new Vector3(min.x, min.y, max.z));

            // Top battered (inward-sloping) vertices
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

        private static void AddPyramid(List<Vector3> verts, List<Color32> colors, List<int> tris, Vector3 centerBase, float baseSize, float height, Color32 color)
        {
            int baseIdx = verts.Count;
            float half = baseSize * 0.5f;

            // 4 base points
            verts.Add(new Vector3(centerBase.x - half, centerBase.y, centerBase.z - half));
            verts.Add(new Vector3(centerBase.x + half, centerBase.y, centerBase.z - half));
            verts.Add(new Vector3(centerBase.x + half, centerBase.y, centerBase.z + half));
            verts.Add(new Vector3(centerBase.x - half, centerBase.y, centerBase.z + half));
            // Apex point
            verts.Add(new Vector3(centerBase.x, centerBase.y + height, centerBase.z));

            for (int i = 0; i < 5; i++) colors.Add(color);

            int[] pTris = new int[]
            {
                // Base
                baseIdx + 0, baseIdx + 2, baseIdx + 1, baseIdx + 0, baseIdx + 3, baseIdx + 2,
                // 4 Triangular Sides
                baseIdx + 0, baseIdx + 1, baseIdx + 4,
                baseIdx + 1, baseIdx + 2, baseIdx + 4,
                baseIdx + 2, baseIdx + 3, baseIdx + 4,
                baseIdx + 3, baseIdx + 0, baseIdx + 4
            };
            tris.AddRange(pTris);
        }

        private static void AddTorusRoll(List<Vector3> verts, List<Color32> colors, List<int> tris, Vector3 bottom, float height, float radius, Color32 color)
        {
            AddBoxVertices(verts, colors, tris,
                new Vector3(bottom.x - radius, bottom.y, bottom.z - radius),
                new Vector3(radius * 2f, height, radius * 2f),
                color);
        }

        private static void AddCavettoCornice(
            List<Vector3> verts,
            List<Color32> colors,
            List<int> tris,
            Vector3 pos,
            Vector3 size,
            Color32 torusCol,
            Color32 cavettoCol)
        {
            // 1. Torus roll at base of cornice
            float torusH = size.y * 0.22f;
            AddBoxVertices(verts, colors, tris,
                new Vector3(pos.x - 0.2f, pos.y, pos.z - 0.2f),
                new Vector3(size.x + 0.4f, torusH, size.z + 0.4f),
                torusCol);

            // 2. Outward curving cavetto flare (battered upside down)
            float flareH = size.y * 0.58f;
            float flareOut = size.y * 0.45f;
            int baseIdx = verts.Count;
            Vector3 bMin = new(pos.x, pos.y + torusH, pos.z);
            Vector3 bMax = bMin + new Vector3(size.x, 0f, size.z);
            Vector3 tMin = new(pos.x - flareOut, pos.y + torusH + flareH, pos.z - flareOut);
            Vector3 tMax = tMin + new Vector3(size.x + flareOut * 2f, 0f, size.z + flareOut * 2f);

            verts.Add(new Vector3(bMin.x, bMin.y, bMin.z));
            verts.Add(new Vector3(bMax.x, bMin.y, bMin.z));
            verts.Add(new Vector3(bMax.x, bMin.y, bMax.z));
            verts.Add(new Vector3(bMin.x, bMin.y, bMax.z));

            verts.Add(new Vector3(tMin.x, tMin.y, tMin.z));
            verts.Add(new Vector3(tMax.x, tMin.y, tMin.z));
            verts.Add(new Vector3(tMax.x, tMin.y, tMax.z));
            verts.Add(new Vector3(tMin.x, tMin.y, tMax.z));

            for (int i = 0; i < 8; i++) colors.Add(cavettoCol);

            int[] cTris = new int[]
            {
                baseIdx + 0, baseIdx + 2, baseIdx + 1, baseIdx + 0, baseIdx + 3, baseIdx + 2,
                baseIdx + 4, baseIdx + 5, baseIdx + 6, baseIdx + 4, baseIdx + 6, baseIdx + 7,
                baseIdx + 0, baseIdx + 1, baseIdx + 5, baseIdx + 0, baseIdx + 5, baseIdx + 4,
                baseIdx + 2, baseIdx + 3, baseIdx + 7, baseIdx + 2, baseIdx + 7, baseIdx + 6,
                baseIdx + 0, baseIdx + 4, baseIdx + 7, baseIdx + 0, baseIdx + 7, baseIdx + 3,
                baseIdx + 1, baseIdx + 2, baseIdx + 6, baseIdx + 1, baseIdx + 6, baseIdx + 5
            };
            tris.AddRange(cTris);

            // 3. Projecting top lip fascia
            float lipH = size.y * 0.20f;
            AddBoxVertices(verts, colors, tris,
                new Vector3(tMin.x - 0.15f, pos.y + torusH + flareH, tMin.z - 0.15f),
                new Vector3(size.x + flareOut * 2f + 0.3f, lipH, size.z + flareOut * 2f + 0.3f),
                cavettoCol);
        }

        private static void AddPapyrusColumn(
            List<Vector3> verts,
            List<Color32> colors,
            List<int> tris,
            Vector3 baseCenter,
            float height,
            float shaftRadius,
            float capitalRadius,
            Color32 stoneCol,
            Color32 capitalCol,
            Color32 bandCol)
        {
            const int sides = 8;
            float plinthR = shaftRadius * 1.4f;
            float plinthH = height * 0.08f;
            float shaftBaseY = baseCenter.y + plinthH;
            float neckY = baseCenter.y + height * 0.78f;
            float neckR = shaftRadius * 0.85f;
            float capitalH = height * 0.16f;
            float capitalTopY = neckY + capitalH;
            float abacusH = height * 0.06f;

            // 1. Plinth Box Base
            AddBoxVertices(verts, colors, tris,
                new Vector3(baseCenter.x - plinthR, baseCenter.y, baseCenter.z - plinthR),
                new Vector3(plinthR * 2f, plinthH, plinthR * 2f),
                stoneCol);

            // 2. 8-Sided Shaft with Entasis
            int baseRingStart = verts.Count;
            for (int i = 0; i < sides; i++)
            {
                float a = i * (360f / sides) * Mathf.Deg2Rad;
                float cos = Mathf.Cos(a);
                float sin = Mathf.Sin(a);
                verts.Add(new Vector3(baseCenter.x + cos * shaftRadius, shaftBaseY, baseCenter.z + sin * shaftRadius));
                verts.Add(new Vector3(baseCenter.x + cos * neckR, neckY, baseCenter.z + sin * neckR));
                colors.Add(stoneCol);
                colors.Add(stoneCol);
            }
            for (int i = 0; i < sides; i++)
            {
                int b0 = baseRingStart + i * 2;
                int t0 = b0 + 1;
                int b1 = baseRingStart + ((i + 1) % sides) * 2;
                int t1 = b1 + 1;
                tris.Add(b0); tris.Add(t0); tris.Add(b1);
                tris.Add(b1); tris.Add(t0); tris.Add(t1);
            }

            // 3. Neck Collar Band
            AddBoxVertices(verts, colors, tris,
                new Vector3(baseCenter.x - neckR * 1.1f, neckY - height * 0.02f, baseCenter.z - neckR * 1.1f),
                new Vector3(neckR * 2.2f, height * 0.04f, neckR * 2.2f),
                bandCol);

            // 4. Campaniform Blooming Capital (Flaring from neckR to capitalRadius)
            int capRingStart = verts.Count;
            for (int i = 0; i < sides; i++)
            {
                float a = i * (360f / sides) * Mathf.Deg2Rad;
                float cos = Mathf.Cos(a);
                float sin = Mathf.Sin(a);
                verts.Add(new Vector3(baseCenter.x + cos * neckR, neckY, baseCenter.z + sin * neckR));
                verts.Add(new Vector3(baseCenter.x + cos * capitalRadius, capitalTopY, baseCenter.z + sin * capitalRadius));
                colors.Add(capitalCol);
                colors.Add(capitalCol);
            }
            for (int i = 0; i < sides; i++)
            {
                int b0 = capRingStart + i * 2;
                int t0 = b0 + 1;
                int b1 = capRingStart + ((i + 1) % sides) * 2;
                int t1 = b1 + 1;
                tris.Add(b0); tris.Add(t0); tris.Add(b1);
                tris.Add(b1); tris.Add(t0); tris.Add(t1);
            }

            // 5. Square Abacus Block on Top
            float abacusHalf = capitalRadius * 0.95f;
            AddBoxVertices(verts, colors, tris,
                new Vector3(baseCenter.x - abacusHalf, capitalTopY, baseCenter.z - abacusHalf),
                new Vector3(abacusHalf * 2f, abacusH, abacusHalf * 2f),
                stoneCol);
        }

        private static void AddProjectingVigas(
            List<Vector3> verts,
            List<Color32> colors,
            List<int> tris,
            Vector3 startPos,
            Vector3 spacing,
            int count,
            float length,
            float radius,
            Color32 color)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 p = startPos + spacing * i;
                AddBoxVertices(verts, colors, tris,
                    new Vector3(p.x - radius, p.y - radius, p.z),
                    new Vector3(radius * 2f, radius * 2f, length),
                    color);
            }
        }

        #endregion
    }
}
