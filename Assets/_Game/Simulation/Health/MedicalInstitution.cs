using System;
using System.Collections.Generic;

namespace Game.Simulation.Health
{
    /// <summary>
    /// Represents a physical medical institution (shrine, temple sanctuary, civic infirmary,
    /// field hospital, or academy).
    /// Bound by real physical capacity, beds, practitioners, remedies, sanitation, and maintenance.
    /// </summary>
    public sealed class MedicalInstitution
    {
        public uint InstitutionId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; init; }
        public MedicalInstitutionType Type { get; init; }
        public byte Tier { get; set; }

        // Physical Bed Capacity
        public uint InpatientBedCapacity { get; set; }
        public uint OccupiedBeds { get; set; }

        // Human Capital Roster
        public uint AssignedPhysicianCohortId { get; set; }
        public uint PhysicianHeadcount { get; set; }
        public float PhysicianSkillLevel { get; set; } // 1.0 = Apprentice, 2.0 = Senior Physician, 3.0 = Chief Medical Scholar

        // Physical Pharmaceutical Dispensary
        private readonly Dictionary<uint, float> _remedyInventory = new(8);
        public IReadOnlyDictionary<uint, float> RemedyInventory => _remedyInventory;

        // Municipal Fiscal Maintenance
        public float MonthlyMaintenanceDeben { get; set; }
        public float SanitationScore { get; set; } = 0.85f;
        public bool QuarantineWardActive { get; set; }

        // Clinical Performance Tracking
        public uint PatientsTreatedTotal { get; set; }
        public uint FatalitiesPreventedTotal { get; set; }
        public uint TreatmentFailuresTotal { get; set; }

        public uint AvailableBeds => InpatientBedCapacity > OccupiedBeds ? InpatientBedCapacity - OccupiedBeds : 0;

        public MedicalInstitution(
            uint institutionId,
            uint settlementId,
            string name,
            MedicalInstitutionType type,
            byte tier = 1,
            uint bedCapacity = 50,
            uint physicianHeadcount = 5,
            float physicianSkill = 1.0f,
            float maintenanceDeben = 5.0f)
        {
            InstitutionId = institutionId;
            SettlementId = settlementId;
            Name = name ?? $"Medical Institution #{institutionId}";
            Type = type;
            Tier = Math.Max((byte)1, tier);
            InpatientBedCapacity = bedCapacity;
            OccupiedBeds = 0;
            AssignedPhysicianCohortId = 0;
            PhysicianHeadcount = physicianHeadcount;
            PhysicianSkillLevel = Math.Clamp(physicianSkill, 0.5f, 5.0f);
            MonthlyMaintenanceDeben = Math.Max(0f, maintenanceDeben);
            SanitationScore = 0.85f;
            QuarantineWardActive = false;
        }

        public uint AdmitPatients(uint requested)
        {
            if (requested == 0) return 0;
            uint admitted = Math.Min(requested, AvailableBeds);
            OccupiedBeds += admitted;
            return admitted;
        }

        public void DischargePatients(uint count)
        {
            if (count >= OccupiedBeds) OccupiedBeds = 0;
            else OccupiedBeds -= count;
        }

        public void AddRemedyStock(uint remedyId, float doses)
        {
            if (doses <= 0f) return;
            if (_remedyInventory.TryGetValue(remedyId, out float current))
            {
                _remedyInventory[remedyId] = current + doses;
            }
            else
            {
                _remedyInventory[remedyId] = doses;
            }
        }

        public float ConsumeRemedyDoses(uint remedyId, float requestedDoses)
        {
            if (requestedDoses <= 0f) return 0f;
            if (!_remedyInventory.TryGetValue(remedyId, out float current) || current <= 0.001f)
            {
                return 0f;
            }

            float consumed = Math.Min(current, requestedDoses);
            float remaining = current - consumed;
            _remedyInventory[remedyId] = remaining <= 0.001f ? 0f : remaining;

            return consumed;
        }

        public float GetRemedyStock(uint remedyId)
        {
            return _remedyInventory.TryGetValue(remedyId, out float qty) ? qty : 0f;
        }

        public void ClearRemedies()
        {
            _remedyInventory.Clear();
        }

        /// <summary>
        /// Evaluates clinical treatment efficacy based on physician skill, staffing ratio,
        /// facility sanitation, and institutional tier.
        /// Returns 0.0 to 1.0.
        /// </summary>
        public float CalculateClinicalEfficacy(uint targetRemedyId = 0)
        {
            float staffingRatio = OccupiedBeds > 0 ? (float)PhysicianHeadcount / Math.Max(1u, OccupiedBeds / 5u) : 1.0f;
            staffingRatio = Math.Clamp(staffingRatio, 0.20f, 1.50f);

            float remedyBonus = 0f;
            if (targetRemedyId > 0 && GetRemedyStock(targetRemedyId) > 0.5f)
            {
                remedyBonus = 0.35f;
            }

            float baseEfficacy = (Tier * 0.15f) + (PhysicianSkillLevel * 0.15f) + (SanitationScore * 0.20f) + remedyBonus;
            return Math.Clamp(baseEfficacy * staffingRatio, 0.10f, 0.95f);
        }
    }
}
