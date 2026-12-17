using System;
using System.Collections.Generic;
using Game.Gameplay.MerchantSlice;
using Game.Presentation.UnityRuntime;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Game.MerchantSlice
{
    public sealed class MerchantStationInteractable : MonoBehaviour, IMerchantInteractable
    {
        public string StationTitle;
        public string PromptLabel;
        public float Radius = 4.5f;
        public Func<MerchantPlayerController, TransportMode, bool> CanInteractCheck;
        public Action OnInteractCallback;

        public Vector3 WorldPosition => transform.position;
        public float InteractRadius => Radius;

        public bool CanInteract(MerchantPlayerController player, TransportMode activeMode)
        {
            if (activeMode != TransportMode.OnFoot) return false;
            return CanInteractCheck == null || CanInteractCheck(player, activeMode);
        }

        public string GetPrompt(MerchantPlayerController player, TransportMode activeMode)
        {
            return PromptLabel;
        }

        public void Interact()
        {
            OnInteractCallback?.Invoke();
        }
    }

    public sealed class MerchantWorldArtifacts
    {
        public MerchantPlayerController Player;
        public MerchantCartController Cart;
        public MerchantBoatController Boat;
        public MerchantStationInteractable ThebesMerchant;
        public MerchantStationInteractable HarborTransfer;
        public MerchantStationInteractable MemphisUnload;
        public MerchantStationInteractable MemphisBuyer;
        public MerchantDockArrivalZone MemphisArrivalZone;
        public Transform ObjectiveBeacon;
    }

    public static class MerchantWorldBuilder
    {
        public const float WaterSurfaceY = 0.0f;
        public const float BankElevationY = 1.6f;

        public static readonly Vector3 PlayerSpawnPos = new Vector3(-18f, 1.75f, 14f);
        public static readonly Vector3 ThebesMerchantPos = new Vector3(-12f, 1.6f, 22f);
        public static readonly Vector3 CartSpawnPos = new Vector3(-3f, 1.68f, 28f);
        public static readonly Vector3 ThebesHarborCenter = new Vector3(33f, 1.6f, 118f);
        public static readonly Vector3 ThebesHarborTransferPos = new Vector3(35f, 1.6f, 118f);
        public static readonly Vector3 ThebesPierStandPos = new Vector3(39f, 1.65f, 120f);
        public static readonly Vector3 ThebesBoatDockPos = new Vector3(48.5f, 0.0f, 120f);

        public static readonly Vector3 MemphisBoatDockPos = new Vector3(48.5f, 0.0f, 265f);
        public static readonly Vector3 MemphisPierStandPos = new Vector3(39f, 1.65f, 265f);
        public static readonly Vector3 MemphisUnloadPos = new Vector3(35f, 1.6f, 265f);
        public static readonly Vector3 MemphisBuyerPos = new Vector3(8f, 1.6f, 272f);

        public static float SampleGroundHeight(float x, float z)
        {
            // East bank cliffs across the Nile
            if (x >= 100f)
            {
                float tEast = Mathf.Clamp01((x - 100f) / 14f);
                float dune = Mathf.Sin(z * 0.05f) * 1.4f + Mathf.Cos(x * 0.07f) * 0.8f;
                return Mathf.Lerp(-2.6f, 5.2f + dune, Mathf.SmoothStep(0f, 1f, tEast));
            }

            // Navigable Nile river channel
            if (x >= 40f && x < 100f)
            {
                return -2.6f;
            }

            // West bank slope rising to flat settlement plateau (x <= 34)
            float basePlateau = BankElevationY;
            if (x > 34f)
            {
                float tShore = Mathf.Clamp01((x - 34f) / 6f);
                return Mathf.Lerp(basePlateau, -2.6f, Mathf.SmoothStep(0f, 1f, tShore));
            }

            // Outer desert dunes west & far north/south (keeps core settlement & road flat for clean driving)
            float westRise = 0f;
            if (x < -42f)
            {
                float d = (-42f - x) / 28f;
                westRise = d * d * 7.5f + Mathf.Sin(z * 0.06f) * 0.9f;
            }
            float nsRise = 0f;
            if (z < -12f) nsRise = ((-12f - z) / 24f) * 4.5f;
            if (z > 308f) nsRise = ((z - 308f) / 24f) * 4.5f;

            return basePlateau + westRise + nsRise;
        }

        public static bool IsDeepWater(float x, float z)
        {
            return x >= 39.2f && x <= 100f;
        }

        public static Vector3 ClampFootPosition(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, -52f, 44.5f);
            p.z = Mathf.Clamp(p.z, -16f, 304f);
            return p;
        }

        public static Vector3 ClampCartPosition(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, -46f, 37.5f);
            p.z = Mathf.Clamp(p.z, -10f, 296f);
            return p;
        }

        public static Vector3 ClampBoatToChannel(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, 48.0f, 94.0f);
            p.z = Mathf.Clamp(p.z, 18.0f, 304f);
            return p;
        }

        public static MerchantWorldArtifacts BuildWorld(Transform root, MerchantThirdPersonCamera cameraController)
        {
            var catalog = VisualAssetCatalog.Instance;
            SetupLightingAndEnvironment(root);

            var terrainGo = CreateTerrainMesh(root, catalog);
            CreateWaterSurface(root, catalog);

            // Build Thebes (South Settlement)
            BuildThebesSettlement(root, catalog);

            // Build Stone Road connecting Thebes Market -> Thebes Harbor
            BuildTradeRoad(root, catalog);

            // Build Thebes Harbor Pier & Memphis Pier
            BuildPier(root, catalog, "ThebesHarborPier", new Vector3(36f, 1.50f, 120f), new Vector3(14f, 0.45f, 8.5f));
            BuildPier(root, catalog, "MemphisHarborPier", new Vector3(36f, 1.50f, 265f), new Vector3(14f, 0.45f, 8.5f));

            // Build Memphis (Northern Destination)
            BuildMemphisSettlement(root, catalog);

            // Decorative river vegetation & east bank desert cliffs
            BuildRiverAndLandscapeDetails(root, catalog);

            // Spawn Player
            var player = SpawnPlayer(root, catalog, cameraController);

            // Spawn Ox-Cart
            var cart = SpawnOxCart(root, catalog);

            // Spawn Nile Boat
            var boat = SpawnCargoBoat(root, catalog);

            // Spawn Forgiving Memphis Harbor Arrival Trigger Zone
            var memphisZoneGo = new GameObject("MemphisArrivalZone");
            memphisZoneGo.transform.SetParent(root, false);
            memphisZoneGo.transform.position = new Vector3(
                MerchantDockArrivalEvaluator.MemphisZoneCenterX,
                WaterSurfaceY + 0.1f,
                MerchantDockArrivalEvaluator.MemphisZoneCenterZ);
            var memphisZone = memphisZoneGo.AddComponent<MerchantDockArrivalZone>();
            memphisZone.Initialize(boat, catalog != null ? catalog.sandstoneMaterial : null);
            boat.AttachArrivalZone(memphisZone);

            // Spawn Interactable NPCs & Dock Transfer Stations
            var thebesMerchant = SpawnNpcStation(root, catalog != null ? catalog.citizenMaleWorker : null,
                "ThebesMerchantNPC", ThebesMerchantPos, 210f,
                "Thebes Grain & Timber Merchant", "[E] Speak to Thebes Merchant", new Color(0.86f, 0.65f, 0.22f));

            var harborTransfer = SpawnCargoStation(root, catalog, "HarborTransferStation",
                ThebesHarborTransferPos, "[E] Transfer Cargo (Cart <-> Boat)", new Color(0.24f, 0.72f, 0.78f));

            var memphisUnload = SpawnCargoStation(root, catalog, "MemphisUnloadStation",
                MemphisUnloadPos, "[E] Unload Boat Cargo to Pier", new Color(0.24f, 0.72f, 0.78f));

            var memphisBuyer = SpawnNpcStation(root, catalog != null ? catalog.citizenFemaleDress : null,
                "MemphisBuyerNPC", MemphisBuyerPos, 90f,
                "Memphis Market Buyer", "[E] Sell Cargo to Memphis Buyer", new Color(0.92f, 0.76f, 0.24f));

            // Floating Mission Waypoint Beacon
            var beacon = CreateObjectiveBeacon(root);

            player.RegisterInteractable(thebesMerchant);
            player.RegisterInteractable(cart);
            player.RegisterInteractable(harborTransfer);
            player.RegisterInteractable(boat);
            player.RegisterInteractable(memphisUnload);
            player.RegisterInteractable(memphisBuyer);

            return new MerchantWorldArtifacts
            {
                Player = player,
                Cart = cart,
                Boat = boat,
                ThebesMerchant = thebesMerchant,
                HarborTransfer = harborTransfer,
                MemphisUnload = memphisUnload,
                MemphisBuyer = memphisBuyer,
                MemphisArrivalZone = memphisZone,
                ObjectiveBeacon = beacon
            };
        }

        private static void SetupLightingAndEnvironment(Transform root)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.89f, 0.80f, 0.66f, 1f);
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 360f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.86f, 0.83f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.74f, 0.65f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.34f, 0.24f);

            Light sun = Object.FindObjectOfType<Light>();
            if (sun == null)
            {
                var lightGo = new GameObject("NileSunlight");
                lightGo.transform.SetParent(root, false);
                sun = lightGo.AddComponent<Light>();
            }
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.94f, 0.82f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(46f, -35f, 0f);
        }

        private static GameObject CreateTerrainMesh(Transform root, VisualAssetCatalog catalog)
        {
            const int nx = 64;
            const int nz = 96;
            const float minX = -70f, maxX = 126f;
            const float minZ = -32f, maxZ = 336f;

            var mesh = new Mesh { name = "NileMerchantTerrainMesh" };
            var verts = new Vector3[(nx + 1) * (nz + 1)];
            var uvs = new Vector2[verts.Length];
            var colors = new Color[verts.Length];

            Color desertSand = new Color(0.84f, 0.73f, 0.52f);
            Color siltGreen = new Color(0.56f, 0.54f, 0.34f);
            Color cliffRock = new Color(0.62f, 0.50f, 0.36f);
            Color riverbed = new Color(0.28f, 0.34f, 0.28f);

            int idx = 0;
            for (int iz = 0; iz <= nz; iz++)
            {
                float tz = iz / (float)nz;
                float z = Mathf.Lerp(minZ, maxZ, tz);
                for (int ix = 0; ix <= nx; ix++)
                {
                    float tx = ix / (float)nx;
                    float x = Mathf.Lerp(minX, maxX, tx);
                    float y = SampleGroundHeight(x, z);
                    verts[idx] = new Vector3(x, y, z);
                    uvs[idx] = new Vector2(x * 0.08f, z * 0.08f);

                    Color c = desertSand;
                    if (y < WaterSurfaceY - 0.1f) c = riverbed;
                    else if (x >= 24f && x < 40f) c = siltGreen;
                    else if (x >= 100f) c = cliffRock;
                    colors[idx] = c;
                    idx++;
                }
            }

            var tris = new int[nx * nz * 6];
            int ti = 0;
            for (int iz = 0; iz < nz; iz++)
            {
                for (int ix = 0; ix < nx; ix++)
                {
                    int v00 = iz * (nx + 1) + ix;
                    int v10 = v00 + 1;
                    int v01 = v00 + (nx + 1);
                    int v11 = v01 + 1;
                    tris[ti++] = v00; tris[ti++] = v01; tris[ti++] = v10;
                    tris[ti++] = v10; tris[ti++] = v01; tris[ti++] = v11;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("EgyptianTerrain");
            go.transform.SetParent(root, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (catalog != null && catalog.sandDiffuse != null)
            {
                var mat = CreateUrpLitMaterial(new Color(0.86f, 0.76f, 0.56f), catalog.sandDiffuse, 0.12f);
                mr.sharedMaterial = mat;
            }
            else if (catalog != null && catalog.sandstoneMaterial != null)
            {
                mr.sharedMaterial = catalog.sandstoneMaterial;
            }
            else
            {
                mr.sharedMaterial = CreateUrpLitMaterial(desertSand, null, 0.1f);
            }

            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            return go;
        }

        private static void CreateWaterSurface(Transform root, VisualAssetCatalog catalog)
        {
            var water = GameObject.CreatePrimitive(PrimitiveType.Quad);
            water.name = "NileWaterSurface";
            water.transform.SetParent(root, false);
            water.transform.position = new Vector3(70f, WaterSurfaceY, 152f);
            water.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            water.transform.localScale = new Vector3(68f, 380f, 1f);
            Object.Destroy(water.GetComponent<Collider>());

            var mr = water.GetComponent<MeshRenderer>();
            if (catalog != null && catalog.nileWaterMaterial != null)
            {
                mr.sharedMaterial = catalog.nileWaterMaterial;
            }
            else
            {
                mr.sharedMaterial = CreateUrpLitMaterial(new Color(0.11f, 0.42f, 0.52f, 0.92f), null, 0.75f);
            }
        }

        private static void BuildThebesSettlement(Transform root, VisualAssetCatalog catalog)
        {
            var group = new GameObject("ThebesSettlement").transform;
            group.SetParent(root, false);

            // Ground stone plaza at market
            SpawnGroundPad(group, "ThebesMarketPlaza", new Vector3(-14f, 1.61f, 18f), new Vector3(24f, 0.1f, 22f), catalog?.roadStoneMaterial, new Color(0.76f, 0.67f, 0.50f));

            // Key landmarks & buildings with real BoxColliders
            PlaceBuilding(group, catalog?.egyptianTemple, "ThebesTemple", new Vector3(-34f, BankElevationY, 34f), 28f, 2.1f, new Color(0.84f, 0.72f, 0.48f), new Vector3(9f, 7f, 9f));
            PlaceBuilding(group, catalog?.buildingMarket, "ThebesMarketHall", new Vector3(-18f, BankElevationY, 30f), 175f, 1.7f, new Color(0.78f, 0.63f, 0.42f), new Vector3(6f, 4f, 6f));
            PlaceBuilding(group, catalog?.granarySilo, "ThebesGranarySilo", new Vector3(-28f, BankElevationY, 10f), 20f, 1.8f, new Color(0.80f, 0.69f, 0.49f), new Vector3(4.5f, 5f, 4.5f));
            PlaceBuilding(group, catalog?.granaryHouse, "ThebesWarehouse", new Vector3(-4f, BankElevationY, 10f), -25f, 1.6f, new Color(0.75f, 0.60f, 0.42f), new Vector3(5f, 4f, 5f));

            PlaceBuilding(group, catalog?.buildingHomeA, "ThebesHome1", new Vector3(-34f, BankElevationY, -2f), 12f, 1.5f, new Color(0.78f, 0.66f, 0.48f), new Vector3(4f, 3.5f, 4f));
            PlaceBuilding(group, catalog?.buildingHomeB, "ThebesHome2", new Vector3(-22f, BankElevationY, -4f), 85f, 1.5f, new Color(0.76f, 0.62f, 0.44f), new Vector3(4f, 3.5f, 4f));
            PlaceBuilding(group, catalog?.buildingHomeA, "ThebesHome3", new Vector3(-2f, BankElevationY, 44f), 190f, 1.5f, new Color(0.78f, 0.65f, 0.47f), new Vector3(4f, 3.5f, 4f));

            PlaceBuilding(group, catalog?.stallRed, "ThebesStallGrain", new Vector3(-11f, BankElevationY, 22f), 195f, 1.35f, new Color(0.75f, 0.28f, 0.22f), new Vector3(2.5f, 2.5f, 2.5f));
            PlaceBuilding(group, catalog?.stallGreen, "ThebesStallTimber", new Vector3(-16f, BankElevationY, 24f), 165f, 1.35f, new Color(0.25f, 0.56f, 0.30f), new Vector3(2.5f, 2.5f, 2.5f));
            PlaceBuilding(group, catalog?.stoneWell, "ThebesWell", new Vector3(-16f, BankElevationY, 8f), 0f, 1.4f, new Color(0.68f, 0.64f, 0.56f), new Vector3(2f, 2f, 2f));

            // City gateway facing harbor road
            PlaceBuilding(group, catalog?.wallGate, "ThebesEastGate", new Vector3(8f, BankElevationY, 34f), 65f, 1.5f, new Color(0.82f, 0.72f, 0.52f), new Vector3(4f, 4f, 2f), addCollider: false);
            PlaceBuilding(group, catalog?.bannerYellow, "ThebesBanner1", new Vector3(-8f, BankElevationY, 24f), 0f, 1.5f, new Color(0.92f, 0.76f, 0.18f), new Vector3(0.5f, 3f, 0.5f), addCollider: false);
            PlaceBuilding(group, catalog?.bannerYellow, "ThebesBanner2", new Vector3(11f, BankElevationY, 38f), 0f, 1.5f, new Color(0.92f, 0.76f, 0.18f), new Vector3(0.5f, 3f, 0.5f), addCollider: false);

            // Wheat plots outside Thebes for authentic agriculture vibe
            for (int i = 0; i < 6; i++)
            {
                PlaceBuilding(group, catalog?.cropWheatRipe, $"ThebesWheatPlot_{i}", new Vector3(6f + (i % 3) * 5.2f, BankElevationY, -2f + (i / 3) * 5.2f), 0f, 1.7f, new Color(0.82f, 0.72f, 0.28f), new Vector3(3f, 1f, 3f), addCollider: false);
            }
        }

        private static void BuildTradeRoad(Transform root, VisualAssetCatalog catalog)
        {
            var roadGroup = new GameObject("NileTradeRoad").transform;
            roadGroup.SetParent(root, false);

            Vector3 p0 = new Vector3(-4f, 1.62f, 28f);
            Vector3 p1 = new Vector3(16f, 1.62f, 68f);
            Vector3 p2 = new Vector3(31f, 1.62f, 118f);

            BuildRoadSegment(roadGroup, "RoadSeg1", p0, p1, 6.2f, catalog);
            BuildRoadSegment(roadGroup, "RoadSeg2", p1, p2, 6.2f, catalog);

            // Waypoint road torches & palms for clear navigation
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 7f;
                Vector3 rp = i <= 3 ? Vector3.Lerp(p0, p1, i / 3.5f) : Vector3.Lerp(p1, p2, (i - 3) / 4f);
                PlaceBuilding(roadGroup, catalog?.torchLit, $"RoadTorch_{i}", rp + new Vector3(-4.2f, 0f, 0f), 0f, 1.3f, new Color(0.95f, 0.55f, 0.15f), new Vector3(0.4f, 2f, 0.4f), addCollider: false);
                PlaceBuilding(roadGroup, catalog?.palmStraight, $"RoadPalm_{i}", rp + new Vector3(4.6f, 0f, 1.5f), i * 47f, 1.5f, new Color(0.28f, 0.55f, 0.22f), new Vector3(1.2f, 5f, 1.2f), addCollider: false);
            }

            // Harbor Warehouse + Crates
            SpawnGroundPad(roadGroup, "ThebesHarborPad", new Vector3(31f, 1.61f, 118f), new Vector3(16f, 0.12f, 18f), catalog?.roadStoneMaterial, new Color(0.70f, 0.63f, 0.50f));
            PlaceBuilding(roadGroup, catalog?.cratesStacked, "HarborCrates1", new Vector3(26f, BankElevationY, 111f), 15f, 1.6f, new Color(0.60f, 0.42f, 0.24f), new Vector3(2.4f, 1.8f, 2.4f));
            PlaceBuilding(roadGroup, catalog?.pillarDecorated, "HarborObelisk", new Vector3(26f, BankElevationY, 125f), 0f, 1.8f, new Color(0.84f, 0.72f, 0.48f), new Vector3(1.6f, 5f, 1.6f));
        }

        private static void BuildRoadSegment(Transform parent, string name, Vector3 a, Vector3 b, float width, VisualAssetCatalog catalog)
        {
            Vector3 mid = (a + b) * 0.5f;
            float len = Vector3.Distance(a, b) + 2f;
            float angle = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
            var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seg.name = name;
            seg.transform.SetParent(parent, false);
            seg.transform.position = mid;
            seg.transform.rotation = Quaternion.Euler(0f, angle, 0f);
            seg.transform.localScale = new Vector3(width, 0.08f, len);
            Object.Destroy(seg.GetComponent<Collider>());
            var mr = seg.GetComponent<MeshRenderer>();
            if (catalog != null && catalog.roadStoneMaterial != null) mr.sharedMaterial = catalog.roadStoneMaterial;
            else mr.sharedMaterial = CreateUrpLitMaterial(new Color(0.68f, 0.60f, 0.46f), null, 0.1f);
        }

        private static void BuildPier(Transform root, VisualAssetCatalog catalog, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = center;

            var visual = catalog != null && catalog.dockPlatform != null ? Object.Instantiate(catalog.dockPlatform, go.transform) : null;
            if (visual != null)
            {
                foreach (var c in visual.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
                visual.transform.localPosition = new Vector3(0f, -0.35f, 0f);
                visual.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                visual.transform.localScale = new Vector3(2.8f, 1.8f, 3.2f);
            }
            else
            {
                var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
                deck.transform.SetParent(go.transform, false);
                deck.transform.localScale = size;
                Object.Destroy(deck.GetComponent<Collider>());
                deck.GetComponent<Renderer>().sharedMaterial = CreateUrpLitMaterial(new Color(0.52f, 0.36f, 0.20f), null, 0.2f);
            }

            // Solid deck BoxCollider so player walks out cleanly to the boat
            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = size;
        }

        private static void BuildMemphisSettlement(Transform root, VisualAssetCatalog catalog)
        {
            var group = new GameObject("MemphisSettlement").transform;
            group.SetParent(root, false);

            SpawnGroundPad(group, "MemphisMarketPlaza", new Vector3(14f, 1.61f, 270f), new Vector3(36f, 0.12f, 30f), catalog?.roadStoneMaterial, new Color(0.76f, 0.67f, 0.50f));

            PlaceBuilding(group, catalog?.pantheon, "MemphisGrandTemple", new Vector3(-6f, BankElevationY, 286f), 155f, 2.2f, new Color(0.86f, 0.74f, 0.52f), new Vector3(10f, 8f, 10f));
            PlaceBuilding(group, catalog?.buildingMarket, "MemphisTradingMarket", new Vector3(10f, BankElevationY, 282f), 180f, 1.8f, new Color(0.80f, 0.66f, 0.44f), new Vector3(6f, 4f, 6f));
            PlaceBuilding(group, catalog?.granarySilo, "MemphisGranary1", new Vector3(24f, BankElevationY, 284f), 200f, 1.8f, new Color(0.82f, 0.70f, 0.50f), new Vector3(4.5f, 5f, 4.5f));
            PlaceBuilding(group, catalog?.granaryHouse, "MemphisDepot", new Vector3(22f, BankElevationY, 254f), 30f, 1.6f, new Color(0.76f, 0.62f, 0.44f), new Vector3(5f, 4f, 5f));
            PlaceBuilding(group, catalog?.stall, "MemphisBuyerStall", new Vector3(8f, BankElevationY, 274f), 180f, 1.35f, new Color(0.24f, 0.52f, 0.76f), new Vector3(2.5f, 2.5f, 2.5f));
            PlaceBuilding(group, catalog?.bannerBlue, "MemphisBanner1", new Vector3(29f, BankElevationY, 260f), 0f, 1.8f, new Color(0.22f, 0.48f, 0.85f), new Vector3(0.5f, 3.5f, 0.5f), addCollider: false);
            PlaceBuilding(group, catalog?.bannerBlue, "MemphisBanner2", new Vector3(29f, BankElevationY, 271f), 0f, 1.8f, new Color(0.22f, 0.48f, 0.85f), new Vector3(0.5f, 3.5f, 0.5f), addCollider: false);
            PlaceBuilding(group, catalog?.cratesStacked, "MemphisDockCrates", new Vector3(29f, BankElevationY, 256f), 40f, 1.5f, new Color(0.60f, 0.42f, 0.24f), new Vector3(2.4f, 1.8f, 2.4f));
        }

        private static void BuildRiverAndLandscapeDetails(Transform root, VisualAssetCatalog catalog)
        {
            var env = new GameObject("NileEnvironmentDetails").transform;
            env.SetParent(root, false);

            // Reeds & water plants along river margins
            for (int i = 0; i < 14; i++)
            {
                float z = 12f + i * 21f;
                if (Mathf.Abs(z - 120f) > 12f && Mathf.Abs(z - 265f) > 12f)
                {
                    PlaceBuilding(env, catalog?.reedClump, $"WestReed_{i}", new Vector3(38.8f, WaterSurfaceY + 0.1f, z), i * 33f, 1.4f, new Color(0.32f, 0.55f, 0.25f), Vector3.one, addCollider: false);
                }
                PlaceBuilding(env, catalog?.waterlilyA, $"EastLily_{i}", new Vector3(95f + (i % 3) * 1.4f, WaterSurfaceY + 0.05f, z + 6f), i * 51f, 1.4f, new Color(0.34f, 0.62f, 0.30f), Vector3.one, addCollider: false);
                PlaceBuilding(env, catalog?.palmBend, $"EastPalm_{i}", new Vector3(101.5f, 1.8f, z), i * 71f, 1.6f, new Color(0.28f, 0.52f, 0.22f), Vector3.one, addCollider: false);
            }

            // Channel guide buoys / river rocks markers between Thebes & Memphis
            for (int i = 0; i < 5; i++)
            {
                float z = 148f + i * 23f;
                PlaceBuilding(env, catalog?.rockSandA, $"ChannelMarkerRock_{i}", new Vector3(42.5f, WaterSurfaceY + 0.15f, z), i * 60f, 1.4f, new Color(0.68f, 0.58f, 0.42f), Vector3.one, addCollider: false);
            }

            // Cliffs & dunes framing west & east sides
            for (int i = 0; i < 7; i++)
            {
                float z = 10f + i * 44f;
                PlaceBuilding(env, catalog?.cliffLarge, $"EastCliff_{i}", new Vector3(114f, 4.5f, z), 90f, 2.8f, new Color(0.68f, 0.55f, 0.38f), Vector3.one, addCollider: false);
                PlaceBuilding(env, catalog?.rockSandB, $"WestDuneRock_{i}", new Vector3(-48f, 2.5f, z + 15f), i * 45f, 2.2f, new Color(0.76f, 0.63f, 0.44f), Vector3.one, addCollider: false);
            }
        }

        private static MerchantPlayerController SpawnPlayer(Transform root, VisualAssetCatalog catalog, MerchantThirdPersonCamera cameraController)
        {
            var go = new GameObject("MerchantPlayer");
            go.transform.SetParent(root, false);
            go.transform.position = PlayerSpawnPos;
            go.transform.rotation = Quaternion.Euler(0f, 42f, 0f);

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            GameObject visual;
            if (catalog != null && catalog.citizenMaleLinen != null)
            {
                visual = Object.Instantiate(catalog.citizenMaleLinen, go.transform);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one * 1.15f;
                foreach (var col in visual.GetComponentsInChildren<Collider>(true)) Object.Destroy(col);
                var seatedAnimCtrl = Resources.Load<RuntimeAnimatorController>("MerchantPlayerAnimator");
                var playerAnim = visual.GetComponentInChildren<Animator>();
                if (playerAnim != null && seatedAnimCtrl != null)
                {
                    playerAnim.runtimeAnimatorController = seatedAnimCtrl;
                }
            }
            else
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                visual.transform.SetParent(go.transform, false);
                visual.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                Object.Destroy(visual.GetComponent<Collider>());
                visual.GetComponent<Renderer>().sharedMaterial = CreateUrpLitMaterial(new Color(0.92f, 0.88f, 0.78f), null, 0.2f);
            }

            var ctrl = go.AddComponent<MerchantPlayerController>();
            ctrl.Initialize(visual, cc, cameraController, root);
            return ctrl;
        }

        private static MerchantCartController SpawnOxCart(Transform root, VisualAssetCatalog catalog)
        {
            var go = new GameObject("MerchantOxCart");
            go.transform.SetParent(root, false);
            go.transform.position = CartSpawnPos;
            go.transform.rotation = Quaternion.Euler(0f, 65f, 0f);

            var cc = go.AddComponent<CharacterController>();
            cc.radius = 1.35f;
            cc.height = 2.0f;
            cc.center = new Vector3(0f, 1.0f, 0f);
            cc.stepOffset = 0.55f;
            cc.slopeLimit = 45f;

            // Cart body at rear
            var cartRoot = new GameObject("CartBody");
            cartRoot.transform.SetParent(go.transform, false);
            cartRoot.transform.localPosition = new Vector3(0f, 0f, -0.7f);
            if (catalog != null && catalog.cart != null)
            {
                var cGo = Object.Instantiate(catalog.cart, cartRoot.transform);
                foreach (var c in cGo.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
                cGo.transform.localPosition = Vector3.zero;
                cGo.transform.localRotation = Quaternion.identity;
                cGo.transform.localScale = Vector3.one * 2.1f;
            }
            else
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.transform.SetParent(cartRoot.transform, false);
                box.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                box.transform.localScale = new Vector3(1.6f, 0.7f, 2.2f);
                Object.Destroy(box.GetComponent<Collider>());
                box.GetComponent<Renderer>().sharedMaterial = CreateUrpLitMaterial(new Color(0.55f, 0.36f, 0.18f), null, 0.2f);
            }

            // Wooden harness shafts connecting cart to Ox
            BuildShaft(go.transform, new Vector3(-0.42f, 0.68f, 0.9f));
            BuildShaft(go.transform, new Vector3(0.42f, 0.68f, 0.9f));

            // Ox pulling in front
            Animator oxAnim = null;
            var oxRoot = new GameObject("PullingOx");
            oxRoot.transform.SetParent(go.transform, false);
            oxRoot.transform.localPosition = new Vector3(0f, 0f, 2.15f);
            if (catalog != null && catalog.animalOx != null)
            {
                var oxGo = Object.Instantiate(catalog.animalOx, oxRoot.transform);
                foreach (var c in oxGo.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
                oxGo.transform.localPosition = Vector3.zero;
                oxGo.transform.localRotation = Quaternion.identity;
                oxGo.transform.localScale = Vector3.one * 1.15f;
                oxAnim = oxGo.GetComponentInChildren<Animator>();
            }
            else
            {
                var oxBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
                oxBox.transform.SetParent(oxRoot.transform, false);
                oxBox.transform.localPosition = new Vector3(0f, 0.75f, 0f);
                oxBox.transform.localScale = new Vector3(0.95f, 1.1f, 1.9f);
                Object.Destroy(oxBox.GetComponent<Collider>());
                oxBox.GetComponent<Renderer>().sharedMaterial = CreateUrpLitMaterial(new Color(0.42f, 0.28f, 0.18f), null, 0.2f);
            }

            // Visible wooden driver seat bench & footboard positioned ahead of cargo bed
            BuildCartSeatGeometry(go.transform, new Color(0.46f, 0.30f, 0.16f));

            var driverSeat = new GameObject("DriverSeat").transform;
            driverSeat.SetParent(go.transform, false);
            driverSeat.localPosition = new Vector3(0f, 0.44f, 0.44f);
            driverSeat.localRotation = Quaternion.identity;

            var dismountPoint = new GameObject("DismountPoint").transform;
            dismountPoint.SetParent(go.transform, false);
            dismountPoint.localPosition = new Vector3(-2.3f, 0.2f, 0f);

            var cargoBed = new GameObject("CartCargoBed").transform;
            cargoBed.SetParent(go.transform, false);
            cargoBed.localPosition = new Vector3(0f, 0.58f, -0.95f);

            var ctrl = go.AddComponent<MerchantCartController>();
            ctrl.Initialize(
                cc,
                oxAnim,
                driverSeat,
                dismountPoint,
                cargoBed,
                catalog != null ? catalog.sack : null,
                catalog != null ? catalog.resourceLumber : null,
                catalog != null ? catalog.crateWood : null);
            return ctrl;
        }

        private static void BuildShaft(Transform parent, Vector3 localPos)
        {
            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shaft.name = "YokeShaft";
            shaft.transform.SetParent(parent, false);
            shaft.transform.localPosition = localPos;
            shaft.transform.localScale = new Vector3(0.08f, 0.08f, 2.2f);
            Object.Destroy(shaft.GetComponent<Collider>());
            shaft.GetComponent<Renderer>().sharedMaterial = CreateUrpLitMaterial(new Color(0.45f, 0.30f, 0.16f), null, 0.1f);
        }

        private static void BuildCartSeatGeometry(Transform parent, Color woodColor)
        {
            var woodMat = CreateUrpLitMaterial(woodColor, null, 0.18f);

            var bench = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bench.name = "DriverBench";
            bench.transform.SetParent(parent, false);
            bench.transform.localPosition = new Vector3(0f, 0.86f, 0.36f);
            bench.transform.localScale = new Vector3(1.32f, 0.08f, 0.42f);
            Object.Destroy(bench.GetComponent<Collider>());
            bench.GetComponent<Renderer>().sharedMaterial = woodMat;

            var footboard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            footboard.name = "DriverFootboard";
            footboard.transform.SetParent(parent, false);
            footboard.transform.localPosition = new Vector3(0f, 0.44f, 0.68f);
            footboard.transform.localScale = new Vector3(1.26f, 0.06f, 0.34f);
            Object.Destroy(footboard.GetComponent<Collider>());
            footboard.GetComponent<Renderer>().sharedMaterial = woodMat;
        }

        private static MerchantBoatController SpawnCargoBoat(Transform root, VisualAssetCatalog catalog)
        {
            var go = new GameObject("NileCargoBoat");
            go.transform.SetParent(root, false);
            go.transform.position = ThebesBoatDockPos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var hullCollider = go.AddComponent<BoxCollider>();
            hullCollider.isTrigger = false;
            hullCollider.center = new Vector3(0f, 0.8f, 0f);
            hullCollider.size = new Vector3(3.4f, 1.8f, 8.6f);

            GameObject hull = null;
            if (catalog != null && catalog.nileFelucca != null)
            {
                hull = Object.Instantiate(catalog.nileFelucca, go.transform);
                hull.transform.localScale = Vector3.one * 1.45f;
            }
            else if (catalog != null && catalog.riverBoat != null)
            {
                hull = Object.Instantiate(catalog.riverBoat, go.transform);
                hull.transform.localScale = Vector3.one * 1.45f;
            }

            if (hull != null)
            {
                foreach (var c in hull.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
                hull.transform.localPosition = Vector3.zero;
                hull.transform.localRotation = Quaternion.identity;
            }
            else
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.transform.SetParent(go.transform, false);
                box.transform.localScale = new Vector3(3.2f, 1.0f, 8.2f);
                Object.Destroy(box.GetComponent<Collider>());
                box.GetComponent<Renderer>().sharedMaterial = CreateUrpLitMaterial(new Color(0.48f, 0.32f, 0.18f), null, 0.25f);
            }

            Bounds hullLocalBounds = ComputeLocalBounds(go.transform);
            float deckY = Mathf.Clamp(hullLocalBounds.min.y + hullLocalBounds.size.y * 0.22f, 0.28f, 0.72f);
            float sternZ = Mathf.Clamp(hullLocalBounds.min.z * 0.45f, -2.5f, -1.25f);

            BuildBoatHelmGeometry(go.transform, deckY, sternZ, new Color(0.44f, 0.28f, 0.15f));

            var captainSeat = new GameObject("CaptainSeat").transform;
            captainSeat.SetParent(go.transform, false);
            captainSeat.localPosition = new Vector3(0f, deckY, sternZ + 0.08f);
            captainSeat.localRotation = Quaternion.identity;

            var deckRoot = new GameObject("BoatCargoDeck").transform;
            deckRoot.SetParent(go.transform, false);
            deckRoot.localPosition = new Vector3(0f, deckY + 0.12f, 0.65f);

            var ctrl = go.AddComponent<MerchantBoatController>();
            ctrl.Initialize(
                captainSeat,
                deckRoot,
                catalog != null ? catalog.sack : null,
                catalog != null ? catalog.resourceLumber : null,
                catalog != null ? catalog.crateWood : null);
            return ctrl;
        }

        private static Bounds ComputeLocalBounds(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            bool hasAny = false;
            Bounds localBounds = new Bounds(Vector3.zero, new Vector3(3.2f, 1.5f, 8.0f));
            foreach (var r in renderers)
            {
                if (r == null) continue;
                Bounds wb = r.bounds;
                Vector3 c = root.InverseTransformPoint(wb.center);
                Vector3 ext = wb.extents;
                Bounds transformed = new Bounds(c, ext * 2f);
                if (!hasAny)
                {
                    localBounds = transformed;
                    hasAny = true;
                }
                else
                {
                    localBounds.Encapsulate(transformed);
                }
            }
            return localBounds;
        }

        private static void BuildBoatHelmGeometry(Transform parent, float deckY, float sternZ, Color woodColor)
        {
            var woodMat = CreateUrpLitMaterial(woodColor, null, 0.18f);

            var bench = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bench.name = "HelmBench";
            bench.transform.SetParent(parent, false);
            bench.transform.localPosition = new Vector3(0f, deckY + 0.44f, sternZ);
            bench.transform.localScale = new Vector3(1.35f, 0.08f, 0.44f);
            Object.Destroy(bench.GetComponent<Collider>());
            bench.GetComponent<Renderer>().sharedMaterial = woodMat;

            var tiller = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tiller.name = "HelmTiller";
            tiller.transform.SetParent(parent, false);
            tiller.transform.localPosition = new Vector3(0.28f, deckY + 0.56f, sternZ + 0.46f);
            tiller.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
            tiller.transform.localScale = new Vector3(0.08f, 0.42f, 0.08f);
            Object.Destroy(tiller.GetComponent<Collider>());
            tiller.GetComponent<Renderer>().sharedMaterial = woodMat;
        }

        private static MerchantStationInteractable SpawnNpcStation(
            Transform root,
            GameObject charPrefab,
            string name,
            Vector3 pos,
            float yawDeg,
            string title,
            string prompt,
            Color markerColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            if (charPrefab != null)
            {
                var model = Object.Instantiate(charPrefab, go.transform);
                foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one * 1.18f;
            }
            else
            {
                var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                cap.transform.SetParent(go.transform, false);
                cap.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                Object.Destroy(cap.GetComponent<Collider>());
                cap.GetComponent<Renderer>().sharedMaterial = CreateUrpLitMaterial(markerColor, null, 0.2f);
            }

            CreateMarkerRing(go.transform, markerColor, 1.3f);

            var st = go.AddComponent<MerchantStationInteractable>();
            st.StationTitle = title;
            st.PromptLabel = prompt;
            st.Radius = 4.2f;
            return st;
        }

        private static MerchantStationInteractable SpawnCargoStation(
            Transform root,
            VisualAssetCatalog catalog,
            string name,
            Vector3 pos,
            string prompt,
            Color markerColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = pos;

            if (catalog != null && catalog.wickerBasket != null)
            {
                var p = Object.Instantiate(catalog.wickerBasket, go.transform);
                foreach (var c in p.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
                p.transform.localPosition = Vector3.zero;
                p.transform.localScale = Vector3.one * 1.3f;
            }

            CreateMarkerRing(go.transform, markerColor, 1.7f);

            var st = go.AddComponent<MerchantStationInteractable>();
            st.StationTitle = name;
            st.PromptLabel = prompt;
            st.Radius = 4.8f;
            return st;
        }

        private static void CreateMarkerRing(Transform parent, Color color, float radius)
        {
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "InteractZoneRing";
            disc.transform.SetParent(parent, false);
            disc.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            disc.transform.localScale = new Vector3(radius * 1.6f, 0.03f, radius * 1.6f);
            Object.Destroy(disc.GetComponent<Collider>());
            disc.GetComponent<Renderer>().sharedMaterial = CreateUrpLitMaterial(color, null, 0.4f);
        }

        private static Transform CreateObjectiveBeacon(Transform root)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "ObjectiveWaypointBeacon";
            go.transform.SetParent(root, false);
            go.transform.localScale = new Vector3(0.95f, 0.95f, 0.95f);
            go.transform.rotation = Quaternion.Euler(45f, 45f, 0f);
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = CreateUrpLitMaterial(new Color(1.0f, 0.82f, 0.16f), null, 0.8f);
            return go.transform;
        }

        private static void SpawnGroundPad(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Color fallbackColor)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat != null ? mat : CreateUrpLitMaterial(fallbackColor, null, 0.15f);
        }

        private static void PlaceBuilding(
            Transform parent,
            GameObject prefab,
            string name,
            Vector3 pos,
            float yawDeg,
            float scale,
            Color fallbackColor,
            Vector3 fallbackBoundsSize,
            bool addCollider = true)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.position = pos;
            holder.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            if (prefab != null)
            {
                var inst = Object.Instantiate(prefab, holder.transform);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * scale;
                foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            }
            else
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.transform.SetParent(holder.transform, false);
                cube.transform.localPosition = new Vector3(0f, fallbackBoundsSize.y * 0.5f, 0f);
                cube.transform.localScale = fallbackBoundsSize;
                Object.Destroy(cube.GetComponent<Collider>());
                cube.GetComponent<Renderer>().sharedMaterial = CreateUrpLitMaterial(fallbackColor, null, 0.15f);
            }

            if (addCollider)
            {
                var col = holder.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, fallbackBoundsSize.y * 0.5f, 0f);
                col.size = fallbackBoundsSize;
            }
        }

        private static Material CreateUrpLitMaterial(Color color, Texture2D tex, float smoothness)
        {
            Shader shader = Shader.Find("Custom/MobileCivilizationLit")
                            ?? Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                            ?? Shader.Find("Sprites/Default")
                            ?? Shader.Find("Standard");

            Material mat;
            if (shader != null)
            {
                mat = new Material(shader);
            }
            else if (VisualAssetCatalog.Instance != null && VisualAssetCatalog.Instance.sandstoneMaterial != null)
            {
                mat = new Material(VisualAssetCatalog.Instance.sandstoneMaterial);
            }
            else
            {
                mat = new Material(Shader.Find("Hidden/InternalErrorShader"));
            }

            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (tex != null)
            {
                mat.mainTexture = tex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            return mat;
        }
    }
}
