using System;

namespace Game.Simulation.Military
{
    /// <summary>
    /// Tactical battle plan defining commander intent, stance, reserve depth,
    /// and withdrawal thresholds before engagement.
    /// </summary>
    public sealed class BattlePlan
    {
        public TacticalStance Stance { get; init; }
        public float ReserveDeploymentRatio { get; init; }      // 0.0 to 0.40: Percentage of troops kept in reserve
        public float WithdrawalMoraleThreshold { get; init; }   // 0.10 to 0.45: Orderly retreat when army morale drops below this
        public MilitaryDoctrineType PreferredDoctrine { get; init; }

        public BattlePlan(
            TacticalStance stance = TacticalStance.FrontalAssault,
            float reserveRatio = 0.20f,
            float withdrawalThreshold = 0.25f,
            MilitaryDoctrineType doctrine = MilitaryDoctrineType.CombinedArms)
        {
            Stance = stance;
            ReserveDeploymentRatio = Math.Clamp(reserveRatio, 0.0f, 0.45f);
            WithdrawalMoraleThreshold = Math.Clamp(withdrawalThreshold, 0.10f, 0.50f);
            PreferredDoctrine = doctrine;
        }

        public float GetStanceAttackingFactor()
        {
            return Stance switch
            {
                TacticalStance.FrontalAssault => 1.25f,
                TacticalStance.FlankingManeuver => 1.15f,
                TacticalStance.DefensiveStand => 0.85f,
                TacticalStance.FeignedRetreat => 0.70f,
                TacticalStance.Encirclement => 1.30f,
                _ => 1.0f
            };
        }

        public float GetStanceDefendingFactor()
        {
            return Stance switch
            {
                TacticalStance.DefensiveStand => 1.35f,
                TacticalStance.FeignedRetreat => 1.20f,
                TacticalStance.FrontalAssault => 0.90f,
                TacticalStance.FlankingManeuver => 1.0f,
                TacticalStance.Encirclement => 0.85f,
                _ => 1.0f
            };
        }
    }
}
