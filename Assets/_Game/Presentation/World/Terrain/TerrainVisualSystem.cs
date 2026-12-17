using System;
using System.Collections.Generic;
using Game.Presentation.Map;
using Game.Presentation.Views;
using Game.Simulation.World;

namespace Game.Presentation.World.Terrain
{
    /// <summary>
    /// Pure C# presentation system deriving realistic terrain, river courses, and flood basins
    /// directly from authoritative simulation geography and hydrology state.
    /// Zero GameObject instantiation.
    /// </summary>
    public sealed class TerrainVisualSystem
    {
        private readonly List<RiverSegmentVisualData> _riverSegments = new(32);
        private readonly Dictionary<(int, int), TerrainChunkVisualData> _chunks = new(256);
        private readonly HydrologyVisualState _hydrology = new();

        public IReadOnlyList<RiverSegmentVisualData> RiverSegments => _riverSegments;
        public Dictionary<(int, int), TerrainChunkVisualData> Chunks => _chunks;
        public HydrologyVisualState Hydrology => _hydrology;

        public TerrainVisualSystem()
        {
            InitializeNileRiverCourse();
            InitializeTerrainChunks();
        }

        private void InitializeNileRiverCourse()
        {
            // Historical Nile course from First Cataract (Elephantine/Aswan) through Thebes to the Delta
            _riverSegments.Add(new RiverSegmentVisualData
            {
                SegmentId = 1,
                RiverName = "Nile - First Cataract Gorge",
                StartPoint = new MapPoint2D(0f, -220f),
                EndPoint = new MapPoint2D(0f, -100f),
                BaseWidthMeters = 350f,
                CurrentWidthMeters = 350f,
                Navigability = RiverNavigabilityTier.ImpassableCataract,
                IsFlooded = false
            });

            _riverSegments.Add(new RiverSegmentVisualData
            {
                SegmentId = 2,
                RiverName = "Nile - Upper Egypt Valley (Thebes Reach)",
                StartPoint = new MapPoint2D(0f, -100f),
                EndPoint = new MapPoint2D(0f, 150f),
                BaseWidthMeters = 600f,
                CurrentWidthMeters = 600f,
                Navigability = RiverNavigabilityTier.DeepWaterChannel,
                IsFlooded = false
            });

            _riverSegments.Add(new RiverSegmentVisualData
            {
                SegmentId = 3,
                RiverName = "Nile - Middle Egypt Basin",
                StartPoint = new MapPoint2D(0f, 150f),
                EndPoint = new MapPoint2D(0f, 400f),
                BaseWidthMeters = 750f,
                CurrentWidthMeters = 750f,
                Navigability = RiverNavigabilityTier.DeepWaterChannel,
                IsFlooded = false
            });

            _riverSegments.Add(new RiverSegmentVisualData
            {
                SegmentId = 4,
                RiverName = "Nile - Lower Egypt Apex (Memphis Reach)",
                StartPoint = new MapPoint2D(0f, 400f),
                EndPoint = new MapPoint2D(0f, 600f),
                BaseWidthMeters = 900f,
                CurrentWidthMeters = 900f,
                Navigability = RiverNavigabilityTier.DeepWaterChannel,
                IsFlooded = false
            });

            _riverSegments.Add(new RiverSegmentVisualData
            {
                SegmentId = 5,
                RiverName = "Nile - Pelusiac Eastern Delta Branch (Per-Ramses)",
                StartPoint = new MapPoint2D(0f, 600f),
                EndPoint = new MapPoint2D(50f, 750f),
                BaseWidthMeters = 500f,
                CurrentWidthMeters = 500f,
                Navigability = RiverNavigabilityTier.NavigableCargoBarge,
                IsFlooded = false
            });

            _riverSegments.Add(new RiverSegmentVisualData
            {
                SegmentId = 6,
                RiverName = "Nile - Canopic Western Delta Branch (Alexandria/Rosetta)",
                StartPoint = new MapPoint2D(0f, 600f),
                EndPoint = new MapPoint2D(-80f, 750f),
                BaseWidthMeters = 550f,
                CurrentWidthMeters = 550f,
                Navigability = RiverNavigabilityTier.NavigableCargoBarge,
                IsFlooded = false
            });

            _riverSegments.Add(new RiverSegmentVisualData
            {
                SegmentId = 7,
                RiverName = "Bahr Yussef - Fayum Feeder Channel & Lake Moeris",
                StartPoint = new MapPoint2D(0f, 360f),
                EndPoint = new MapPoint2D(-95f, 420f),
                BaseWidthMeters = 240f,
                CurrentWidthMeters = 240f,
                Navigability = RiverNavigabilityTier.ShallowSkiffOnly,
                IsFlooded = false
            });

            _riverSegments.Add(new RiverSegmentVisualData
            {
                SegmentId = 8,
                RiverName = "Nile - Sebennytic Central Delta Branch",
                StartPoint = new MapPoint2D(0f, 600f),
                EndPoint = new MapPoint2D(0f, 780f),
                BaseWidthMeters = 480f,
                CurrentWidthMeters = 480f,
                Navigability = RiverNavigabilityTier.NavigableCargoBarge,
                IsFlooded = false
            });

            _riverSegments.Add(new RiverSegmentVisualData
            {
                SegmentId = 9,
                RiverName = "Nile - Mendesian Eastern Lagoon Branch",
                StartPoint = new MapPoint2D(0f, 600f),
                EndPoint = new MapPoint2D(35f, 770f),
                BaseWidthMeters = 420f,
                CurrentWidthMeters = 420f,
                Navigability = RiverNavigabilityTier.NavigableCargoBarge,
                IsFlooded = false
            });
        }

