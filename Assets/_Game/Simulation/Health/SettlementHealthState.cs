using System;
using System.Collections.Generic;

namespace Game.Simulation.Health
{
    /// <summary>
    /// Aggregates local public health, hospital institutions, active epidemic outbreaks,
    /// and pharmaceutical stocks for a specific municipality/settlement.
    /// Supports LOD1 city-scale aggregation and coordinates demographic feedback.
    /// </summary>
    public sealed class SettlementHealthState
    {
        public uint SettlementId { get; init; }

        private readonly List<DiseaseOutbreakState> _outbreaks = new(4);
        private readonly List<MedicalInstitution> _institutions = new(4);
        private readonly Dictionary<uint, float> _remedyStockpile = new(8);

        public IReadOnlyList<DiseaseOutbreakState> Outbreaks => _outbreaks;
        public IReadOnlyList<MedicalInstitution> Institutions => _institutions;
        public IReadOnlyDictionary<uint, float> CentralRemedyStockpile => _remedyStockpile;

        // Municipal Policy & Containment
        public EpidemicResponsePolicy ActivePolicy { get; set; } = EpidemicResponsePolicy.None;
        public ushort PolicyDaysRemaining { get; set; } = 0;

        // Health Indices & Economic Friction
        public float OverallHealthScore { get; set; } = 0.95f;        // 0.0 to 1.0
        public float EffectiveLaborMultiplier { get; set; } = 1.0f;  // Drops when population is incapacitated
        public uint WeeklyFatalities { get; set; } = 0;
        public uint TotalHistoricalFatalities { get; set; } = 0;

        public uint TotalInpatientBeds
        {
            get
            {
                uint sum = 0;
                for (int i = 0; i < _institutions.Count; i++) sum += _institutions[i].InpatientBedCapacity;
                return sum;
            }
        }

        public uint TotalOccupiedBeds
        {
            get
            {
                uint sum = 0;
                for (int i = 0; i < _institutions.Count; i++) sum += _institutions[i].OccupiedBeds;
                return sum;
            }
        }

        public uint TotalPhysicians
        {
            get
            {
                uint sum = 0;
                for (int i = 0; i < _institutions.Count; i++) sum += _institutions[i].PhysicianHeadcount;
                return sum;
            }
        }

        public uint TotalSymptomatic
        {
            get
            {
                uint sum = 0;
                for (int i = 0; i < _outbreaks.Count; i++)
                {
                    if (_outbreaks[i].IsActive) sum += _outbreaks[i].SymptomaticCount;
                }
                return sum;
            }
        }

        public int ActiveOutbreaksCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _outbreaks.Count; i++)
                {
                    if (_outbreaks[i].IsActive) count++;
                }
                return count;
            }
        }

        public SettlementHealthState(uint settlementId)
        {
            SettlementId = settlementId;
        }

        public void AddInstitution(MedicalInstitution institution)
        {
            if (institution != null && !_institutions.Contains(institution))
            {
                _institutions.Add(institution);
            }
        }

        public void AddOutbreak(DiseaseOutbreakState outbreak)
        {
            if (outbreak != null && !_outbreaks.Contains(outbreak))
            {
                _outbreaks.Add(outbreak);
            }
        }

        public bool TryGetActiveOutbreak(uint diseaseId, out DiseaseOutbreakState outbreak)
        {
            for (int i = 0; i < _outbreaks.Count; i++)
            {
                var o = _outbreaks[i];
                if (o.DiseaseId == diseaseId && o.IsActive)
                {
                    outbreak = o;
                    return true;
                }
            }
            outbreak = null;
            return false;
        }

        public bool TryGetOutbreak(uint diseaseId, out DiseaseOutbreakState outbreak)
        {
            for (int i = 0; i < _outbreaks.Count; i++)
            {
                var o = _outbreaks[i];
                if (o.DiseaseId == diseaseId)
                {
                    outbreak = o;
                    return true;
                }
            }
            outbreak = null;
            return false;
        }

        public void AddRemedyStock(uint remedyId, float doses)
        {
            if (doses <= 0f) return;
            if (_remedyStockpile.TryGetValue(remedyId, out float current))
            {
                _remedyStockpile[remedyId] = current + doses;
            }
            else
            {
                _remedyStockpile[remedyId] = doses;
            }
        }

        public float ConsumeRemedyStock(uint remedyId, float requested)
        {
            if (requested <= 0f) return 0f;
            if (!_remedyStockpile.TryGetValue(remedyId, out float current) || current <= 0.001f)
            {
                return 0f;
            }

            float taken = Math.Min(current, requested);
            float remaining = current - taken;
            _remedyStockpile[remedyId] = remaining <= 0.001f ? 0f : remaining;

            return taken;
        }

        public float GetRemedyStock(uint remedyId)
        {
            return _remedyStockpile.TryGetValue(remedyId, out float qty) ? qty : 0f;
        }

        public void ClearAll()
        {
            _outbreaks.Clear();
            _institutions.Clear();
            _remedyStockpile.Clear();
            ActivePolicy = EpidemicResponsePolicy.None;
            PolicyDaysRemaining = 0;
            OverallHealthScore = 0.95f;
            EffectiveLaborMultiplier = 1.0f;
            WeeklyFatalities = 0;
            TotalHistoricalFatalities = 0;
        }
    }
}
