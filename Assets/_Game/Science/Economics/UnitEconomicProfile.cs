using System;

namespace Game.Science.Economics
{
    /// <summary>
    /// Explicit, comprehensive breakdown of production costs, pricing, gross margins, and return metrics.
    /// Based on physical production capability throughput, yield, defect rates, and real market prices.
    /// </summary>
    public readonly struct UnitEconomicProfile
    {
        public readonly float RawMaterialCostPerUnit;
        public readonly float FuelCostPerUnit;
        public readonly float LaborCostPerUnit;
        public readonly float TransportCostPerUnit;
        public readonly float StorageAndHandlingCostPerUnit;
        public readonly float TaxesAndLeviesCostPerUnit;
        public readonly float EquipmentAmortizationPerUnit;
        public readonly float DefectLossPerUnit;

        public readonly float TotalCostPerUnit;
        public readonly float ExpectedSellingPrice;
        public readonly float GrossMarginPerUnit;
        public readonly float GrossMarginRatio;

        public readonly float ExpectedWeeklyOutputUnits;
        public readonly float ProjectedWeeklyRevenue;
        public readonly float ProjectedWeeklyOperatingCost;
        public readonly float ProjectedWeeklyNetCashFlow;
        public readonly float AnnualizedROI;
        public readonly float PaybackPeriodWeeks;

        public UnitEconomicProfile(
            float rawMaterialCost,
            float fuelCost,
            float laborCost,
            float transportCost,
            float storageCost,
            float taxes,
            float equipmentAmortization,
            float defectLoss,
            float expectedSellingPrice,
            float weeklyOutputUnits,
            float totalCapitalInvested)
        {
            RawMaterialCostPerUnit = MathF.Max(0f, rawMaterialCost);
            FuelCostPerUnit = MathF.Max(0f, fuelCost);
            LaborCostPerUnit = MathF.Max(0f, laborCost);
            TransportCostPerUnit = MathF.Max(0f, transportCost);
            StorageAndHandlingCostPerUnit = MathF.Max(0f, storageCost);
            TaxesAndLeviesCostPerUnit = MathF.Max(0f, taxes);
            EquipmentAmortizationPerUnit = MathF.Max(0f, equipmentAmortization);
            DefectLossPerUnit = MathF.Max(0f, defectLoss);

            TotalCostPerUnit = (float)Math.Round(
                RawMaterialCostPerUnit +
                FuelCostPerUnit +
                LaborCostPerUnit +
                TransportCostPerUnit +
                StorageAndHandlingCostPerUnit +
                TaxesAndLeviesCostPerUnit +
                EquipmentAmortizationPerUnit +
                DefectLossPerUnit, 2);

            ExpectedSellingPrice = MathF.Max(0.01f, expectedSellingPrice);
            GrossMarginPerUnit = (float)Math.Round(ExpectedSellingPrice - TotalCostPerUnit, 2);
            GrossMarginRatio = ExpectedSellingPrice > 0f ? GrossMarginPerUnit / ExpectedSellingPrice : 0f;

            ExpectedWeeklyOutputUnits = MathF.Max(0f, weeklyOutputUnits);
            ProjectedWeeklyRevenue = (float)Math.Round(ExpectedWeeklyOutputUnits * ExpectedSellingPrice, 2);
            ProjectedWeeklyOperatingCost = (float)Math.Round(
                ExpectedWeeklyOutputUnits * (RawMaterialCostPerUnit + FuelCostPerUnit + LaborCostPerUnit + TransportCostPerUnit + StorageAndHandlingCostPerUnit + TaxesAndLeviesCostPerUnit + DefectLossPerUnit), 2);
            ProjectedWeeklyNetCashFlow = (float)Math.Round(ProjectedWeeklyRevenue - ProjectedWeeklyOperatingCost, 2);

            float annualNetCashFlow = ProjectedWeeklyNetCashFlow * 50f; // 50 operating weeks / year
            AnnualizedROI = totalCapitalInvested > 0f ? annualNetCashFlow / totalCapitalInvested : 0f;

            PaybackPeriodWeeks = ProjectedWeeklyNetCashFlow > 0f && totalCapitalInvested > 0f
                ? totalCapitalInvested / ProjectedWeeklyNetCashFlow
                : 9999f;
        }

        public bool IsProfitable => GrossMarginPerUnit > 0f && ProjectedWeeklyNetCashFlow > 0f;
    }
}