        private void InitializeTerrainChunks()
        {
            // Grid spanning -4 to +8 in X (each chunk ~100km), -3 to +12 in Y
            for (int cx = -4; cx <= 8; cx++)
            {
                for (int cy = -3; cy <= 12; cy++)
                {
                    var biome = ClassifyBiome(cx, cy);
                    var elev = ClassifyElevation(cx, cy);
                    float avgElev = elev switch
                    {
                        TerrainElevationClass.Depression => -50f,
                        TerrainElevationClass.LowlandRiverPlane => 20f,
                        TerrainElevationClass.AlluvialTerrace => 90f,
                        TerrainElevationClass.PlateauMesa => 320f,
                        TerrainElevationClass.RuggedHighlands => 850f,
                        _ => 1500f
                    };

                    _chunks[(cx, cy)] = new TerrainChunkVisualData
                    {
                        ChunkX = cx,
                        ChunkY = cy,
                        DominantBiome = biome,
                        ElevationClass = elev,
                        AverageElevationMeters = avgElev,
                        VegetationDensity = biome == BiomeVisualType.AlluvialRiverBasin ? 0.85f :
                                            biome == BiomeVisualType.DeltaWetlandMarsh ? 0.95f :
                                            biome == BiomeVisualType.CoastalScrub ? 0.40f : 0.05f,
                        MoistureSaturation = biome == BiomeVisualType.AlluvialRiverBasin ? 0.70f : 0.05f,
                        IsInundatedAlluvialBasin = false
                    };
                }
            }
        }

        private static BiomeVisualType ClassifyBiome(int cx, int cy)
        {
            // 1. Fayum Oasis (Lake Moeris basin, southwest of Memphis)
            if (cx == -1 && (cy == 4 || cy == 5)) return BiomeVisualType.FertileOasis;

            // 2. Nile Delta lowlands & coastal wetlands
            if (cx >= -2 && cx <= 2 && cy >= 6 && cy <= 8) return BiomeVisualType.DeltaWetlandMarsh;

            // 3. Nile river corridor (Upper & Middle Egypt)
            if (Math.Abs(cx) <= 1 && cy >= -2 && cy <= 6) return BiomeVisualType.AlluvialRiverBasin;

            // 4. Levant Coast (Gubla/Byblos reach)
            if (cx >= 3 && cx <= 5 && cy >= 9) return BiomeVisualType.CoastalScrub;

            // 5. Highlands and Desert Escarpments
            if (cx >= 2 && cy >= 2 && cy <= 7) return BiomeVisualType.RockyHighlandPlateau;
            if (cx <= -2 && cy >= 1 && cy <= 5) return BiomeVisualType.RockyHighlandPlateau;

            // 6. Arid Sand Desert (Western Sahara / Sinai / Eastern Desert)
            return BiomeVisualType.AridSandDesert;
        }

