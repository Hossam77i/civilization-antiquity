using System;
using System.Collections.Generic;

namespace Game.Simulation.Society
{
    /// <summary>
    /// Represents an aggregate demographic cohort defined by life-stage age band and biological sex.
    /// Invariant: Cohorts avoid per-person heap allocations while preserving fine demographic heterogeneity.
    /// </summary>
    public sealed class DemographicSexCohortRecord
    {
        public uint CohortId { get; init; }
        public uint SettlementId { get; init; }
        public SocietyAgeBand AgeBand { get; set; }
        public BiologicalSex Sex { get; set; }
        public int Headcount { get; set; }

        public float Health { get; set; }              // 0.0 to 1.0
        public float FoodSatisfaction { get; set; }     // 0.0 to 1.0
        public float LiteracyProgress { get; set; }      // 0.0 to 1.0
        public float HumanCapitalRating { get; set; }   // 0.0 to 1.0
        public int EmployedCount { get; set; }

        public DemographicSexCohortRecord(
            uint cohortId,
            uint settlementId,
            SocietyAgeBand ageBand,
            BiologicalSex sex,
            int headcount)
        {
            CohortId = cohortId;
            SettlementId = settlementId;
            AgeBand = ageBand;
            Sex = sex;
            Headcount = Math.Max(0, headcount);
            Health = 1.0f;
            FoodSatisfaction = 1.0f;
            LiteracyProgress = 0.05f;
            HumanCapitalRating = 0.50f;
            EmployedCount = 0;
        }

        public bool IsWorkingAge => AgeBand is SocietyAgeBand.Adolescent or SocietyAgeBand.YoungAdult or SocietyAgeBand.Adult or SocietyAgeBand.MiddleAge;
        public bool IsReproductiveFemale => Sex == BiologicalSex.Female && (AgeBand is SocietyAgeBand.YoungAdult or SocietyAgeBand.Adult);
        public bool IsDependent => AgeBand is SocietyAgeBand.Infant or SocietyAgeBand.Child or SocietyAgeBand.Elder or SocietyAgeBand.VeryElder;
    }

    /// <summary>
    /// Manages granular demographic age-and-sex cohorts across all settlements.
    /// Models physiological lifecycle aging, dependency ratios, and workforce availability.
    /// </summary>
    public sealed class DemographicCohortSystem
    {
        private readonly List<DemographicSexCohortRecord> _cohorts = new(128);
        private uint _nextCohortId = 1;

        public IReadOnlyList<DemographicSexCohortRecord> Cohorts => _cohorts;

        public void Clear()
        {
            _cohorts.Clear();
            _nextCohortId = 1;
        }

        public void RestoreCohort(DemographicSexCohortRecord cohort)
        {
            if (cohort == null) return;
            for (int i = 0; i < _cohorts.Count; i++)
            {
                if (_cohorts[i].SettlementId == cohort.SettlementId &&
                    _cohorts[i].AgeBand == cohort.AgeBand &&
                    _cohorts[i].Sex == cohort.Sex)
                {
                    _cohorts[i].Headcount = cohort.Headcount;
                    _cohorts[i].Health = cohort.Health;
                    _cohorts[i].FoodSatisfaction = cohort.FoodSatisfaction;
                    _cohorts[i].LiteracyProgress = cohort.LiteracyProgress;
                    _cohorts[i].HumanCapitalRating = cohort.HumanCapitalRating;
                    _cohorts[i].EmployedCount = cohort.EmployedCount;
                    return;
                }
            }
            _cohorts.Add(cohort);
            if (cohort.CohortId >= _nextCohortId) _nextCohortId = cohort.CohortId + 1;
        }

        public DemographicSexCohortRecord GetOrCreateCohort(
            uint settlementId,
            SocietyAgeBand ageBand,
            BiologicalSex sex,
            int initialHeadcount = 0)
        {
            for (int i = 0; i < _cohorts.Count; i++)
            {
                var c = _cohorts[i];
                if (c.SettlementId == settlementId && c.AgeBand == ageBand && c.Sex == sex)
                {
                    return c;
                }
            }

            var record = new DemographicSexCohortRecord(_nextCohortId++, settlementId, ageBand, sex, initialHeadcount);
            _cohorts.Add(record);
            return record;
        }

        public DemographicSexCohortRecord GetCohort(uint settlementId, SocietyAgeBand ageBand, BiologicalSex sex)
        {
            for (int i = 0; i < _cohorts.Count; i++)
            {
                var c = _cohorts[i];
                if (c.SettlementId == settlementId && c.AgeBand == ageBand && c.Sex == sex)
                {
                    return c;
                }
            }
            return null;
        }

