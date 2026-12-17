#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.Campaign;
using Game.Time;

namespace Game.Presentation.Campaign
{
    public readonly struct CampaignSummaryViewModel
    {
        public readonly CampaignScenarioType ActiveScenario;
        public readonly SimLodLevel CurrentLod;
        public readonly int Year;
        public readonly int ActivePolitiesCount;
        public readonly int ActiveCrisesCount;
        public readonly int TotalChronicleNodes;
        public readonly bool HasActiveCrises;

        public CampaignSummaryViewModel(
            CampaignScenarioType activeScenario,
            SimLodLevel currentLod,
            int year,
            int activePolitiesCount,
            int activeCrisesCount,
            int totalChronicleNodes,
            bool hasActiveCrises)
        {
            ActiveScenario = activeScenario;
            CurrentLod = currentLod;
            Year = year;
            ActivePolitiesCount = activePolitiesCount;
            ActiveCrisesCount = activeCrisesCount;
            TotalChronicleNodes = totalChronicleNodes;
            HasActiveCrises = hasActiveCrises;
        }
    }

    public readonly struct PolitySummaryViewModel
    {
        public readonly uint PolityId;
        public readonly string Name;
        public readonly HistoricalEra Era;
        public readonly CivilizationTrajectory Trajectory;
        public readonly uint Population;
        public readonly double GdpSilver;
        public readonly float StateCapacity;
        public readonly float InstitutionalHealth;
        public readonly float Industrialization;
        public readonly int ActiveCrises;

        public PolitySummaryViewModel(
            uint polityId,
            string name,
            HistoricalEra era,
            CivilizationTrajectory trajectory,
            uint population,
            double gdpSilver,
            float stateCapacity,
            float institutionalHealth,
            float industrialization,
            int activeCrises)
        {
            PolityId = polityId;
            Name = name;
            Era = era;
            Trajectory = trajectory;
            Population = population;
            GdpSilver = gdpSilver;
            StateCapacity = stateCapacity;
            InstitutionalHealth = institutionalHealth;
            Industrialization = industrialization;
            ActiveCrises = activeCrises;
        }
    }

    public readonly struct CrisisSummaryViewModel
    {
        public readonly uint CrisisId;
        public readonly string Name;
        public readonly CrisisDomain Domain;
        public readonly CrisisPhase Phase;
        public readonly float Severity;
        public readonly int DurationDays;
        public readonly uint Casualties;
        public readonly double EconomicLossSilver;

        public CrisisSummaryViewModel(
            uint crisisId,
            string name,
            CrisisDomain domain,
            CrisisPhase phase,
            float severity,
            int durationDays,
            uint casualties,
            double economicLossSilver)
        {
            CrisisId = crisisId;
            Name = name;
            Domain = domain;
            Phase = phase;
            Severity = severity;
            DurationDays = durationDays;
            Casualties = casualties;
            EconomicLossSilver = economicLossSilver;
        }
    }

    public readonly struct ChronicleNodeViewModel
    {
        public readonly uint NodeId;
        public readonly int Year;
        public readonly string Title;
        public readonly string Category;
        public readonly float Significance;

        public ChronicleNodeViewModel(uint nodeId, int year, string title, string category, float significance)
        {
            NodeId = nodeId;
            Year = year;
            Title = title;
            Category = category;
            Significance = significance;
        }
    }

    /// <summary>
    /// Projection engine generating zero-allocation immutable view models for the campaign presentation layer.
    /// </summary>
    public sealed class CampaignProjectionEngine
    {
        private readonly List<PolitySummaryViewModel> _politiesBuffer = new(32);
        private readonly List<CrisisSummaryViewModel> _crisesBuffer = new(16);
        private readonly List<ChronicleNodeViewModel> _chronicleBuffer = new(32);

        public CampaignSummaryViewModel ProjectCampaignSummary(GrandCampaignEngine campaign, int currentYear)
        {
            if (campaign == null)
                return default;

            var state = campaign.State;
            return new CampaignSummaryViewModel(
                state.ActiveScenario,
                state.CurrentSimLod,
                currentYear,
                state.Profiles.Count,
                state.Crises.Count,
                state.ChronicleNodes.Count,
                campaign.CrisisEngine.HasActiveCrises);
        }

        public IReadOnlyList<PolitySummaryViewModel> ProjectPolities(GrandCampaignEngine campaign)
        {
            _politiesBuffer.Clear();
            if (campaign == null) return _politiesBuffer;

            foreach (var kvp in campaign.State.Profiles)
            {
                var p = kvp.Value;
                _politiesBuffer.Add(new PolitySummaryViewModel(
                    p.PolityId,
                    p.PolityName,
                    p.CurrentEra,
                    p.Trajectory,
                    p.CurrentPopulation,
                    p.CumulativeGdpSilver,
                    p.StateCapacityScore,
                    p.InstitutionalHealth,
                    p.IndustrializationProgress,
                    p.ActiveCrisisCount));
            }

            return _politiesBuffer;
        }

        public IReadOnlyList<CrisisSummaryViewModel> ProjectActiveCrises(GrandCampaignEngine campaign)
        {
            _crisesBuffer.Clear();
            if (campaign == null) return _crisesBuffer;

            foreach (var kvp in campaign.State.Crises)
            {
                var c = kvp.Value;
                _crisesBuffer.Add(new CrisisSummaryViewModel(
                    c.CrisisId,
                    c.Name,
                    c.Domain,
                    c.Phase,
                    c.Severity,
                    c.DurationDays,
                    c.DirectCasualties,
                    c.EconomicLossSilver));
            }

            return _crisesBuffer;
        }

        public IReadOnlyList<ChronicleNodeViewModel> ProjectRecentChronicle(GrandCampaignEngine campaign, int limit = 20)
        {
            _chronicleBuffer.Clear();
            if (campaign == null) return _chronicleBuffer;

            int count = 0;
            foreach (var kvp in campaign.State.ChronicleNodes)
            {
                var node = kvp.Value;
                _chronicleBuffer.Add(new ChronicleNodeViewModel(
                    node.NodeId,
                    node.Timestamp.Year,
                    node.Title,
                    node.EventCategory,
                    node.Significance));

                count++;
                if (count >= limit) break;
            }

            return _chronicleBuffer;
        }
    }
}
