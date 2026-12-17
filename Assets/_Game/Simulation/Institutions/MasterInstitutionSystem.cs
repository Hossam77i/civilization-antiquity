using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Institutions
{
    /// <summary>
    /// Master coordinator for Law, Justice, Administration, Institutions & State Capacity 2.0.
    /// Operates under strict simulation purity: 0 UnityEngine references, 0 heap allocations during steady-state ticks.
    /// </summary>
    public sealed class MasterInstitutionSystem
    {
        private readonly SimulationWorld _world;
        private readonly List<AdministrativeInstitutionRecord> _institutions = new(32);
        private uint _nextInstitutionId = 1;

        public IReadOnlyList<AdministrativeInstitutionRecord> Institutions => _institutions;

        public LegalSystem Legal { get; }
        public CourtAndJusticeSystem Courts { get; }
        public AdministrativePersonnelSystem Personnel { get; }
        public StateInformationAndCensusSystem Information { get; }
        public CommunicationAndLatencySystem Communication { get; }
        public ProvincialGovernanceSystem Provincial { get; }
        public TaxAdministrationSystem Tax { get; }
        public PublicServicesSystem Services { get; }
        public CorruptionAndOversightSystem Oversight { get; }
        public StateCapacity2Engine Engine { get; }

        public StateCapacity2Profile CurrentProfile;

        public MasterInstitutionSystem(SimulationWorld world)
        {
            _world = world;

            Legal = new LegalSystem();
            Courts = new CourtAndJusticeSystem();
            Personnel = new AdministrativePersonnelSystem();
            Information = new StateInformationAndCensusSystem();
            Communication = new CommunicationAndLatencySystem();
            Provincial = new ProvincialGovernanceSystem();
            Tax = new TaxAdministrationSystem();
            Services = new PublicServicesSystem();
            Oversight = new CorruptionAndOversightSystem();
            Engine = new StateCapacity2Engine();

            InitializeDefaultNearEastInstitutions();
        }

        public void ClearAll()
        {
            _institutions.Clear();
            _nextInstitutionId = 1;
            Legal.Clear();
            Courts.Clear();
            Personnel.Clear();
            Information.Clear();
            Communication.Clear();
            Provincial.Clear();
            Tax.Clear();
            Services.Clear();
            Oversight.Clear();
            CurrentProfile = default;
        }

        public AdministrativeInstitutionRecord RegisterInstitution(
            uint kingdomId,
            uint settlementId,
            string name,
            InstitutionCategory category,
            InstitutionalMaturity maturity,
            float budgetAllocated,
            float maintenanceCost,
            int staffHeadcount,
            float operationalEfficiency,
            float corruptionRate,
            float reachRadiusKm,
            float archiveIntegrity,
            int establishedYear)
        {
            var record = new AdministrativeInstitutionRecord(
                _nextInstitutionId++,
                kingdomId,
                settlementId,
                name,
                category,
                maturity,
                budgetAllocated,
                maintenanceCost,
                staffHeadcount,
                Math.Clamp(operationalEfficiency, 0.05f, 1.0f),
                Math.Clamp(corruptionRate, 0.0f, 1.0f),
                reachRadiusKm,
                Math.Clamp(archiveIntegrity, 0.05f, 1.0f),
                establishedYear);

            _institutions.Add(record);
            return record;
        }

        public void InitializeDefaultNearEastInstitutions()
        {
            ClearAll();

            // 1. Central Institutions for Kingdom 1 (Thebes / Upper Egypt)
            RegisterInstitution(1, 1, "Theban Royal Chancery of the Vizier", InstitutionCategory.CentralAdministration, InstitutionalMaturity.Mature, 15f, 5f, 40, 0.85f, 0.15f, 250f, 0.90f, 1450);
            RegisterInstitution(1, 1, "Karnak Hall of the Thirty Jurists", InstitutionCategory.JudicialCourt, InstitutionalMaturity.Mature, 10f, 4f, 30, 0.80f, 0.12f, 200f, 0.85f, 1450);
            RegisterInstitution(1, 1, "Granary Treasury of the Dual Crown", InstitutionCategory.FiscalTreasury, InstitutionalMaturity.Bureaucratized, 12f, 4f, 25, 0.82f, 0.18f, 300f, 0.92f, 1450);
            RegisterInstitution(1, 1, "Medjay Border & City Guard Bureau", InstitutionCategory.LawEnforcement, InstitutionalMaturity.Consolidating, 8f, 3f, 50, 0.78f, 0.10f, 150f, 0.70f, 1450);
            RegisterInstitution(1, 1, "House of Life & Royal Papyrus Archives", InstitutionCategory.StateArchive, InstitutionalMaturity.Mature, 6f, 2f, 15, 0.90f, 0.05f, 350f, 0.95f, 1450);

            // 2. Initial Codified Statutes (Ma'at Statutory & Customary)
            Legal.CodifyStatute(1, LegalDomain.PropertyRights, LegalTradition.CodifiedStatutory, "Royal Edict on Temple & Freehold Lands", 1.0f, 0.85f, 0.88f, 0.80f, 1450);
            Legal.CodifyStatute(1, LegalDomain.CommercialContracts, LegalTradition.CodifiedStatutory, "Scribal Seal & Witnessed Barter Code", 1.2f, 0.80f, 0.85f, 0.75f, 1450);
            Legal.CodifyStatute(1, LegalDomain.WaterAndLandRights, LegalTradition.CodifiedStatutory, "Nilotic Inundation Canal & Sluice Statutes", 1.5f, 0.90f, 0.92f, 0.85f, 1450);
            Legal.CodifyStatute(1, LegalDomain.CriminalJustice, LegalTradition.CodifiedStatutory, "Penal Code on Larceny, Smuggling & Tomb Defilement", 2.0f, 0.75f, 0.80f, 0.90f, 1450);
            Legal.CodifyStatute(1, LegalDomain.DebtAndCredit, LegalTradition.CustomaryCommon, "Customary Grain-Debt Restitution Restraints", 0.9f, 0.70f, 0.75f, 0.70f, 1450);
            Legal.CodifyStatute(1, LegalDomain.PublicOrderAndTreason, LegalTradition.AutocraticDecree, "Decree on Sedition & Insurrection", 2.5f, 0.85f, 0.95f, 0.95f, 1450);

            // 3. Initial Civil Servants
            Personnel.AppointOfficial(1, 1, "Rekhmire (Grand Vizier)", AdministrativeRank.GrandVizierMinister, InstitutionCategory.CentralAdministration, AppointmentMechanism.RoyalAppointment, 0.92f, 0.95f, 0.08f, 6.0f);
            Personnel.AppointOfficial(1, 1, "Amenhotep (Chief Assessor)", AdministrativeRank.AssessorOverseer, InstitutionCategory.FiscalTreasury, AppointmentMechanism.BureaucraticMeritExam, 0.85f, 0.88f, 0.12f, 3.5f);
            Personnel.AppointOfficial(1, 1, "Sennedjem (Chief Magistrate)", AdministrativeRank.MagistrateJudge, InstitutionCategory.JudicialCourt, AppointmentMechanism.RoyalAppointment, 0.88f, 0.90f, 0.10f, 4.0f);
            Personnel.AppointOfficial(1, 1, "Nakht (Royal Scribe of the Cadastre)", AdministrativeRank.ScribeClerk, InstitutionCategory.StateArchive, AppointmentMechanism.BureaucraticMeritExam, 0.80f, 0.85f, 0.06f, 2.0f);
            Personnel.AppointOfficial(1, 2, "Hapu (Governor of Lower Egypt)", AdministrativeRank.ProvincialGovernor, InstitutionCategory.RegionalGovernorship, AppointmentMechanism.RoyalAppointment, 0.78f, 0.82f, 0.20f, 5.0f);

            // 4. Initial Censuses (Thebes ~4,200, Memphis ~3,060)
            Information.ConductCensus(1, 1, 1450, 4200, 0.90f, 0.85f);
            Information.ConductCensus(1, 2, 1450, 3060, 0.75f, 0.78f);

            // 5. Provincial Nodes
            Provincial.RegisterProvince(1, 1, "Upper Thebaid Core", 1, ProvincialAutonomyStatus.DirectCrownRule, 0f, 1, 0.10f, 0.95f, 0.05f, 0.05f);
            Provincial.RegisterProvince(1, 2, "Memphite Delta March", 5, ProvincialAutonomyStatus.DevolvedPrefecture, 650f, 18, 0.35f, 0.78f, 0.18f, 0.25f);

            // 6. Public Services
            Services.RegisterService(1, 1, PublicServiceType.GranarySurplusReserve, 2.0f, 0.90f, 0.95f, 4200);
            Services.RegisterService(1, 1, PublicServiceType.IrrigationCanalMaintenance, 3.0f, 0.88f, 0.92f, 4200);
            Services.RegisterService(1, 1, PublicServiceType.MunicipalSanitation, 1.5f, 0.75f, 0.80f, 4200);
            Services.RegisterService(1, 2, PublicServiceType.IrrigationCanalMaintenance, 2.5f, 0.80f, 0.85f, 3060);

            // Initial profile evaluation
            CurrentProfile = Engine.EvaluateProfile(1, _institutions, Legal, Courts, Personnel, Information, Communication, Provincial, Tax, Services, Oversight, 1450);
        }

        // --- Multi-Cadence SimLOD Stepping Hooks ---

        public void StepDay()
        {
            // Daily fast checks (0 heap allocations)
        }

        public void StepWeekly()
        {
            // Weekly courier dispatches & hearing docket checks (0 heap allocations)
        }

        public void StepMonthly()
        {
            if (_world == null) return;

            int currentYear = 1450;
            if (_world?.Clock != null)
            {
                currentYear = _world.Clock.CurrentDate.Year;
            }

            // Step each kingdom's institutions
            uint playerKId = 1;

            float judicialIntegrity = 1.0f - Personnel.GetAverageCorruption(playerKId);
            float proceduralCapacity = 1.0f;
            Courts.StepMonthly(playerKId, judicialIntegrity, proceduralCapacity);

            Provincial.StepMonthly(playerKId, CurrentProfile.EnforcementCoercivePower, CurrentProfile.InstitutionalLegitimacyScore);

            Services.StepMonthly(playerKId, fundingRatio: 1.0f);

            Oversight.StepMonthly(playerKId, _institutions, Personnel);

            // Re-evaluate profile
            CurrentProfile = Engine.EvaluateProfile(playerKId, _institutions, Legal, Courts, Personnel, Information, Communication, Provincial, Tax, Services, Oversight, currentYear);
        }

        public void StepAnnual()
        {
            if (_world == null) return;

            uint playerKId = 1;
            Personnel.StepAnnual(playerKId, salariesFullyPaid: true);
            Information.StepAnnual(playerKId);

            int currentYear = 1450;
            if (_world?.Clock != null)
            {
                currentYear = _world.Clock.CurrentDate.Year;
            }

            CurrentProfile = Engine.EvaluateProfile(playerKId, _institutions, Legal, Courts, Personnel, Information, Communication, Provincial, Tax, Services, Oversight, currentYear);
        }
    }
}
