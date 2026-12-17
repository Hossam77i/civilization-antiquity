using System;
using System.Collections.Generic;
using Game.International.Labor;
using Game.Presentation.Views;
using Game.Simulation.Health;
using Game.Simulation.World;

namespace Game.Presentation.World.Population
{
    /// <summary>
    /// Pure C# presentation system deriving aggregate crowd density fields, diurnal activity rhythms,
    /// and occupational labor flows directly from simulation cohorts and health states.
    /// Strictly maintains the ZERO GameObjects per citizen architectural invariant.
    /// </summary>
    public sealed class PopulationVisualSystem
    {
        private readonly Dictionary<uint, SettlementCrowdDensityData> _crowdData = new(32);

        public Dictionary<uint, SettlementCrowdDensityData> CrowdData => _crowdData;

        public bool TryGetCrowdData(uint settlementId, out SettlementCrowdDensityData data)
        {
            return _crowdData.TryGetValue(settlementId, out data);
        }

        public void UpdateFromSimulation(SimulationWorld world)
        {
            if (world == null) return;

            var season = ReadModelFactory.GetSeasonForMonth(world.Clock.CurrentDate.Month);

            foreach (var s in world.Settlements)
            {
                if (!_crowdData.TryGetValue(s.SettlementId, out var crowd))
                {
                    crowd = new SettlementCrowdDensityData { SettlementId = s.SettlementId };
                    _crowdData[s.SettlementId] = crowd;
                }

                crowd.TotalSouls = s.TotalPopulation;
                crowd.DensityTier = s.TotalPopulation switch
                {
                    >= 2000 => CrowdDensityTier.SwarmingBustle,
                    >= 800 => CrowdDensityTier.DenseCrowd,
                    >= 250 => CrowdDensityTier.Moderate,
                    _ => CrowdDensityTier.Sparse
                };

                // Occupational breakdown driven directly by settlement workforce allocation
                var wf = s.Workforce;
                if (wf != null && wf.TotalWorkforce > 0)
                {
                    float denom = wf.TotalWorkforce;
                    crowd.FarmerRatio = Math.Clamp(wf.Farmers / denom, 0.05f, 0.85f);
                    crowd.ArtisanRatio = Math.Clamp((wf.Artisans + wf.Laborers) / denom, 0.05f, 0.60f);
                    crowd.MerchantRatio = Math.Clamp((wf.Merchants + wf.Officials + wf.Specialists + wf.Priests + wf.Scribes) / denom, 0.04f, 0.45f);
                    crowd.GarrisonRatio = Math.Clamp(wf.Soldiers / denom, 0.02f, 0.40f);
                }
                else
                {
                    uint totalHeadcount = 0, farmers = 0, artisans = 0;
                    var cohorts = s.Cohorts;
                    for (int c = 0; c < cohorts.Count; c++)
                    {
                        var ch = cohorts[c];
                        totalHeadcount += ch.Headcount;
                        if (ch.Profession == ProfessionCategory.BasicAgriculturalLabor) farmers += ch.Headcount;
                        else if (ch.Profession == ProfessionCategory.CraftMason ||
                                 ch.Profession == ProfessionCategory.CraftMetallurgist ||
                                 ch.Profession == ProfessionCategory.CraftCarpenter) artisans += ch.Headcount;
                    }

                    crowd.FarmerRatio = totalHeadcount > 0 ? (float)farmers / totalHeadcount : 0.60f;
                    crowd.ArtisanRatio = totalHeadcount > 0 ? (float)artisans / totalHeadcount : 0.20f;
                    crowd.MerchantRatio = 0.15f;
                    crowd.GarrisonRatio = 0.05f;
                }

                // Epidemic suppression
                var health = world.Health?.GetOrCreateSettlementHealth(s.SettlementId);
                bool quarantined = health != null && health.ActivePolicy == EpidemicResponsePolicy.Quarantine;
                crowd.EpidemicSuppressionFactor = quarantined ? 0.25f : health?.OverallHealthScore ?? 1.0f;

                // Activity factors
                crowd.MarketBustleFactor = Math.Clamp(0.85f * crowd.EpidemicSuppressionFactor, 0.1f, 1.0f);
                crowd.WorkshopLaborDensity = Math.Clamp(crowd.ArtisanRatio * 2.0f * crowd.EpidemicSuppressionFactor, 0.1f, 1.0f);
                crowd.FieldLaborDensity = season == PresentationSeason.ShemuHarvestDry
                    ? Math.Clamp(crowd.FarmerRatio * 1.5f * crowd.EpidemicSuppressionFactor, 0.1f, 1.0f)
                    : Math.Clamp(crowd.FarmerRatio * 0.7f * crowd.EpidemicSuppressionFactor, 0.1f, 1.0f);
                crowd.HarborBustleFactor = 0.65f * crowd.EpidemicSuppressionFactor;

                // Diurnal cycle
                crowd.CurrentActivityCycle = DiurnalActivityCycle.MorningMarketPeak;
            }
        }
    }
}
