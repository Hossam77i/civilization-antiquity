using System;
using System.Collections.Generic;
using System.Linq;
using Game.Economy.Commerce;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Debug
{
    /// <summary>
    /// Pure, decoupled debug snapshot DTO for inspecting runtime simulation state.
    /// Free of presentation engine dependencies (zero UnityEngine references).
    /// </summary>
    public sealed class SimulationSnapshot
    {
        public HistoricalDate CurrentDate { get; init; }
        public ulong TotalDaysElapsed { get; init; }
        public uint TotalPopulation { get; init; }
        public IReadOnlyList<PolitySnapshot> Polities { get; init; }
        public IReadOnlyList<SettlementSnapshot> Settlements { get; init; }
        public IReadOnlyList<MarketPriceSnapshot> MarketPrices { get; init; }
        public IReadOnlyList<WorkshopSnapshot> Workshops { get; init; }
        public IReadOnlyList<MilitarySnapshot> Formations { get; init; }
        public IReadOnlyList<ResearchSnapshot> Research { get; init; }
        public IReadOnlyList<string> RecentChronicleEvents { get; init; }

        public sealed class PolitySnapshot
        {
            public uint KingdomId { get; init; }
            public string Name { get; init; }
            public float TreasuryDeben { get; init; }
            public float GranaryGrainTons { get; init; }
        }

        public sealed class SettlementSnapshot
        {
            public uint SettlementId { get; init; }
            public string Name { get; init; }
            public uint Population { get; init; }
            public int CohortsCount { get; init; }
            public int WorkshopsCount { get; init; }
            public int FormationsCount { get; init; }
        }

        public sealed class MarketPriceSnapshot
        {
            public uint MarketId { get; init; }
            public string MarketName { get; init; }
            public CommodityType Commodity { get; init; }
            public float SpotPrice { get; init; }
            public float StockUnits { get; init; }
        }

        public sealed class WorkshopSnapshot
        {
            public uint WorkshopId { get; init; }
            public string Name { get; init; }
            public ushort CraftId { get; init; }
            public float LastOutputUnits { get; init; }
            public bool HasMaster { get; init; }
            public bool HasForeignMaster { get; init; }
            public float ToolEfficiency { get; init; }
        }

        public sealed class MilitarySnapshot
        {
            public uint FormationId { get; init; }
            public string Name { get; init; }
            public uint TotalSoldiers { get; init; }
            public float TrainingReadiness { get; init; }
            public uint EquippedWeapons { get; init; }
            public float EffectiveCombatPower { get; init; }
        }

        public sealed class ResearchSnapshot
        {
            public uint ProjectId { get; init; }
            public string Identifier { get; init; }
            public float TheoreticalProgress { get; init; }
            public float ExperimentalProgress { get; init; }
            public bool IsCompleted { get; init; }
        }

        public static SimulationSnapshot Capture(SimulationWorld world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));

            var polities = world.Polities.Select(p => new PolitySnapshot
            {
                KingdomId = p.KingdomId,
                Name = p.Name,
                TreasuryDeben = p.TreasurySilverDeben,
                GranaryGrainTons = p.GranaryGrainTons
            }).ToList();

            var settlements = world.Settlements.Select(s => new SettlementSnapshot
            {
                SettlementId = s.SettlementId,
                Name = s.Name,
                Population = s.TotalPopulation,
                CohortsCount = s.Cohorts.Count,
                WorkshopsCount = s.Workshops.Count,
                FormationsCount = s.Formations.Count
            }).ToList();

            uint totalPop = (uint)settlements.Sum(s => s.Population);

            var prices = new List<MarketPriceSnapshot>();
            foreach (var m in world.Markets)
            {
                foreach (var r in m.AllRecords)
                {
                    prices.Add(new MarketPriceSnapshot
                    {
                        MarketId = m.MarketId,
                        MarketName = m.Name,
                        Commodity = r.Commodity,
                        SpotPrice = r.LastSpotPrice,
                        StockUnits = r.CurrentStock
                    });
                }
            }

            var workshops = world.Workshops.Select(w => new WorkshopSnapshot
            {
                WorkshopId = w.WorkshopId,
                Name = w.Name,
                CraftId = w.CraftId,
                LastOutputUnits = w.LastWeeklyOutputUnits,
                HasMaster = w.HasMasterArtisan,
                HasForeignMaster = w.HasForeignMasterExpert,
                ToolEfficiency = w.ToolEfficiencyMultiplier
            }).ToList();

            var formations = world.Formations.Select(f => new MilitarySnapshot
            {
                FormationId = f.FormationId,
                Name = f.Name,
                TotalSoldiers = f.TotalHeadcount,
                TrainingReadiness = f.TrainingReadiness,
                EquippedWeapons = f.EquippedWeaponsCount,
                EffectiveCombatPower = f.CalculateEffectiveCombatPower()
            }).ToList();

            var research = world.ResearchProjects.Select(r => new ResearchSnapshot
            {
                ProjectId = r.ProjectId,
                Identifier = r.Identifier,
                TheoreticalProgress = r.AccumulatedTheoreticalProgress,
                ExperimentalProgress = r.AccumulatedExperimentalProgress,
                IsCompleted = r.IsCompleted
            }).ToList();

            var recentEvents = world.Chronicle.AllRecords
                .TakeLast(10)
                .Select(e => $"[{e.OccurrenceDate.ToEraString()}] {e.NarrativeSummary}")
                .ToList();

            return new SimulationSnapshot
            {
                CurrentDate = world.Clock.CurrentDate,
                TotalDaysElapsed = world.Clock.TotalDaysElapsed,
                TotalPopulation = totalPop,
                Polities = polities,
                Settlements = settlements,
                MarketPrices = prices,
                Workshops = workshops,
                Formations = formations,
                Research = research,
                RecentChronicleEvents = recentEvents
            };
        }
    }
}
