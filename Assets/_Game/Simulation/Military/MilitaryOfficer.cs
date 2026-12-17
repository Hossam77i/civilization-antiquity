using System;

namespace Game.Simulation.Military
{
    /// <summary>
    /// Discrete individual military officer representing human capital in military command.
    /// Acumen, leadership morale, doctrine aptitude, and battlefield experience directly
    /// govern unit combat power, drill speed, and tactical decision-making.
    /// </summary>
    public sealed class MilitaryOfficer
    {
        public uint OfficerId { get; init; }
        public uint KingdomId { get; init; }
        public string Name { get; init; }
        public MilitaryCommandRank Rank { get; private set; }
        public float TacticalAcumen { get; private set; }       // 0.2 to 2.0: Planning, positioning, flank maneuvers
        public float LeadershipMorale { get; private set; }      // 0.2 to 2.0: Unit morale retention, panic resistance
        public float DoctrineAptitude { get; private set; }     // 0.2 to 2.0: Effectiveness executing specific doctrine
        public MilitaryDoctrineType PrimaryDoctrine { get; set; }
        
        public uint BattlesFought { get; private set; }
        public uint VictoriesCount { get; private set; }
        public uint CasualtiesSustained { get; private set; }
        public uint AcademyPedigree { get; init; }              // 0 if self-taught or field-commissioned
        public uint CurrentCommandNodeId { get; set; }          // 0 if unassigned

        public MilitaryOfficer(
            uint officerId,
            uint kingdomId,
            string name,
            MilitaryCommandRank rank,
            float tacticalAcumen = 1.0f,
            float leadershipMorale = 1.0f,
            float doctrineAptitude = 1.0f,
            MilitaryDoctrineType doctrine = MilitaryDoctrineType.CombinedArms,
            uint academyPedigree = 0)
        {
            OfficerId = officerId;
            KingdomId = kingdomId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Rank = rank;
            TacticalAcumen = Math.Clamp(tacticalAcumen, 0.2f, 2.0f);
            LeadershipMorale = Math.Clamp(leadershipMorale, 0.2f, 2.0f);
            DoctrineAptitude = Math.Clamp(doctrineAptitude, 0.2f, 2.0f);
            PrimaryDoctrine = doctrine;
            AcademyPedigree = academyPedigree;
            CurrentCommandNodeId = 0;
            BattlesFought = 0;
            VictoriesCount = 0;
            CasualtiesSustained = 0;
        }

        public void Promote(MilitaryCommandRank newRank)
        {
            if (newRank > Rank)
            {
                Rank = newRank;
                // Promotion boosts leadership presence
                LeadershipMorale = Math.Min(2.0f, (float)Math.Round(LeadershipMorale + 0.05f, 3));
            }
        }

        public void RecordBattleOutcome(bool victory, uint casualties, uint enemyCasualties)
        {
            BattlesFought++;
            CasualtiesSustained += casualties;
            if (victory)
            {
                VictoriesCount++;
                TacticalAcumen = Math.Min(2.0f, (float)Math.Round(TacticalAcumen + 0.04f, 3));
                LeadershipMorale = Math.Min(2.0f, (float)Math.Round(LeadershipMorale + 0.03f, 3));
            }
            else
            {
                // Defeat tempers acumen through hard-won lessons
                TacticalAcumen = Math.Min(2.0f, (float)Math.Round(TacticalAcumen + 0.02f, 3));
                LeadershipMorale = Math.Max(0.4f, (float)Math.Round(LeadershipMorale - 0.03f, 3));
            }
            DoctrineAptitude = Math.Min(2.0f, (float)Math.Round(DoctrineAptitude + 0.03f, 3));
        }

        public void GainDrillExperience(float amount)
        {
            TacticalAcumen = Math.Min(2.0f, (float)Math.Round(TacticalAcumen + (amount * 0.01f), 3));
            DoctrineAptitude = Math.Min(2.0f, (float)Math.Round(DoctrineAptitude + (amount * 0.01f), 3));
        }

        public float CalculateCompositeOfficerFactor()
        {
            return (float)Math.Round((TacticalAcumen * 0.40f) + (LeadershipMorale * 0.40f) + (DoctrineAptitude * 0.20f), 3);
        }
    }
}
