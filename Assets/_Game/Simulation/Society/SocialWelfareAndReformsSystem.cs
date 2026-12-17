using System;
using System.Collections.Generic;

namespace Game.Simulation.Society
{
    public sealed class ActiveSocialReformRecord
    {
        public SocialReformType Type { get; init; }
        public uint KingdomId { get; init; }
        public float MonthlyFiscalCostDeben { get; set; }
        public int EnactedYear { get; set; }
        public bool IsActive { get; set; }

        public ActiveSocialReformRecord(SocialReformType type, uint kingdomId, float costDeben, int year)
        {
            Type = type;
            KingdomId = kingdomId;
            MonthlyFiscalCostDeben = costDeben;
            EnactedYear = year;
            IsActive = true;
        }
    }

    /// <summary>
    /// Governs social reforms, institutional welfare safety nets, coerced labor management,
    /// and veteran reintegration.
    /// Invariant: Every social reform has explicit fiscal costs, winners, and institutional prerequisites.
    /// </summary>
    public sealed class SocialWelfareAndReformsSystem
    {
        private readonly List<ActiveSocialReformRecord> _reforms = new(16);

        public IReadOnlyList<ActiveSocialReformRecord> ActiveReforms => _reforms;

        public float TotalWelfareGrainDistributedTons { get; set; }
        public int TotalVeteransSettledOnLand { get; set; }
        public float CorveeLaborMobilizationRate { get; set; } // 0.0 to 1.0 (fraction of peasantry mobilized)

        public void Clear()
        {
            _reforms.Clear();
            TotalWelfareGrainDistributedTons = 0f;
            TotalVeteransSettledOnLand = 0;
            CorveeLaborMobilizationRate = 0.05f;
        }

        public void RestoreReform(ActiveSocialReformRecord reform)
        {
            if (reform != null)
            {
                _reforms.Add(reform);
            }
        }

        public bool HasActiveReform(uint kingdomId, SocialReformType type)
        {
            for (int i = 0; i < _reforms.Count; i++)
            {
                if (_reforms[i].KingdomId == kingdomId && _reforms[i].Type == type && _reforms[i].IsActive)
                    return true;
            }
            return false;
        }

        public ActiveSocialReformRecord EnactReform(uint kingdomId, SocialReformType type, float monthlyCostDeben, int currentYear)
        {
            for (int i = 0; i < _reforms.Count; i++)
            {
                if (_reforms[i].KingdomId == kingdomId && _reforms[i].Type == type)
                {
                    _reforms[i].IsActive = true;
                    _reforms[i].MonthlyFiscalCostDeben = monthlyCostDeben;
                    return _reforms[i];
                }
            }

            var record = new ActiveSocialReformRecord(type, kingdomId, monthlyCostDeben, currentYear);
            _reforms.Add(record);
            return record;
        }

        public void RepealReform(uint kingdomId, SocialReformType type)
        {
            for (int i = 0; i < _reforms.Count; i++)
            {
                if (_reforms[i].KingdomId == kingdomId && _reforms[i].Type == type)
                {
                    _reforms[i].IsActive = false;
                }
            }
        }

        /// <summary>
        /// Monthly welfare execution: disburses emergency relief, checks reform fiscal maintenance,
        /// and applies corvée labor burdens.
        /// </summary>
        public float StepMonthly(
            uint kingdomId,
            ref float royalTreasuryDeben,
            ref float granaryGrainTons,
            float famineSeverity)
        {
            float monthlyTotalDisbursementDeben = 0f;

            for (int i = 0; i < _reforms.Count; i++)
            {
                var refm = _reforms[i];
                if (refm.KingdomId != kingdomId || !refm.IsActive) continue;

                if (royalTreasuryDeben >= refm.MonthlyFiscalCostDeben)
                {
                    royalTreasuryDeben -= refm.MonthlyFiscalCostDeben;
                    monthlyTotalDisbursementDeben += refm.MonthlyFiscalCostDeben;
                }
                else
                {
                    // Fiscal insolvency: reform suspended
                    refm.IsActive = false;
                }
            }

            // Universal Granary Relief during severe famine
            if (HasActiveReform(kingdomId, SocialReformType.UniversalGranaryRelief) && famineSeverity > 0.30f)
            {
                float grainReliefTons = Math.Min(granaryGrainTons * 0.20f, 50.0f);
                granaryGrainTons -= grainReliefTons;
                TotalWelfareGrainDistributedTons += grainReliefTons;
            }

            return monthlyTotalDisbursementDeben;
        }

        /// <summary>
        /// Settles demobilized military veterans on frontier parcels, giving them land tenure,
        /// boosting border security, and preventing veteran banditry.
        /// </summary>
        public void GrantVeteranLandSettlement(uint kingdomId, int veteranCount)
        {
            if (veteranCount <= 0) return;
            TotalVeteransSettledOnLand += veteranCount;
            EnactReform(kingdomId, SocialReformType.VeteranLandGrants, 1.0f, 0);
        }
    }
}
