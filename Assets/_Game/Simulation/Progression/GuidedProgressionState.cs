using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Simulation.Progression
{
    public sealed class TaskRuntimeRecord
    {
        public string TaskId { get; init; } = string.Empty;
        public byte ChapterIndex { get; init; }
        public ProgressionTaskCategory Category { get; init; }
        public ProgressionTaskStatus Status { get; set; } = ProgressionTaskStatus.Locked;
        public float CurrentValue { get; set; }
        public float TargetValue { get; set; } = 1f;
        public float Progress01 { get; set; }
        public int CompletedElapsedDay { get; set; } = -1;
        public bool IsRecoveryActive { get; set; }
    }

    public sealed class ProgressionActionCounters
    {
        public int CropsSownCount;
        public int BarleySownCount;
        public int ParcelsIrrigatedCount;
        public int GranariesExpandedCount;
        public int HousingBuiltCount;
        public int WorkshopsSupportedCount;
        public int MarketsCharteredCount;
        public int TradeDispatchesCount;
        public int FiscalEdictsCount;
        public int SchoolsCharteredCount;
        public int TechsAdoptedCount;
        public int TemplesFoundedCount;
        public int FestivalsHeldCount;
        public int DiplomaticActionsCount;
        public int TreatiesSignedCount;
        public int SoldiersRecruitedCount;
        public int RegimentsDrilledCount;
        public int CampsFortifiedCount;
        public int MonumentsFundedCount;
    }

    /// <summary>
    /// Deterministic, serializable runtime state for the Guided Civilization Progression,
    /// Reward Transaction Ledger, Economic Relief, and Feature Discovery system.
    /// Pure C# (0 UnityEngine dependencies).
    /// </summary>
    public sealed class GuidedProgressionState
    {
        public GamePlayMode PlayMode { get; set; } = GamePlayMode.Sandbox;
        public GameDifficultyMode Difficulty { get; set; } = GameDifficultyMode.Standard;
        public uint PlayerKingdomId { get; set; } = 1;
        public bool AutoClaimOnComplete { get; set; } = true;
        public bool DeveloperRevealAll { get; set; } = false;

        public byte CurrentChapterIndex { get; set; } = 1;
        public bool ChronicleCompleted { get; set; } = false;
        public float EarnedLiteracyBonus01 { get; set; } = 0f;

        public int LastReliefElapsedDay { get; set; } = -999;
        public int TotalReliefGrantsUsed { get; set; } = 0;
        public int MaxReliefGrants { get; set; } = 4;

        public ProgressionActionCounters Counters { get; } = new();
        public EconomicHealthSnapshot HealthSnapshot { get; } = new();

        public List<TaskRuntimeRecord> TaskStates { get; } = new(36);
        public List<RewardReceipt> Receipts { get; } = new(36);
        public List<string> CompletedMilestones { get; } = new(16);

        private readonly Dictionary<string, TaskRuntimeRecord> _taskLookup = new(40, StringComparer.Ordinal);
        private readonly HashSet<ushort> _unlockedFeatures = new(20);
        private readonly HashSet<string> _unlockedLexicon = new(16, StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _committedTransactions = new(40, StringComparer.Ordinal);
        private readonly Queue<ProgressionNotificationRecord> _notifications = new(16);

        public bool IsGuidedChronicle => PlayMode == GamePlayMode.GuidedChronicle;
        public IReadOnlyCollection<ushort> UnlockedFeatureIds => _unlockedFeatures;
        public IReadOnlyCollection<string> UnlockedLexiconTerms => _unlockedLexicon;
        public IReadOnlyCollection<string> CommittedTransactionIds => _committedTransactions;
        public int PendingNotificationsCount => _notifications.Count;

        public GuidedProgressionState()
        {
            InitializeCatalogTasks();
        }

        public void Configure(GamePlayMode mode, GameDifficultyMode difficulty, uint playerKingdomId = 1, bool preserveUnlockedOnSameMode = false)
        {
            PlayMode = mode;
            Difficulty = difficulty;
            PlayerKingdomId = playerKingdomId > 0 ? playerKingdomId : 1u;

            var profile = ProgressionCatalog.GetDifficultyProfile(difficulty);
            MaxReliefGrants = profile.MaxEmergencyReliefGrants;

            if (!preserveUnlockedOnSameMode)
            {
                ResetStateForNewRun();
            }
        }

        public void ResetStateForNewRun()
        {
            CurrentChapterIndex = 1;
            ChronicleCompleted = false;
            EarnedLiteracyBonus01 = 0f;
            LastReliefElapsedDay = -999;
            TotalReliefGrantsUsed = 0;
            MaxReliefGrants = ProgressionCatalog.GetDifficultyProfile(Difficulty).MaxEmergencyReliefGrants;

            ResetCounters();
            Receipts.Clear();
            CompletedMilestones.Clear();
            _committedTransactions.Clear();
            _unlockedFeatures.Clear();
            _unlockedLexicon.Clear();
            _notifications.Clear();

            HealthSnapshot.HealthLevel = EconomicHealthLevel.Level0_Normal;
            HealthSnapshot.Drivers = DistressDriverFlags.None;
            HealthSnapshot.ConsecutiveDistressDays = 0;
            HealthSnapshot.LastEvaluatedElapsedDay = -1;

            InitializeCatalogTasks();

            if (PlayMode == GamePlayMode.Sandbox)
            {
                UnlockAllFeaturesAndLexicon();
                CurrentChapterIndex = 12;
            }
            else
            {
                // Guided Chronicle starts focused: Chronicle + Settlement Summary + HUD + Save/Settings always open
                // First task t1_observe_realm is immediately Active
                var first = FindTaskRuntime("t1_observe_realm");
                if (first != null) first.Status = ProgressionTaskStatus.Active;
            }
        }

        private void ResetCounters()
        {
            Counters.CropsSownCount = 0;
            Counters.BarleySownCount = 0;
            Counters.ParcelsIrrigatedCount = 0;
            Counters.GranariesExpandedCount = 0;
            Counters.HousingBuiltCount = 0;
            Counters.WorkshopsSupportedCount = 0;
            Counters.MarketsCharteredCount = 0;
            Counters.TradeDispatchesCount = 0;
            Counters.FiscalEdictsCount = 0;
            Counters.SchoolsCharteredCount = 0;
            Counters.TechsAdoptedCount = 0;
            Counters.TemplesFoundedCount = 0;
            Counters.FestivalsHeldCount = 0;
            Counters.DiplomaticActionsCount = 0;
            Counters.TreatiesSignedCount = 0;
            Counters.SoldiersRecruitedCount = 0;
            Counters.RegimentsDrilledCount = 0;
            Counters.CampsFortifiedCount = 0;
            Counters.MonumentsFundedCount = 0;
        }

        private void InitializeCatalogTasks()
        {
            TaskStates.Clear();
            _taskLookup.Clear();

            for (int i = 0; i < ProgressionCatalog.Tasks.Count; i++)
            {
                var def = ProgressionCatalog.Tasks[i];
                var rec = new TaskRuntimeRecord
                {
                    TaskId = def.TaskId,
                    ChapterIndex = def.ChapterIndex,
                    Category = def.Category,
                    Status = ProgressionTaskStatus.Locked,
                    TargetValue = def.TargetValue
                };
                TaskStates.Add(rec);
                _taskLookup[rec.TaskId] = rec;
            }

            for (int i = 0; i < ProgressionCatalog.RecoveryTasks.Count; i++)
            {
                var def = ProgressionCatalog.RecoveryTasks[i];
                var rec = new TaskRuntimeRecord
                {
                    TaskId = def.TaskId,
                    ChapterIndex = 0,
                    Category = ProgressionTaskCategory.Recovery,
                    Status = ProgressionTaskStatus.Locked,
                    TargetValue = def.TargetValue,
                    IsRecoveryActive = false
                };
                TaskStates.Add(rec);
                _taskLookup[rec.TaskId] = rec;
            }
        }

        public void UnlockAllFeaturesAndLexicon()
        {
            foreach (FeatureUnlockId fid in Enum.GetValues(typeof(FeatureUnlockId)))
            {
                if (fid != FeatureUnlockId.None)
                    _unlockedFeatures.Add((ushort)fid);
            }
            for (int i = 0; i < ProgressionCatalog.Tasks.Count; i++)
            {
                string term = ProgressionCatalog.Tasks[i].Reward?.UnlockLexiconTerm;
                if (!string.IsNullOrEmpty(term))
                    _unlockedLexicon.Add(term);
            }
            for (int i = 0; i < ProgressionCatalog.RecoveryTasks.Count; i++)
            {
                string term = ProgressionCatalog.RecoveryTasks[i].Reward?.UnlockLexiconTerm;
                if (!string.IsNullOrEmpty(term))
                    _unlockedLexicon.Add(term);
            }
        }

        public bool IsFeatureUnlocked(FeatureUnlockId feature)
        {
            if (feature == FeatureUnlockId.None) return true;
            if (PlayMode == GamePlayMode.Sandbox || DeveloperRevealAll) return true;
            return _unlockedFeatures.Contains((ushort)feature);
        }

        public void UnlockFeature(FeatureUnlockId feature)
        {
            if (feature != FeatureUnlockId.None)
                _unlockedFeatures.Add((ushort)feature);
        }

        public void RestoreUnlockedFeatureRaw(ushort id)
        {
            if (id > 0) _unlockedFeatures.Add(id);
        }

        public void UnlockLexiconTerm(string term)
        {
            if (!string.IsNullOrEmpty(term))
                _unlockedLexicon.Add(term);
        }

        public bool IsLexiconTermUnlocked(string term)
        {
            if (string.IsNullOrEmpty(term)) return true;
            if (PlayMode == GamePlayMode.Sandbox || DeveloperRevealAll || ChronicleCompleted) return true;
            // Core foundational terms are readable from start, chapter unlocks highlight newly discovered entries
            return _unlockedLexicon.Contains(term);
        }

        public bool HasCommittedTransaction(string txnId) => _committedTransactions.Contains(txnId);

        public void CommitTransaction(string txnId)
        {
            if (!string.IsNullOrEmpty(txnId))
                _committedTransactions.Add(txnId);
        }

        public void RecordMilestone(string key)
        {
            if (!string.IsNullOrEmpty(key) && !CompletedMilestones.Contains(key))
                CompletedMilestones.Add(key);
        }

        public void EnqueueNotification(ProgressionNotificationRecord rec)
        {
            if (rec == null) return;
            if (_notifications.Count < 24)
                _notifications.Enqueue(rec);
        }

        public bool TryDequeueNotification(out ProgressionNotificationRecord rec)
        {
            if (_notifications.Count > 0)
            {
                rec = _notifications.Dequeue();
                return true;
            }
            rec = null;
            return false;
        }

        public TaskRuntimeRecord FindTaskRuntime(string taskId)
        {
            if (string.IsNullOrEmpty(taskId)) return null;
            _taskLookup.TryGetValue(taskId, out var rec);
            return rec;
        }

        public TaskRuntimeRecord GetPrimaryActiveTask()
        {
            // Surface active recovery task first if Level 3 emergency hits, otherwise current chapter's active primary task
            if (HealthSnapshot.HealthLevel >= EconomicHealthLevel.Level2_GuidedRecovery)
            {
                for (int i = 0; i < TaskStates.Count; i++)
                {
                    var t = TaskStates[i];
                    if (t.Category == ProgressionTaskCategory.Recovery && t.IsRecoveryActive &&
                        (t.Status == ProgressionTaskStatus.Active || t.Status == ProgressionTaskStatus.Completed))
                    {
                        return t;
                    }
                }
            }

            for (int i = 0; i < TaskStates.Count; i++)
            {
                var t = TaskStates[i];
                if (t.Category == ProgressionTaskCategory.Primary &&
                    (t.Status == ProgressionTaskStatus.Active || t.Status == ProgressionTaskStatus.Completed))
                {
                    return t;
                }
            }
            return null;
        }

        public void SyncRecoveryTasks(DistressDriverFlags flags, EconomicHealthLevel level)
        {
            SyncSingleRecovery("rec_food_emergency", (flags & DistressDriverFlags.FoodShortage) != 0 && level >= EconomicHealthLevel.Level1_Warning);
            SyncSingleRecovery("rec_treasury_relief", (flags & DistressDriverFlags.TreasuryBankrupt) != 0 && level >= EconomicHealthLevel.Level1_Warning);
            SyncSingleRecovery("rec_repair_supply", (flags & DistressDriverFlags.BrokenSupplyChain) != 0);
            SyncSingleRecovery("rec_civic_unrest", (flags & DistressDriverFlags.SevereUnmetNeeds) != 0 && level >= EconomicHealthLevel.Level2_GuidedRecovery);
        }

        private void SyncSingleRecovery(string taskId, bool shouldBeActive)
        {
            var rec = FindTaskRuntime(taskId);
            if (rec == null) return;
            if (shouldBeActive && !rec.IsRecoveryActive && rec.Status != ProgressionTaskStatus.Claimed)
            {
                rec.IsRecoveryActive = true;
                if (rec.Status == ProgressionTaskStatus.Locked)
                    rec.Status = ProgressionTaskStatus.Active;
            }
            else if (!shouldBeActive && rec.IsRecoveryActive && rec.Status == ProgressionTaskStatus.Active)
            {
                rec.IsRecoveryActive = false;
            }
        }
    }
}
