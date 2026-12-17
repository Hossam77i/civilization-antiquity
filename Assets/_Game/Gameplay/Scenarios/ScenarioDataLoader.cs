using System;
using System.Collections.Generic;
using Game.Gameplay.Campaign;
using Game.Gameplay.Objectives;
using Game.Time;

namespace Game.Gameplay.Scenarios
{
    [Serializable]
    public sealed class ScenarioDataDto
    {
        public string ScenarioId;
        public string Title;
        public string HistoricalEra;
        public int StartYear;
        public int StartMonth;
        public int StartDay;
        public uint PlayerKingdomId;
        public string PlayerPolityName;
        public string CapitalSettlementName;
        public string GeographicRegion;
        public int RecommendedDurationYears;
        public string HistoricalContext;
        public List<string> StartingPressures = new();
        public List<ObjectiveDataDto> Objectives = new();
        public List<string> AllowedVictories = new();
        public List<string> MonitoredDefeats = new();
    }

    [Serializable]
    public sealed class ObjectiveDataDto
    {
        public string ObjectiveId;
        public string Title;
        public string Description;
        public string Category;
        public string Class;
        public string Metric;
        public float TargetValue;
        public int RequiredMonthsDuration;
    }

    /// <summary>
    /// Loads and parses data-driven scenario definitions from JSON strings and DTOs.
    /// Completely isolates scenario data authoring from engine code.
    /// </summary>
    public static class ScenarioDataLoader
    {
        public static ScenarioDefinition FromDto(ScenarioDataDto dto)
        {
            if (dto == null) throw new ArgumentNullException(nameof(dto));

            var scenario = new ScenarioDefinition
            {
                ScenarioId = dto.ScenarioId ?? "CustomScenario",
                Title = dto.Title ?? "Untitled Scenario",
                HistoricalEra = dto.HistoricalEra ?? "Ancient",
                StartingDate = new HistoricalDate(dto.StartYear, (byte)Math.Clamp(dto.StartMonth > 0 ? dto.StartMonth : 1, 1, 12), (byte)Math.Clamp(dto.StartDay > 0 ? dto.StartDay : 1, 1, 30)),
                PlayerKingdomId = dto.PlayerKingdomId != 0 ? dto.PlayerKingdomId : 1,
                PlayerPolityName = dto.PlayerPolityName ?? "Sovereign Realm",
                CapitalSettlementName = dto.CapitalSettlementName ?? "Capital",
                GeographicRegion = dto.GeographicRegion ?? "Unknown Region",
                RecommendedDurationYears = dto.RecommendedDurationYears > 0 ? dto.RecommendedDurationYears : 10,
                HistoricalContext = dto.HistoricalContext ?? string.Empty
            };

            if (dto.StartingPressures != null)
            {
                scenario.StartingPressures.AddRange(dto.StartingPressures);
            }

            if (dto.Objectives != null)
            {
                foreach (var objDto in dto.Objectives)
                {
                    Enum.TryParse<ObjectiveCategory>(objDto.Category, true, out var cat);
                    Enum.TryParse<ObjectiveClass>(objDto.Class, true, out var cls);
                    Enum.TryParse<ObjectiveEvaluationMetric>(objDto.Metric, true, out var metric);

                    scenario.Objectives.Add(new CampaignObjective
                    {
                        ObjectiveId = objDto.ObjectiveId ?? Guid.NewGuid().ToString("N")[..8],
                        Title = objDto.Title ?? "Objective",
                        Description = objDto.Description ?? string.Empty,
                        Category = cat,
                        Class = cls,
                        Status = cls == ObjectiveClass.Primary ? ObjectiveStatus.Active : ObjectiveStatus.Available,
                        Metric = metric,
                        TargetValue = objDto.TargetValue,
                        RequiredMonthsDuration = Math.Max(1, objDto.RequiredMonthsDuration)
                    });
                }
            }

            if (dto.AllowedVictories != null)
            {
                foreach (var vStr in dto.AllowedVictories)
                {
                    if (Enum.TryParse<VictoryType>(vStr, true, out var v))
                    {
                        scenario.AllowedVictories.Add(v);
                    }
                }
            }

            if (dto.MonitoredDefeats != null)
            {
                foreach (var dStr in dto.MonitoredDefeats)
                {
                    if (Enum.TryParse<DefeatType>(dStr, true, out var d))
                    {
                        scenario.MonitoredDefeats.Add(d);
                    }
                }
            }

            return scenario;
        }

        public static ScenarioDataDto ToDto(ScenarioDefinition def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));

            var dto = new ScenarioDataDto
            {
                ScenarioId = def.ScenarioId,
                Title = def.Title,
                HistoricalEra = def.HistoricalEra,
                StartYear = def.StartingDate.Year,
                StartMonth = def.StartingDate.Month,
                StartDay = def.StartingDate.Day,
                PlayerKingdomId = def.PlayerKingdomId,
                PlayerPolityName = def.PlayerPolityName,
                CapitalSettlementName = def.CapitalSettlementName,
                GeographicRegion = def.GeographicRegion,
                RecommendedDurationYears = def.RecommendedDurationYears,
                HistoricalContext = def.HistoricalContext
            };

            dto.StartingPressures.AddRange(def.StartingPressures);

            foreach (var obj in def.Objectives)
            {
                dto.Objectives.Add(new ObjectiveDataDto
                {
                    ObjectiveId = obj.ObjectiveId,
                    Title = obj.Title,
                    Description = obj.Description,
                    Category = obj.Category.ToString(),
                    Class = obj.Class.ToString(),
                    Metric = obj.Metric.ToString(),
                    TargetValue = obj.TargetValue,
                    RequiredMonthsDuration = obj.RequiredMonthsDuration
                });
            }

            foreach (var v in def.AllowedVictories)
            {
                dto.AllowedVictories.Add(v.ToString());
            }

            foreach (var d in def.MonitoredDefeats)
            {
                dto.MonitoredDefeats.Add(d.ToString());
            }

            return dto;
        }
    }
}
