using System;
using Game.Time;

namespace Game.Simulation.Diplomacy
{
    /// <summary>
    /// Autonomous political/military actor operating outside formal territorial state hierarchies.
    /// Encompasses nomadic confederations, bandit hordes, pirate fleets, mercenary companies,
    /// rebel fronts, merchant syndicates, and monastic orders.
    /// </summary>
    public sealed class NonStateActor
    {
        public uint ActorId { get; set; }
        public string Name { get; set; }
        public NonStateActorType Type { get; set; }
        public ushort HomeTerritoryId { get; set; }
        public uint BaseSettlementId { get; set; }
        public int Manpower { get; set; }
        public float WealthDeben { get; set; }
        public float CombatPower { get; set; }
        public float Aggression { get; set; } // 0.0f (placid) to 1.0f (hyper-predatory)

        // Subsidies & Clientage
        public uint SubsidizedByKingdomId { get; set; }
        public float MonthlySubsidyDeben { get; set; }

        // Mercenary Contracts
        public uint MercenaryHiredByKingdomId { get; set; }
        public float MonthlyRetainerDeben { get; set; }
        public bool IsUnderContract { get; set; }
        public int ContractDurationDays { get; set; }

        // Raiding & Hostilities
        public uint RaidingTargetKingdomId { get; set; }
        public HistoricalDate? LastRaidDate { get; set; }
        public int RaidCount { get; set; }
        public float PlunderedWealthDeben { get; set; }

        public NonStateActor() { }

        public NonStateActor(
            uint actorId,
            string name,
            NonStateActorType type,
            ushort homeTerritoryId,
            uint baseSettlementId,
            int manpower,
            float wealthDeben,
            float combatPower,
            float aggression = 0.50f)
        {
            ActorId = actorId;
            Name = name ?? "Autonomous Host";
            Type = type;
            HomeTerritoryId = homeTerritoryId;
            BaseSettlementId = baseSettlementId;
            Manpower = Math.Max(10, manpower);
            WealthDeben = Math.Max(0f, wealthDeben);
            CombatPower = Math.Max(10f, combatPower);
            Aggression = Math.Clamp(aggression, 0.0f, 1.0f);
            SubsidizedByKingdomId = 0;
            MonthlySubsidyDeben = 0f;
            MercenaryHiredByKingdomId = 0;
            MonthlyRetainerDeben = 0f;
            IsUnderContract = false;
            ContractDurationDays = 0;
            RaidingTargetKingdomId = 0;
            RaidCount = 0;
            PlunderedWealthDeben = 0f;
        }

        public void SetSubsidy(uint patronKingdomId, float monthlyDeben)
        {
            SubsidizedByKingdomId = patronKingdomId;
            MonthlySubsidyDeben = Math.Max(0f, monthlyDeben);
        }

        public void HireMercenary(uint clientKingdomId, float retainerDeben, int durationDays)
        {
            MercenaryHiredByKingdomId = clientKingdomId;
            MonthlyRetainerDeben = retainerDeben;
            ContractDurationDays = durationDays;
            IsUnderContract = true;
        }

        public void TerminateMercenaryContract()
        {
            MercenaryHiredByKingdomId = 0;
            MonthlyRetainerDeben = 0f;
            ContractDurationDays = 0;
            IsUnderContract = false;
        }

        public void ExecuteRaid(uint targetKingdomId, HistoricalDate date, float loot)
        {
            RaidingTargetKingdomId = targetKingdomId;
            LastRaidDate = date;
            RaidCount++;
            PlunderedWealthDeben += loot;
            WealthDeben += loot;
        }
    }
}