        private static TerrainElevationClass ClassifyElevation(int cx, int cy)
        {
            // Fayum depression (sunken basin below sea level)
            if (cx == -1 && (cy == 4 || cy == 5)) return TerrainElevationClass.Depression;

            // Nile Delta lowlands and river plain
            if (cx >= -2 && cx <= 2 && cy >= 6 && cy <= 8) return TerrainElevationClass.LowlandRiverPlane;
            if (Math.Abs(cx) <= 1 && cy >= -2 && cy <= 6) return TerrainElevationClass.LowlandRiverPlane;

            // Mountains and Highlands
            if (cx >= 3 && cy >= 9) return TerrainElevationClass.RuggedHighlands; // Lebanon mountains
            if (cx >= 2 && cy >= 3 && cy <= 7) return TerrainElevationClass.PlateauMesa; // Red Sea hills
            if (cx <= -2 && cy >= 1 && cy <= 5) return TerrainElevationClass.PlateauMesa; // Western Libyan escarpment
            return TerrainElevationClass.AlluvialTerrace;
        }

        /// <summary>
        /// Updates seasonal hydrology, flood surge expansion, and silt deposition based on simulation world state.
        /// Zero allocations.
        /// </summary>
        public void UpdateFromSimulation(SimulationWorld world)
        {
            if (world == null) return;

            var date = world.Clock.CurrentDate;
            _hydrology.CurrentSeason = ReadModelFactory.GetSeasonForMonth(date.Month);
            _hydrology.InundationPhase = ReadModelFactory.GetInundationPhase(date.Month);

            switch (_hydrology.InundationPhase)
            {
                case PresentationInundationPhase.RisingFlood:
                    _hydrology.FloodSurgeLevel = 0.65f;
                    _hydrology.RiverWidthMultiplier = 1.70f;
                    _hydrology.SiltDepositionIntensity = 0.75f;
                    _hydrology.WaterTurbidity = 0.85f;
                    break;

                case PresentationInundationPhase.PeakInundation:
                    _hydrology.FloodSurgeLevel = 1.0f;
                    _hydrology.RiverWidthMultiplier = 2.40f;
                    _hydrology.SiltDepositionIntensity = 1.0f;
                    _hydrology.WaterTurbidity = 0.95f;
                    break;

                case PresentationInundationPhase.RecedingWaters:
                    _hydrology.FloodSurgeLevel = 0.35f;
                    _hydrology.RiverWidthMultiplier = 1.30f;
                    _hydrology.SiltDepositionIntensity = 0.90f; // Silt deposited on mud flats
                    _hydrology.WaterTurbidity = 0.50f;
                    break;

                default: // DryBasin
                    _hydrology.FloodSurgeLevel = 0.05f;
                    _hydrology.RiverWidthMultiplier = 1.0f;
                    _hydrology.SiltDepositionIntensity = 0.10f;
                    _hydrology.WaterTurbidity = 0.20f;
                    break;
            }

            // Update river widths and flood flags
            for (int i = 0; i < _riverSegments.Count; i++)
            {
                var r = _riverSegments[i];
                r.CurrentWidthMeters = r.BaseWidthMeters * _hydrology.RiverWidthMultiplier;
                r.IsFlooded = _hydrology.InundationPhase == PresentationInundationPhase.PeakInundation ||
                              _hydrology.InundationPhase == PresentationInundationPhase.RisingFlood;
            }

            // Update alluvial chunks
            bool floodActive = _hydrology.InundationPhase == PresentationInundationPhase.PeakInundation;
            foreach (var chunk in _chunks.Values)
            {
                if (chunk.DominantBiome == BiomeVisualType.AlluvialRiverBasin || chunk.DominantBiome == BiomeVisualType.DeltaWetlandMarsh)
                {
                    chunk.IsInundatedAlluvialBasin = floodActive;
                    chunk.MoistureSaturation = _hydrology.FloodSurgeLevel;
                }
            }
        }
    }
}
