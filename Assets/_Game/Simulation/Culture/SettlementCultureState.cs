using System;
using System.Collections.Generic;

namespace Game.Simulation.Culture
{
    /// <summary>
    /// Aggregated cultural, linguistic, monumental, and tourism state of an individual municipality.
    /// Operates with zero allocations in steady-state ticks.
    /// </summary>
    public sealed class SettlementCultureState
    {
        private readonly Dictionary<uint, float> _elementAdoptions = new(16);
        private readonly List<uint> _adoptedElementIds = new(16);
        private readonly List<CulturalInstitution> _institutions = new(8);
        private readonly List<CulturalArtifact> _artifacts = new(16);
        private readonly List<CulturalFestival> _festivals = new(4);
        private readonly List<HistoricalMemory> _memories = new(16);
        private readonly List<TourismAttraction> _attractions = new(8);

        public uint SettlementId { get; init; }
        public uint PrimaryLanguageId { get; set; }
        public float LiteracyRate { get; set; }           // 0.0 to 1.0 (emerges from scribal academies & state complexity)
        public float CulturalPrestige { get; set; }       // 0.0 to 100.0
        public float SocialCohesion { get; set; }         // 0.0 to 1.0
        public float TourismReputation { get; set; }       // 0.0 to 100.0 (drops during plagues/wars/disasters)
        public float MonthlyHospitalityRevenueDeben { get; set; }
        public uint MonthlyTouristArrivals { get; set; }

        public IReadOnlyDictionary<uint, float> ElementAdoptions => _elementAdoptions;
        public IReadOnlyList<uint> AdoptedElementIds => _adoptedElementIds;
        public List<CulturalInstitution> Institutions => _institutions;
        public List<CulturalArtifact> Artifacts => _artifacts;
        public List<CulturalFestival> Festivals => _festivals;
        public List<HistoricalMemory> Memories => _memories;
        public List<TourismAttraction> Attractions => _attractions;

        public SettlementCultureState(uint settlementId, uint primaryLanguageId = LanguageDefinition.MiddleEgyptianId)
        {
            SettlementId = settlementId;
            PrimaryLanguageId = primaryLanguageId;
            LiteracyRate = 0.02f; // ~2% historical baseline for early Bronze Age
            CulturalPrestige = 20.0f;
            SocialCohesion = 0.85f;
            TourismReputation = 50.0f;
            MonthlyHospitalityRevenueDeben = 0f;
            MonthlyTouristArrivals = 0;
        }

        public float GetElementAdoption(uint elementId)
        {
            return _elementAdoptions.TryGetValue(elementId, out float share) ? share : 0f;
        }

        public void SetElementAdoption(uint elementId, float share)
        {
            share = Math.Clamp(share, 0f, 1f);
            if (!_elementAdoptions.ContainsKey(elementId))
            {
                _adoptedElementIds.Add(elementId);
            }
            _elementAdoptions[elementId] = share;
        }

        public void AddInstitution(CulturalInstitution inst)
        {
            if (inst != null && !_institutions.Contains(inst))
            {
                _institutions.Add(inst);
            }
        }

        public void AddArtifact(CulturalArtifact artifact)
        {
            if (artifact != null && !_artifacts.Contains(artifact))
            {
                _artifacts.Add(artifact);
            }
        }

        public void AddFestival(CulturalFestival festival)
        {
            if (festival != null && !_festivals.Contains(festival))
            {
                _festivals.Add(festival);
            }
        }

        public void AddMemory(HistoricalMemory memory)
        {
            if (memory != null && !_memories.Contains(memory))
            {
                _memories.Add(memory);
            }
        }

        public void AddAttraction(TourismAttraction attraction)
        {
            if (attraction != null && !_attractions.Contains(attraction))
            {
                _attractions.Add(attraction);
            }
        }

        public float CalculateTotalAttractiveness()
        {
            float total = 0f;
            for (int i = 0; i < _attractions.Count; i++)
            {
                total += _attractions[i].EffectiveAttractiveness;
            }
            return total;
        }

        public void ClearAll()
        {
            _elementAdoptions.Clear();
            _adoptedElementIds.Clear();
            _institutions.Clear();
            _artifacts.Clear();
            _festivals.Clear();
            _memories.Clear();
            _attractions.Clear();
            MonthlyHospitalityRevenueDeben = 0f;
            MonthlyTouristArrivals = 0;
        }
    }
}
