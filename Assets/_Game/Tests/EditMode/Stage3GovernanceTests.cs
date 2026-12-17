using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Presentation.Commands;
using Game.Presentation.Governance;
using Game.Presentation.Knowledge;
using Game.Presentation.UI;
using Game.Presentation.Views;
using Game.Presentation.World;
using Game.Simulation.Engines;
using Game.Simulation.Governance;
using Game.Simulation.Monuments;
using Game.Simulation.Politics;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Stage3GovernanceTests
    {
        private static SimulationWorld CreateScenarioWorld(ulong seed = 4242UL)
        {
            return BronzeAgeNileScenario.CreateDefault(seed);
        }

        #region Architectural Decoupling & Invariants

        [Test]
        public void Test01_Architecture_SimulationGovernanceDecoupledFromUnityEngine()
        {
            var governanceTypes = typeof(PlayerGovernanceSystem).Assembly.GetTypes()
                .Where(t => t.Namespace != null && t.Namespace.StartsWith("Game.Simulation.Governance"))
                .ToList();

            Assert.That(governanceTypes, Is.Not.Empty);

            foreach (var type in governanceTypes)
            {
                foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    Assert.That(method.ReturnType.Namespace?.StartsWith("UnityEngine") ?? false, Is.False,
                        $"Method {method.Name} on {type.Name} must not return UnityEngine type.");

                    foreach (var param in method.GetParameters())
                    {
                        Assert.That(param.ParameterType.Namespace?.StartsWith("UnityEngine") ?? false, Is.False,
                            $"Parameter {param.Name} on {method.Name} in {type.Name} must not be a UnityEngine type.");
                    }
                }

                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    Assert.That(field.FieldType.Namespace?.StartsWith("UnityEngine") ?? false, Is.False,
                        $"Field {field.Name} on {type.Name} must not be a UnityEngine type.");
                }
            }
        }

        #endregion

        #region Ruler Governance Profile & Friction Math

        [Test]
        public void Test02_RulerGovernanceProfile_MathAndFriction()
        {
            var profile = new RulerGovernanceProfile
            {
                KingdomId = 1,
                RulerName = "Nebmaatre Amenhotep III",
                RoyalDecreeAuthority = 0.85f,
                AdministrativeReach = 0.70f,
                DynasticLegitimacy = 0.90f
            };

            // Capital distance 0 km
            float capitalFriction = profile.CalculateProvincialFriction(0f);
            Assert.That(capitalFriction, Is.InRange(0.05f, 0.35f));

            // Distant nome 500 km
            float distantFriction = profile.CalculateProvincialFriction(500f);
            Assert.That(distantFriction, Is.GreaterThan(capitalFriction));
            Assert.That(distantFriction, Is.InRange(0.35f, 0.85f));

            // Implementation quality formula
            float highQuality = profile.CalculateImplementationQuality(officialCompetence: 0.90f, officialLoyalty: 0.90f, capitalFriction);
            float lowQuality = profile.CalculateImplementationQuality(officialCompetence: 0.30f, officialLoyalty: 0.30f, distantFriction);

            Assert.That(highQuality, Is.GreaterThan(lowQuality));
            Assert.That(highQuality, Is.InRange(0.60f, 1.0f));
            Assert.That(lowQuality, Is.InRange(0.10f, 0.60f));
        }

        #endregion

        #region Court Advisors & Portfolios

        [Test]
        public void Test03_CourtOfficials_AttributesAndPolicySupport()
        {
            var official = new GovernanceOfficial(
                1,
                "Maya",
                "Overseer of the Treasury",
                GovernancePortfolioType.TreasuryAndTaxation,
                competence: 0.85f,
                loyalty: 0.80f,
                integrity: 0.70f,
                AdvisorPersonalityTrait.PragmaticTechnocrat,
                factionId: 1,
                experienceYears: 18
            );

            Assert.That(official.IsAssigned, Is.True);
            Assert.That(official.AssignedPortfolio, Is.EqualTo(GovernancePortfolioType.TreasuryAndTaxation));

            // Support evaluation
            float support = official.EvaluatePolicySupport("ExpandCanals", costsTreasury: true, benefitsMilitary: false, benefitsPriesthood: false);
            Assert.That(support, Is.InRange(-1.0f, 1.0f));

            // Embezzlement loss
            float loss = official.CalculateEmbezzlementLoss(100f);
            Assert.That(loss, Is.GreaterThan(0f)); // Integrity is 0.70 (< 0.85), so minor leakage occurs
            Assert.That(loss, Is.LessThan(25f));

            // Honest official has 0 leakage
            var honest = new GovernanceOfficial(2, "Ramose", "Grand Vizier", GovernancePortfolioType.None, 0.9f, 0.9f, 0.95f, AdvisorPersonalityTrait.HonestAdministrator);
            Assert.That(honest.CalculateEmbezzlementLoss(100f), Is.EqualTo(0f));
        }

        [Test]
        public void Test04_Officials_PortfolioAssignmentAndDismissal()
        {
            var gov = new PlayerGovernanceSystem(1);

            var ramose = gov.Officials.First(o => o.Name == "Ramose");
            Assert.That(ramose.AssignedPortfolio, Is.EqualTo(GovernancePortfolioType.None));

            // Assign portfolio
            gov.AssignPortfolio(ramose.OfficialId, GovernancePortfolioType.ForeignAffairsAndDiplomacy);
            Assert.That(ramose.AssignedPortfolio, Is.EqualTo(GovernancePortfolioType.ForeignAffairsAndDiplomacy));
            Assert.That(gov.GetOfficialByPortfolio(GovernancePortfolioType.ForeignAffairsAndDiplomacy), Is.SameAs(ramose));

            // Dismiss official
            gov.DismissOfficial(ramose.OfficialId);
            Assert.That(ramose.AssignedPortfolio, Is.EqualTo(GovernancePortfolioType.None));
        }

        #endregion

        #region Emergent Situation Scanner

        [Test]
        public void Test05_EmergentSituations_FamineAndSubsistenceScanning()
        {
            var world = CreateScenarioWorld(201UL);
            var gov = world.Governance;

            // Initially well-fed
            gov.StepMonthly(world, world.Clock.CurrentDate);

            // Artificially deplete grain in settlement 1 and polity granary
            world.GetPolity(1).GranaryGrainTons = 50f;
            var s = world.GetSettlement(1);
            var mkt = world.GetMarket(s.AssociatedMarketId);
            if (mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec))
            {
                grainRec.CurrentStock = 1.0f; // Critical famine level
                mkt.UpdateRecord(grainRec);
            }

            gov.StepMonthly(world, world.Clock.CurrentDate);

            var famineSit = gov.ActiveSituations.FirstOrDefault(sit => sit.Category == SituationCategory.FamineAndSubsistence);
            Assert.That(famineSit, Is.Not.Null, "SituationScanner should surface famine situation when grain stock is critically low.");
            Assert.That(famineSit.Severity, Is.EqualTo(SituationSeverity.SevereCrisis));
            Assert.That(famineSit.RootCauses, Is.Not.Empty);

            // Test resolution
            bool resolved = gov.ResolveSituation(famineSit.SituationId);
            Assert.That(resolved, Is.True);
            Assert.That(famineSit.IsResolved, Is.True);
        }

        [Test]
        public void Test06_EmergentSituations_EpidemicAndSanitationScanning()
        {
            var world = CreateScenarioWorld(202UL);
            var gov = world.Governance;

            // Artificially degrade health in settlement 1
            var health = world.Health.GetOrCreateSettlementHealth(1);
            health.OverallHealthScore = 0.40f;

            gov.StepMonthly(world, world.Clock.CurrentDate);

            var healthSit = gov.ActiveSituations.FirstOrDefault(sit => sit.Category == SituationCategory.EpidemicAndSanitation);
            Assert.That(healthSit, Is.Not.Null, "SituationScanner should surface epidemic situation when health score is severely depressed.");
            Assert.That(healthSit.Severity, Is.EqualTo(SituationSeverity.SevereCrisis));
        }

        #endregion

        #region Active Edicts & Time Progression

        [Test]
        public void Test07_ActiveEdict_TimeProgressedExecution()
        {
            var gov = new PlayerGovernanceSystem(1);

            bool callbackFired = false;
            var edict = gov.RegisterEdict(
                commandId: 101,
                actionName: "AuthorizeIrrigationCanal",
                targetEntityId: 1,
                parameterValue: 50f,
                issuedDate: new HistoricalDate(1350, 1, 1),
                requiredDays: 5,
                implementationQuality: 0.85f
            );
            edict.OnCompletionCallback = e => callbackFired = true;

            Assert.That(edict.Status, Is.EqualTo(ImplementationStatus.InProgress));
            Assert.That(edict.Progress01, Is.EqualTo(0f));

            // Step 4 days
            for (int d = 0; d < 4; d++) edict.StepDaily();
            Assert.That(edict.ElapsedDays, Is.EqualTo(4));
            Assert.That(edict.IsFinished, Is.False);
            Assert.That(callbackFired, Is.False);

            // Step 5th day -> finishes
            edict.StepDaily();
            Assert.That(edict.ElapsedDays, Is.EqualTo(5));
            Assert.That(edict.IsFinished, Is.True);
            Assert.That(edict.Status, Is.EqualTo(ImplementationStatus.FullImplementation));
            Assert.That(callbackFired, Is.True);
        }

        #endregion

        #region Command Layer Multi-Domain Execution

        [Test]
        public void Test08_Commands_MultiDomainValidationAndExecution()
        {
            var world = CreateScenarioWorld(301UL);
            var processor = new CommandProcessor();

            // 1. Economy
            var taxCmd = new SetTaxPolicyCommand(1, 1, 1, world.Clock.CurrentDate, 1, 0.15f);
            var resTax = processor.ExecuteCommand(world, taxCmd);
            Assert.That(resTax.IsSuccess, Is.True);
            Assert.That(world.GetMarket(1).TransactionTaxRate, Is.EqualTo(0.15f));

            // 2. Agriculture: Emergency grain release
            float initGranary = world.GetPolity(1).GranaryGrainTons;
            var grainCmd = new EmergencyGrainReleaseCommand(2, 1, 1, world.Clock.CurrentDate, 1, 25f);
            var resGrain = processor.ExecuteCommand(world, grainCmd);
            Assert.That(resGrain.IsSuccess, Is.True);
            Assert.That(world.GetPolity(1).GranaryGrainTons, Is.EqualTo(initGranary - 25f));

            // 3. Infrastructure: Commission canal
            float initTreasury = world.GetPolity(1).TreasurySilverDeben;
            var canalCmd = new CommissionCanalCommand(3, 1, 1, world.Clock.CurrentDate, 1, 10f, 30f);
            var resCanal = processor.ExecuteCommand(world, canalCmd);
            Assert.That(resCanal.IsSuccess, Is.True);
            Assert.That(world.GetPolity(1).TreasurySilverDeben, Is.EqualTo(initTreasury - 30f));

            // 4. Health: Enact quarantine
            var quarCmd = new EnactQuarantineCommand(4, 1, 1, world.Clock.CurrentDate, 1, true);
            var resQuar = processor.ExecuteCommand(world, quarCmd);
            Assert.That(resQuar.IsSuccess, Is.True);

            // 5. Politics: Appoint official
            var apptCmd = new AppointGovernanceOfficialCommand(5, 1, 1, world.Clock.CurrentDate, 1, GovernancePortfolioType.ForeignAffairsAndDiplomacy);
            var resAppt = processor.ExecuteCommand(world, apptCmd);
            Assert.That(resAppt.IsSuccess, Is.True);
            Assert.That(world.Governance.Officials.First(o => o.OfficialId == 1).AssignedPortfolio, Is.EqualTo(GovernancePortfolioType.ForeignAffairsAndDiplomacy));
        }

        [Test]
        public void Test09_Commands_AuthorityValidationRejection()
        {
            var world = CreateScenarioWorld(302UL);
            var processor = new CommandProcessor();

            // Depress ruler decree authority to 0.10
            world.Governance.Ruler.RoyalDecreeAuthority = 0.10f;

            // Propose monument project requiring 0.60 authority
            var monCmd = new ProposeMonumentProjectCommand(
                1, 1, 1, world.Clock.CurrentDate,
                "Colossi of Memnon",
                MonumentCategory.RoyalPolitical,
                "TempleComplex",
                1, 1,
                ProjectSponsorType.SovereignRuler,
                Complexity: 3.5f,
                Engineering: EngineeringDiscipline.StructuralMasonry,
                AllocatedBudgetDeben: 50f
            );

            var res = processor.ExecuteCommand(world, monCmd);
            Assert.That(res.IsSuccess, Is.False);
            Assert.That(res.Status, Is.EqualTo(CommandStatus.InsufficientAuthority));
        }

        #endregion

        #region Decision Preview & Fog of Knowledge

        [Test]
        public void Test10_DecisionPreviewService_ComprehensiveBreakdown()
        {
            var world = CreateScenarioWorld(401UL);
            var service = new DecisionPreviewService();

            var decision = new PlayerDecision
            {
                DecisionId = "DEC_TEST_CANAL",
                Title = "Excavate Irrigation Canal",
                Description = "Channel Nile floodwaters into agricultural zones.",
                Category = CommandCategory.Agriculture,
                RequiredAuthority = 0.30f,
                ImmediateCostDeben = 40f,
                ImmediateCostGrain = 10f,
                TargetEntityId = 1,
                RequiredPortfolio = GovernancePortfolioType.PublicWorksAndInfrastructure,
                EstimatedDaysToComplete = 30,
                CommandFactory = (id, date) => new AuthorizeIrrigationCanalCommand(id, 1, 1, date, 1, 40f)
            };

            var preview = service.EvaluateDecision(world, decision);

            Assert.That(preview.IsValid, Is.True);
            Assert.That(preview.Status, Is.EqualTo(CommandStatus.Success));
            Assert.That(preview.KnownEffects, Is.Not.Empty);
            Assert.That(preview.EstimatedEffects, Is.Not.Empty);
            Assert.That(preview.ImmediateCosts, Does.Contain("40 Silver Deben"));
            Assert.That(preview.ProjectedQuality, Is.InRange(0.1f, 1.0f));
            Assert.That(preview.ConfidenceLevel, Is.EqualTo(InformationConfidenceLevel.DirectObservation));
        }

        [Test]
        public void Test11_DecisionPreview_FogOfKnowledgeIntegration()
        {
            var world = CreateScenarioWorld(402UL);
            var fog = new FogOfKnowledgeManager { PlayerKingdomId = 1 };
            var service = new DecisionPreviewService(fog);

            // Settlement 2 belongs to Kingdom 2 (foreign territory)
            var decision = new PlayerDecision
            {
                DecisionId = "DEC_FOREIGN_TRADE",
                Title = "Establish Foreign Trade Outpost",
                Category = CommandCategory.Economy,
                RequiredAuthority = 0.20f,
                ImmediateCostDeben = 20f,
                TargetEntityId = 2,
                RequiredPortfolio = GovernancePortfolioType.TreasuryAndTaxation,
                CommandFactory = (id, date) => new EstablishMarketplaceCommand(id, 1, 1, date, 2, 20f)
            };

            var preview = service.EvaluateDecision(world, decision);
            Assert.That(preview.ConfidenceLevel, Is.Not.EqualTo(InformationConfidenceLevel.DirectObservation));
            Assert.That(preview.HiddenFactors, Is.Not.Empty);
        }

        #endregion

        #region Presenters & Presentation Integration

        [Test]
        public void Test12_PlayerGovernancePresenter_Lifecycle()
        {
            var world = CreateScenarioWorld(501UL);
            var presenter = new PlayerGovernancePresenter();

            bool eventFired = false;
            presenter.OnGovernanceUpdated += () => eventFired = true;

            presenter.Refresh(world);

            Assert.That(eventFired, Is.True);
            Assert.That(presenter.Ruler, Is.Not.Null);
            Assert.That(presenter.GetRulerTitleAndName(), Does.Contain("Nebmaatre Amenhotep III"));
            Assert.That(presenter.GetAuthoritySummary(), Does.Contain("Royal Decree Authority"));
            Assert.That(presenter.Officials, Is.Not.Empty);
            Assert.That(presenter.GetOfficialSummary(presenter.Officials[0]), Does.Contain("Ramose"));
        }

        [Test]
        public void Test13_SituationCenterPresenter_SelectionAndDecisions()
        {
            var world = CreateScenarioWorld(502UL);
            var presenter = new SituationCenterPresenter();

            // Depress grain stock to force situation
            world.GetPolity(1).GranaryGrainTons = 50f;
            var mkt = world.GetMarket(1);
            if (mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var rec))
            {
                rec.CurrentStock = 1.0f;
                mkt.UpdateRecord(rec);
            }
            world.Governance.StepMonthly(world, world.Clock.CurrentDate);

            presenter.Refresh(world);

            Assert.That(presenter.ActiveSituations, Is.Not.Empty);
            var sit = presenter.ActiveSituations.First(s => s.Category == SituationCategory.FamineAndSubsistence);
            presenter.SelectSituation(sit.SituationId);

            Assert.That(presenter.SelectedSituation, Is.SameAs(sit));
            Assert.That(presenter.GetSeverityBadge(sit.Severity), Is.Not.Empty);

            var decisions = presenter.GenerateDecisionsForSituation(sit, world);
            Assert.That(decisions, Is.Not.Empty);
            Assert.That(decisions[0].Title, Does.Contain("Grain"));
        }

        [Test]
        public void Test14_DecisionPreviewPresenter_ExecutionFlow()
        {
            var world = CreateScenarioWorld(503UL);
            var presenter = new DecisionPreviewPresenter();
            var processor = new CommandProcessor();

            var decision = new PlayerDecision
            {
                DecisionId = "DEC_TEST_TAX",
                Title = "Adjust Nile Grain Tariffs",
                Category = CommandCategory.Economy,
                RequiredAuthority = 0.20f,
                ImmediateCostDeben = 0f,
                TargetEntityId = 1,
                RequiredPortfolio = GovernancePortfolioType.TreasuryAndTaxation,
                CommandFactory = (id, date) => new AdjustTaxRateCommand(id, 1, 1, date, 1, 0.05f)
            };

            presenter.SetDecision(decision, world);

            Assert.That(presenter.CanExecute, Is.True);
            Assert.That(presenter.GetDecisionTitle(), Is.EqualTo("Adjust Nile Grain Tariffs"));
            Assert.That(presenter.GetValidityBadge(), Is.EqualTo("VALID ROYAL EDICT"));

            float oldTax = world.GetMarket(1).TransactionTaxRate;
            var result = presenter.ExecuteDecision(processor, world);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(world.GetMarket(1).TransactionTaxRate, Is.EqualTo(oldTax + 0.05f));
        }

        [Test]
        public void Test15_CivilizationPresentationRoot_GovernanceIntegration()
        {
            var world = CreateScenarioWorld(504UL);
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);

            Assert.That(root.Governance, Is.Not.Null);
            Assert.That(root.Situations, Is.Not.Null);
            Assert.That(root.DecisionPreview, Is.Not.Null);

            Assert.That(root.Governance.Ruler, Is.Not.Null);
            Assert.That(root.Governance.Officials, Is.Not.Empty);

            // Step clock day and verify presenter syncs
            world.StepDay();
            root.Update(0.1f);

            Assert.That(root.Governance.Ruler, Is.SameAs(world.Governance.Ruler));
        }

        #endregion

        #region Save / Load Lossless Serialization

        [Test]
        public void Test16_SaveLoadSerialization_LosslessGovernanceParity()
        {
            var world1 = CreateScenarioWorld(601UL);

            // Mutate governance profile
            world1.Governance.Ruler.RoyalDecreeAuthority = 0.77f;
            world1.Governance.Ruler.AdministrativeReach = 0.82f;
            world1.Governance.Ruler.DynasticLegitimacy = 0.95f;

            // Reassign official
            world1.Governance.AssignPortfolio(1, GovernancePortfolioType.ForeignAffairsAndDiplomacy);

            // Register active edict
            var edict = world1.Governance.RegisterEdict(
                1001, "AuthorizeIrrigationCanal", 1, 50f, world1.Clock.CurrentDate, 20, 0.88f);
            for (int i = 0; i < 5; i++) edict.StepDaily();

            // Save state
            var saveData = SaveLoadCoordinator.Save(world1);

            Assert.That(saveData.RulerGovernance, Is.Not.Null);
            Assert.That(saveData.RulerGovernance.RoyalDecreeAuthority, Is.EqualTo(0.77f));
            Assert.That(saveData.RulerGovernance.AdministrativeReach, Is.EqualTo(0.82f));
            Assert.That(saveData.ActiveEdicts, Has.Count.EqualTo(1));
            Assert.That(saveData.ActiveEdicts[0].ElapsedDays, Is.EqualTo(5));

            // Restore into fresh world
            var world2 = new SimulationWorld(601UL, new HistoricalDate(1350, 1, 1));
            SaveLoadCoordinator.Restore(world2, saveData);

            Assert.That(world2.Governance.Ruler.RoyalDecreeAuthority, Is.EqualTo(0.77f));
            Assert.That(world2.Governance.Ruler.AdministrativeReach, Is.EqualTo(0.82f));
            Assert.That(world2.Governance.Ruler.DynasticLegitimacy, Is.EqualTo(0.95f));

            var restoredRamose = world2.Governance.Officials.First(o => o.OfficialId == 1);
            Assert.That(restoredRamose.AssignedPortfolio, Is.EqualTo(GovernancePortfolioType.ForeignAffairsAndDiplomacy));

            Assert.That(world2.Governance.ActiveEdicts, Has.Count.EqualTo(1));
            Assert.That(world2.Governance.ActiveEdicts[0].ElapsedDays, Is.EqualTo(5));
            Assert.That(world2.Governance.ActiveEdicts[0].ImplementationQuality, Is.EqualTo(0.88f));
        }

        #endregion

        #region Deterministic Replay

        [Test]
        public void Test17_DeterministicReplay_IdenticalGovernanceCommandStreams()
        {
            var worldA = CreateScenarioWorld(701UL);
            var worldB = CreateScenarioWorld(701UL);
            var procA = new CommandProcessor();
            var procB = new CommandProcessor();

            // Run identical commands across 30 days
            for (int day = 0; day < 30; day++)
            {
                if (day == 5)
                {
                    var cmdA = new SetTaxPolicyCommand(100, 1, 1, worldA.Clock.CurrentDate, 1, 0.14f);
                    var cmdB = new SetTaxPolicyCommand(100, 1, 1, worldB.Clock.CurrentDate, 1, 0.14f);
                    procA.ExecuteCommand(worldA, cmdA);
                    procB.ExecuteCommand(worldB, cmdB);
                }
                if (day == 12)
                {
                    var cmdA = new EmergencyGrainReleaseCommand(101, 1, 1, worldA.Clock.CurrentDate, 1, 30f);
                    var cmdB = new EmergencyGrainReleaseCommand(101, 1, 1, worldB.Clock.CurrentDate, 1, 30f);
                    procA.ExecuteCommand(worldA, cmdA);
                    procB.ExecuteCommand(worldB, cmdB);
                }

                worldA.StepDay();
                worldB.StepDay();
            }

            Assert.That(worldA.GetPolity(1).GranaryGrainTons, Is.EqualTo(worldB.GetPolity(1).GranaryGrainTons));
            Assert.That(worldA.GetMarket(1).TransactionTaxRate, Is.EqualTo(worldB.GetMarket(1).TransactionTaxRate));
            Assert.That(worldA.Governance.Ruler.RoyalDecreeAuthority, Is.EqualTo(worldB.Governance.Ruler.RoyalDecreeAuthority));
            Assert.That(worldA.Governance.ActiveEdicts.Count, Is.EqualTo(worldB.Governance.ActiveEdicts.Count));
        }

        #endregion

        #region End-to-End Historical Gameplay Scenario

        [Test]
        public void Test18_EndToEndHistoricalGovernanceScenario()
        {
            // Scenario: Pharaoh Amenhotep III confronts an emergent food deficit in Memphis.
            var world = CreateScenarioWorld(801UL);
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);

            // Step 1: Pharaoh inspects kingdom state & officials
            Assert.That(root.Governance.Ruler.RulerName, Is.EqualTo("Nebmaatre Amenhotep III"));
            var vizier = root.Governance.Officials.First(o => o.Name == "Ramose");
            Assert.That(vizier.Competence, Is.GreaterThan(0.80f));

            // Step 2: Emergent situation arises in settlement 1
            world.GetPolity(1).GranaryGrainTons = 100f;
            var market = world.GetMarket(1);
            if (market.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec))
            {
                grainRec.CurrentStock = 5.0f; // Critical shortage
                grainRec.LastSpotPrice = 4.5f; // Price inflation
                market.UpdateRecord(grainRec);
            }
            world.Governance.StepMonthly(world, world.Clock.CurrentDate);
            root.Situations.Refresh(world);

            Assert.That(root.Situations.ActiveSituations, Is.Not.Empty);
            var famine = root.Situations.ActiveSituations.First(s => s.Category == SituationCategory.FamineAndSubsistence);
            root.Situations.SelectSituation(famine.SituationId);

            // Step 3: Situation Center presents tailored statecraft choices
            var decisions = root.Situations.GenerateDecisionsForSituation(famine, world);
            Assert.That(decisions, Is.Not.Empty);
            var grainRelief = decisions.First(d => d.Title.Contains("Grain Dispersal"));

            // Step 4: Decision Preview assesses causal impacts
            root.DecisionPreview.SetDecision(grainRelief, world);
            Assert.That(root.DecisionPreview.CanExecute, Is.True);
            Assert.That(root.DecisionPreview.CurrentPreview.ImmediateCosts, Does.Contain("50 Tons Grain"));

            float preGranary = world.GetPolity(1).GranaryGrainTons;

            // Step 5: Royal Seal Affixed — Execute decision through command pipeline
            var execResult = root.DecisionPreview.ExecuteDecision(root.Commands, world);
            Assert.That(execResult.IsSuccess, Is.True);

            // Step 6: Verify causal downstream impacts in simulation
            float postGranary = world.GetPolity(1).GranaryGrainTons;
            Assert.That(postGranary, Is.EqualTo(preGranary - 50f), "Royal granary must decrease by exact grain dispersal amount.");

            market.TryGetRecord(CommodityType.GrainEmmerWheat, out var updatedGrain);
            Assert.That(updatedGrain.CurrentStock, Is.GreaterThan(5.0f), "Market stock must be replenished.");
            Assert.That(updatedGrain.LastSpotPrice, Is.LessThan(4.5f), "Grain spot price must cool following emergency dispersal.");

            // Step 7: Chronicle records permanent historical memory of pharaonic relief
            bool hasReliefRecord = world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.AidReliefDelivered);
            Assert.That(hasReliefRecord, Is.True, "Chronicle must record pharaonic emergency grain relief event.");

            // Step 8: Situation is successfully resolved
            world.Governance.ResolveSituation(famine.SituationId);
            Assert.That(famine.IsResolved, Is.True);
        }

        #endregion
    }
}
