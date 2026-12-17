using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Simulation.World;

namespace Game.Simulation.Economy
{
    public sealed class KingdomEconomicCrisisState
    {
        public uint KingdomId { get; init; }
        public EconomicCrisisType CurrentCrisis { get; set; }
        public EconomicCrisisType CrisisType => CurrentCrisis;
        public float CrisisSeverity01 { get; set; }
        public string CausalExplanation { get; set; }
        public int DaysInCrisis { get; set; }

        public KingdomEconomicCrisisState(uint kingdomId)
        {
            KingdomId = kingdomId;
            CurrentCrisis = EconomicCrisisType.None;
            CrisisSeverity01 = 0f;
            CausalExplanation = "Economy operating under standard equilibrium.";
            DaysInCrisis = 0;
        }
    }

    /// <summary>
    /// Evaluates and detects emergent macroeconomic crises.
    /// Invariant: ZERO scripted crisis calendars; all shocks emerge purely from physical shortages,
    /// financial panics, or debt defaults.
    /// </summary>
    public sealed class EconomicCrisisEngine
    {
        private readonly Dictionary<uint, KingdomEconomicCrisisState> _kingdomCrises = new();

        public IReadOnlyDictionary<uint, KingdomEconomicCrisisState> KingdomCrises => _kingdomCrises;

        public void Clear()
        {
            _kingdomCrises.Clear();
        }

        public KingdomEconomicCrisisState GetOrCreateState(uint kingdomId)
        {
            if (_kingdomCrises.TryGetValue(kingdomId, out var state))
            {
                return state;
            }
            state = new KingdomEconomicCrisisState(kingdomId);
            _kingdomCrises[kingdomId] = state;
            return state;
        }

        public List<KingdomEconomicCrisisState> GetActiveCrisesForKingdom(uint kingdomId)
        {
            var result = new List<KingdomEconomicCrisisState>();
            if (_kingdomCrises.TryGetValue(kingdomId, out var state) && state.CurrentCrisis != EconomicCrisisType.None)
            {
                result.Add(state);
            }
            return result;
        }

        public void RestoreCrisisState(uint kingdomId, EconomicCrisisType crisisType, float severity, int daysInCrisis, string explanation = "")
        {
            var state = GetOrCreateState(kingdomId);
            state.CurrentCrisis = crisisType;
            state.CrisisSeverity01 = severity;
            state.DaysInCrisis = daysInCrisis;
            state.CausalExplanation = string.IsNullOrEmpty(explanation) ? "Restored from save state." : explanation;
        }

        /// <summary>
        /// Monthly scan for emergent crises across food, financial, and commodity markets.
        /// </summary>
        public void StepMonthly(
            SimulationWorld world,
            HouseholdEconomySystem households,
            CreditAndBankingSystem credit,
            CurrencyAndMonetarySystem monetary)
        {
            if (world == null) return;

            foreach (var polity in world.Polities)
            {
                var crisisState = GetOrCreateState(polity.KingdomId);
                var previousCrisis = crisisState.CurrentCrisis;
                EconomicCrisisType nextCrisis = EconomicCrisisType.None;
                float severity = 0f;
                string explanation = "Economy stable.";

                // 1. Check Famine (Household food security index)
                var settlements = world.Settlements;
                float totalFoodSecurity = 0f;
                int settlementCount = 0;

                if (households != null)
                {
                    for (int st = 0; st < households.Strata.Count; st++)
                    {
                        var stratum = households.Strata[st];
                        var s = world.GetSettlement(stratum.SettlementId);
                        if (s != null && s.KingdomId == polity.KingdomId)
                        {
                            totalFoodSecurity += stratum.FoodSecurityIndex;
                            settlementCount++;
                        }
                    }
                }

                float avgFoodSecurity = settlementCount > 0 ? (totalFoodSecurity / settlementCount) : 1.0f;

                if (avgFoodSecurity < 0.65f || polity.GranaryGrainTons < 50f)
                {
                    nextCrisis = EconomicCrisisType.CropFailureFamine;
                    severity = Math.Clamp(1.0f - avgFoodSecurity, 0.3f, 1.0f);
                    explanation = $"Severe harvest shortage: Granary grain collapsed to {polity.GranaryGrainTons:F0} tons. Household food security dropped to {avgFoodSecurity * 100f:F0}%.";
                }
                // 2. Check Credit Contraction Panic
                else if (credit != null && credit.SystemicCreditAvailabilityIndex < 0.40f)
                {
                    nextCrisis = EconomicCrisisType.CreditContractionPanic;
                    severity = 1.0f - credit.SystemicCreditAvailabilityIndex;
                    explanation = $"Financial panic: Cumulative default losses of {credit.TotalCumulativeDefaultLossesDeben:F0} debens caused credit markets to freeze.";
                }
                // 3. Check Currency Debasement Crisis
                else if (monetary?.GetCurrencyForKingdom(polity.KingdomId) is { } curr && curr.DebasementRatio >= 0.35f && curr.TrustAcceptanceIndex < 0.65f)
                {
                    nextCrisis = EconomicCrisisType.CurrencyDebasementCrisis;
                    severity = curr.DebasementRatio;
                    explanation = $"Monetary confidence collapse: {curr.Name} debased by {curr.DebasementRatio * 100f:F0}%. Foreign merchants demand steep discounts.";
                }
                // 4. Check Sovereign Debt Distress
                else if (polity.TreasurySilverDeben < -200f)
                {
                    nextCrisis = EconomicCrisisType.SovereignDebtDefault;
                    severity = Math.Clamp(-polity.TreasurySilverDeben / 1000f, 0.4f, 1.0f);
                    explanation = $"Sovereign fiscal insolvency: Royal treasury deficit reached {polity.TreasurySilverDeben:F0} debens.";
                }

                crisisState.CurrentCrisis = nextCrisis;
                crisisState.CrisisSeverity01 = severity;
                crisisState.CausalExplanation = explanation;

                if (nextCrisis != EconomicCrisisType.None)
                {
                    crisisState.DaysInCrisis += 30;

                    // Causal feedback: economic crises increase public discontent and destabilize institutions
                    polity.PublicDiscontent = Math.Clamp(polity.PublicDiscontent + (severity * 0.04f), 0.0f, 1.0f);
                    polity.Stability = Math.Clamp(polity.Stability - (severity * 0.03f), 0.05f, 1.0f);

                    if (nextCrisis != previousCrisis)
                    {
                        world.Chronicle?.RecordEvent(
                            world.Clock.CurrentDate,
                            $"Economic Crisis Erupted in {polity.Name}: {nextCrisis}. {explanation}");
                    }
                }
                else
                {
                    crisisState.DaysInCrisis = 0;
                }
            }
        }
    }
}
