using System;
using Game.Time;

namespace Game.Simulation.Government
{
    /// <summary>
    /// Active policy governing a specific historical tax obligation or levy.
    /// Controls nominal rate, exemption buffers, and activation state.
    /// </summary>
    public sealed class TaxObligationPolicy
    {
        public TaxObligationType ObligationType { get; init; }
        public float RatePercentage { get; set; }        // e.g. 0.15 = 15%
        public float ExemptionThreshold { get; set; }    // Minimum production exempted from levy
        public bool IsActive { get; set; } = true;

        public TaxObligationPolicy(TaxObligationType obligationType, float rate = 0.15f, float exemption = 0f, bool isActive = true)
        {
            ObligationType = obligationType;
            RatePercentage = Math.Clamp(rate, 0.0f, 0.80f);
            ExemptionThreshold = Math.Max(0f, exemption);
            IsActive = isActive;
        }

        public static TaxObligationPolicy DefaultHarvestTithes => new(TaxObligationType.AgriculturalHarvestTithes, 0.15f, 5.0f);
        public static TaxObligationPolicy DefaultMarketTariffs => new(TaxObligationType.MarketTransactionTariff, 0.05f, 0f);
        public static TaxObligationPolicy DefaultMiningRoyalties => new(TaxObligationType.ResourceExtractionRoyalty, 0.10f, 2.0f);
        public static TaxObligationPolicy DefaultPropertySilver => new(TaxObligationType.PropertySilverTax, 0.05f, 50.0f);
    }

    /// <summary>
    /// Detailed historical ledger record documenting the derivation of actual tax receipts from nominal assessments.
    /// Explicitly accounts for administrative reach, local compliance, collection efficiency, and corrupt leakage.
    /// Nominal Tax != Actual Revenue.
    /// </summary>
    public sealed class TaxAssessmentRecord
    {
        public uint KingdomId { get; set; }
        public TaxObligationType ObligationType { get; set; }
        public float AssessableTaxBase { get; set; }       // Actual physical output (grain tons, silver value, etc.)
        public float NominalTaxAssessed { get; set; }      // Base * Rate
        public float AdministrativeReachFactor { get; set; }// Geographic reach (1.0 at capital, decays with distance)
        public float ComplianceRate { get; set; }          // Compliance (decays if tax rate excessive or legitimacy low)
        public float CollectionEfficiency { get; set; }    // Institutional capability of cadastral/tax bureau
        public float CorruptionLeakageRatio { get; set; }  // Fraction diverted into private hands
        public float ActualCollectedAmount { get; set; }   // Net physical/monetary revenue deposited into treasury
        public HistoricalDate AssessmentDate { get; set; }

        public void ComputeCollection()
        {
            float effectiveFactor = AdministrativeReachFactor * ComplianceRate * CollectionEfficiency;
            float grossCollection = NominalTaxAssessed * effectiveFactor;
            ActualCollectedAmount = Math.Max(0f, grossCollection * (1.0f - CorruptionLeakageRatio));
        }
    }
}
