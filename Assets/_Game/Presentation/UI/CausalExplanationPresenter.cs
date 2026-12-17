using System;
using System.Collections.Generic;
using System.Text;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Simulation.World;

namespace Game.Presentation.UI
{
    public sealed class CausalFactorItem
    {
        public string Description { get; init; }
        public float ImpactPercentage { get; init; }
        public bool IsPositive => ImpactPercentage >= 0f;
    }

    /// <summary>
    /// Presents causal explanations for simulation metric shifts by inspecting the
    /// authoritative Chronicle causal DAG and underlying physical market balances.
    /// Answers the player's question: "Why did this happen?"
    /// </summary>
    public sealed class CausalExplanationPresenter
    {
        public string MetricTitle { get; private set; }
        public float TotalDeltaPercentage { get; private set; }
        public IReadOnlyList<CausalFactorItem> Factors { get; private set; } = Array.Empty<CausalFactorItem>();
        public string DetailedNarrativeExplanation { get; private set; }

        public event Action OnExplanationUpdated;

        /// <summary>
        /// Explains why a commodity spot price deviated in a given settlement market.
        /// </summary>
        public void ExplainCommodityPriceChange(SimulationWorld world, uint settlementId, CommodityType commodity)
        {
            if (world == null) return;
            var market = world.GetMarket(settlementId);
            if (market == null || !market.TryGetRecord(commodity, out var rec)) return;

            MetricTitle = $"{commodity} Spot Price Deviation in {market.Name}";
            float ratio = rec.BaselinePrice > 0f ? (rec.LastSpotPrice - rec.BaselinePrice) / rec.BaselinePrice : 0f;
            TotalDeltaPercentage = ratio * 100f;

            var factorList = new List<CausalFactorItem>(5);
            var sb = new StringBuilder(256);

            float demandSupplyGap = rec.DailyDemand - rec.DailySupply;
            float stockDeficit = Math.Max(0f, 100f - rec.CurrentStock);

            if (stockDeficit > 50f)
            {
                factorList.Add(new CausalFactorItem
                {
                    Description = "Low Local Stockpile Deficit",
                    ImpactPercentage = +12.5f
                });
            }
            else
            {
                factorList.Add(new CausalFactorItem
                {
                    Description = "Stockpile Reserves Buffer Spot Price",
                    ImpactPercentage = -4.0f
                });
            }

            if (demandSupplyGap > 0f)
            {
                factorList.Add(new CausalFactorItem
                {
                    Description = "Daily Consumption Exceeds Inflow",
                    ImpactPercentage = +6.0f
                });
            }
            else
            {
                factorList.Add(new CausalFactorItem
                {
                    Description = "Daily Inflow Covers Consumption",
                    ImpactPercentage = -3.0f
                });
            }

            if (market.SecurityRisk > 0.05f)
            {
                factorList.Add(new CausalFactorItem
                {
                    Description = "Trade Caravan Insecurity & Merchant Risk Surcharge",
                    ImpactPercentage = +3.5f
                });
            }
            else
            {
                factorList.Add(new CausalFactorItem
                {
                    Description = "Secure Trade Corridors Minimize Risk Surcharge",
                    ImpactPercentage = -1.5f
                });
            }

            if (market.TransactionTaxRate > 0.05f)
            {
                factorList.Add(new CausalFactorItem
                {
                    Description = "Local Municipal Tariff Burden",
                    ImpactPercentage = +2.0f
                });
            }

            // Check if emergency relief was applied recently in Chronicle
            bool hasRelief = false;
            if (world.Chronicle != null)
            {
                var records = world.Chronicle.AllRecords;
                int searchWindow = Math.Min(records.Count, 150);
                for (int i = records.Count - 1; i >= records.Count - searchWindow; i--)
                {
                    if (records[i].EventType == InternationalEventType.AidReliefDelivered &&
                        (records[i].TargetKingdomId == settlementId || records[i].InitiatorKingdomId == settlementId))
                    {
                        hasRelief = true;
                        break;
                    }
                }
            }

            if (hasRelief)
            {
                factorList.Add(new CausalFactorItem
                {
                    Description = "Pharaonic Emergency Grain Release Relief",
                    ImpactPercentage = -6.0f
                });
            }

            Factors = factorList;

            sb.AppendLine($"Spot price is currently {rec.LastSpotPrice:F2} debens (Baseline: {rec.BaselinePrice:F2} debens).");
            sb.AppendLine($"Net price deviation: {(TotalDeltaPercentage >= 0f ? "+" : "")}{TotalDeltaPercentage:F1}%.");
            sb.AppendLine("Root physical causes reflect local inventory stocks, daily consumption demands, and regional transport security.");

            DetailedNarrativeExplanation = sb.ToString();
            OnExplanationUpdated?.Invoke();
        }

        /// <summary>
        /// Explains sovereign ruler legitimacy shifts.
        /// </summary>
        public void ExplainRulerLegitimacy(SimulationWorld world, uint kingdomId)
        {
            if (world == null) return;
            var polState = world.Politics?.GetPolityPolitics(kingdomId);
            if (polState?.Ruler == null) return;

            var ruler = polState.Ruler;
            MetricTitle = $"Composite Sovereign Legitimacy of {ruler.Name}";
            TotalDeltaPercentage = (ruler.CalculateCompositeLegitimacy() - 0.75f) * 100f;

            var factorList = new List<CausalFactorItem>
            {
                new() { Description = "Dynastic Pedigree & Lineage", ImpactPercentage = (ruler.DynasticLegitimacy - 0.70f) * 20f },
                new() { Description = "Religious Piety & Temple Sacerdotal Favor", ImpactPercentage = (ruler.ReligiousLegitimacy - 0.70f) * 20f },
                new() { Description = "Military Victories & Army Loyalty", ImpactPercentage = (ruler.MilitaryLegitimacy - 0.70f) * 15f },
                new() { Description = "Economic Prosperity & Granary Abundance", ImpactPercentage = (ruler.EconomicLegitimacy - 0.70f) * 10f }
            };

            if (polState.Conflict.CivilWarActive)
            {
                factorList.Add(new() { Description = "Dynastic Civil War Claimant Dispute", ImpactPercentage = -35.0f });
            }

            Factors = factorList;
            DetailedNarrativeExplanation = $"Ruler possesses a composite legitimacy score of {ruler.CalculateCompositeLegitimacy() * 100f:F1}%. Divine sanction and dynastic lineage form the primary pillars of public authority.";
            OnExplanationUpdated?.Invoke();
        }
    }
}
