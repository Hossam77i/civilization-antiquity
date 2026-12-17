using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Economy
{
    /// <summary>
    /// Represents an active capital investment project (irrigation canals, deepwater harbor berths,
    /// copper smelters, granary warehouses, or stone quarries).
    /// Imposes authentic upfront costs, construction delays, and ongoing maintenance obligations
    /// in exchange for permanent increases in physical productive capacity.
    /// </summary>
    public sealed class CapitalInvestmentProject
    {
        public uint ProjectId { get; init; }
        public uint KingdomId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; set; }

        public float TotalCapitalCostDeben { get; set; }
        public float InvestedSoFarDeben { get; set; }
        public int DurationMonthsTotal { get; set; }
        public int ElapsedMonths { get; set; }

        public float ProductivityBonusRate { get; set; }   // e.g. +0.15f (+15% output per worker)
        public float MonthlyMaintenanceCostDeben { get; set; }
        public bool IsCompleted { get; set; }

        public CapitalInvestmentProject(
            uint projectId,
            uint kingdomId,
            uint settlementId,
            string name,
            float totalCostDeben,
            int durationMonths = 6,
            float productivityBonus = 0.15f)
        {
            ProjectId = projectId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            Name = name;
            TotalCapitalCostDeben = Math.Max(10f, totalCostDeben);
            InvestedSoFarDeben = 0f;
            DurationMonthsTotal = Math.Max(1, durationMonths);
            ElapsedMonths = 0;
            ProductivityBonusRate = productivityBonus;
            MonthlyMaintenanceCostDeben = TotalCapitalCostDeben * 0.015f; // 1.5% maintenance
            IsCompleted = false;
        }

        public float Progress01 => Math.Clamp((float)ElapsedMonths / DurationMonthsTotal, 0f, 1f);
    }

    public sealed class CapitalAndInvestmentEngine
    {
        private readonly List<CapitalInvestmentProject> _projects = new(32);
        private uint _nextProjectId = 1;

        public IReadOnlyList<CapitalInvestmentProject> Projects => _projects;

        public void Clear()
        {
            _projects.Clear();
            _nextProjectId = 1;
        }

        public CapitalInvestmentProject LaunchInvestment(
            uint kingdomId,
            uint settlementId,
            string name,
            float totalCostDeben,
            int durationMonths = 6,
            float productivityBonus = 0.15f)
        {
            var proj = new CapitalInvestmentProject(_nextProjectId++, kingdomId, settlementId, name, totalCostDeben, durationMonths, productivityBonus);
            _projects.Add(proj);
            return proj;
        }

        public void RestoreProject(CapitalInvestmentProject project)
        {
            _projects.Add(project);
            if (project.ProjectId >= _nextProjectId) _nextProjectId = project.ProjectId + 1;
        }

        public float GetTotalCapitalProductivityBonus(uint settlementId)
        {
            float bonus = 0f;
            for (int i = 0; i < _projects.Count; i++)
            {
                if (_projects[i].SettlementId == settlementId && _projects[i].IsCompleted)
                {
                    bonus += _projects[i].ProductivityBonusRate;
                }
            }
            return bonus;
        }

        public void StepMonthly(SimulationWorld world, EnterpriseAndFirmSystem firms)
        {
            if (world == null) return;

            for (int i = 0; i < _projects.Count; i++)
            {
                var proj = _projects[i];
                if (proj.IsCompleted) continue;

                proj.ElapsedMonths++;
                float monthlySpend = proj.TotalCapitalCostDeben / proj.DurationMonthsTotal;
                proj.InvestedSoFarDeben += monthlySpend;

                if (proj.ElapsedMonths >= proj.DurationMonthsTotal)
                {
                    proj.IsCompleted = true;

                    // Boost productivity of matching local firms
                    if (firms != null)
                    {
                        for (int f = 0; f < firms.Firms.Count; f++)
                        {
                            if (firms.Firms[f].SettlementId == proj.SettlementId)
                            {
                                firms.Firms[f].ProductivityFactor += proj.ProductivityBonusRate;
                            }
                        }
                    }

                    world.Chronicle?.RecordEvent(
                        world.Clock.CurrentDate,
                        $"Capital Formation: Construction of '{proj.Name}' in Settlement #{proj.SettlementId} completed. Local productive capacity expanded by +{proj.ProductivityBonusRate * 100f:F0}%.");
                }
            }
        }
    }
}
