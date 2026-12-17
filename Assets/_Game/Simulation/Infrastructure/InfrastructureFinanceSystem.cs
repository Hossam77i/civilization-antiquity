#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class InfrastructureFinanceSystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, InfrastructureFinanceRecord> _financeRecords = new(16);

        public InfrastructureFinanceSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _financeRecords.Clear();
        }

        public InfrastructureFinanceRecord GetOrCreateFinanceRecord(uint polityId)
        {
            if (_financeRecords.TryGetValue(polityId, out var existing))
                return existing;

            var record = new InfrastructureFinanceRecord
            {
                PolityId = polityId,
                AnnualMaintenanceBudgetDeben = 100.0f,
                AnnualMaintenanceSpentDeben = 0.0f,
                TotalTollRevenueAnnualDeben = 0.0f,
                ActiveInfrastructureDebtDeben = 0.0f,
                AnnualDebtServiceDeben = 0.0f,
                PrivateConcessionCount = 0,
                ConcessionRoyaltiesDeben = 0.0f
            };

            _financeRecords[polityId] = record;
            return record;
        }

        public void RegisterExistingFinanceRecord(InfrastructureFinanceRecord record)
        {
            if (record == null) return;
            _financeRecords[record.PolityId] = record;
        }

        public void CollectToll(uint polityId, float tollAmount)
        {
            var record = GetOrCreateFinanceRecord(polityId);
            record.TotalTollRevenueAnnualDeben += tollAmount;

            var polity = _world.GetPolity(polityId);
            if (polity != null)
            {
                polity.TreasurySilverDeben += tollAmount;
            }
        }

        public void IssueInfrastructureBond(uint polityId, float principalDeben, float interestRate)
        {
            var record = GetOrCreateFinanceRecord(polityId);
            record.ActiveInfrastructureDebtDeben += principalDeben;
            record.AnnualDebtServiceDeben += principalDeben * interestRate;

            var polity = _world.GetPolity(polityId);
            if (polity != null)
            {
                polity.TreasurySilverDeben += principalDeben;
            }
        }

        public bool ServiceDebt(uint polityId)
        {
            var record = GetOrCreateFinanceRecord(polityId);
            if (record.ActiveInfrastructureDebtDeben <= 0) return true;

            var polity = _world.GetPolity(polityId);
            if (polity != null && polity.TreasurySilverDeben >= record.AnnualDebtServiceDeben)
            {
                polity.TreasurySilverDeben -= record.AnnualDebtServiceDeben;
                // Pay down small principal portion
                record.ActiveInfrastructureDebtDeben = Math.Max(0f, record.ActiveInfrastructureDebtDeben - (record.AnnualDebtServiceDeben * 0.20f));
                return true;
            }

            // Debt default crisis
            return false;
        }

        public void GrantConcession(uint polityId, float upfrontBonusDeben, float annualRoyaltyDeben)
        {
            var record = GetOrCreateFinanceRecord(polityId);
            record.PrivateConcessionCount++;
            record.ConcessionRoyaltiesDeben += annualRoyaltyDeben;

            var polity = _world.GetPolity(polityId);
            if (polity != null)
            {
                polity.TreasurySilverDeben += upfrontBonusDeben;
            }
        }
    }
}
