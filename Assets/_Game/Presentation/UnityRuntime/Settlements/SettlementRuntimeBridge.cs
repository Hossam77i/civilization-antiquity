using System.Collections.Generic;
using Game.Presentation.Map;
using Game.Presentation.Selection;
using Game.Presentation.UnityRuntime.Physics;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.World.Settlements;
using Game.Runtime;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Settlements
{
    /// <summary>
    /// Instantiates real historical Egyptian monuments, palaces, granaries, bazaar stalls,
    /// mudbrick houses, waterfront quays, and modular gate walls from VisualAssetCatalog.
    /// </summary>
    public sealed class SettlementRuntimeBridge : MonoBehaviour
    {
        private readonly Dictionary<uint, GameObject> _settlementRoots = new();
        private Transform _container;

        public int ActiveSettlementCount => _settlementRoots.Count;

        public void Synchronize(SettlementVisualSystem settlementSystem, Transform parentRoot = null)
        {
            if (settlementSystem == null) return;

            EnsureContainer(parentRoot);
            var catalog = VisualAssetCatalog.Instance;

            foreach (var kvp in settlementSystem.Layouts)
            {
                var layout = kvp.Value;
                if (!_settlementRoots.ContainsKey(kvp.Key))
                {
                    var root = BuildSettlementRoot(layout, catalog);
                    var ident = root.AddComponent<WorldEntityIdentifier>();
                    ident.Bind(SelectionEntityType.Settlement, kvp.Key);
                    AttachSettlementPhysics(root, kvp.Key);
                    _settlementRoots[kvp.Key] = root;
                }
            }

            // Spawn iconic Bronze Age regional landmarks (Fayum Oasis & Memphis / Saqqara Necropolis) once
            if (catalog != null && !_settlementRoots.ContainsKey(9001))
            {
                var fayum = BuildFayumOasisLandmark(catalog);
                AttachSettlementPhysics(fayum);
                var fayumId = fayum.AddComponent<WorldEntityIdentifier>();
                fayumId.Bind(SelectionEntityType.ResourceSite, 9001, 1, "FayumOasis");
                SpawnLandmarkClickZone(fayum.transform, "FayumOasisTapZone", new Vector3(NileGeography.FayumCenter.x, 1.2f, NileGeography.FayumCenter.y), new Vector3(38f, 4f, 38f), 9001, "FayumOasis");
                _settlementRoots[9001] = fayum;

                var saqqara = BuildMemphisSaqqaraLandmark(catalog);
                AttachSettlementPhysics(saqqara);
                var saqqaraId = saqqara.AddComponent<WorldEntityIdentifier>();
                saqqaraId.Bind(SelectionEntityType.ResourceSite, 9002, 1, "MemphisSaqqara");
                SpawnLandmarkClickZone(saqqara.transform, "MemphisTapZone", new Vector3(NileGeography.MemphisCenter.x, 1.8f, NileGeography.MemphisCenter.y), new Vector3(32f, 5f, 32f), 9002, "MemphisSaqqara");
                SpawnLandmarkClickZone(saqqara.transform, "SaqqaraTapZone", new Vector3(NileGeography.SaqqaraCenter.x, 2.5f, NileGeography.SaqqaraCenter.y), new Vector3(28f, 6f, 28f), 9002, "MemphisSaqqara");
                _settlementRoots[9002] = saqqara;
            }
        }

        private static void SpawnLandmarkClickZone(Transform parent, string name, Vector3 worldPos, Vector3 size, uint id, string tag)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            var ident = go.AddComponent<WorldEntityIdentifier>();
            ident.Bind(SelectionEntityType.ResourceSite, id, 1, tag);
        }

        private static void AttachSettlementPhysics(GameObject root, uint settlementId = 0)
        {
            if (root == null) return;
            for (int i = 0; i < root.transform.childCount; i++)
            {
                var child = root.transform.GetChild(i).gameObject;
                string n = child.name;
                bool isProp = n.Contains("Palm") || n.Contains("Marsh") || n.Contains("Reed") ||
                              n.Contains("Grass") || n.Contains("Crop") || n.Contains("Torch") ||
                              n.Contains("Brazier") || n.Contains("Banner") || n.Contains("Lantern") ||
                              n.Contains("Timber") || n.Contains("Stack") || n.Contains("Cart") ||
                              n.Contains("Ingot") || n.Contains("Slag");
                if (!isProp)
                {
                    WorldSpatialPhysics.FitBoxCollider(child, true, 0.72f, 1.5f);
                    if (settlementId > 0 && settlementId <= 4)
                    {
                        string categoryTag = ClassifyHeroBuildingCategory(n);
                        if (!string.IsNullOrEmpty(categoryTag))
                        {
                            var bIdent = child.GetComponent<WorldEntityIdentifier>() ?? child.AddComponent<WorldEntityIdentifier>();
                            uint bId = (settlementId * 100u) + (uint)(i + 1);
                            bIdent.Bind(SelectionEntityType.Building, bId, settlementId, categoryTag);
                        }
                    }
                }
            }
        }

        private static string ClassifyHeroBuildingCategory(string childName)
        {
            if (string.IsNullOrEmpty(childName)) return string.Empty;
            if (childName.Contains("Temple")) return "MonumentalPylonTemple";
            if (childName.Contains("Granary") || childName.Contains("Warehouse") || childName.Contains("Silo")) return "CylindricalGranarySilo";
            if (childName.Contains("Palace") || childName.Contains("Chancery") || childName.Contains("Archive")) return "AdministrativeArchivePalace";
            if (childName.Contains("Foundry") || childName.Contains("Smelter") || childName.Contains("MineShaft")) return "CrucibleSmeltingWorkshop";
            if (childName.Contains("Barracks") || childName.Contains("Garrison") || childName.Contains("Stables")) return "MilitaryBarracks";
            if (childName.Contains("Quay") || childName.Contains("Market") || childName.Contains("Exchange") || childName.Contains("Stall")) return "HarborWaterfrontQuay";
            return string.Empty;
        }

        private GameObject BuildSettlementRoot(SettlementSpatialLayout layout, VisualAssetCatalog catalog)
        {
            Vector2 settledPos = NileGeography.GetSettlementWorldPosition(layout.SettlementId);
            float cx = settledPos.x;
            float cz = settledPos.y;

            var root = new GameObject($"Settlement_{layout.SettlementId}_{layout.Name}");
            root.transform.SetParent(_container, false);
            root.transform.position = Vector3.zero;

            if (catalog == null) return root;

            if (layout.SettlementId == 2) return BuildPerRamsesDelta(root, cx, cz, catalog);
            if (layout.SettlementId == 3) return BuildByblosLevantPort(root, cx, cz, catalog);
            if (layout.SettlementId == 4) return BuildTimnaSinaiMines(root, cx, cz, catalog);

            return BuildThebesCapital(root, cx, cz, catalog);
        }

        private static GameObject BuildThebesCapital(GameObject root, float cx, float cz, VisualAssetCatalog catalog)
        {
            float riverX = NileGeography.GetRiverCenterX(cz);

            // 1. Sacred Pylon Temple overlooking the Nile
            NileGeography.SpawnGrounded(catalog.egyptianTemple, root.transform, "SacredTemple", cx + 6f, cz + 8f, -90f, 1.0f);

            // Sacred Colonnade Dromos leading from harbor toward temple pylon
            for (int i = 0; i < 3; i++)
            {
                float colX = cx - 8f - i * 5.2f;
                NileGeography.SpawnGrounded(catalog.pillarDecorated ?? catalog.column, root.transform, $"DromosL_{i}", colX, cz + 4.5f, 0f, 0.85f);
                NileGeography.SpawnGrounded(catalog.pillarDecorated ?? catalog.column, root.transform, $"DromosR_{i}", colX, cz + 11.5f, 180f, 0.85f);
            }

            NileGeography.SpawnGrounded(catalog.torchLit, root.transform, "TempleBrazierN", cx - 1f, cz + 4.5f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.torchLit, root.transform, "TempleBrazierS", cx - 1f, cz + 11.5f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.bannerYellow, root.transform, "TempleBanner", cx + 1f, cz + 3f, -90f, 1.0f);

            // 2. Governor Palace / Scribal Archive Court
            NileGeography.SpawnGrounded(catalog.pantheon, root.transform, "GovernorPalace", cx + 14f, cz - 14f, 180f, 1.0f);
            NileGeography.SpawnGrounded(catalog.stoneWell, root.transform, "CourtyardWell", cx + 3f, cz - 8f, 35f, 1.0f);
            NileGeography.SpawnGrounded(catalog.vase, root.transform, "CourtyardAmphoraA", cx + 6f, cz - 10f, 15f, 1.2f);
            NileGeography.SpawnGrounded(catalog.brassPot, root.transform, "CourtyardBrazier", cx + 8f, cz - 7f, 0f, 1.2f);
            NileGeography.SpawnGrounded(catalog.scroll, root.transform, "ArchiveScroll", cx + 10f, cz - 11f, 0f, 1.1f);

            // 3. Royal Granary Silos & State Storehouses
            NileGeography.SpawnGrounded(catalog.granarySilo, root.transform, "GranarySilo_A", cx + 22f, cz + 12f, 20f, 1.0f);
            NileGeography.SpawnGrounded(catalog.granarySilo, root.transform, "GranarySilo_B", cx + 27f, cz + 8f, -15f, 0.92f);
            NileGeography.SpawnGrounded(catalog.granaryHouse, root.transform, "GranaryStorehouse", cx + 21f, cz + 2f, -90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.granarySilo, root.transform, "GranarySilo_C", cx + 16f, cz + 15f, 45f, 0.88f);
            NileGeography.SpawnGrounded(catalog.sack, root.transform, "GrainSacksA", cx + 18f, cz + 5f, 40f, 1.0f);

            // 4. Riverfront Harbor Quay & Docks (snapped directly to Nile East Bank water edge)
            float dockX = riverX + NileGeography.GetRiverHalfWidth(cz) + 0.5f;
            NileGeography.SpawnAt(catalog.dockPlatform, root.transform, "HarborQuayMain", new Vector3(dockX, -0.05f, cz + 6f), -90f, 1.0f);
            NileGeography.SpawnAt(catalog.dockSmall, root.transform, "HarborQuaySouth", new Vector3(dockX, -0.05f, cz - 5f), -90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.cratesStacked, root.transform, "DockCargoA", dockX + 3.2f, cz + 4f, 25f, 1.0f);
            NileGeography.SpawnGrounded(catalog.barrel, root.transform, "DockBarrels", dockX + 3.8f, cz + 8f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.lantern, root.transform, "DockLantern", dockX + 2.5f, cz + 2f, 0f, 1.0f);

            // 5. Market Bazaar Quarter
            NileGeography.SpawnGrounded(catalog.buildingMarket, root.transform, "MarketHall", cx - 9f, cz - 14f, 0f, 0.95f);
            NileGeography.SpawnGrounded(catalog.stallRed, root.transform, "BazaarStall_Spices", cx - 4f, cz - 22f, 90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.stall, root.transform, "BazaarStall_Linen", cx - 10f, cz - 22f, 90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.stallGreen, root.transform, "BazaarStall_Produce", cx - 14f, cz - 18f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.cart, root.transform, "MerchantCart", cx - 2f, cz - 18f, 45f, 1.0f);
            NileGeography.SpawnGrounded(catalog.wickerBasket, root.transform, "MarketBaskets", cx - 6f, cz - 20f, 12f, 1.2f);

            // 6. Mudbrick Residential Neighborhoods & Courtyard Palms
            var homeCoords = new (float dx, float dz, float yaw, bool useB)[]
            {
                (-12f, 19f, 90f, false), (-4f, 22f, 180f, true), (4f, 23f, 90f, false),
                (11f, 28f, 0f, true), (-14f, 28f, -90f, false), (26f, -6f, -90f, true),
                (28f, -15f, 0f, false), (22f, -24f, 90f, true), (12f, -26f, 0f, false),
                (-15f, -3f, 90f, true), (-16f, -26f, -90f, false), (31f, 18f, 180f, false)
            };

            for (int h = 0; h < homeCoords.Length; h++)
            {
                var hc = homeCoords[h];
                GameObject homePrefab = hc.useB ? catalog.buildingHomeB : catalog.buildingHomeA;
                NileGeography.SpawnGrounded(homePrefab, root.transform, $"Home_{h}", cx + hc.dx, cz + hc.dz, hc.yaw, 1.0f);
                if (h % 2 == 0)
                {
                    NileGeography.SpawnGrounded(h % 4 == 0 ? catalog.palmBend : catalog.palmStraight,
                        root.transform, $"CourtyardPalm_{h}", cx + hc.dx + 4.5f, cz + hc.dz - 2.5f, h * 47f, 0.85f);
                }
            }

            // 7. Craftsmen Foundry & Garrison
            NileGeography.SpawnGrounded(catalog.buildingBlacksmith, root.transform, "BronzeFoundry", cx + 28f, cz - 24f, 180f, 0.95f);
            NileGeography.SpawnGrounded(catalog.buildingBarracks, root.transform, "MedjayBarracks", cx - 2f, cz + 32f, 90f, 0.95f);
            NileGeography.SpawnGrounded(catalog.weaponRack, root.transform, "BarracksRack", cx + 4f, cz + 30f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.tent, root.transform, "GuardTent", cx - 8f, cz + 34f, 30f, 1.0f);

            // 8. Modular Mudbrick/Sandstone City Walls & East Gatehouse
            float eastX = cx + 38f;
            float northZ = cz + 39f;
            float southZ = cz - 35f;

            NileGeography.SpawnGrounded(catalog.wallGate, root.transform, "EastGate", eastX, cz + 2f, 90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.wallStraight, root.transform, "WallE_N1", eastX, cz + 14f, 90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.wallStraight, root.transform, "WallE_N2", eastX, cz + 26f, 90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.wallStraight, root.transform, "WallE_S1", eastX, cz - 10f, 90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.wallStraight, root.transform, "WallE_S2", eastX, cz - 22f, 90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.wallCornerOutside, root.transform, "WallCornerNE", eastX, northZ, 90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.wallCornerOutside, root.transform, "WallCornerSE", eastX, southZ, 180f, 1.0f);
            for (int w = 0; w < 4; w++)
            {
                float wx = cx + 26f - w * 12f;
                NileGeography.SpawnGrounded(catalog.wallStraight, root.transform, $"WallN_{w}", wx, northZ, 0f, 1.0f);
                NileGeography.SpawnGrounded(catalog.wallStraight, root.transform, $"WallS_{w}", wx, southZ, 180f, 1.0f);
            }
            return root;
        }

        private static GameObject BuildPerRamsesDelta(GameObject root, float cx, float cz, VisualAssetCatalog catalog)
        {
            // Delta Royal Citadel, Chariot Garrison, Wetlands & Twin Nile War-Harbor
            float riverX = NileGeography.GetRiverCenterX(cz);
            float dockX = riverX + NileGeography.GetRiverHalfWidth(cz) + 0.5f;

            NileGeography.SpawnGrounded(catalog.pantheon, root.transform, "PiRamessesPalace", cx + 8f, cz + 6f, -90f, 1.15f);
            NileGeography.SpawnGrounded(catalog.pillarDecorated ?? catalog.column, root.transform, "PalaceColN", cx - 6f, cz + 2f, 0f, 0.9f);
            NileGeography.SpawnGrounded(catalog.pillarDecorated ?? catalog.column, root.transform, "PalaceColS", cx - 6f, cz + 10f, 180f, 0.9f);
            NileGeography.SpawnGrounded(catalog.bannerBlue, root.transform, "DeltaBannerN", cx - 2f, cz + 2f, -90f, 1.1f);
            NileGeography.SpawnGrounded(catalog.bannerBlue, root.transform, "DeltaBannerS", cx - 2f, cz + 10f, -90f, 1.1f);

            // Chariotry & Military Parade Grounds
            NileGeography.SpawnGrounded(catalog.buildingBarracks, root.transform, "DeltaGarrisonHall", cx + 20f, cz - 14f, 180f, 1.0f);
            NileGeography.SpawnGrounded(catalog.buildingArcheryRange ?? catalog.farmBarn, root.transform, "ChariotryStables", cx + 24f, cz + 18f, -90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.target, root.transform, "DrillTargetA", cx + 8f, cz - 20f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.target, root.transform, "DrillTargetB", cx + 12f, cz - 20f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.weaponRack, root.transform, "DeltaArmsRack", cx + 15f, cz - 16f, 90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.tent, root.transform, "GarrisonTentA", cx + 29f, cz - 6f, -45f, 1.05f);
            NileGeography.SpawnGrounded(catalog.tent, root.transform, "GarrisonTentB", cx + 31f, cz - 14f, 15f, 1.05f);
            NileGeography.SpawnGrounded(catalog.flagRed, root.transform, "WarStandard", cx + 14f, cz - 10f, 0f, 1.1f);

            // Delta Canal Crossing & Dual Harbor Docks
            NileGeography.SpawnAt(catalog.dockPlatform, root.transform, "DeltaNavalQuayN", new Vector3(dockX, -0.05f, cz + 8f), -90f, 1.05f);
            NileGeography.SpawnAt(catalog.dockPlatform ?? catalog.dockSmall, root.transform, "DeltaNavalQuayS", new Vector3(dockX, -0.05f, cz - 8f), -90f, 1.0f);
            NileGeography.SpawnAt(catalog.rowBoat ?? catalog.dockSmall, root.transform, "DeltaPatrolSkiff", new Vector3(dockX - 5.5f, 0.04f, cz - 1f), 15f, 1.0f);
            NileGeography.SpawnGrounded(catalog.lantern, root.transform, "DeltaQuayLantern", dockX + 2.2f, cz + 10f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.cratesStacked, root.transform, "DeltaStores", dockX + 3.5f, cz + 5f, 20f, 1.0f);
            NileGeography.SpawnGrounded(catalog.granarySilo, root.transform, "DeltaGranary", cx + 18f, cz + 25f, 0f, 0.95f);

            // Lush Delta Wetlands & Palm Villas
            var homes = new (float dx, float dz, float yaw)[] { (-4f, 20f, 90f), (6f, 22f, 180f), (16f, -26f, 0f), (26f, 6f, -90f), (-8f, -22f, 90f) };
            for (int i = 0; i < homes.Length; i++)
            {
                NileGeography.SpawnGrounded(i % 2 == 0 ? catalog.buildingHomeA : catalog.buildingHomeB,
                    root.transform, $"DeltaVilla_{i}", cx + homes[i].dx, cz + homes[i].dz, homes[i].yaw, 0.95f);
                NileGeography.SpawnGrounded(i % 2 == 0 ? catalog.palmBend : catalog.palmSimpleStraight,
                    root.transform, $"DeltaPalm_{i}", cx + homes[i].dx + 4.5f, cz + homes[i].dz + 3f, i * 65f, 0.9f);
            }
            for (int m = 0; m < 8; m++)
            {
                float mz = cz - 26f + m * 7.5f;
                NileGeography.SpawnAt(m % 2 == 0 ? (catalog.waterlilyB ?? catalog.waterlilyA) : (catalog.waterplantB ?? catalog.reedClump),
                    root.transform, $"DeltaMarsh_{m}", new Vector3(dockX - 4.5f - (m % 2) * 3f, 0.0f, mz), m * 40f, 1.15f);
            }
            return root;
        }

        private static GameObject BuildByblosLevantPort(GameObject root, float cx, float cz, VisualAssetCatalog catalog)
        {
            // Coastal Phoenician Cedar-Trade Port & Mediterranean Harbor Cove (sea lies west x < 328)
            float seaEdgeX = 327.5f;
            NileGeography.SpawnAt(catalog.dockPlatform, root.transform, "PhoenicianQuayNorth", new Vector3(seaEdgeX, 0.0f, cz + 8f), -90f, 1.1f);
            NileGeography.SpawnAt(catalog.dockPlatform ?? catalog.dockSmall, root.transform, "PhoenicianQuaySouth", new Vector3(seaEdgeX, 0.0f, cz - 8f), -90f, 1.05f);
            NileGeography.SpawnAt(catalog.seaTradeVessel ?? catalog.nileFelucca, root.transform, "CedarMerchantman", new Vector3(seaEdgeX - 11f, 0.05f, cz + 9f), 12f, 1.05f);
            NileGeography.SpawnAt(catalog.oaredGalley ?? catalog.riverBoat, root.transform, "ByblosWarGalley", new Vector3(seaEdgeX - 14f, 0.05f, cz - 9f), -15f, 1.0f);
            NileGeography.SpawnAt(catalog.rowBoat, root.transform, "HarborSkiff", new Vector3(seaEdgeX - 5.5f, 0.05f, cz), 45f, 0.95f);

            // Cedar Timber Yards, Warehouses & Phoenician Market Square
            NileGeography.SpawnGrounded(catalog.buildingMarket, root.transform, "PhoenicianExchange", cx - 4f, cz + 2f, -90f, 1.05f);
            NileGeography.SpawnGrounded(catalog.granaryHouse, root.transform, "CedarWarehouseN", cx + 6f, cz + 14f, 180f, 1.05f);
            NileGeography.SpawnGrounded(catalog.buildingBlacksmith, root.transform, "MaritimeFoundry", cx + 10f, cz - 14f, 0f, 0.95f);
            NileGeography.SpawnGrounded(catalog.stallRed, root.transform, "TyrianPurpleStall", cx - 12f, cz + 10f, 90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.stall, root.transform, "PapyrusExportStall", cx - 12f, cz - 10f, 90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.cart, root.transform, "CedarWagonA", cx - 10f, cz + 2f, 25f, 1.0f);
            NileGeography.SpawnGrounded(catalog.cart, root.transform, "CedarWagonB", cx - 6f, cz - 12f, 110f, 1.0f);

            // Stacked Lebanese Cedar Logs & Cargo Crates lining Harbor
            for (int t = 0; t < 5; t++)
            {
                NileGeography.SpawnGrounded(catalog.resourceLumber, root.transform, $"CedarStack_{t}", seaEdgeX + 4.5f + (t % 2) * 3.5f, cz - 14f + t * 6.5f, t * 25f, 1.15f);
                if (t % 2 == 0)
                {
                    NileGeography.SpawnGrounded(catalog.cratesStacked, root.transform, $"HarborCrates_{t}", seaEdgeX + 7.5f, cz - 8f + t * 7f, 15f, 1.0f);
                    NileGeography.SpawnGrounded(catalog.barrel, root.transform, $"OilAmphorae_{t}", seaEdgeX + 5.5f, cz - 10f + t * 7f, 0f, 1.0f);
                }
            }

            // Terraced Levantine Courtyard Houses & Stone Fences (Mount Lebanon backdrop)
            for (int h = 0; h < 6; h++)
            {
                float hx = cx + 14f + (h % 2) * 11f;
                float hz = cz - 20f + h * 8f;
                NileGeography.SpawnGrounded(h % 2 == 0 ? catalog.buildingHomeB : catalog.buildingHomeA, root.transform, $"LevantineHouse_{h}", hx, hz, -90f, 0.95f);
                NileGeography.SpawnGrounded(catalog.fenceStone, root.transform, $"TerraceWall_{h}", hx - 4f, hz, 90f, 0.9f);
            }
            for (int c = 0; c < 4; c++)
            {
                NileGeography.SpawnGrounded(c % 2 == 0 ? (catalog.hillSingleA ?? catalog.cliffBlock) : (catalog.hillSingleB ?? catalog.rockSingleA),
                    root.transform, $"LebanonHill_{c}", cx + 32f, cz - 24f + c * 16f, c * 50f, 1.4f);
                NileGeography.SpawnGrounded(catalog.grassLarge ?? catalog.palmStraight,
                    root.transform, $"LevantScrub_{c}", cx + 22f, cz - 18f + c * 12f, c * 80f, 1.1f);
            }
            return root;
        }

        private static GameObject BuildTimnaSinaiMines(GameObject root, float cx, float cz, VisualAssetCatalog catalog)
        {
            // Sinai Copper Mining Gorge, Smelting Furnaces, Ore Stockpiles & Desert Camp
            GameObject minePrefab = catalog.buildingMine ?? catalog.buildingBlacksmith;
            NileGeography.SpawnGrounded(minePrefab, root.transform, "TimnaMineShaft_North", cx + 10f, cz + 12f, 180f, 1.15f);
            NileGeography.SpawnGrounded(minePrefab, root.transform, "TimnaMineShaft_East", cx + 18f, cz - 8f, -90f, 1.1f);
            NileGeography.SpawnGrounded(catalog.buildingBlacksmith, root.transform, "CopperSmelter_A", cx - 4f, cz + 6f, 90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.buildingBlacksmith, root.transform, "CopperSmelter_B", cx - 2f, cz - 12f, 0f, 0.95f);

            // Extracted Ore Piles, Wheelbarrows & Water Skins
            for (int o = 0; o < 4; o++)
            {
                float ox = cx + 2f + (o % 2) * 8f;
                float oz = cz - 4f + o * 5f;
                NileGeography.SpawnGrounded(catalog.resourceStone, root.transform, $"CopperOrePile_{o}", ox, oz, o * 45f, 1.15f);
                NileGeography.SpawnGrounded(catalog.wheelbarrow, root.transform, $"MineBarrow_{o}", ox - 3.5f, oz + 2f, o * 70f, 1.0f);
            }
            NileGeography.SpawnGrounded(catalog.bucketWater, root.transform, "QuenchWaterA", cx - 6f, cz + 3f, 0f, 1.1f);
            NileGeography.SpawnGrounded(catalog.bucketWater, root.transform, "QuenchWaterB", cx - 5f, cz - 9f, 20f, 1.1f);

            // Miners' Desert Encampment Tents, Caravan Cart & Escort Guard Post
            for (int t = 0; t < 4; t++)
            {
                float tx = cx - 18f - (t % 2) * 8f;
                float tz = cz - 12f + t * 8f;
                NileGeography.SpawnGrounded(catalog.tent, root.transform, $"MinerTent_{t}", tx, tz, t * 55f, 1.05f);
            }
            NileGeography.SpawnGrounded(catalog.weaponRack, root.transform, "CaravanEscortArms", cx - 12f, cz - 16f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.flagRed, root.transform, "SinaiOutpostFlag", cx - 10f, cz - 14f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.cart, root.transform, "OreCaravanCart", cx - 14f, cz + 2f, 120f, 1.05f);
            NileGeography.SpawnGrounded(catalog.torchLit, root.transform, "CampBrazier", cx - 14f, cz - 6f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.brassPot, root.transform, "CampKettle", cx - 15f, cz - 8f, 0f, 1.2f);

            // Towering Sinai Sandstone Gorge Cliffs & Desert Boulders
            var crags = new (float dx, float dz, float scale)[]
            {
                (26f, 18f, 1.6f), (28f, -4f, 1.8f), (22f, -24f, 1.5f),
                (-6f, 26f, 1.4f), (-24f, 18f, 1.2f), (8f, -28f, 1.3f)
            };
            for (int c = 0; c < crags.Length; c++)
            {
                GameObject rock = c % 2 == 0 ? (catalog.cliffLarge ?? catalog.rockSandA) : (catalog.rockSandC ?? catalog.cliffBlock);
                NileGeography.SpawnGrounded(rock, root.transform, $"SinaiCrag_{c}", cx + crags[c].dx, cz + crags[c].dz, c * 62f, crags[c].scale);
            }
            return root;
        }

        private GameObject BuildFayumOasisLandmark(VisualAssetCatalog catalog)
        {
            // Fayum Oasis & Lake Moeris (-115, 420): Palms, waterlilies, lakeside agricultural estate, wooden bridge & boat
            Vector2 f = NileGeography.FayumCenter;
            var root = new GameObject("Landmark_Fayum_Oasis");
            root.transform.SetParent(_container, false);

            // Palms & shoreline greenery circling Lake Moeris
            for (int i = 0; i < 14; i++)
            {
                float a = (i / 14f) * Mathf.PI * 2f;
                float r = 27.5f + (i % 3) * 4.5f;
                float px = f.x + Mathf.Cos(a) * r;
                float pz = f.y + Mathf.Sin(a) * r;
                NileGeography.SpawnGrounded(i % 2 == 0 ? catalog.palmBend : catalog.palmStraight,
                    root.transform, $"FayumPalm_{i}", px, pz, a * Mathf.Rad2Deg, 0.92f + (i % 3) * 0.08f);
            }
            for (int r = 0; r < 10; r++)
            {
                float a = (r / 10f) * Mathf.PI * 2f + 0.2f;
                float rx = f.x + Mathf.Cos(a) * 21f;
                float rz = f.y + Mathf.Sin(a) * 21f;
                GameObject aquatic = (r % 3 == 0) ? (catalog.waterlilyB ?? catalog.waterlilyA) : (r % 2 == 0 ? catalog.waterplantA : catalog.reedClump);
                NileGeography.SpawnAt(aquatic, root.transform, $"FayumFlora_{r}", new Vector3(rx, 0.0f, rz), r * 36f, 1.1f);
            }

            // Lakeside Estate, Granary House, Wooden Pier Bridge & Skiff
            NileGeography.SpawnGrounded(catalog.granaryHouse, root.transform, "FayumEstateHouse", f.x + 34f, f.y + 8f, -90f, 0.95f);
            NileGeography.SpawnGrounded(catalog.granarySilo, root.transform, "FayumGranarySilo", f.x + 42f, f.y + 2f, 0f, 0.9f);
            NileGeography.SpawnGrounded(catalog.buildingHomeA, root.transform, "FayumOverseerHouse", f.x + 35f, f.y - 8f, 180f, 0.95f);
            NileGeography.SpawnAt(catalog.bridgeWood ?? catalog.dockSmall, root.transform, "FayumLakePier", new Vector3(f.x + 22f, 0.1f, f.y), -90f, 1.0f);
            NileGeography.SpawnAt(catalog.rowBoat, root.transform, "LakeMoerisSkiff", new Vector3(f.x + 6f, 0.04f, f.y - 4f), 30f, 1.0f);

            // Lush Oasis Grain & Orchard Rows
            for (int g = 0; g < 4; g++)
            {
                float gx = f.x - 32f - (g % 2) * 8f;
                float gz = f.y - 10f + (g / 2) * 12f;
                NileGeography.SpawnGrounded(catalog.cropSoilBed, root.transform, $"FayumBed_{g}", gx, gz, 0f, 1.0f);
                NileGeography.SpawnGrounded(g % 2 == 0 ? catalog.cropCornRipe : catalog.cropWheatRipe, root.transform, $"FayumCrop_{g}", gx, gz, 0f, 1.0f);
            }
            return root;
        }

        private GameObject BuildMemphisSaqqaraLandmark(VisualAssetCatalog catalog)
        {
            // Memphis Administrative Center (12, 485) + West Bank Saqqara Step Monument (-105, 490)
            var root = new GameObject("Landmark_Memphis_Saqqara");
            root.transform.SetParent(_container, false);
            Vector2 m = NileGeography.MemphisCenter;
            float riverX = NileGeography.GetRiverCenterX(m.y);
            float dockX = riverX + NileGeography.GetRiverHalfWidth(m.y) + 0.5f;

            // 1. East Bank Memphis Chancery & White Walls Plaza
            NileGeography.SpawnGrounded(catalog.pantheon, root.transform, "MemphisChancery", m.x + 6f, m.y + 4f, -90f, 1.05f);
            NileGeography.SpawnGrounded(catalog.granaryHouse, root.transform, "MemphisArchive", m.x + 18f, m.y - 10f, 180f, 1.0f);
            NileGeography.SpawnGrounded(catalog.buildingMarket, root.transform, "MemphisMarket", m.x - 10f, m.y - 12f, 0f, 0.9f);
            NileGeography.SpawnGrounded(catalog.stoneWell, root.transform, "MemphisCourtWell", m.x - 2f, m.y + 2f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.pillarDecorated ?? catalog.pillar, root.transform, "MemphisObeliskA", m.x - 6f, m.y + 7f, 0f, 0.9f);
            NileGeography.SpawnGrounded(catalog.pillarDecorated ?? catalog.pillar, root.transform, "MemphisObeliskB", m.x - 6f, m.y + 1f, 0f, 0.9f);
            NileGeography.SpawnAt(catalog.dockPlatform, root.transform, "MemphisHarborQuay", new Vector3(dockX, -0.05f, m.y), -90f, 1.0f);

            for (int i = 0; i < 4; i++)
            {
                NileGeography.SpawnGrounded(i % 2 == 0 ? catalog.buildingHomeA : catalog.buildingHomeB,
                    root.transform, $"MemphisHouse_{i}", m.x + 14f + (i % 2) * 10f, m.y + 14f + (i / 2) * 10f, 90f * i, 0.95f);
            }
            // Iconic "White Walls" perimeter gates
            NileGeography.SpawnGrounded(catalog.wallGate, root.transform, "MemphisWhiteGate", m.x + 28f, m.y, 90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.wallStraight, root.transform, "WhiteWallN", m.x + 28f, m.y + 12f, 90f, 1.0f);
            NileGeography.SpawnGrounded(catalog.wallStraight, root.transform, "WhiteWallS", m.x + 28f, m.y - 12f, 90f, 1.0f);

            // 2. West Bank Plateau: Saqqara Step Monument & Colonade
            Vector2 s = NileGeography.SaqqaraCenter;
            NileGeography.SpawnGrounded(catalog.egyptianTemple ?? catalog.pantheon, root.transform, "SaqqaraStepPyramid", s.x, s.y, -90f, 1.35f);
            NileGeography.SpawnGrounded(catalog.buildingStageB ?? catalog.granaryHouse, root.transform, "SaqqaraSouthMastaba", s.x - 14f, s.y - 12f, 90f, 0.95f);
            NileGeography.SpawnGrounded(catalog.granaryHouse ?? catalog.buildingStageA, root.transform, "SaqqaraNorthMastaba", s.x + 14f, s.y + 12f, -90f, 1.0f);
            for (int c = 0; c < 4; c++)
            {
                NileGeography.SpawnGrounded(catalog.column ?? catalog.pillar, root.transform, $"SaqqaraCol_{c}", s.x + 11f, s.y - 6f + c * 4f, 0f, 0.9f);
            }
            NileGeography.SpawnGrounded(catalog.torchLit, root.transform, "SaqqaraBrazierN", s.x + 13f, s.y + 5f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.torchLit, root.transform, "SaqqaraBrazierS", s.x + 13f, s.y - 5f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.rockSandA ?? catalog.rockSingleA, root.transform, "NecropolisRidge", s.x - 20f, s.y + 14f, 35f, 1.15f);
            return root;
        }

        private void EnsureContainer(Transform parentRoot)
        {
            if (_container == null)
            {
                var go = new GameObject("SettlementsContainer");
                if (parentRoot != null) go.transform.SetParent(parentRoot, false);
                else go.transform.SetParent(transform, false);
                _container = go.transform;
            }
        }

        public void Cleanup()
        {
            foreach (var kvp in _settlementRoots)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _settlementRoots.Clear();
            if (_container != null)
            {
                Destroy(_container.gameObject);
                _container = null;
            }
        }

        public void OnDestroy()
        {
            Cleanup();
        }
    }
}
