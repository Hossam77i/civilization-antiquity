using System;
using System.Collections.Generic;
using Game.Simulation.Society;
using Game.Simulation.World;

namespace Game.Presentation.Society
{
    public readonly struct DemographicPyramidBand
    {
        public SocietyAgeBand AgeBand { get; }
        public int MaleHeadcount { get; }
        public int FemaleHeadcount { get; }
        public int TotalHeadcount => MaleHeadcount + FemaleHeadcount;

        public DemographicPyramidBand(SocietyAgeBand band, int male, int female)
        {
            AgeBand = band;
            MaleHeadcount = male;
            FemaleHeadcount = female;
        }
    }

    public sealed class NationalSocietyProjection
    {
        public uint KingdomId { get; init; }
        public int TotalPopulation { get; set; }
        public int WorkingAgePopulation { get; set; }
        public float DependencyRatio { get; set; }
        public float LifeExpectancyYears { get; set; }
        public float CrudeBirthRatePer1000 { get; set; }
        public float CrudeMortalityRatePer1000 { get; set; }

        public float MultidimensionalPovertyIndex { get; set; }
        public float HumanCapitalRating { get; set; }
        public float GeneralizedSocialTrust { get; set; }
        public float CrimeRateIndex { get; set; }

        public int ActiveMovementsCount { get; set; }
        public int ActiveReformsCount { get; set; }

        public List<DemographicPyramidBand> PopulationPyramid { get; } = new(8);
        public Dictionary<SkillDomain, float> SkillProficiencies { get; } = new(18);
    }

    public sealed class SocialCausalExplanation
    {
        public string PrimaryTrend { get; set; }
        public List<string> UnderlyingDrivers { get; } = new(6);
        public string ProjectedConsequence { get; set; }
    }

    /// <summary>
    /// Pure read-only projection engine for demographic pyramids, human capital,
    /// social stability, causal explanations, and multi-horizon counterfactuals.
    /// Invariant: Strictly read-only; never mutates simulation state.
    /// </summary>
    public sealed class SocietyProjectionEngine
    {
        public NationalSocietyProjection ProjectNationalSociety(SimulationWorld world, uint kingdomId)
        {
            var proj = new NationalSocietyProjection { KingdomId = kingdomId };
            if (world?.Society == null) return proj;

            var society = world.Society;
            int totalPop = 0;
            int workingPop = 0;
            float totalPoverty = 0f;
            int settlementCount = 0;

            // Aggregate pyramid over all kingdom settlements
            Span<int> maleCounts = stackalloc int[8];
            Span<int> femaleCounts = stackalloc int[8];

            foreach (var settlement in world.Settlements)
            {
                if (settlement.KingdomId != kingdomId) continue;
                settlementCount++;
                uint sId = settlement.SettlementId;

                totalPop += society.Demographics.GetSettlementPopulation(sId);
                workingPop += society.Demographics.GetSettlementWorkingAgePopulation(sId);

                for (int b = 0; b < 8; b++)
                {
                    var band = (SocietyAgeBand)b;
                    var mCohort = society.Demographics.GetCohort(sId, band, BiologicalSex.Male);
                    var fCohort = society.Demographics.GetCohort(sId, band, BiologicalSex.Female);

                    if (mCohort != null) maleCounts[b] += mCohort.Headcount;
                    if (fCohort != null) femaleCounts[b] += fCohort.Headcount;
                }

                if (society.Households.Records.TryGetValue(sId, out var hRec))
                {
                    totalPoverty += hRec.MultidimensionalPovertyIndex;
                }
            }

            proj.TotalPopulation = totalPop;
            proj.WorkingAgePopulation = workingPop;
            proj.DependencyRatio = workingPop > 0 ? (float)(totalPop - workingPop) / workingPop : 1.0f;
            proj.MultidimensionalPovertyIndex = settlementCount > 0 ? totalPoverty / settlementCount : 0.20f;

            for (int b = 0; b < 8; b++)
            {
                proj.PopulationPyramid.Add(new DemographicPyramidBand((SocietyAgeBand)b, maleCounts[b], femaleCounts[b]));
            }

            for (int s = 0; s < 18; s++)
            {
                var domain = (SkillDomain)s;
                proj.SkillProficiencies[domain] = society.Education.GetSkillProficiency(domain);
            }

            proj.HumanCapitalRating = society.Education.EvaluateHumanCapitalRating(0.95f, society.Education.GetSkillProficiency(SkillDomain.Scholarship), 0.5f);
            proj.GeneralizedSocialTrust = society.Networks.GeneralizedSocialTrust;
            proj.CrimeRateIndex = society.Networks.CrimeRateIndex;

            int activeMovs = 0;
            for (int m = 0; m < society.Conflict.ActiveMovements.Count; m++)
            {
                if (society.Conflict.ActiveMovements[m].KingdomId == kingdomId && society.Conflict.ActiveMovements[m].IsActive)
                    activeMovs++;
            }
            proj.ActiveMovementsCount = activeMovs;

            int activeRefs = 0;
            for (int r = 0; r < society.Welfare.ActiveReforms.Count; r++)
            {
                if (society.Welfare.ActiveReforms[r].KingdomId == kingdomId && society.Welfare.ActiveReforms[r].IsActive)
                    activeRefs++;
            }
            proj.ActiveReformsCount = activeRefs;

            // Derived vital statistics
            proj.LifeExpectancyYears = VitalDynamicsSystem.CalculateLifeExpectancyYears(1.0f - (proj.MultidimensionalPovertyIndex * 0.5f), 0.90f, 0.70f, 0f);
            proj.CrudeBirthRatePer1000 = totalPop > 0 ? ((float)society.Vitals.LastMonthlyBirths * 12f / totalPop) * 1000f : 35f;
            proj.CrudeMortalityRatePer1000 = totalPop > 0 ? ((float)society.Vitals.LastMonthlyDeaths * 12f / totalPop) * 1000f : 25f;

            return proj;
        }

