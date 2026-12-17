using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Game.Gameplay.Campaign;
using Game.Presentation.World;
using Game.Runtime;
using Game.Simulation.Engines;
using Game.Simulation.World;
using Game.Time;
using UnityEngine;

namespace Game.Gameplay.Saves
{
    [Serializable]
    public sealed class EnhancedSaveMetadata
    {
        public string SaveId = Guid.NewGuid().ToString("N")[..8];
        public SaveSlotType SlotType = SaveSlotType.Slot1;
        public string CampaignId = string.Empty;
        public string ScenarioId = string.Empty;
        public string ScenarioName = string.Empty;
        public string PlayerPolity = string.Empty;
        public HistoricalDate InGameDate;
        public string FormattedDate = string.Empty;
        public double PlayTimeSeconds = 0;
        public CampaignLifecycleStatus CampaignStatus = CampaignLifecycleStatus.Active;
        public uint Population;
        public float TreasurySilverDeben;
        public float PrimaryObjectiveProgress;
        public VictoryType VictoryStatus = VictoryType.None;
        public DefeatType DefeatStatus = DefeatType.None;
        public CampaignDifficulty Difficulty = CampaignDifficulty.HistoricalRealistic;
        public long CreatedAtUtcTicks = DateTime.UtcNow.Ticks;
        public long UpdatedAtUtcTicks = DateTime.UtcNow.Ticks;
        public int Version = 3;
        public int WorldSchemaVersion = 5;
        public uint PlayerKingdomId = 1;
        public int ElapsedDays = 0;

        public DateTime CreatedAtUtc
        {
            get => CreatedAtUtcTicks > 0 ? new DateTime(CreatedAtUtcTicks, DateTimeKind.Utc) : DateTime.UtcNow;
            init => CreatedAtUtcTicks = value.ToUniversalTime().Ticks;
        }

        public DateTime UpdatedAtUtc
        {
            get => UpdatedAtUtcTicks > 0 ? new DateTime(UpdatedAtUtcTicks, DateTimeKind.Utc) : DateTime.UtcNow;
            set => UpdatedAtUtcTicks = value.ToUniversalTime().Ticks;
        }
    }

    [Serializable]
    public sealed class EnhancedSavePackage
    {
        public EnhancedSaveMetadata Metadata;
        public SimulationWorldSaveData WorldData;
        public uint Checksum;
    }

    /// <summary>
    /// Master Save/Load Manager providing multi-slot saves, rich metadata extraction,
    /// atomic disk persistence (Application.persistentDataPath/saves), checksum corruption protection,
    /// and lossless bit-for-bit simulation state restoration across restarts.
    /// </summary>
    public sealed class EnhancedSaveLoadManager
    {
        public const int CurrentSupportedVersion = 5;

        private static readonly Dictionary<SaveSlotType, EnhancedSavePackage> _slots = new();
        private static readonly ConditionalWeakTable<SimulationWorld, EnhancedSaveMetadata> _loadedMetadataByWorld = new();

        public static bool TryGetLoadedMetadata(SimulationWorld world, out EnhancedSaveMetadata metadata)
        {
            if (world == null)
            {
                metadata = null;
                return false;
            }
            return _loadedMetadataByWorld.TryGetValue(world, out metadata);
        }

        public static void ClearAllSlots()
        {
            _slots.Clear();
            try
            {
                string dir = GetSaveDirectory();
                if (Directory.Exists(dir))
                {
                    foreach (var f in Directory.GetFiles(dir, "slot_*"))
                    {
                        File.Delete(f);
                    }
                }
            }
            catch
            {
                // Ignore disk cleanup failure in constrained environments
            }
        }

        public IReadOnlyDictionary<SaveSlotType, EnhancedSavePackage> AvailableSlots => _slots;

        public event Action<SaveSlotType> OnGameSaved;
        public event Action<SaveSlotType> OnGameLoaded;
        public event Action<string> OnSaveCorrupted;

