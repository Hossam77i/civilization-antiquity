using System;
using Game.Economy.Commerce;

namespace Game.Simulation.Resources
{
    public enum ResourceTier : byte
    {
        CommonAlluvial = 0, // Silt, clay, river reeds (widely distributed, renewable)
        LocalResource = 1,   // Building limestone, flax agricultural zones
        StrategicMetal = 2,  // Copper deposits, tin imports, timber
        RarePrecious = 3     // Gold, turquoise, lapis lazuli
    }

    /// <summary>
    /// Represents a localized geographical resource deposit.
    /// Grounding economic geography: not every kingdom has the same natural endowment.
    /// Strictly preserves physical conservation invariants: Initial - Extracted == Remaining.
    /// </summary>
    public sealed class ResourceDeposit
    {
        public uint DepositId { get; init; }
        public ushort TerritoryId { get; init; }
        public string Name { get; init; }
        public CommodityType Commodity { get; init; }
        public ResourceTier Tier { get; init; }
        public bool IsRenewable { get; init; }
        public float InitialReservesTons { get; init; }
        public float RemainingReservesTons { get; set; }
        public float TotalExtractedTons { get; set; }
        public float AccessibilityFactor { get; init; }      // 0.0 to 1.0 (Ease of extraction)
        public float LaborHoursPerTonExtracted { get; init; } // Base effort

        public ResourceDeposit(
            uint depositId,
            ushort territoryId,
            string name,
            CommodityType commodity,
            ResourceTier tier,
            bool isRenewable,
            float reservesTons,
            float accessibility,
            float laborHoursPerTon)
        {
            DepositId = depositId;
            TerritoryId = territoryId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Commodity = commodity;
            Tier = tier;
            IsRenewable = isRenewable;
            InitialReservesTons = Math.Max(0f, reservesTons);
            RemainingReservesTons = InitialReservesTons;
            TotalExtractedTons = 0f;
            AccessibilityFactor = Math.Clamp(accessibility, 0.1f, 1.0f);
            LaborHoursPerTonExtracted = laborHoursPerTon > 0f ? laborHoursPerTon : 10f;
        }

        /// <summary>
        /// Extracts raw resource tons from the deposit given available labor hours.
        /// Conserves physical mass: remaining decreases by extracted amount.
        /// </summary>
        public float Extract(float laborHoursAllocated)
        {
            if (laborHoursAllocated <= 0f) return 0f;
            if (!IsRenewable && RemainingReservesTons <= 0f) return 0f;

            float potentialExtractionTons = (laborHoursAllocated / LaborHoursPerTonExtracted) * AccessibilityFactor;
            float actualTons = potentialExtractionTons;

            if (!IsRenewable)
            {
                actualTons = Math.Min(actualTons, RemainingReservesTons);
                RemainingReservesTons -= actualTons;
            }

            TotalExtractedTons += actualTons;
            return (float)Math.Round(actualTons, 2);
        }
    }
}
