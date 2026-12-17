using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Society
{
    /// <summary>
    /// Master Society System: the central simulation coordinator for demographics,
    /// age-and-sex cohorts, vital dynamics (births/mortality/life expectancy),
    /// family structures, education and human capital, occupational mobility,
    /// social trust and networks, collective action, migration, and welfare reforms.
    /// Operates under strict simulation purity: 0 UnityEngine references, 0 heap allocations during steady-state stepping.
    /// </summary>
    public sealed class MasterSocietySystem
    {
        private readonly SimulationWorld _world;

        public DemographicCohortSystem Demographics { get; }
        public VitalDynamicsSystem Vitals { get; }
        public FamilyAndHouseholdSystem Households { get; }
        public EducationAndHumanCapitalSystem Education { get; }
        public OccupationAndSocialMobilitySystem Occupation { get; }
        public SocialNetworkAndTrustSystem Networks { get; }
        public SocialConflictAndMovementSystem Conflict { get; }
        public MigrationDiasporaAndRefugeesSystem Migration { get; }
        public SocialWelfareAndReformsSystem Welfare { get; }

        public MasterSocietySystem(SimulationWorld world)
        {
            _world = world;

            Demographics = new DemographicCohortSystem();
            Vitals = new VitalDynamicsSystem();
            Households = new FamilyAndHouseholdSystem();
            Education = new EducationAndHumanCapitalSystem();
            Occupation = new OccupationAndSocialMobilitySystem();
            Networks = new SocialNetworkAndTrustSystem();
            Conflict = new SocialConflictAndMovementSystem();
            Migration = new MigrationDiasporaAndRefugeesSystem();
            Welfare = new SocialWelfareAndReformsSystem();

            InitializeDefaultNearEastSociety();
        }

        public void ClearAll()
        {
            Demographics.Clear();
            Vitals.Clear();
            Households.Clear();
            Education.Clear();
            Occupation.Clear();
            Networks.Clear();
            Conflict.Clear();
            Migration.Clear();
            Welfare.Clear();
        }

        public void InitializeDefaultNearEastSociety()
        {
            ClearAll();

            // 1. Initialize Demographic Cohorts for Settlement #1 (Thebes: ~4,200 total population)
            InitializeSettlementCohorts(1, 4200);

            // Settlement #2 (Memphis: ~3,060 total population)
            InitializeSettlementCohorts(2, 3060);

            // Settlement #3 (Byblos: ~2,500 total population)
            InitializeSettlementCohorts(3, 2500);

            // 2. Initial Educational Institutions
            Education.RegisterInstitution(1, "Karnak Temple Scribe School", EducationInstitutionType.ScribalAcademy, capacity: 60, teacherQuality: 1.2f, maintenanceDeben: 2.0f);
            Education.RegisterInstitution(1, "Theban Royal Bronze Guild Workshop", EducationInstitutionType.CraftGuildWorkshop, capacity: 40, teacherQuality: 1.1f, maintenanceDeben: 1.5f);
            Education.RegisterInstitution(2, "Ptah Sanctuary Learning Circle", EducationInstitutionType.TempleSanctuarySchool, capacity: 50, teacherQuality: 1.0f, maintenanceDeben: 1.5f);
            Education.RegisterInstitution(3, "Byblian Shipwright Master Guild", EducationInstitutionType.CraftGuildWorkshop, capacity: 45, teacherQuality: 1.3f, maintenanceDeben: 2.0f);

            // 3. Initial Household Records
            Households.GetOrCreateRecord(1);
            Households.GetOrCreateRecord(2);
            Households.GetOrCreateRecord(3);

            // 4. Initial Diaspora
            Migration.RegisterDiaspora(originKingdomId: 4, hostSettlementId: 2, name: "Byblian Phoenician Merchant Quarter", headcount: 80);
        }

        private void InitializeSettlementCohorts(uint settlementId, int totalPopulation)
        {
            // Historical age pyramid distribution:
            // Infant (0-4): ~14%
            // Child (5-11): ~18%
            // Adolescent (12-16): ~12%
            // YoungAdult (17-25): ~18%
            // Adult (26-40): ~22%
            // MiddleAge (41-55): ~10%
            // Elder (56-70): ~5%
            // VeryElder (71+): ~1%
            // Sex split roughly 50/50

            int half = totalPopulation / 2;

            CreateCohortPair(settlementId, SocietyAgeBand.Infant, (int)(half * 0.14f));
            CreateCohortPair(settlementId, SocietyAgeBand.Child, (int)(half * 0.18f));
            CreateCohortPair(settlementId, SocietyAgeBand.Adolescent, (int)(half * 0.12f));
            CreateCohortPair(settlementId, SocietyAgeBand.YoungAdult, (int)(half * 0.18f));
            CreateCohortPair(settlementId, SocietyAgeBand.Adult, (int)(half * 0.22f));
            CreateCohortPair(settlementId, SocietyAgeBand.MiddleAge, (int)(half * 0.10f));
            CreateCohortPair(settlementId, SocietyAgeBand.Elder, (int)(half * 0.05f));
            CreateCohortPair(settlementId, SocietyAgeBand.VeryElder, (int)(half * 0.01f));
        }

        private void CreateCohortPair(uint settlementId, SocietyAgeBand band, int halfHeadcount)
        {
            Demographics.GetOrCreateCohort(settlementId, band, BiologicalSex.Male, halfHeadcount);
            Demographics.GetOrCreateCohort(settlementId, band, BiologicalSex.Female, halfHeadcount);
        }

        // --- Multi-Cadence SimLOD Stepping Hooks ---

        public void StepDay()
        {
            // Daily fast checks (0 heap allocations)
        }

        public void StepWeekly()
        {
            // Weekly vital checks and micro-mobility (0 heap allocations)
        }

        public void StepMonthly()
        {
            if (_world == null) return;

            var settlements = _world.Settlements;
            if (settlements == null) return;

            foreach (var settlement in settlements)
            {
                uint sId = settlement.SettlementId;
                uint kId = settlement.KingdomId;
                var polity = _world.GetPolity(kId);

                // Fetch municipal and health state
                var health = _world.Health.GetOrCreateSettlementHealth(sId);
                var muni = _world.Municipalities.GetMunicipality(sId);

                float foodSec = 1.0f;
                float wealthDeben = 1.0f;
                float debtRatio = 0f;

                if (_world.Economy != null)
                {
                    var peasantStratum = _world.Economy.Households.GetStratum(sId, Economy.EconomicClass.SubsistenceFarmer);
                    if (peasantStratum != null)
                    {
                        foodSec = peasantStratum.FoodSecurityIndex;
                        wealthDeben = peasantStratum.AverageWealthPerCapita;
                        debtRatio = peasantStratum.TotalWealthDeben > 0 ? peasantStratum.DebtObligationDeben / peasantStratum.TotalWealthDeben : 0f;
                    }
                }

                float healthScore = health?.OverallHealthScore ?? 0.95f;
                float sanitation = muni?.OverallSanitationIndex ?? 0.70f;
                float waterStress = muni?.WaterStressIndex ?? 0.0f;
                uint inpatients = health?.TotalOccupiedBeds ?? 0;

                // 1. Vital Dynamics (Births, Deaths, Life Expectancy)
                Vitals.StepMonthlyVitalDynamics(sId, Demographics, foodSec, healthScore, sanitation, waterStress, inpatients);

                // 2. Family and Households
                float crowding = muni != null ? muni.GetOvercrowdingRatio(settlement.TotalPopulation) : 1.0f;
                float literacy = Education.GetSkillProficiency(SkillDomain.Scholarship);
                Households.StepMonthly(sId, Demographics, foodSec, crowding, debtRatio, literacy, healthScore, 0.25f, wealthDeben);

                // 3. Education & Human Capital
                float treasury = polity?.TreasurySilverDeben ?? 100f;
                Education.StepMonthly(sId, Demographics, treasury);

                // 4. Social Mobility
                bool debtAbolished = Welfare.HasActiveReform(kId, SocialReformType.DebtBondageAbolition);
                Occupation.StepMonthlyMobility(literacy, wealthDeben, debtRatio, 1.0f - foodSec, debtAbolished);

                // 5. Social Networks & Trust
                float legitimacy = polity?.Legitimacy ?? 0.85f;
                float capacity = polity?.Capacity.AdministrativeCapacity ?? 0.5f;
                Networks.StepMonthly(legitimacy, capacity, Households.GetOrCreateRecord(sId).MultidimensionalPovertyIndex, 0.45f, 0f, 0.05f);

                // 6. Conflict & Movements
                float taxPressure = 0.20f;
                float discontentDelta = Conflict.StepMonthly(kId, foodSec, taxPressure, Households.GetOrCreateRecord(sId).MultidimensionalPovertyIndex, 0.45f, debtRatio);
                if (polity != null && discontentDelta > 0f)
                {
                    polity.PublicDiscontent = Math.Clamp(polity.PublicDiscontent + discontentDelta, 0f, 1f);
                }

                // 7. Welfare & Relief
                if (polity != null)
                {
                    float royalTreasury = polity.TreasurySilverDeben;
                    float granaryGrain = polity.GranaryGrainTons;
                    Welfare.StepMonthly(kId, ref royalTreasury, ref granaryGrain, 1.0f - foodSec);
                    polity.TreasurySilverDeben = royalTreasury;
                    polity.GranaryGrainTons = granaryGrain;
                }
            }

            // Urban migration between Thebes (Settlement #1) and Memphis (Settlement #2)
            if (_world.GetSettlement(1) != null && _world.GetSettlement(2) != null)
            {
                Migration.StepMonthlyUrbanMigration(1, 2, Demographics, 0.65f, 0.45f, 1.0f, 1.0f);
            }
        }

        public void StepAnnual()
        {
            if (_world == null) return;

            var settlements = _world.Settlements;
            if (settlements == null) return;

            foreach (var settlement in settlements)
            {
                // 1. Advance Demographic Age Bands
                Demographics.StepAnnualAging(settlement.SettlementId);
            }

            // 2. Annual Skill Decay
            bool hasAcademies = Education.Institutions.Count > 0;
            Education.StepAnnualSkillDecay(hasAcademies);
        }
    }
}
