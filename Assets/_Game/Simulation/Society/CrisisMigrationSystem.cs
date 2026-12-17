using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Society
{
    /// <summary>
    /// Coordinates cross-border crisis migration, refugee flight from famine/war,
    /// and scholar/master artisan mobility transferring skills and technologies.
    /// Strictly conserves human population (zero free population generation).
    /// </summary>
    public static class CrisisMigrationSystem
    {
        public static void StepMonthly(SimulationWorld world, HistoricalDate currentDate)
        {
            if (world == null) return;

            // 1. Scan settlements for acute crises (Famine or War Devastation)
            foreach (var sourceSettlement in world.Settlements)
            {
                if (sourceSettlement.Cohorts == null || sourceSettlement.Cohorts.Count == 0) continue;

                var sourceMarket = world.GetMarket(sourceSettlement.AssociatedMarketId);
                var sourcePolity = world.GetPolity(sourceSettlement.KingdomId);

                // Crisis condition: famine or severe unrest
                bool isFamine = sourceMarket != null &&
                                sourceMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec) &&
                                grainRec.CurrentStock < 100f &&
                                sourcePolity != null && sourcePolity.GranaryGrainTons < 150f;

                bool isWarStrained = sourcePolity != null &&
                                     sourcePolity.PublicDiscontent > 0.60f &&
                                     sourcePolity.Stability < 0.35f;

                if (isFamine || isWarStrained)
                {
                    // Find a suitable destination settlement with food surplus
                    SettlementState destSettlement = null;
                    foreach (var candidate in world.Settlements)
                    {
                        if (candidate.SettlementId == sourceSettlement.SettlementId) continue;

                        var candMarket = world.GetMarket(candidate.AssociatedMarketId);
                        if (candMarket != null && candMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var candGrain) && candGrain.CurrentStock > 500f)
                        {
                            destSettlement = candidate;
                            break;
                        }
                    }

                    if (destSettlement != null)
                    {
                        // Displace 3% of the first available cohort
                        var cohort = sourceSettlement.Cohorts[0];
                        if (cohort.Headcount > 100)
                        {
                            uint displacedCount = (uint)Math.Max(10, cohort.Headcount * 0.03f);
                            cohort.Headcount -= displacedCount;

                            // Transfer directly to destination (population conservation)
                            if (destSettlement.Cohorts.Count > 0)
                            {
                                destSettlement.Cohorts[0].Headcount += displacedCount;
                            }
                            else
                            {
                                destSettlement.AddCohort(new DemographicCohort(
                                    1, destSettlement.KingdomId, destSettlement.SettlementId, destSettlement.TerritoryId,
                                    AgeBracket.Adult, Game.International.Labor.ProfessionCategory.BasicAgriculturalLabor,
                                    Game.International.Labor.SkillTier.TierI_Apprentice, displacedCount, true));
                            }

                            // Record in diplomacy refugee flow & chronicle
                            world.Diplomacy?.DispatchRefugeeFlow(
                                sourceSettlement.TerritoryId,
                                destSettlement.SettlementId,
                                (int)displacedCount,
                                0.35f,
                                1,
                                "KemeticRefugee",
                                14,
                                false,
                                currentDate,
                                world.Chronicle);

                            world.Chronicle?.RecordEvent(
                                0,
                                InternationalEventType.RefugeeWaveArrived,
                                sourceSettlement.KingdomId,
                                destSettlement.SettlementId,
                                sourceSettlement.TerritoryId,
                                currentDate,
                                2,
                                $"[Crisis Migration] {displacedCount} refugees fled famine in {sourceSettlement.Name} to seek shelter in {destSettlement.Name}.");
                        }
                    }
                }
            }

            // 2. Specialist & Scholar Mobility
            // Master artisans and scribes migrate toward prosperous kingdoms with House of Life academies
            foreach (var settlement in world.Settlements)
            {
                var polity = world.GetPolity(settlement.KingdomId);
                if (polity == null) continue;

                // If kingdom is Rising or Prospering and has high legitimacy
                if ((polity.LifecycleStage == PolityLifecycleStage.Rising || polity.LifecycleStage == PolityLifecycleStage.Prospering) &&
                    polity.Legitimacy > 0.85f && settlement.Workshops != null)
                {
                    for (int w = 0; w < settlement.Workshops.Count; w++)
                    {
                        var ws = settlement.Workshops[w];

                        if (!ws.HasForeignMasterExpert && !ws.HasMasterArtisan && polity.TreasurySilverDeben > 1000f)
                        {
                            // Attract foreign master craftsman
                            ws.HasForeignMasterExpert = true;
                            polity.TreasurySilverDeben -= 50f; // Guild stipend

                            world.Chronicle?.RecordEvent(
                                0,
                                InternationalEventType.ProductionCycleCompleted,
                                polity.KingdomId,
                                settlement.SettlementId,
                                1,
                                currentDate,
                                2,
                                $"[Specialist Migration] Foreign master artisan settled in {settlement.Name}, elevating workshop metallurgy & craft expertise.");
                            break;
                        }
                    }
                }
            }
        }
    }
}
