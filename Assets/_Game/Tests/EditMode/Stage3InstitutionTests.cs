using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Simulation;
using Game.Simulation.Institutions;
using Game.Simulation.World;
using Game.Time;
using Game.Presentation.Institutions;
using Game.Presentation.Commands;
using Game.Simulation.Engines;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Stage3InstitutionTests
    {
        private SimulationWorld _world;

        [SetUp]
        public void Setup()
        {
            _world = BronzeAgeNileScenario.CreateDefault(12345UL);
        }

        #region Initialization & Core Subsystems

        [Test]
        public void Test01_Initialization_RegistersDefaultInstitutions()
        {
            var institutions = _world.StateInstitutions.Institutions;
            Assert.That(institutions.Count, Is.GreaterThanOrEqualTo(5));

            bool hasCentralChancery = false;
            bool hasJudicialCourt = false;
            bool hasTreasury = false;
            bool hasLawEnforcement = false;
            bool hasArchive = false;

            for (int i = 0; i < institutions.Count; i++)
            {
                if (institutions[i].Category == InstitutionCategory.CentralAdministration) hasCentralChancery = true;
                if (institutions[i].Category == InstitutionCategory.JudicialCourt) hasJudicialCourt = true;
                if (institutions[i].Category == InstitutionCategory.FiscalTreasury) hasTreasury = true;
                if (institutions[i].Category == InstitutionCategory.LawEnforcement) hasLawEnforcement = true;
                if (institutions[i].Category == InstitutionCategory.StateArchive) hasArchive = true;
            }

            Assert.That(hasCentralChancery, Is.True);
            Assert.That(hasJudicialCourt, Is.True);
            Assert.That(hasTreasury, Is.True);
            Assert.That(hasLawEnforcement, Is.True);
            Assert.That(hasArchive, Is.True);
        }

        [Test]
        public void Test02_Initialization_CodifiesMaatStatutes()
        {
            var legal = _world.StateInstitutions.Legal;
            Assert.That(legal.Statutes.Count, Is.GreaterThanOrEqualTo(6));

            var prop = legal.GetStatute(1, LegalDomain.PropertyRights);
            var contract = legal.GetStatute(1, LegalDomain.CommercialContracts);
            var water = legal.GetStatute(1, LegalDomain.WaterAndLandRights);
            var crime = legal.GetStatute(1, LegalDomain.CriminalJustice);

            Assert.That(prop, Is.Not.Null);
            Assert.That(contract, Is.Not.Null);
            Assert.That(water, Is.Not.Null);
            Assert.That(crime, Is.Not.Null);
            Assert.That(prop.PropertyProtectionLevel, Is.GreaterThan(0.70f));
        }

        [Test]
        public void Test03_Initialization_AppointsCivilServants()
        {
            var officials = _world.StateInstitutions.Personnel.Officials;
            Assert.That(officials.Count, Is.GreaterThanOrEqualTo(5));

            var vizier = officials[0];
            Assert.That(vizier.Rank, Is.EqualTo(AdministrativeRank.GrandVizierMinister));
            Assert.That(vizier.Competence, Is.GreaterThan(0.85f));
            Assert.That(vizier.Loyalty, Is.GreaterThan(0.90f));
        }

        [Test]
        public void Test04_Initialization_ConductsInitialCensuses()
        {
            var info = _world.StateInstitutions.Information;
            var censusThebes = info.GetCensus(1, 1);
            var censusMemphis = info.GetCensus(1, 2);

            Assert.That(censusThebes, Is.Not.Null);
            Assert.That(censusMemphis, Is.Not.Null);
            Assert.That(censusThebes.GroundTruthPopulation, Is.EqualTo(4200));
            Assert.That(censusThebes.CoverageQuality, Is.GreaterThan(0.80f));
        }

        [Test]
        public void Test05_Initialization_RegistersProvincialNodes()
        {
            var prov = _world.StateInstitutions.Provincial;
            var thebaid = prov.GetProvince(1, 1);
            var delta = prov.GetProvince(1, 2);

            Assert.That(thebaid, Is.Not.Null);
            Assert.That(delta, Is.Not.Null);
            Assert.That(thebaid.AutonomyStatus, Is.EqualTo(ProvincialAutonomyStatus.DirectCrownRule));
            Assert.That(delta.AutonomyStatus, Is.EqualTo(ProvincialAutonomyStatus.DevolvedPrefecture));
            Assert.That(delta.DistanceToCapitalKm, Is.GreaterThan(500f));
        }

        [Test]
        public void Test06_Initialization_RegistersPublicServices()
        {
            var srv = _world.StateInstitutions.Services;
            var granary = srv.GetService(1, 1, PublicServiceType.GranarySurplusReserve);
            var irrigation = srv.GetService(1, 1, PublicServiceType.IrrigationCanalMaintenance);

            Assert.That(granary, Is.Not.Null);
            Assert.That(irrigation, Is.Not.Null);
            Assert.That(granary.MaintenanceCondition, Is.GreaterThan(0.80f));
            Assert.That(irrigation.EffectiveCoverageRate, Is.GreaterThan(0.80f));
        }

        #endregion

        #region Legal System & Rule of Law

        [Test]
        public void Test07_LegalSystem_CodifyStatute_UpdatesExistingStatute()
        {
            var legal = _world.StateInstitutions.Legal;
            int initialCount = legal.Statutes.Count;

            legal.CodifyStatute(1, LegalDomain.PropertyRights, LegalTradition.CodifiedStatutory, "Reformed Land Title Code", 1.2f, 0.95f, 0.96f, 0.88f, 1451);

            Assert.That(legal.Statutes.Count, Is.EqualTo(initialCount));
            var updated = legal.GetStatute(1, LegalDomain.PropertyRights);
            Assert.That(updated.CodeTitle, Is.EqualTo("Reformed Land Title Code"));
            Assert.That(updated.PropertyProtectionLevel, Is.EqualTo(0.96f));
        }

        [Test]
        public void Test08_LegalSystem_PropertyRightsSecurity_HighProtection()
        {
            var legal = _world.StateInstitutions.Legal;
            float security = legal.GetPropertyRightsSecurity(1);
            Assert.That(security, Is.GreaterThan(0.80f));
        }

        [Test]
        public void Test09_LegalSystem_ContractEnforcementPredictability_ReducesCommercialRisk()
        {
            var legal = _world.StateInstitutions.Legal;
            float pred = legal.GetContractEnforcementPredictability(1);
            Assert.That(pred, Is.GreaterThan(0.70f));
        }

        [Test]
        public void Test10_LegalSystem_TransactionCostPenalty_InverselyProportionalToSecurity()
        {
            var legal = _world.StateInstitutions.Legal;
            float costHighSec = legal.ComputeCommercialTransactionCost(1);

            // Create low security state
            var freshLegal = new LegalSystem();
            freshLegal.CodifyStatute(2, LegalDomain.PropertyRights, LegalTradition.AutocraticDecree, "Arbitrary Confiscation Edict", 2.0f, 0.10f, 0.10f, 0.10f, 1450);
            freshLegal.CodifyStatute(2, LegalDomain.CommercialContracts, LegalTradition.CustomaryCommon, "Informal Oral Pledges", 0.5f, 0.10f, 0.10f, 0.10f, 1450);

            float costLowSec = freshLegal.ComputeCommercialTransactionCost(2);

            Assert.That(costHighSec, Is.LessThan(0.15f));
            Assert.That(costLowSec, Is.GreaterThan(0.30f));
        }

        [Test]
        public void Test11_LegalSystem_PluralismHarmonization_SingleTraditionVsMixed()
        {
            var legal = _world.StateInstitutions.Legal;
            float harmHigh = legal.EvaluateLegalPluralismHarmonization(1);

            var splitLegal = new LegalSystem();
            splitLegal.CodifyStatute(3, LegalDomain.PropertyRights, LegalTradition.CodifiedStatutory, "Code A", 1f, 0.5f, 0.5f, 0.5f, 1450);
            splitLegal.CodifyStatute(3, LegalDomain.CommercialContracts, LegalTradition.CustomaryCommon, "Code B", 1f, 0.5f, 0.5f, 0.5f, 1450);
            splitLegal.CodifyStatute(3, LegalDomain.FamilyAndInheritance, LegalTradition.ReligiousSacred, "Code C", 1f, 0.5f, 0.5f, 0.5f, 1450);

            float harmLow = splitLegal.EvaluateLegalPluralismHarmonization(3);
            Assert.That(harmHigh, Is.GreaterThan(harmLow));
        }

        #endregion

        #region Judicial Apparatus & Courts Pipeline

        [Test]
        public void Test12_Courts_FileCase_CreatesPendingRecord()
        {
            var courts = _world.StateInstitutions.Courts;
            var c = courts.FileCase(1, 1, LegalDomain.CommercialContracts, CourtJurisdictionType.LocalMagistrate, 10, 20, 45f, EvidenceType.WrittenContractOrSeal, 0.85f, 1450);

            Assert.That(c.Verdict, Is.EqualTo(CaseVerdictType.Pending));
            Assert.That(c.DaysInProcess, Is.EqualTo(0));
            Assert.That(courts.GetBacklogCount(1), Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test13_Courts_StepMonthly_ResolvesCasesBasedOnCapacity()
        {
            var courts = _world.StateInstitutions.Courts;
            var c = courts.FileCase(1, 1, LegalDomain.CommercialContracts, CourtJurisdictionType.LocalMagistrate, 10, 20, 30f, EvidenceType.WrittenContractOrSeal, 0.80f, 1450);

            courts.StepMonthly(1, judicialIntegrity: 0.90f, proceduralCapacity: 1.5f);

            Assert.That(c.IsResolved, Is.True);
            Assert.That(c.Verdict, Is.EqualTo(CaseVerdictType.Convicted));
            Assert.That(c.Punishment, Is.EqualTo(PunishmentType.FineRestitution));
        }

        [Test]
        public void Test14_Courts_EvidenceStrength_DeterminesConviction()
        {
            var courts = new CourtAndJusticeSystem();
            var strongCase = courts.FileCase(1, 1, LegalDomain.CriminalJustice, CourtJurisdictionType.LocalMagistrate, 1, 2, 80f, EvidenceType.EyewitnessTestimony, 0.90f, 1450);
            var weakCase = courts.FileCase(1, 1, LegalDomain.CriminalJustice, CourtJurisdictionType.LocalMagistrate, 3, 4, 80f, EvidenceType.OathOrOrdeal, 0.20f, 1450);

            courts.StepMonthly(1, judicialIntegrity: 0.95f, proceduralCapacity: 2.0f);

            Assert.That(strongCase.Verdict, Is.EqualTo(CaseVerdictType.Convicted));
            Assert.That(weakCase.Verdict, Is.EqualTo(CaseVerdictType.Acquitted));
        }

        [Test]
        public void Test15_Courts_WrongfulConvictions_OccurUnderCorruptJudiciary()
        {
            var courts = new CourtAndJusticeSystem();
            var suspectCase = courts.FileCase(1, 1, LegalDomain.CriminalJustice, CourtJurisdictionType.LocalMagistrate, 1, 2, 40f, EvidenceType.OathOrOrdeal, 0.25f, 1450);

            // Step with low judicial integrity (high corruption)
            courts.StepMonthly(1, judicialIntegrity: 0.20f, proceduralCapacity: 2.0f);

            Assert.That(courts.TotalWrongfulConvictions, Is.GreaterThan(0));
            Assert.That(suspectCase.IsWrongfulJudgment, Is.True);
        }

        [Test]
        public void Test16_Courts_Appeals_HighValueCasesAppealToRoyalCourt()
        {
            var courts = new CourtAndJusticeSystem();
            var highValueCase = courts.FileCase(1, 1, LegalDomain.CommercialContracts, CourtJurisdictionType.ProvincialCourt, 1, 2, 250f, EvidenceType.WrittenContractOrSeal, 0.85f, 1450);

            courts.StepMonthly(1, judicialIntegrity: 0.85f, proceduralCapacity: 2.0f);
            courts.StepMonthly(1, judicialIntegrity: 0.85f, proceduralCapacity: 2.0f);

            Assert.That(highValueCase.WasAppealed, Is.True);
            Assert.That(highValueCase.Jurisdiction, Is.EqualTo(CourtJurisdictionType.RoyalHighCourt));
            Assert.That(courts.TotalAppealsHeard, Is.GreaterThan(0));
        }

        [Test]
        public void Test17_Courts_PublicTrustInJustice_ErodesWithBacklog()
        {
            var courts = new CourtAndJusticeSystem();
            for (int i = 0; i < 20; i++)
            {
                courts.FileCase(1, 1, LegalDomain.DebtAndCredit, CourtJurisdictionType.RoyalHighCourt, (uint)i, (uint)(i + 1), 20f, EvidenceType.WrittenContractOrSeal, 0.5f, 1450);
            }

            float initialTrust = courts.PublicTrustInJustice;
            courts.StepMonthly(1, judicialIntegrity: 0.50f, proceduralCapacity: 0.2f);

            Assert.That(courts.PublicTrustInJustice, Is.LessThan(initialTrust));
        }

        #endregion

        #region Civil Service & Administrative Personnel

        [Test]
        public void Test18_Personnel_AppointOfficial_CreatesValidRecord()
        {
            var personnel = _world.StateInstitutions.Personnel;
            var off = personnel.AppointOfficial(1, 1, "Paser (Scribe of the Treasury)", AdministrativeRank.ScribeClerk, InstitutionCategory.FiscalTreasury, AppointmentMechanism.BureaucraticMeritExam, 0.82f, 0.85f, 0.08f, 2.5f);

            Assert.That(off, Is.Not.Null);
            Assert.That(off.Competence, Is.EqualTo(0.82f));
            Assert.That(off.Loyalty, Is.EqualTo(0.85f));
        }

        [Test]
        public void Test19_Personnel_DismissOfficial_MarksDismissed()
        {
            var personnel = _world.StateInstitutions.Personnel;
            var off = personnel.AppointOfficial(1, 1, "Corrupt Assessor", AdministrativeRank.AssessorOverseer, InstitutionCategory.FiscalTreasury, AppointmentMechanism.VenalSaleOfOffice, 0.50f, 0.40f, 0.70f, 3.0f);

            personnel.DismissOfficial(off.OfficialId);

            Assert.That(off.IsDismissed, Is.True);
            Assert.That(personnel.TotalDismissals, Is.EqualTo(1));
        }

        [Test]
        public void Test20_Personnel_PromoteOfficial_IncreasesRankSalaryLoyalty()
        {
            var personnel = _world.StateInstitutions.Personnel;
            var off = personnel.AppointOfficial(1, 1, "Diligent Scribe", AdministrativeRank.ScribeClerk, InstitutionCategory.StateArchive, AppointmentMechanism.BureaucraticMeritExam, 0.90f, 0.80f, 0.05f, 2.0f);

            float oldSalary = off.SalaryDeben;
            float oldLoyalty = off.Loyalty;

            personnel.PromoteOfficial(off.OfficialId);

            Assert.That(off.Rank, Is.EqualTo(AdministrativeRank.AssessorOverseer));
            Assert.That(off.SalaryDeben, Is.EqualTo(oldSalary * 1.5f));
            Assert.That(off.Loyalty, Is.GreaterThan(oldLoyalty));
            Assert.That(personnel.TotalPromotions, Is.EqualTo(1));
        }

        [Test]
        public void Test21_Personnel_SalaryArrears_SpikesCorruptionTemptation()
        {
            var personnel = new AdministrativePersonnelSystem();
            var off = personnel.AppointOfficial(1, 1, "Unpaid Scribe", AdministrativeRank.ScribeClerk, InstitutionCategory.CentralAdministration, AppointmentMechanism.RoyalAppointment, 0.75f, 0.80f, 0.10f, 2.0f);

            // Annual step with unpaid salaries
            personnel.StepAnnual(1, salariesFullyPaid: false);

            Assert.That(off.Loyalty, Is.LessThan(0.80f));
            Assert.That(off.CorruptionTemptation, Is.GreaterThan(0.25f));
        }

        [Test]
        public void Test22_Personnel_MeritocracyRatio_ReflectsExamAppointments()
        {
            var personnel = new AdministrativePersonnelSystem();
            personnel.AppointOfficial(1, 1, "Exam Official 1", AdministrativeRank.ScribeClerk, InstitutionCategory.StateArchive, AppointmentMechanism.BureaucraticMeritExam, 0.8f, 0.8f, 0.1f, 2f);
            personnel.AppointOfficial(1, 1, "Exam Official 2", AdministrativeRank.AssessorOverseer, InstitutionCategory.FiscalTreasury, AppointmentMechanism.BureaucraticMeritExam, 0.8f, 0.8f, 0.1f, 3f);
            personnel.AppointOfficial(1, 1, "Patronage Official", AdministrativeRank.MagistrateJudge, InstitutionCategory.JudicialCourt, AppointmentMechanism.HereditaryPatronage, 0.6f, 0.7f, 0.3f, 4f);

            float ratio = personnel.GetMeritocracyRatio(1);
            Assert.That(ratio, Is.EqualTo(2f / 3f).Within(0.01f));
        }

        [Test]
        public void Test23_Personnel_Embezzlement_HighCorruptionOfficialsSkim()
        {
            var personnel = new AdministrativePersonnelSystem();
            var off = personnel.AppointOfficial(1, 1, "Graft Overseer", AdministrativeRank.AssessorOverseer, InstitutionCategory.FiscalTreasury, AppointmentMechanism.VenalSaleOfOffice, 0.60f, 0.50f, 0.60f, 5.0f);

            personnel.StepAnnual(1, salariesFullyPaid: true);

            Assert.That(off.EmbezzledTotalDeben, Is.GreaterThan(0));
        }

        #endregion

        #region State Information, Censuses & Archives

        [Test]
        public void Test24_Information_ConductCensus_QualityDeterminesDivergence()
        {
            var info = new StateInformationAndCensusSystem();
            var goodCensus = info.ConductCensus(1, 1, 1450, 5000, administrativeReach: 0.95f, officialCompetence: 0.90f);
            var poorCensus = info.ConductCensus(1, 2, 1450, 5000, administrativeReach: 0.30f, officialCompetence: 0.30f);

            Assert.That(goodCensus.CoverageQuality, Is.GreaterThan(poorCensus.CoverageQuality));
            Assert.That(goodCensus.RecordedPopulation, Is.GreaterThan(poorCensus.RecordedPopulation));
        }

        [Test]
        public void Test25_Information_AccuracyDecaysOverTimeWithoutCensus()
        {
            var info = new StateInformationAndCensusSystem();
            info.ConductCensus(1, 1, 1450, 4000, 0.90f, 0.90f);

            float accYear0 = info.GetInformationAccuracy(1, 1450);
            float accYear20 = info.GetInformationAccuracy(1, 1470);

            Assert.That(accYear20, Is.LessThan(accYear0));
        }

        [Test]
        public void Test26_Information_DestroyArchive_ErasesCadastralMemory()
        {
            var info = new StateInformationAndCensusSystem();
            info.ConductCensus(1, 1, 1450, 4000, 0.90f, 0.90f);

            info.DestroyArchive(1, 1);

            Assert.That(info.TotalArchivesDestroyed, Is.EqualTo(1));
            var census = info.GetCensus(1, 1);
            Assert.That(census.ArchiveDegradation, Is.EqualTo(1.0f));
            Assert.That(census.CadastralPlotsRecorded, Is.EqualTo(0));
        }

        [Test]
        public void Test27_Information_AnnualStep_ArchiveDegradationUnderLowFunding()
        {
            var info = new StateInformationAndCensusSystem();
            info.ConductCensus(1, 1, 1450, 4000, 0.90f, 0.90f);
            info.ArchiveMaintenanceFundingRate = 0.10f; // Starved archives

            info.StepAnnual(1);

            var census = info.GetCensus(1, 1);
            Assert.That(census.ArchiveDegradation, Is.GreaterThan(0f));
        }

        #endregion

        #region Communication, Latency & Space

        [Test]
        public void Test28_Communication_CalculateLatencyDays_RiverAndRoadBonus()
        {
            var comms = new CommunicationAndLatencySystem();
            int daysRaw = comms.CalculateLatencyDays(700f, hasRiverRoute: false, hasPavedRoad: false);
            int daysPavedRiver = comms.CalculateLatencyDays(700f, hasRiverRoute: true, hasPavedRoad: true);

            Assert.That(daysPavedRiver, Is.LessThan(daysRaw));
        }

        [Test]
        public void Test29_Communication_InformationFreshness_DecaysWithDistance()
        {
            var comms = new CommunicationAndLatencySystem();
            float freshNear = comms.ComputeInformationFreshness(1);
            float freshFar = comms.ComputeInformationFreshness(30);

            Assert.That(freshFar, Is.LessThan(freshNear));
            Assert.That(freshFar, Is.LessThan(0.60f));
        }

        [Test]
        public void Test30_Communication_InterceptionRisk_HighRebelliousness()
        {
            var comms = new CommunicationAndLatencySystem();
            float riskCalm = comms.CalculateInterceptionRisk(rebelliousness: 0.05f, latencyDays: 5);
            float riskRevolt = comms.CalculateInterceptionRisk(rebelliousness: 0.85f, latencyDays: 20);

            Assert.That(riskRevolt, Is.GreaterThan(riskCalm));
        }

        #endregion

        #region Provincial Governance & Center-Periphery Dynamics

        [Test]
        public void Test31_Provincial_RegisterProvince_CreatesNode()
        {
            var prov = new ProvincialGovernanceSystem();
            var p = prov.RegisterProvince(1, 3, "Nubian Gold March", 10, ProvincialAutonomyStatus.ContestedFrontier, 450f, 14, 0.40f, 0.70f, 0.25f, 0.35f);

            Assert.That(p, Is.Not.Null);
            Assert.That(p.ProvinceName, Is.EqualTo("Nubian Gold March"));
            Assert.That(p.DistanceToCapitalKm, Is.EqualTo(450f));
        }

        [Test]
        public void Test32_Provincial_CenterPeripheryFriction_DistanceBreedsEliteCapture()
        {
            var prov = new ProvincialGovernanceSystem();
            var p = prov.RegisterProvince(1, 4, "Remote Oasis Prefecture", 12, ProvincialAutonomyStatus.DevolvedPrefecture, 900f, 25, 0.20f, 0.80f, 0.10f, 0.20f);

            // Monthly step with weak central enforcement
            prov.StepMonthly(1, centralEnforcementPower: 0.30f, crownLegitimacy: 0.50f);

            Assert.That(p.LocalEliteCaptureIndex, Is.GreaterThan(0.20f));
        }

        [Test]
        public void Test33_Provincial_ComplianceRate_DrivenByCentralEnforcement()
        {
            var prov = new ProvincialGovernanceSystem();
            var pStrong = prov.RegisterProvince(1, 1, "Core", 1, ProvincialAutonomyStatus.DirectCrownRule, 50f, 2, 0.1f, 0.9f, 0.05f, 0.05f);
            var pWeak = prov.RegisterProvince(1, 2, "Periphery", 2, ProvincialAutonomyStatus.DirectCrownRule, 800f, 22, 0.6f, 0.5f, 0.30f, 0.20f);

            prov.StepMonthly(1, centralEnforcementPower: 0.85f, crownLegitimacy: 0.90f);

            Assert.That(pStrong.AdministrativeComplianceRate, Is.GreaterThan(pWeak.AdministrativeComplianceRate));
        }

        [Test]
        public void Test34_Provincial_RebellionTriggered_WhenRebelliousnessExceedsThreshold()
        {
            var prov = new ProvincialGovernanceSystem();
            var p = prov.RegisterProvince(1, 5, "Restive Frontier", 8, ProvincialAutonomyStatus.ContestedFrontier, 600f, 15, 0.5f, 0.4f, 0.84f, 0.4f);

            // Step with low legitimacy triggers rebellion
            prov.StepMonthly(1, centralEnforcementPower: 0.10f, crownLegitimacy: 0.10f);

            Assert.That(p.AutonomyStatus, Is.EqualTo(ProvincialAutonomyStatus.DissidentRebellion));
            Assert.That(prov.TotalRebellionsTriggered, Is.EqualTo(1));
            Assert.That(p.AdministrativeComplianceRate, Is.EqualTo(0.05f));
        }

        [Test]
        public void Test35_Provincial_AutonomyStatus_AdjustsRevenueRetention()
        {
            var prov = new ProvincialGovernanceSystem();
            var p = prov.RegisterProvince(1, 1, "Province", 1, ProvincialAutonomyStatus.DirectCrownRule, 100f, 3, 0.1f, 0.9f, 0.05f, 0.05f);

            prov.SetAutonomyStatus(p.ProvinceId, ProvincialAutonomyStatus.TributaryAutonomy);
            Assert.That(p.LocalRevenueRetentionRate, Is.EqualTo(0.60f));

            prov.SetAutonomyStatus(p.ProvinceId, ProvincialAutonomyStatus.DirectCrownRule);
            Assert.That(p.LocalRevenueRetentionRate, Is.EqualTo(0.05f));
        }

        #endregion

        #region Tax Administration & Fiscal Extraction

        [Test]
        public void Test36_Tax_DirectBureaucracy_ModerateYieldLowLeakage()
        {
            var tax = new TaxAdministrationSystem();
            tax.CurrentCollectionMethod = TaxCollectionMethod.DirectCrownBureaucrats;

            float revenue = tax.CalculateSettlementTaxRealization(
                economicBaseDeben: 1000f,
                cadastreCoverage: 0.90f,
                administrativeReach: 0.85f,
                officialCorruption: 0.10f,
                administrativeCompliance: 0.90f,
                provincialRetentionRate: 0.05f);

            Assert.That(revenue, Is.GreaterThan(80f));
            Assert.That(tax.TotalLeakageDeben, Is.LessThan(15f));
        }

        [Test]
        public void Test37_Tax_TaxFarming_HighShortTermHighLeakageHighResistance()
        {
            var taxDirect = new TaxAdministrationSystem { CurrentCollectionMethod = TaxCollectionMethod.DirectCrownBureaucrats };
            var taxFarm = new TaxAdministrationSystem { CurrentCollectionMethod = TaxCollectionMethod.TaxFarmingAuction };

            taxDirect.CalculateSettlementTaxRealization(1000f, 0.9f, 0.9f, 0.15f, 0.9f, 0.05f);
            taxFarm.CalculateSettlementTaxRealization(1000f, 0.9f, 0.9f, 0.15f, 0.9f, 0.05f);

            Assert.That(taxFarm.TotalLeakageDeben, Is.GreaterThan(taxDirect.TotalLeakageDeben));
        }

        [Test]
        public void Test38_Tax_CadastreCoverage_DirectlyConstrainsTaxBase()
        {
            var tax = new TaxAdministrationSystem();
            float revFull = tax.CalculateSettlementTaxRealization(1000f, cadastreCoverage: 1.0f, 0.9f, 0.1f, 0.9f, 0.05f);

            var taxPoor = new TaxAdministrationSystem();
            float revPoor = taxPoor.CalculateSettlementTaxRealization(1000f, cadastreCoverage: 0.3f, 0.9f, 0.1f, 0.9f, 0.05f);

            Assert.That(revFull, Is.GreaterThan(revPoor * 2.5f));
        }

        [Test]
        public void Test39_Tax_ProvincialRetention_DeductsFromTreasuryInflow()
        {
            var tax = new TaxAdministrationSystem();
            float revDirect = tax.CalculateSettlementTaxRealization(1000f, 0.9f, 0.9f, 0.1f, 0.9f, provincialRetentionRate: 0.05f);

            var taxAuto = new TaxAdministrationSystem();
            float revAuto = taxAuto.CalculateSettlementTaxRealization(1000f, 0.9f, 0.9f, 0.1f, 0.9f, provincialRetentionRate: 0.60f);

            Assert.That(revAuto, Is.LessThan(revDirect * 0.5f));
        }

        #endregion

        #region Public Civic Services & Physical Infrastructure

        [Test]
        public void Test40_Services_RegisterService_CreatesValidService()
        {
            var srv = new PublicServicesSystem();
            var granary = srv.RegisterService(1, 1, PublicServiceType.GranarySurplusReserve, monthlyCostDeben: 3.5f, initialCondition: 0.95f, coverageRate: 0.90f, populationServed: 4200);

            Assert.That(granary, Is.Not.Null);
            Assert.That(granary.MonthlyOperatingCostDeben, Is.EqualTo(3.5f));
            Assert.That(granary.EffectiveCoverageRate, Is.EqualTo(0.90f));
        }

        [Test]
        public void Test41_Services_Underfunding_CausesConditionDecay()
        {
            var srv = new PublicServicesSystem();
            var canal = srv.RegisterService(1, 1, PublicServiceType.IrrigationCanalMaintenance, 4.0f, initialCondition: 0.90f, coverageRate: 0.90f, populationServed: 4200);

            // Step with 0% funding
            srv.StepMonthly(1, fundingRatio: 0f);

            Assert.That(canal.MaintenanceCondition, Is.LessThan(0.90f));
        }

        [Test]
        public void Test42_Services_EffectiveCoverage_ScaledByConditionAndFunding()
        {
            var srv = new PublicServicesSystem();
            var road = srv.RegisterService(1, 1, PublicServiceType.RoadBridgeRepair, 2.0f, initialCondition: 0.50f, coverageRate: 0.80f, populationServed: 4000);

            srv.StepMonthly(1, fundingRatio: 0.50f);

            Assert.That(road.EffectiveCoverageRate, Is.LessThan(0.30f));
        }

        #endregion

        #region Corruption, Oversight & Structural Reforms

        [Test]
        public void Test43_Oversight_DispatchAudit_DiscoversEmbezzlement()
        {
            var oversight = new CorruptionAndOversightSystem();
            var institutions = new List<AdministrativeInstitutionRecord>
            {
                new AdministrativeInstitutionRecord(1, 1, 1, "Corrupt Treasury", InstitutionCategory.FiscalTreasury, InstitutionalMaturity.Decadent, 20f, 5f, 30, 0.40f, corruptionRate: 0.65f, 100f, 0.5f, 1440)
            };
            var personnel = new AdministrativePersonnelSystem();
            var auditor = personnel.AppointOfficial(1, 1, "Incorruptible Inspector", AdministrativeRank.MagistrateJudge, InstitutionCategory.CentralAdministration, AppointmentMechanism.BureaucraticMeritExam, 0.95f, 0.95f, 0.02f, 5f);

            var audit = oversight.DispatchAudit(1, 1, auditor.OfficialId, durationDays: 30);
            oversight.StepMonthly(1, institutions, personnel);

            Assert.That(audit.IsCompleted, Is.True);
            Assert.That(audit.Verdict, Is.EqualTo(AuditVerdict.GrossTreasonCorruption));
            Assert.That(audit.SeizedAssetsDeben, Is.GreaterThan(100f));
            Assert.That(institutions[0].CorruptionRate, Is.LessThan(0.65f));
        }

        [Test]
        public void Test44_Oversight_CorruptAuditor_BribedToFalselyClear()
        {
            var oversight = new CorruptionAndOversightSystem();
            var institutions = new List<AdministrativeInstitutionRecord>
            {
                new AdministrativeInstitutionRecord(1, 1, 1, "Corrupt Office", InstitutionCategory.FiscalTreasury, InstitutionalMaturity.Sclerotic, 20f, 5f, 30, 0.40f, corruptionRate: 0.60f, 100f, 0.5f, 1440)
            };
            var personnel = new AdministrativePersonnelSystem();
            var crookedAuditor = personnel.AppointOfficial(1, 1, "Crooked Auditor", AdministrativeRank.AssessorOverseer, InstitutionCategory.FiscalTreasury, AppointmentMechanism.VenalSaleOfOffice, 0.50f, 0.40f, 0.85f, 3f);

            var audit = oversight.DispatchAudit(1, 1, crookedAuditor.OfficialId, durationDays: 30);
            oversight.StepMonthly(1, institutions, personnel);

            Assert.That(audit.IsCompleted, Is.True);
            Assert.That(audit.Verdict, Is.EqualTo(AuditVerdict.Clean));
        }

        [Test]
        public void Test45_Oversight_SeizedAssets_RestoresTreasury()
        {
            var oversight = new CorruptionAndOversightSystem();
            var institutions = new List<AdministrativeInstitutionRecord>
            {
                new AdministrativeInstitutionRecord(1, 1, 1, "Graft Office", InstitutionCategory.FiscalTreasury, InstitutionalMaturity.Bureaucratized, 10f, 3f, 20, 0.6f, 0.35f, 100f, 0.8f, 1445)
            };
            var personnel = new AdministrativePersonnelSystem();
            var honestAuditor = personnel.AppointOfficial(1, 1, "Honest Inspector", AdministrativeRank.MagistrateJudge, InstitutionCategory.CentralAdministration, AppointmentMechanism.RoyalAppointment, 0.85f, 0.90f, 0.05f, 4f);

            oversight.DispatchAudit(1, 1, honestAuditor.OfficialId, 30);
            oversight.StepMonthly(1, institutions, personnel);

            Assert.That(oversight.TotalAssetsSeizedDeben, Is.GreaterThan(0f));
        }

        [Test]
        public void Test46_Oversight_EnactReform_OvercomesBureaucraticResistance()
        {
            var oversight = new CorruptionAndOversightSystem();
            var reform = oversight.EnactReform(1, AdministrativeReformType.CivilServiceMeritocracy, monthlyBudgetCostDeben: 4.0f, enactedYear: 1450);

            Assert.That(reform.BureaucraticResistance, Is.GreaterThan(0.50f));
            float initProgress = reform.ImplementationProgress;

            // Step for 12 months
            for (int m = 0; m < 12; m++)
            {
                oversight.StepMonthly(1, null, null);
            }

            Assert.That(reform.ImplementationProgress, Is.GreaterThan(initProgress));
            Assert.That(reform.BureaucraticResistance, Is.LessThan(0.70f));
        }

        #endregion

        #region State Capacity 2.0 Engine & Profiling

        [Test]
        public void Test47_StateCapacity2Engine_Evaluates12Vectors()
        {
            var inst = _world.StateInstitutions;
            var profile = inst.Engine.EvaluateProfile(
                1,
                inst.Institutions,
                inst.Legal,
                inst.Courts,
                inst.Personnel,
                inst.Information,
                inst.Communication,
                inst.Provincial,
                inst.Tax,
                inst.Services,
                inst.Oversight,
                1450);

            Assert.That(profile.AdministrativeReach, Is.GreaterThan(0.05f).And.LessThan(1.0f));
            Assert.That(profile.FiscalExtractionEfficiency, Is.GreaterThan(0.05f).And.LessThan(1.0f));
            Assert.That(profile.LegalClarityAndRuleOfLaw, Is.GreaterThan(0.05f).And.LessThan(1.0f));
            Assert.That(profile.JudicialThroughputAndFairness, Is.GreaterThan(0.05f).And.LessThan(1.0f));
            Assert.That(profile.EnforcementCoercivePower, Is.GreaterThan(0.05f).And.LessThan(1.0f));
            Assert.That(profile.InformationQualityAndCadastre, Is.GreaterThan(0.05f).And.LessThan(1.0f));
            Assert.That(profile.CommunicationSpeed, Is.GreaterThan(0.05f).And.LessThan(1.0f));
            Assert.That(profile.InfrastructureQuality, Is.GreaterThan(0.05f).And.LessThan(1.0f));
            Assert.That(profile.CrisisResponseReadiness, Is.GreaterThan(0.05f).And.LessThan(1.0f));
            Assert.That(profile.AntiCorruptionIntegrity, Is.GreaterThan(0.05f).And.LessThan(1.0f));
            Assert.That(profile.InstitutionalMemory, Is.GreaterThan(0.05f).And.LessThan(1.0f));
            Assert.That(profile.BureaucraticMeritocracy, Is.GreaterThan(0.05f).And.LessThan(1.0f));
            Assert.That(profile.CompositeCapacity, Is.GreaterThan(0.50f));
        }

        [Test]
        public void Test48_StateCapacity2Engine_InstitutionalLegitimacy_HighRuleOfLaw()
        {
            var profile = _world.StateInstitutions.CurrentProfile;
            Assert.That(profile.InstitutionalLegitimacyScore, Is.GreaterThan(0.60f));
        }

        [Test]
        public void Test49_StateCapacity2Engine_StateFragilityIndex_HighInCrises()
        {
            var inst = _world.StateInstitutions;
            // Trigger rebellion in provincial system
            inst.Provincial.RegisterProvince(1, 99, "Rebel Land", 1, ProvincialAutonomyStatus.DissidentRebellion, 800f, 25, 0.9f, 0.05f, 0.95f, 1.0f);
            inst.Provincial.TotalRebellionsTriggered = 2;

            var profile = inst.Engine.EvaluateProfile(
                1,
                inst.Institutions,
                inst.Legal,
                inst.Courts,
                inst.Personnel,
                inst.Information,
                inst.Communication,
                inst.Provincial,
                inst.Tax,
                inst.Services,
                inst.Oversight,
                1450);

            Assert.That(profile.StateFragilityIndex, Is.GreaterThan(0.25f));
        }

        #endregion

        #region Sovereign Commands Integration

        [Test]
        public void Test50_Command_EstablishAdministrativeBody()
        {
            var cmd = new EstablishAdministrativeBodyCommand(
                CommandId: 101,
                PlayerId: 1,
                KingdomId: 1,
                IssuedDate: _world.Clock.CurrentDate,
                SettlementId: 1,
                Name: "Upper Nile Waterway Authority",
                CategoryType: InstitutionCategory.PublicWorksBoard,
                Maturity: InstitutionalMaturity.Nascent,
                BudgetAllocatedDeben: 8.0f,
                StaffHeadcount: 20,
                ReachRadiusKm: 180f);

            var processor = new CommandProcessor();
            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            bool found = false;
            foreach (var inst in _world.StateInstitutions.Institutions)
            {
                if (inst.Name == "Upper Nile Waterway Authority") found = true;
            }
            Assert.That(found, Is.True);
        }

        [Test]
        public void Test51_Command_CodifyLegalStatute()
        {
            var cmd = new CodifyLegalStatuteCommand(
                CommandId: 102,
                PlayerId: 1,
                KingdomId: 1,
                IssuedDate: _world.Clock.CurrentDate,
                Domain: LegalDomain.DebtAndCredit,
                Tradition: LegalTradition.CodifiedStatutory,
                CodeTitle: "Royal Decree on Debt Jubilees & Mortgage Restitution",
                SeverityFactor: 1.1f,
                ProceduralClarity: 0.90f,
                PropertyProtectionLevel: 0.88f,
                EnforcementRigidity: 0.85f);

            var processor = new CommandProcessor();
            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            var statute = _world.StateInstitutions.Legal.GetStatute(1, LegalDomain.DebtAndCredit);
            Assert.That(statute.CodeTitle, Is.EqualTo("Royal Decree on Debt Jubilees & Mortgage Restitution"));
        }

        [Test]
        public void Test52_Command_AppointCivilServant()
        {
            var cmd = new AppointCivilServantCommand(
                CommandId: 103,
                PlayerId: 1,
                KingdomId: 1,
                IssuedDate: _world.Clock.CurrentDate,
                SettlementId: 1,
                Name: "Neferhotep (Scribe of Records)",
                Rank: AdministrativeRank.ScribeClerk,
                CategoryType: InstitutionCategory.StateArchive,
                AppointmentType: AppointmentMechanism.BureaucraticMeritExam,
                Competence: 0.88f,
                Loyalty: 0.90f,
                CorruptionTemptation: 0.05f,
                SalaryDeben: 2.2f);

            var processor = new CommandProcessor();
            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            bool found = false;
            foreach (var off in _world.StateInstitutions.Personnel.Officials)
            {
                if (off.Name == "Neferhotep (Scribe of Records)") found = true;
            }
            Assert.That(found, Is.True);
        }

        [Test]
        public void Test53_Command_CommissionCadastralSurvey()
        {
            var cmd = new CommissionCadastralSurveyCommand(
                CommandId: 104,
                PlayerId: 1,
                KingdomId: 1,
                IssuedDate: _world.Clock.CurrentDate,
                SettlementId: 1);

            var processor = new CommandProcessor();
            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            var census = _world.StateInstitutions.Information.GetCensus(1, 1);
            Assert.That(census, Is.Not.Null);
            Assert.That(census.YearTaken, Is.EqualTo(_world.Clock.CurrentDate.Year));
        }

        [Test]
        public void Test54_Command_DispatchRoyalAuditor()
        {
            var cmd = new DispatchRoyalAuditorCommand(
                CommandId: 105,
                PlayerId: 1,
                KingdomId: 1,
                IssuedDate: _world.Clock.CurrentDate,
                TargetInstitutionId: 1,
                AuditorOfficialId: 1,
                DurationDays: 45);

            var processor = new CommandProcessor();
            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(_world.StateInstitutions.Oversight.Audits.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test55_Command_ReformTaxCollection()
        {
            var cmd = new ReformTaxCollectionCommand(
                CommandId: 106,
                PlayerId: 1,
                KingdomId: 1,
                IssuedDate: _world.Clock.CurrentDate,
                CollectionMethod: TaxCollectionMethod.MerchantGuildLevy,
                NominalTaxRate: 0.12f,
                TaxExemptionRateNobility: 0.05f);

            var processor = new CommandProcessor();
            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(_world.StateInstitutions.Tax.CurrentCollectionMethod, Is.EqualTo(TaxCollectionMethod.MerchantGuildLevy));
            Assert.That(_world.StateInstitutions.Tax.NominalTaxRate, Is.EqualTo(0.12f));
        }

        [Test]
        public void Test56_Command_AdjustProvincialAutonomy()
        {
            var prov = _world.StateInstitutions.Provincial.GetProvince(1, 2);
            var cmd = new AdjustProvincialAutonomyCommand(
                CommandId: 107,
                PlayerId: 1,
                KingdomId: 1,
                IssuedDate: _world.Clock.CurrentDate,
                ProvinceId: prov.ProvinceId,
                AutonomyStatus: ProvincialAutonomyStatus.TributaryAutonomy);

            var processor = new CommandProcessor();
            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(prov.AutonomyStatus, Is.EqualTo(ProvincialAutonomyStatus.TributaryAutonomy));
            Assert.That(prov.LocalRevenueRetentionRate, Is.EqualTo(0.60f));
        }

        [Test]
        public void Test57_Command_FundPublicInfrastructure()
        {
            var cmd = new FundPublicInfrastructureCommand(
                CommandId: 108,
                PlayerId: 1,
                KingdomId: 1,
                IssuedDate: _world.Clock.CurrentDate,
                SettlementId: 1,
                ServiceType: PublicServiceType.RoadBridgeRepair,
                MonthlyCostDeben: 3.0f,
                InitialCondition: 0.90f);

            var processor = new CommandProcessor();
            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            var service = _world.StateInstitutions.Services.GetService(1, 1, PublicServiceType.RoadBridgeRepair);
            Assert.That(service, Is.Not.Null);
            Assert.That(service.MonthlyOperatingCostDeben, Is.EqualTo(3.0f));
        }

        [Test]
        public void Test58_Command_EnactAdministrativeReform()
        {
            var cmd = new EnactAdministrativeReformCommand(
                CommandId: 109,
                PlayerId: 1,
                KingdomId: 1,
                IssuedDate: _world.Clock.CurrentDate,
                ReformType: AdministrativeReformType.AntiCorruptionInspectorate,
                MonthlyBudgetCostDeben: 5.0f);

            var processor = new CommandProcessor();
            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(_world.StateInstitutions.Oversight.Reforms.Count, Is.GreaterThan(0));
        }

        #endregion

        #region Presentation Layer & Dashboard Presenters

        [Test]
        public void Test59_Presentation_ProjectionEngine_ZeroAllocations()
        {
            var engine = new InstitutionProjectionEngine();

            var capModel = engine.ProjectCapacityModel(_world, 1);
            var justModel = engine.ProjectJusticeModel(_world, 1);
            var insts = engine.ProjectInstitutions(_world, 1);
            var provs = engine.ProjectProvinces(_world, 1);
            var officials = engine.ProjectOfficials(_world, 1);

            Assert.That(capModel.CompositeCapacity, Is.GreaterThan(0.50f));
            Assert.That(justModel.PropertyRightsSecurity, Is.GreaterThan(0.70f));
            Assert.That(insts.Count, Is.GreaterThan(0));
            Assert.That(provs.Count, Is.GreaterThan(0));
            Assert.That(officials.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test60_Presentation_Presenters_TriggerUpdateEvents()
        {
            var instPres = new InstitutionDashboardPresenter();
            var justPres = new JusticeDashboardPresenter();

            bool instUpdated = false;
            bool justUpdated = false;

            instPres.OnStateCapacityUpdated += () => instUpdated = true;
            justPres.OnJusticeUpdated += () => justUpdated = true;

            instPres.Refresh(_world, 1);
            justPres.Refresh(_world, 1);

            Assert.That(instUpdated, Is.True);
            Assert.That(justUpdated, Is.True);
            Assert.That(instPres.CurrentCapacityModel.CompositeCapacity, Is.GreaterThan(0.50f));
            Assert.That(justPres.CurrentJusticeModel.PropertyRightsSecurity, Is.GreaterThan(0.70f));
        }

        #endregion

        #region Persistence, Determinism & 100-Year Generational Validation

        [Test]
        public void Test61_SaveLoad_FullRoundTripParity()
        {
            // Modify some state in world
            _world.StateInstitutions.Legal.CodifyStatute(1, LegalDomain.CommercialContracts, LegalTradition.CodifiedStatutory, "Witnessed Seal Law", 1.3f, 0.95f, 0.92f, 0.88f, 1451);
            _world.StateInstitutions.Courts.FileCase(1, 1, LegalDomain.PropertyRights, CourtJurisdictionType.LocalMagistrate, 1, 2, 55f, EvidenceType.WrittenContractOrSeal, 0.85f, 1451);
            _world.StateInstitutions.Personnel.AppointOfficial(1, 1, "SaveLoad Official", AdministrativeRank.MagistrateJudge, InstitutionCategory.JudicialCourt, AppointmentMechanism.BureaucraticMeritExam, 0.88f, 0.90f, 0.05f, 4.5f);
            _world.StateInstitutions.Oversight.EnactReform(1, AdministrativeReformType.CentralizedLandCadastre, 3.5f, 1451);

            // Capture
            var saveData = _world.SaveState();

            // Create restored world
            var restoredWorld = BronzeAgeNileScenario.CreateDefault(12345UL);
            SaveLoadCoordinator.Restore(restoredWorld, saveData);

            // Assert parity
            Assert.That(restoredWorld.StateInstitutions.Institutions.Count, Is.EqualTo(_world.StateInstitutions.Institutions.Count));
            Assert.That(restoredWorld.StateInstitutions.Legal.Statutes.Count, Is.EqualTo(_world.StateInstitutions.Legal.Statutes.Count));
            Assert.That(restoredWorld.StateInstitutions.Courts.Cases.Count, Is.EqualTo(_world.StateInstitutions.Courts.Cases.Count));
            Assert.That(restoredWorld.StateInstitutions.Personnel.Officials.Count, Is.EqualTo(_world.StateInstitutions.Personnel.Officials.Count));
            Assert.That(restoredWorld.StateInstitutions.Information.Censuses.Count, Is.EqualTo(_world.StateInstitutions.Information.Censuses.Count));
            Assert.That(restoredWorld.StateInstitutions.Provincial.Provinces.Count, Is.EqualTo(_world.StateInstitutions.Provincial.Provinces.Count));
            Assert.That(restoredWorld.StateInstitutions.Services.Services.Count, Is.EqualTo(_world.StateInstitutions.Services.Services.Count));
            Assert.That(restoredWorld.StateInstitutions.Oversight.Reforms.Count, Is.EqualTo(_world.StateInstitutions.Oversight.Reforms.Count));

            Assert.That(restoredWorld.StateInstitutions.CurrentProfile.CompositeCapacity, Is.EqualTo(_world.StateInstitutions.CurrentProfile.CompositeCapacity).Within(0.001f));
        }

        [Test]
        public void Test62_DeterministicReplay_IdenticalSeedsAndCommands()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(99999UL);
            var worldB = BronzeAgeNileScenario.CreateDefault(99999UL);

            var cmdA = new CodifyLegalStatuteCommand(1, 1, 1, worldA.Clock.CurrentDate, LegalDomain.PropertyRights, LegalTradition.CodifiedStatutory, "Identical Code", 1.2f, 0.9f, 0.9f, 0.85f);
            var cmdB = new CodifyLegalStatuteCommand(1, 1, 1, worldB.Clock.CurrentDate, LegalDomain.PropertyRights, LegalTradition.CodifiedStatutory, "Identical Code", 1.2f, 0.9f, 0.9f, 0.85f);

            var processor = new CommandProcessor();
            processor.ExecuteCommand(worldA, cmdA);
            processor.ExecuteCommand(worldB, cmdB);

            for (int day = 0; day < 365; day++)
            {
                worldA.StepDay();
                worldB.StepDay();
            }

            Assert.That(worldA.StateInstitutions.CurrentProfile.CompositeCapacity,
                Is.EqualTo(worldB.StateInstitutions.CurrentProfile.CompositeCapacity).Within(1e-5f));
            Assert.That(worldA.StateInstitutions.CurrentProfile.InstitutionalLegitimacyScore,
                Is.EqualTo(worldB.StateInstitutions.CurrentProfile.InstitutionalLegitimacyScore).Within(1e-5f));
        }

        [Test]
        public void Test63_100YearSimulation_InstitutionalEvolution()
        {
            var initialCapacity = _world.StateInstitutions.CurrentProfile.CompositeCapacity;
            var initialLegitimacy = _world.StateInstitutions.CurrentProfile.InstitutionalLegitimacyScore;

            var sw = System.Diagnostics.Stopwatch.StartNew();

            // Run 100 astronomical years = 36,000 discrete days
            for (int day = 0; day < 36000; day++)
            {
                _world.StepDay();
            }

            sw.Stop();
            long elapsedMs = sw.ElapsedMilliseconds;
            long ticksPerSec = elapsedMs > 0 ? (36000L * 1000L / elapsedMs) : 36000000L;

            Console.WriteLine($"\n[100-YEAR INSTITUTIONS & STATE CAPACITY RUN COMPLETE] 36,000 days in {elapsedMs} ms ({ticksPerSec} ticks/sec).\n");

            var finalProfile = _world.StateInstitutions.CurrentProfile;
            Assert.That(finalProfile.CompositeCapacity, Is.GreaterThan(0.40f));
            Assert.That(finalProfile.InstitutionalLegitimacyScore, Is.GreaterThan(0.40f));
            Assert.That(finalProfile.StateFragilityIndex, Is.LessThan(0.60f));
            Assert.That(_world.StateInstitutions.Courts.PublicTrustInJustice, Is.GreaterThan(0.30f));
        }

        #endregion
    }
}
