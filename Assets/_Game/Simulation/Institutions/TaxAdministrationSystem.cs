using System;
using System.Collections.Generic;

namespace Game.Simulation.Institutions
{
    /// <summary>
    /// Models tax assessment, cadastre rolls, collection methods,
    /// tax farming, administrative leakage, evasion resistance, and net treasury realization.
    /// Operates under strict simulation purity: 0 UnityEngine references, 0 heap allocations during steady-state ticks.
    /// </summary>
    public sealed class TaxAdministrationSystem
    {
        public TaxCollectionMethod CurrentCollectionMethod { get; set; } = TaxCollectionMethod.DirectCrownBureaucrats;
        public float NominalTaxRate { get; set; } = 0.15f; // 15% standard historical tithe
        public float TaxExemptionRateNobility { get; set; } = 0.10f; // 10% exempt nobility/temples

        public float TotalGrossAssessedTaxDeben { get; set; }
        public float TotalRealizedRevenueDeben { get; set; }
        public float TotalLeakageDeben { get; set; }
        public float TotalTaxArrearsDeben { get; set; }

        public TaxAdministrationSystem()
        {
        }

        public void Clear()
        {
            CurrentCollectionMethod = TaxCollectionMethod.DirectCrownBureaucrats;
            NominalTaxRate = 0.15f;
            TaxExemptionRateNobility = 0.10f;
            TotalGrossAssessedTaxDeben = 0f;
            TotalRealizedRevenueDeben = 0f;
            TotalLeakageDeben = 0f;
            TotalTaxArrearsDeben = 0f;
        }

        /// <summary>
        /// Computes realized tax revenue for a settlement based on ground economic base,
        /// cadastre completeness, administrative reach, collection method, corruption leakage, and compliance.
        /// Zero managed allocations.
        /// </summary>
        public float CalculateSettlementTaxRealization(
            float economicBaseDeben,
            float cadastreCoverage,
            float administrativeReach,
            float officialCorruption,
            float administrativeCompliance,
            float provincialRetentionRate)
        {
            float effectiveBase = economicBaseDeben * (1.0f - TaxExemptionRateNobility);
            float grossAssessed = effectiveBase * NominalTaxRate;
            TotalGrossAssessedTaxDeben += grossAssessed;

            // Method modifiers
            float methodEfficiency = 1.0f;
            float methodLeakage = 0.05f;
            float methodResistance = 0.05f;

            switch (CurrentCollectionMethod)
            {
                case TaxCollectionMethod.DirectCrownBureaucrats:
                    methodEfficiency = 0.95f;
                    methodLeakage = officialCorruption * 0.40f;
                    methodResistance = (NominalTaxRate > 0.20f) ? (NominalTaxRate - 0.20f) * 1.5f : 0.02f;
                    break;

                case TaxCollectionMethod.TaxFarmingAuction:
                    // Upfront lump sum guarantee, but huge private skimming and severe popular resistance
                    methodEfficiency = 0.85f;
                    methodLeakage = 0.25f + (officialCorruption * 0.20f);
                    methodResistance = 0.20f + (NominalTaxRate * 0.8f);
                    break;

                case TaxCollectionMethod.FeudalTitheQuota:
                    methodEfficiency = 0.75f;
                    methodLeakage = 0.10f;
                    methodResistance = 0.08f;
                    break;

                case TaxCollectionMethod.MerchantGuildLevy:
                    methodEfficiency = 0.90f;
                    methodLeakage = 0.08f;
                    methodResistance = 0.05f;
                    break;
            }

            float coverage = Math.Clamp(cadastreCoverage, 0.10f, 1.0f);
            float reach = Math.Clamp(administrativeReach, 0.10f, 1.0f);
            float compliance = Math.Clamp(administrativeCompliance, 0.05f, 1.0f);

            float collectedGross = grossAssessed * coverage * reach * compliance * methodEfficiency;
            float leakage = collectedGross * Math.Clamp(methodLeakage, 0.02f, 0.60f);
            float netCollected = Math.Max(0f, collectedGross - leakage);

            // Autonomous provinces retain their revenue share
            float retainedLocally = netCollected * Math.Clamp(provincialRetentionRate, 0f, 0.80f);
            float realizedTreasury = Math.Max(0f, netCollected - retainedLocally);

            float uncollectedArrears = Math.Max(0f, grossAssessed - collectedGross);

            TotalRealizedRevenueDeben += realizedTreasury;
            TotalLeakageDeben += leakage;
            TotalTaxArrearsDeben += uncollectedArrears;

            return realizedTreasury;
        }
    }
}
