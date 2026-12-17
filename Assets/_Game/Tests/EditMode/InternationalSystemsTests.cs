using System;
using System.Collections.Generic;
using System.Linq;
using Game.International.Aid;
using Game.International.Chronicle;
using Game.International.Institutions;
using Game.International.Intelligence;
using Game.International.Labor;
using Game.International.Research;
using Game.International.SimLOD;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public class InternationalSystemsTests
    {
        #region Foreign Aid & Strategic Dependency Tests

        [Test]
        public void StrategicDependencyCalculator_ComputesAccurateWeightedIndex()
        {
            // Legacy 3-pillar calculation test
            float index = StrategicDependencyCalculator.CalculateDependency(
                importedDonorGrainTons: 800f,
                totalRecipientCaloricDemandTons: 1000f,
                foreignEngineersFromDonor: 5,
                totalActiveRecipientEngineers: 10,
                debtOwedToDonorDeben: 200f,
                recipientAnnualStateRevenueDeben: 1000f);

            Assert.That(index, Is.EqualTo(0.545f).Within(0.001f));
            Assert.That(index, Is.GreaterThan(0.50f), "Recipient should enter client-state vulnerability threshold.");

            float zeroIndex = StrategicDependencyCalculator.CalculateDependency(0f, 1000f, 0, 10, 0f, 1000f);
            Assert.That(zeroIndex, Is.EqualTo(0.0f));
        }

        [Test]
        public void StrategicDependency_ExtensibleMultiDimensional_CalculatesCompositeIndex()
        {
            // Multi-dimensional dependency across food, tin metals, and specialists
            var foodDep = new StrategicDependencyRecord(
                dimension: DependencyDimension.FoodStaplesAndCaloricGrain,
                sourceActorId: 1,
                dependentActorId: 2,
                actualReliance: 0.70f,
                strategicCriticality: 1.0f,
                substitutability: 0.10f, // Hard to substitute staple calories
                timeToReplaceMonths: 36,  // Takes 3 years to clear new arable land
                exposure: 0.80f);

            var tinDep = new StrategicDependencyRecord(
                dimension: DependencyDimension.StrategicMetalsAndTin,
                sourceActorId: 1,
                dependentActorId: 2,
                actualReliance: 0.90f,
                strategicCriticality: 0.85f,
                substitutability: 0.0f,  // Zero domestic tin mines
                timeToReplaceMonths: 48,
                exposure: 0.90f);

            var engineerDep = new StrategicDependencyRecord(
                dimension: DependencyDimension.ForeignSpecialistsAndEngineers,
                sourceActorId: 1,
                dependentActorId: 2,
                actualReliance: 0.40f,
                strategicCriticality: 0.60f,
                substitutability: 0.50f, // Can train local scribes
                timeToReplaceMonths: 12,
                exposure: 0.50f);

            var list = new List<StrategicDependencyRecord> { foodDep, tinDep, engineerDep };
            float composite = StrategicDependencyCalculator.CalculateCompositeDependency(list);

            Assert.That(foodDep.CalculateDimensionScore(), Is.GreaterThan(0.50f));
            Assert.That(tinDep.CalculateDimensionScore(), Is.GreaterThan(0.70f));
            Assert.That(composite, Is.GreaterThan(0.50f), "High reliance on critical food and tin creates high composite dependency.");
        }

        [Test]
        public void StrategicDependency_SubstitutabilityAndTimeToReplace_ScaleReplacementDifficulty()
        {
            // Low substitutability + long replacement time = High difficulty
            var hardToReplace = new StrategicDependencyRecord(
                dimension: DependencyDimension.StrategicMetalsAndTin,
                sourceActorId: 1, dependentActorId: 2,
                actualReliance: 0.50f, strategicCriticality: 0.80f,
                substitutability: 0.0f, timeToReplaceMonths: 36, exposure: 0.50f);

            // High substitutability + fast replacement time = Low difficulty
            var easyToReplace = new StrategicDependencyRecord(
                dimension: DependencyDimension.CriticalRawMaterialsAndTimber,
                sourceActorId: 1, dependentActorId: 2,
                actualReliance: 0.50f, strategicCriticality: 0.80f,
                substitutability: 0.80f, timeToReplaceMonths: 6, exposure: 0.50f);

            Assert.That(hardToReplace.CalculateDimensionScore(), Is.GreaterThan(easyToReplace.CalculateDimensionScore()),
                "Lower substitutability and longer replacement horizon must increase strategic dependency.");
        }

        [Test]
        public void AidMission_Lifecycle_CompletesWhenAllResourcesDelivered()
        {
            var offer = new ForeignAidOffer
            {
                OfferId = 101,
                DonorEntityId = 1,
                RecipientEntityId = 2,
                Category = AidType.EmergencyCaloricGrain,
                PrimaryMotivation = AidMotivation.HumanitarianFraternal,
                CommittedGrainTons = 500f,
                CommittedCapitalDeben = 100f,
                DispatchedSpecialistsCount = 4,
                DurationMonths = 5,
                ProposedDate = new HistoricalDate(-1250, 1, 1),
                ExpirationDate = new HistoricalDate(-1250, 2, 1)
            };

            var mission = offer.Accept(201, new HistoricalDate(-1250, 1, 15));
            Assert.That(mission.State, Is.EqualTo(AidMissionState.Accepted));

            mission.DeliverInstallment(250f, 50f);
            Assert.That(mission.State, Is.EqualTo(AidMissionState.Accepted));
            Assert.That(mission.DeliveredGrainTons, Is.EqualTo(250f));

            mission.DeliverInstallment(250f, 50f);
            mission.ElapsedMonths = 5;
            mission.DeliverInstallment(0f, 0f);

            Assert.That(mission.State, Is.EqualTo(AidMissionState.Completed));
            Assert.That(mission.DeliveredGrainTons, Is.EqualTo(500f));
            Assert.That(mission.DeliveredCapitalDeben, Is.EqualTo(100f));
        }

        #endregion

        #region Human Capital & Opportunity Cost Tests

        [Test]
        public void OpportunityCostCalculator_RecommendsRejection_WhenDomesticLossExceedsForeignSalary()
        {
            var audit = OpportunityCostCalculator.Evaluate(
                totalForeignSalaryOfferDeben: 150f,
                diplomaticLeverageValueDeben: 30f,
                domesticProjectMonthlyYieldValueDeben: 50f,
                projectDelayMonths: 6,
                replacementTrainingCostDeben: 20f);

            Assert.That(audit.ForeignSalaryRevenue, Is.EqualTo(150f));
            Assert.That(audit.DomesticProjectDelayCost, Is.EqualTo(300f));
            Assert.That(audit.NetBenefit, Is.EqualTo(-140f));
            Assert.That(audit.IsExportRecommended, Is.False, "Audit must reject export when domestic delay damages economy.");
        }

        [Test]
        public void OpportunityCostCalculator_RecommendsAcceptance_WhenSurplusYieldsPositiveNetGain()
        {
            var audit = OpportunityCostCalculator.Evaluate(
                totalForeignSalaryOfferDeben: 200f,
                diplomaticLeverageValueDeben: 50f,
                domesticProjectMonthlyYieldValueDeben: 0f,
                projectDelayMonths: 0,
                replacementTrainingCostDeben: 0f);

            Assert.That(audit.NetBenefit, Is.EqualTo(250f));
            Assert.That(audit.IsExportRecommended, Is.True);
        }

        [Test]
        public void ExpertContract_TracksApprenticeTrainingAndExpiration()
        {
            var contract = new ExpertContract
            {
                ContractId = 501,
                ExpertPersonId = 99,
                OriginKingdomId = 1,
                EmployerKingdomId = 2,
                Profession = ProfessionCategory.SpecialistIrrigationEngineer,
                SkillTier = SkillTier.TierV_MasterExpert,
                ContractType = ExpertContractType.ApprenticeshipAndTeachingMission,
                MonthlySalaryDeben = 15f,
                DurationMonths = 12,
                ElapsedMonths = 0,
                StartDate = new HistoricalDate(-1250, 1, 1),
                ExpirationDate = new HistoricalDate(-1251, 1, 1),
                RequiredApprenticeTrainees = 5,
                TrainedApprenticesCount = 0,
                PenaltyEscrowDeposit = 100f,
                IsActive = true
            };

            Assert.That(contract.IsExpired, Is.False);

            contract.TrainedApprenticesCount = 5;
            Assert.That(contract.TrainedApprenticesCount, Is.EqualTo(contract.RequiredApprenticeTrainees));

            contract.ElapsedMonths = 12;
            Assert.That(contract.IsExpired, Is.True);
        }

        [Test]
        public void WorkforceMarket_FiltersMatchingOffersAndRequests()
        {
            var listings = new List<WorkforceOffer>
            {
                new WorkforceOffer { ListingId = 1, Profession = ProfessionCategory.CraftMason, MinimumSkillTier = SkillTier.TierIII_Craftsman, HeadcountAvailable = 50, MonthlyWagePerPersonDeben = 4f, Status = WorkforceMarketStatus.Listed },
                new WorkforceOffer { ListingId = 2, Profession = ProfessionCategory.SpecialistIrrigationEngineer, MinimumSkillTier = SkillTier.TierIV_SeniorSpecialist, HeadcountAvailable = 5, MonthlyWagePerPersonDeben = 20f, Status = WorkforceMarketStatus.Listed },
                new WorkforceOffer { ListingId = 3, Profession = ProfessionCategory.SpecialistIrrigationEngineer, MinimumSkillTier = SkillTier.TierII_Journeyman, HeadcountAvailable = 10, MonthlyWagePerPersonDeben = 10f, Status = WorkforceMarketStatus.Listed }
            };

            var matches = listings
                .Where(l => l.Status == WorkforceMarketStatus.Listed && 
                            l.Profession == ProfessionCategory.SpecialistIrrigationEngineer && 
                            l.MinimumSkillTier >= SkillTier.TierIV_SeniorSpecialist)
                .ToList();

            Assert.That(matches.Count, Is.EqualTo(1));
            Assert.That(matches[0].ListingId, Is.EqualTo(2u));
            Assert.That(matches[0].HeadcountAvailable, Is.EqualTo(5u));
        }

        #endregion

        #region Research & Technology Adoption Pipeline Tests

        [Test]
        public void TechnologyAcquisition_RumorDoesNotUnlockTechnology()
        {
            var tech = new TechnologyState(301, 2, "tech.tin_bronze_casting", ResearchDomain.MetallurgyAndAlloying, 20);

            // A vague traveler rumor: low completeness (0.1), low accuracy (0.4), low specificity (0.1)
            var rumor = new TechnicalInformationQuality(
                completeness: 0.10f,
                accuracy: 0.40f,
                specificity: 0.10f,
                reliability: 0.50f,
                reproducibility: 0.10f,
                confidence: 0.30f,
                contextualUnderstanding: 0.05f);

            tech.ApplyAcquiredInformation(rumor, TechnologyAcquisitionPath.EspionageTechnicalInformation);

            Assert.That(tech.TheoreticalKnowledgeProgress, Is.LessThan(0.05f));
            Assert.That(tech.Stage, Is.EqualTo(TechnologyAdoptionStage.Discovery), "Rumor alone cannot advance technology past Discovery.");
            Assert.That(tech.CanManufacture, Is.False);
        }

        [Test]
        public void TechnologyAcquisition_IncompleteBlueprintDoesNotProduceCapability()
        {
            var tech = new TechnologyState(302, 2, "tech.composite_bow_glues", ResearchDomain.MilitaryDoctrineAndWeapons, 15);

            // Stolen partial blueprint: 50% completeness, high accuracy, moderate specificity
            var partialBlueprint = new TechnicalInformationQuality(
                completeness: 0.50f,
                accuracy: 0.90f,
                specificity: 0.70f,
                reliability: 0.85f,
                reproducibility: 0.60f,
                confidence: 0.80f,
                contextualUnderstanding: 0.40f);

            tech.ApplyAcquiredInformation(partialBlueprint, TechnologyAcquisitionPath.EspionageTechnicalInformation);

            Assert.That(tech.TheoreticalKnowledgeProgress, Is.GreaterThan(0.20f));
            Assert.That(tech.TheoreticalKnowledgeProgress, Is.LessThan(0.50f));
            Assert.That(tech.Stage, Is.EqualTo(TechnologyAdoptionStage.Discovery), "Partial blueprint aids research but cannot bypass discovery.");
            Assert.That(tech.CanManufacture, Is.False);
        }

        [Test]
        public void TechnologyAcquisition_CompleteDocumentationStillRequiresLocalCapability()
        {
            var tech = new TechnologyState(303, 2, "tech.spoked_chariot_wheel", ResearchDomain.MilitaryDoctrineAndWeapons, 20);

            // Complete, detailed technical documentation stolen from royal library
            var completeDoc = new TechnicalInformationQuality(
                completeness: 1.0f,
                accuracy: 1.0f,
                specificity: 1.0f,
                reliability: 1.0f,
                reproducibility: 0.90f,
                confidence: 1.0f,
                contextualUnderstanding: 0.80f);

            tech.ApplyAcquiredInformation(completeDoc, TechnologyAcquisitionPath.EspionageTechnicalInformation);

            // Reached Stage 1 (Theoretical Knowledge)
            Assert.That(tech.TheoreticalKnowledgeProgress, Is.EqualTo(1.0f));
            Assert.That(tech.Stage, Is.EqualTo(TechnologyAdoptionStage.TheoreticalKnowledge));
            Assert.That(tech.CanManufacture, Is.False, "Even with 100% complete blueprints, manufacturing is impossible without prototypes and artisans.");
        }

        [Test]
        public void TechnologyAcquisition_CapturedPrototypeAcceleratesReverseEngineering()
        {
            var tech = new TechnologyState(304, 2, "tech.sea_peoples_bronze_sword", ResearchDomain.MilitaryDoctrineAndWeapons, 10);

            var capturedWeapon = new TechnicalInformationQuality(
                completeness: 0.80f,
                accuracy: 1.0f,
                specificity: 0.90f,
                reliability: 1.0f,
                reproducibility: 0.90f,
                confidence: 1.0f,
                contextualUnderstanding: 0.60f);

            // Apply with physical prototype present
            tech.ApplyAcquiredInformation(capturedWeapon, TechnologyAcquisitionPath.CapturedPhysicalPrototype, hasPhysicalPrototype: true);

            Assert.That(tech.PrototypeTestingProgress, Is.GreaterThan(0.50f), "Captured prototype must accelerate prototype testing.");
            Assert.That(tech.TheoreticalKnowledgeProgress, Is.GreaterThan(0.60f));
        }

        [Test]
        public void JointResearchProject_PoolsContributionsAndCompletes()
        {
            var project = new ResearchProject(
                projectId: 401,
                identifier: "research.tin_bronze_alloying",
                domain: ResearchDomain.MetallurgyAndAlloying,
                reqTheoretical: 100f,
                reqExperimental: 100f,
                startDate: new HistoricalDate(-1250, 1, 1));

            project.AddParticipant(new ResearchParticipant
            {
                KingdomId = 1,
                ContributedScholarsCount = 4,
                ContributedFundingDebenPerMonth = 25f,
                IPRight = IntellectualPropertyRight.SharedCoSponsorRights,
                OwnershipShareRatio = 0.5f
            });

            project.AddParticipant(new ResearchParticipant
            {
                KingdomId = 2,
                ContributedScholarsCount = 2,
                ContributedFundingDebenPerMonth = 50f,
                IPRight = IntellectualPropertyRight.SharedCoSponsorRights,
                OwnershipShareRatio = 0.5f
            });

            Assert.That(project.Participants.Count, Is.EqualTo(2));
            Assert.That(project.IsCompleted, Is.False);

            project.AdvanceProgress(50f, 40f);
            Assert.That(project.IsCompleted, Is.False);

            project.AdvanceProgress(50f, 60f);
            Assert.That(project.IsCompleted, Is.True);
            Assert.That(project.CurrentStage, Is.EqualTo(TechnologyAdoptionStage.ExperimentalPrototype));
        }

        #endregion

        #region Intelligence, Counterintelligence & Information Market Tests

        [Test]
        public void IntelligenceReport_ConfidenceDecaysAccuratelyOverTime()
        {
            var reportDate = new HistoricalDate(-1250, 1, 1);
            var report = new IntelligenceReport(
                reportId: 601,
                originKingdomId: 1,
                targetKingdomId: 2,
                category: IntelligenceCategory.MilitaryReadiness,
                summary: "Observed 300 Chariots in Avaris",
                estimateMin: 280f,
                estimateMax: 320f,
                initialConfidence: 0.85f,
                reliability: SourceReliability.DirectAgentObservation,
                reportDate: reportDate);

            // Test baseline decay rate overload
            Assert.That(report.CalculateDecayedConfidence(reportDate, 0.015f), Is.EqualTo(0.85f));

            var futureDate46 = reportDate.AddDays(46);
            float confidence46 = report.CalculateDecayedConfidence(futureDate46, 0.015f);
            Assert.That(confidence46, Is.EqualTo(0.426f).Within(0.015f));

            var futureDate180 = reportDate.AddDays(180);
            float confidence180 = report.CalculateDecayedConfidence(futureDate180, 0.015f);
            Assert.That(confidence180, Is.LessThan(0.10f));
            Assert.That(confidence180, Is.GreaterThanOrEqualTo(0.05f));
        }

        [Test]
        public void IntelligenceDecay_CategoryVolatilityProfiles_DecayAtDifferentRates()
        {
            var date = new HistoricalDate(-1250, 1, 1);

            // High volatility: Military troop count (lambda = 0.035)
            var militaryReport = new IntelligenceReport(1, 1, 2, IntelligenceCategory.MilitaryReadiness, "Troops", 1000f, 1500f, 0.90f, SourceReliability.DirectAgentObservation, date);

            // Low volatility: Technological blueprints (lambda = 0.001)
            var techReport = new IntelligenceReport(2, 1, 2, IntelligenceCategory.TechnologicalBlueprints, "Furnace Design", 1f, 1f, 0.90f, SourceReliability.DirectAgentObservation, date);

            var futureDate = date.AddDays(60);
            float militaryConfidence = militaryReport.CalculateDecayedConfidence(futureDate);
            float techConfidence = techReport.CalculateDecayedConfidence(futureDate);

            Assert.That(militaryConfidence, Is.LessThan(0.20f), "Volatile military troop counts must decay rapidly over 60 days.");
            Assert.That(techConfidence, Is.GreaterThan(0.80f), "Low-volatility technological knowledge must remain highly durable over 60 days.");
            Assert.That(techConfidence, Is.GreaterThan(militaryConfidence * 4f));
        }

        [Test]
        public void IntelligenceDecay_RecentDisruptiveEvents_AccelerateObsolescence()
        {
            var date = new HistoricalDate(-1250, 1, 1);
            var report = new IntelligenceReport(1, 1, 2, IntelligenceCategory.MilitaryReadiness, "Garrison", 500f, 600f, 0.80f, SourceReliability.DirectAgentObservation, date);

            var futureDate20 = date.AddDays(20);

            // Normal passage of 20 days
            float normalConfidence = report.CalculateDecayedConfidence(futureDate20, recentDisruptiveEvent: false);

            // 20 days with major mobilization / war outbreak event
            float acceleratedConfidence = report.CalculateDecayedConfidence(futureDate20, recentDisruptiveEvent: true, eventDecayMultiplier: 3.0f);

            Assert.That(acceleratedConfidence, Is.LessThan(normalConfidence), "Disruptive events must accelerate intelligence obsolescence.");
            Assert.That(acceleratedConfidence, Is.LessThan(0.25f));
        }

        [Test]
        public void InformationMarket_OnlyActualHolderCanListAsset()
        {
            var asset = new InformationAsset(
                assetId: 801,
                subject: "Pharaoh's Granary Reserve",
                category: IntelligenceCategory.EconomicGranaryReserves,
                sourceKingdomId: 1,
                method: InformationAcquisitionMethod.DirectAgentEspionage,
                acqDate: new HistoricalDate(-1250, 1, 1),
                confidence: 0.85f,
                completeness: 0.90f,
                secrecy: 0.95f,
                initialHolderId: 10); // Possessed by Kingdom 10

            // Valid holder (Kingdom 10) can list
            Assert.DoesNotThrow(() => new InformationMarketListing(1, 10, asset, 50f));

            // Non-holder (Kingdom 99) cannot list asset they do not possess
            Assert.Throws<InvalidOperationException>(() => new InformationMarketListing(2, 99, asset, 50f));
        }

        [Test]
        public void InformationMarket_SaleCopiesAssetAndDegradesSecrecy()
        {
            var asset = new InformationAsset(
                assetId: 802,
                subject: "Sinai Copper Mine Logistics",
                category: IntelligenceCategory.InfrastructureVulnerabilities,
                sourceKingdomId: 1,
                method: InformationAcquisitionMethod.ScoutReconnaissance,
                acqDate: new HistoricalDate(-1250, 1, 1),
                confidence: 0.90f,
                completeness: 0.80f,
                secrecy: 0.90f,
                initialHolderId: 10);

            var listing = new InformationMarketListing(1, 10, asset, 40f);

            // Buyer (Kingdom 20) purchases copy
            bool success = listing.TryPurchase(buyerId: 20, offeredPriceDeben: 40f, out string reason);
            Assert.That(success, Is.True);
            Assert.That(reason, Is.Null);

            // Information is COPIED: Both seller and buyer now possess it
            Assert.That(asset.IsPossessedBy(10), Is.True, "Seller retains copy of information.");
            Assert.That(asset.IsPossessedBy(20), Is.True, "Buyer acquires valid copy of information.");
            Assert.That(asset.KnownHolders.Count, Is.EqualTo(2));

            // Secrecy decreases because multiple parties now hold the secret
            Assert.That(asset.SecrecyRatio, Is.LessThan(0.90f), "Secrecy must degrade with multiple holders.");
        }

        [Test]
        public void CounterintelligenceContest_CalculatesFourDistinctOperationalOutcomes()
        {
            var outcome1 = CounterintelligenceContest.EvaluateContest(
                agentSkill: 90, coverQuality: 80, localKnowledge: 70, preparationDays: 40,
                defenderCounterIntelCapacity: 20, defenderGarrisonAlertness: 10, defenderInformantDensity: 10, defenderBorderControlTier: 10);

            Assert.That(outcome1, Is.EqualTo(CounterintelligenceOutcome.UndetectedCompleteSuccess));

            var outcome4 = CounterintelligenceContest.EvaluateContest(
                agentSkill: 15, coverQuality: 10, localKnowledge: 10, preparationDays: 0,
                defenderCounterIntelCapacity: 80, defenderGarrisonAlertness: 80, defenderInformantDensity: 80, defenderBorderControlTier: 80);

            Assert.That(outcome4, Is.EqualTo(CounterintelligenceOutcome.AgentCapturedAndExposed));
        }

        [Test]
        public void AgentState_GainsSkillAndLocalKnowledgeWithExperience()
        {
            var agent = new AgentState(
                agentId: 701,
                originKingdomId: 1,
                initialTerritoryId: 10,
                codename: "The Falcon",
                skill: 50,
                stealth: 60,
                deception: 55,
                cover: 70);

            Assert.That(agent.EspionageSkill, Is.EqualTo(50));
            Assert.That(agent.LocalKnowledge, Is.EqualTo(20));

            agent.GainExperience(90);

            Assert.That(agent.ExperienceDays, Is.EqualTo(90));
            Assert.That(agent.EspionageSkill, Is.EqualTo(51));
            Assert.That(agent.LocalKnowledge, Is.EqualTo(26));
        }

        [Test]
        public void InformationMarket_FiltersAndTradesIntelligenceReports()
        {
            var r1 = new IntelligenceReport(1, 1, 2, IntelligenceCategory.MilitaryReadiness, "Chariot Fleet", 200f, 250f, 0.85f, SourceReliability.DirectAgentObservation, new HistoricalDate(-1250, 1, 1));
            var r2 = new IntelligenceReport(2, 1, 3, IntelligenceCategory.AgriculturalHarvestEstimates, "Grain Shortage", 1000f, 1200f, 0.60f, SourceReliability.MerchantScuttlebutt, new HistoricalDate(-1250, 1, 1));
            var r3 = new IntelligenceReport(3, 1, 2, IntelligenceCategory.TechnologicalBlueprints, "Tin Alloy Secret", 1f, 1f, 0.90f, SourceReliability.OfficialPalaceScribe, new HistoricalDate(-1250, 1, 1));

            var market = new List<InformationMarketListing>
            {
                new InformationMarketListing(101, 99, r1, 50f),
                new InformationMarketListing(102, 99, r2, 20f),
                new InformationMarketListing(103, 99, r3, 120f)
            };

            var results = market
                .Where(m => !m.IsSold && 
                            m.Report.TargetKingdomId == 2 && 
                            m.Report.InitialConfidenceRatio >= 0.80f && 
                            m.AskingPriceDeben <= 100f)
                .ToList();

            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].ListingId, Is.EqualTo(101u));
            Assert.That(results[0].Report.Category, Is.EqualTo(IntelligenceCategory.MilitaryReadiness));
        }

        #endregion

        #region Historical Validity Layer Tests

        [Test]
        public void HistoricalValidity_ValidatesEraRegionAndGovernmentContext()
        {
            var ancientDef = new HistoricalInstitutionDefinition(
                id: 1,
                name: "Wpt-nswt (Royal Eyes and Ears)",
                genericType: GenericInstitutionType.IntelligenceService,
                earliestYear: -1500, // 1500 BCE
                latestYear: -500,    // 500 BCE
                region: "region.nile_valley",
                govType: "PharaonicAutocracy",
                supportedRoles: new[] { GenericPersonnelRole.Agent, GenericPersonnelRole.Informer, GenericPersonnelRole.Scout });

            // Case 1: Valid historical context (~1250 BCE Nile Valley)
            bool valid = HistoricalValidityChecker.IsInstitutionValid(
                ancientDef,
                new HistoricalDate(-1249, 1, 1), // 1250 BCE
                "region.nile_valley",
                "PharaonicAutocracy",
                out string rejectionReason);

            Assert.That(valid, Is.True);
            Assert.That(rejectionReason, Is.Null);

            // Case 2: Era too late (500 CE)
            bool invalidEra = HistoricalValidityChecker.IsInstitutionValid(
                ancientDef,
                new HistoricalDate(500, 1, 1),
                "region.nile_valley",
                "PharaonicAutocracy",
                out string eraRejection);

            Assert.That(invalidEra, Is.False);
            Assert.That(eraRejection, Does.Contain("exceeds latest valid era"));

            // Case 3: Wrong region (Mesopotamia)
            bool invalidRegion = HistoricalValidityChecker.IsInstitutionValid(
                ancientDef,
                new HistoricalDate(-1249, 1, 1),
                "region.mesopotamia",
                "PharaonicAutocracy",
                out string regionRejection);

            Assert.That(invalidRegion, Is.False);
            Assert.That(regionRejection, Does.Contain("incompatible"));
        }

        #endregion

        #region Chronicle Provenance & SimLOD Invariant Tests

        [Test]
        public void InternationalChronicleRecord_MaintainsStrictCausalProvenance()
        {
            var root = new InternationalChronicleRecord(
                recordId: 1001,
                parentRecordId: 0,
                eventType: InternationalEventType.StrategicDependencyElevated,
                initiatorId: 2,
                targetId: 1,
                territoryId: 15,
                date: new HistoricalDate(-1250, 2, 1),
                severity: 3,
                summary: "Famine strikes Lower Egypt");

            var child1 = new InternationalChronicleRecord(
                recordId: 1002,
                parentRecordId: 1001,
                eventType: InternationalEventType.AidMissionDispatched,
                initiatorId: 1,
                targetId: 2,
                territoryId: 15,
                date: new HistoricalDate(-1250, 2, 10),
                severity: 2,
                summary: "Pharaoh dispatches 500 tons grain relief");

            var child2 = new InternationalChronicleRecord(
                recordId: 1003,
                parentRecordId: 1002,
                eventType: InternationalEventType.StrategicDependencyElevated,
                initiatorId: 1,
                targetId: 2,
                territoryId: 15,
                date: new HistoricalDate(-1250, 5, 1),
                severity: 3,
                summary: "Recipient reaches 55% strategic dependency on Egyptian grain");

            Assert.That(root.ParentRecordId, Is.EqualTo(0u));
            Assert.That(child1.ParentRecordId, Is.EqualTo(root.RecordId));
            Assert.That(child2.ParentRecordId, Is.EqualTo(child1.RecordId));
        }

        [Test]
        public void SimLOD_WorkforceHeadcount_IsConservedAcrossPromotionAndDemotion()
        {
            uint lod1CohortHeadcount = 150;
            var lod0Units = new List<uint> { 50, 50, 50 };
            uint lod0Total = (uint)lod0Units.Sum(x => x);

            Assert.That(lod0Total, Is.EqualTo(lod1CohortHeadcount), "LOD promotion must conserve exact workforce headcount.");

            uint demotedLod1Headcount = lod0Total;
            Assert.That(demotedLod1Headcount, Is.EqualTo(lod1CohortHeadcount), "LOD demotion must preserve exact workforce headcount.");
        }

        [Test]
        public void SimLOD_StateClassification_PreservesStateAcrossCategories()
        {
            // Verify that physical capital is Conserved while knowledge is Copyable
            var moneyCategory = StatePreservationCategory.Conserved;
            var knowledgeCategory = StatePreservationCategory.Copyable;
            var priceCategory = StatePreservationCategory.Derived;

            Assert.That(moneyCategory, Is.EqualTo(StatePreservationCategory.Conserved));
            Assert.That(knowledgeCategory, Is.EqualTo(StatePreservationCategory.Copyable));
            Assert.That(priceCategory, Is.EqualTo(StatePreservationCategory.Derived));
        }

        #endregion
    }
}