        public bool SaveCampaign(
            SaveSlotType slotType,
            SimulationWorld world,
            CivilizationPresentationRoot presentation,
            out EnhancedSaveMetadata metadata)
        {
            var campaign = presentation?.Campaign?.CampaignState ?? new PlayerCampaignState();
            bool result = SaveCampaign(world, presentation, campaign, slotType);
            metadata = result && _slots.TryGetValue(slotType, out var pkg) ? pkg.Metadata : null;
            return result;
        }

        public bool SaveCampaign(
            SimulationWorld world,
            CivilizationPresentationRoot presentation,
            PlayerCampaignState campaign,
            SaveSlotType slotType)
        {
            if (world == null || campaign == null) return false;

            var worldData = SaveLoadCoordinator.Save(world);
            if (worldData == null) return false;

            float primarySum = 0f;
            int primaryCount = 0;
            for (int i = 0; i < campaign.Objectives.Count; i++)
            {
                if (campaign.Objectives[i].Class == ObjectiveClass.Primary)
                {
                    primarySum += campaign.Objectives[i].Progress;
                    primaryCount++;
                }
            }
            float avgProgress = primaryCount > 0 ? (primarySum / primaryCount) : 0f;

            var polity = world.GetPolity(campaign.PlayerKingdomId);
            uint totalPopulation = ComputeKingdomPopulation(world, campaign.PlayerKingdomId);
            if (totalPopulation == 0 && presentation?.Dashboard?.CurrentPolity != null)
            {
                totalPopulation = presentation.Dashboard.CurrentPolity.TotalPopulation;
            }

            var meta = new EnhancedSaveMetadata
            {
                SlotType = slotType,
                CampaignId = campaign.CampaignId,
                ScenarioId = campaign.ScenarioId,
                ScenarioName = campaign.ScenarioTitle,
                PlayerPolity = campaign.PlayerPolityName,
                PlayerKingdomId = campaign.PlayerKingdomId,
                InGameDate = world.Clock.CurrentDate,
                FormattedDate = world.Clock.CurrentDate.ToString(),
                ElapsedDays = campaign.ElapsedDays,
                PlayTimeSeconds = campaign.ElapsedDays * 0.5,
                CampaignStatus = campaign.Status,
                Population = totalPopulation,
                TreasurySilverDeben = polity?.TreasurySilverDeben ?? 0f,
                PrimaryObjectiveProgress = avgProgress,
                VictoryStatus = campaign.Victory,
                DefeatStatus = campaign.Defeat,
                Difficulty = campaign.Difficulty,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow,
                WorldSchemaVersion = worldData.Version
            };

            uint checksum = CalculateChecksum(worldData);
            var stagingPackage = new EnhancedSavePackage
            {
                Metadata = meta,
                WorldData = worldData,
                Checksum = checksum
            };

            if (stagingPackage.WorldData.Settlements == null || stagingPackage.WorldData.Polities == null)
            {
                OnSaveCorrupted?.Invoke("Staged save data integrity check failed.");
                return false;
            }

            if (!WritePackageToDisk(slotType, stagingPackage))
            {
                OnSaveCorrupted?.Invoke($"Failed to commit save slot {slotType} to device storage.");
                return false;
            }

            _slots[slotType] = stagingPackage;
            OnGameSaved?.Invoke(slotType);
            return true;
        }

