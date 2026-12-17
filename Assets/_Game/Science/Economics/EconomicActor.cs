using System;

namespace Game.Science.Economics
{
    /// <summary>
    /// Explicit domain entity representing an economic decision-maker capable of evaluating
    /// opportunities, committing liquid capital, bearing risk, and operating productive capabilities.
    /// Adapts private workshops, merchant houses, temple estates, and royal polities.
    /// </summary>
    public sealed class EconomicActor
    {
        public uint ActorId { get; init; }
        public EconomicActorType ActorType { get; init; }
        public string Name { get; init; }
        public uint KingdomId { get; init; }
        public uint SettlementId { get; init; }
        public uint EnterpriseId { get; set; }
        public uint PolityId { get; set; }

        public float AvailableCapitalDeben { get; set; }
        public float CommittedCapitalDeben { get; set; }

        public float RiskTolerance { get; set; }
        public float MinimumHurdleRate { get; set; }
        public float MaxPaybackPeriodYears { get; set; }
        public StrategicPriority StrategicPriority { get; set; }

        public EconomicActor(
            uint actorId,
            EconomicActorType actorType,
            string name,
            uint kingdomId,
            uint settlementId,
            float initialCapital,
            float riskTolerance = 0.50f,
            float minimumHurdleRate = 0.15f,
            float maxPaybackYears = 3.0f,
            StrategicPriority priority = StrategicPriority.CommercialProfit,
            uint enterpriseId = 0,
            uint polityId = 0)
        {
            ActorId = actorId;
            ActorType = actorType;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            KingdomId = kingdomId;
            SettlementId = settlementId;
            AvailableCapitalDeben = MathF.Max(0f, initialCapital);
            CommittedCapitalDeben = 0f;

            RiskTolerance = Math.Clamp(riskTolerance, 0.05f, 1.0f);
            MinimumHurdleRate = Math.Clamp(minimumHurdleRate, 0.0f, 1.0f);
            MaxPaybackPeriodYears = MathF.Max(0.5f, maxPaybackYears);
            StrategicPriority = priority;

            EnterpriseId = enterpriseId;
            PolityId = polityId;
        }

        public bool CanCommitCapital(float amount) => amount > 0f && AvailableCapitalDeben >= amount;

        public bool CommitCapital(float amount)
        {
            if (!CanCommitCapital(amount)) return false;
            AvailableCapitalDeben -= amount;
            CommittedCapitalDeben += amount;
            return true;
        }

        public void SpendCommittedCapital(float amount)
        {
            float spent = MathF.Min(amount, CommittedCapitalDeben);
            CommittedCapitalDeben -= spent;
        }

        public void ReleaseCommittedCapital(float amount)
        {
            float released = MathF.Min(amount, CommittedCapitalDeben);
            CommittedCapitalDeben -= released;
            AvailableCapitalDeben += released;
        }

        public void DepositRevenue(float amount)
        {
            if (amount > 0f)
            {
                AvailableCapitalDeben += amount;
            }
        }
    }
}
