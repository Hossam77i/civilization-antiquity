using System;
using Game.Presentation.Map;

namespace Game.Presentation.Camera
{
    public enum CameraZoomLevel : byte
    {
        World = 0,          // Height 1000m+
        Continent = 1,      // Height 600m
        Region = 2,         // Height 350m
        Kingdom = 3,        // Height 200m
        Territory = 4,      // Height 100m
        Settlement = 5,     // Height 40m
        District = 6        // Height 15m
    }

    public enum CinematicShotType : byte
    {
        None = 0,
        CityOverview = 1,
        StreetLevel = 2,
        TempleHero = 3,
        TempleProcessional = 4,
        HarborQuay = 5,
        AgricultureCanal = 6,
        MilitaryGarrison = 7,
        RegionalView = 8,
        DeltaOverview = 9,
        FayumOasis = 10,
        MemphisStepMonument = 11,
        DesertTransition = 12
    }

    /// <summary>
    /// Pure C# civilization-scale camera controller.
    /// Handles pan, zoom, rotation, smooth dampening, boundary clamping, and target focus.
    /// Supports desktop mouse/keyboard and mobile touch input with zero allocations per frame.
    /// Phase 7 adds cinematic golden-ratio shot presets, dynamic zoom-dependent pitch tilt,
    /// and subtle idle orbit kinematics for commercial presentation quality.
    /// </summary>
    public sealed class CivilizationCameraController
    {
        public MapPoint2D Position { get; private set; } = new(0f, 300f); // Centered between Upper and Lower Egypt
        public float ZoomDistance { get; private set; } = 350f;
        public float YawDegrees { get; private set; } = 0f;
        public float PitchDegrees { get; private set; } = 45f;

        // Boundary limits based on historical theater
        public float MinX { get; set; } = MapCoordinateConverter.TheaterMinX;
        public float MaxX { get; set; } = MapCoordinateConverter.TheaterMaxX;
        public float MinY { get; set; } = MapCoordinateConverter.TheaterMinY;
        public float MaxY { get; set; } = MapCoordinateConverter.TheaterMaxY;
        public float MinZoom { get; set; } = 15f;
        public float MaxZoom { get; set; } = 1200f;

        // Cinematic features
        public bool AutoDynamicPitch { get; set; } = true;
        public bool CinematicOrbitEnabled { get; set; } = false;
        public float CinematicOrbitSpeed { get; set; } = 0.5f;
        public CinematicShotType ActiveCinematicShot { get; private set; } = CinematicShotType.None;

        // Target state for smooth dampening
        private MapPoint2D _targetPosition = new(0f, 300f);
        private float _targetZoom = 350f;
        private float _targetYaw = 0f;
        private float _targetPitch = 45f;

        public float TargetPitchDegrees => _targetPitch;
        public CameraZoomLevel CurrentZoomLevel => ResolveZoomLevel(ZoomDistance);

        public event Action<MapPoint2D, float> OnCameraMoved;

        public static CameraZoomLevel ResolveZoomLevel(float zoomDist)
        {
            if (zoomDist > 800f) return CameraZoomLevel.World;
            if (zoomDist > 500f) return CameraZoomLevel.Continent;
            if (zoomDist > 250f) return CameraZoomLevel.Region;
            if (zoomDist > 120f) return CameraZoomLevel.Kingdom;
            if (zoomDist > 60f) return CameraZoomLevel.Territory;
            if (zoomDist > 25f) return CameraZoomLevel.Settlement;
            return CameraZoomLevel.District;
        }

        public void Pan(float deltaX, float deltaY)
        {
            ActiveCinematicShot = CinematicShotType.None;
            float newX = Math.Clamp(_targetPosition.X + deltaX, MinX, MaxX);
            float newY = Math.Clamp(_targetPosition.Y + deltaY, MinY, MaxY);
            _targetPosition = new MapPoint2D(newX, newY);
        }