        public bool LoadCampaign(
            SaveSlotType slotType,
            out SimulationWorld restoredWorld,
            out EnhancedSaveMetadata metadata)
        {
            restoredWorld = null;
            metadata = null;

            if (!TryGetPackage(slotType, out var pkg, out var diskFailure))
            {
                if (!string.IsNullOrEmpty(diskFailure))
                {
                    OnSaveCorrupted?.Invoke(diskFailure);
                }
                return false;
            }

            if (!ValidatePackage(slotType, pkg, out var validationError))
            {
                OnSaveCorrupted?.Invoke(validationError);
                return false;
            }

            restoredWorld = new SimulationWorld(0UL, new HistoricalDate(-1250, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, pkg.WorldData);
            metadata = pkg.Metadata;
            if (metadata != null)
            {
                _loadedMetadataByWorld.AddOrUpdate(restoredWorld, metadata);
            }

            OnGameLoaded?.Invoke(slotType);
            return true;
        }

        public bool LoadCampaign(
            SaveSlotType slotType,
            CivilizationPresentationRoot presentation,
            out SimulationWorld restoredWorld,
            out EnhancedSaveMetadata metadata)
        {
            if (!LoadCampaign(slotType, out restoredWorld, out metadata))
            {
                return false;
            }

            presentation?.RestoreLoadedWorld(restoredWorld, metadata);
            return true;
        }

        public void DeleteSlot(SaveSlotType slotType)
        {
            _slots.Remove(slotType);
            try
            {
                string path = GetSlotPath(slotType);
                string bak = path + ".bak";
                string tmp = path + ".tmp";
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(bak)) File.Delete(bak);
                if (File.Exists(tmp)) File.Delete(tmp);
            }
            catch
            {
            }
        }

        public void InjectCorruptedPackage(SaveSlotType slotType, EnhancedSavePackage package)
        {
            if (package != null)
            {
                _slots[slotType] = package;
            }
        }

        public bool HasSlot(SaveSlotType slotType)
        {
            return _slots.ContainsKey(slotType) || TryGetPackage(slotType, out _);
        }

        public EnhancedSaveMetadata GetMetadata(SaveSlotType slotType)
        {
            return TryGetPackage(slotType, out var pkg) ? pkg?.Metadata : null;
        }

        public void ClearAll()
        {
            _slots.Clear();
        }

        private bool TryGetPackage(SaveSlotType slotType, out EnhancedSavePackage pkg)
        {
            return TryGetPackage(slotType, out pkg, out _);
        }

        private bool TryGetPackage(SaveSlotType slotType, out EnhancedSavePackage pkg, out string failureReason)
        {
            failureReason = null;
            if (_slots.TryGetValue(slotType, out pkg) && pkg != null)
            {
                return true;
            }

            pkg = ReadPackageFromDisk(slotType, out failureReason);
            if (pkg != null)
            {
                _slots[slotType] = pkg;
                return true;
            }
            return false;
        }

        private static string GetSaveDirectory()
        {
            string root = Application.persistentDataPath;
            if (string.IsNullOrEmpty(root)) root = Path.GetTempPath();
            return Path.Combine(root, "saves");
        }

        private static string GetSlotPath(SaveSlotType slotType) => Path.Combine(GetSaveDirectory(), $"slot_{(int)slotType}.json");

        private static bool WritePackageToDisk(SaveSlotType slotType, EnhancedSavePackage pkg)
        {
            try
            {
                string dir = GetSaveDirectory();
                Directory.CreateDirectory(dir);
                string finalPath = GetSlotPath(slotType);
                string tmpPath = finalPath + ".tmp";
                string bakPath = finalPath + ".bak";

                string json = JsonUtility.ToJson(pkg);
                if (string.IsNullOrEmpty(json) || json.Length < 10) return false;

                File.WriteAllText(tmpPath, json);
                if (File.Exists(finalPath))
                {
                    if (File.Exists(bakPath)) File.Delete(bakPath);
                    File.Move(finalPath, bakPath);
                }
                File.Move(tmpPath, finalPath);
                return true;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[EnhancedSaveLoadManager] Disk write error: {ex.Message}");
                return false;
            }
        }

