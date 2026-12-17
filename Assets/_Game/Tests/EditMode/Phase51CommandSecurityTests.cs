using System;
using Game.Content;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.International.Labor;
using Game.Presentation.Commands;
using Game.Presentation.UI;
using Game.Science;
using Game.Science.Knowledge;
using Game.Simulation.Campaign;
using Game.Simulation.Crafts;
using Game.Simulation.Health;
using Game.Simulation.Monuments;
using Game.Simulation.Politics;
using Game.Simulation.Population;
using Game.Simulation.Progression;
using Game.Simulation.World;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase51CommandSecurityTests
    {
        private static SimulationWorld CreateSandbox(ulong seed = 51001UL)
        {
            var world = BronzeAgeNileScenario.CreateDefault(seed);
            BronzeAgeNileContent.LoadIntoWorld(world);
            return world;
        }

        private static SimulationWorld CreateGuided(GameDifficultyMode diff = GameDifficultyMode.Standard, ulong seed = 51002UL)
        {
            var world = BronzeAgeNileScenario.CreateGuidedChronicle(seed, diff);
            BronzeAgeNileContent.LoadIntoWorld(world);
            return world;
        }

        [Test]
        public void Test01_DeveloperRevealCommand_RejectedInReleaseBuild()
        {
            var world = CreateGuided();
            var cmds = new CommandProcessor();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var okRes = cmds.ExecuteCommand(world, new SetProgressionDeveloperRevealCommand(1, 1, 1, world.Clock.CurrentDate, true));
            Assert.That(okRes.IsSuccess, Is.True);
            Assert.That(world.Progression.DeveloperRevealAll, Is.True);
#else
            var res = cmds.ExecuteCommand(world, new SetProgressionDeveloperRevealCommand(1, 1, 1, world.Clock.CurrentDate, true));
            Assert.That(res.IsSuccess, Is.False);
            Assert.That(res.Status, Is.EqualTo(CommandStatus.Rejected));
            Assert.That(world.Progression.DeveloperRevealAll, Is.False);
#endif
        }

        [Test]
        public void Test02_FeatureUnlockEnforcement_BlocksLockedCommandsInGuided_AllowsSandbox()
        {
            var guided = CreateGuided();
            var cmds = new CommandProcessor();
            var date = guided.Clock.CurrentDate;

            // At Day 0 of Guided Chronicle, all domain features are locked
            Assert.That(cmds.ExecuteCommand(guided, new PrioritizeCropCultivationCommand(1, 1, 1, date, 1, 1)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(guided, new AuthorizeIrrigationCanalCommand(2, 1, 1, date, 1, 120f)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(guided, new ConstructCivicBuildingCommand(3, 1, 1, date, 1, "Municipal Granary", 120f)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(guided, new SetWorkforceFocusCommand(4, 1, 1, date, 1, 1)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(guided, new EstablishMarketplaceCommand(5, 1, 1, date, 1, 100f)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(guided, new SetTaxPolicyCommand(6, 1, 1, date, 1, 0.08f)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(guided, new EstablishScribalAcademyCommand(7, 1, 1, date, 1, 120f)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(guided, new FoundCulturalTempleCommand(8, 1, 1, date, 1, "Temple of Amun", 160f)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(guided, new DispatchDiplomaticEnvoyCommand(9, 1, 1, date, 3, "Treaty")).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(guided, new RecruitSoldiersCommand(10, 1, 1, date, 1, 25)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(guided, new CommissionGrandMonumentCommand(11, 1, 1, date, "Obelisk", 150f)).IsSuccess, Is.False);

            // Unlock ConstructionPanel only: Granary works, but Temple via ConstructCivicBuildingCommand still requires CultureAndTemples
            guided.Progression.UnlockFeature(FeatureUnlockId.ConstructionPanel);
            var templeCivicBlocked = cmds.ExecuteCommand(guided, new ConstructCivicBuildingCommand(12, 1, 1, date, 1, "Sacred Temple", 150f) { SemanticBuildingKey = "temple" });
            Assert.That(templeCivicBlocked.IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(guided, new ConstructCivicBuildingCommand(13, 1, 1, date, 1, "Municipal Granary", 120f) { SemanticBuildingKey = "granary" }).IsSuccess, Is.True);

            // Sandbox unlocks everything immediately
            var sandbox = CreateSandbox();
            var sDate = sandbox.Clock.CurrentDate;
            Assert.That(CommandValidator.Validate(sandbox, new EstablishMarketplaceCommand(20, 1, 1, sDate, 1, 100f)).IsSuccess, Is.True);
            Assert.That(CommandValidator.Validate(sandbox, new RecruitSoldiersCommand(21, 1, 1, sDate, 1, 25)).IsSuccess, Is.True);
            Assert.That(CommandValidator.Validate(sandbox, new CommissionGrandMonumentCommand(22, 1, 1, sDate, "Obelisk", 200f)).IsSuccess, Is.True);
        }

        [Test]
        public void Test03_Stage310Commands_AreValidated_AndRejectNegativeNaNTreasuryExploits()
        {
            var world = CreateSandbox();
            world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var cmds = new CommandProcessor();
            var polity = world.GetPolity(1);
            float startTreasury = polity.TreasurySilverDeben;
            var date = world.Clock.CurrentDate;

            // CommissionGrandMonumentCommand exploits must be rejected cleanly
            Assert.That(cmds.ExecuteCommand(world, new CommissionGrandMonumentCommand(1, 1, 1, date, "Exploit", -500f)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new CommissionGrandMonumentCommand(2, 1, 1, date, "NaN", float.NaN)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new CommissionGrandMonumentCommand(3, 1, 1, date, "", 100f)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new CommissionGrandMonumentCommand(4, 1, 1, date, "TooExpensive", startTreasury + 1000f)).IsSuccess, Is.False);
            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(startTreasury));

            // Other Stage 3.10 invalid inputs rejected
            Assert.That(cmds.ExecuteCommand(world, new TriggerCivilizationReformCommand(5, 1, 1, date, "", 50f)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new TriggerCivilizationReformCommand(6, 1, 1, date, "Tax", -10f)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new DeclareMobilizationCommand(7, 1, 1, date, 1.5f)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new DeclareMobilizationCommand(8, 1, 1, date, float.NaN)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new InstituteCrisisContainmentCommand(9, 1, 1, date, 1, -100f)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new EnactCampaignTradeSanctionCommand(10, 1, 1, date, 1)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new SubsidizeIndustrialTransitionCommand(11, 1, 1, date, float.PositiveInfinity)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new CreateCampaignCheckpointCommand(12, 1, 1, date, "  ")).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new RestoreCampaignCheckpointCommand(13, 1, 1, date, 0)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new SettleFrontierTerritoryCommand(14, 1, 1, date, "Outpost", 0)).IsSuccess, Is.False);
            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(startTreasury));
        }

        [Test]
        public void Test04_PreviouslyNoOpValidatedCommands_ExecuteRealSimulationStateChanges()
        {
            var world = CreateSandbox();
            var cmds = new CommandProcessor();
            var polity = world.GetPolity(1);
            var date = world.Clock.CurrentDate;

            // 1. MobilizeGarrisonCommand
            var f1 = world.Formations[0];
            float readyBefore = f1.TrainingReadiness;
            var mobRes = cmds.ExecuteCommand(world, new MobilizeGarrisonCommand(1, 1, 1, date, f1.SettlementId, true));
            Assert.That(mobRes.IsSuccess, Is.True);
            Assert.That(f1.TrainingReadiness, Is.GreaterThan(readyBefore));
            Assert.That(cmds.ExecuteCommand(world, new MobilizeGarrisonCommand(2, 1, 1, date, 9999, true)).IsSuccess, Is.False);

            // 2. PrioritizeMaintenanceCommand
            if (world.Trade.Storages.Count > 0) world.Trade.Storages[0].IsOperational = false;
            float tBefore = polity.TreasurySilverDeben;
            var maintRes = cmds.ExecuteCommand(world, new PrioritizeMaintenanceCommand(3, 1, 1, date, 1, 15f));
            Assert.That(maintRes.IsSuccess, Is.True);
            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(tBefore - 15f).Within(0.01f));
            if (world.Trade.Storages.Count > 0) Assert.That(world.Trade.Storages[0].IsOperational, Is.True);

            // 3. CommissionScholarlyTranslationCommand
            var repo = world.KnowledgeRepository;
            var kDef = new KnowledgeDefinition(
                knowledgeId: 901,
                canonicalTag: "test.metallurgy",
                name: "Bronze Tempering",
                description: "Annealing technique",
                domain: KnowledgeDomain.Metallurgy,
                form: KnowledgeForm.Procedural,
                maturity: KnowledgeMaturity.Validated,
                epistemicTier: EpistemicOntologyTier.ScientificKnowledge,
                subject: default,
                quality: new QualityVector(0.8f, 0.8f, 0.8f, 0.8f),
                confidence: 0.8f,
                provenance: new KnowledgeProvenance(discoveryDate: date, originKingdomId: 1, originSettlementId: 1),
                lineage: default);
            repo.RegisterDefinition(kDef);
            var art = repo.CreateArtifact(901, new KnowledgeHolderRef(KnowledgeHolderType.ResearchInstitution, 1, 1, 1), 1, date, 1, Game.Science.Knowledge.WritingSystemType.EgyptianHieroglyphic, CodificationMedium.PapyrusScroll, "Scroll of Bronze");
            int artCountBefore = repo.Artifacts.Count;
            var transRes = cmds.ExecuteCommand(world, new CommissionScholarlyTranslationCommand(4, 1, 1, date, art.ArtifactId, 2));
            Assert.That(transRes.IsSuccess, Is.True);
            Assert.That(repo.Artifacts.Count, Is.EqualTo(artCountBefore + 1));

            // 4. RequestForeignAidCommand (from donor polity with surplus)
            var donor = world.GetPolity(3); // Byblos
            donor.GranaryGrainTons = 400f;
            float playerGrainBefore = polity.GranaryGrainTons;
            float donorGrainBefore = donor.GranaryGrainTons;
            var aidRes = cmds.ExecuteCommand(world, new RequestForeignAidCommand(5, 1, 1, date, 3, 40f));
            Assert.That(aidRes.IsSuccess, Is.True);
            Assert.That(polity.GranaryGrainTons, Is.EqualTo(playerGrainBefore + 40f).Within(0.01f));
            Assert.That(donor.GranaryGrainTons, Is.EqualTo(donorGrainBefore - 40f).Within(0.01f));

            // 5. GrantEstatePrivilegeCommand
            var polState = world.Politics.GetPolityPolitics(1);
            var faction = polState.GetFaction(0);
            if (faction == null)
            {
                faction = new PoliticalFaction(77, 1, "Temple Priesthood", FactionType.TemplePriesthood, 1, 0.6f, 0.50f);
                polState.AddFaction(faction);
            }
            float loyaltyBefore = faction.LoyaltyToRuler;
            var privRes = cmds.ExecuteCommand(world, new GrantEstatePrivilegeCommand(6, 1, 1, date, faction.FactionId, 0.20f));
            Assert.That(privRes.IsSuccess, Is.True);
            Assert.That(faction.LoyaltyToRuler, Is.GreaterThan(loyaltyBefore));

            // 6. DistributeMedicinalHerbsCommand
            var sh = world.Health.GetOrCreateSettlementHealth(1);
            sh.OverallHealthScore = 0.50f;
            var herbRes = cmds.ExecuteCommand(world, new DistributeMedicinalHerbsCommand(7, 1, 1, date, 1, RemedyDefinition.WillowBarkInfusionId, 30f));
            Assert.That(herbRes.IsSuccess, Is.True);
            Assert.That(sh.OverallHealthScore, Is.GreaterThan(0.50f));

            // 7. PrioritizeMonumentProjectCommand
            var proj = world.Monuments.RegisterProject("Great Obelisk", MonumentCategory.Religious, "Obelisk", 1, 1, 1, ProjectSponsorType.SovereignRuler, date, 2f, EngineeringDiscipline.StructuralMasonry, 500f);
            proj.CurrentPhase = MonumentProjectPhase.PrimaryStructure;
            float progBefore = proj.PhaseProgress;
            var prioRes = cmds.ExecuteCommand(world, new PrioritizeMonumentProjectCommand(8, 1, 1, date, proj.ProjectId, true));
            Assert.That(prioRes.IsSuccess, Is.True);
            Assert.That(proj.PhaseProgress, Is.GreaterThan(progBefore));
        }

        [Test]
        public void Test05_NegativeNaNInfinity_TradeBounds_AndProgressionOwnership()
        {
            var world = CreateSandbox();
            var cmds = new CommandProcessor();
            var polity = world.GetPolity(1);
            var date = world.Clock.CurrentDate;
            polity.TreasurySilverDeben = 500f;
            polity.GranaryGrainTons = 500f;
            float silverBefore = polity.TreasurySilverDeben;
            float grainBefore = polity.GranaryGrainTons;

            // Negative / Zero / NaN / Infinity rejection across budget, grain, silver, population, and rate commands
            ISimulationCommand[] badCmds =
            {
                new SetTaxPolicyCommand(1, 1, 1, date, 1, float.NaN),
                new AdjustTaxRateCommand(2, 1, 1, date, 1, float.PositiveInfinity),
                new SubsidizeIndustryCommand(3, 1, 1, date, 1, -50f),
                new EstablishMarketplaceCommand(4, 1, 1, date, 1, -100f),
                new EmergencyGrainReleaseCommand(5, 1, 1, date, 1, -25f),
                new AuthorizeIrrigationCanalCommand(6, 1, 1, date, 1, float.NaN),
                new SendDiplomaticGiftCommand(7, 1, 1, date, 3, -500f),
                new FoundCulturalTempleCommand(8, 1, 1, date, 1, "Temple", 0f),
                new SponsorReligiousFestivalCommand(9, 1, 1, date, 1, float.NegativeInfinity),
                new CommissionTechResearchCommand(10, 1, 1, date, 2, -20f),
                new EnactGrainReliefCommand(11, 1, 1, date, 1, -10f),
                new DisburseSocialReliefCommand(12, 1, 1, date, 1, float.NaN),
                new RecruitSoldiersCommand(13, 1, 1, date, 1, 0),
                new ConstructCivicBuildingCommand(14, 1, 1, date, 1, "Granary", -100f),
                new EstablishFortificationCommand(15, 1, 1, date, 1, float.NaN),
                new ProposeMonumentProjectCommand(16, 1, 1, date, "Pylon", MonumentCategory.Religious, "Pylon", 1, 1, ProjectSponsorType.SovereignRuler, 2f, EngineeringDiscipline.StructuralMasonry, -200f),
                new BuildRoadRouteCommand(17, 1, 1, date, 1, 2, Game.Simulation.Infrastructure.RoadClass.RomanPavedRoad, 100f, -50f),
            };

            foreach (var bad in badCmds)
            {
                var r = cmds.ExecuteCommand(world, bad);
                Assert.That(r.IsSuccess, Is.False, $"Expected rejection for {bad.ActionName}");
            }

            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(silverBefore));
            Assert.That(polity.GranaryGrainTons, Is.EqualTo(grainBefore));

            // Trade caravan & guided cargo exchange rate bounds + TransitCostDeben >= 0 + finite
            Assert.That(cmds.ExecuteCommand(world, new DispatchTradeCaravanCommand(30, 1, 1, date, 1, 10f, 50000f)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new DispatchTradeCaravanCommand(31, 1, 1, date, 1, 10f, float.NaN)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new DispatchGuidedCargoCommand(32, 1, 1, date, 1, 3, CommodityType.GrainEmmerWheat, 50f, TransportMode.CoastalMerchantGalley, -10f, 150f, 0.05f)).IsSuccess, Is.False);
            Assert.That(cmds.ExecuteCommand(world, new DispatchGuidedCargoCommand(33, 1, 1, date, 1, 3, CommodityType.GrainEmmerWheat, 50f, TransportMode.CoastalMerchantGalley, 10f, 99999f, 0.05f)).IsSuccess, Is.False);

            // Progression commands must check PlayerKingdomId and propagate failMsg
            var guided = CreateGuided();
            guided.StepDays(1); // completes t1_observe_realm
            var wrongKingdomClaim = cmds.ExecuteCommand(guided, new ClaimProgressionTaskRewardCommand(40, 3, 3, guided.Clock.CurrentDate, "t1_observe_realm"));
            Assert.That(wrongKingdomClaim.IsSuccess, Is.False);
            var wrongKingdomRelief = cmds.ExecuteCommand(guided, new RequestEmergencyAssistanceCommand(41, 3, 3, guided.Clock.CurrentDate, "Hack"));
            Assert.That(wrongKingdomRelief.IsSuccess, Is.False);

            // failMsg propagation on already-claimed reward
            guided.Progression.AutoClaimOnComplete = false;
            var g2 = CreateGuided();
            g2.Progression.AutoClaimOnComplete = false;
            g2.StepDays(1);
            var claimOk = cmds.ExecuteCommand(g2, new ClaimProgressionTaskRewardCommand(42, 1, 1, g2.Clock.CurrentDate, "t1_observe_realm"));
            Assert.That(claimOk.IsSuccess, Is.True);
            var claimDup = cmds.ExecuteCommand(g2, new ClaimProgressionTaskRewardCommand(43, 1, 1, g2.Clock.CurrentDate, "t1_observe_realm"));
            Assert.That(claimDup.IsSuccess, Is.False);
            Assert.That(claimDup.Message, Is.Not.Empty);
        }

        [Test]
        public void Test06_ConstructCivicBuilding_FixesWorkshopArgs_AssignsCohort_AndStopsDoubleCharge()
        {
            var world = CreateGuided();
            var cmds = new CommandProcessor();
            world.Progression.UnlockFeature(FeatureUnlockId.ConstructionPanel);

            var polity = world.GetPolity(1);
            var settlement = world.GetSettlement(1);
            polity.TreasurySilverDeben = 500f;
            uint popBefore = settlement.TotalPopulation;

            // Ensure Waset market has plenty of CopperOre so weekly workshop tick operates cleanly
            var mkt = world.GetMarket(1);
            if (mkt.TryGetRecord(CommodityType.CopperOre, out var ore))
            {
                ore.CurrentStock = 300f;
                mkt.UpdateRecord(ore);
            }

            int wsCountBefore = world.Workshops.Count;
            var buildRes = cmds.ExecuteCommand(world, new ConstructCivicBuildingCommand(1, 1, 1, world.Clock.CurrentDate, 1, "East Bank Foundry", 120f)
            {
                SemanticBuildingKey = "foundry"
            });
            Assert.That(buildRes.IsSuccess, Is.True);
            Assert.That(world.Workshops.Count, Is.EqualTo(wsCountBefore + 1));

            var newWs = world.Workshops[world.Workshops.Count - 1];
            Assert.That(newWs.SettlementId, Is.EqualTo(1u));
            Assert.That(newWs.KingdomId, Is.EqualTo(1u));
            Assert.That(newWs.AssignedCohorts.Count, Is.GreaterThan(0));
            Assert.That(newWs.AssignedWorkersCount, Is.GreaterThan(0));

            // Strict population + 9-role conservation
            Assert.That(settlement.TotalPopulation, Is.EqualTo(popBefore));
            var wf = settlement.Workforce;
            uint roleSum = wf.Farmers + wf.Laborers + wf.Artisans + wf.Merchants +
                           wf.Soldiers + wf.Officials + wf.Specialists +
                           wf.Priests + wf.Scribes + wf.Unassigned;
            Assert.That(roleSum, Is.EqualTo(settlement.TotalPopulation));

            // Spawned MonumentCategory.Urban project must be marked fully paid upfront (no weekly double charge)
            MonumentProject urbanProj = null;
            for (int i = 0; i < world.Monuments.Projects.Count; i++)
            {
                if (world.Monuments.Projects[i].Category == MonumentCategory.Urban)
                    urbanProj = world.Monuments.Projects[i];
            }
            Assert.That(urbanProj, Is.Not.Null);
            Assert.That(urbanProj.SpentBudgetDeben, Is.EqualTo(urbanProj.AllocatedBudgetDeben));
            Assert.That(urbanProj.MonthlyMaintenanceDeben, Is.EqualTo(0f));

            // Cross multiple weekly ticks: workshop must NOT transition to MissingWorkers
            world.StepDays(14);
            Assert.That(newWs.OperationalStatus, Is.Not.EqualTo(WorkshopOperationalStatus.MissingWorkers));

            // Verify SettlementId vs KingdomId constructor args are not swapped when SettlementId != KingdomId
            var sandbox = CreateSandbox();
            var sPolity = sandbox.GetPolity(1);
            sPolity.TreasurySilverDeben = 500f;
            var deltaRes = cmds.ExecuteCommand(sandbox, new ConstructCivicBuildingCommand(2, 1, 1, sandbox.Clock.CurrentDate, 2, "Delta Foundry", 120f)
            {
                SemanticBuildingKey = "foundry"
            });
            Assert.That(deltaRes.IsSuccess, Is.True);
            var deltaWs = sandbox.Workshops[sandbox.Workshops.Count - 1];
            Assert.That(deltaWs.SettlementId, Is.EqualTo(2u));
            Assert.That(deltaWs.KingdomId, Is.EqualTo(1u));
        }

        [Test]
        public void Test07_SemanticBuildingKey_ArabicTitles_And_ActionPreviewBuilderCosts()
        {
            var world = CreateGuided();
            var cmds = new CommandProcessor();
            var polity = world.GetPolity(1);
            polity.TreasurySilverDeben = 1000f;
            polity.GranaryGrainTons = 400f;

            world.Progression.UnlockFeature(FeatureUnlockId.ConstructionPanel);
            world.Progression.UnlockFeature(FeatureUnlockId.EducationAndResearch);
            world.Progression.UnlockFeature(FeatureUnlockId.CultureAndTemples);
            world.Progression.UnlockFeature(FeatureUnlockId.TradeAndMarkets);

            int granaryBefore = world.Progression.Counters.GranariesExpandedCount;
            int housingBefore = world.Progression.Counters.HousingBuiltCount;
            int foundryBefore = world.Progression.Counters.WorkshopsSupportedCount;
            int techBefore = world.Progression.Counters.TechsAdoptedCount;
            int templeBefore = world.Progression.Counters.TemplesFoundedCount;
            int tradeBefore = world.Progression.Counters.TradeDispatchesCount;

            // Arabic localized Granary title + SemanticBuildingKey="granary" must NOT misclassify as BuiltHousing
            var arGranary = new ConstructCivicBuildingCommand(1, 1, 1, world.Clock.CurrentDate, 1, "صومعة الحبوب الملكية", 120f)
            {
                SemanticBuildingKey = "granary"
            };
            Assert.That(cmds.ExecuteCommand(world, arGranary).IsSuccess, Is.True);
            Assert.That(world.Progression.Counters.GranariesExpandedCount, Is.EqualTo(granaryBefore + 1));
            Assert.That(world.Progression.Counters.HousingBuiltCount, Is.EqualTo(housingBefore));

            // Arabic localized Foundry title + SemanticBuildingKey="foundry"
            var arFoundry = new ConstructCivicBuildingCommand(2, 1, 1, world.Clock.CurrentDate, 1, "مسبك البرونز", 180f)
            {
                SemanticBuildingKey = "foundry"
            };
            Assert.That(cmds.ExecuteCommand(world, arFoundry).IsSuccess, Is.True);
            Assert.That(world.Progression.Counters.WorkshopsSupportedCount, Is.EqualTo(foundryBefore + 1));

            // CommissionTechResearchCommand, FoundCulturalTempleCommand, DispatchGuidedCargoCommand signals
            Assert.That(cmds.ExecuteCommand(world, new CommissionTechResearchCommand(3, 1, 1, world.Clock.CurrentDate, 2, 80f)).IsSuccess, Is.True);
            Assert.That(world.Progression.Counters.TechsAdoptedCount, Is.EqualTo(techBefore + 1));

            Assert.That(cmds.ExecuteCommand(world, new FoundCulturalTempleCommand(4, 1, 1, world.Clock.CurrentDate, 1, "معبد آمون", 160f)).IsSuccess, Is.True);
            Assert.That(world.Progression.Counters.TemplesFoundedCount, Is.EqualTo(templeBefore + 1));

            Assert.That(cmds.ExecuteCommand(world, new DispatchGuidedCargoCommand(5, 1, 1, world.Clock.CurrentDate, 1, 3, CommodityType.GrainEmmerWheat, 220f, TransportMode.CoastalMerchantGalley, 25f, 540f, 0.05f)).IsSuccess, Is.True);
            Assert.That(world.Progression.Counters.TradeDispatchesCount, Is.EqualTo(tradeBefore + 1));

            // ActionPreviewBuilder exact costs
            var templePrev = ActionPreviewBuilder.Build(world, 1, new FoundCulturalTempleCommand(0, 1, 1, world.Clock.CurrentDate, 1, "Temple", 160f), "Temple", "", "", "~30d");
            Assert.That(templePrev.SilverCost, Is.EqualTo(160f).Within(0.01f));

            var festPrev = ActionPreviewBuilder.Build(world, 1, new SponsorReligiousFestivalCommand(0, 1, 1, world.Clock.CurrentDate, 1, 110f), "Festival", "", "", "~7d");
            Assert.That(festPrev.SilverCost, Is.EqualTo(110f).Within(0.01f));

            var cargoPrev = ActionPreviewBuilder.Build(world, 1, new DispatchGuidedCargoCommand(0, 1, 1, world.Clock.CurrentDate, 1, 3, CommodityType.GrainEmmerWheat, 220f, TransportMode.CoastalMerchantGalley, 25f, 540f, 0.05f), "Cargo", "", "", "~15d");
            Assert.That(cargoPrev.SilverCost, Is.EqualTo(25f).Within(0.01f));
            Assert.That(cargoPrev.GrainCost, Is.EqualTo(220f).Within(0.01f));
            Assert.That(cargoPrev.SilverGain, Is.EqualTo(540f).Within(0.01f));

            var techPrev = ActionPreviewBuilder.Build(world, 1, new CommissionTechResearchCommand(0, 1, 1, world.Clock.CurrentDate, 6, 80f), "Tech", "", "", "~30d");
            Assert.That(techPrev.SilverCost, Is.EqualTo(80f).Within(0.01f));

            var recruitPrev = ActionPreviewBuilder.Build(world, 1, new RecruitSoldiersCommand(0, 1, 1, world.Clock.CurrentDate, 1, 25), "Recruit", "", "", "Immediate");
            Assert.That(recruitPrev.SilverCost, Is.EqualTo(100f).Within(0.01f));
            Assert.That(recruitPrev.IsValid, Is.False); // MilitaryDefense is locked in Guided!
        }
    }
}