        public void Zoom(float zoomDelta)
        {
            ActiveCinematicShot = CinematicShotType.None;
            _targetZoom = Math.Clamp(_targetZoom + zoomDelta, MinZoom, MaxZoom);
            if (AutoDynamicPitch)
            {
                // Ergonomic gameplay pitch curve:
                // 28 deg at 15m street level (prevents foreground building occlusion while showing citizen activity)
                // 42 deg at 180m kingdom view (comfortable isometric strategy perspective)
                // 55 deg at 350m+ regional/macro overview (maximum territorial clarity)
                float t = Math.Clamp((_targetZoom - 15f) / 320f, 0f, 1f);
                _targetPitch = 28f + t * 27f;
            }
        }

        public void Rotate(float deltaYawDegrees)
        {
            ActiveCinematicShot = CinematicShotType.None;
            _targetYaw = (_targetYaw + deltaYawDegrees) % 360f;
            if (_targetYaw < 0f) _targetYaw += 360f;
        }

        public void SetPitch(float pitchDegrees)
        {
            ActiveCinematicShot = CinematicShotType.None;
            AutoDynamicPitch = false;
            _targetPitch = Math.Clamp(pitchDegrees, 15f, 85f);
        }

        public void ResetToGameplayMode()
        {
            ActiveCinematicShot = CinematicShotType.None;
            AutoDynamicPitch = true;
            float t = Math.Clamp((_targetZoom - 15f) / 320f, 0f, 1f);
            _targetPitch = 28f + t * 27f;
        }

        public void SetCinematicShot(CinematicShotType shotType)
        {
            ActiveCinematicShot = shotType;
            AutoDynamicPitch = false;

            switch (shotType)
            {
                case CinematicShotType.CityOverview:
                    _targetPosition = new MapPoint2D(0f, 20f);
                    _targetZoom = 55f;
                    _targetPitch = 38f;
                    _targetYaw = 25f;
                    break;
                case CinematicShotType.StreetLevel:
                    _targetPosition = new MapPoint2D(-6f, 16f);
                    _targetZoom = 18f;
                    _targetPitch = 28f; // Elevated from 18 to 28 for comfortable street visibility
                    _targetYaw = 45f;
                    break;
                case CinematicShotType.TempleHero:
                    _targetPosition = new MapPoint2D(12f, -45f);
                    _targetZoom = 28f;
                    _targetPitch = 28f;
                    _targetYaw = 15f;
                    break;
                case CinematicShotType.TempleProcessional:
                    _targetPosition = new MapPoint2D(0f, -52f);
                    _targetZoom = 22f;
                    _targetPitch = 26f;
                    _targetYaw = 0f;
                    break;
                case CinematicShotType.HarborQuay:
                    _targetPosition = new MapPoint2D(-32f, 0f);
                    _targetZoom = 26f;
                    _targetPitch = 28f;
                    _targetYaw = 65f;
                    break;
                case CinematicShotType.AgricultureCanal:
                    _targetPosition = new MapPoint2D(12f, 28f);
                    _targetZoom = 30f;
                    _targetPitch = 30f;
                    _targetYaw = 320f;
                    break;
                case CinematicShotType.MilitaryGarrison:
                    _targetPosition = new MapPoint2D(45f, 36f);
                    _targetZoom = 32f;
                    _targetPitch = 32f;
                    _targetYaw = 30f;
                    break;
                case CinematicShotType.RegionalView:
                    _targetPosition = new MapPoint2D(0f, 300f);
                    _targetZoom = 450f;
                    _targetPitch = 54f;
                    _targetYaw = 0f;
                    break;
                case CinematicShotType.DeltaOverview:
                    _targetPosition = new MapPoint2D(10f, 560f);
                    _targetZoom = 180f;
                    _targetPitch = 48f;
                    _targetYaw = 10f;
                    break;
                case CinematicShotType.FayumOasis:
                    _targetPosition = new MapPoint2D(-95f, 420f);
                    _targetZoom = 90f;
                    _targetPitch = 36f;
                    _targetYaw = 340f;
                    break;
                case CinematicShotType.MemphisStepMonument:
                    _targetPosition = new MapPoint2D(0f, 420f);
                    _targetZoom = 120f;
                    _targetPitch = 20f;
                    _targetYaw = 0f;
                    break;
                case CinematicShotType.DesertTransition:
                    _targetPosition = new MapPoint2D(75f, 80f);
                    _targetZoom = 40f;
                    _targetPitch = 28f;
                    _targetYaw = 305f;
                    break;
                default:
                    ResetToGameplayMode();
                    break;
            }
        }