        public SocialCausalExplanation ExplainPopulationTrend(SimulationWorld world, uint kingdomId)
        {
            var explanation = new SocialCausalExplanation();
            if (world?.Society == null) return explanation;

            var vitals = world.Society.Vitals;
            if (vitals.LastMonthlyBirths >= vitals.LastMonthlyDeaths)
            {
                explanation.PrimaryTrend = "Population Growth";
                explanation.UnderlyingDrivers.Add("High food security and granary surpluses promoting nuptiality and births.");
                explanation.UnderlyingDrivers.Add("Adequate municipal sanitation suppressing waterborne epidemic mortality.");
                explanation.ProjectedConsequence = "Expanding adult workforce entering agriculture and crafts over the next decade.";
            }
            else
            {
                explanation.PrimaryTrend = "Population Contraction";
                explanation.UnderlyingDrivers.Add("Elevated infant and child mortality due to food stress or sanitation deficit.");
                explanation.UnderlyingDrivers.Add("Depressed marriage formation from economic insecurity.");
                explanation.ProjectedConsequence = "Labor shortages emerging in workshops and agricultural basin maintenance within 5-8 years.";
            }

            return explanation;
        }

        public float ForecastHumanCapitalCounterfactual(SimulationWorld world, int horizonYears, bool expandScribalAcademies, bool expandSanitation)
        {
            if (world?.Society == null) return 0.5f;

            float currentHC = world.Society.Education.EvaluateHumanCapitalRating(0.90f, world.Society.Education.GetSkillProficiency(SkillDomain.Scholarship), 0.5f);
            float annualGain = 0f;

            if (expandScribalAcademies) annualGain += 0.008f;
            if (expandSanitation) annualGain += 0.005f;

            return Math.Clamp(currentHC + (annualGain * horizonYears), 0.10f, 1.0f);
        }
    }
}
