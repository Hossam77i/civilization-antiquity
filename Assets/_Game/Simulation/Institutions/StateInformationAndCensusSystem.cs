using System;
using System.Collections.Generic;

namespace Game.Simulation.Institutions
{
    /// <summary>
    /// Tracks cadastral surveys, land registries, tax rolls, population censuses,
    /// and physical archive preservation (papyrus, clay tablets, parchment).
    /// Simulates information divergence between ground truth and state records.
    /// Operates under strict simulation purity: 0 UnityEngine references, 0 heap allocations during steady-state ticks.
    /// </summary>
    public sealed class StateInformationAndCensusSystem
    {
        private readonly List<CensusRecord> _censuses = new(32);
        private uint _nextCensusId = 1;

        public IReadOnlyList<CensusRecord> Censuses => _censuses;

        public float ArchiveMaintenanceFundingRate { get; set; } = 1.0f;
        public int TotalCensusesConducted { get; set; }
        public int TotalArchivesDestroyed { get; set; }

        public StateInformationAndCensusSystem()
        {
        }

        public void Clear()
        {
            _censuses.Clear();
            _nextCensusId = 1;
            ArchiveMaintenanceFundingRate = 1.0f;
            TotalCensusesConducted = 0;
            TotalArchivesDestroyed = 0;
        }

        public CensusRecord ConductCensus(
            uint kingdomId,
            uint settlementId,
            int currentYear,
            int groundTruthPopulation,
            float administrativeReach,
            float officialCompetence)
        {
            // Census quality depends on administrative reach and competence
            float quality = Math.Clamp((administrativeReach * 0.5f) + (officialCompetence * 0.5f), 0.20f, 0.98f);

            // Recorded population diverges based on census quality (undercounts or miscounts)
            int recorded = (int)(groundTruthPopulation * (0.85f + (quality * 0.15f)));

            int cadastralPlots = (int)(groundTruthPopulation * 0.25f * quality);
            float taxableValue = groundTruthPopulation * 1.2f * quality;

            // Check if existing record for this settlement exists
            for (int i = 0; i < _censuses.Count; i++)
            {
                if (_censuses[i].KingdomId == kingdomId && _censuses[i].SettlementId == settlementId)
                {
                    var existing = _censuses[i];
                    existing.YearTaken = currentYear;
                    existing.GroundTruthPopulation = groundTruthPopulation;
                    existing.RecordedPopulation = recorded;
                    existing.CoverageQuality = quality;
                    existing.CadastralPlotsRecorded = cadastralPlots;
                    existing.TotalTaxableValueDeben = taxableValue;
                    existing.ArchiveDegradation = 0f;
                    TotalCensusesConducted++;
                    return existing;
                }
            }

            var record = new CensusRecord(
                _nextCensusId++,
                kingdomId,
                settlementId,
                currentYear,
                groundTruthPopulation,
                recorded,
                quality,
                cadastralPlots,
                taxableValue);

            _censuses.Add(record);
            TotalCensusesConducted++;
            return record;
        }

        public CensusRecord GetCensus(uint kingdomId, uint settlementId)
        {
            for (int i = 0; i < _censuses.Count; i++)
            {
                if (_censuses[i].KingdomId == kingdomId && _censuses[i].SettlementId == settlementId)
                    return _censuses[i];
            }
            return null;
        }

        public float GetInformationAccuracy(uint kingdomId, int currentYear)
        {
            float sumAccuracy = 0f;
            int count = 0;

            for (int i = 0; i < _censuses.Count; i++)
            {
                var c = _censuses[i];
                if (c.KingdomId != kingdomId) continue;

                int ageYears = Math.Max(0, currentYear - c.YearTaken);
                // Accuracy decays over time without new censuses, plus physical archive degradation
                float timeDecay = Math.Clamp(1.0f - (ageYears * 0.03f), 0.15f, 1.0f);
                float archiveHealth = Math.Clamp(1.0f - c.ArchiveDegradation, 0.05f, 1.0f);

                float recordAccuracy = c.CoverageQuality * timeDecay * archiveHealth;
                sumAccuracy += recordAccuracy;
                count++;
            }

            return count > 0 ? (sumAccuracy / count) : 0.30f;
        }

        public float GetCadastralCompleteness(uint kingdomId)
        {
            float sumQuality = 0f;
            int count = 0;

            for (int i = 0; i < _censuses.Count; i++)
            {
                if (_censuses[i].KingdomId == kingdomId)
                {
                    sumQuality += _censuses[i].CoverageQuality * (1f - _censuses[i].ArchiveDegradation);
                    count++;
                }
            }

            return count > 0 ? (sumQuality / count) : 0.25f;
        }

        public void DestroyArchive(uint kingdomId, uint settlementId)
        {
            for (int i = 0; i < _censuses.Count; i++)
            {
                if (_censuses[i].KingdomId == kingdomId && _censuses[i].SettlementId == settlementId)
                {
                    _censuses[i].ArchiveDegradation = 1.0f;
                    _censuses[i].CoverageQuality = 0.05f;
                    _censuses[i].RecordedPopulation = 0;
                    _censuses[i].CadastralPlotsRecorded = 0;
                    TotalArchivesDestroyed++;
                    break;
                }
            }
        }

        /// <summary>
        /// Annual step: degrades archives physically based on funding and time.
        /// Zero managed allocations.
        /// </summary>
        public void StepAnnual(uint kingdomId)
        {
            float annualDegradation = 0.015f * (1.2f - Math.Clamp(ArchiveMaintenanceFundingRate, 0.1f, 1.0f));

            for (int i = 0; i < _censuses.Count; i++)
            {
                if (_censuses[i].KingdomId == kingdomId)
                {
                    _censuses[i].ArchiveDegradation = Math.Clamp(_censuses[i].ArchiveDegradation + annualDegradation, 0f, 0.95f);
                }
            }
        }
    }
}
