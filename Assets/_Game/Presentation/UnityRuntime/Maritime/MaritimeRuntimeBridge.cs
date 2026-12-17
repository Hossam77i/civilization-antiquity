using System.Collections.Generic;
using Game.Presentation.Map;
using Game.Presentation.Selection;
using Game.Presentation.UnityRuntime.Physics;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.World.Maritime;
using Game.Runtime;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Maritime
{
    /// <summary>
    /// Instantiates real Quaternius Nile feluccas, river barges, galleys, and Kenney stone harbor docks
    /// positioned accurately inside the Nile river channel and waterfront quays.
    /// </summary>
    public sealed class MaritimeRuntimeBridge : MonoBehaviour
    {
        private readonly Dictionary<uint, GameObject> _portObjects = new();
        private readonly Dictionary<uint, GameObject> _vesselObjects = new();
        private Transform _container;

        public int ActivePortCount => _portObjects.Count;
        public int ActiveVesselCount => _vesselObjects.Count;

        public void Synchronize(MaritimeVisualSystem maritimeSystem, Transform parentRoot = null)
        {
            if (maritimeSystem == null) return;

            EnsureContainer(parentRoot);
            var catalog = VisualAssetCatalog.Instance;

            var ports = maritimeSystem.Ports;
            for (int i = 0; i < ports.Count; i++)
            {
                var p = ports[i];
                if (_portObjects.ContainsKey(p.PortId)) continue;

                float wz = p.Position.Y;
                float riverEdgeX = NileGeography.GetRiverCenterX(wz) + NileGeography.GetRiverHalfWidth(wz) + 0.5f;

                GameObject dockPrefab = catalog != null
                    ? (p.FacilityTier >= PortFacilityTier.MajorEntrepôtBasin ? catalog.dockPlatform : catalog.dockSmall)
                    : null;

                var portGo = NileGeography.SpawnAt(dockPrefab, _container, $"Port_{p.PortId}_{p.Name}",
                    new Vector3(riverEdgeX, -0.05f, wz), -90f, 1.0f);

                if (catalog != null)
                {
                    NileGeography.SpawnGrounded(catalog.cratesStacked, portGo.transform, "PortCargo", riverEdgeX + 3.2f, wz + 2.2f, 15f, 1.0f)
                        .transform.SetParent(portGo.transform, true);
                    NileGeography.SpawnGrounded(catalog.lantern, portGo.transform, "PortLantern", riverEdgeX + 2.0f, wz - 2.0f, 0f, 1.0f)
                        .transform.SetParent(portGo.transform, true);
                }

                _portObjects[p.PortId] = portGo;
            }

            var vessels = maritimeSystem.Vessels;
            for (int i = 0; i < vessels.Count; i++)
            {
                var v = vessels[i];
                float wz = v.CurrentPosition.Y;
                float laneOffset = ((int)(v.VesselId % 3) - 1) * 7.0f;
                float wx = NileGeography.GetRiverCenterX(wz) + laneOffset;
                float bobY = 0.08f + Mathf.Sin(UnityEngine.Time.time * 1.4f + v.VesselId) * 0.06f;

                Vector3 targetPos = new Vector3(wx, bobY, wz);
                float dirZ = v.Destination.Y - v.CurrentPosition.Y;
                float yaw = dirZ >= 0f ? 0f : 180f;

                if (!_vesselObjects.TryGetValue(v.VesselId, out var vesselGo) || vesselGo == null)
                {
                    GameObject prefab = SelectVesselPrefab(catalog, v.VesselType);
                    vesselGo = NileGeography.SpawnAt(prefab, _container, $"Vessel_{v.VesselId}_{v.VesselType}", targetPos, yaw, 1.0f);
                    WorldSpatialPhysics.FitBoxCollider(vesselGo, false, 0.85f, 1.5f);
                    var buoy = vesselGo.AddComponent<BoatBuoyancyBehaviour>();
                    buoy.Initialize(v.VesselId, v.VesselType, targetPos, yaw);
                    var id = vesselGo.AddComponent<WorldEntityIdentifier>();
                    id.Bind(SelectionEntityType.TradeRoute, v.VesselId);
                    _vesselObjects[v.VesselId] = vesselGo;
                }
                else
                {
                    var buoy = vesselGo.GetComponent<BoatBuoyancyBehaviour>();
                    if (buoy != null)
                    {
                        buoy.SetNavigationTarget(targetPos);
                    }
                    else
                    {
                        vesselGo.transform.position = targetPos;
                        vesselGo.transform.rotation = Quaternion.Euler(Mathf.Sin(UnityEngine.Time.time * 1.8f + v.VesselId) * 1.8f, yaw, 0f);
                    }
                }
            }
        }

        private static GameObject SelectVesselPrefab(VisualAssetCatalog catalog, VesselVisualType type)
        {
            if (catalog == null) return null;
            return type switch
            {
                VesselVisualType.NilePapyrusFishingSkiff => catalog.rowBoat ?? catalog.riverBoat,
                VesselVisualType.RiverineGrainBarge => catalog.riverBoat ?? catalog.nileFelucca,
                VesselVisualType.PhoenicianBiremeGalley => catalog.oaredGalley ?? catalog.seaTradeVessel,
                VesselVisualType.RoyalPharaonicBarge => catalog.seaTradeVessel ?? catalog.nileFelucca,
                _ => catalog.nileFelucca ?? catalog.riverBoat
            };
        }

        private void EnsureContainer(Transform parentRoot)
        {
            if (_container == null)
            {
                var go = new GameObject("MaritimeContainer");
                if (parentRoot != null) go.transform.SetParent(parentRoot, false);
                else go.transform.SetParent(transform, false);
                _container = go.transform;
            }
        }

        public void Cleanup()
        {
            foreach (var kvp in _portObjects)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _portObjects.Clear();
            foreach (var kvp in _vesselObjects)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _vesselObjects.Clear();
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
