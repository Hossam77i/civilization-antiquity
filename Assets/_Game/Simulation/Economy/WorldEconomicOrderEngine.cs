using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Simulation.World;

namespace Game.Simulation.Economy
{
    /// <summary>
    /// Evaluates and classifies the macro-systemic World Economic Order.
    /// STRICT ARCHITECTURAL INVARIANT:
    /// WorldEconomicOrderState is an emergent, analytical read-only classification derived from underlying facts.
    /// It NEVER directly mutates simulation state or grants artificial bonuses.
    /// </summary>
    public sealed class WorldEconomicOrderEngine
    {
        public WorldEconomicOrderState CurrentEconomicOrder { get; private set; }
        public WorldEconomicOrderState CurrentOrder => CurrentEconomicOrder;
        public float GlobalTradeIntegrationIndex { get; private set; }   // 0.0f = autarkic isolation, 1.0f = hyper-integrated
        public float GlobalMarketLiquidityIndex { get; private set; }    // 0.0f = frozen, 1.0f = fluid
        public string OrderStateRationale { get; private set; }
        public int DaysInCurrentOrder { get; private set; }

        public uint DominantCommercialHubSettlementId { get; private set; }
        public uint DominantAgriculturalHeartlandSettlementId { get; private set; }

        public WorldEconomicOrderEngine()
        {
            CurrentEconomicOrder = WorldEconomicOrderState.AgrarianTributary;
            GlobalTradeIntegrationIndex = 0.40f;
            GlobalMarketLiquidityIndex = 0.60f;
            OrderStateRationale = "Bronze Age agrarian tributary networks centered on royal temple and palace redistribution.";
            DaysInCurrentOrder = 0;
            DominantCommercialHubSettlementId = 1;
            DominantAgriculturalHeartlandSettlementId = 1;
        }

        public void Clear()
        {
            CurrentEconomicOrder = WorldEconomicOrderState.AgrarianTributary;
            GlobalTradeIntegrationIndex = 0.40f;
            GlobalMarketLiquidityIndex = 0.60f;
            OrderStateRationale = "Reset.";
            DaysInCurrentOrder = 0;
            DominantCommercialHubSettlementId = 1;
            DominantAgriculturalHeartlandSettlementId = 1;
        }

        public void RestoreState(WorldEconomicOrderState state, string rationale, int daysInOrder)
        {
            CurrentEconomicOrder = state;
            OrderStateRationale = rationale ?? string.Empty;
            DaysInCurrentOrder = daysInOrder;
        }

        /// <summary>
        /// Seasonal / Annual evaluation of global economic order state.
        /// </summary>
        public void EvaluateEconomicOrder(
            SimulationWorld world,
            EnterpriseAndFirmSystem firms,
            CreditAndBankingSystem credit,
            EconomicCrisisEngine crisisEngine)
        {
            if (world == null) return;

            DaysInCurrentOrder += 90;

            // 1. Analyze active crises
            int activeCrises = 0;
            if (crisisEngine != null)
            {
                foreach (var kvp in crisisEngine.KingdomCrises)
                {
                    if (kvp.Value.CurrentCrisis != EconomicCrisisType.None)
                        activeCrises++;
                }
            }

            // 2. Analyze trade network integration and commercial firm activity
            int merchantFirmsCount = 0;
            int totalActiveFirms = 0;
            if (firms != null)
            {
                for (int i = 0; i < firms.Firms.Count; i++)
                {
                    if (firms.Firms[i].IsSolvent)
                    {
                        totalActiveFirms++;
                        if (firms.Firms[i].FirmType == FirmType.MerchantHouse || firms.Firms[i].FirmType == FirmType.TradingCompany)
                        {
                            merchantFirmsCount++;
                        }
                    }
                }
            }

            // 3. Trade route connectivity
            int activeRoutes = world.Trade?.Routes?.Count ?? 0;
            GlobalTradeIntegrationIndex = Math.Clamp((activeRoutes / 10f) * 0.5f + (merchantFirmsCount / 8f) * 0.5f, 0.10f, 0.95f);
            GlobalMarketLiquidityIndex = credit?.SystemicCreditAvailabilityIndex ?? 0.70f;

            WorldEconomicOrderState nextOrder;
            string rationale;

            if (activeCrises >= 2)
            {
                nextOrder = WorldEconomicOrderState.CrisisEconomy;
                rationale = $"Multiple systemic economic crises ({activeCrises} active) have destabilized trade corridors and food security.";
            }
            else if (GlobalTradeIntegrationIndex < 0.20f && activeCrises >= 1)
            {
                nextOrder = WorldEconomicOrderState.FragmentedDepression;
                rationale = "Inter-regional trade routes are severed or interdicted; polities operate in isolated subsistence autarky.";
            }
            else if (merchantFirmsCount >= 4 && GlobalTradeIntegrationIndex > 0.65f)
            {
                nextOrder = WorldEconomicOrderState.IntegratedMaritimeLeague;
                rationale = "A flourishing international network of maritime trade, merchant companies, and port hubs drives cross-cultural prosperity.";
            }
            else if (totalActiveFirms >= 5 && GlobalTradeIntegrationIndex > 0.45f)
            {
                nextOrder = WorldEconomicOrderState.RegionalCommercial;
                rationale = "Vibrant regional commercial markets connect urban craft centers and merchant houses.";
            }
            else
            {
                nextOrder = WorldEconomicOrderState.AgrarianTributary;
                rationale = "Traditional agrarian tributary economy where palace and temple estates collect agricultural surpluses.";
            }

            if (nextOrder != CurrentEconomicOrder)
            {
                CurrentEconomicOrder = nextOrder;
                DaysInCurrentOrder = 0;
                OrderStateRationale = rationale;

                world.Chronicle?.RecordEvent(
                    world.Clock.CurrentDate,
                    $"Global Economic Shift: World economic order transitioned to '{CurrentEconomicOrder}'. {rationale}");
            }
            else
            {
                OrderStateRationale = rationale;
            }
        }
    }
}
