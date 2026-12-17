using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Time;

namespace Game.Simulation.Military
{
    /// <summary>
    /// Specialized military academy for educating and commissioning officers.
    /// Connects institutional knowledge, tactical doctrine, and human capital.
    /// Cadets study ballistics, fortifications, logistics, and drill leadership.
    /// </summary>
    public sealed class MilitaryAcademy
    {
        public uint AcademyId { get; init; }
        public uint KingdomId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; init; }
        public MilitaryDoctrineType FocusDoctrine { get; set; }

        public uint CadetsEnrolled { get; set; }
        public uint GraduationRatePerYear { get; set; }
        public float FacultyAcumen { get; set; }        // 0.5 to 2.0
        public float CurriculumQuality { get; set; }     // 0.5 to 2.0

        public MilitaryAcademy(
            uint academyId,
            uint kingdomId,
            uint settlementId,
            string name,
            MilitaryDoctrineType focusDoctrine = MilitaryDoctrineType.CombinedArms,
            uint cadets = 50,
            uint graduationRate = 10,
            float facultyAcumen = 1.2f,
            float curriculumQuality = 1.0f)
        {
            AcademyId = academyId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            FocusDoctrine = focusDoctrine;
            CadetsEnrolled = cadets;
            GraduationRatePerYear = Math.Max(1, graduationRate);
            FacultyAcumen = Math.Clamp(facultyAcumen, 0.5f, 2.0f);
            CurriculumQuality = Math.Clamp(curriculumQuality, 0.5f, 2.0f);
        }

        public void EnrollCadets(uint count)
        {
            CadetsEnrolled += count;
        }

        public void UpgradeCurriculumWithKnowledge(float knowledgeFactor)
        {
            CurriculumQuality = Math.Min(2.0f, (float)Math.Round(CurriculumQuality + (knowledgeFactor * 0.10f), 3));
            FacultyAcumen = Math.Min(2.0f, (float)Math.Round(FacultyAcumen + (knowledgeFactor * 0.05f), 3));
        }

        public IList<MilitaryOfficer> StepAnnualGraduation(
            ref uint nextOfficerId,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            var graduates = new List<MilitaryOfficer>();
            uint countToGraduate = Math.Min(CadetsEnrolled, GraduationRatePerYear);
            if (countToGraduate == 0) return graduates;

            CadetsEnrolled -= countToGraduate;

            float baseAcumen = Math.Clamp((FacultyAcumen * 0.50f) + (CurriculumQuality * 0.50f), 0.8f, 1.8f);
            float baseLeadership = Math.Clamp(FacultyAcumen * 0.90f, 0.8f, 1.8f);
            float baseDoctrine = Math.Clamp(CurriculumQuality * 0.95f, 0.8f, 1.8f);

            for (uint i = 0; i < countToGraduate; i++)
            {
                uint id = nextOfficerId++;
                string officerName = $"{Name} Graduate #{id}";
                var officer = new MilitaryOfficer(
                    id,
                    KingdomId,
                    officerName,
                    MilitaryCommandRank.CompanyCommander,
                    tacticalAcumen: baseAcumen,
                    leadershipMorale: baseLeadership,
                    doctrineAptitude: baseDoctrine,
                    doctrine: FocusDoctrine,
                    academyPedigree: AcademyId);

                graduates.Add(officer);
            }

            chronicle?.RecordEvent(
                0,
                InternationalEventType.MilitaryAcademyGraduation,
                KingdomId,
                KingdomId,
                (ushort)SettlementId,
                currentDate,
                1,
                $"{Name} commissions {countToGraduate} new officers steeped in {FocusDoctrine} doctrine.");

            return graduates;
        }
    }
}
