using System;
using System.Collections.Generic;

namespace Game.Simulation.Society
{
    public sealed class EducationInstitutionRecord
    {
        public uint InstitutionId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; init; }
        public EducationInstitutionType Type { get; set; }
        public int CapacityStudents { get; set; }
        public int EnrolledStudents { get; set; }
        public float TeacherQuality { get; set; }
        public float MonthlyMaintenanceCostDeben { get; set; }
        public bool IsActive { get; set; }

        public EducationInstitutionRecord(
            uint institutionId,
            uint settlementId,
            string name,
            EducationInstitutionType type,
            int capacity = 50,
            float teacherQuality = 1.0f,
            float maintenanceDeben = 1.5f)
        {
            InstitutionId = institutionId;
            SettlementId = settlementId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Type = type;
            CapacityStudents = Math.Max(10, capacity);
            EnrolledStudents = 0;
            TeacherQuality = Math.Max(0.5f, teacherQuality);
            MonthlyMaintenanceCostDeben = maintenanceDeben;
            IsActive = true;
        }
    }

    /// <summary>
    /// Models skill domains, childhood schooling, apprenticeship training, skill decay,
    /// and composite human capital formation.
    /// Invariant: Human capital is NOT a magic scalar, but emerges causally from health, literacy,
    /// experiential skill, and institutional access.
    /// </summary>
    public sealed class EducationAndHumanCapitalSystem
    {
        private readonly List<EducationInstitutionRecord> _institutions = new(32);
        private readonly float[] _skillProficiencies = new float[18]; // 18 domains
        private uint _nextInstitutionId = 1;

        public IReadOnlyList<EducationInstitutionRecord> Institutions => _institutions;
        public IReadOnlyList<float> SkillProficiencies => _skillProficiencies;

        public EducationAndHumanCapitalSystem()
        {
            InitializeDefaultSkills();
        }

        private void InitializeDefaultSkills()
        {
            // Baseline Bronze Age Near East proficiencies (0.0 to 1.0)
            _skillProficiencies[(byte)SkillDomain.Agriculture] = 0.70f;
            _skillProficiencies[(byte)SkillDomain.AnimalHusbandry] = 0.65f;
            _skillProficiencies[(byte)SkillDomain.Carpentry] = 0.50f;
            _skillProficiencies[(byte)SkillDomain.Masonry] = 0.55f;
            _skillProficiencies[(byte)SkillDomain.Metallurgy] = 0.45f;
            _skillProficiencies[(byte)SkillDomain.Pottery] = 0.60f;
            _skillProficiencies[(byte)SkillDomain.Weaving] = 0.65f;
            _skillProficiencies[(byte)SkillDomain.Navigation] = 0.40f;
            _skillProficiencies[(byte)SkillDomain.Shipbuilding] = 0.45f;
            _skillProficiencies[(byte)SkillDomain.Accounting] = 0.35f;
            _skillProficiencies[(byte)SkillDomain.Administration] = 0.40f;
            _skillProficiencies[(byte)SkillDomain.Medicine] = 0.30f;
            _skillProficiencies[(byte)SkillDomain.Engineering] = 0.40f;
            _skillProficiencies[(byte)SkillDomain.MilitaryTactics] = 0.50f;
            _skillProficiencies[(byte)SkillDomain.TradeCommerce] = 0.50f;
            _skillProficiencies[(byte)SkillDomain.Diplomacy] = 0.40f;
            _skillProficiencies[(byte)SkillDomain.Scholarship] = 0.30f;
            _skillProficiencies[(byte)SkillDomain.ReligiousRitual] = 0.75f;
        }

        public void Clear()
        {
            _institutions.Clear();
            _nextInstitutionId = 1;
            InitializeDefaultSkills();
        }

        public void RestoreInstitution(EducationInstitutionRecord inst)
        {
            if (inst != null)
            {
                _institutions.Add(inst);
                if (inst.InstitutionId >= _nextInstitutionId) _nextInstitutionId = inst.InstitutionId + 1;
            }
        }

        public void RestoreSkill(SkillDomain domain, float proficiency)
        {
            _skillProficiencies[(byte)domain] = Math.Clamp(proficiency, 0f, 1f);
        }

        public EducationInstitutionRecord RegisterInstitution(
            uint settlementId,
            string name,
            EducationInstitutionType type,
            int capacity = 50,
            float teacherQuality = 1.0f,
            float maintenanceDeben = 1.5f)
        {
            var record = new EducationInstitutionRecord(
                _nextInstitutionId++,
                settlementId,
                name,
                type,
                capacity,
                teacherQuality,
                maintenanceDeben);
            _institutions.Add(record);
            return record;
        }

        public float GetSkillProficiency(SkillDomain domain) => _skillProficiencies[(byte)domain];

        public void SetSkillProficiency(SkillDomain domain, float value)
        {
            _skillProficiencies[(byte)domain] = Math.Clamp(value, 0f, 1f);
        }

        public float CalculateAverageCraftSkill()
        {
            float sum = _skillProficiencies[(byte)SkillDomain.Agriculture] +
                        _skillProficiencies[(byte)SkillDomain.Carpentry] +
                        _skillProficiencies[(byte)SkillDomain.Masonry] +
                        _skillProficiencies[(byte)SkillDomain.Metallurgy] +
                        _skillProficiencies[(byte)SkillDomain.Pottery] +
                        _skillProficiencies[(byte)SkillDomain.Weaving] +
                        _skillProficiencies[(byte)SkillDomain.Shipbuilding] +
                        _skillProficiencies[(byte)SkillDomain.Engineering];
            return sum / 8.0f;
        }

        /// <summary>
        /// Monthly educational instruction, skill training, and human capital accumulation.
        /// </summary>
        public void StepMonthly(
            uint settlementId,
            DemographicCohortSystem demographics,
            float treasuryDeben)
        {
            if (demographics == null) return;

            var childCohort = demographics.GetCohort(settlementId, SocietyAgeBand.Child, BiologicalSex.Male);
            var adolescentCohort = demographics.GetCohort(settlementId, SocietyAgeBand.Adolescent, BiologicalSex.Male);

            int totalStudentsAvailable = (childCohort?.Headcount ?? 0) + (adolescentCohort?.Headcount ?? 0);
            int totalEnrolled = 0;
            float totalInstructionQuality = 0f;

            for (int i = 0; i < _institutions.Count; i++)
            {
                var inst = _institutions[i];
                if (inst.SettlementId != settlementId || !inst.IsActive) continue;

                // Check fiscal maintenance
                if (treasuryDeben < inst.MonthlyMaintenanceCostDeben)
                {
                    inst.EnrolledStudents = 0;
                    continue; // Closed due to budget shortfall
                }

                int enrollable = Math.Min(inst.CapacityStudents, Math.Max(0, totalStudentsAvailable - totalEnrolled));
                inst.EnrolledStudents = enrollable;
                totalEnrolled += enrollable;
                totalInstructionQuality += enrollable * inst.TeacherQuality;

                // Specific institutional skill progression
                switch (inst.Type)
                {
                    case EducationInstitutionType.ScribalAcademy:
                        AdvanceSkill(SkillDomain.Accounting, 0.0015f * inst.TeacherQuality);
                        AdvanceSkill(SkillDomain.Administration, 0.0015f * inst.TeacherQuality);
                        break;
                    case EducationInstitutionType.CraftGuildWorkshop:
                        AdvanceSkill(SkillDomain.Metallurgy, 0.0020f * inst.TeacherQuality);
                        AdvanceSkill(SkillDomain.Masonry, 0.0020f * inst.TeacherQuality);
                        break;
                    case EducationInstitutionType.TempleSanctuarySchool:
                        AdvanceSkill(SkillDomain.ReligiousRitual, 0.0020f * inst.TeacherQuality);
                        AdvanceSkill(SkillDomain.Scholarship, 0.0010f * inst.TeacherQuality);
                        break;
                    case EducationInstitutionType.MilitaryCadetAcademy:
                        AdvanceSkill(SkillDomain.MilitaryTactics, 0.0025f * inst.TeacherQuality);
                        break;
                    case EducationInstitutionType.ImperialUniversity:
                        AdvanceSkill(SkillDomain.Medicine, 0.0020f * inst.TeacherQuality);
                        AdvanceSkill(SkillDomain.Engineering, 0.0020f * inst.TeacherQuality);
                        AdvanceSkill(SkillDomain.Scholarship, 0.0025f * inst.TeacherQuality);
                        break;
                }
            }

            // Literacy progression among children and adolescents
            if (totalStudentsAvailable > 0 && totalEnrolled > 0)
            {
                float enrollmentRatio = (float)totalEnrolled / totalStudentsAvailable;
                float monthlyLiteracyGain = 0.002f * enrollmentRatio * (totalInstructionQuality / totalEnrolled);

                if (childCohort != null) childCohort.LiteracyProgress = Math.Min(1.0f, childCohort.LiteracyProgress + monthlyLiteracyGain);
                if (adolescentCohort != null) adolescentCohort.LiteracyProgress = Math.Min(1.0f, adolescentCohort.LiteracyProgress + monthlyLiteracyGain);
            }
        }

        private void AdvanceSkill(SkillDomain domain, float delta)
        {
            _skillProficiencies[(byte)domain] = Math.Clamp(_skillProficiencies[(byte)domain] + delta, 0f, 1f);
        }

        /// <summary>
        /// Annual skill decay due to generational mortality and knowledge entropy.
        /// Written institutions preserve skills against decay.
        /// </summary>
        public void StepAnnualSkillDecay(bool hasScribalOrAcademicInstitutions)
        {
            float baseDecay = hasScribalOrAcademicInstitutions ? 0.003f : 0.012f;

            for (int i = 0; i < 18; i++)
            {
                // Skills naturally decay towards minimum baseline (0.15) without active generational practice
                if (_skillProficiencies[i] > 0.15f)
                {
                    _skillProficiencies[i] = Math.Max(0.15f, _skillProficiencies[i] - baseDecay);
                }
            }
        }

        /// <summary>
        /// Evaluates composite human capital rating (0.0 to 1.0).
        /// Directly drives labor productivity multipliers in workshops and farms.
        /// </summary>
        public float EvaluateHumanCapitalRating(float populationHealth, float literacyRate, float institutionalEnrollmentRate)
        {
            float averageCraftSkill = CalculateAverageCraftSkill();
            float rating = (populationHealth * 0.25f) +
                           (literacyRate * 0.25f) +
                           (averageCraftSkill * 0.35f) +
                           (institutionalEnrollmentRate * 0.15f);

            return Math.Clamp(rating, 0.10f, 1.0f);
        }
    }
}
