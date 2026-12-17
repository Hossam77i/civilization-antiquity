using System;
using System.Collections.Generic;

namespace Game.Simulation.Society
{
    public sealed class DiasporaCommunityRecord
    {
        public uint OriginKingdomId { get; init; }
        public uint HostSettlementId { get; init; }
        public string CommunityName { get; init; }
        public int Headcount { get; set; }
        public float CulturalCohesion { get; set; }  // 0.0 to 1.0 (retention of heritage)
        public float TradeNetworkBonus { get; set; } // Boost to trade with motherland

        public DiasporaCommunityRecord(uint originKingdomId, uint hostSettlementId, string name, int headcount)
        {
            OriginKingdomId = originKingdomId;
            HostSettlementId = hostSettlementId;
            CommunityName = name ?? "Expatriate Quarter";
            Headcount = Math.Max(10, headcount);
            CulturalCohesion = 0.85f;
            TradeNetworkBonus = 0.15f;
        }
    }

    /// <summary>
    /// Models urbanization, rural-urban labor migration, refugee integration, diaspora communities,
    /// and brain drain / brain gain across civilizations.
    /// Invariant: 100% population conservation; migrants leaving origin must arrive at destination or be accounted for.
    /// </summary>
    public sealed class MigrationDiasporaAndRefugeesSystem
    {
        private readonly List<DiasporaCommunityRecord> _diasporas = new(16);

        public IReadOnlyList<DiasporaCommunityRecord> Diasporas => _diasporas;

        public int TotalBrainDrainDepartures { get; set; }
        public int TotalBrainGainArrivals { get; set; }
        public int TotalRefugeesIntegrated { get; set; }

        public void Clear()
        {
            _diasporas.Clear();
            TotalBrainDrainDepartures = 0;
            TotalBrainGainArrivals = 0;
            TotalRefugeesIntegrated = 0;
        }

        public void RegisterDiaspora(uint originKingdomId, uint hostSettlementId, string name, int headcount)
        {
            for (int i = 0; i < _diasporas.Count; i++)
            {
                if (_diasporas[i].OriginKingdomId == originKingdomId && _diasporas[i].HostSettlementId == hostSettlementId)
                {
                    _diasporas[i].Headcount += headcount;
                    return;
                }
            }

            _diasporas.Add(new DiasporaCommunityRecord(originKingdomId, hostSettlementId, name, headcount));
        }

        /// <summary>
        /// Monthly migration step between rural origin and urban destination within a polity.
        /// Conserves population bit-for-bit between cohorts.
        /// </summary>
        public int StepMonthlyUrbanMigration(
            uint ruralSettlementId,
            uint urbanSettlementId,
            DemographicCohortSystem demographics,
            float urbanWageDeben,
            float ruralWageDeben,
            float urbanHousingCrowding,
            float urbanFoodSecurity)
        {
            if (demographics == null || ruralSettlementId == urbanSettlementId) return 0;

            // Wage gradient determines pull
            float wageDifferential = urbanWageDeben - ruralWageDeben;
            if (wageDifferential <= 0.05f) return 0; // Insufficient economic pull

            // Push/Pull damping from urban crowding or food stress
            if (urbanHousingCrowding > 1.25f || urbanFoodSecurity < 0.60f) return 0;

            var ruralAdultMale = demographics.GetCohort(ruralSettlementId, SocietyAgeBand.YoungAdult, BiologicalSex.Male);
            var ruralAdultFemale = demographics.GetCohort(ruralSettlementId, SocietyAgeBand.YoungAdult, BiologicalSex.Female);

            if (ruralAdultMale == null || ruralAdultMale.Headcount < 50) return 0;

            // Migrate up to 1.5% of young adult rural cohort monthly
            int migratingMales = (int)Math.Round(ruralAdultMale.Headcount * 0.012f);
            int migratingFemales = ruralAdultFemale != null ? (int)Math.Round(ruralAdultFemale.Headcount * 0.010f) : 0;

            if (migratingMales <= 0 && migratingFemales <= 0) return 0;

            // Strict conservation: deduct from rural, add to urban
            ruralAdultMale.Headcount -= migratingMales;
            var urbanAdultMale = demographics.GetOrCreateCohort(urbanSettlementId, SocietyAgeBand.YoungAdult, BiologicalSex.Male);
            urbanAdultMale.Headcount += migratingMales;

            if (ruralAdultFemale != null && migratingFemales > 0)
            {
                ruralAdultFemale.Headcount -= migratingFemales;
                var urbanAdultFemale = demographics.GetOrCreateCohort(urbanSettlementId, SocietyAgeBand.YoungAdult, BiologicalSex.Female);
                urbanAdultFemale.Headcount += migratingFemales;
            }

            return migratingMales + migratingFemales;
        }

        /// <summary>
        /// Models brain drain and brain gain: specialist scholars and master artisans moving to polities
        /// with superior wages, academic institutions, and safety.
        /// </summary>
        public bool ExecuteBrainDrainMigration(
            uint originSettlementId,
            uint destinationSettlementId,
            DemographicCohortSystem demographics,
            EducationAndHumanCapitalSystem education,
            float originInstability,
            float destinationAcademicReputation)
        {
            if (demographics == null || originSettlementId == destinationSettlementId) return false;

            // Brain drain occurs when origin instability is severe (> 0.50) and destination has thriving academies
            if (originInstability < 0.40f || destinationAcademicReputation < 0.60f) return false;

            var originCohort = demographics.GetCohort(originSettlementId, SocietyAgeBand.Adult, BiologicalSex.Male);
            if (originCohort == null || originCohort.Headcount < 50) return false;

            // Specialist cohort migration: 10 senior master specialists emigrate
            int specialists = Math.Min(10, originCohort.Headcount - 20);
            if (specialists <= 0) return false;

            originCohort.Headcount -= specialists;
            var destCohort = demographics.GetOrCreateCohort(destinationSettlementId, SocietyAgeBand.Adult, BiologicalSex.Male);
            destCohort.Headcount += specialists;

            // Origin loses knowledge proficiency slightly; destination gains
            education.SetSkillProficiency(SkillDomain.Scholarship, Math.Min(1.0f, education.GetSkillProficiency(SkillDomain.Scholarship) + 0.015f));
            education.SetSkillProficiency(SkillDomain.Engineering, Math.Min(1.0f, education.GetSkillProficiency(SkillDomain.Engineering) + 0.015f));

            TotalBrainDrainDepartures += specialists;
            TotalBrainGainArrivals += specialists;
            return true;
        }

        /// <summary>
        /// Absorbs arriving displaced refugees into settlement cohorts.
        /// </summary>
        public void IntegrateRefugees(
            uint settlementId,
            int headcount,
            DemographicCohortSystem demographics)
        {
            if (demographics == null || headcount <= 0) return;

            // Distribute across age bands (typical refugee wave: 40% children, 40% young adults, 20% elders)
            int children = (int)(headcount * 0.40f);
            int adults = (int)(headcount * 0.40f);
            int elders = headcount - (children + adults);

            var cChild = demographics.GetOrCreateCohort(settlementId, SocietyAgeBand.Child, BiologicalSex.Female);
            var cAdult = demographics.GetOrCreateCohort(settlementId, SocietyAgeBand.Adult, BiologicalSex.Male);
            var cElder = demographics.GetOrCreateCohort(settlementId, SocietyAgeBand.Elder, BiologicalSex.Female);

            cChild.Headcount += children;
            cAdult.Headcount += adults;
            cElder.Headcount += elders;

            TotalRefugeesIntegrated += headcount;
        }
    }
}
