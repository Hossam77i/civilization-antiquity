using System;
using System.Collections.Generic;
using Game.Content;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Gameplay.Campaign;
using Game.International.Labor;
using Game.Presentation.Commands;
using Game.Simulation.Crafts;
using Game.Simulation.Diplomacy;
using Game.Simulation.Engines;
using Game.Simulation.Government;
using Game.Simulation.Monuments;
using Game.Simulation.Population;
using Game.Simulation.Progression;
using Game.Simulation.Resources;
using Game.Simulation.Trade;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase51EconomyBalanceTests
    {
        private static SimulationWorld CreateGuided(GameDifficultyMode difficulty, ulong seed = 1442UL)
        {
            var world = BronzeAgeNileScenario.CreateGuidedChronicle(seed, difficulty);
            BronzeAgeNileContent.LoadIntoWorld(world);
            return world;
        }

        [TestCase(GameDifficultyMode.Relaxed)]
        [TestCase(GameDifficultyMode.Standard)]
        [TestCase(GameDifficultyMode.Challenging)]
        public void Test01_GuidedChronicle_12MonthUnboostedFiscalAndMaterialSustainability(GameDifficultyMode difficulty)
        {
            var world = CreateGuided(difficulty);
            var polity = world.GetPolity(1);
            var market = world.GetMarket(1);
            var kiln = world.Workshops[0];
            var granaryStorage = world.Trade.Storages[0];

            float minTreasury = polity.TreasurySilverDeben;
            bool sawNaturalTimberAndStoneStockpile = false;
            float totalKilnOutput = 0f;

            for (int month = 1; month <= 12; month++)
            {
                world.StepDays(30);
                if (polity.TreasurySilverDeben < minTreasury)
                {
                    minTreasury = polity.TreasurySilverDeben;
                }

                totalKilnOutput += kiln.LastWeeklyOutputUnits;

                float timber = market.TryGetRecord(CommodityType.CedarTimber, out var ct) ? ct.CurrentStock : 0f;
                float stone = market.TryGetRecord(CommodityType.LimestoneFlux, out var ls) ? ls.CurrentStock : 0f;
                if (month <= 4 && timber >= 45f && stone >= 45f)
                {
                    sawNaturalTimberAndStoneStockpile = true;
                }
            }

            Assert.That(world.Progression.TotalReliefGrantsUsed, Is.EqualTo(0),
                $"{difficulty}: Unboosted Guided Chronicle must not trigger emergency Royal Relief.");
            Assert.That(minTreasury, Is.GreaterThanOrEqualTo(100f),
                $"{difficulty}: Minimum treasury dipped too low ({minTreasury:F1}d).");
            Assert.That(polity.TreasurySilverDeben, Is.GreaterThanOrEqualTo(120f),
                $"{difficulty}: Month 12 treasury ({polity.TreasurySilverDeben:F1}d) below sustainable floor.");
            Assert.That(polity.GranaryGrainTons, Is.GreaterThanOrEqualTo(50f),
                $"{difficulty}: Month 12 granary ({polity.GranaryGrainTons:F1}t) should not collapse into famine.");
            Assert.That(granaryStorage.IsOperational, Is.True,
                $"{difficulty}: Starter granary should stay operational.");
            Assert.That(sawNaturalTimberAndStoneStockpile, Is.True,
                $"{difficulty}: Timber and Limestone did not naturally reach 45t each by Month 4.");
            Assert.That(totalKilnOutput, Is.GreaterThan(10f),
                $"{difficulty}: Copper kiln stalled instead of sustaining output across Year 1.");
        }

        [Test]
        public void Test02_GuidedChronicle_NaturalChapter1To12WalkthroughWithoutSyntheticHacks()
        {
            var world = CreateGuided(GameDifficultyMode.Standard, 2026UL);
            var cmds = new CommandProcessor();
            var polity = world.GetPolity(1);

            // Ch 1: Observe realm & sow first fields
            world.StepDays(1);
            Assert.That(cmds.ExecuteCommand(world, new PrioritizeCropCultivationCommand(1, 1, 1, world.Clock.CurrentDate, 1, 1)).IsSuccess, Is.True);

            // Ch 2: Barley, Irrigation Canal, Civic Granary
            Assert.That(cmds.ExecuteCommand(world, new PrioritizeCropCultivationCommand(2, 1, 1, world.Clock.CurrentDate, 1, 2)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new AuthorizeIrrigationCanalCommand(3, 1, 1, world.Clock.CurrentDate, 1, 120f)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new ConstructCivicBuildingCommand(4, 1, 1, world.Clock.CurrentDate, 1, "Municipal Granary", 120f)).IsSuccess, Is.True);

            // Ch 3: Build housing (+40 citizens -> 560)
            Assert.That(cmds.ExecuteCommand(world, new ConstructCivicBuildingCommand(5, 1, 1, world.Clock.CurrentDate, 1, "Mudbrick Housing Quarters", 90f)).IsSuccess, Is.True);
            Assert.That(world.Progression.FindTaskRuntime("t3_grow_population").Status, Is.EqualTo(ProgressionTaskStatus.Claimed));

            // Ch 4: Bronze Foundry + natural quarry/Gubla trade for 45t Timber & 45t Limestone
            Assert.That(cmds.ExecuteCommand(world, new ConstructCivicBuildingCommand(6, 1, 1, world.Clock.CurrentDate, 1, "Bronze Foundry", 180f)).IsSuccess, Is.True);
            for (int d = 0; d < 45 && !world.Progression.IsFeatureUnlocked(FeatureUnlockId.TradeAndMarkets); d++)
            {
                world.StepDays(1);
            }
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.TradeAndMarkets), Is.True,
                "Ch 4 t4_material_stockpile must unlock TradeAndMarkets via real simulation flow without stock edits.");

            // Ch 5: Charter Marketplace & Dispatch First Caravan
            Assert.That(cmds.ExecuteCommand(world, new EstablishMarketplaceCommand(7, 1, 1, world.Clock.CurrentDate, 1, 100f)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new DispatchTradeCaravanCommand(8, 1, 1, world.Clock.CurrentDate, 1, 80f, 280f)).IsSuccess, Is.True);
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.GovernanceAndTaxation), Is.True);

            // Ch 6: Fiscal Edict
            Assert.That(cmds.ExecuteCommand(world, new SetTaxPolicyCommand(9, 1, 1, world.Clock.CurrentDate, 1, 0.06f)).IsSuccess, Is.True);
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.EducationAndResearch), Is.True);

            // Ch 7: Scribal Academy & Tech #2
            Assert.That(cmds.ExecuteCommand(world, new EstablishScribalAcademyCommand(10, 1, 1, world.Clock.CurrentDate, 1, 120f)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new AdoptTechnologyCommand(11, 1, 1, world.Clock.CurrentDate, 1, 2)).IsSuccess, Is.True);
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.CultureAndTemples), Is.True);

            // Ch 8: Temple & Religious Festival
            Assert.That(cmds.ExecuteCommand(world, new FoundCulturalTempleCommand(12, 1, 1, world.Clock.CurrentDate, 1, "Sanctuary of Amun", 160f)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new SponsorReligiousFestivalCommand(13, 1, 1, world.Clock.CurrentDate, 1, 80f)).IsSuccess, Is.True);
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.DiplomacyAndEnvoys), Is.True);

            // Ch 9: Envoy, Trade Treaty, Second Caravan
            Assert.That(cmds.ExecuteCommand(world, new DispatchDiplomaticEnvoyCommand(14, 1, 1, world.Clock.CurrentDate, 3, "Cedar Pact")).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new ProposeBilateralTreatyCommand(15, 1, 1, world.Clock.CurrentDate, TreatyType.BilateralTradeAgreement, 3, 360, 0.15f)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new DispatchTradeCaravanCommand(16, 1, 1, world.Clock.CurrentDate, 1, 60f, 180f)).IsSuccess, Is.True);
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.MilitaryDefense), Is.True);

            // Ch 10: Muster & Drill & Fortify
            Assert.That(cmds.ExecuteCommand(world, new RecruitSoldiersCommand(17, 1, 1, world.Clock.CurrentDate, 1, 45)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new TrainRegimentCommand(18, 1, 1, world.Clock.CurrentDate, 1, 14)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new EstablishFortificationCommand(19, 1, 1, world.Clock.CurrentDate, 1, 120f)).IsSuccess, Is.True);
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.StrategicOverlays), Is.True);

            // Ch 11: Adopt Tech #3 and step naturally for annual demographic growth to 700+ citizens (2 operating workshops already active)
            Assert.That(cmds.ExecuteCommand(world, new AdoptTechnologyCommand(20, 1, 1, world.Clock.CurrentDate, 1, 3)).IsSuccess, Is.True);

            for (int m = 0; m < 150 && !world.Progression.IsFeatureUnlocked(FeatureUnlockId.MonumentsAndWonders); m++)
            {
                if (polity.GranaryGrainTons > 550f)
                {
                    cmds.ExecuteCommand(world, new DispatchTradeCaravanCommand((uint)(200 + m), 1, 1, world.Clock.CurrentDate, 1, 60f, 180f));
                }
                world.StepDays(30);
            }
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.MonumentsAndWonders), Is.True,
                $"Ch 11 did not unlock naturally (Pop={world.GetSettlement(1).TotalPopulation}, Granary={polity.GranaryGrainTons:F1}t, Treasury={polity.TreasurySilverDeben:F1}d).");

            // Ch 12: Commission Grand Monument using earned treasury and expand housing/festivals as population approaches 850+
            Assert.That(polity.TreasurySilverDeben, Is.GreaterThanOrEqualTo(200f));
            Assert.That(cmds.ExecuteCommand(world, new CommissionGrandMonumentCommand(22, 1, 1, world.Clock.CurrentDate, "Royal Obelisk of Waset", 200f)).IsSuccess, Is.True);

            for (int yr = 0; yr < 25 && !world.Progression.ChronicleCompleted; yr++)
            {
                var sett = world.GetSettlement(1);
                if (sett.TotalPopulation < 860u && sett.TotalPopulation + 40u > sett.Workforce.HousingCapacity && polity.TreasurySilverDeben >= 150f)
                {
                    cmds.ExecuteCommand(world, new ConstructCivicBuildingCommand((uint)(400 + yr), 1, 1, world.Clock.CurrentDate, 1, "Mudbrick Housing Quarters", 90f));
                }
                if (polity.TreasurySilverDeben < 360f && polity.GranaryGrainTons >= 240f)
                {
                    cmds.ExecuteCommand(world, new DispatchTradeCaravanCommand((uint)(700 + yr), 1, 1, world.Clock.CurrentDate, 1, 40f, 160f));
                }
                if (polity.Stability < 0.72f && polity.TreasurySilverDeben >= 120f)
                {
                    cmds.ExecuteCommand(world, new SponsorReligiousFestivalCommand((uint)(1000 + yr), 1, 1, world.Clock.CurrentDate, 1, 80f));
                }
                world.StepDays(360);
            }

            Assert.That(world.Progression.ChronicleCompleted, Is.True,
                $"Chronicle did not complete (Pop={world.GetSettlement(1).TotalPopulation}, Stab={polity.Stability:F2}, Treasury={polity.TreasurySilverDeben:F1}).");
            Assert.That(polity.TreasurySilverDeben, Is.GreaterThanOrEqualTo(350f));
            Assert.That(polity.GranaryGrainTons, Is.GreaterThanOrEqualTo(150f));
        }

        [Test]
        public void Test03_StructuralEconomyFixes_NoDoubleCharge_StorageReopens_HarvestAndMiningTaxScoped()
        {
            // 1. ProjectFinanceEngine & MonumentSystem skip upfront-paid Urban civic projects
            var world = CreateGuided(GameDifficultyMode.Standard, 3030UL);
            var polity = world.GetPolity(1);
            var market = world.GetMarket(1);
            var cmds = new CommandProcessor();

            world.StepDays(2);
            cmds.ExecuteCommand(world, new PrioritizeCropCultivationCommand(1, 1, 1, world.Clock.CurrentDate, 1, 1));
            float limestoneBefore = market.TryGetRecord(CommodityType.LimestoneFlux, out var lr0) ? lr0.CurrentStock : 0f;
            float cedarBefore = market.TryGetRecord(CommodityType.CedarTimber, out var cr0) ? cr0.CurrentStock : 0f;
            float treasuryBefore = polity.TreasurySilverDeben;

            Assert.That(cmds.ExecuteCommand(world, new ConstructCivicBuildingCommand(2, 1, 1, world.Clock.CurrentDate, 1, "Civic Granary", 120f)).IsSuccess, Is.True);
            float treasuryAfterBuild = polity.TreasurySilverDeben;
            Assert.That(treasuryBefore - treasuryAfterBuild, Is.EqualTo(120f).Within(0.01f));

            var urbanProject = world.Monuments.Projects[world.Monuments.Projects.Count - 1];
            Assert.That(urbanProject.Category, Is.EqualTo(MonumentCategory.Urban));
            Assert.That(urbanProject.SpentBudgetDeben, Is.GreaterThanOrEqualTo(urbanProject.AllocatedBudgetDeben - 0.01f));

            // Stepping Finance directly should NOT deduct treasury again
            float tBeforeStep = polity.TreasurySilverDeben;
            Assert.That(world.Monuments.Finance.StepFinancing(urbanProject, polity, world.Politics, world.Chronicle, world.Clock.CurrentDate), Is.True);
            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(tBeforeStep).Within(0.001f));

            // 2. TradeNetworkEngine storage re-opens after temporary shortfall
            var trade = new TradeNetworkEngine();
            var storage = trade.RegisterStorage(1, 1, "Test Granary", StorageFacilityType.RoyalGranary, 500f, 0.80f, 5f);
            var polDict = new Dictionary<uint, PolityState>
            {
                [1] = new PolityState(1, "Test", initialTreasuryDeben: 2f, initialGrainTons: 100f)
            };
            trade.StepMonthly(new HistoricalDate(-1250, 2, 1), polDict, null);
            Assert.That(storage.IsOperational, Is.False);

            polDict[1].TreasurySilverDeben = 12f; // >= 2 * 5f maintenance
            trade.StepMonthly(new HistoricalDate(-1250, 3, 1), polDict, null);
            Assert.That(storage.IsOperational, Is.True);
            Assert.That(polDict[1].TreasurySilverDeben, Is.EqualTo(7f).Within(0.01f));

            // 3. AssessHarvestTithes ignores Harvested parcels outside Month 9 in Guided Chronicle
            var gov = new GovernmentEngine();
            var govPol = new PolityState(1, "TaxTest", 100f, 100f);
            govPol.AddActivePolicy(new ActivePolicy(PolicyType.StandardTaxation, "policy.village_tithes", "Guided Tithe"));
            var govSet = new SettlementState(1, 1, 1, "Sett", 1);
            var parcels = new List<FieldParcelState>();
            var parcel = FieldParcelState.CreateDefault(1, 1, 1, SoilType.AlluvialSilt);
            parcel.BaseFertility = 210;
            parcel.GrowthStage = CropGrowthStage.Harvested;
            parcels.Add(parcel);

            gov.ExecuteMonthlyAssessmentAndCollection(
                new Dictionary<uint, PolityState> { [1] = govPol },
                new[] { govSet },
                parcels,
                Array.Empty<MarketState>(),
                Array.Empty<ResourceDeposit>(),
                Array.Empty<GovernmentInstitution>(),
                Array.Empty<IndividualAgentState>(),
                new HistoricalDate(-1250, 10, 1));
            Assert.That(govPol.GranaryGrainTons, Is.EqualTo(100f).Within(0.001f));

            // 4. AssessMiningRoyalties scopes to polity territories and taxes monthly delta only
            var depForeign = new ResourceDeposit(1, 4, "Foreign Mine", CommodityType.CopperOre, ResourceTier.StrategicMetal, false, 5000f, 1.0f, 10f);
            depForeign.Extract(1000f);
            var depOwned = new ResourceDeposit(2, 1, "Owned Quarry", CommodityType.LimestoneFlux, ResourceTier.LocalResource, true, 5000f, 1.0f, 10f);
            depOwned.Extract(200f); // 20t

            var resources = new List<ResourceDeposit> { depForeign, depOwned };
            gov.ExecuteMonthlyAssessmentAndCollection(
                new Dictionary<uint, PolityState> { [1] = govPol },
                new[] { govSet },
                Array.Empty<FieldParcelState>(),
                Array.Empty<MarketState>(),
                resources,
                Array.Empty<GovernmentInstitution>(),
                Array.Empty<IndividualAgentState>(),
                new HistoricalDate(-1250, 11, 1));
            float afterFirstMining = govPol.TreasurySilverDeben;
            Assert.That(afterFirstMining, Is.GreaterThan(100f));

            // Next month with NO new extraction should yield 0 extra royalty
            gov.ExecuteMonthlyAssessmentAndCollection(
                new Dictionary<uint, PolityState> { [1] = govPol },
                new[] { govSet },
                Array.Empty<FieldParcelState>(),
                Array.Empty<MarketState>(),
                resources,
                Array.Empty<GovernmentInstitution>(),
                Array.Empty<IndividualAgentState>(),
                new HistoricalDate(-1250, 12, 1));
            Assert.That(govPol.TreasurySilverDeben, Is.EqualTo(afterFirstMining).Within(0.001f));

            // 5. MilitaryEngine defaults armament procurement to BronzeIngot (with BronzeWeapons fallback)
            var milParam = typeof(MilitaryEngine).GetMethod("ExecuteMonthlyArmamentProcurement")?.GetParameters()[6];
            Assert.That(milParam, Is.Not.Null);
            Assert.That(milParam.DefaultValue, Is.EqualTo(CommodityType.BronzeIngot));
        }
    }
}
