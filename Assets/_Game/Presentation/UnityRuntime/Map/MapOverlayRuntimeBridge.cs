using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Presentation.Map;
using Game.Presentation.UnityRuntime.Materials;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Simulation.World;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Map
{
    /// <summary>
    /// Pooled, mobile-optimized 3D world strategic overlay bridge.
    /// Visualizes live SimulationWorld metrics directly on the map without hiding 3D architecture
    /// and without steady-state allocations.
    /// </summary>
    public sealed class MapOverlayRuntimeBridge : MonoBehaviour
    {
        private readonly List<GameObject> _ringPool = new(32);
        private readonly List<MeshRenderer> _ringRenderers = new(32);
        private readonly List<GameObject> _ribbonPool = new(8);
        private readonly List<MeshRenderer> _ribbonRenderers = new(8);

        private Transform _container;
        private Mesh _sharedRingMesh;
        private Mesh _sharedQuadMesh;

        private Material _matGreen;
        private Material _matGold;
        private Material _matBlue;
        private Material _matCyan;
        private Material _matCrimson;
        private Material _matTurquoise;
        private Material _matAmber;

        private MapLayerType _lastOverlay = MapLayerType.None;
        private int _lastDayStamp = -1;

        public MapLayerType CurrentOverlay => _lastOverlay;

        public void Initialize(Transform sceneRoot = null)
        {
            if (_container == null)
            {
                var go = new GameObject("MapOverlaysContainer");
                go.transform.SetParent(sceneRoot != null ? sceneRoot : transform, false);
                _container = go.transform;
            }

            if (_sharedRingMesh == null) _sharedRingMesh = BuildRingMesh();
            if (_sharedQuadMesh == null) _sharedQuadMesh = BuildQuadMesh();

            EnsureMaterials();
        }

        public void Synchronize(SimulationWorld world, MapLayerManager mapLayers)
        {
            if (_container == null) Initialize(transform);
            if (world == null || mapLayers == null) return;

            MapLayerType lens = mapLayers.ActiveAnalyticalOverlay;
            int dayStamp = (int)(world.Clock?.TotalDaysElapsed ?? 0);

            if (lens == _lastOverlay && dayStamp == _lastDayStamp)
            {
                return;
            }

            _lastOverlay = lens;
            _lastDayStamp = dayStamp;

            HideAllPooled();
            if (lens == MapLayerType.None) return;

            int ringIdx = 0;
            int ribbonIdx = 0;

            if ((lens & MapLayerType.Agriculture) != 0 && world.Parcels != null)
            {
                for (int i = 0; i < world.Parcels.Count; i++)
                {
                    var p = world.Parcels[i];
                    Vector2 pos = NileGeography.GetFarmPlotPosition(i);
                    Material m = p.GrowthStage == CropGrowthStage.Fallow || p.GrowthStage == CropGrowthStage.Harvested
                        ? _matAmber
                        : (p.NormalizedFertility >= 0.65f ? _matGreen : _matGold);
                    PlaceRing(ref ringIdx, pos.x, pos.y, 13.5f, m);
                }
            }
            else if ((lens & MapLayerType.Infrastructure) != 0)
            {
                if (world.Parcels != null)
                {
                    for (int i = 0; i < world.Parcels.Count; i++)
                    {
                        var p = world.Parcels[i];
                        Vector2 pos = NileGeography.GetFarmPlotPosition(i);
                        Material m = p.IrrigationAccess >= IrrigationAccessLevel.Shadoof ? _matCyan : _matCrimson;
                        PlaceRing(ref ringIdx, pos.x, pos.y, 12.5f + p.NormalizedMoisture * 4f, m);
                    }
                }
                if (world.Settlements != null)
                {
                    for (int i = 0; i < world.Settlements.Count; i++)
                    {
                        Vector2 sp = NileGeography.GetSettlementWorldPosition(world.Settlements[i].SettlementId);
                        PlaceRing(ref ringIdx, sp.x, sp.y, 26f, _matBlue);
                    }
                }
                PlaceRing(ref ringIdx, NileGeography.FayumCenter.x, NileGeography.FayumCenter.y, 29f, _matCyan);
            }
            else if ((lens & MapLayerType.Population) != 0)
            {
                if (world.Settlements != null)
                {
                    for (int i = 0; i < world.Settlements.Count; i++)
                    {
                        var s = world.Settlements[i];
                        Vector2 sp = NileGeography.GetSettlementWorldPosition(s.SettlementId);
                        float radius = Mathf.Clamp(16f + (s.TotalPopulation / 240f), 16f, 36f);
                        var pol = world.GetPolity(s.KingdomId);
                        Material m = (pol != null && pol.PublicDiscontent > 0.45f) ? _matAmber : _matGreen;
                        PlaceRing(ref ringIdx, sp.x, sp.y, radius, m);
                    }
                }
                PlaceRing(ref ringIdx, NileGeography.MemphisCenter.x, NileGeography.MemphisCenter.y, 24f, _matGreen);
                PlaceRing(ref ringIdx, NileGeography.FayumCenter.x, NileGeography.FayumCenter.y, 20f, _matGreen);
            }
            else if ((lens & MapLayerType.Economy) != 0 && world.Settlements != null)
            {
                for (int i = 0; i < world.Settlements.Count; i++)
                {
                    var s = world.Settlements[i];
                    Vector2 sp = NileGeography.GetSettlementWorldPosition(s.SettlementId);
                    var mkt = world.GetMarket(s.SettlementId);
                    float grainStock = 0f;
                    if (mkt != null && mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var wr)) grainStock = wr.CurrentStock;
                    float r = Mathf.Clamp(16f + grainStock / 45f, 16f, 34f);
                    PlaceRing(ref ringIdx, sp.x, sp.y, r, grainStock >= 120f ? _matGold : _matAmber);
                }
            }
            else if ((lens & MapLayerType.Trade) != 0)
            {
                Vector2 thebes = NileGeography.GetSettlementWorldPosition(1);
                Vector2 memphis = NileGeography.MemphisCenter;
                Vector2 ramses = NileGeography.GetSettlementWorldPosition(2);
                Vector2 byblos = NileGeography.GetSettlementWorldPosition(3);
                Vector2 timna = NileGeography.GetSettlementWorldPosition(4);

                PlaceRibbon(ref ribbonIdx, thebes, memphis, 3.6f, _matGold);
                PlaceRibbon(ref ribbonIdx, memphis, ramses, 3.6f, _matGold);
                PlaceRibbon(ref ribbonIdx, ramses, byblos, 3.4f, _matCyan);
                PlaceRibbon(ref ribbonIdx, ramses, timna, 3.2f, _matAmber);

                PlaceRing(ref ringIdx, thebes.x, thebes.y, 22f, _matGold);
                PlaceRing(ref ringIdx, memphis.x, memphis.y, 20f, _matGold);
                PlaceRing(ref ringIdx, ramses.x, ramses.y, 22f, _matCyan);
                PlaceRing(ref ringIdx, byblos.x, byblos.y, 22f, _matCyan);
                PlaceRing(ref ringIdx, timna.x, timna.y, 22f, _matAmber);
            }
            else if ((lens & MapLayerType.Military) != 0 && world.Formations != null)
            {
                for (int i = 0; i < world.Formations.Count; i++)
                {
                    var f = world.Formations[i];
                    MapPoint2D basePos = MapCoordinateConverter.GetHistoricalSettlementPosition(f.SettlementId);
                    float fx = basePos.X + 28f;
                    float fz = basePos.Y + 38f;
                    if (NileGeography.IsInRiverChannel(fx, fz, 12f))
                        fx = NileGeography.GetRiverCenterX(fz) + NileGeography.GetRiverHalfWidth(fz) + 26f;

                    float r = Mathf.Clamp(15f + f.TotalHeadcount / 25f, 15f, 32f);
                    PlaceRing(ref ringIdx, fx, fz, r, f.TrainingReadiness >= 0.75f ? _matCrimson : _matAmber);
                }
            }
            else if ((lens & MapLayerType.Projects) != 0 && world.Monuments != null)
            {
                for (int i = 0; i < world.Monuments.Projects.Count; i++)
                {
                    var proj = world.Monuments.Projects[i];
                    MapPoint2D basePos = MapCoordinateConverter.GetHistoricalSettlementPosition(proj.SettlementId);
                    Vector2 mp = NileGeography.GetMonumentWorldPosition(basePos, proj.ProjectId);
                    PlaceRing(ref ringIdx, mp.x, mp.y, 18f, _matTurquoise);
                }
            }
            else if ((lens & MapLayerType.Culture) != 0 && world.Settlements != null)
            {
                for (int i = 0; i < world.Settlements.Count; i++)
                {
                    var s = world.Settlements[i];
                    Vector2 sp = NileGeography.GetSettlementWorldPosition(s.SettlementId);
                    float prestige = 15f;
                    int insts = 0;
                    if (world.Culture != null && world.Culture.SettlementCulture.TryGetValue(s.SettlementId, out var sc))
                    {
                        prestige = sc.CulturalPrestige;
                        insts = sc.Institutions.Count;
                    }
                    float r = Mathf.Clamp(16f + (prestige * 0.25f) + (insts * 4f), 16f, 40f);
                    PlaceRing(ref ringIdx, sp.x, sp.y, r, insts > 0 ? _matGold : _matTurquoise);
                }
            }
            else if ((lens & MapLayerType.Diplomacy) != 0 && world.Settlements != null)
            {
                Vector2 thebes = NileGeography.GetSettlementWorldPosition(1);
                PlaceRing(ref ringIdx, thebes.x, thebes.y, 24f, _matGold);
                uint[] peers = { 2, 3, 4 };
                for (int i = 0; i < peers.Length; i++)
                {
                    uint fkId = peers[i];
                    Vector2 targetPos = NileGeography.GetSettlementWorldPosition(fkId);
                    var rel = world.Diplomacy?.FindRelationship(1, fkId);
                    bool hasPact = (world.Diplomacy?.GetActiveTradeTariffDiscount(1, fkId) ?? 0f) > 0f;
                    Material m = (rel != null && rel.AtWar) ? _matCrimson : (hasPact ? _matGreen : ((rel != null && rel.Trust >= 0.6f) ? _matCyan : _matAmber));
                    PlaceRibbon(ref ribbonIdx, thebes, targetPos, hasPact ? 3.5f : 2.2f, m);
                    PlaceRing(ref ringIdx, targetPos.x, targetPos.y, 22f, m);
                }
            }
        }

        public void MarkDirty()
        {
            _lastDayStamp = -1;
        }

        public void Cleanup()
        {
            for (int i = 0; i < _ringPool.Count; i++)
            {
                if (_ringPool[i] != null) Destroy(_ringPool[i]);
            }
            _ringPool.Clear();
            _ringRenderers.Clear();

            for (int i = 0; i < _ribbonPool.Count; i++)
            {
                if (_ribbonPool[i] != null) Destroy(_ribbonPool[i]);
            }
            _ribbonPool.Clear();
            _ribbonRenderers.Clear();

            if (_container != null)
            {
                Destroy(_container.gameObject);
                _container = null;
            }
            _lastOverlay = MapLayerType.None;
            _lastDayStamp = -1;
        }

        private void OnDestroy() => Cleanup();

        private void HideAllPooled()
        {
            for (int i = 0; i < _ringPool.Count; i++)
                if (_ringPool[i] != null) _ringPool[i].SetActive(false);
            for (int i = 0; i < _ribbonPool.Count; i++)
                if (_ribbonPool[i] != null) _ribbonPool[i].SetActive(false);
        }

        private void PlaceRing(ref int index, float wx, float wz, float radius, Material mat)
        {
            while (_ringPool.Count <= index)
            {
                var go = new GameObject($"OverlayRing_{_ringPool.Count}");
                go.transform.SetParent(_container, false);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = _sharedRingMesh;
                var mr = go.AddComponent<MeshRenderer>();
                go.SetActive(false);
                _ringPool.Add(go);
                _ringRenderers.Add(mr);
            }

            var target = _ringPool[index];
            var renderer = _ringRenderers[index];
            float gy = NileGeography.SampleGroundHeight(wx, wz);
            target.transform.position = new Vector3(wx, gy + 0.36f, wz);
            target.transform.localScale = new Vector3(radius, 1f, radius);
            if (renderer != null && mat != null) renderer.sharedMaterial = mat;
            target.SetActive(true);
            index++;
        }

        private void PlaceRibbon(ref int index, Vector2 a, Vector2 b, float width, Material mat)
        {
            while (_ribbonPool.Count <= index)
            {
                var go = new GameObject($"OverlayRibbon_{_ribbonPool.Count}");
                go.transform.SetParent(_container, false);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = _sharedQuadMesh;
                var mr = go.AddComponent<MeshRenderer>();
                go.SetActive(false);
                _ribbonPool.Add(go);
                _ribbonRenderers.Add(mr);
            }

            var target = _ribbonPool[index];
            var renderer = _ribbonRenderers[index];
            Vector2 mid = (a + b) * 0.5f;
            Vector2 diff = b - a;
            float len = Mathf.Max(1f, diff.magnitude);
            float yaw = Mathf.Atan2(diff.x, diff.y) * Mathf.Rad2Deg;
            float gy = Mathf.Max(NileGeography.SampleGroundHeight(mid.x, mid.y), 0.2f);

            target.transform.position = new Vector3(mid.x, gy + 0.55f, mid.y);
            target.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            target.transform.localScale = new Vector3(width, 1f, len);
            if (renderer != null && mat != null) renderer.sharedMaterial = mat;
            target.SetActive(true);
            index++;
        }

        private void EnsureMaterials()
        {
            var lib = MaterialLibrary.Instance;
            _matGreen = lib.GetOrCreateMaterial("OverlayGreen", new Color(0.22f, 0.78f, 0.32f, 1f));
            _matGold = lib.GetOrCreateMaterial("OverlayGold", new Color(0.95f, 0.76f, 0.20f, 1f));
            _matBlue = lib.GetOrCreateMaterial("OverlayBlue", new Color(0.24f, 0.58f, 0.92f, 1f));
            _matCyan = lib.GetOrCreateMaterial("OverlayCyan", new Color(0.18f, 0.85f, 0.86f, 1f));
            _matCrimson = lib.GetOrCreateMaterial("OverlayCrimson", new Color(0.88f, 0.24f, 0.24f, 1f));
            _matTurquoise = lib.GetOrCreateMaterial("OverlayTurquoise", new Color(0.16f, 0.76f, 0.68f, 1f));
            _matAmber = lib.GetOrCreateMaterial("OverlayAmber", new Color(0.90f, 0.52f, 0.16f, 1f));
        }

        private static Mesh BuildRingMesh()
        {
            const int segs = 28;
            var verts = new Vector3[segs * 2];
            var uvs = new Vector2[verts.Length];
            var colors = new Color32[verts.Length];
            var tris = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * 0.78f, 0f, s * 0.78f);
                verts[i * 2 + 1] = new Vector3(c * 1.0f, 0f, s * 1.0f);
                uvs[i * 2] = new Vector2(0f, i / (float)segs);
                uvs[i * 2 + 1] = new Vector2(1f, i / (float)segs);
                colors[i * 2] = new Color32(255, 255, 255, 255);
                colors[i * 2 + 1] = new Color32(255, 255, 255, 255);
                int next = ((i + 1) % segs) * 2;
                int bi = i * 2;
                tris[i * 6] = bi; tris[i * 6 + 1] = bi + 1; tris[i * 6 + 2] = next + 1;
                tris[i * 6 + 3] = bi; tris[i * 6 + 4] = next + 1; tris[i * 6 + 5] = next;
            }
            var m = new Mesh { name = "MapOverlayRing" };
            m.vertices = verts; m.uv = uvs; m.colors32 = colors; m.triangles = tris;
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildQuadMesh()
        {
            var m = new Mesh { name = "MapOverlayRibbon" };
            m.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(0.5f, 0f, 0.5f),
                new Vector3(0.5f, 0f, -0.5f)
            };
            m.uv = new[]
            {
                new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 0f)
            };
            m.colors32 = new[]
            {
                new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255)
            };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
