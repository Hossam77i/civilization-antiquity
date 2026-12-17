using System;
using System.Collections.Generic;
using Game.Simulation.Institutions;
using Game.Simulation.World;

namespace Game.Presentation.Institutions
{
    public struct StateCapacityReadModel
    {
        public float AdministrativeReach;
        public float FiscalExtractionEfficiency;
        public float LegalClarityAndRuleOfLaw;
        public float JudicialThroughputAndFairness;
        public float EnforcementCoercivePower;
        public float InformationQualityAndCadastre;
        public float CommunicationSpeed;
        public float InfrastructureQuality;
        public float CrisisResponseReadiness;
        public float AntiCorruptionIntegrity;
        public float InstitutionalMemory;
        public float BureaucraticMeritocracy;
        public float InstitutionalLegitimacyScore;
        public float StateFragilityIndex;
        public float CompositeCapacity;
    }

    public struct JusticeDashboardReadModel
    {
        public int ActiveCasesCount;
        public int BacklogCount;
        public float AverageDaysInProcess;
        public float PublicTrustInJustice;
        public int TotalCasesResolved;
        public int TotalWrongfulConvictions;
        public int TotalAppealsHeard;
        public int CodifiedStatutesCount;
        public float PropertyRightsSecurity;
        public float ContractPredictability;
    }

    public struct InstitutionRosterItem
    {
        public uint InstitutionId;
        public string Name;
        public InstitutionCategory Category;
        public InstitutionalMaturity Maturity;
        public float BudgetAllocated;
        public int StaffHeadcount;
        public float OperationalEfficiency;
        public float CorruptionRate;
    }

    public struct ProvincialAutonomyItem
    {
        public uint ProvinceId;
        public string ProvinceName;
        public ProvincialAutonomyStatus AutonomyStatus;
        public float DistanceKm;
        public int LatencyDays;
        public float EliteCapture;
        public float ComplianceRate;
        public float Rebelliousness;
    }

    public struct CivilServantRosterItem
    {
        public uint OfficialId;
        public string Name;
        public AdministrativeRank Rank;
        public float Competence;
        public float Loyalty;
        public float CorruptionTemptation;
        public float SalaryDeben;
        public int TenureYears;
    }

    /// <summary>
    /// Pure projection engine converting authoritative simulation state into presentation read models.
    /// Strictly follows SIMULATION -> Read Models -> PRESENTATION architecture.
    /// Zero steady-state heap allocations using preallocated buffers.
    /// </summary>
    public sealed class InstitutionProjectionEngine
    {
        private readonly List<InstitutionRosterItem> _institutionBuffer = new(32);
        private readonly List<ProvincialAutonomyItem> _provinceBuffer = new(16);
        private readonly List<CivilServantRosterItem> _personnelBuffer = new(32);

        public StateCapacityReadModel ProjectCapacityModel(SimulationWorld world, uint kingdomId)
        {
            var model = new StateCapacityReadModel();
            if (world?.StateInstitutions == null) return model;

            var profile = world.StateInstitutions.CurrentProfile;
            model.AdministrativeReach = profile.AdministrativeReach;
            model.FiscalExtractionEfficiency = profile.FiscalExtractionEfficiency;
            model.LegalClarityAndRuleOfLaw = profile.LegalClarityAndRuleOfLaw;
            model.JudicialThroughputAndFairness = profile.JudicialThroughputAndFairness;
            model.EnforcementCoercivePower = profile.EnforcementCoercivePower;
            model.InformationQualityAndCadastre = profile.InformationQualityAndCadastre;
            model.CommunicationSpeed = profile.CommunicationSpeed;
            model.InfrastructureQuality = profile.InfrastructureQuality;
            model.CrisisResponseReadiness = profile.CrisisResponseReadiness;
            model.AntiCorruptionIntegrity = profile.AntiCorruptionIntegrity;
            model.InstitutionalMemory = profile.InstitutionalMemory;
            model.BureaucraticMeritocracy = profile.BureaucraticMeritocracy;
            model.InstitutionalLegitimacyScore = profile.InstitutionalLegitimacyScore;
            model.StateFragilityIndex = profile.StateFragilityIndex;
            model.CompositeCapacity = profile.CompositeCapacity;

            return model;
        }

