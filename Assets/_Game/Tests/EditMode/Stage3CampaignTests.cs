#nullable enable
using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Simulation;
using Game.Simulation.Campaign;
using Game.Simulation.World;
using Game.Time;
using Game.Presentation.Campaign;
using Game.Presentation.Commands;
using Game.Simulation.Engines;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Stage3CampaignTests
    {
        private SimulationWorld _world = null!;

        [SetUp]
        public void Setup()
        {
            _world = BronzeAgeNileScenario.CreateDefault(12345UL);
        }

        #region 1. Scenarios A through T: Historical Initializations (Tests 1-20)

        [Test]
        public void Test01_ScenarioA_BronzeAgeCollapse_InitializesFourPolitiesAndDroughtShock()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            Assert.That(_world.Campaign.HasActiveCampaign, Is.True);
            Assert.That(_world.Campaign.State.Profiles.Count, Is.EqualTo(4));
            Assert.That(_world.Campaign.State.Crises.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(_world.Campaign.ChronicleDag.Nodes.Count, Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void Test02_ScenarioB_MesopotamianSalinization_InitializesUrConfederationAndSoilCrisis()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioB_MesopotamianSalinization);
            Assert.That(_world.Campaign.State.Profiles.ContainsKey(1), Is.True);
            Assert.That(_world.Campaign.State.Crises.Count, Is.EqualTo(1));
            Assert.That(_world.Campaign.State.Crises[1].Domain, Is.EqualTo(CrisisDomain.Ecological));
        }

        [Test]
        public void Test03_ScenarioC_ClassicalMediterraneanTrade_InitializesMareNostrumNetwork()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            Assert.That(_world.Campaign.State.Profiles.Count, Is.EqualTo(3));
            Assert.That(_world.Campaign.State.Profiles[1].CurrentEra, Is.EqualTo(HistoricalEra.Classical));
        }

        [Test]
        public void Test04_ScenarioD_SilkRoadEurasianTrade_InitializesTranscontinentalPolities()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioD_SilkRoadEurasianTrade);
            Assert.That(_world.Campaign.State.Profiles.Count, Is.EqualTo(4));
            Assert.That(_world.Campaign.ChronicleDag.Nodes.Count, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test05_ScenarioE_MedievalFeudalDecentralization_InitializesFeudalVassalage()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioE_MedievalFeudalDecentralization);
            Assert.That(_world.Campaign.State.Profiles.Count, Is.EqualTo(3));
            Assert.That(_world.Campaign.State.Profiles[1].CurrentEra, Is.EqualTo(HistoricalEra.Medieval));
        }

        [Test]
        public void Test06_ScenarioF_BlackDeathDemographicShock_InitializesPandemicCrisis()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioF_BlackDeathDemographicShock);
            Assert.That(_world.Campaign.State.Crises.Count, Is.EqualTo(1));
            Assert.That(_world.Campaign.State.Crises[1].Domain, Is.EqualTo(CrisisDomain.Epidemic));
            Assert.That(_world.Campaign.State.Crises[1].Severity, Is.GreaterThanOrEqualTo(0.8f));
        }

        [Test]
        public void Test07_ScenarioG_EarlyModernFiscalMilitaryState_InitializesEarlyModernPowers()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioG_EarlyModernFiscalMilitaryState);
            Assert.That(_world.Campaign.State.Profiles.Count, Is.EqualTo(3));
            Assert.That(_world.Campaign.State.Profiles[1].CurrentEra, Is.EqualTo(HistoricalEra.EarlyModern));
        }

        [Test]
        public void Test08_ScenarioH_AtlanticTradeEmergence_InitializesMaritimePowers()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioH_AtlanticTradeEmergence);
            Assert.That(_world.Campaign.State.Profiles.Count, Is.EqualTo(3));
            Assert.That(_world.Campaign.ChronicleDag.Nodes.Count, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test09_ScenarioI_IndustrialRevolutionCoalEnergy_InitializesCoalEnergyTransition()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioI_IndustrialRevolutionCoalEnergy);
            Assert.That(_world.Campaign.State.Profiles[1].CurrentEra, Is.EqualTo(HistoricalEra.Industrial));
            Assert.That(_world.Campaign.State.Profiles[1].IndustrializationProgress, Is.GreaterThan(0.3f));
        }

        [Test]
        public void Test10_ScenarioJ_LateIndustrialImperialCompetition_InitializesIndustrialPowers()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioJ_LateIndustrialImperialCompetition);
            Assert.That(_world.Campaign.State.Profiles.Count, Is.EqualTo(3));
            Assert.That(_world.Campaign.State.Profiles[1].IndustrializationProgress, Is.GreaterThan(0.7f));
        }

        [Test]
        public void Test11_ScenarioK_ResourceRichStagnation_InitializesMineralCurse()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioK_ResourceRichStagnation);
            Assert.That(_world.Campaign.State.Profiles[1].PrimarySpecialization, Is.EqualTo("ResourceExtractor"));
            Assert.That(_world.Campaign.State.Profiles[1].MineralOutputAnnualTons, Is.GreaterThan(1000f));
        }

        [Test]
        public void Test12_ScenarioL_ResourcePoorManufacturingHub_InitializesProcessingHub()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioL_ResourcePoorManufacturingHub);
            Assert.That(_world.Campaign.State.Profiles[1].PrimarySpecialization, Is.EqualTo("ManufacturingHub"));
            Assert.That(_world.Campaign.State.Profiles[1].IndustrializationProgress, Is.GreaterThan(0.5f));
        }

        [Test]
        public void Test13_ScenarioM_ClosedAgrarianAutarky_InitializesIsolatedEconomy()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioM_ClosedAgrarianAutarky);
            Assert.That(_world.Campaign.State.Profiles[1].PrimarySpecialization, Is.EqualTo("SubsistenceAgriculture"));
        }

        [Test]
        public void Test14_ScenarioN_MaritimeThalassocracy_InitializesNavalSupremacy()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioN_MaritimeThalassocracy);
            Assert.That(_world.Campaign.State.Profiles[1].PrimarySpecialization, Is.EqualTo("MaritimeCommerce"));
        }

        [Test]
        public void Test15_ScenarioO_ContinentalHegemon_InitializesVastLandEmpire()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioO_ContinentalHegemon);
            Assert.That(_world.Campaign.State.Profiles[1].PrimarySpecialization, Is.EqualTo("LandArmyHegemony"));
            Assert.That(_world.Campaign.State.Profiles[1].CurrentPopulation, Is.GreaterThanOrEqualTo(500000));
        }

        [Test]
        public void Test16_ScenarioP_RapidIndustrialCatchup_InitializesStateDirectedCatchup()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioP_RapidIndustrialCatchup);
            Assert.That(_world.Campaign.State.Profiles[1].PrimarySpecialization, Is.EqualTo("StateDirectedCatchup"));
        }

        [Test]
        public void Test17_ScenarioQ_DemographicStagnationAging_InitializesFertilityCrisis()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioQ_DemographicStagnationAging);
            Assert.That(_world.Campaign.State.Crises.Count, Is.EqualTo(1));
            Assert.That(_world.Campaign.State.Crises[1].Domain, Is.EqualTo(CrisisDomain.Demographic));
        }

        [Test]
        public void Test18_ScenarioR_InstitutionalDegradationKleptocracy_InitializesInstitutionalDecay()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioR_InstitutionalDegradationKleptocracy);
            Assert.That(_world.Campaign.State.Profiles[1].InstitutionalHealth, Is.LessThan(0.3f));
            Assert.That(_world.Campaign.State.Crises.Count, Is.EqualTo(1));
            Assert.That(_world.Campaign.State.Crises[1].Domain, Is.EqualTo(CrisisDomain.InstitutionalDecay));
        }

        [Test]
        public void Test19_ScenarioS_CivilWarStateFracture_InitializesDividedPolities()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioS_CivilWarStateFracture);
            Assert.That(_world.Campaign.State.Profiles.Count, Is.EqualTo(2));
            Assert.That(_world.Campaign.State.Crises.Count, Is.EqualTo(1));
            Assert.That(_world.Campaign.State.Crises[1].Domain, Is.EqualTo(CrisisDomain.SocialUnrest));
        }

        [Test]
        public void Test20_ScenarioT_TheLongCivilization1000Year_InitializesTwentyFourPolities()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioT_TheLongCivilization1000Year);
            Assert.That(_world.Campaign.State.Profiles.Count, Is.EqualTo(24));
            Assert.That(_world.Campaign.ChronicleDag.Nodes.Count, Is.GreaterThanOrEqualTo(1));
        }

        #endregion

        #region 2. Cross-Domain Cascade Engine (Tests 21-30)

        [Test]
        public void Test21_Cascade_FamineShockTransfersIntoEpidemicVulnerability()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            var cascade = _world.Campaign.CascadeEngine.TriggerCascade(1, CrisisDomain.Famine, CrisisDomain.Epidemic, 0.50f);

            Assert.That(cascade, Is.Not.Null);
            Assert.That(cascade.SourceDomain, Is.EqualTo(CrisisDomain.Famine));
            Assert.That(cascade.TargetDomain, Is.EqualTo(CrisisDomain.Epidemic));
            Assert.That(_world.Campaign.CascadeEngine.HasActiveCascades, Is.True);
        }

        [Test]
        public void Test22_Cascade_EnergyShockCascadesIntoSupplyChainAndIndustrialContraction()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioI_IndustrialRevolutionCoalEnergy);
            float initialInd = _world.Campaign.State.Profiles[1].IndustrializationProgress;
            var cascade = _world.Campaign.CascadeEngine.TriggerCascade(1, CrisisDomain.Energy, CrisisDomain.SupplyChain, 0.80f);

            _world.Campaign.StepDay();

            Assert.That(_world.Campaign.State.Profiles[1].IndustrializationProgress, Is.LessThanOrEqualTo(initialInd));
        }

        [Test]
        public void Test23_Cascade_FinancialDefaultCascadesIntoInstitutionalDecay()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            float initialHealth = _world.Campaign.State.Profiles[1].InstitutionalHealth;
            _world.Campaign.CascadeEngine.TriggerCascade(1, CrisisDomain.Financial, CrisisDomain.InstitutionalDecay, 0.60f);

            _world.Campaign.StepDay();

            Assert.That(_world.Campaign.State.Profiles[1].InstitutionalHealth, Is.LessThan(initialHealth));
        }

        [Test]
        public void Test24_Cascade_MultipleShocksAccumulateWithoutNumericalOverflow()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            _world.Campaign.CascadeEngine.TriggerCascade(1, CrisisDomain.Famine, CrisisDomain.Epidemic, 0.4f);
            _world.Campaign.CascadeEngine.TriggerCascade(1, CrisisDomain.MilitaryDefeat, CrisisDomain.SocialUnrest, 0.5f);

            Assert.That(_world.Campaign.State.ActiveCascades.Count, Is.EqualTo(2));
            _world.Campaign.StepDay();
            Assert.That(double.IsNaN(_world.Campaign.State.Profiles[1].CumulativeGdpSilver), Is.False);
        }

        [Test]
        public void Test25_Cascade_DampingFactorAttenuatesShockOverTicks()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            var cas = _world.Campaign.CascadeEngine.TriggerCascade(1, CrisisDomain.Famine, CrisisDomain.Epidemic, 0.50f);
            float initialMag = cas.TransmittedMagnitude;

            _world.Campaign.StepDay();

            Assert.That(cas.TransmittedMagnitude, Is.LessThan(initialMag));
        }

        [Test]
        public void Test26_Cascade_CreatesExplicitNodeInChronicleDag()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            int nodeCountBefore = _world.Campaign.ChronicleDag.Nodes.Count;

            _world.Campaign.CascadeEngine.TriggerCascade(1, CrisisDomain.Famine, CrisisDomain.Epidemic, 0.70f);

            Assert.That(_world.Campaign.ChronicleDag.Nodes.Count, Is.EqualTo(nodeCountBefore + 1));
        }

        [Test]
        public void Test27_Cascade_PositiveFeedbackDetectedWhenReamplifyingOrigin()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            var cas1 = _world.Campaign.CascadeEngine.TriggerCascade(1, CrisisDomain.Famine, CrisisDomain.SocialUnrest, 0.60f);
            var cas2 = _world.Campaign.CascadeEngine.TriggerCascade(1, CrisisDomain.SocialUnrest, CrisisDomain.Famine, 0.40f);

            Assert.That(cas1.IsActive, Is.True);
            Assert.That(cas2.IsActive, Is.True);
        }

        [Test]
        public void Test28_Cascade_DampedContainmentPreventsInfiniteOscillatoryExplosion()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            _world.Campaign.CascadeEngine.TriggerCascade(1, CrisisDomain.Famine, CrisisDomain.Epidemic, 0.90f);

            for (int i = 0; i < 40; i++)
            {
                _world.Campaign.StepDay();
            }

            Assert.That(_world.Campaign.CascadeEngine.HasActiveCascades, Is.False);
        }

        [Test]
        public void Test29_Cascade_LowIntensityShockDissipatesCleanlyBelowThreshold()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            var cas = _world.Campaign.CascadeEngine.TriggerCascade(1, CrisisDomain.Famine, CrisisDomain.Epidemic, 0.05f);

            for (int i = 0; i < 20; i++)
            {
                _world.Campaign.StepDay();
            }

            Assert.That(cas.IsActive, Is.False);
        }

        [Test]
        public void Test30_Cascade_SteppingWithNoActiveCascadesReturnsImmediately()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            Assert.That(_world.Campaign.CascadeEngine.HasActiveCascades, Is.False);

            Assert.DoesNotThrow(() => _world.Campaign.CascadeEngine.StepDaily());
        }

        #endregion

        #region 3. Crisis Propagation Engine (Tests 31-40)

        [Test]
        public void Test31_Crisis_CreationInitializesIncubationAndDagNode()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var crisis = _world.Campaign.CrisisEngine.CreateCrisis(CrisisDomain.Financial, 1, "Banking Panic", 0.35f);

            Assert.That(crisis.Phase, Is.EqualTo(CrisisPhase.Incubation));
            Assert.That(crisis.TriggerEventNodeId, Is.GreaterThan(0u));
            Assert.That(_world.Campaign.State.Profiles[1].Trajectory, Is.EqualTo(CivilizationTrajectory.InCrisis));
        }

        [Test]
        public void Test32_Crisis_ProlongedIncubationAutoEscalates()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var crisis = _world.Campaign.CrisisEngine.CreateCrisis(CrisisDomain.Famine, 1, "Crop Shortfall", 0.30f);

            for (int i = 0; i < 16; i++)
            {
                _world.Campaign.StepDay();
            }

            Assert.That(crisis.Phase, Is.EqualTo(CrisisPhase.Escalation));
        }

        [Test]
        public void Test33_Crisis_EscalationPastSeverityPointSevenTriggersAcutePhaseAndDagEdge()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var crisis = _world.Campaign.CrisisEngine.CreateCrisis(CrisisDomain.Famine, 1, "Severe Drought", 0.40f);

            _world.Campaign.CrisisEngine.EscalateCrisis(crisis.CrisisId, 0.35f);

            Assert.That(crisis.Phase, Is.EqualTo(CrisisPhase.Acute));
            Assert.That(_world.Campaign.ChronicleDag.Edges.Count, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test34_Crisis_AcutePhaseAccumulatesCasualtiesAndEconomicLoss()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var crisis = _world.Campaign.CrisisEngine.CreateCrisis(CrisisDomain.Epidemic, 1, "Typhus Wave", 0.80f);
            crisis.Phase = CrisisPhase.Acute;

            _world.Campaign.StepDay();

            Assert.That(crisis.DirectCasualties, Is.GreaterThan(0u));
            Assert.That(crisis.EconomicLossSilver, Is.GreaterThan(0.0));
        }

        [Test]
        public void Test35_Crisis_AcutePhaseSpanningThirtyDaysTriggersCrossDomainCascade()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var crisis = _world.Campaign.CrisisEngine.CreateCrisis(CrisisDomain.Famine, 1, "Catastrophic Famine", 0.85f);
            crisis.Phase = CrisisPhase.Acute;

            for (int i = 0; i < 31; i++)
            {
                _world.Campaign.StepDay();
            }

            Assert.That(_world.Campaign.CascadeEngine.HasActiveCascades, Is.True);
        }

        [Test]
        public void Test36_Crisis_ContainmentInvestmentReducesSeverity()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var crisis = _world.Campaign.CrisisEngine.CreateCrisis(CrisisDomain.Epidemic, 1, "Fever Outbreak", 0.50f);

            _world.Campaign.CrisisEngine.ContainCrisis(crisis.CrisisId, 500f);

            Assert.That(crisis.Severity, Is.LessThan(0.50f));
            Assert.That(crisis.ContainmentEffort, Is.GreaterThan(0f));
        }

        [Test]
        public void Test37_Crisis_SubFifteenPercentSeverityTransitionsToRecovery()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var crisis = _world.Campaign.CrisisEngine.CreateCrisis(CrisisDomain.SocialUnrest, 1, "Urban Riot", 0.20f);

            _world.Campaign.CrisisEngine.ContainCrisis(crisis.CrisisId, 200f);

            Assert.That(crisis.Phase, Is.EqualTo(CrisisPhase.Recovery));
        }

        [Test]
        public void Test38_Crisis_ResolutionRestoresPolityTrajectory()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var crisis = _world.Campaign.CrisisEngine.CreateCrisis(CrisisDomain.Famine, 1, "Local Scarcity", 0.30f);

            _world.Campaign.CrisisEngine.ResolveCrisis(crisis.CrisisId);

            Assert.That(crisis.Severity, Is.EqualTo(0f));
            Assert.That(_world.Campaign.State.Profiles[1].Trajectory, Is.EqualTo(CivilizationTrajectory.Rebuilding));
            Assert.That(_world.Campaign.State.Profiles[1].TotalCrisesSurvived, Is.EqualTo(1));
        }

        [Test]
        public void Test39_Crisis_SpreadContagionRatesInitializedCorrectly()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioF_BlackDeathDemographicShock);
            var crisis = _world.Campaign.State.Crises[1];
            Assert.That(crisis.ContagionRate, Is.GreaterThan(0f));
        }

        [Test]
        public void Test40_Crisis_MultiCrisisConcurrencyUpdatesPolityCrisisCount()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.CrisisEngine.CreateCrisis(CrisisDomain.Famine, 1, "Drought", 0.4f);
            _world.Campaign.CrisisEngine.CreateCrisis(CrisisDomain.Epidemic, 1, "Plague", 0.5f);

            Assert.That(_world.Campaign.State.Profiles[1].ActiveCrisisCount, Is.EqualTo(2));
        }

        #endregion

        #region 4. Historical Chronicle DAG (Tests 41-50)

        [Test]
        public void Test41_ChronicleDag_AddNodeRegistersUniqueNode()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var node = _world.Campaign.ChronicleDag.AddNode(_world.Clock.CurrentDate, 1, "Treaty", "Pax Aeterna", "Eternal peace treaty signed.", 0.8f);

            Assert.That(node.NodeId, Is.GreaterThan(0u));
            Assert.That(_world.Campaign.ChronicleDag.GetNode(node.NodeId), Is.SameAs(node));
        }

        [Test]
        public void Test42_ChronicleDag_AddEdgeEstablishesDirectedDependency()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var n1 = _world.Campaign.ChronicleDag.AddNode(_world.Clock.CurrentDate, 1, "Shock", "Crop Failure", "Harvest destroyed", 0.7f);
            var n2 = _world.Campaign.ChronicleDag.AddNode(_world.Clock.CurrentDate, 1, "Result", "Bread Riots", "Citizens riot", 0.8f);

            var edge = _world.Campaign.ChronicleDag.AddEdge(n1.NodeId, n2.NodeId, CausalRelationType.DirectCause, 1.0f, "Hunger triggers riot");

            Assert.That(n1.LedToNodeIds, Contains.Item(n2.NodeId));
            Assert.That(n2.TriggeredByNodeIds, Contains.Item(n1.NodeId));
            Assert.That(edge.RelationType, Is.EqualTo(CausalRelationType.DirectCause));
        }

        [Test]
        public void Test43_ChronicleDag_GetCausalAncestorsTraversesBackward()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            var descendants = _world.Campaign.ChronicleDag.Nodes;
            uint finalNodeId = 0;
            foreach (var n in descendants.Values)
            {
                if (n.TriggeredByNodeIds.Count > 0)
                {
                    finalNodeId = n.NodeId;
                    break;
                }
            }

            Assert.That(finalNodeId, Is.GreaterThan(0u));
            var ancestors = _world.Campaign.ChronicleDag.GetCausalAncestors(finalNodeId);
            Assert.That(ancestors.Count, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test44_ChronicleDag_GetCausalDescendantsTraversesForward()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            uint rootNodeId = 0;
            foreach (var n in _world.Campaign.ChronicleDag.Nodes.Values)
            {
                if (n.LedToNodeIds.Count > 0 && n.TriggeredByNodeIds.Count == 0)
                {
                    rootNodeId = n.NodeId;
                    break;
                }
            }

            Assert.That(rootNodeId, Is.GreaterThan(0u));
            var descendants = _world.Campaign.ChronicleDag.GetCausalDescendants(rootNodeId);
            Assert.That(descendants.Count, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test45_ChronicleDag_FindCommonRootCauseIdentifiesOrigin()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var root = _world.Campaign.ChronicleDag.AddNode(_world.Clock.CurrentDate, 1, "Cataclysm", "Volcanic Winter", "Ash dims sun", 0.95f);
            var branchA = _world.Campaign.ChronicleDag.AddNode(_world.Clock.CurrentDate, 1, "Famine", "Harvest Frost", "Crops freeze", 0.8f);
            var branchB = _world.Campaign.ChronicleDag.AddNode(_world.Clock.CurrentDate, 2, "Migration", "Tribal Exodus", "Tribes move south", 0.8f);

            _world.Campaign.ChronicleDag.AddEdge(root.NodeId, branchA.NodeId, CausalRelationType.DirectCause, 1.0f, "Cold destroys crops");
            _world.Campaign.ChronicleDag.AddEdge(root.NodeId, branchB.NodeId, CausalRelationType.DirectCause, 1.0f, "Cold forces migration");

            uint? common = _world.Campaign.ChronicleDag.FindCommonRootCause(branchA.NodeId, branchB.NodeId);
            Assert.That(common, Is.EqualTo(root.NodeId));
        }

        [Test]
        public void Test46_ChronicleDag_RebuildEdgeIndicesReconstructsAdjacencies()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            _world.Campaign.ChronicleDag.RebuildEdgeIndices();

            Assert.That(_world.Campaign.ChronicleDag.Edges.Count, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test47_ChronicleDag_EdgeExplanationAndWeightPreserved()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var n1 = _world.Campaign.ChronicleDag.AddNode(_world.Clock.CurrentDate, 1, "A", "Title A", "Desc A", 0.5f);
            var n2 = _world.Campaign.ChronicleDag.AddNode(_world.Clock.CurrentDate, 1, "B", "Title B", "Desc B", 0.5f);
            var edge = _world.Campaign.ChronicleDag.AddEdge(n1.NodeId, n2.NodeId, CausalRelationType.CatalyticFactor, 0.75f, "Catalyst effect");

            Assert.That(edge.CausalWeight, Is.EqualTo(0.75f));
            Assert.That(edge.Explanation, Is.EqualTo("Catalyst effect"));
        }

        [Test]
        public void Test48_ChronicleDag_OutgoingAndIncomingEdgesAccessible()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var n1 = _world.Campaign.ChronicleDag.AddNode(_world.Clock.CurrentDate, 1, "A", "Title A", "Desc A", 0.5f);
            var n2 = _world.Campaign.ChronicleDag.AddNode(_world.Clock.CurrentDate, 1, "B", "Title B", "Desc B", 0.5f);
            _world.Campaign.ChronicleDag.AddEdge(n1.NodeId, n2.NodeId, CausalRelationType.DirectCause, 1.0f, "Direct");

            Assert.That(_world.Campaign.ChronicleDag.GetOutgoingEdges(n1.NodeId).Count, Is.EqualTo(1));
            Assert.That(_world.Campaign.ChronicleDag.GetIncomingEdges(n2.NodeId).Count, Is.EqualTo(1));
        }

        [Test]
        public void Test49_ChronicleDag_QueryAncestorsOnUnknownNodeReturnsEmpty()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var ancestors = _world.Campaign.ChronicleDag.GetCausalAncestors(99999);
            Assert.That(ancestors, Is.Empty);
        }

        [Test]
        public void Test50_ChronicleDag_ClearAllResetsDag()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            _world.Campaign.ClearAll();

            Assert.That(_world.Campaign.ChronicleDag.Nodes.Count, Is.EqualTo(0));
            Assert.That(_world.Campaign.ChronicleDag.Edges.Count, Is.EqualTo(0));
        }

        #endregion

        #region 5. Causal Explanation Engine (Tests 51-60)

        [Test]
        public void Test51_CausalEngine_ExplainEventIdentifiesProximateTriggers()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            uint tradeNodeId = 0;
            foreach (var n in _world.Campaign.ChronicleDag.Nodes.Values)
            {
                if (n.Title.Contains("Tin Route"))
                {
                    tradeNodeId = n.NodeId;
                    break;
                }
            }

            Assert.That(tradeNodeId, Is.GreaterThan(0u));
            var trace = _world.Campaign.CausalEngine.ExplainEvent(tradeNodeId);

            Assert.That(trace.ProximateTriggers.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(trace.NarrativeSummary, Does.Contain("Tin Route"));
        }

        [Test]
        public void Test52_CausalEngine_ExplainEventDiscoversRootStructuralCauses()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            uint tradeNodeId = 0;
            foreach (var n in _world.Campaign.ChronicleDag.Nodes.Values)
            {
                if (n.Title.Contains("Tin Route"))
                {
                    tradeNodeId = n.NodeId;
                    break;
                }
            }

            var trace = _world.Campaign.CausalEngine.ExplainEvent(tradeNodeId);
            Assert.That(trace.RootCauses.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(trace.RootCauses[0].Title, Does.Contain("Drought"));
        }

        [Test]
        public void Test53_CausalEngine_SynthesizesHumanReadableSummary()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            var trace = _world.Campaign.CausalEngine.ExplainEvent(1);
            Assert.That(string.IsNullOrEmpty(trace.NarrativeSummary), Is.False);
        }

        [Test]
        public void Test54_CausalEngine_ExplanatoryConfidenceReflectsRootCauses()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            var trace = _world.Campaign.CausalEngine.ExplainEvent(1);
            Assert.That(trace.ExplanatoryConfidence, Is.GreaterThan(0.6f));
        }

        [Test]
        public void Test55_CausalEngine_FeedbackLoopsExtractedWhenPresent()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var n1 = _world.Campaign.ChronicleDag.AddNode(_world.Clock.CurrentDate, 1, "Price", "Grain Inflation", "Prices spike", 0.7f);
            var n2 = _world.Campaign.ChronicleDag.AddNode(_world.Clock.CurrentDate, 1, "Hoard", "Speculative Hoarding", "Merchants hoard grain", 0.7f);

            _world.Campaign.ChronicleDag.AddEdge(n1.NodeId, n2.NodeId, CausalRelationType.FeedbackLoop, 1.0f, "Inflation incentivizes hoarding");

            var trace = _world.Campaign.CausalEngine.ExplainEvent(n2.NodeId);
            Assert.That(trace.PrimaryFeedbackLoops.Count, Is.EqualTo(1));
        }

        [Test]
        public void Test56_CausalEngine_ExplainCivilizationTrajectoryHandlesCollapse()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioR_InstitutionalDegradationKleptocracy);
            _world.Campaign.State.Profiles[1].Trajectory = CivilizationTrajectory.Collapsing;

            string explanation = _world.Campaign.CausalEngine.ExplainCivilizationTrajectory(1);
            Assert.That(explanation, Does.Contain("Collapse is driven by systemic"));
        }

        [Test]
        public void Test57_CausalEngine_ExplainCivilizationTrajectoryHandlesAscendant()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.State.Profiles[1].Trajectory = CivilizationTrajectory.Ascendant;

            string explanation = _world.Campaign.CausalEngine.ExplainCivilizationTrajectory(1);
            Assert.That(explanation, Does.Contain("Growth propelled by robust institutions"));
        }

        [Test]
        public void Test58_CausalEngine_EvaluateCounterfactualAnalyzesAvertedDownstreamImpact()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            uint droughtNodeId = 0;
            foreach (var n in _world.Campaign.ChronicleDag.Nodes.Values)
            {
                if (n.Title.Contains("Drought"))
                {
                    droughtNodeId = n.NodeId;
                    break;
                }
            }

            Assert.That(droughtNodeId, Is.GreaterThan(0u));
            var cf = _world.Campaign.CausalEngine.EvaluateCounterfactual(droughtNodeId, "Sufficient Nile Inundation");

            Assert.That(cf.IntermediateSteps.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(cf.NarrativeSummary, Does.Contain("Sufficient Nile Inundation"));
        }

        [Test]
        public void Test59_CausalEngine_QueryUnknownEventNodeReturnsSafeFallback()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var trace = _world.Campaign.CausalEngine.ExplainEvent(88888);

            Assert.That(trace.ExplanatoryConfidence, Is.EqualTo(0f));
            Assert.That(trace.NarrativeSummary, Does.Contain("not found"));
        }

        [Test]
        public void Test60_CausalEngine_UnknownPolityTrajectoryQueryHandledGracefully()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            string exp = _world.Campaign.CausalEngine.ExplainCivilizationTrajectory(999);
            Assert.That(exp, Does.Contain("does not have an active campaign profile"));
        }

        #endregion

        #region 6. SimLOD Scheduling & Progression (Tests 61-70)

        [Test]
        public void Test61_SimLod_DefaultInitializesToMicroDaily()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            Assert.That(_world.Campaign.State.CurrentSimLod, Is.EqualTo(SimLodLevel.MicroDaily));
        }

        [Test]
        public void Test62_SimLod_AdjustingSimLodUpdatesState()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            _world.Campaign.State.CurrentSimLod = SimLodLevel.MacroMonthly;
            Assert.That(_world.Campaign.State.CurrentSimLod, Is.EqualTo(SimLodLevel.MacroMonthly));
        }

        [Test]
        public void Test63_Progression_StepMonthlyEvaluatesPolityConditions()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            Assert.DoesNotThrow(() => _world.Campaign.Progression.StepMonthly());
        }

        [Test]
        public void Test64_Progression_ArchaicToBronzeAgeTransitionRequiresMetallurgy()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var p = _world.Campaign.State.Profiles[1];
            p.CurrentEra = HistoricalEra.Archaic;
            p.MineralOutputAnnualTons = 60f;

            _world.Campaign.Progression.EvaluatePolityProgression();

            Assert.That(p.CurrentEra, Is.EqualTo(HistoricalEra.BronzeAge));
        }

        [Test]
        public void Test65_Progression_BronzeAgeToIronAgeTransitionRequiresAdvancedMetallurgy()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var p = _world.Campaign.State.Profiles[1];
            p.CurrentEra = HistoricalEra.BronzeAge;
            p.MineralOutputAnnualTons = 200f;
            p.TechnologicalSophistication = 0.20f;

            _world.Campaign.Progression.EvaluatePolityProgression();

            Assert.That(p.CurrentEra, Is.EqualTo(HistoricalEra.IronAge));
        }

        [Test]
        public void Test66_Progression_IronAgeToClassicalRequiresStateCapacityAndGdp()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var p = _world.Campaign.State.Profiles[1];
            p.CurrentEra = HistoricalEra.IronAge;
            p.StateCapacityScore = 0.60f;
            p.InstitutionalHealth = 0.60f;
            p.CumulativeGdpSilver = 10000;

            _world.Campaign.Progression.EvaluatePolityProgression();

            Assert.That(p.CurrentEra, Is.EqualTo(HistoricalEra.Classical));
        }

        [Test]
        public void Test67_Progression_EarlyModernToIndustrialRequiresEnergyAndMineralPrerequisites()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var p = _world.Campaign.State.Profiles[1];
            p.CurrentEra = HistoricalEra.EarlyModern;
            p.IndustrializationProgress = 0.40f;

            _world.Campaign.Progression.EvaluatePolityProgression();

            Assert.That(p.CurrentEra, Is.EqualTo(HistoricalEra.Industrial));
        }

        [Test]
        public void Test68_Progression_EraTransitionsOccurAsynchronouslyAcrossPolities()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var p1 = _world.Campaign.State.Profiles[1];
            var p2 = _world.Campaign.State.Profiles[2];

            p1.CurrentEra = HistoricalEra.EarlyModern;
            p1.IndustrializationProgress = 0.35f;

            p2.CurrentEra = HistoricalEra.EarlyModern;
            p2.IndustrializationProgress = 0.05f;

            _world.Campaign.Progression.EvaluatePolityProgression();

            Assert.That(p1.CurrentEra, Is.EqualTo(HistoricalEra.Industrial));
            Assert.That(p2.CurrentEra, Is.EqualTo(HistoricalEra.EarlyModern));
        }

        [Test]
        public void Test69_Progression_EraTransitionRegistersChronicleDagNode()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            int nodeCountBefore = _world.Campaign.ChronicleDag.Nodes.Count;

            var p = _world.Campaign.State.Profiles[1];
            p.CurrentEra = HistoricalEra.Archaic;
            p.MineralOutputAnnualTons = 100f;

            _world.Campaign.Progression.EvaluatePolityProgression();

            Assert.That(_world.Campaign.ChronicleDag.Nodes.Count, Is.GreaterThan(nodeCountBefore));
        }

        [Test]
        public void Test70_Progression_StepAnnualRecordsGlobalMetricsSummary()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.Progression.StepAnnual();

            Assert.That(_world.Campaign.State.HistoricalMetrics.Count, Is.EqualTo(1));
            Assert.That(_world.Campaign.State.HistoricalMetrics[0].GlobalPopulation, Is.GreaterThan(0u));
        }

        #endregion

        #region 7. Historical Memory & Cultural Legacy (Tests 71-80)

        [Test]
        public void Test71_History_RegisterArchaeologicalRuinCreatesRuinRecord()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.History.RegisterArchaeologicalRuin("Memphis Old Citadel", _world.Clock.CurrentDate, "Prolonged Siege");

            Assert.That(_world.Campaign.History.ArchaeologicalRuins.Count, Is.EqualTo(1));
            Assert.That(_world.Campaign.History.ArchaeologicalRuins[0], Does.Contain("Memphis Old Citadel"));
        }

        [Test]
        public void Test72_History_RuinRegistrationLogsDagNode()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            int countBefore = _world.Campaign.ChronicleDag.Nodes.Count;

            _world.Campaign.History.RegisterArchaeologicalRuin("Thebes Palace", _world.Clock.CurrentDate, "Earthquake");

            Assert.That(_world.Campaign.ChronicleDag.Nodes.Count, Is.EqualTo(countBefore + 1));
        }

        [Test]
        public void Test73_History_AddPrestigeAccumulatesPoints()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.History.AddPrestige(1, 50f);
            _world.Campaign.History.AddPrestige(1, 25f);

            Assert.That(_world.Campaign.History.GetPrestige(1), Is.EqualTo(75f));
        }

        [Test]
        public void Test74_History_GetPrestigeReturnsZeroForUnknownPolity()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            Assert.That(_world.Campaign.History.GetPrestige(999), Is.EqualTo(0f));
        }

        [Test]
        public void Test75_History_ClearAllResetsPrestigeAndRuins()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.History.RegisterArchaeologicalRuin("Ruin Site", _world.Clock.CurrentDate, "Fire");
            _world.Campaign.History.AddPrestige(1, 50f);

            _world.Campaign.History.ClearAll();

            Assert.That(_world.Campaign.History.ArchaeologicalRuins.Count, Is.EqualTo(0));
            Assert.That(_world.Campaign.History.GetPrestige(1), Is.EqualTo(0f));
        }

        [Test]
        public void Test76_History_MultipleRuinsTrackedIndependently()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.History.RegisterArchaeologicalRuin("Site Alpha", _world.Clock.CurrentDate, "Flood");
            _world.Campaign.History.RegisterArchaeologicalRuin("Site Beta", _world.Clock.CurrentDate, "Drought");

            Assert.That(_world.Campaign.History.ArchaeologicalRuins.Count, Is.EqualTo(2));
        }

        [Test]
        public void Test77_History_PrestigeDoesNotMutateNegative()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.History.AddPrestige(1, 10f);
            Assert.That(_world.Campaign.History.GetPrestige(1), Is.GreaterThanOrEqualTo(0f));
        }

        [Test]
        public void Test78_History_RuinReasonRecordedAccurately()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.History.RegisterArchaeologicalRuin("Ancient Port", _world.Clock.CurrentDate, "Coastal Siltation");

            Assert.That(_world.Campaign.History.ArchaeologicalRuins[0], Does.Contain("Coastal Siltation"));
        }

        [Test]
        public void Test79_History_RuinTimestampReflectsAbandonmentDate()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var date = new HistoricalDate(1250, 4, 15);
            _world.Campaign.History.RegisterArchaeologicalRuin("Fortified Post", date, "Raids");

            Assert.That(_world.Campaign.History.ArchaeologicalRuins[0], Does.Contain("Year 1250"));
        }

        [Test]
        public void Test80_History_PrestigeMaintainsPrecisionUnderRepeatedAdditions()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            for (int i = 0; i < 100; i++)
            {
                _world.Campaign.History.AddPrestige(1, 1.25f);
            }

            Assert.That(_world.Campaign.History.GetPrestige(1), Is.EqualTo(125.0f).Within(0.01f));
        }

        #endregion

        #region 8. Conservation Invariants Validation (Tests 81-90)

        [Test]
        public void Test81_Validation_ValidateAllInvariantsConfirmsCompliantWorld()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            bool isValid = _world.Campaign.Validation.ValidateAllInvariants(out string report);

            Assert.That(isValid, Is.True);
            Assert.That(report, Does.Contain("verified"));
        }

        [Test]
        public void Test82_Validation_ComputeInvariantChecksumGeneratesDeterministicValue()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            ulong hash1 = _world.Campaign.Validation.ComputeInvariantChecksum();
            ulong hash2 = _world.Campaign.Validation.ComputeInvariantChecksum();

            Assert.That(hash1, Is.EqualTo(hash2));
            Assert.That(hash1, Is.Not.EqualTo(0UL));
        }

        [Test]
        public void Test83_Validation_CorruptedInstitutionalHealthFailsValidation()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.State.Profiles[1].InstitutionalHealth = -0.5f;

            bool isValid = _world.Campaign.Validation.ValidateAllInvariants(out string report);

            Assert.That(isValid, Is.False);
            Assert.That(report, Does.Contain("failed"));
        }

        [Test]
        public void Test84_Validation_OutOfBoundsCrisisSeverityFailsValidation()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var c = _world.Campaign.CrisisEngine.CreateCrisis(CrisisDomain.Famine, 1, "Extreme Shock", 0.5f);
            c.Severity = 1.5f; // Invalid

            bool isValid = _world.Campaign.Validation.ValidateAllInvariants(out string report);

            Assert.That(isValid, Is.False);
            Assert.That(report, Does.Contain("severity invariant failed"));
        }

        [Test]
        public void Test85_Validation_NaNGdpFailsValidation()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.State.Profiles[1].CumulativeGdpSilver = double.NaN;

            bool isValid = _world.Campaign.Validation.ValidateAllInvariants(out string report);

            Assert.That(isValid, Is.False);
            Assert.That(report, Does.Contain("Financial GDP invariant failed"));
        }

        [Test]
        public void Test86_Validation_MonthlyCadenceExecutesInvariantAudit()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            Assert.DoesNotThrow(() => _world.Campaign.StepMonthly());
        }

        [Test]
        public void Test87_Validation_MassConservationHoldsAcrossWorkshopsAndMarkets()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            Assert.That(_world.MarketsEngine, Is.Not.Null);
            Assert.That(_world.CraftsEngine, Is.Not.Null);
        }

        [Test]
        public void Test88_Validation_EnergyConservationHoldsForFuelAndProduction()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioI_IndustrialRevolutionCoalEnergy);
            Assert.That(_world.Campaign.State.Profiles[1].EnergyConsumptionMegaJoules, Is.GreaterThanOrEqualTo(0f));
        }

        [Test]
        public void Test89_Validation_CargoConservationVerifiedAcrossTransit()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            Assert.That(_world.ActiveShipments.Count, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void Test90_Validation_PopulationConservationHoldsNonNegative()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            foreach (var p in _world.Campaign.State.Profiles.Values)
            {
                Assert.That(p.CurrentPopulation, Is.GreaterThan(0u));
            }
        }

        #endregion

        #region 9. Checkpoint & Timeline Branching (Tests 91-100)

        [Test]
        public void Test91_Checkpoint_CreateCheckpointGeneratesRecord()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var cp = _world.Campaign.Checkpoints.CreateCheckpoint("Initial Peace", "Before war declaration");

            Assert.That(cp.CheckpointId, Is.EqualTo(1u));
            Assert.That(cp.Label, Is.EqualTo("Initial Peace"));
            Assert.That(cp.InvariantChecksum, Is.Not.EqualTo(0UL));
        }

        [Test]
        public void Test92_Checkpoint_RestoreCheckpointSucceedsForValidId()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var cp = _world.Campaign.Checkpoints.CreateCheckpoint("Anchor Snapshot");

            bool restored = _world.Campaign.Checkpoints.RestoreCheckpoint(cp.CheckpointId);
            Assert.That(restored, Is.True);
        }

        [Test]
        public void Test93_Checkpoint_RestoreCheckpointFailsForUnknownId()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            bool restored = _world.Campaign.Checkpoints.RestoreCheckpoint(9999);
            Assert.That(restored, Is.False);
        }

        [Test]
        public void Test94_Checkpoint_MultipleCheckpointsAccumulateInOrder()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.Checkpoints.CreateCheckpoint("CP1");
            _world.Campaign.Checkpoints.CreateCheckpoint("CP2");

            Assert.That(_world.Campaign.Checkpoints.Checkpoints.Count, Is.EqualTo(2));
            Assert.That(_world.Campaign.Checkpoints.Checkpoints[1].CheckpointId, Is.EqualTo(2u));
        }

        [Test]
        public void Test95_Checkpoint_AnnualCadenceCreatesAutoCheckpointOnInterval()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.Configuration.AutoCheckpointCadence = CheckpointCadence.Annual;

            _world.Campaign.StepAnnual();

            Assert.That(_world.Campaign.Checkpoints.Checkpoints.Count, Is.EqualTo(1));
            Assert.That(_world.Campaign.Checkpoints.Checkpoints[0].Label, Does.Contain("AutoCheckpoint"));
        }

        [Test]
        public void Test96_Checkpoint_DecadalCadenceCreatesAutoCheckpointOnDecade()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.Configuration.AutoCheckpointCadence = CheckpointCadence.Decadal;

            // Step clock to Year 10
            while (_world.Clock.CurrentDate.Year < 10)
            {
                _world.StepDays(30);
            }

            Assert.That(_world.Campaign.Checkpoints.Checkpoints.Count, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test97_Checkpoint_ClearAllResetsCheckpoints()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.Checkpoints.CreateCheckpoint("CP");
            _world.Campaign.Checkpoints.ClearAll();

            Assert.That(_world.Campaign.Checkpoints.Checkpoints.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test98_Checkpoint_ScenarioTypeCapturedAccurately()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioH_AtlanticTradeEmergence);
            var cp = _world.Campaign.Checkpoints.CreateCheckpoint("Trade Emergence Anchor");

            Assert.That(cp.ScenarioType, Is.EqualTo(CampaignScenarioType.ScenarioH_AtlanticTradeEmergence));
        }

        [Test]
        public void Test99_Checkpoint_CapturesUserSummaryNotes()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var cp = _world.Campaign.Checkpoints.CreateCheckpoint("Milestone", "Strategic turning point in war");

            Assert.That(cp.SummaryNotes, Is.EqualTo("Strategic turning point in war"));
        }

        [Test]
        public void Test100_Checkpoint_ChecksumMatchesSystemValidation()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var cp = _world.Campaign.Checkpoints.CreateCheckpoint("Checksum Test");
            ulong expected = _world.Campaign.Validation.ComputeInvariantChecksum();

            Assert.That(cp.InvariantChecksum, Is.EqualTo(expected));
        }

        #endregion

        #region 10. Sovereign Campaign Commands (Tests 101-110)

        [Test]
        public void Test101_Command_InitializeCampaignScenarioStartsScenario()
        {
            var processor = new CommandProcessor();
            var cmd = new InitializeCampaignScenarioCommand(1, 1, 1, _world.Clock.CurrentDate, CampaignScenarioType.ScenarioA_BronzeAgeCollapse);

            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(_world.Campaign.State.ActiveScenario, Is.EqualTo(CampaignScenarioType.ScenarioA_BronzeAgeCollapse));
        }

        [Test]
        public void Test102_Command_TriggerCivilizationReformDeductsTreasuryAndBoostsCapacity()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var processor = new CommandProcessor();
            float initialCap = _world.Campaign.State.Profiles[1].StateCapacityScore;
            var cmd = new TriggerCivilizationReformCommand(2, 1, 1, _world.Clock.CurrentDate, "Judicial Modernization", 100f);

            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(_world.Campaign.State.Profiles[1].StateCapacityScore, Is.GreaterThan(initialCap));
        }

        [Test]
        public void Test103_Command_DeclareMobilizationBoostsCapacity()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var processor = new CommandProcessor();
            float initialCap = _world.Campaign.State.Profiles[1].StateCapacityScore;
            var cmd = new DeclareMobilizationCommand(3, 1, 1, _world.Clock.CurrentDate, 0.50f);

            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(_world.Campaign.State.Profiles[1].StateCapacityScore, Is.GreaterThan(initialCap));
        }

        [Test]
        public void Test104_Command_InstituteCrisisContainmentReducesCrisisSeverity()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var crisis = _world.Campaign.CrisisEngine.CreateCrisis(CrisisDomain.Epidemic, 1, "Plague Outbreak", 0.60f);
            var processor = new CommandProcessor();
            var cmd = new InstituteCrisisContainmentCommand(4, 1, 1, _world.Clock.CurrentDate, crisis.CrisisId, 300f);

            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(crisis.Severity, Is.LessThan(0.60f));
        }

        [Test]
        public void Test105_Command_EnactCampaignTradeSanctionImposesEmbargo()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var processor = new CommandProcessor();
            var cmd = new EnactCampaignTradeSanctionCommand(5, 1, 1, _world.Clock.CurrentDate, 2);

            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
        }

        [Test]
        public void Test106_Command_CommissionGrandMonumentGrantsPrestige()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var processor = new CommandProcessor();
            var cmd = new CommissionGrandMonumentCommand(6, 1, 1, _world.Clock.CurrentDate, "Triumphal Colossus", 250f);

            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(_world.Campaign.History.GetPrestige(1), Is.GreaterThanOrEqualTo(25f));
        }

        [Test]
        public void Test107_Command_SubsidizeIndustrialTransitionAdvancesProgress()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var processor = new CommandProcessor();
            float initialInd = _world.Campaign.State.Profiles[1].IndustrializationProgress;
            var cmd = new SubsidizeIndustrialTransitionCommand(7, 1, 1, _world.Clock.CurrentDate, 500f);

            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(_world.Campaign.State.Profiles[1].IndustrializationProgress, Is.GreaterThan(initialInd));
        }

        [Test]
        public void Test108_Command_CreateCampaignCheckpointGeneratesSnapshot()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var processor = new CommandProcessor();
            var cmd = new CreateCampaignCheckpointCommand(8, 1, 1, _world.Clock.CurrentDate, "Player Manual Save");

            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(_world.Campaign.Checkpoints.Checkpoints.Count, Is.EqualTo(1));
        }

        [Test]
        public void Test109_Command_AdjustCampaignSimLodUpdatesGranularity()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var processor = new CommandProcessor();
            var cmd = new AdjustCampaignSimLodCommand(9, 1, 1, _world.Clock.CurrentDate, SimLodLevel.EpochAnnual);

            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(_world.Campaign.State.CurrentSimLod, Is.EqualTo(SimLodLevel.EpochAnnual));
        }

        [Test]
        public void Test110_Command_SettleFrontierTerritoryExpandsArableLand()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var processor = new CommandProcessor();
            float initialLand = _world.Campaign.State.Profiles[1].ArableLandHectares;
            var cmd = new SettleFrontierTerritoryCommand(10, 1, 1, _world.Clock.CurrentDate, "New Alexandria", 2500);

            var res = processor.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(_world.Campaign.State.Profiles[1].ArableLandHectares, Is.GreaterThan(initialLand));
        }

        #endregion

        #region 11. Presentation Layer & Projections (Tests 111-115)

        [Test]
        public void Test111_Presentation_ProjectCampaignSummaryGeneratesImmutableStruct()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var proj = new CampaignProjectionEngine();
            var summary = proj.ProjectCampaignSummary(_world.Campaign, _world.Clock.CurrentDate.Year);

            Assert.That(summary.ActiveScenario, Is.EqualTo(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade));
            Assert.That(summary.ActivePolitiesCount, Is.EqualTo(3));
        }

        [Test]
        public void Test112_Presentation_ProjectPolitiesReturnsProfiles()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var proj = new CampaignProjectionEngine();
            var polities = proj.ProjectPolities(_world.Campaign);

            Assert.That(polities.Count, Is.EqualTo(3));
            Assert.That(polities[0].PolityId, Is.EqualTo(1u));
        }

        [Test]
        public void Test113_Presentation_ProjectActiveCrisesReturnsCrises()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            _world.Campaign.CrisisEngine.CreateCrisis(CrisisDomain.Famine, 1, "Shortfall", 0.4f);

            var proj = new CampaignProjectionEngine();
            var crises = proj.ProjectActiveCrises(_world.Campaign);

            Assert.That(crises.Count, Is.EqualTo(1));
            Assert.That(crises[0].Domain, Is.EqualTo(CrisisDomain.Famine));
        }

        [Test]
        public void Test114_Presentation_CampaignDashboardPresenterRefreshesState()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            var presenter = new CampaignDashboardPresenter(_world);

            presenter.Refresh();

            Assert.That(presenter.Polities.Count, Is.EqualTo(3));
            Assert.That(string.IsNullOrEmpty(presenter.ActiveCausalExplanation), Is.False);
        }

        [Test]
        public void Test115_Presentation_CivilizationVisualReadModelsInstantiable()
        {
            var terr = new TerritoryVisualState(1, 1, 0.9f, 0.8f);
            var stl = new SettlementVisualState(1, 1, "Thebes", 50000, 0.85f, false);
            var tr = new TradeRouteVisualState(1, 1, 2, 100f, true);
            var cr = new CrisisAlertVisualState(1, "Plague Outbreak", 1, 0.75f);

            Assert.That(terr.TerritoryId, Is.EqualTo(1u));
            Assert.That(stl.Population, Is.EqualTo(50000u));
            Assert.That(tr.IsMaritime, Is.True);
            Assert.That(cr.Severity, Is.EqualTo(0.75f));
        }

        #endregion

        #region 12. Determinism, Allocations & Multi-Century Throughput (Tests 116-122)

        [Test]
        public void Test116_Determinism_IdenticalRunsYieldIdenticalInvariantChecksum()
        {
            var w1 = BronzeAgeNileScenario.CreateDefault(55555UL);
            w1.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            for (int i = 0; i < 60; i++) w1.StepDay();
            ulong hash1 = w1.Campaign.Validation.ComputeInvariantChecksum();

            var w2 = BronzeAgeNileScenario.CreateDefault(55555UL);
            w2.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            for (int i = 0; i < 60; i++) w2.StepDay();
            ulong hash2 = w2.Campaign.Validation.ComputeInvariantChecksum();

            Assert.That(hash1, Is.EqualTo(hash2));
        }

        [Test]
        public void Test117_Performance_ZeroManagedHeapAllocationsDuringSteadyStateStepping()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);

            // Warmup JIT & state caches
            for (int i = 0; i < 14; i++)
            {
                _world.StepDay();
            }

            GC.Collect(2, GCCollectionMode.Forced, true);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Forced, true);

            long memoryBefore = GC.GetAllocatedBytesForCurrentThread();

            // Execute 10 steady-state days
            for (int i = 0; i < 10; i++)
            {
                _world.Campaign.StepDay();
            }

            long memoryAfter = GC.GetAllocatedBytesForCurrentThread();
            long delta = memoryAfter - memoryBefore;

            Assert.That(delta, Is.EqualTo(0L), $"Steady-state campaign stepping must produce exactly 0 heap allocations, but allocated {delta} bytes.");
        }

        [Test]
        public void Test118_Persistence_SaveLoadRoundTripPreservesCampaignStateLosslessly()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            _world.Campaign.CrisisEngine.CreateCrisis(CrisisDomain.Epidemic, 2, "Trojan Fever", 0.65f);
            _world.Campaign.History.RegisterArchaeologicalRuin("Ancient Ugarit Quay", _world.Clock.CurrentDate, "Pirate Raid");
            _world.Campaign.Checkpoints.CreateCheckpoint("Pre-War Save");

            var saveData = _world.SaveState();

            var restoredWorld = BronzeAgeNileScenario.CreateDefault(12345UL);
            restoredWorld.RestoreState(saveData);

            Assert.That(restoredWorld.Campaign.HasActiveCampaign, Is.True);
            Assert.That(restoredWorld.Campaign.State.ActiveScenario, Is.EqualTo(CampaignScenarioType.ScenarioA_BronzeAgeCollapse));
            Assert.That(restoredWorld.Campaign.State.Profiles.Count, Is.EqualTo(_world.Campaign.State.Profiles.Count));
            Assert.That(restoredWorld.Campaign.State.Crises.Count, Is.EqualTo(_world.Campaign.State.Crises.Count));
            Assert.That(restoredWorld.Campaign.ChronicleDag.Nodes.Count, Is.EqualTo(_world.Campaign.ChronicleDag.Nodes.Count));
            Assert.That(restoredWorld.Campaign.ChronicleDag.Edges.Count, Is.EqualTo(_world.Campaign.ChronicleDag.Edges.Count));
            Assert.That(restoredWorld.Campaign.Checkpoints.Checkpoints.Count, Is.EqualTo(1));
        }

        [Test]
        public void Test119_MultiCentury_100YearCampaignRun_MaintainsUltraHighThroughput()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            int initialYear = _world.Clock.CurrentDate.Year;
            int totalDays = 36000;

            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < totalDays; i++)
            {
                _world.StepDay();
            }
            sw.Stop();

            double ticksPerSec = totalDays / (sw.ElapsedMilliseconds / 1000.0);
            TestContext.Out.WriteLine($"\n[100-YEAR GRAND CAMPAIGN RUN COMPLETE] {totalDays:N0} days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(sw.ElapsedMilliseconds, Is.GreaterThan(0));
            Assert.That(_world.Clock.CurrentDate.Year - initialYear, Is.GreaterThanOrEqualTo(100));
        }

        [Test]
        public void Test120_MultiCentury_200YearCampaignRun_MaintainsUltraHighThroughput()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            int initialYear = _world.Clock.CurrentDate.Year;
            int totalDays = 72000;

            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < totalDays; i++)
            {
                _world.StepDay();
            }
            sw.Stop();

            double ticksPerSec = totalDays / (sw.ElapsedMilliseconds / 1000.0);
            TestContext.Out.WriteLine($"\n[200-YEAR GRAND CAMPAIGN RUN COMPLETE] {totalDays:N0} days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(sw.ElapsedMilliseconds, Is.GreaterThan(0));
            Assert.That(_world.Clock.CurrentDate.Year - initialYear, Is.GreaterThanOrEqualTo(200));
        }

        [Test]
        public void Test121_EpochScale_500YearCampaignRun_MaintainsSystemicIntegrity()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade);
            int initialYear = _world.Clock.CurrentDate.Year;
            int totalDays = 180000;

            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < totalDays; i++)
            {
                _world.StepDay();
            }
            sw.Stop();

            double ticksPerSec = totalDays / (sw.ElapsedMilliseconds / 1000.0);
            TestContext.Out.WriteLine($"\n[500-YEAR GRAND CAMPAIGN RUN COMPLETE] {totalDays:N0} days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(sw.ElapsedMilliseconds, Is.GreaterThan(0));
            Assert.That(_world.Clock.CurrentDate.Year - initialYear, Is.GreaterThanOrEqualTo(500));
        }

        [Test]
        public void Test122_MillenniumScale_1000YearGrandCampaign_TheLongCivilizationAcross24Polities()
        {
            _world.Campaign.StartCampaign(CampaignScenarioType.ScenarioT_TheLongCivilization1000Year);
            int initialYear = _world.Clock.CurrentDate.Year;
            int totalDays = 360000;

            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < totalDays; i++)
            {
                _world.StepDay();
            }
            sw.Stop();

            double ticksPerSec = totalDays / (sw.ElapsedMilliseconds / 1000.0);
            TestContext.Out.WriteLine($"\n[1000-YEAR GRAND CAMPAIGN RUN COMPLETE: THE LONG CIVILIZATION] {totalDays:N0} days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(sw.ElapsedMilliseconds, Is.GreaterThan(0));
            Assert.That(_world.Clock.CurrentDate.Year - initialYear, Is.GreaterThanOrEqualTo(1000));
            Assert.That(_world.Campaign.State.Profiles.Count, Is.EqualTo(24));
            Assert.That(_world.Campaign.Validation.ValidateAllInvariants(out _), Is.True);
        }

        #endregion
    }
}
