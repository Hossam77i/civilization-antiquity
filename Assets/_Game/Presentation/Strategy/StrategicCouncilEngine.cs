using System;
using System.Collections.Generic;
using Game.Simulation.Strategy;
using Game.Simulation.World;

namespace Game.Presentation.Strategy
{
    public enum CouncilMinisterRole : byte
    {
        General = 0,
        Treasurer = 1,
        HighPriest = 2,
        ChiefArchitect = 3
    }

    public sealed class CouncilMinisterOpinion
    {
        public CouncilMinisterRole Role { get; init; }
        public string Title { get; init; }
        public string Name { get; init; }
        public StrategicDomain FavoredDomain { get; init; }
        public float ApprovalRating01 { get; set; } = 0.75f;
        public string FormalAdvice { get; set; }
        public string CriticalWarning { get; set; }
        public string DesiredStrategicAction { get; set; }
    }

    public sealed class CouncilDisagreementRecord
    {
        public CouncilMinisterRole MinisterA { get; init; }
        public CouncilMinisterRole MinisterB { get; init; }
        public string ClashSubject { get; init; }
        public string Description { get; init; }
        public float FrictionSeverity01 { get; init; }
    }

    public sealed class StrategicCouncilReport
    {
        public uint KingdomId { get; init; }
        public int CurrentYear { get; init; }
        public float CouncilConsensus01 { get; set; }
        public List<CouncilMinisterOpinion> Ministers { get; } = new(4);
        public List<CouncilDisagreementRecord> ActiveDisagreements { get; } = new(4);
        public List<string> RecommendedStrategicActions { get; } = new(4);
    }