        public JusticeDashboardReadModel ProjectJusticeModel(SimulationWorld world, uint kingdomId)
        {
            var model = new JusticeDashboardReadModel();
            if (world?.StateInstitutions == null) return model;

            var inst = world.StateInstitutions;
            model.ActiveCasesCount = inst.Courts.Cases.Count;
            model.BacklogCount = inst.Courts.GetBacklogCount(kingdomId);
            model.AverageDaysInProcess = inst.Courts.GetAverageDaysInProcess(kingdomId);
            model.PublicTrustInJustice = inst.Courts.PublicTrustInJustice;
            model.TotalCasesResolved = inst.Courts.TotalCasesResolved;
            model.TotalWrongfulConvictions = inst.Courts.TotalWrongfulConvictions;
            model.TotalAppealsHeard = inst.Courts.TotalAppealsHeard;
            model.CodifiedStatutesCount = inst.Legal.Statutes.Count;
            model.PropertyRightsSecurity = inst.Legal.GetPropertyRightsSecurity(kingdomId);
            model.ContractPredictability = inst.Legal.GetContractEnforcementPredictability(kingdomId);

            return model;
        }

        public IReadOnlyList<InstitutionRosterItem> ProjectInstitutions(SimulationWorld world, uint kingdomId)
        {
            _institutionBuffer.Clear();
            if (world?.StateInstitutions?.Institutions == null) return _institutionBuffer;

            var list = world.StateInstitutions.Institutions;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].KingdomId == kingdomId)
                {
                    _institutionBuffer.Add(new InstitutionRosterItem
                    {
                        InstitutionId = list[i].InstitutionId,
                        Name = list[i].Name,
                        Category = list[i].Category,
                        Maturity = list[i].Maturity,
                        BudgetAllocated = list[i].BudgetAllocatedDeben,
                        StaffHeadcount = list[i].StaffHeadcount,
                        OperationalEfficiency = list[i].OperationalEfficiency,
                        CorruptionRate = list[i].CorruptionRate
                    });
                }
            }
            return _institutionBuffer;
        }

        public IReadOnlyList<ProvincialAutonomyItem> ProjectProvinces(SimulationWorld world, uint kingdomId)
        {
            _provinceBuffer.Clear();
            if (world?.StateInstitutions?.Provincial?.Provinces == null) return _provinceBuffer;

            var list = world.StateInstitutions.Provincial.Provinces;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].KingdomId == kingdomId)
                {
                    _provinceBuffer.Add(new ProvincialAutonomyItem
                    {
                        ProvinceId = list[i].ProvinceId,
                        ProvinceName = list[i].ProvinceName,
                        AutonomyStatus = list[i].AutonomyStatus,
                        DistanceKm = list[i].DistanceToCapitalKm,
                        LatencyDays = list[i].CommunicationLatencyDays,
                        EliteCapture = list[i].LocalEliteCaptureIndex,
                        ComplianceRate = list[i].AdministrativeComplianceRate,
                        Rebelliousness = list[i].ProvincialRebelliousness
                    });
                }
            }
            return _provinceBuffer;
        }

        public IReadOnlyList<CivilServantRosterItem> ProjectOfficials(SimulationWorld world, uint kingdomId)
        {
            _personnelBuffer.Clear();
            if (world?.StateInstitutions?.Personnel?.Officials == null) return _personnelBuffer;

            var list = world.StateInstitutions.Personnel.Officials;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].KingdomId == kingdomId && !list[i].IsDismissed)
                {
                    _personnelBuffer.Add(new CivilServantRosterItem
                    {
                        OfficialId = list[i].OfficialId,
                        Name = list[i].Name,
                        Rank = list[i].Rank,
                        Competence = list[i].Competence,
                        Loyalty = list[i].Loyalty,
                        CorruptionTemptation = list[i].CorruptionTemptation,
                        SalaryDeben = list[i].SalaryDeben,
                        TenureYears = list[i].TenureYears
                    });
                }
            }
            return _personnelBuffer;
        }
    }
}
