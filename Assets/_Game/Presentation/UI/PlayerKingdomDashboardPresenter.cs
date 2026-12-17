using System;
using Game.Presentation.Commands;
using Game.Presentation.Views;
using Game.Simulation.Government;
using Game.Simulation.World;

namespace Game.Presentation.UI
{
    /// <summary>
    /// Presenter for the sovereign ruler's top-level civilization dashboard.
    /// Exposes real simulation values (Date, Treasury, Food Security, Stability, Legitimacy, Military Readiness)
    /// without relying on arbitrary game power scores.
    /// </summary>
    public sealed class PlayerKingdomDashboardPresenter
    {
        public uint PlayerKingdomId { get; set; } = 1; // Default: Kingdom of Kemet (Thebes)

        public PolityReadModel CurrentPolity { get; private set; }
        public WorldReadModel CurrentWorld { get; private set; }

        private SimulationWorld _world;

        public event Action OnDashboardUpdated;

        public void Refresh(SimulationWorld world)
        {
            if (world == null) return;

            _world = world;
            CurrentWorld = ReadModelFactory.CreateWorldReadModel(world);
            CurrentPolity = ReadModelFactory.CreatePolityReadModel(world, PlayerKingdomId);

            OnDashboardUpdated?.Invoke();
        }

        public string GetFormattedDateString()
        {
            if (CurrentWorld == null) return "Unknown Date";
            var d = CurrentWorld.CurrentDate;
            return $"{d.ToEraString()} — Month {d.Month}, Day {d.Day} ({CurrentWorld.Season})";
        }

        public float GetEstimatedMonthlyTreasuryNet()
        {
            if (_world == null) return 0f;
            var polity = _world.GetPolity(PlayerKingdomId);
            if (polity == null) return 0f;

            float recentRevenue = 0f;
            if (polity.RecentTaxAssessments.Count > 0)
            {
                for (int i = 0; i < polity.RecentTaxAssessments.Count; i++)
                {
                    var a = polity.RecentTaxAssessments[i];
                    if (a.ObligationType != TaxObligationType.AgriculturalHarvestTithes)
                    {
                        recentRevenue += a.ActualCollectedAmount;
                    }
                }
            }

            if (recentRevenue <= 0.01f)
            {
                float pop = CurrentPolity?.TotalPopulation ?? 15000;
                float taxRate = polity.TaxPolicies.Count > 0 ? polity.TaxPolicies[0].RatePercentage : 0.20f;
                recentRevenue = pop * 0.012f * (taxRate / 0.20f);
            }

            float expenses = polity.Budget.TotalLastExpended;
            if (expenses <= 0.01f)
            {
                float soldiers = CurrentPolity?.TotalArmedPersonnel ?? 120;
                expenses = (soldiers * 0.25f) + 15f;
            }

            return recentRevenue - expenses;
        }

        public float GetEstimatedMonthlyGrainNet()
        {
            if (_world == null) return 0f;
            var polity = _world.GetPolity(PlayerKingdomId);
            if (polity == null) return 0f;

            float pop = CurrentPolity?.TotalPopulation ?? 15000;
            float monthlyDemand = pop * 0.0025f; // ~37.5 tons / month

            float harvestInflow = 0f;
            if (CurrentWorld != null && CurrentWorld.Season == PresentationSeason.ShemuHarvestDry)
            {
                harvestInflow = monthlyDemand * 2.5f;
            }

            return harvestInflow - monthlyDemand;
        }

        public string GetTreasuryStatus()
        {
            if (CurrentPolity == null) return "0 Debens";
            float net = GetEstimatedMonthlyTreasuryNet();
            string netStr = net >= 0f ? $"+{net:F0}/mo" : $"{net:F0}/mo";
            return $"{CurrentPolity.RoyalTreasurySilverDeben:F0} Silver Debens ({netStr})";
        }

        public string GetFoodSecurityStatus()
        {
            if (CurrentPolity == null) return "0 Tons";
            float net = GetEstimatedMonthlyGrainNet();
            string netStr = net >= 0f ? $"+{net:F0}/mo" : $"{net:F0}/mo";
            return $"{CurrentPolity.GranaryGrainTons:F0} Tons Royal Granary Reserves ({netStr})";
        }

        public string GetStabilityStatus()
        {
            if (CurrentPolity == null) return "0%";
            return $"{CurrentPolity.PoliticalStability * 100f:F1}% Political Stability";
        }

        public string GetLegitimacyStatus()
        {
            if (CurrentPolity == null) return "0%";
            return $"{CurrentPolity.CompositeLegitimacy * 100f:F1}% Sovereign Legitimacy ({CurrentPolity.RulerName})";
        }

        public string GetMilitaryReadinessStatus()
        {
            if (CurrentPolity == null) return "0 Men";
            return $"{CurrentPolity.TotalArmedPersonnel} Soldiers ({CurrentPolity.AverageArmamentRatio * 100f:F0}% Bronze Armament)";
        }

        public bool HasActiveCrisis => CurrentPolity != null && (CurrentPolity.IsInCivilWar || CurrentPolity.IsInRebellion || CurrentPolity.PoliticalStability < 0.35f || CurrentPolity.GranaryGrainTons < 50f);

        public string GetCrisisSummary()
        {
            if (CurrentPolity == null) return "None";
            if (CurrentPolity.IsInCivilWar) return "CRITICAL: Dynastic Civil War Active!";
            if (CurrentPolity.IsInRebellion) return "WARNING: Provincial Rebellion Active!";
            if (CurrentPolity.PoliticalStability < 0.35f) return "WARNING: Severe Political Unrest!";
            if (CurrentPolity.GranaryGrainTons < 50f) return "WARNING: Depleted Royal Granary Reserves!";
            return "No Active Internal Crises";
        }
    }
}