        private EnhancedSavePackage ReadPackageFromDisk(SaveSlotType slotType, out string failureReason)
        {
            failureReason = null;
            string finalPath = GetSlotPath(slotType);
            string bakPath = finalPath + ".bak";

            string mainError = null;
            if (TryReadSingleFile(finalPath, out var pkg))
            {
                if (ValidatePackage(slotType, pkg, out mainError))
                {
                    return pkg;
                }
            }
            else if (File.Exists(finalPath))
            {
                mainError = $"Save slot {slotType} primary file could not be parsed.";
            }

            string bakError = null;
            if (TryReadSingleFile(bakPath, out var bakPkg))
            {
                if (ValidatePackage(slotType, bakPkg, out bakError))
                {
                    UnityEngine.Debug.LogWarning($"[EnhancedSaveLoadManager] Primary save {slotType} invalid ({mainError ?? "missing/unreadable"}); recovered from backup.");
                    return bakPkg;
                }
            }
            else if (File.Exists(bakPath))
            {
                bakError = $"Save slot {slotType} backup file could not be parsed.";
            }

            failureReason = mainError ?? bakError;
            return null;
        }

        private static bool ValidatePackage(SaveSlotType slotType, EnhancedSavePackage pkg, out string error)
        {
            error = null;
            if (pkg == null || pkg.WorldData == null)
            {
                error = $"Save slot {slotType} payload is null or incomplete.";
                return false;
            }

            if (pkg.Metadata != null && (pkg.Metadata.Version > CurrentSupportedVersion || pkg.Metadata.WorldSchemaVersion > CurrentSupportedVersion))
            {
                int offendingVersion = Math.Max(pkg.Metadata.Version, pkg.Metadata.WorldSchemaVersion);
                error = $"Save slot {slotType} version {offendingVersion} exceeds supported version {CurrentSupportedVersion}.";
                return false;
            }

            if (pkg.WorldData.Version > CurrentSupportedVersion || pkg.WorldData.Version < 0)
            {
                error = $"Save slot {slotType} world schema version {pkg.WorldData.Version} exceeds supported version {CurrentSupportedVersion}.";
                return false;
            }

            if (pkg.WorldData.Settlements == null || pkg.WorldData.Polities == null)
            {
                error = $"Save slot {slotType} payload contains null essential tables.";
                return false;
            }

            uint currentChecksum = CalculateChecksum(pkg.WorldData);
            if (currentChecksum != pkg.Checksum)
            {
                error = $"Save slot {slotType} checksum mismatch. Corrupted data rejected.";
                return false;
            }

            return true;
        }

        private static uint ComputeKingdomPopulation(SimulationWorld world, uint playerKingdomId)
        {
            if (world?.Settlements == null) return 0u;
            uint total = 0;
            for (int i = 0; i < world.Settlements.Count; i++)
            {
                var sett = world.Settlements[i];
                if (sett != null && (playerKingdomId == 0 || sett.KingdomId == playerKingdomId))
                {
                    total += sett.TotalPopulation;
                }
            }
            return total;
        }

        private static bool TryReadSingleFile(string path, out EnhancedSavePackage pkg)
        {
            pkg = null;
            try
            {
                if (!File.Exists(path)) return false;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return false;
                pkg = JsonUtility.FromJson<EnhancedSavePackage>(json);
                return pkg != null && pkg.WorldData != null;
            }
            catch
            {
                pkg = null;
                return false;
            }
        }

