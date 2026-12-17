using System;
using System.Collections.Generic;

namespace Game.Gameplay.Content
{
    public sealed class ContentValidationReport
    {
        public bool IsValid => Errors.Count == 0;
        public List<string> Errors { get; } = new();
        public List<string> Warnings { get; } = new();
        public int TotalItemsValidated { get; set; }
    }

    /// <summary>
    /// Strict content validator preventing broken historical references, impossible technology trees,
    /// circular prerequisites, missing materials, and invalid historical dates.
    /// Runs fast at startup and in EditMode tests to ensure content integrity.
    /// </summary>
    public static class ContentValidationSystem
    {
        public static ContentValidationReport Validate(ContentRegistry registry)
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));

            var report = new ContentValidationReport();
            int count = 0;

            // 1. Validate Technologies
            var techIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var tech in registry.AllTechnologies)
            {
                count++;
                if (string.IsNullOrWhiteSpace(tech.Id))
                    report.Errors.Add("Technology has null or empty ID.");
                else if (!techIds.Add(tech.Id))
                    report.Errors.Add($"Duplicate Technology ID detected: '{tech.Id}'.");

                if (tech.ResearchCost <= 0)
                    report.Warnings.Add($"Technology '{tech.Id}' has non-positive research cost: {tech.ResearchCost}.");
            }

            // Prerequisite and circular dependency check
            foreach (var tech in registry.AllTechnologies)
            {
                foreach (var prereq in tech.Prerequisites)
                {
                    if (!techIds.Contains(prereq))
                    {
                        report.Errors.Add($"Technology '{tech.Id}' references missing prerequisite '{prereq}'.");
                    }
                    if (string.Equals(tech.Id, prereq, StringComparison.OrdinalIgnoreCase))
                    {
                        report.Errors.Add($"Technology '{tech.Id}' has self-referential circular prerequisite.");
                    }
                }
            }

            // Multi-node cycle detection via DFS
            var techVisitState = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); // 0=unvisited, 1=visiting, 2=visited
            bool DetectCycle(string currentId)
            {
                if (!techVisitState.TryGetValue(currentId, out int state)) state = 0;
                if (state == 1) return true;
                if (state == 2) return false;

                techVisitState[currentId] = 1;
                var def = registry.GetTechnology(currentId);
                if (def != null)
                {
                    foreach (var p in def.Prerequisites)
                    {
                        if (techIds.Contains(p) && DetectCycle(p))
                            return true;
                    }
                }

                techVisitState[currentId] = 2;
                return false;
            }

            foreach (var tech in registry.AllTechnologies)
            {
                if (!techVisitState.TryGetValue(tech.Id, out int s) || s == 0)
                {
                    if (DetectCycle(tech.Id))
                    {
                        report.Errors.Add($"Technology '{tech.Id}' is part of a circular prerequisite cycle.");
                    }
                }
            }

            // 2. Validate Crops
            var cropIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var crop in registry.AllCrops)
            {
                count++;
                if (string.IsNullOrWhiteSpace(crop.Id))
                    report.Errors.Add("Crop has null or empty ID.");
                else if (!cropIds.Add(crop.Id))
                    report.Errors.Add($"Duplicate Crop ID: '{crop.Id}'.");

                if (crop.ThermalDays <= 0)
                    report.Errors.Add($"Crop '{crop.Id}' has invalid thermal days: {crop.ThermalDays}.");

                if (crop.YieldMultiplier <= 0)
                    report.Errors.Add($"Crop '{crop.Id}' has non-positive yield multiplier: {crop.YieldMultiplier}.");
            }

            // 3. Validate Materials
            var matIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var mat in registry.AllMaterials)
            {
                count++;
                if (string.IsNullOrWhiteSpace(mat.Id))
                    report.Errors.Add("Material has null or empty ID.");
                else if (!matIds.Add(mat.Id))
                    report.Errors.Add($"Duplicate Material ID: '{mat.Id}'.");

                if (mat.DensityKgM3 <= 0)
                    report.Errors.Add($"Material '{mat.Id}' has invalid physical density: {mat.DensityKgM3}.");
            }

            // 4. Validate Workshops
            foreach (var ws in registry.AllWorkshops)
            {
                count++;
                if (string.IsNullOrWhiteSpace(ws.Id))
                    report.Errors.Add("Workshop has null or empty ID.");

                if (ws.CapitalCostDeben <= 0)
                    report.Warnings.Add($"Workshop '{ws.Id}' has free or non-positive capital cost.");
            }

            // 5. Validate Institutions
            foreach (var inst in registry.AllInstitutions)
            {
                count++;
                if (string.IsNullOrWhiteSpace(inst.Id))
                    report.Errors.Add("Institution has null or empty ID.");

                if (inst.AuthorityDemand < 0 || inst.AuthorityDemand > 1.0f)
                    report.Errors.Add($"Institution '{inst.Id}' authority demand out of bounds [0, 1]: {inst.AuthorityDemand}.");
            }

            // 6. Validate Military Units
            foreach (var unit in registry.AllMilitaryUnits)
            {
                count++;
                if (string.IsNullOrWhiteSpace(unit.Id))
                    report.Errors.Add("Military unit has null or empty ID.");

                if (unit.CombatPower <= 0)
                    report.Errors.Add($"Military unit '{unit.Id}' has non-positive combat power: {unit.CombatPower}.");

                if (unit.FoodConsumptionDailyKg <= 0)
                    report.Errors.Add($"Military unit '{unit.Id}' has zero or negative food ration consumption.");
            }

            // 7. Validate Monuments
            foreach (var mon in registry.AllMonuments)
            {
                count++;
                if (string.IsNullOrWhiteSpace(mon.Id))
                    report.Errors.Add("Monument has null or empty ID.");

                if (mon.StoneBlocksRequired <= 0)
                    report.Errors.Add($"Monument '{mon.Id}' requires non-positive stone blocks: {mon.StoneBlocksRequired}.");
            }

            // 8. Validate Historical Actors
            var actorIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var actor in registry.AllActors)
            {
                count++;
                if (string.IsNullOrWhiteSpace(actor.ActorId))
                    report.Errors.Add("Historical Actor has null or empty ID.");
                else if (!actorIds.Add(actor.ActorId))
                    report.Errors.Add($"Duplicate Historical Actor ID: '{actor.ActorId}'.");

                if (actor.StartingPopulation == 0)
                    report.Errors.Add($"Actor '{actor.ActorId}' has 0 starting population.");
            }

            // 9. Validate Events
            foreach (var evt in registry.AllEvents)
            {
                count++;
                if (string.IsNullOrWhiteSpace(evt.EventId))
                    report.Errors.Add("Historical Event has null or empty ID.");

                if (evt.MinYear > evt.MaxYear)
                    report.Errors.Add($"Historical Event '{evt.EventId}' has MinYear ({evt.MinYear}) > MaxYear ({evt.MaxYear}).");

                if (evt.MinYear < -3500 || evt.MaxYear > 1000)
                    report.Errors.Add($"Historical Event '{evt.EventId}' dates outside plausible historical range [-3500, 1000].");

                if (evt.TriggerProbability <= 0f || evt.TriggerProbability > 1.0f)
                    report.Errors.Add($"Historical Event '{evt.EventId}' trigger probability out of bounds: {evt.TriggerProbability}.");

                if (string.IsNullOrWhiteSpace(evt.Title))
                    report.Errors.Add($"Historical Event '{evt.EventId}' has empty Title.");

                if (string.IsNullOrWhiteSpace(evt.ChronicleNarrative))
                    report.Errors.Add($"Historical Event '{evt.EventId}' has empty ChronicleNarrative.");
            }

            // 10. Validate Buildings
            var buildingIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var bld in registry.AllBuildings)
            {
                count++;
                if (string.IsNullOrWhiteSpace(bld.Id))
                    report.Errors.Add("Building has null or empty ID.");
                else if (!buildingIds.Add(bld.Id))
                    report.Errors.Add($"Duplicate Building ID: '{bld.Id}'.");

                if (bld.ConstructionCostDeben <= 0)
                    report.Errors.Add($"Building '{bld.Id}' has non-positive construction cost: {bld.ConstructionCostDeben}.");
            }

            // 11. Validate Trade Goods
            var tradeGoodIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var tg in registry.AllTradeGoods)
            {
                count++;
                if (string.IsNullOrWhiteSpace(tg.Id))
                    report.Errors.Add("Trade good has null or empty ID.");
                else if (!tradeGoodIds.Add(tg.Id))
                    report.Errors.Add($"Duplicate Trade Good ID: '{tg.Id}'.");

                if (tg.BaseDebenValue <= 0)
                    report.Errors.Add($"Trade good '{tg.Id}' has non-positive base value: {tg.BaseDebenValue}.");
            }

            report.TotalItemsValidated = count;
            return report;
        }
    }
}