    /// <summary>
    /// Generates ministerial perspectives, advisory recommendations, and structured disagreements.
    /// Pure presentation read-model: strictly read-only, does NOT mutate simulation state.
    /// </summary>
    public static class StrategicCouncilEngine
    {
        public static StrategicCouncilReport EvaluateCouncil(SimulationWorld world, uint kingdomId)
        {
            var report = new StrategicCouncilReport
            {
                KingdomId = kingdomId,
                CurrentYear = world?.Clock?.CurrentDate.Year ?? -1250
            };

            if (world == null) return report;

            var indicators = StrategicIndicatorEngine.EvaluateKingdom(world, kingdomId);
            var resilience = StrategicResilienceEvaluator.EvaluateResilience(world, kingdomId);
            var priorities = world.Strategy?.Priorities ?? new NationalPriorityProfile();

            // 1. General (Commander of the Royal Host)
            float milPrio = priorities.GetPriorityWeight(StrategicDomain.Military);
            var general = new CouncilMinisterOpinion
            {
                Role = CouncilMinisterRole.General,
                Title = "Overseer of Bowmen & Northern Garrisons",
                Name = "General Horemheb",
                FavoredDomain = StrategicDomain.Military,
                ApprovalRating01 = Math.Clamp(0.50f + (milPrio * 0.40f) - (indicators.MilitaryReadiness < 0.40f ? 0.20f : 0f), 0.15f, 0.95f),
                FormalAdvice = indicators.MilitaryReadiness >= 0.70f
                    ? "Our royal cohorts drill in tight bronze phalanges. The frontiers are secure; foreign nomads dare not cross the eastern wadis."
                    : "The border forts lack seasoned spearmen and bronze spearheads. We must mobilize emergency levies or risk frontier incursions.",
                CriticalWarning = indicators.MilitaryReadiness < 0.45f
                    ? "Garrison readiness is dangerously depressed. If a neighboring kingdom mobilizes, the Delta cities are exposed."
                    : "Standing army provisions demand continuous grain allocations during the dry Shemu months.",
                DesiredStrategicAction = "Adopt 'Frontier Garrison Mobilization' strategic plan and expand bronze workshop retooling."
            };
            report.Ministers.Add(general);

            // 2. Treasurer (Overseer of the Double Treasury)
            float fiscPrio = priorities.GetPriorityWeight(StrategicDomain.Economy);
            var treasurer = new CouncilMinisterOpinion
            {
                Role = CouncilMinisterRole.Treasurer,
                Title = "Royal Scribe & Keeper of the Double Treasury",
                Name = "Chancellor Maya",
                FavoredDomain = StrategicDomain.Economy,
                ApprovalRating01 = Math.Clamp(0.50f + (fiscPrio * 0.35f) + (indicators.FiscalStability * 0.25f) - (milPrio > 0.70f ? 0.25f : 0f), 0.10f, 0.95f),
                FormalAdvice = indicators.FiscalStability >= 0.65f
                    ? "The silver vaults in Thebes are well-balanced. Tax receipts from provincial nomarchs remain steady and predictable."
                    : "Recurrent crown expenditures exceed monthly tax intake. We must curtail monument budgets and check lavish spending.",
                CriticalWarning = resilience.FiscalRunwayMonths < 3.0f
                    ? $"Imminent Insolvency: Only {resilience.FiscalRunwayMonths:F1} months of state operations remain before treasury depletion."
                    : "Excessive military expansion risks runaway payroll deficits.",
                DesiredStrategicAction = "Impose foreign customs tariffs and enforce disciplined expenditure ceilings across all nomes."
            };
            report.Ministers.Add(treasurer);

            // 3. High Priest of Amun
            float monPrio = priorities.GetPriorityWeight(StrategicDomain.GreatProjects);
            var priest = new CouncilMinisterOpinion
            {
                Role = CouncilMinisterRole.HighPriest,
                Title = "First Prophet of Amun-Ra at Karnak",
                Name = "High Priest Maya",
                FavoredDomain = StrategicDomain.GreatProjects,
                ApprovalRating01 = Math.Clamp(0.45f + (monPrio * 0.45f) + (indicators.CulturalCohesion * 0.20f), 0.15f, 0.95f),
                FormalAdvice = indicators.CulturalCohesion >= 0.60f
                    ? "The gods look favorably upon the Two Lands. Sacred offerings are fulfilled, and the dynastic legacy shines eternal."
                    : "The temple sanctuaries require stone renovation. The peasantry murmur that divine favor has wavered.",
                CriticalWarning = indicators.CulturalCohesion < 0.40f
                    ? "Deteriorating cultural cohesion and neglected temple rites threaten dynastic legitimacy across the Upper Kingdom."
                    : "Neglecting eternal monument works diminishes sovereign prestige before foreign ambassadors.",
                DesiredStrategicAction = "Dedicate sandstone quarries and corvée masonry labor to complete the Great Pylon at Karnak."
            };
            report.Ministers.Add(priest);

            // 4. Chief Architect & Royal Agronomist
            float agroPrio = priorities.GetPriorityWeight(StrategicDomain.Agriculture);
            var architect = new CouncilMinisterOpinion
            {
                Role = CouncilMinisterRole.ChiefArchitect,
                Title = "Overseer of Works & Inundation Canals",
                Name = "Architect Ineni",
                FavoredDomain = StrategicDomain.Agriculture,
                ApprovalRating01 = Math.Clamp(0.50f + (agroPrio * 0.40f) + (indicators.FoodSecurity * 0.20f) - (monPrio > 0.75f ? 0.20f : 0f), 0.15f, 0.95f),
                FormalAdvice = indicators.FoodSecurity >= 0.65f
                    ? "The agricultural basins are thoroughly silted and fertile. Royal granaries hold sufficient grain for unexpected droughts."
                    : "Basin dikes along the Middle Nile are degraded. Without immediate stone repairs, the next floodwaters will drain unused into the sea.",
                CriticalWarning = resilience.GranaryEmergencyBufferMonths < 4.0f
                    ? $"Depleted Food Reserves: Only {resilience.GranaryEmergencyBufferMonths:F1} months of emergency grain buffered against famine."
                    : "Corvée labor diversion to quarrying monuments threatens the seasonal plowing window.",
                DesiredStrategicAction = "Initiate multi-year irrigation expansion and mandate emergency granary silo construction."
            };
            report.Ministers.Add(architect);

            // 5. Synthesize Structured Ministerial Disagreements
            if (milPrio > 0.65f && fiscPrio > 0.40f)
            {
                report.ActiveDisagreements.Add(new CouncilDisagreementRecord
                {
                    MinisterA = CouncilMinisterRole.General,
                    MinisterB = CouncilMinisterRole.Treasurer,
                    ClashSubject = "Standing Army Appropriations vs Treasury Reserves",
                    Description = "The General demands 200 silver debens for bronze armor, while the Treasurer insists such payroll will bankrupt the crown within six months.",
                    FrictionSeverity01 = 0.75f
                });
            }

            if (monPrio > 0.65f && agroPrio > 0.50f)
            {
                report.ActiveDisagreements.Add(new CouncilDisagreementRecord
                {
                    MinisterA = CouncilMinisterRole.HighPriest,
                    MinisterB = CouncilMinisterRole.ChiefArchitect,
                    ClashSubject = "Corvée Labor Allocation: Temple Pylons vs Irrigation Dikes",
                    Description = "The High Priest demands 2,000 corvée workers for granite cutting, while the Chief Architect warns that diverting harvest labor will cause widespread grain shortages.",
                    FrictionSeverity01 = 0.85f
                });
            }

            // Calculate overall Council Consensus
            float sumApproval = 0f;
            for (int i = 0; i < report.Ministers.Count; i++) sumApproval += report.Ministers[i].ApprovalRating01;
            float baseConsensus = sumApproval / report.Ministers.Count;
            float frictionPenalty = report.ActiveDisagreements.Count * 0.15f;
            report.CouncilConsensus01 = Math.Clamp(baseConsensus - frictionPenalty, 0.10f, 0.95f);

            // Synthesize consensus recommendations
            if (indicators.FoodSecurity < 0.50f)
            {
                report.RecommendedStrategicActions.Add("Council Urgent Priority: Mobilize agricultural dikes and replenish municipal granaries.");
            }
            if (indicators.FiscalStability < 0.45f)
            {
                report.RecommendedStrategicActions.Add("Council Urgent Priority: Impose austerity on discretionary projects and balance monthly silver budget.");
            }
            if (indicators.MilitaryReadiness < 0.40f)
            {
                report.RecommendedStrategicActions.Add("Council Urgent Priority: Reinforce border garrison formations with bronze armaments.");
            }

            return report;
        }
    }
}
