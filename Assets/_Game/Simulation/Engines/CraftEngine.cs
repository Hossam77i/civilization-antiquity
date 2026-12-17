using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Research;
using Game.Simulation.Crafts;
using Game.Simulation.Trade;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Engines
{
    /// <summary>
    /// Executes daily cycle tracking and weekly industrial workshop manufacturing cycles across all settlements.
    /// Audits technology capability gates, multi-input raw material requirements, operating costs,
    /// storage capacity limits, tool efficiency multipliers, and deposits finished products and byproducts.
    /// Free of LINQ allocations.
    /// </summary>
    public sealed class CraftEngine
    {
        public void StepDailyProgress(IList<Workshop> workshops)
        {
            if (workshops == null) return;
            for (int i = 0; i < workshops.Count; i++)
            {
                var ws = workshops[i];
                if (ws == null) continue;
                if (ws.IsPausedByPlayer || ws.IsUnderConstruction || (ws.IsRetooling && !ws.IsHybridTransitionRetooling)) continue;
                float dur = Math.Max(1f, ws.ProductionDurationDays);
                ws.CycleProgressDays = (ws.CycleProgressDays + 1f) % dur;
            }
        }

        public void ExecuteWeeklyProduction(
            IList<Workshop> workshops,
            IReadOnlyDictionary<ushort, CraftDefinition> crafts,
            IDictionary<uint, SettlementState> settlements,
            IDictionary<uint, MarketState> markets,
            IReadOnlyList<TechnologyState> technologies,
            HistoricalDate currentDate,
            Game.Science.Materials.MaterialSynthesisEngine materialEngine = null,
            Game.Science.Materials.MaterialSubstitutionEngine substitutionEngine = null,
            IDictionary<uint, PolityState> polities = null,
            IReadOnlyList<StorageFacility> storageFacilities = null)
        {
            if (workshops == null || crafts == null || settlements == null || markets == null) return;

            for (int i = 0; i < workshops.Count; i++)
            {
                var workshop = workshops[i];
                if (!crafts.TryGetValue(workshop.CraftId, out var craftDef)) continue;
                if (!settlements.TryGetValue(workshop.SettlementId, out var settlement)) continue;
                if (!markets.TryGetValue(settlement.AssociatedMarketId, out var market)) continue;

                // Find host kingdom technology matching craft prerequisite
                TechnologyState hostTech = null;
                if (craftDef.RequiredTechnologyId > 0 && technologies != null)
                {
                    for (int t = 0; t < technologies.Count; t++)
                    {
                        var tech = technologies[t];
                        if (tech.KingdomId == workshop.KingdomId && tech.TechnologyId == craftDef.RequiredTechnologyId)
                        {
                            hostTech = tech;
                            break;
                        }
                    }
                }

                PolityState hostPolity = null;
                polities?.TryGetValue(workshop.KingdomId, out hostPolity);

                StorageFacility linkedStorage = null;
                if (storageFacilities != null)
                {
                    for (int s = 0; s < storageFacilities.Count; s++)
                    {
                        var st = storageFacilities[s];
                        if (st.SettlementId == workshop.SettlementId && st.IsOperational)
                        {
                            linkedStorage = st;
                            break;
                        }
                    }
                }

                float techEffMult = TechnologyEffectHelper.GetCraftEfficiencyMultiplier(technologies, workshop.KingdomId, craftDef.CraftId);
                workshop.ExecuteWeeklyProduction(craftDef, market, hostTech, materialEngine, substitutionEngine, hostPolity, linkedStorage, techEffMult);
            }
        }
    }
}