        public int GetSettlementPopulation(uint settlementId)
        {
            int total = 0;
            for (int i = 0; i < _cohorts.Count; i++)
            {
                if (_cohorts[i].SettlementId == settlementId)
                {
                    total += _cohorts[i].Headcount;
                }
            }
            return total;
        }

        public int GetSettlementWorkingAgePopulation(uint settlementId)
        {
            int total = 0;
            for (int i = 0; i < _cohorts.Count; i++)
            {
                if (_cohorts[i].SettlementId == settlementId && _cohorts[i].IsWorkingAge)
                {
                    total += _cohorts[i].Headcount;
                }
            }
            return total;
        }

        public int GetSettlementReproductiveFemaleCount(uint settlementId)
        {
            int total = 0;
            for (int i = 0; i < _cohorts.Count; i++)
            {
                if (_cohorts[i].SettlementId == settlementId && _cohorts[i].IsReproductiveFemale)
                {
                    total += _cohorts[i].Headcount;
                }
            }
            return total;
        }

        public float CalculateDependencyRatio(uint settlementId)
        {
            int dependents = 0;
            int workers = 0;
            for (int i = 0; i < _cohorts.Count; i++)
            {
                if (_cohorts[i].SettlementId == settlementId)
                {
                    if (_cohorts[i].IsDependent) dependents += _cohorts[i].Headcount;
                    if (_cohorts[i].IsWorkingAge) workers += _cohorts[i].Headcount;
                }
            }

            return workers > 0 ? (float)dependents / workers : 1.0f;
        }

        /// <summary>
        /// Annual lifecycle transition: advances cohorts through chronological age bands.
        /// Annual fraction:
        /// Infant (5 yrs): 20% / yr
        /// Child (7 yrs): ~14.3% / yr
        /// Adolescent (5 yrs): 20% / yr
        /// YoungAdult (9 yrs): ~11.1% / yr
        /// Adult (15 yrs): ~6.7% / yr
        /// MiddleAge (15 yrs): ~6.7% / yr
        /// Elder (15 yrs): ~6.7% / yr
        /// VeryElder (senescence mortality handled in VitalDynamicsSystem)
        /// Invariant: Demographic mass is strictly conserved during transitions.
        /// </summary>
        public void StepAnnualAging(uint settlementId)
        {
            // Process Male then Female independently
            StepAnnualAgingForSex(settlementId, BiologicalSex.Male);
            StepAnnualAgingForSex(settlementId, BiologicalSex.Female);
        }

        private void StepAnnualAgingForSex(uint settlementId, BiologicalSex sex)
        {
            var infant = GetOrCreateCohort(settlementId, SocietyAgeBand.Infant, sex);
            var child = GetOrCreateCohort(settlementId, SocietyAgeBand.Child, sex);
            var adolescent = GetOrCreateCohort(settlementId, SocietyAgeBand.Adolescent, sex);
            var youngAdult = GetOrCreateCohort(settlementId, SocietyAgeBand.YoungAdult, sex);
            var adult = GetOrCreateCohort(settlementId, SocietyAgeBand.Adult, sex);
            var middleAge = GetOrCreateCohort(settlementId, SocietyAgeBand.MiddleAge, sex);
            var elder = GetOrCreateCohort(settlementId, SocietyAgeBand.Elder, sex);
            var veryElder = GetOrCreateCohort(settlementId, SocietyAgeBand.VeryElder, sex);

            // Calculate advancing mass from older to younger to avoid cascade overwriting
            int advancingElder = (int)Math.Round(elder.Headcount * 0.067f);
            int advancingMiddle = (int)Math.Round(middleAge.Headcount * 0.067f);
            int advancingAdult = (int)Math.Round(adult.Headcount * 0.067f);
            int advancingYoungAdult = (int)Math.Round(youngAdult.Headcount * 0.111f);
            int advancingAdolescent = (int)Math.Round(adolescent.Headcount * 0.200f);
            int advancingChild = (int)Math.Round(child.Headcount * 0.143f);
            int advancingInfant = (int)Math.Round(infant.Headcount * 0.200f);

            // Apply transfers
            elder.Headcount -= advancingElder;
            veryElder.Headcount += advancingElder;

            middleAge.Headcount -= advancingMiddle;
            elder.Headcount += advancingMiddle;

            adult.Headcount -= advancingAdult;
            middleAge.Headcount += advancingAdult;

            youngAdult.Headcount -= advancingYoungAdult;
            adult.Headcount += advancingYoungAdult;

            adolescent.Headcount -= advancingAdolescent;
            youngAdult.Headcount += advancingAdolescent;

            child.Headcount -= advancingChild;
            adolescent.Headcount += advancingChild;

            infant.Headcount -= advancingInfant;
            child.Headcount += advancingInfant;
        }
    }
}
