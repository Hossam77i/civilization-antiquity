using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Presentation.Views;
using Game.Civics;
using Game.Simulation.Monuments;
using Game.Simulation.World;

namespace Game.Presentation.Visualization
{
    /// <summary>
    /// Procedural visual description of an urban district or civic quarter.
    /// </summary>
    public sealed class VisualDistrictDescriptor
    {
        public string DistrictName { get; init; }
        public string BuildingStyleKey { get; init; }
        public int BuildingCount { get; init; }
        public float VisualRadiusMeters { get; init; }
        public float ActivityDensity { get; init; }
    }

    /// <summary>
    /// Procedural visual identity derived dynamically from simulation state.
    /// Never uses fixed city templates; evolves as the settlement grows, industrializes, or contracts.
    /// </summary>
    public sealed class SettlementVisualIdentity
    {
        public uint SettlementId { get; init; }
        public string SettlementName { get; init; }
        public SpecializationVisualType Specialization { get; init; }
        public float UrbanScaleFactor { get; init; }
        public float OverallWealthTier { get; init; }
        public IReadOnlyList<VisualDistrictDescriptor> Districts { get; init; }

        public static SettlementVisualIdentity DeriveFromSimulation(SimulationWorld world, uint settlementId)
        {
            if (world == null) return null;
            var settlement = world.GetSettlement(settlementId);
            if (settlement == null) return null;

            var municipality = world.Municipalities?.GetMunicipality(settlementId);
            var spec = municipality != null ? municipality.CurrentSpecialization : UrbanSpecializationType.UnspecializedTown;
            var specVisual = ReadModelFactory.ResolveSpecializationVisual(spec);

            float scale = Math.Clamp(settlement.TotalPopulation / 200f, 1.0f, 15.0f);

            var districts = new List<VisualDistrictDescriptor>(6);

            // 1. Residential & Civic Quarter
            int resCount = Math.Max(2, (int)(settlement.TotalPopulation / 100));
            districts.Add(new VisualDistrictDescriptor
            {
                DistrictName = "Residential Mudbrick Insulae",
                BuildingStyleKey = "nile_mudbrick_residential",
                BuildingCount = resCount,
                VisualRadiusMeters = 50f * scale,
                ActivityDensity = 0.75f
            });

            // 2. Agricultural Granaries & Storage
            var market = world.GetMarket(settlementId);
            float grainStock = 0f;
            if (market != null && market.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec))
            {
                grainStock = grainRec.CurrentStock;
            }
            if (grainStock > 50f || spec == UrbanSpecializationType.AgriculturalGranaryHub)
            {
                int granaryCount = Math.Max(1, (int)(grainStock / 300f));
                districts.Add(new VisualDistrictDescriptor
                {
                    DistrictName = "Royal Granary Silos",
                    BuildingStyleKey = "cylindrical_mudbrick_silo",
                    BuildingCount = granaryCount,
                    VisualRadiusMeters = 30f,
                    ActivityDensity = 0.60f
                });
            }

            // 3. Craft Workshops & Foundries
            int workshopCount = 0;
            for (int i = 0; i < world.Workshops.Count; i++)
            {
                if (world.Workshops[i].SettlementId == settlementId) workshopCount++;
            }
            if (workshopCount > 0)
            {
                districts.Add(new VisualDistrictDescriptor
                {
                    DistrictName = "Metallurgical & Artisan Quarter",
                    BuildingStyleKey = "bronze_crucible_workshop",
                    BuildingCount = workshopCount,
                    VisualRadiusMeters = 35f,
                    ActivityDensity = 0.85f
                });
            }

            // 4. Harbor & River Wharves
            bool isPort = false;
            if (world.Trade != null)
            {
                for (int p = 0; p < world.Trade.Ports.Count; p++)
                {
                    if (world.Trade.Ports[p].SettlementId == settlementId) { isPort = true; break; }
                }
            }
            if (isPort || spec == UrbanSpecializationType.MaritimeHarborAndShipyard)
            {
                districts.Add(new VisualDistrictDescriptor
                {
                    DistrictName = "Waterfront Harbor Wharves",
                    BuildingStyleKey = "riverine_limestone_quay",
                    BuildingCount = 4,
                    VisualRadiusMeters = 60f,
                    ActivityDensity = 0.90f
                });
            }

            // 5. Military Barracks & Fortress Walls
            int garrison = 0;
            for (int f = 0; f < world.Formations.Count; f++)
            {
                if (world.Formations[f].SettlementId == settlementId) garrison += (int)world.Formations[f].TotalHeadcount;
            }
            if (garrison > 0 || spec == UrbanSpecializationType.FortifiedMilitaryGarrison)
            {
                districts.Add(new VisualDistrictDescriptor
                {
                    DistrictName = "Garrison Bastion & Drill Grounds",
                    BuildingStyleKey = "rammed_earth_fortress_wall",
                    BuildingCount = Math.Max(1, garrison / 100),
                    VisualRadiusMeters = 40f,
                    ActivityDensity = 0.70f
                });
            }

            return new SettlementVisualIdentity
            {
                SettlementId = settlementId,
                SettlementName = settlement.Name,
                Specialization = specVisual,
                UrbanScaleFactor = scale,
                OverallWealthTier = Math.Clamp(scale / 5f, 0.5f, 3.0f),
                Districts = districts
            };
        }
    }
}
