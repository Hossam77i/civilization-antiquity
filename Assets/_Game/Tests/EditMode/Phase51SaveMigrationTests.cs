using System;
using System.IO;
using System.Text.RegularExpressions;
using Game.Content;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Gameplay.Campaign;
using Game.Gameplay.Saves;
using Game.Presentation.World;
using Game.Runtime;
using Game.Simulation.Engines;
using Game.Simulation.Population;
using Game.Simulation.Progression;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase51SaveMigrationTests
    {
        [SetUp]
        public void SetUp()
        {
            EnhancedSaveLoadManager.ClearAllSlots();
        }

        [TearDown]
        public void TearDown()
        {
            EnhancedSaveLoadManager.ClearAllSlots();
        }

        private static string GetSlotFilePath(SaveSlotType slot)
        {
            string root = Application.persistentDataPath;
            if (string.IsNullOrEmpty(root)) root = Path.GetTempPath();
            return Path.Combine(root, "saves", $"slot_{(int)slot}.json");
        }

        [Test]
        public void Test01_ParcelSaveRecord_HydrologyAndSoil_RoundTripsInSchemaV5()
        {
            var world = BronzeAgeNileScenario.CreateDefault(5101UL);
            BronzeAgeNileContent.LoadIntoWorld(world);

            Assert.That(world.Parcels.Count, Is.GreaterThanOrEqualTo(2));

            var p0 = world.Parcels[0];
            p0.IrrigationAccess = IrrigationAccessLevel.CanalDitchNetwork;
            p0.Salinity = 42;
            p0.OrganicMatter = 195;
            p0.FloodExposure = 210;
            p0.HealthNormalized = 240;
            p0.PreviousCropId = 1;
            p0.AccumulatedMoistureMm = 385;
            world.Parcels[0] = p0;

            // Also verify legitimate zero IrrigationAccessLevel.None is preserved in v5
            var p1 = world.Parcels[1];
            p1.IrrigationAccess = IrrigationAccessLevel.None;
            p1.HealthNormalized = 0;
            world.Parcels[1] = p1;

            var save = SaveLoadCoordinator.Save(world);
            Assert.That(save.Version, Is.EqualTo(5));

            string json = JsonUtility.ToJson(save);
            var deserialized = JsonUtility.FromJson<SimulationWorldSaveData>(json);
            var restored = new SimulationWorld(1UL, world.Clock.CurrentDate);
            SaveLoadCoordinator.Restore(restored, deserialized);

            var r0 = restored.Parcels[0];
            Assert.That(r0.IrrigationAccess, Is.EqualTo(IrrigationAccessLevel.CanalDitchNetwork));
            Assert.That(r0.Salinity, Is.EqualTo(42));
            Assert.That(r0.OrganicMatter, Is.EqualTo(195));
            Assert.That(r0.FloodExposure, Is.EqualTo(210));
            Assert.That(r0.HealthNormalized, Is.EqualTo(240));
            Assert.That(r0.PreviousCropId, Is.EqualTo(1));
            Assert.That(r0.AccumulatedMoistureMm, Is.EqualTo(385));

            var r1 = restored.Parcels[1];
            Assert.That(r1.IrrigationAccess, Is.EqualTo(IrrigationAccessLevel.None));
            Assert.That(r1.HealthNormalized, Is.EqualTo(0));
        }

        [Test]
        public void Test02_LegacyMigration_OmittedVersionJsonAndPreV5Parcels_ApplyDeterministicDefaults()
        {
            // Verify default initializer is 0 sentinel (not 4)
            var freshDto = new SimulationWorldSaveData();
            Assert.That(freshDto.Version, Is.EqualTo(0));

            var world = BronzeAgeNileScenario.CreateDefault(5102UL);
            BronzeAgeNileContent.LoadIntoWorld(world);
            world.Hydrology.CurrentFloodSeverity = NileFloodSeverity.HighFloodSurge;
            world.GetSettlement(1).Workforce.FocusMode = WorkforceFocusMode.IndustrialProduction;

            var save = SaveLoadCoordinator.Save(world);

            // Simulate v2/v3/v4 legacy ParcelSaveRecord with zeroed v5 fields
            for (int ver = 2; ver <= 4; ver++)
            {
                save.Version = ver;
                save.GuidedProgression.HasGuidedProgressionData = false;
                for (int i = 0; i < save.Parcels.Count; i++)
                {
                    save.Parcels[i].IrrigationAccess = 0;
                    save.Parcels[i].Salinity = 0;
                    save.Parcels[i].OrganicMatter = 0;
                    save.Parcels[i].FloodExposure = 0;
                    save.Parcels[i].HealthNormalized = 0;
                    save.Parcels[i].PreviousCropId = 0;
                    save.Parcels[i].AccumulatedMoistureMm = 0;
                }

                var migrated = new SimulationWorld(1UL, world.Clock.CurrentDate);
                SaveLoadCoordinator.Restore(migrated, save);

                var mp = migrated.Parcels[0];
                Assert.That(mp.IrrigationAccess, Is.EqualTo(IrrigationAccessLevel.NaturalBasin), $"v{ver} must restore NaturalBasin default.");
                Assert.That(mp.Salinity, Is.EqualTo(10));
                Assert.That(mp.OrganicMatter, Is.EqualTo(180));
                Assert.That(mp.FloodExposure, Is.EqualTo(220));
                Assert.That(mp.HealthNormalized, Is.EqualTo(255));
                Assert.That(migrated.Progression.PlayMode, Is.EqualTo(GamePlayMode.Sandbox));
            }

            // Simulate legacy JSON missing "Version" key entirely -> deserializes to Version = 0 -> triggers pre-v3 & pre-v4 migrations
            string legacyJson = JsonUtility.ToJson(save)
                .Replace($"\"Version\":{save.Version},", string.Empty)
                .Replace($",\"Version\":{save.Version}", string.Empty);
            var fromOmittedVersion = JsonUtility.FromJson<SimulationWorldSaveData>(legacyJson);
            Assert.That(fromOmittedVersion.Version, Is.EqualTo(0));

            var migratedOmitted = new SimulationWorld(1UL, world.Clock.CurrentDate);
            SaveLoadCoordinator.Restore(migratedOmitted, fromOmittedVersion);
            Assert.That(migratedOmitted.Hydrology.CurrentFloodSeverity, Is.EqualTo(NileFloodSeverity.OptimalInundation));
            Assert.That(migratedOmitted.GetSettlement(1).Workforce.FocusMode, Is.EqualTo(WorkforceFocusMode.Balanced));
            Assert.That(migratedOmitted.Progression.PlayMode, Is.EqualTo(GamePlayMode.Sandbox));
        }

        [Test]
        public void Test03_LiteracyPreservation_NotWipedByRestoreOrDailyReconcile()
        {
            var guided = BronzeAgeNileScenario.CreateGuidedChronicle(5103UL, GameDifficultyMode.Standard);
            BronzeAgeNileContent.LoadIntoWorld(guided);

            var sett = guided.GetSettlement(1);
            guided.Progression.EarnedLiteracyBonus01 = 0.08f;
            sett.Workforce.EducationLiteracyRate01 = 0.64f;

            var save = SaveLoadCoordinator.Save(guided);
            Assert.That(save.GuidedProgression.EarnedLiteracyBonus01, Is.EqualTo(0.08f).Within(0.0001f));

            var restored = new SimulationWorld(1UL, guided.Clock.CurrentDate);
            SaveLoadCoordinator.Restore(restored, save);

            Assert.That(restored.Progression.EarnedLiteracyBonus01, Is.EqualTo(0.08f).Within(0.0001f));
            Assert.That(restored.GetSettlement(1).Workforce.EducationLiteracyRate01, Is.EqualTo(0.64f).Within(0.001f));

            // Subsequent daily ticks must preserve EarnedLiteracyBonus01 rather than wiping it
            restored.StepDays(3);
            Assert.That(restored.Progression.EarnedLiteracyBonus01, Is.EqualTo(0.08f).Within(0.0001f));
            Assert.That(restored.GetSettlement(1).Workforce.EducationLiteracyRate01, Is.GreaterThanOrEqualTo(0.13f));

            // Also verify v4 save EducationLiteracyRate01 is preserved on Restore
            save.Version = 4;
            save.GuidedProgression.HasGuidedProgressionData = false;
            save.Settlements[0].EducationLiteracyRate01 = 0.55f;
            var restoredV4 = new SimulationWorld(1UL, guided.Clock.CurrentDate);
            SaveLoadCoordinator.Restore(restoredV4, save);
            Assert.That(restoredV4.GetSettlement(1).Workforce.EducationLiteracyRate01, Is.EqualTo(0.55f).Within(0.001f));
        }

        [Test]
        public void Test04_VersionGate_RejectsFutureWorldSchemaAndMetadataVersions()
        {
            var world = BronzeAgeNileScenario.CreateDefault(5104UL);
            BronzeAgeNileContent.LoadIntoWorld(world);
            var sm = new EnhancedSaveLoadManager();

            string lastError = null;
            sm.OnSaveCorrupted += err => lastError = err;

            // 1. Metadata.Version = 3 (legacy), WorldData.Version = 6 -> MUST reject
            var worldDataFuture = SaveLoadCoordinator.Save(world);
            worldDataFuture.Version = EnhancedSaveLoadManager.CurrentSupportedVersion + 1;
            sm.InjectCorruptedPackage(SaveSlotType.Slot1, new EnhancedSavePackage
            {
                Metadata = new EnhancedSaveMetadata { SlotType = SaveSlotType.Slot1, Version = 3, WorldSchemaVersion = 5 },
                WorldData = worldDataFuture,
                Checksum = 0u
            });
            Assert.That(sm.LoadCampaign(SaveSlotType.Slot1, out _, out _), Is.False);
            Assert.That(lastError, Does.Contain("version").IgnoreCase);

            // 2. Metadata.Version = 3, Metadata.WorldSchemaVersion = 6, WorldData.Version = 5 -> MUST reject
            lastError = null;
            sm.InjectCorruptedPackage(SaveSlotType.Slot2, new EnhancedSavePackage
            {
                Metadata = new EnhancedSaveMetadata
                {
                    SlotType = SaveSlotType.Slot2,
                    Version = 3,
                    WorldSchemaVersion = EnhancedSaveLoadManager.CurrentSupportedVersion + 1
                },
                WorldData = SaveLoadCoordinator.Save(world),
                Checksum = 0u
            });
            Assert.That(sm.LoadCampaign(SaveSlotType.Slot2, out _, out _), Is.False);
            Assert.That(lastError, Does.Contain("version").IgnoreCase);
        }

        [Test]
        public void Test05_ChecksumAndDiskCorruption_FailsOverToBakWithoutCachingInvalidSlot()
        {
            var sm = new EnhancedSaveLoadManager();
            var presentation = new CivilizationPresentationRoot();
            var world1 = BronzeAgeNileScenario.CreateGuidedChronicle(5105UL, GameDifficultyMode.Standard);
            BronzeAgeNileContent.LoadIntoWorld(world1);
            presentation.Initialize(world1, 1);

            // Save #1 -> becomes .bak after Save #2
            world1.GetPolity(1).TreasurySilverDeben = 321.5f;
            Assert.That(sm.SaveCampaign(SaveSlotType.Slot1, world1, presentation, out _), Is.True);

            // Save #2 -> becomes primary slot_1.json
            world1.StepDays(5);
            world1.GetPolity(1).TreasurySilverDeben = 777.0f;
            world1.Progression.CurrentChapterIndex = 2;
            Assert.That(sm.SaveCampaign(SaveSlotType.Slot1, world1, presentation, out _), Is.True);

            string slotPath = GetSlotFilePath(SaveSlotType.Slot1);
            string bakPath = slotPath + ".bak";
            Assert.That(File.Exists(slotPath), Is.True);
            Assert.That(File.Exists(bakPath), Is.True);

            string originalMainJson = File.ReadAllText(slotPath);

            // 1. Corrupt primary file via GuidedProgression tamper while keeping old Checksum -> fails over to .bak
            File.WriteAllText(slotPath, originalMainJson.Replace("\"CurrentChapterIndex\":2", "\"CurrentChapterIndex\":9"));
            sm.ClearAll();
            Assert.That(sm.LoadCampaign(SaveSlotType.Slot1, out var recoveredWorld, out _), Is.True);
            Assert.That(recoveredWorld.GetPolity(1).TreasurySilverDeben, Is.EqualTo(321.5f).Within(0.01f));

            // 2. Corrupt primary file via Market CurrentStock tamper (syntactically valid JSON, caught by checksum) -> fails over to .bak
            var stockMatch = Regex.Match(originalMainJson, "\"CurrentStock\":([0-9\\.\\-]+)");
            Assert.That(stockMatch.Success, Is.True);
            string tamperedStockJson = originalMainJson.Substring(0, stockMatch.Index)
                + "\"CurrentStock\":99999"
                + originalMainJson.Substring(stockMatch.Index + stockMatch.Length);
            File.WriteAllText(slotPath, tamperedStockJson);
            sm.ClearAll();
            Assert.That(sm.LoadCampaign(SaveSlotType.Slot1, out recoveredWorld, out _), Is.True);
            Assert.That(recoveredWorld.GetPolity(1).TreasurySilverDeben, Is.EqualTo(321.5f).Within(0.01f));

            // 3. Corrupt primary file via Workshop / Cohort / Technology tamper -> fails over to .bak
            var workshopMatch = Regex.Match(originalMainJson, "\"OperationalStatus\":([0-9]+)");
            Assert.That(workshopMatch.Success, Is.True);
            File.WriteAllText(slotPath,
                originalMainJson.Substring(0, workshopMatch.Index)
                + "\"OperationalStatus\":9"
                + originalMainJson.Substring(workshopMatch.Index + workshopMatch.Length));
            sm.ClearAll();
            Assert.That(sm.LoadCampaign(SaveSlotType.Slot1, out recoveredWorld, out _), Is.True);
            Assert.That(recoveredWorld.GetPolity(1).TreasurySilverDeben, Is.EqualTo(321.5f).Within(0.01f));

            var cohortMatch = Regex.Match(originalMainJson, "\"Headcount\":([0-9]+)");
            Assert.That(cohortMatch.Success, Is.True);
            File.WriteAllText(slotPath,
                originalMainJson.Substring(0, cohortMatch.Index)
                + "\"Headcount\":88888"
                + originalMainJson.Substring(cohortMatch.Index + cohortMatch.Length));
            sm.ClearAll();
            Assert.That(sm.LoadCampaign(SaveSlotType.Slot1, out recoveredWorld, out _), Is.True);
            Assert.That(recoveredWorld.GetPolity(1).TreasurySilverDeben, Is.EqualTo(321.5f).Within(0.01f));

            var techMatch = Regex.Match(originalMainJson, "\"TheoreticalKnowledgeProgress\":([0-9\\.\\-]+)");
            Assert.That(techMatch.Success, Is.True);
            File.WriteAllText(slotPath,
                originalMainJson.Substring(0, techMatch.Index)
                + "\"TheoreticalKnowledgeProgress\":0.987"
                + originalMainJson.Substring(techMatch.Index + techMatch.Length));
            sm.ClearAll();
            Assert.That(sm.LoadCampaign(SaveSlotType.Slot1, out recoveredWorld, out _), Is.True);
            Assert.That(recoveredWorld.GetPolity(1).TreasurySilverDeben, Is.EqualTo(321.5f).Within(0.01f));

            // 4. Corrupt BOTH primary and .bak -> returns false, fires OnSaveCorrupted, does NOT cache invalid slot
            string corruptedError = null;
            sm.OnSaveCorrupted += err => corruptedError = err;
            File.WriteAllText(slotPath, "{not valid json");
            File.WriteAllText(bakPath, "{also not valid json");
            sm.ClearAll();

            Assert.That(sm.LoadCampaign(SaveSlotType.Slot1, out _, out _), Is.False);
            Assert.That(corruptedError, Is.Not.Null);
            Assert.That(sm.HasSlot(SaveSlotType.Slot1), Is.False);
            Assert.That(sm.AvailableSlots.ContainsKey(SaveSlotType.Slot1), Is.False);
        }

        [Test]
        public void Test06_CampaignStateRestoration_AndRealPopulationMetadata()
        {
            var sm = new EnhancedSaveLoadManager();
            var presentation = new CivilizationPresentationRoot();
            var guided = BronzeAgeNileScenario.CreateGuidedChronicle(5106UL, GameDifficultyMode.Standard);
            BronzeAgeNileContent.LoadIntoWorld(guided);
            presentation.Initialize(guided, 1);

            presentation.Campaign.CampaignState.ScenarioId = "BronzeAgeNile";
            presentation.Campaign.CampaignState.ElapsedDays = 37;
            presentation.Campaign.CampaignState.Status = CampaignLifecycleStatus.Paused;
            presentation.Campaign.CampaignState.PlayerKingdomId = 1;

            Assert.That(sm.SaveCampaign(SaveSlotType.Slot3, guided, presentation, out var savedMeta), Is.True);
            uint expectedPop = guided.GetSettlement(1).TotalPopulation;
            Assert.That(savedMeta.Population, Is.EqualTo(expectedPop));
            Assert.That(savedMeta.Population, Is.Not.EqualTo(12000u));

            // Mutate presentation CampaignState to completely different values
            presentation.SetPlayerKingdomId(30);
            presentation.Campaign.CampaignState.ScenarioId = "OldKingdomGenesis";
            presentation.Campaign.CampaignState.ElapsedDays = 999;
            presentation.Campaign.CampaignState.Status = CampaignLifecycleStatus.Defeat;
            presentation.Campaign.CampaignState.PlayerKingdomId = 30;

            sm.ClearAll();
            Assert.That(sm.LoadCampaign(SaveSlotType.Slot3, out var restoredWorld, out _), Is.True);

            // Call 1-arg RestoreLoadedWorld just like MainMenuViewController & CampaignViewControllers
            presentation.RestoreLoadedWorld(restoredWorld);

            Assert.That(presentation.PlayerKingdomId, Is.EqualTo(1u));
            Assert.That(presentation.Campaign.CampaignState.ScenarioId, Is.EqualTo("BronzeAgeNile"));
            Assert.That(presentation.Campaign.CampaignState.ElapsedDays, Is.EqualTo(37));
            Assert.That(presentation.Campaign.CampaignState.Status, Is.EqualTo(CampaignLifecycleStatus.Paused));
            Assert.That(presentation.Campaign.CampaignState.PlayerKingdomId, Is.EqualTo(1u));
        }

        [Test]
        public void Test07_MultiScenario_PreV5Migration_ResolvesPlayerKingdomId_AndNullCollectionsSafe()
        {
            // Aegean (Kingdom 10) and Mesopotamia (Kingdom 20)
            var scenarios = new (Func<SimulationWorld> factory, uint expectedKingdomId, string name)[]
            {
                (() => AegeanBronzeScenario.CreateDefault(5107UL), 10u, "Aegean"),
                (() => MesopotamianBronzeScenario.CreateDefault(5108UL), 20u, "Mesopotamia")
            };

            foreach (var (factory, expectedKingdomId, name) in scenarios)
            {
                var world = factory();
                var save = SaveLoadCoordinator.Save(world);
                save.Version = 4;
                save.GuidedProgression.HasGuidedProgressionData = false;
                save.StrategyPlayerKingdomId = 1u; // Simulate pre-v5 default 1 when scenario never set Strategy.PlayerKingdomId

                var migrated = new SimulationWorld(1UL, world.Clock.CurrentDate);
                SaveLoadCoordinator.Restore(migrated, save);

                Assert.That(migrated.Progression.PlayMode, Is.EqualTo(GamePlayMode.Sandbox), $"{name} should migrate to Sandbox.");
                Assert.That(migrated.Progression.PlayerKingdomId, Is.EqualTo(expectedKingdomId), $"{name} must resolve real PlayerKingdomId.");

                migrated.StepDays(35);
                Assert.That(migrated.GetPolity(expectedKingdomId), Is.Not.Null);
            }

            // Null collection guard stress test
            var nullTestWorld = BronzeAgeNileScenario.CreateDefault(5109UL);
            var nullData = SaveLoadCoordinator.Save(nullTestWorld);
            nullData.Markets = null;
            nullData.Parcels = null;
            nullData.Cohorts = null;
            nullData.Workshops = null;
            nullData.LivingWorldWars = null;
            nullData.GeopoliticalActors = null;
            nullData.CampaignProfiles = null;
            nullData.PriorityDomains = null;
            nullData.PriorityLevels = null;
            nullData.Chronicle = null;

            var restoredNullSafe = new SimulationWorld(1UL, nullTestWorld.Clock.CurrentDate);
            Assert.DoesNotThrow(() => SaveLoadCoordinator.Restore(restoredNullSafe, nullData));
        }

        [Test]
        public void Test08_RestoreDoesNotMutateConsecutiveDistressDays()
        {
            var guided = BronzeAgeNileScenario.CreateGuidedChronicle(5110UL, GameDifficultyMode.Standard);
            BronzeAgeNileContent.LoadIntoWorld(guided);

            guided.GetPolity(1).TreasurySilverDeben = 3f;
            guided.GetPolity(1).GranaryGrainTons = 10f;
            guided.StepDays(5);

            int distressBeforeSave = guided.Progression.HealthSnapshot.ConsecutiveDistressDays;
            Assert.That(distressBeforeSave, Is.GreaterThan(0));

            var save = SaveLoadCoordinator.Save(guided);
            var restored = new SimulationWorld(1UL, guided.Clock.CurrentDate);
            SaveLoadCoordinator.Restore(restored, save);

            Assert.That(restored.Progression.HealthSnapshot.ConsecutiveDistressDays, Is.EqualTo(distressBeforeSave));
        }
    }
}
