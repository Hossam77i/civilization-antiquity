using System;
using Game.Core.Random;
using Game.Economy.Commerce;

namespace Game.Simulation.Trade
{
    /// <summary>
    /// Represents border customs stations, river toll chains, and port customs desks.
    /// Manages legal tariff collection, inspection stringency, official corruption, and smuggling interception.
    /// </summary>
    public sealed class CustomsBorderPost
    {
        public uint PostId { get; set; }
        public ushort TerritoryId { get; set; }
        public uint KingdomId { get; set; }
        public string Name { get; set; }
        public float TariffRate { get; set; } // e.g. 0.05f to 0.35f
        public float TransitTollDebenPerTon { get; set; }
        public float InspectionStrictness { get; set; } // 0.0f (lax) to 1.0f (meticulous search)
        public float CorruptionIndex { get; set; } // 0.0f (incorruptible) to 1.0f (thoroughly venal)
        public float CollectedRevenueDeben { get; set; }
        public int SmugglingInterceptionsCount { get; set; }
        public int TotalInspectionsCount { get; set; }

        public CustomsBorderPost() { }

        public CustomsBorderPost(
            uint postId,
            ushort territoryId,
            uint kingdomId,
            string name,
            float tariffRate = 0.10f,
            float transitTollPerTon = 0.50f,
            float strictness = 0.50f,
            float corruption = 0.10f)
        {
            PostId = postId;
            TerritoryId = territoryId;
            KingdomId = kingdomId;
            Name = name ?? "Customs Barrier";
            TariffRate = Math.Clamp(tariffRate, 0.0f, 0.80f);
            TransitTollDebenPerTon = Math.Max(0f, transitTollPerTon);
            InspectionStrictness = Math.Clamp(strictness, 0.05f, 1.0f);
            CorruptionIndex = Math.Clamp(corruption, 0.0f, 1.0f);
            CollectedRevenueDeben = 0f;
            SmugglingInterceptionsCount = 0;
            TotalInspectionsCount = 0;
        }

        /// <summary>
        /// Evaluates passing cargo. Calculates legal tariffs or evaluates smuggling interception/bribes.
        /// Zero allocations.
        /// </summary>
        public bool EvaluateCargo(
            CommodityType commodity,
            float quantityTons,
            float estimatedValueDeben,
            bool isSmuggled,
            IRandomStream random,
            out float tariffAssessed,
            out bool intercepted,
            out float bribePaid)
        {
            TotalInspectionsCount++;
            tariffAssessed = 0f;
            intercepted = false;
            bribePaid = 0f;

            if (!isSmuggled)
            {
                // Legal clearance
                tariffAssessed = (estimatedValueDeben * TariffRate) + (quantityTons * TransitTollDebenPerTon);
                CollectedRevenueDeben += tariffAssessed;
                return true;
            }

            // Smuggling attempt
            float detectionChance = InspectionStrictness;
            float roll = random?.NextFloat() ?? 0.5f;

            if (roll < detectionChance)
            {
                // Detected by customs guard! Check if guard accepts bribe
                float bribeRoll = random?.NextFloat() ?? 0.5f;
                if (bribeRoll < CorruptionIndex)
                {
                    // Guard takes bribe! Let contraband slip through
                    bribePaid = Math.Max(5f, Math.Min(estimatedValueDeben * 0.15f, 50f));
                    // Bribe goes to corrupt officer pocket, not kingdom treasury
                    return true;
                }

                // Incorruptible officer intercepts contraband!
                intercepted = true;
                SmugglingInterceptionsCount++;
                return false;
            }

            // Successfully slipped past customs undetected
            return true;
        }
    }
}
