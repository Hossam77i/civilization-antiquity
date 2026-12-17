using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Game.Content;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Gameplay.Campaign;
using Game.Gameplay.Saves;
using Game.Gameplay.Scenarios;
using Game.International.Labor;
using Game.Presentation.Commands;
using Game.Presentation.UnityRuntime;
using Game.Runtime;
using Game.Simulation.Crafts;
using Game.Simulation.Diplomacy;
using Game.Simulation.Engines;
using Game.Simulation.Monuments;
using Game.Simulation.Population;
using Game.Simulation.Progression;
using Game.Simulation.World;
using Game.Time;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase50GuidedProgressionTests
    {
        private static SimulationWorld CreateGuided(GameDifficultyMode diff = GameDifficultyMode.Standard, ulong seed = 1442UL)
        {
            var world = BronzeAgeNileScenario.CreateGuidedChronicle(seed, diff);
            BronzeAgeNileContent.LoadIntoWorld(world);
            return world;
        }

        [Test]
        public void Test01_GuidedChronicleStarterBalanceAndDifficultyProfiles()
        {
            var relaxed = CreateGuided(GameDifficultyMode.Relaxed);
            var standard = CreateGuided(GameDifficultyMode.Standard);
            var challenging = CreateGuided(GameDifficultyMode.Challenging);

            Assert.That(standard.Progression.IsGuidedChronicle, Is.True);
            Assert.That(standard.Progression.CurrentChapterIndex, Is.EqualTo(1));
            Assert.That(standard.GetSettlement(1).TotalPopulation, Is.InRange(480u, 600u));

            var rPol = relaxed.GetPolity(1);
            var sPol = standard.GetPolity(1);
            var cPol = challenging.GetPolity(1);
            Assert.That(rPol.TreasurySilverDeben, Is.GreaterThan(sPol.TreasurySilverDeben));
            Assert.That(sPol.TreasurySilverDeben, Is.GreaterThan(cPol.TreasurySilverDeben));
            Assert.That(rPol.GranaryGrainTons, Is.GreaterThan(sPol.GranaryGrainTons));
            Assert.That(sPol.GranaryGrainTons, Is.GreaterThan(cPol.GranaryGrainTons));

            // Sandbox scenario opens every feature immediately
            var sandbox = BronzeAgeNileScenario.CreateDefault(1442UL);
            BronzeAgeNileContent.LoadIntoWorld(sandbox);
            Assert.That(sandbox.Progression.PlayMode, Is.EqualTo(GamePlayMode.Sandbox));
            Assert.That(sandbox.Progression.IsFeatureUnlocked(FeatureUnlockId.MilitaryDefense), Is.True);
            Assert.That(sandbox.Progression.IsFeatureUnlocked(FeatureUnlockId.DiplomacyAndEnvoys), Is.True);

            // Guided Chronicle vs Sandbox isolation: no Day-0 Karnak temple leak, village hearth district only, realistic village literacy < 18%, CropId=2 registered
            Assert.That(standard.Culture.GetOrCreateSettlementCulture(1).Institutions.Count, Is.EqualTo(0),
                "Guided Chronicle must not inherit Sandbox Great Amun Sanctuary on Day 0.");
            var guidedMuni = standard.Municipalities.GetMunicipality(1);
            Assert.That(guidedMuni.Districts.Count, Is.EqualTo(1), "Guided Chronicle should start with only Waset Village Hearth.");
            Assert.That(guidedMuni.Districts[0].Name, Is.EqualTo("Waset Village Hearth"));
            Assert.That(standard.GetSettlement(1).Workforce.EducationLiteracyRate01, Is.LessThan(0.18f),
                "Guided Day-0 literacy must remain below 18% so opt_sothic_calendar is earned in Ch 7.");
            Assert.That(standard.Crops.ContainsKey(2), Is.True, "Six-Row Barley (CropId=2) must be registered.");

            // ScenarioWorldFactory configures difficulty, content pack, and real non-Nile PlayerKingdomId
            var facGuided = ScenarioWorldFactory.CreateWorldForScenario("GuidedChronicle", 1442UL, GameDifficultyMode.Relaxed);
            Assert.That(facGuided.Progression.IsGuidedChronicle, Is.True);
            Assert.That(facGuided.Progression.Difficulty, Is.EqualTo(GameDifficultyMode.Relaxed));
            Assert.That(facGuided.Technologies.Count, Is.GreaterThanOrEqualTo(15));
            Assert.That(facGuided.Crops.ContainsKey(2), Is.True);

            var aegean = ScenarioWorldFactory.CreateWorldForScenario("AegeanBronze", 1442UL);
            var mesopotamia = ScenarioWorldFactory.CreateWorldForScenario("Mesopotamian", 1442UL);
            var oldKingdom = ScenarioWorldFactory.CreateWorldForScenario("OldKingdom", 1442UL);
            Assert.That(aegean.Progression.PlayerKingdomId, Is.EqualTo(10u));
            Assert.That(mesopotamia.Progression.PlayerKingdomId, Is.EqualTo(20u));
            Assert.That(oldKingdom.Progression.PlayerKingdomId, Is.EqualTo(30u));
        }

        [Test]
        public void Test02_ChapterProgressionFeatureDiscoveryAndFull12ChapterWalkthrough()
        {
            var world = CreateGuided(GameDifficultyMode.Standard, 2026UL);
            var cmds = new CommandProcessor();
            var polity = world.GetPolity(1);

            // Ch 1 start: domain tabs initially locked
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.FarmlandPanel), Is.False);
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.MilitaryDefense), Is.False);

            // t1_observe_realm completes after Day 1 -> unlocks FarmlandPanel
            world.StepDays(1);
            Assert.That(world.Progression.FindTaskRuntime("t1_observe_realm").Status, Is.EqualTo(ProgressionTaskStatus.Claimed));
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.FarmlandPanel), Is.True);
            Assert.That(world.Progression.FindTaskRuntime("t1_sow_first_field").Status, Is.EqualTo(ProgressionTaskStatus.Active));

            // Natural early action before Ch2: sow crops & test Ch1 -> Ch2 unlock
            Assert.That(cmds.ExecuteCommand(world, new PrioritizeCropCultivationCommand(1, 1, 1, world.Clock.CurrentDate, 1, 1)).IsSuccess, Is.True);
            Assert.That(world.Progression.FindTaskRuntime("t1_sow_first_field").Status, Is.EqualTo(ProgressionTaskStatus.Claimed));
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.ConstructionPanel), Is.True);
            Assert.That(world.Progression.FindTaskRuntime("t2_cultivate_two_fields").Status, Is.EqualTo(ProgressionTaskStatus.Claimed));
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.IrrigationControls), Is.True);

            // Ch 2: Optional Barley + Irrigate Sluice + Vaulted Granary
            Assert.That(cmds.ExecuteCommand(world, new PrioritizeCropCultivationCommand(2, 1, 1, world.Clock.CurrentDate, 1, 2)).IsSuccess, Is.True);
            Assert.That(world.Progression.FindTaskRuntime("opt_barley_resilience").Status, Is.EqualTo(ProgressionTaskStatus.Claimed));

            Assert.That(cmds.ExecuteCommand(world, new AuthorizeIrrigationCanalCommand(3, 1, 1, world.Clock.CurrentDate, 1, 120f)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new ConstructCivicBuildingCommand(4, 1, 1, world.Clock.CurrentDate, 1, "Municipal Granary", 120f)).IsSuccess, Is.True);
            Assert.That(world.Progression.FindTaskRuntime("t2_expand_granary").Status, Is.EqualTo(ProgressionTaskStatus.Claimed));
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.WorkforceAndHousing), Is.True);
            Assert.That(world.Progression.CurrentChapterIndex, Is.GreaterThanOrEqualTo(3));

            // Ch 3: Housing -> adds +40 citizens -> 560+
            Assert.That(cmds.ExecuteCommand(world, new ConstructCivicBuildingCommand(5, 1, 1, world.Clock.CurrentDate, 1, "Mudbrick Housing Quarters", 90f)).IsSuccess, Is.True);
            Assert.That(world.GetSettlement(1).TotalPopulation, Is.GreaterThanOrEqualTo(560u));
            Assert.That(world.Progression.FindTaskRuntime("t3_grow_population").Status, Is.EqualTo(ProgressionTaskStatus.Claimed));

            // Verify 9-role + Unassigned conservation strictly intact after population rewards
            var wf = world.GetSettlement(1).Workforce;
            uint roleSum = wf.Farmers + wf.Laborers + wf.Artisans + wf.Merchants +
                           wf.Soldiers + wf.Officials + wf.Specialists +
                           wf.Priests + wf.Scribes + wf.Unassigned;
            Assert.That(roleSum, Is.EqualTo(world.GetSettlement(1).TotalPopulation));

            // Ch 4: Foundry & natural Timber/Stone accumulation (NO synthetic market hacks!)
            Assert.That(cmds.ExecuteCommand(world, new ConstructCivicBuildingCommand(6, 1, 1, world.Clock.CurrentDate, 1, "Bronze Foundry", 180f)).IsSuccess, Is.True);
            for (int w = 0; w < 26 && !world.Progression.IsFeatureUnlocked(FeatureUnlockId.TradeAndMarkets); w++)
            {
                world.StepDays(7);
            }
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.TradeAndMarkets), Is.True,
                "Ch 4 t4_material_stockpile must complete organically via simulation inflows without market hacks.");

            // Verify player-built Bronze Foundry remains Operating after crossing weekly ticks (no MissingWorkers stall)
            int operatingWs = 0;
            for (int wi = 0; wi < world.Workshops.Count; wi++)
            {
                if (world.Workshops[wi].KingdomId == 1 && world.Workshops[wi].OperationalStatus == WorkshopOperationalStatus.Operating)
                    operatingWs++;
            }
            Assert.That(operatingWs, Is.GreaterThanOrEqualTo(2),
                "Both starter kiln and player-built Bronze Foundry must stay Operating across weekly ticks.");

            // Ch 5: Charter Market & Dispatch First Trade
            Assert.That(cmds.ExecuteCommand(world, new EstablishMarketplaceCommand(7, 1, 1, world.Clock.CurrentDate, 1, 100f)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new DispatchTradeCaravanCommand(8, 1, 1, world.Clock.CurrentDate, 1, 40f, 160f)).IsSuccess, Is.True);
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.GovernanceAndTaxation), Is.True);

            // Ch 6: Sustainability & Fiscal Edict (step to harvest if needed so granary >= 120t organically)
            for (int m = 0; m < 12 && world.Progression.FindTaskRuntime("t6_public_order").Status != ProgressionTaskStatus.Claimed; m++)
            {
                world.StepDays(30);
            }
            Assert.That(world.Progression.FindTaskRuntime("t6_public_order").Status, Is.EqualTo(ProgressionTaskStatus.Claimed));
            Assert.That(cmds.ExecuteCommand(world, new SetTaxPolicyCommand(9, 1, 1, world.Clock.CurrentDate, 1, 0.06f)).IsSuccess, Is.True);
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.EducationAndResearch), Is.True);

            // Ch 7: Charter School & Adopt First Tech; opt_sothic_calendar must NOT have pre-completed before Ch 7
            Assert.That(world.Progression.FindTaskRuntime("opt_sothic_calendar").Status, Is.Not.EqualTo(ProgressionTaskStatus.Claimed));
            Assert.That(cmds.ExecuteCommand(world, new EstablishScribalAcademyCommand(10, 1, 1, world.Clock.CurrentDate, 1, 120f)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new AdoptTechnologyCommand(11, 1, 1, world.Clock.CurrentDate, 1, 2)).IsSuccess, Is.True);
            world.StepDays(5);
            Assert.That(world.GetSettlement(1).Workforce.EducationLiteracyRate01, Is.GreaterThanOrEqualTo(0.18f),
                "Earned LiteracyBoost rewards must persist across daily ReconcileWorkforceAllocations ticks.");
            Assert.That(world.Progression.FindTaskRuntime("opt_sothic_calendar").Status, Is.EqualTo(ProgressionTaskStatus.Claimed));
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.CultureAndTemples), Is.True);

            // Ch 8: t8_found_temple must still be Active (NOT auto-completed on Day 0!) before consecrating a temple
            Assert.That(world.Progression.FindTaskRuntime("t8_found_temple").Status, Is.EqualTo(ProgressionTaskStatus.Active),
                "t8_found_temple must wait for player temple consecration (no Sandbox Great Amun Sanctuary leak).");
            Assert.That(cmds.ExecuteCommand(world, new FoundCulturalTempleCommand(12, 1, 1, world.Clock.CurrentDate, 1, "Sanctuary of Amun", 160f)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new SponsorReligiousFestivalCommand(13, 1, 1, world.Clock.CurrentDate, 1, 80f)).IsSuccess, Is.True);
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.DiplomacyAndEnvoys), Is.True);

            // Ch 9: Send Envoy, Sign Bilateral Trade Accord & Second Caravan
            Assert.That(cmds.ExecuteCommand(world, new DispatchDiplomaticEnvoyCommand(14, 1, 1, world.Clock.CurrentDate, 3, "Cedar Pact")).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new ProposeBilateralTreatyCommand(15, 1, 1, world.Clock.CurrentDate, TreatyType.BilateralTradeAgreement, 3, 360, 0.15f)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new DispatchTradeCaravanCommand(16, 1, 1, world.Clock.CurrentDate, 1, 40f, 160f)).IsSuccess, Is.True);
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.MilitaryDefense), Is.True);

            // Ch 10: Muster 75+ Guards & Drill to >= 70% readiness & Fortify
            Assert.That(cmds.ExecuteCommand(world, new RecruitSoldiersCommand(17, 1, 1, world.Clock.CurrentDate, 1, 45)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new TrainRegimentCommand(18, 1, 1, world.Clock.CurrentDate, 1, 14)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new TrainRegimentCommand(180, 1, 1, world.Clock.CurrentDate, 1, 14)).IsSuccess, Is.True);
            Assert.That(cmds.ExecuteCommand(world, new EstablishFortificationCommand(19, 1, 1, world.Clock.CurrentDate, 1, 120f)).IsSuccess, Is.True);
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.StrategicOverlays), Is.True);

            // Ch 11: Diversified economy organically (NO synthetic cohorts/stock/treasury injection!)
            Assert.That(cmds.ExecuteCommand(world, new AdoptTechnologyCommand(20, 1, 1, world.Clock.CurrentDate, 1, 3)).IsSuccess, Is.True);
            for (int yr = 0; yr < 20 && !world.Progression.IsFeatureUnlocked(FeatureUnlockId.MonumentsAndWonders); yr++)
            {
                world.StepDays(360);
            }
            Assert.That(world.Progression.IsFeatureUnlocked(FeatureUnlockId.MonumentsAndWonders), Is.True,
                "Ch 11 must complete organically via real workshop operation and natural demographic growth.");

            // Ch 12: t12_build_monument must NOT auto-complete from early Urban civic buildings
            Assert.That(world.Progression.FindTaskRuntime("t12_build_monument").Status, Is.EqualTo(ProgressionTaskStatus.Active),
                "t12_build_monument must not auto-complete from Ch 2-4 Urban civic projects.");
            Assert.That(cmds.ExecuteCommand(world, new CommissionGrandMonumentCommand(22, 1, 1, world.Clock.CurrentDate, "Royal Obelisk of Waset", 200f)).IsSuccess, Is.True);

            for (int yr = 0; yr < 25 && !world.Progression.ChronicleCompleted; yr++)
            {
                if (polity.TreasurySilverDeben < 350f && polity.GranaryGrainTons >= 120f)
                {
                    cmds.ExecuteCommand(world, new DispatchTradeCaravanCommand((uint)(300 + yr), 1, 1, world.Clock.CurrentDate, 1, 40f, 160f));
                }
                world.StepDays(360);
            }

            Assert.That(world.Progression.ChronicleCompleted, Is.True,
                $"Chronicle should complete organically (pop={world.GetSettlement(1).TotalPopulation}, treasury={polity.TreasurySilverDeben:F1}, stab={polity.Stability:F2}).");
            Assert.That(world.Progression.CurrentChapterIndex, Is.EqualTo(12));
            Assert.That(world.Progression.CompletedMilestones.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(world.Progression.IsLexiconTermUnlocked("Peret"), Is.True,
                "UnlockAllFeaturesAndLexicon on ChronicleCompleted must unlock all lexicon terms.");
        }

        [Test]
        public void Test03_TransactionalRewardIdempotencyAndStorageOverflowFallback()
        {
            var world = CreateGuided(GameDifficultyMode.Standard, 3333UL);
            world.Progression.AutoClaimOnComplete = false;
            var cmds = new CommandProcessor();
            var polity = world.GetPolity(1);

            // Fill both crown granary and settlement warehouse to capacity ceiling to verify deterministic grain overflow -> Deben silver fallback
            polity.GranaryGrainTons = RewardDeliveryService.DefaultCrownGranaryCapTons;
            for (int i = 0; i < world.Trade.Storages.Count; i++)
            {
                var st = world.Trade.Storages[i];
                if (st != null && st.SettlementId == 1)
                {
                    st.AddStock(CommodityType.GrainEmmerWheat, Math.Max(0f, st.CapacityTons - st.TotalStoredTons));
                }
            }
            float silverBefore = polity.TreasurySilverDeben;

            world.StepDays(1); // Completes t1_observe_realm -> waits in Completed status
            Assert.That(world.Progression.FindTaskRuntime("t1_observe_realm").Status, Is.EqualTo(ProgressionTaskStatus.Completed));

            var claim1 = new ClaimProgressionTaskRewardCommand(101, 1, 1, world.Clock.CurrentDate, "t1_observe_realm");
            var res1 = cmds.ExecuteCommand(world, claim1);
            Assert.That(res1.IsSuccess, Is.True);

            // Duplicate claim / double-tap must be strictly rejected without duplicate payouts
            float silverAfterClaim1 = polity.TreasurySilverDeben;
            var claim2 = new ClaimProgressionTaskRewardCommand(102, 1, 1, world.Clock.CurrentDate, "t1_observe_realm");
            var res2 = cmds.ExecuteCommand(world, claim2);
            Assert.That(res2.IsSuccess, Is.False);
            Assert.That(res2.Status, Is.EqualTo(CommandStatus.Rejected));
            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(silverAfterClaim1));

            // Verify receipt recorded storage cap handling
            Assert.That(world.Progression.Receipts.Count, Is.EqualTo(1));
            Assert.That(silverAfterClaim1, Is.GreaterThan(silverBefore + 25f)); // includes overflow conversion

            // Non-operational storage must NOT swallow grain overflow; must convert to silver
            var closedWorld = CreateGuided(GameDifficultyMode.Standard, 3334UL);
            closedWorld.Progression.AutoClaimOnComplete = false;
            var cPol = closedWorld.GetPolity(1);
            cPol.GranaryGrainTons = RewardDeliveryService.DefaultCrownGranaryCapTons;
            for (int i = 0; i < closedWorld.Trade.Storages.Count; i++)
            {
                if (closedWorld.Trade.Storages[i].SettlementId == 1)
                    closedWorld.Trade.Storages[i].IsOperational = false;
            }
            closedWorld.StepDays(1);
            var t1Def = ProgressionCatalog.FindTask("t1_observe_realm");
            Assert.That(RewardDeliveryService.TryCommitTaskReward(closedWorld, closedWorld.Progression, t1Def, out var closedReceipt, out _), Is.True);
            Assert.That(closedReceipt.GrainGrantedTons, Is.EqualTo(0f));
            Assert.That(closedReceipt.OverflowConvertedToSilver, Is.GreaterThan(0f),
                "Closed/non-operational storage must route grain overflow to silver rather than dropping it.");

            // Secondary commodity overflow above market cap routes to storage or silver fallback
            var secWorld = CreateGuided(GameDifficultyMode.Standard, 3335UL);
            var secMkt = secWorld.GetMarket(1);
            if (secMkt.TryGetRecord(CommodityType.CopperOre, out var oreRec))
            {
                oreRec.CurrentStock = secMkt.StorageCapacityUnits;
                secMkt.UpdateRecord(oreRec);
            }
            for (int i = 0; i < secWorld.Trade.Storages.Count; i++)
            {
                if (secWorld.Trade.Storages[i].SettlementId == 1)
                    secWorld.Trade.Storages[i].IsOperational = false;
            }
            var t4Def = ProgressionCatalog.FindTask("t4_operate_foundry");
            Assert.That(RewardDeliveryService.TryCommitTaskReward(secWorld, secWorld.Progression, t4Def, out var secReceipt, out _), Is.True);
            Assert.That(secReceipt.OverflowConvertedToSilver, Is.GreaterThan(0f),
                "Secondary commodity overflow when market & storages are full/closed must convert to silver.");
        }

        [Test]
        public void Test04_DistressNoSoftlockAndAntiExploitRoyalRelief()
        {
            var world = CreateGuided(GameDifficultyMode.Standard, 4444UL);
            var cmds = new CommandProcessor();
            var polity = world.GetPolity(1);

            // Cannot exploit Royal Relief when economy is Normal
            var normalAttempt = cmds.ExecuteCommand(world, new RequestEmergencyAssistanceCommand(201, 1, 1, world.Clock.CurrentDate, "TestAbuse"));
            Assert.That(normalAttempt.IsSuccess, Is.False);

            // Pausing a workshop by player must NOT trigger BrokenSupplyChain
            var ws0 = world.Workshops[0];
            ws0.IsPausedByPlayer = true;
            ws0.OperationalStatus = WorkshopOperationalStatus.TemporarilyInactive;
            EconomicHealthMonitor.Evaluate(world, world.Progression);
            Assert.That((world.Progression.HealthSnapshot.Drivers & DistressDriverFlags.BrokenSupplyChain) == 0, Is.True,
                "Player-paused workshops must be excluded from BrokenSupplyChain.");
            ws0.IsPausedByPlayer = false;
            ws0.OperationalStatus = WorkshopOperationalStatus.Operating;

            // Simulate multi-vector distress: zero treasury, near-starvation granary, dry copper/timber, high discontent
            polity.TreasurySilverDeben = 0f;
            polity.GranaryGrainTons = 12f;
            polity.PublicDiscontent = 0.72f;
            polity.Stability = 0.28f;
            var mkt = world.GetMarket(1);
            if (mkt.TryGetRecord(CommodityType.CopperOre, out var cr)) { cr.CurrentStock = 2f; mkt.UpdateRecord(cr); }
            if (mkt.TryGetRecord(CommodityType.CedarTimber, out var tr)) { tr.CurrentStock = 2f; mkt.UpdateRecord(tr); }
            if (mkt.TryGetRecord(CommodityType.LimestoneFlux, out var lr)) { lr.CurrentStock = 2f; mkt.UpdateRecord(lr); }

            world.StepDays(1);

            Assert.That(world.Progression.HealthSnapshot.HealthLevel, Is.EqualTo(EconomicHealthLevel.Level3_EmergencyAssistance));
            Assert.That((world.Progression.HealthSnapshot.Drivers & DistressDriverFlags.FoodShortage) != 0, Is.True);
            Assert.That((world.Progression.HealthSnapshot.Drivers & DistressDriverFlags.TreasuryBankrupt) != 0, Is.True);
            Assert.That((world.Progression.HealthSnapshot.Drivers & DistressDriverFlags.MaterialsDry) != 0, Is.True);
            Assert.That(world.Progression.HealthSnapshot.AssistanceAvailableNow, Is.True);

            // Multiple Evaluate() calls on the same day must NOT inflate ConsecutiveDistressDays
            int distressDayBefore = world.Progression.HealthSnapshot.ConsecutiveDistressDays;
            for (int k = 0; k < 12; k++) EconomicHealthMonitor.Evaluate(world, world.Progression);
            Assert.That(world.Progression.HealthSnapshot.ConsecutiveDistressDays, Is.EqualTo(distressDayBefore),
                "Same-day re-evaluations must not increment ConsecutiveDistressDays.");

            // Recovery tasks activated cleanly
            Assert.That(world.Progression.FindTaskRuntime("rec_food_emergency").IsRecoveryActive, Is.True);
            Assert.That(world.Progression.FindTaskRuntime("rec_treasury_relief").IsRecoveryActive, Is.True);

            // Player-requested emergency relief stabilizes survival floor, writes back market structs, and does NOT stack recovery task bonuses same-tick
            float silverBeforeRelief = polity.TreasurySilverDeben;
            var reliefRes = cmds.ExecuteCommand(world, new RequestEmergencyAssistanceCommand(202, 1, 1, world.Clock.CurrentDate, "DistressTest"));
            Assert.That(reliefRes.IsSuccess, Is.True);
            Assert.That(polity.GranaryGrainTons, Is.GreaterThan(40f));
            Assert.That(polity.TreasurySilverDeben - silverBeforeRelief, Is.InRange(70f, 80f),
                "Royal Relief should grant bounded +75d without same-tick rec_treasury_relief or rec_food_emergency stacking.");
            Assert.That(world.Progression.FindTaskRuntime("rec_treasury_relief").Status, Is.Not.EqualTo(ProgressionTaskStatus.Claimed));
            Assert.That(world.Progression.FindTaskRuntime("rec_food_emergency").Status, Is.Not.EqualTo(ProgressionTaskStatus.Claimed));
            Assert.That(mkt.TryGetRecord(CommodityType.CopperOre, out var crAfter) && crAfter.CurrentStock >= 25f, Is.True,
                "Royal Relief must write CopperOre struct back into market via UpdateRecord.");
            Assert.That(mkt.TryGetRecord(CommodityType.CedarTimber, out var trAfter) && trAfter.CurrentStock >= 25f, Is.True,
                "Royal Relief must write CedarTimber struct back into market via UpdateRecord.");
            Assert.That(world.Progression.TotalReliefGrantsUsed, Is.EqualTo(1));

            // Dormant recovery task cleanup: when FoodShortage clears below 60t target (e.g. 50t), rec_food_emergency resets to Locked
            polity.GranaryGrainTons = 35f;
            GuidedProgressionEngine.EvaluateStep(world, allowAutoRelief: false);
            Assert.That(world.Progression.FindTaskRuntime("rec_food_emergency").Status, Is.EqualTo(ProgressionTaskStatus.Active));
            polity.GranaryGrainTons = 50f; // >= 45t distress floor, < 60t recovery target
            GuidedProgressionEngine.EvaluateStep(world, allowAutoRelief: false);
            Assert.That(world.Progression.FindTaskRuntime("rec_food_emergency").Status, Is.EqualTo(ProgressionTaskStatus.Locked),
                "Dormant recovery tasks must reset to Locked once distress clears without completing target.");

            // Cooldown blocks immediate second exploit even if player drains funds manually again
            polity.TreasurySilverDeben = 0f;
            polity.GranaryGrainTons = 10f;
            var cdAttempt = cmds.ExecuteCommand(world, new RequestEmergencyAssistanceCommand(203, 1, 1, world.Clock.CurrentDate, "CooldownTest"));
            Assert.That(cdAttempt.IsSuccess, Is.False);
            Assert.That(world.Progression.HealthSnapshot.AssistanceCooldownRemainingDays, Is.GreaterThan(0));

            // Sustained Level 3 emergency auto-triggers survival convoy after cooldown & consecutive distress threshold
            world.StepDays(55);
            Assert.That(world.Progression.TotalReliefGrantsUsed, Is.EqualTo(2));
            Assert.That(world.GetSettlement(1).TotalPopulation, Is.GreaterThan(100u));

            // Zero-benefit relief charge burn guard: Level 2 distress from non-resource drivers when above all relief caps must not burn a grant
            var noBurnWorld = CreateGuided(GameDifficultyMode.Standard, 4445UL);
            var nbPol = noBurnWorld.GetPolity(1);
            nbPol.TreasurySilverDeben = 250f;
            nbPol.GranaryGrainTons = 200f;
            nbPol.PublicDiscontent = 0.10f;
            nbPol.Stability = 0.85f;
            noBurnWorld.GetSettlement(1).Workforce.HousingNeed01 = 0.40f; // moderate #1: HousingDeficit
            var relByblos = noBurnWorld.Diplomacy.GetOrCreateRelationship(1, 3);
            relByblos.Hostility = 0.85f; // moderate #2: TradeDisruption -> Level 2
            EconomicHealthMonitor.Evaluate(noBurnWorld, noBurnWorld.Progression);
            Assert.That(noBurnWorld.Progression.HealthSnapshot.HealthLevel, Is.EqualTo(EconomicHealthLevel.Level2_GuidedRecovery));
            bool granted = EconomicHealthMonitor.TryGrantEmergencyAssistance(noBurnWorld, noBurnWorld.Progression, playerRequested: true, out _);
            Assert.That(granted, Is.False, "0-benefit relief must be refused without burning a relief charge.");
            Assert.That(noBurnWorld.Progression.TotalReliefGrantsUsed, Is.EqualTo(0));
        }

        [Test]
        public void Test05_SaveSchemaV5RoundtripAndLegacyMigrationsV2V3V4AndZeroGC()
        {
            var world = CreateGuided(GameDifficultyMode.Challenging, 5555UL);
            var cmds = new CommandProcessor();
            world.StepDays(2);
            cmds.ExecuteCommand(world, new PrioritizeCropCultivationCommand(301, 1, 1, world.Clock.CurrentDate, 1, 1));

            var saveData = SaveLoadCoordinator.Save(world);
            Assert.That(saveData.Version, Is.EqualTo(5));
            Assert.That(saveData.GuidedProgression.HasGuidedProgressionData, Is.True);

            var restored = new SimulationWorld(1UL, world.Clock.CurrentDate);
            SaveLoadCoordinator.Restore(restored, saveData);

            Assert.That(restored.Progression.PlayMode, Is.EqualTo(GamePlayMode.GuidedChronicle));
            Assert.That(restored.Progression.Difficulty, Is.EqualTo(GameDifficultyMode.Challenging));
            Assert.That(restored.Progression.FindTaskRuntime("t1_sow_first_field").Status, Is.EqualTo(ProgressionTaskStatus.Claimed));
            Assert.That(restored.Progression.IsFeatureUnlocked(FeatureUnlockId.ConstructionPanel), Is.True);
            Assert.That(restored.Progression.Receipts.Count, Is.EqualTo(world.Progression.Receipts.Count));
            Assert.That(restored.Progression.HasCommittedTransaction(RewardDeliveryService.BuildTaskTransactionId("t1_sow_first_field")), Is.True);

            // Verify claiming after restore never double-grants
            float silverPostRestore = restored.GetPolity(1).TreasurySilverDeben;
            var dupClaim = cmds.ExecuteCommand(restored, new ClaimProgressionTaskRewardCommand(302, 1, 1, restored.Clock.CurrentDate, "t1_sow_first_field"));
            Assert.That(dupClaim.IsSuccess, Is.False);
            Assert.That(restored.GetPolity(1).TreasurySilverDeben, Is.EqualTo(silverPostRestore));

            // Verify Save/Restore while in Level 2+ distress does NOT mutate ConsecutiveDistressDays
            var distWorld = CreateGuided(GameDifficultyMode.Standard, 5556UL);
            distWorld.GetPolity(1).TreasurySilverDeben = 2f;
            distWorld.GetPolity(1).GranaryGrainTons = 10f;
            distWorld.StepDays(3);
            int daysBeforeSave = distWorld.Progression.HealthSnapshot.ConsecutiveDistressDays;
            Assert.That(daysBeforeSave, Is.GreaterThanOrEqualTo(1));
            var distSave = SaveLoadCoordinator.Save(distWorld);
            var distRestored = new SimulationWorld(1UL, distWorld.Clock.CurrentDate);
            SaveLoadCoordinator.Restore(distRestored, distSave);
            Assert.That(distRestored.Progression.HealthSnapshot.ConsecutiveDistressDays, Is.EqualTo(daysBeforeSave),
                "Save/Restore during distress must preserve ConsecutiveDistressDays identically.");

            // Verify explicit v2, v3, v4 -> v5 migration compatibility without throwing or locking domains
            foreach (int legacyVer in new[] { 2, 3, 4 })
            {
                var legacySave = SaveLoadCoordinator.Save(BronzeAgeNileScenario.CreateDefault(77UL));
                legacySave.Version = legacyVer;
                legacySave.GuidedProgression.HasGuidedProgressionData = false;

                var migrated = new SimulationWorld(1UL, legacySave.TimeClockData.ToDate());
                SaveLoadCoordinator.Restore(migrated, legacySave);
                Assert.That(migrated.Progression.PlayMode, Is.EqualTo(GamePlayMode.Sandbox), $"Version {legacyVer} should migrate cleanly to Sandbox.");
                Assert.That(migrated.Progression.IsFeatureUnlocked(FeatureUnlockId.DiplomacyAndEnvoys), Is.True);
            }

            // Steady-state daily tick allocation budget check (< 256 bytes)
            world.StepDays(1); // warmup
            while ((world.Clock.TotalDaysElapsed + 1) % 7 == 0 || world.Clock.CurrentDate.Day >= 29)
            {
                world.StepDays(1);
            }
            long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(1);
            long afterAlloc = GC.GetAllocatedBytesForCurrentThread();
            Assert.That(afterAlloc - beforeAlloc, Is.LessThan(256L), "Steady-state GuidedChronicle daily tick must remain allocation-free.");
        }

        [Test]
        public void Test06_DeterministicReplayAndMultiDecadeLongRunAndLocalizationParity()
        {
            // 1. Strict deterministic replay equivalence
            var a = CreateGuided(GameDifficultyMode.Standard, 9999UL);
            var b = CreateGuided(GameDifficultyMode.Standard, 9999UL);
            a.StepDays(360 * 3); // 3 years
            b.StepDays(360 * 3);
            Assert.That(a.GetPolity(1).TreasurySilverDeben, Is.EqualTo(b.GetPolity(1).TreasurySilverDeben).Within(0.001f));
            Assert.That(a.GetPolity(1).GranaryGrainTons, Is.EqualTo(b.GetPolity(1).GranaryGrainTons).Within(0.001f));
            Assert.That(a.GetSettlement(1).TotalPopulation, Is.EqualTo(b.GetSettlement(1).TotalPopulation));

            // 2. Developer Reveal QA toggle does not fake progression completion (and is rejected via command in non-dev/release builds)
            var cmds = new CommandProcessor();
            var devCmdResult = cmds.ExecuteCommand(a, new SetProgressionDeveloperRevealCommand(1, 1, 1, a.Clock.CurrentDate, true));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Assert.That(devCmdResult.IsSuccess, Is.True);
            Assert.That(a.Progression.IsFeatureUnlocked(FeatureUnlockId.MilitaryDefense), Is.True);
            Assert.That(a.Progression.FindTaskRuntime("t10_recruit_guards").Status, Is.Not.EqualTo(ProgressionTaskStatus.Claimed));
            cmds.ExecuteCommand(a, new SetProgressionDeveloperRevealCommand(2, 1, 1, a.Clock.CurrentDate, false));
            Assert.That(a.Progression.IsFeatureUnlocked(FeatureUnlockId.MilitaryDefense), Is.False);
#else
            Assert.That(devCmdResult.IsSuccess, Is.False, "SetProgressionDeveloperRevealCommand must be rejected in release builds.");
            Assert.That(a.Progression.DeveloperRevealAll, Is.False);
            // Verify internal DeveloperRevealAll toggle still never fakes task completion
            a.Progression.DeveloperRevealAll = true;
            Assert.That(a.Progression.IsFeatureUnlocked(FeatureUnlockId.MilitaryDefense), Is.True);
            Assert.That(a.Progression.FindTaskRuntime("t10_recruit_guards").Status, Is.Not.EqualTo(ProgressionTaskStatus.Claimed));
            a.Progression.DeveloperRevealAll = false;
            Assert.That(a.Progression.IsFeatureUnlocked(FeatureUnlockId.MilitaryDefense), Is.False);
#endif

            // 3. Long-run 25-year Guided Chronicle survival check
            var longRun = CreateGuided(GameDifficultyMode.Standard, 1442UL);
            longRun.StepDays(360 * 25);
            Assert.That(longRun.GetSettlement(1).TotalPopulation, Is.GreaterThan(150u));
            Assert.That(float.IsNaN(longRun.GetPolity(1).TreasurySilverDeben), Is.False);
            Assert.That(longRun.GetPolity(1).GranaryGrainTons, Is.GreaterThanOrEqualTo(0f));

            // 4. Exact EN / AR Localization Key Parity verification
            string enFile = "/home/aclies/Assets/_Game/UI/Localization/Resources/Localization/strings_en.json";
            string arFile = "/home/aclies/Assets/_Game/UI/Localization/Resources/Localization/strings_ar.json";
            var enSet = ExtractJsonKeys(File.ReadAllText(enFile));
            var arSet = ExtractJsonKeys(File.ReadAllText(arFile));

            enSet.SymmetricExceptWith(arSet);
            Assert.That(enSet.Count, Is.EqualTo(0), "English and Arabic localization tables must have zero symmetric key difference.");
        }

        private static HashSet<string> ExtractJsonKeys(string json)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            var matches = Regex.Matches(json, "\"key\"\\s*:\\s*\"([^\"]+)\"");
            for (int i = 0; i < matches.Count; i++)
                set.Add(matches[i].Groups[1].Value);
            return set;
        }

        [Test]
        public void Test07_MultiDifficulty5YearBalanceAndStorageFullAndWorkshopStallRecovery()
        {
            foreach (var diff in new[] { GameDifficultyMode.Relaxed, GameDifficultyMode.Standard, GameDifficultyMode.Challenging })
            {
                var w = CreateGuided(diff, 7001UL);
                w.StepDays(360 * 5); // 5 full years without player intervention still remains recoverable & solvent
                var pol = w.GetPolity(1);
                Assert.That(w.GetSettlement(1).TotalPopulation, Is.GreaterThan(200u), $"Pop should stay viable in {diff} over 5 years.");
                Assert.That(pol.TreasurySilverDeben, Is.GreaterThanOrEqualTo(0f));
                Assert.That(pol.GranaryGrainTons, Is.GreaterThanOrEqualTo(0f));
            }

            // Broken Supply Chain & Storage Full (both market AND StorageFacility) distress trigger + Royal Relief clearance
            var world = CreateGuided(GameDifficultyMode.Standard, 7002UL);
            var mkt = world.GetMarket(1);
            if (mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var wg))
            {
                wg.CurrentStock = mkt.StorageCapacityUnits;
                mkt.UpdateRecord(wg);
            }
            if (mkt.TryGetRecord(CommodityType.CopperOre, out var cr))
            {
                cr.CurrentStock = 0f;
                mkt.UpdateRecord(cr);
            }
            if (mkt.TryGetRecord(CommodityType.CedarTimber, out var ct))
            {
                ct.CurrentStock = 0f;
                mkt.UpdateRecord(ct);
            }
            var storageFac = world.Trade.Storages[0];
            storageFac.AddStock(CommodityType.GrainEmmerWheat, Math.Max(0f, storageFac.CapacityTons - storageFac.TotalStoredTons));
            float sfCapBefore = storageFac.CapacityTons;

            // Also push granary under warning so relief becomes eligible alongside storage-full driver
            world.GetPolity(1).GranaryGrainTons = 18f;
            world.GetPolity(1).TreasurySilverDeben = 8f;
            world.StepDays(10); // run workshops to detect broken chain + storage full

            Assert.That(world.Progression.HealthSnapshot.HealthLevel, Is.GreaterThanOrEqualTo(EconomicHealthLevel.Level2_GuidedRecovery));
            Assert.That((world.Progression.HealthSnapshot.Drivers & DistressDriverFlags.StorageFull) != 0, Is.True);

            var cmds = new CommandProcessor();
            float capBefore = mkt.StorageCapacityUnits;
            var relief = cmds.ExecuteCommand(world, new RequestEmergencyAssistanceCommand(501, 1, 1, world.Clock.CurrentDate, "StorageAndChainRelief"));
            Assert.That(relief.IsSuccess, Is.True);
            Assert.That(mkt.StorageCapacityUnits, Is.GreaterThan(capBefore)); // market storage pressure relieved
            Assert.That(storageFac.CapacityTons, Is.GreaterThan(sfCapBefore), "StorageFacility fullness must also be expanded by Royal Relief.");
            Assert.That(mkt.TryGetRecord(CommodityType.CopperOre, out var crPost) && crPost.CurrentStock >= 25f, Is.True,
                "CopperOre relief must persist in market record.");
            Assert.That(mkt.TryGetRecord(CommodityType.CedarTimber, out var ctPost) && ctPost.CurrentStock >= 25f, Is.True,
                "CedarTimber relief must persist in market record.");

            // DifficultyProfile relief scaling: Relaxed > Standard > Challenging
            float GrantSilverFor(GameDifficultyMode diff)
            {
                var dw = CreateGuided(diff, 7003UL);
                var dp = dw.GetPolity(1);
                dp.TreasurySilverDeben = 0f;
                dp.GranaryGrainTons = 10f;
                dw.StepDays(1);
                float before = dp.TreasurySilverDeben;
                Assert.That(EconomicHealthMonitor.TryGrantEmergencyAssistance(dw, dw.Progression, true, out _), Is.True);
                return dp.TreasurySilverDeben - before;
            }
            float relGrant = GrantSilverFor(GameDifficultyMode.Relaxed);
            float stdGrant = GrantSilverFor(GameDifficultyMode.Standard);
            float chlGrant = GrantSilverFor(GameDifficultyMode.Challenging);
            Assert.That(relGrant, Is.GreaterThan(stdGrant));
            Assert.That(stdGrant, Is.GreaterThan(chlGrant));
        }

        [Test]
        public void Test08_SixRowBarleyHarvestsAndAuthoritativeObjectiveAntiSpoofAndSchedulerOrder()
        {
            // 1. Six-Row Barley (CropId=2) grows through GDD stages and harvests real grain into granary & market
            var barleyWorld = CreateGuided(GameDifficultyMode.Standard, 8001UL);
            var cmds = new CommandProcessor();
            barleyWorld.StepDays(1); // unlock FarmlandPanel
            Assert.That(cmds.ExecuteCommand(barleyWorld, new PrioritizeCropCultivationCommand(1, 1, 1, barleyWorld.Clock.CurrentDate, 1, 2)).IsSuccess, Is.True);
            Assert.That(barleyWorld.Parcels[0].CurrentCropId, Is.EqualTo((ushort)2));

            // Advance through Peret growing period (before Shemu harvest at Month 9 Day 1)
            barleyWorld.StepDays(100);
            Assert.That(barleyWorld.Parcels[0].AccumulatedGDD, Is.GreaterThan(0), "CropId=2 barley must accumulate GDD.");
            Assert.That(barleyWorld.Parcels[0].GrowthStage, Is.GreaterThanOrEqualTo(CropGrowthStage.Ripening),
                "CropId=2 barley must reach Ripening/HarvestReady.");

            // Execute Shemu harvest directly on the ripened barley parcels and verify non-zero grain & barley market delivery
            float granaryBefore = barleyWorld.GetPolity(1).GranaryGrainTons;
            barleyWorld.GetMarket(1).TryGetRecord(CommodityType.GrainBarley, out var barleyBefore);
            float harvested = barleyWorld.Agriculture.ExecuteHarvest(
                barleyWorld.Parcels, barleyWorld.Crops, barleyWorld.PolitiesMap, barleyWorld.SettlementsMap, barleyWorld.MarketsMap,
                new HistoricalDate(-1250, 9, 1), barleyWorld.Chronicle, "Shemu", barleyWorld.Varieties, barleyWorld.Trade.Storages,
                (IReadOnlyList<Game.International.Research.TechnologyState>)barleyWorld.Technologies);
            Assert.That(harvested, Is.GreaterThan(10f), "Six-Row Barley must produce a real harvest.");
            Assert.That(barleyWorld.GetPolity(1).GranaryGrainTons, Is.GreaterThan(granaryBefore));
            barleyWorld.GetMarket(1).TryGetRecord(CommodityType.GrainBarley, out var barleyAfter);
            Assert.That(barleyAfter.CurrentStock, Is.GreaterThan(barleyBefore.CurrentStock));

            // 2. Authoritative objective anti-spoofing:
            //    - t3_build_housing rejects non-residential civic building names
            //    - t2_irrigate_basin requires real IrrigationAccess >= CanalDitchNetwork
            //    - t9_trade_accord rejects NonAggressionPact and accepts BilateralTradeAgreement (even as SignatoryB)
            //    - t12_build_monument ignores completed MonumentCategory.Urban civic buildings
            var spoofWorld = CreateGuided(GameDifficultyMode.Standard, 8002UL);
            spoofWorld.Progression.Counters.ParcelsIrrigatedCount = 5; // spoofed counter without upgrading parcels
            spoofWorld.Progression.FindTaskRuntime("t2_irrigate_basin").Status = ProgressionTaskStatus.Active;
            GuidedProgressionEngine.EvaluateStep(spoofWorld, allowAutoRelief: false);
            Assert.That(spoofWorld.Progression.FindTaskRuntime("t2_irrigate_basin").Status, Is.EqualTo(ProgressionTaskStatus.Active),
                "t2_irrigate_basin must not complete from counter alone when parcel IrrigationAccess < CanalDitchNetwork.");

            spoofWorld.Progression.Counters.HousingBuiltCount = 5; // spoofed counter without adding Residential district
            spoofWorld.Progression.FindTaskRuntime("t3_build_housing").Status = ProgressionTaskStatus.Active;
            GuidedProgressionEngine.EvaluateStep(spoofWorld, allowAutoRelief: false);
            Assert.That(spoofWorld.Progression.FindTaskRuntime("t3_build_housing").Status, Is.EqualTo(ProgressionTaskStatus.Active),
                "t3_build_housing must require real Residential district expansion.");

            spoofWorld.Progression.Counters.TradeDispatchesCount = 3;
            spoofWorld.Diplomacy.ProposeTreaty(TreatyType.NonAggressionPact, 1, 3, spoofWorld.Clock.CurrentDate, 360);
            spoofWorld.Progression.FindTaskRuntime("t9_trade_accord").Status = ProgressionTaskStatus.Active;
            GuidedProgressionEngine.EvaluateStep(spoofWorld, allowAutoRelief: false);
            Assert.That(spoofWorld.Progression.FindTaskRuntime("t9_trade_accord").Status, Is.EqualTo(ProgressionTaskStatus.Active),
                "t9_trade_accord must reject NonAggressionPact.");
            spoofWorld.Diplomacy.ProposeTreaty(TreatyType.BilateralTradeAgreement, 3, 1, spoofWorld.Clock.CurrentDate, 360, tariffDiscount: 0.15f);
            GuidedProgressionEngine.EvaluateStep(spoofWorld, allowAutoRelief: false);
            Assert.That(spoofWorld.Progression.FindTaskRuntime("t9_trade_accord").Status, Is.EqualTo(ProgressionTaskStatus.Claimed),
                "t9_trade_accord must recognize BilateralTradeAgreement where player is SignatoryB.");

            var urbanProj = spoofWorld.Monuments.RegisterProject("Urban Civic Hall", MonumentCategory.Urban, "Civic", 1, 1, 1,
                ProjectSponsorType.SovereignRuler, spoofWorld.Clock.CurrentDate, 1.0f, EngineeringDiscipline.StructuralMasonry, 100f, 0f);
            urbanProj.TotalProgress = 1.0f;
            spoofWorld.Progression.FindTaskRuntime("t12_build_monument").Status = ProgressionTaskStatus.Active;
            GuidedProgressionEngine.EvaluateStep(spoofWorld, allowAutoRelief: false);
            Assert.That(spoofWorld.Progression.FindTaskRuntime("t12_build_monument").Status, Is.EqualTo(ProgressionTaskStatus.Active),
                "t12_build_monument must ignore MonumentCategory.Urban civic buildings.");

            // 3. Scheduler ordering: StepDaily runs AFTER monthly step so Month-boundary grain drain is seen on Day 30 itself
            var schedWorld = CreateGuided(GameDifficultyMode.Standard, 8003UL);
            schedWorld.GetPolity(1).GranaryGrainTons = 18f; // above 15t before monthly consumption, drops below after monthly consumption
            schedWorld.StepDays(30); // Day 30 rolls to Month 2 Day 1 and triggers ExecuteMonthlyStep BEFORE GuidedProgressionEngine.StepDaily
            Assert.That(schedWorld.Progression.HealthSnapshot.GranaryTons, Is.EqualTo(schedWorld.GetPolity(1).GranaryGrainTons).Within(0.01f),
                "GuidedProgressionEngine.StepDaily must observe post-monthly-step granary state on the same day.");
        }
    }
}