        public void FocusOn(MapPoint2D target, float desiredZoom = -1f)
        {
            float clampedX = Math.Clamp(target.X, MinX, MaxX);
            float clampedY = Math.Clamp(target.Y, MinY, MaxY);
            _targetPosition = new MapPoint2D(clampedX, clampedY);
            if (desiredZoom > 0f)
            {
                _targetZoom = Math.Clamp(desiredZoom, MinZoom, MaxZoom);
            }
        }

        public void FocusOnSettlement(uint settlementId, float desiredZoom = 40f)
        {
            var pos = MapCoordinateConverter.GetHistoricalSettlementPosition(settlementId);
            FocusOn(pos, desiredZoom);
        }

        public void FocusOnCapital(Game.Simulation.World.SimulationWorld world, uint kingdomId, float desiredZoom = 40f)
        {
            if (world == null) return;
            var polity = world.GetPolity(kingdomId);
            uint capitalId = polity?.CapitalSettlementId ?? kingdomId;
            FocusOnSettlement(capitalId, desiredZoom);
        }

        public void FocusOnFormation(Game.Simulation.World.SimulationWorld world, uint formationId, float desiredZoom = 60f)
        {
            if (world == null) return;
            for (int i = 0; i < world.Formations.Count; i++)
            {
                if (world.Formations[i].FormationId == formationId)
                {
                    FocusOnSettlement(world.Formations[i].SettlementId, desiredZoom);
                    return;
                }
            }
        }

        public void FocusOnEvent(Game.Simulation.World.SimulationWorld world, uint eventId, float desiredZoom = 80f)
        {
            if (world == null || world.Chronicle == null) return;
            if (world.Chronicle.TryGetRecord(eventId, out var rec))
            {
                uint targetId = rec.TargetKingdomId > 0 ? rec.TargetKingdomId : rec.InitiatorKingdomId;
                FocusOnSettlement(targetId, desiredZoom);
            }
        }

        /// <summary>
        /// Smooth per-frame update damping toward target parameters.
        /// Zero allocations.
        /// </summary>
        public void Update(float deltaTime)
        {
            if (deltaTime <= 0f) return;

            if (CinematicOrbitEnabled)
            {
                _targetYaw = (_targetYaw + CinematicOrbitSpeed * deltaTime) % 360f;
            }

            float smoothFactor = Math.Min(1.0f, deltaTime * 8.0f);

            float currentX = Position.X + ((_targetPosition.X - Position.X) * smoothFactor);
            float currentY = Position.Y + ((_targetPosition.Y - Position.Y) * smoothFactor);
            Position = new MapPoint2D(currentX, currentY);

            ZoomDistance += (_targetZoom - ZoomDistance) * smoothFactor;
            YawDegrees += (_targetYaw - YawDegrees) * smoothFactor;
            PitchDegrees += (_targetPitch - PitchDegrees) * smoothFactor;

            OnCameraMoved?.Invoke(Position, ZoomDistance);
        }

        public void Teleport(MapPoint2D target, float zoom)
        {
            _targetPosition = target;
            Position = target;
            _targetZoom = zoom;
            ZoomDistance = zoom;
            OnCameraMoved?.Invoke(Position, ZoomDistance);
        }
    }
}
