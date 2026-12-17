using System;
using System.Collections.Generic;
using Game.Civics;
using Game.Economy.Commerce;
using Game.Presentation.Map;
using Game.Presentation.Views;
using Game.Simulation.Health;
using Game.Simulation.World;

namespace Game.Presentation.World.Settlements
{
    /// <summary>
    /// Pure C# presentation system deriving settlement layouts, district footprints, skyline tiers,
    /// and visual expansion/contraction directly from simulation population and municipal state.
    /// </summary>
    public sealed class SettlementVisualSystem
    {
        private readonly Dictionary<uint, SettlementSpatialLayout> _layouts = new(32);

        public Dictionary<uint, SettlementSpatialLayout> Layouts => _layouts;

        public bool TryGetLayout(uint settlementId, out SettlementSpatialLayout layout)
        {
            return _layouts.TryGetValue(settlementId, out layout);
        }

        /// <summary>
        /// Updates settlement footprints, districts, and decay indicators from simulation world state.
        /// Zero heap allocations in steady state.
        /// </summary>
        public void UpdateFromSimulation(SimulationWorld world)
        {
            if (world == null) return;

            foreach (var s in world.Settlements)
            {
                if (!_layouts.TryGetValue(s.SettlementId, out var layout))
                {
                    layout = new SettlementSpatialLayout
                    {
                        SettlementId = s.SettlementId,
                        Name = s.Name,
                        Position = MapCoordinateConverter.GetHistoricalSettlementPosition(s.SettlementId)
                    };
                    _layouts[s.SettlementId] = layout;
                }

                uint prevPop = layout.Population;
                layout.Population = s.TotalPopulation;

                // 1. Expansion State derived from demographic trajectory
                if (s.TotalPopulation < 50)
                    layout.ExpansionState = UrbanExpansionState.DepopulatedRuins;
                else if (prevPop > 0 && s.TotalPopulation > (uint)(prevPop * 1.02f))
                    layout.ExpansionState = UrbanExpansionState.Expanding;
                else if (prevPop > 0 && s.TotalPopulation < (uint)(prevPop * 0.95f))
                    layout.ExpansionState = UrbanExpansionState.Contracting;
                else
                    layout.ExpansionState = UrbanExpansionState.Stable;

                // 2. Footprint Radius scales with population density: sqrt(pop)
                layout.FootprintRadiusMeters = Math.Clamp(50f + (MathF.Sqrt(s.TotalPopulation) * 12.0f), 60f, 1500f);

                // 3. Skyline Tier
                if (s.TotalPopulation >= 2500 || s.SettlementId == 1) // Thebes
                    layout.SkylineTier = SettlementSkylineTier.ImperialDynasticCapital;
                else if (s.TotalPopulation >= 1000)
                    layout.SkylineTier = SettlementSkylineTier.ProvincialMetropolis;
                else if (s.TotalPopulation >= 300)
                    layout.SkylineTier = SettlementSkylineTier.WalledTown;
                else
                    layout.SkylineTier = SettlementSkylineTier.HamletVillage;

                // 4. Fortification Style
                layout.FortificationStyle = layout.SkylineTier switch
                {
                    SettlementSkylineTier.ImperialDynasticCapital => WallFortificationStyle.DressedLimestoneFortressWall,
                    SettlementSkylineTier.ProvincialMetropolis => WallFortificationStyle.RammedEarthBastion,
                    SettlementSkylineTier.WalledTown => WallFortificationStyle.PalisadeDitch,
                    _ => WallFortificationStyle.UnwalledOpenSettlement
                };

                // 5. Municipal Specialization
                var muni = world.Municipalities?.GetMunicipality(s.SettlementId);
                var spec = muni != null ? muni.CurrentSpecialization : UrbanSpecializationType.UnspecializedTown;
                layout.Specialization = ReadModelFactory.ResolveSpecializationVisual(spec);

                // 5b. Cultural Tradition & Architectural Style
                if (world.Culture != null && world.Culture.SettlementCulture.TryGetValue(s.SettlementId, out var culture))
                {
                    layout.CulturalPrestigeScore = culture.CulturalPrestige;
                    layout.CulturalTraditionStyle = s.KingdomId == 1
                        ? (culture.CulturalPrestige > 60f ? "Monumental Dynastic Pharaonic" : "Classical Nile Valley")
                        : "Levantine Canaanite";
                }
                else
                {
                    layout.CulturalTraditionStyle = s.KingdomId == 1 ? "Classical Nile Valley" : "Levantine Canaanite";
                }

                // 6. Districts Composition
                layout.Districts.Clear();
                int baseResidential = Math.Max(2, (int)(s.TotalPopulation / 120));
                layout.Districts.Add(new DistrictVisualModel
                {
                    DistrictType = UrbanDistrictType.Residential,
                    Name = "Mudbrick Residential Insulae",
                    CenterOffset = new MapPoint2D(0f, 0f),
                    RadiusMeters = layout.FootprintRadiusMeters * 0.60f,
                    EstimatedBuildingCount = baseResidential,
                    ActivityDensity = 0.85f,
                    MaintenanceCondition = 0.90f
                });

                // Market Quarter
                var market = world.GetMarket(s.SettlementId);
                if (market != null)
                {
                    layout.Districts.Add(new DistrictVisualModel
                    {
                        DistrictType = UrbanDistrictType.MarketSquare,
                        Name = "Central Market Bazaar",
                        CenterOffset = new MapPoint2D(15f, 20f),
                        RadiusMeters = 35f,
                        EstimatedBuildingCount = Math.Max(2, market.RegisteredCommodities.Count / 2),
                        ActivityDensity = 0.95f,
                        MaintenanceCondition = 0.85f
                    });
                }

                // Artisan Workshop Quarter
                int workshopCount = 0;
                for (int w = 0; w < world.Workshops.Count; w++)
                {
                    if (world.Workshops[w].SettlementId == s.SettlementId) workshopCount++;
                }
                if (workshopCount > 0)
                {
                    layout.Districts.Add(new DistrictVisualModel
                    {
                        DistrictType = UrbanDistrictType.ArtisanCraftQuarter,
                        Name = "Artisan Metallurgy & Pottery Quarter",
                        CenterOffset = new MapPoint2D(-25f, 15f),
                        RadiusMeters = 40f,
                        EstimatedBuildingCount = workshopCount,
                        ActivityDensity = 0.80f,
                        MaintenanceCondition = 0.80f
                    });
                }

                // Temple Sanctuary
                if (layout.SkylineTier >= SettlementSkylineTier.WalledTown)
                {
                    layout.Districts.Add(new DistrictVisualModel
                    {
                        DistrictType = UrbanDistrictType.TemplePrecinct,
                        Name = "Temple Sanctuary Enclosure",
                        CenterOffset = new MapPoint2D(20f, -30f),
                        RadiusMeters = 50f,
                        EstimatedBuildingCount = layout.SkylineTier == SettlementSkylineTier.ImperialDynasticCapital ? 4 : 1,
                        ActivityDensity = 0.65f,
                        MaintenanceCondition = 0.95f
                    });
                }

                // 7. Health / Epidemic / Decay Feedback
                var health = world.Health?.GetOrCreateSettlementHealth(s.SettlementId);
                bool isQuarantined = health != null && health.ActivePolicy == EpidemicResponsePolicy.Quarantine;
                layout.Decay.IsQuarantinedPerimeter = isQuarantined;

                if (health != null && health.OverallHealthScore < 0.60f)
                {
                    layout.Decay.AbandonedStructuresCount = (int)((1.0f - health.OverallHealthScore) * 15f);
                    layout.Decay.RubbleDensity = 0.40f;
                }
                else
                {
                    layout.Decay.AbandonedStructuresCount = 0;
                    layout.Decay.RubbleDensity = 0.05f;
                }
            }
        }
    }
}
