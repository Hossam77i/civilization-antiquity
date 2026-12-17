using System;

namespace Game.Simulation.Culture
{
    /// <summary>
    /// Physical or cultural attraction that draws regional or foreign travelers, pilgrims, and merchants.
    /// Governed by real structural preservation, accessibility, and seasonal safety.
    /// </summary>
    public sealed class TourismAttraction
    {
        public uint AttractionId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; set; }
        public AttractionType Type { get; init; }
        public float BaseAttractiveness { get; set; }        // 0.0 to 100.0
        public float PreservationCondition { get; set; }    // 0.0 to 1.0 (degrades with neglect/disasters)
        public float AccessibilityScore { get; set; }        // 0.0 to 1.0 (ports, paved roads, transit safety)
        public uint VisitorCapacityPerMonth { get; set; }
        public uint CurrentMonthlyVisitors { get; set; }

        public float EffectiveAttractiveness =>
            BaseAttractiveness * Math.Clamp(PreservationCondition, 0.05f, 1.0f) * Math.Clamp(AccessibilityScore, 0.10f, 1.0f);

        public TourismAttraction(
            uint attractionId,
            uint settlementId,
            string name,
            AttractionType type,
            float baseAttractiveness = 50f,
            float preservationCondition = 1.0f,
            float accessibilityScore = 0.80f,
            uint visitorCapacityPerMonth = 500)
        {
            AttractionId = attractionId;
            SettlementId = settlementId;
            Name = name;
            Type = type;
            BaseAttractiveness = baseAttractiveness;
            PreservationCondition = preservationCondition;
            AccessibilityScore = accessibilityScore;
            VisitorCapacityPerMonth = visitorCapacityPerMonth;
            CurrentMonthlyVisitors = 0;
        }

        public void ApplyDamage(float damageRatio)
        {
            PreservationCondition = Math.Max(0.05f, PreservationCondition - damageRatio);
        }

        public void Repair(float repairRatio)
        {
            PreservationCondition = Math.Min(1.0f, PreservationCondition + repairRatio);
        }
    }
}
