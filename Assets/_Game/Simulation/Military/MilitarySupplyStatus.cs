using System;

namespace Game.Simulation.Military
{
    /// <summary>
    /// Tracks logistical supply status for an individual military formation or army wing.
    /// Armies do not march on abstract morale alone; water and rations consumption
    /// directly dictate operational range and combat effectiveness.
    /// </summary>
    public sealed class MilitarySupplyStatus
    {
        public float RationsDaysRemaining { get; set; }
        public float WaterDaysRemaining { get; set; }
        public uint MunitionsStock { get; set; }
        public float WeaponsIntegrity { get; set; }        // 0.0 to 1.0
        public float SupplyLineIntegrity { get; set; }     // 0.0 to 1.0
        public float DistanceToDepotKm { get; set; }

        public bool IsStarving => RationsDaysRemaining <= 0.001f;
        public bool IsDehydrated => WaterDaysRemaining <= 0.001f;

        public MilitarySupplyStatus(
            float rationsDays = 14f,
            float waterDays = 7f,
            uint munitions = 1000,
            float weaponsIntegrity = 1.0f,
            float supplyLineIntegrity = 1.0f,
            float distanceToDepot = 10f)
        {
            RationsDaysRemaining = Math.Max(0f, rationsDays);
            WaterDaysRemaining = Math.Max(0f, waterDays);
            MunitionsStock = munitions;
            WeaponsIntegrity = Math.Clamp(weaponsIntegrity, 0f, 1f);
            SupplyLineIntegrity = Math.Clamp(supplyLineIntegrity, 0f, 1f);
            DistanceToDepotKm = Math.Max(0f, distanceToDepot);
        }

        public void StepDays(int days, bool isDesert = false, bool isIntenseCombat = false)
        {
            if (days <= 0) return;

            float waterMultiplier = isDesert ? 2.0f : 1.0f;
            WaterDaysRemaining = Math.Max(0f, (float)Math.Round(WaterDaysRemaining - (days * waterMultiplier), 2));
            RationsDaysRemaining = Math.Max(0f, (float)Math.Round(RationsDaysRemaining - days, 2));

            if (isIntenseCombat)
            {
                // Combat expenditure of munitions and weapon wear
                uint expendedMunitions = (uint)Math.Min(MunitionsStock, days * 50);
                MunitionsStock -= expendedMunitions;
                WeaponsIntegrity = Math.Max(0.1f, (float)Math.Round(WeaponsIntegrity - (days * 0.02f), 3));
            }
        }

        public void Replenish(float rationsDays, float waterDays, uint munitions, float weaponsRepair = 0.20f)
        {
            RationsDaysRemaining = Math.Min(60f, (float)Math.Round(RationsDaysRemaining + rationsDays, 2));
            WaterDaysRemaining = Math.Min(30f, (float)Math.Round(WaterDaysRemaining + waterDays, 2));
            MunitionsStock += munitions;
            WeaponsIntegrity = Math.Min(1.0f, (float)Math.Round(WeaponsIntegrity + weaponsRepair, 3));
        }
    }
}
