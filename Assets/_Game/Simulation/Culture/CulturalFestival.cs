using System;
using Game.Economy.Commerce;

namespace Game.Simulation.Culture
{
    /// <summary>
    /// Active cultural, royal, or seasonal religious festival.
    /// Consumes grain and luxury commodities from local markets, attracts regional pilgrims/tourists,
    /// boosts social cohesion, and generates international prestige.
    /// </summary>
    public sealed class CulturalFestival
    {
        public uint FestivalId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; set; }
        public FestivalType Type { get; init; }
        public uint SponsoringElementId { get; init; }
        public byte DurationDays { get; init; }
        public byte DaysRemaining { get; set; }

        public float GrainConsumedPerDay { get; init; }
        public float LuxuryCommodityConsumedPerDay { get; init; }
        public CommodityType RequiredLuxury { get; init; }

        public uint ExpectedPilgrimVisitors { get; init; }
        public float CohesionBonusYield { get; init; }
        public float PrestigeYield { get; init; }
        public bool IsActive { get; set; }

        public CulturalFestival(
            uint festivalId,
            uint settlementId,
            string name,
            FestivalType type,
            uint sponsoringElementId,
            byte durationDays = 7,
            float grainConsumedPerDay = 50f,
            float luxuryConsumedPerDay = 5f,
            CommodityType requiredLuxury = CommodityType.IncenseMyrrh,
            uint expectedPilgrimVisitors = 150,
            float cohesionBonusYield = 0.10f,
            float prestigeYield = 5.0f)
        {
            FestivalId = festivalId;
            SettlementId = settlementId;
            Name = name;
            Type = type;
            SponsoringElementId = sponsoringElementId;
            DurationDays = durationDays;
            DaysRemaining = durationDays;
            GrainConsumedPerDay = grainConsumedPerDay;
            LuxuryCommodityConsumedPerDay = luxuryConsumedPerDay;
            RequiredLuxury = requiredLuxury;
            ExpectedPilgrimVisitors = expectedPilgrimVisitors;
            CohesionBonusYield = cohesionBonusYield;
            PrestigeYield = prestigeYield;
            IsActive = true;
        }

        public void StepDaily(out float grainNeeded, out float luxuryNeeded, out uint visitors)
        {
            if (!IsActive || DaysRemaining == 0)
            {
                grainNeeded = 0f;
                luxuryNeeded = 0f;
                visitors = 0;
                IsActive = false;
                return;
            }

            grainNeeded = GrainConsumedPerDay;
            luxuryNeeded = LuxuryCommodityConsumedPerDay;
            visitors = (uint)Math.Max(10, ExpectedPilgrimVisitors / Math.Max((byte)1, DurationDays));

            DaysRemaining--;
            if (DaysRemaining == 0)
            {
                IsActive = false;
            }
        }
    }
}