        private static uint CalculateChecksum(SimulationWorldSaveData data)
        {
            if (data == null) return 0;
            uint hash = 2166136261u;
            hash = MixInt(hash, data.Version);
            hash = MixInt(hash, data.Settlements?.Count ?? 0);
            hash = MixInt(hash, data.Polities?.Count ?? 0);
            hash = MixInt(hash, data.Chronicle?.Count ?? 0);
            hash = MixInt(hash, data.Parcels?.Count ?? 0);
            hash = MixInt(hash, data.MonumentProjects?.Count ?? 0);
            hash = MixInt(hash, data.Markets?.Count ?? 0);
            hash = MixInt(hash, data.Workshops?.Count ?? 0);
            hash = MixInt(hash, data.Cohorts?.Count ?? 0);
            hash = MixInt(hash, data.Technologies?.Count ?? 0);

            if (data.TimeClockData != null)
            {
                hash = MixInt(hash, data.TimeClockData.Year * 400 + data.TimeClockData.Month * 32 + data.TimeClockData.Day);
                hash = MixUInt(hash, (uint)data.TimeClockData.TotalDaysElapsed);
            }

            if (data.Polities != null)
            {
                for (int i = 0; i < data.Polities.Count; i++)
                {
                    var p = data.Polities[i];
                    if (p == null) continue;
                    hash = MixUInt(hash, p.KingdomId);
                    hash = MixFloatScaled(hash, p.TreasurySilverDeben, 100f);
                    hash = MixFloatScaled(hash, p.GranaryGrainTons, 100f);
                    hash = MixFloatScaled(hash, p.Legitimacy, 1000f);
                    hash = MixFloatScaled(hash, p.Stability, 1000f);
                }
            }

            if (data.Settlements != null)
            {
                for (int i = 0; i < data.Settlements.Count; i++)
                {
                    var s = data.Settlements[i];
                    if (s == null) continue;
                    hash = MixUInt(hash, s.SettlementId);
                    hash = MixUInt(hash, s.KingdomId);
                    hash = MixInt(hash, s.WorkforceFocusMode);
                    hash = MixUInt(hash, s.Priests);
                    hash = MixUInt(hash, s.Scribes);
                    hash = MixFloatScaled(hash, s.EducationLiteracyRate01, 1000f);
                }
            }

            if (data.Parcels != null)
            {
                for (int i = 0; i < data.Parcels.Count; i++)
                {
                    var pr = data.Parcels[i];
                    if (pr == null) continue;
                    hash = MixUInt(hash, pr.ParcelId);
                    hash = MixInt(hash, pr.IrrigationAccess);
                    hash = MixInt(hash, pr.CurrentCropId);
                    hash = MixInt(hash, pr.PreviousCropId);
                    hash = MixInt(hash, pr.GrowthStage);
                    hash = MixInt(hash, pr.SoilMoisture);
                    hash = MixInt(hash, pr.Salinity);
                    hash = MixInt(hash, pr.OrganicMatter);
                    hash = MixInt(hash, pr.FloodExposure);
                    hash = MixInt(hash, pr.HealthNormalized);
                    hash = MixInt(hash, pr.AccumulatedGDD);
                    hash = MixInt(hash, pr.AccumulatedMoistureMm);
                }
            }

            if (data.Markets != null)
            {
                for (int i = 0; i < data.Markets.Count; i++)
                {
                    var m = data.Markets[i];
                    if (m == null) continue;
                    hash = MixUInt(hash, m.MarketId);
                    hash = MixFloatScaled(hash, m.StorageCapacityUnits, 100f);
                    hash = MixInt(hash, m.Commodities?.Count ?? 0);
                    if (m.Commodities != null)
                    {
                        for (int c = 0; c < m.Commodities.Count; c++)
                        {
                            var cm = m.Commodities[c];
                            if (cm == null) continue;
                            hash = MixInt(hash, cm.Commodity);
                            hash = MixFloatScaled(hash, cm.CurrentStock, 100f);
                        }
                    }
                }
            }

            if (data.Workshops != null)
            {
                for (int i = 0; i < data.Workshops.Count; i++)
                {
                    var w = data.Workshops[i];
                    if (w == null) continue;
                    hash = MixUInt(hash, w.WorkshopId);
                    hash = MixUInt(hash, w.SettlementId);
                    hash = MixInt(hash, w.OperationalStatus);
                    hash = MixInt(hash, w.IsPausedByPlayer ? 1 : 0);
                    hash = MixFloatScaled(hash, w.LastWeeklyOutputUnits, 100f);
                }
            }

            if (data.Cohorts != null)
            {
                for (int i = 0; i < data.Cohorts.Count; i++)
                {
                    var ch = data.Cohorts[i];
                    if (ch == null) continue;
                    hash = MixUInt(hash, ch.CohortId);
                    hash = MixUInt(hash, ch.SettlementId);
                    hash = MixUInt(hash, ch.Headcount);
                    hash = MixUInt(hash, ch.AffiliatedWorkshopId);
                }
            }

            if (data.Technologies != null)
            {
                for (int i = 0; i < data.Technologies.Count; i++)
                {
                    var t = data.Technologies[i];
                    if (t == null) continue;
                    hash = MixInt(hash, t.TechnologyId);
                    hash = MixUInt(hash, t.KingdomId);
                    hash = MixInt(hash, t.Stage);
                    hash = MixInt(hash, (t.HasToolingAndMolds ? 1 : 0) | (t.HasDedicatedWorkshopBureau ? 2 : 0));
                    hash = MixFloatScaled(hash, t.TheoreticalKnowledgeProgress, 1000f);
                    hash = MixFloatScaled(hash, t.PrototypeTestingProgress, 1000f);
                }
            }

            if (data.GuidedProgression != null)
            {
                var gp = data.GuidedProgression;
                hash = MixInt(hash, gp.HasGuidedProgressionData ? 1 : 0);
                hash = MixInt(hash, gp.PlayMode);
                hash = MixInt(hash, gp.Difficulty);
                hash = MixUInt(hash, gp.PlayerKingdomId);
                hash = MixInt(hash, gp.CurrentChapterIndex);
                hash = MixInt(hash, gp.ChronicleCompleted ? 1 : 0);
                hash = MixInt(hash, gp.TotalReliefGrantsUsed);
                hash = MixInt(hash, gp.LastReliefElapsedDay);
                hash = MixInt(hash, gp.HealthLevel);
                hash = MixInt(hash, gp.DistressDrivers);
                hash = MixInt(hash, gp.ConsecutiveDistressDays);
                hash = MixInt(hash, gp.LastEvaluatedElapsedDay);
                hash = MixFloatScaled(hash, gp.EarnedLiteracyBonus01, 1000f);
                hash = MixInt(hash, gp.Tasks?.Count ?? 0);
                if (gp.Tasks != null)
                {
                    for (int i = 0; i < gp.Tasks.Count; i++)
                    {
                        var tr = gp.Tasks[i];
                        if (tr == null) continue;
                        hash = MixString(hash, tr.TaskId);
                        hash = MixInt(hash, tr.Status);
                        hash = MixFloatScaled(hash, tr.CurrentValue, 100f);
                    }
                }
                hash = MixInt(hash, gp.CommittedTransactionIds?.Count ?? 0);
                if (gp.CommittedTransactionIds != null)
                {
                    for (int i = 0; i < gp.CommittedTransactionIds.Count; i++)
                    {
                        hash = MixString(hash, gp.CommittedTransactionIds[i]);
                    }
                }
                hash = MixInt(hash, gp.UnlockedFeatureIds?.Count ?? 0);
                if (gp.UnlockedFeatureIds != null)
                {
                    for (int i = 0; i < gp.UnlockedFeatureIds.Count; i++)
                    {
                        hash = MixInt(hash, gp.UnlockedFeatureIds[i]);
                    }
                }
            }

            return hash;
        }

        private static uint MixUInt(uint hash, uint value) => unchecked((hash * 16777619u) ^ value);

        private static uint MixInt(uint hash, int value) => unchecked((hash * 16777619u) ^ (uint)value);

        private static uint MixFloatScaled(uint hash, float value, float scale)
        {
            if (!float.IsFinite(value)) return unchecked((hash * 16777619u) ^ 0x7FC00000u);
            long scaled = (long)Math.Round(value * scale, MidpointRounding.AwayFromZero);
            hash = unchecked((hash * 16777619u) ^ (uint)(scaled & 0xFFFFFFFFL));
            return unchecked((hash * 16777619u) ^ (uint)((scaled >> 32) & 0xFFFFFFFFL));
        }

        private static uint MixString(uint hash, string text)
        {
            if (string.IsNullOrEmpty(text)) return unchecked((hash * 16777619u) ^ 0x9E3779B9u);
            for (int i = 0; i < text.Length; i++)
            {
                hash = unchecked((hash * 16777619u) ^ text[i]);
            }
            return hash;
        }
    }
}
