using System;
using System.Collections.Generic;

namespace Game.Simulation.Institutions
{
    /// <summary>
    /// Models provincial administrative nodes, center-periphery dynamics,
    /// local elite capture, compliance friction, provincial rebelliousness, and autonomy levels.
    /// Operates under strict simulation purity: 0 UnityEngine references, 0 heap allocations during steady-state ticks.
    /// </summary>
    public sealed class ProvincialGovernanceSystem
    {
        private readonly List<ProvincialAdministrativeNode> _provinces = new(16);
        private uint _nextProvinceId = 1;

        public IReadOnlyList<ProvincialAdministrativeNode> Provinces => _provinces;

        public int TotalRebellionsTriggered { get; set; }
        public int TotalProvincesPacified { get; set; }

        public ProvincialGovernanceSystem()
        {
        }

        public void Clear()
        {
            _provinces.Clear();
            _nextProvinceId = 1;
            TotalRebellionsTriggered = 0;
            TotalProvincesPacified = 0;
        }

        public ProvincialAdministrativeNode RegisterProvince(
            uint kingdomId,
            uint settlementId,
            string provinceName,
            uint governorOfficialId,
            ProvincialAutonomyStatus autonomyStatus,
            float distanceToCapitalKm,
            int latencyDays,
            float localEliteCapture,
            float administrativeCompliance,
            float rebelliousness,
            float revenueRetentionRate)
        {
            var node = new ProvincialAdministrativeNode(
                _nextProvinceId++,
                kingdomId,
                settlementId,
                provinceName,
                governorOfficialId,
                autonomyStatus,
                distanceToCapitalKm,
                latencyDays,
                Math.Clamp(localEliteCapture, 0f, 1f),
                Math.Clamp(administrativeCompliance, 0.05f, 1f),
                Math.Clamp(rebelliousness, 0f, 1f),
                Math.Clamp(revenueRetentionRate, 0f, 0.80f));

            _provinces.Add(node);
            return node;
        }

        public ProvincialAdministrativeNode GetProvince(uint kingdomId, uint settlementId)
        {
            for (int i = 0; i < _provinces.Count; i++)
            {
                if (_provinces[i].KingdomId == kingdomId && _provinces[i].SettlementId == settlementId)
                    return _provinces[i];
            }
            return null;
        }

        public void SetAutonomyStatus(uint provinceId, ProvincialAutonomyStatus status)
        {
            for (int i = 0; i < _provinces.Count; i++)
            {
                if (_provinces[i].ProvinceId == provinceId)
                {
                    _provinces[i].AutonomyStatus = status;

                    // Automatically adjust revenue retention based on autonomy level
                    _provinces[i].LocalRevenueRetentionRate = status switch
                    {
                        ProvincialAutonomyStatus.DirectCrownRule => 0.05f,
                        ProvincialAutonomyStatus.DevolvedPrefecture => 0.25f,
                        ProvincialAutonomyStatus.TributaryAutonomy => 0.60f,
                        ProvincialAutonomyStatus.ContestedFrontier => 0.50f,
                        ProvincialAutonomyStatus.DissidentRebellion => 1.00f,
                        _ => 0.10f
                    };
                    break;
                }
            }
        }

        /// <summary>
        /// Monthly center-periphery simulation step.
        /// Updates elite capture, compliance, rebelliousness, and autonomy drift.
        /// Zero managed allocations.
        /// </summary>
        public void StepMonthly(uint kingdomId, float centralEnforcementPower, float crownLegitimacy)
        {
            for (int i = 0; i < _provinces.Count; i++)
            {
                var p = _provinces[i];
                if (p.KingdomId != kingdomId) continue;

                // Center-periphery friction: distance breeds local elite capture
                float distancePressure = (p.DistanceToCapitalKm / 500f) * 0.015f;
                float enforcementRestraint = (centralEnforcementPower - 0.50f) * 0.02f;

                p.LocalEliteCaptureIndex = Math.Clamp(p.LocalEliteCaptureIndex + distancePressure - enforcementRestraint, 0.05f, 0.95f);

                // Compliance is high when central enforcement & crown legitimacy are strong and elite capture is low
                float targetCompliance = (crownLegitimacy * 0.40f) + (centralEnforcementPower * 0.40f) - (p.LocalEliteCaptureIndex * 0.30f);
                p.AdministrativeComplianceRate = Math.Clamp(targetCompliance, 0.10f, 0.98f);

                // Rebelliousness dynamics
                if (p.AutonomyStatus == ProvincialAutonomyStatus.DissidentRebellion)
                {
                    // Rebellious province refuses compliance
                    p.AdministrativeComplianceRate = 0.05f;
                }
                else
                {
                    float unrest = (1.0f - crownLegitimacy) * 0.02f;
                    float repression = centralEnforcementPower * 0.02f;
                    p.ProvincialRebelliousness = Math.Clamp(p.ProvincialRebelliousness + unrest - repression, 0f, 1f);

                    if (p.ProvincialRebelliousness >= 0.85f && p.AutonomyStatus != ProvincialAutonomyStatus.DissidentRebellion)
                    {
                        p.AutonomyStatus = ProvincialAutonomyStatus.DissidentRebellion;
                        p.AdministrativeComplianceRate = 0.05f;
                        TotalRebellionsTriggered++;
                    }
                    else if (p.ProvincialRebelliousness <= 0.20f && p.AutonomyStatus == ProvincialAutonomyStatus.ContestedFrontier)
                    {
                        p.AutonomyStatus = ProvincialAutonomyStatus.DevolvedPrefecture;
                        TotalProvincesPacified++;
                    }
                }
            }
        }
    }
}
