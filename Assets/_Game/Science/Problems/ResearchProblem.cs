using System;
using System.Collections.Generic;
using Game.Science.Candidates;
using Game.Time;

namespace Game.Science.Problems
{
    /// <summary>
    /// Autonomous research problem entity representing an unresolved physical, economic,
    /// military, or ecological bottleneck emerging from simulation conditions.
    /// Strictly non-teleological; does not represent a technology unlock or research quest.
    /// </summary>
    public sealed class ResearchProblem
    {
        public uint ProblemId { get; init; }
        public string DeduplicationKey { get; init; }
        public ProblemDeduplicationKey KeyStruct => new(Category, Domains, Context.OriginSettlementId, Context.TargetCommodityId, Context.TargetEntityId);
        public string Title { get; set; }
        public ProblemCategory Category { get; init; }
        public ProblemDomain Domains { get; set; }
        public ProblemContext Context { get; init; }
        public ProblemEvidence Evidence { get; init; }
        public ProblemOwnership Ownership { get; init; }
        public ProblemLifecycleState Lifecycle { get; set; }
        public ProblemSeverityTier SeverityTier { get; set; }
        public float SeverityScore { get; set; }
        public float Urgency { get; set; }
        public float PriorityScore { get; set; }
        public HistoricalDate DetectedDate { get; init; }
        public HistoricalDate LastUpdatedDate { get; set; }
        public uint ParentRecordId { get; set; }
        public uint ChronicleRecordId { get; set; }
        public ProblemResolutionState Resolution { get; init; }

        private readonly List<CapabilityCandidate> _candidates = new(4);
        public IReadOnlyList<CapabilityCandidate> Candidates => _candidates;

        public void SetCandidates(IEnumerable<CapabilityCandidate> candidates)
        {
            _candidates.Clear();
            if (candidates != null)
            {
                foreach (var c in candidates)
                {
                    if (c != null) _candidates.Add(c);
                }
            }
        }

        public void AddCandidate(CapabilityCandidate candidate)
        {
            if (candidate != null && !_candidates.Contains(candidate))
            {
                _candidates.Add(candidate);
            }
        }

        public void ClearCandidates()
        {
            _candidates.Clear();
        }

        public bool IsActive => Lifecycle == ProblemLifecycleState.Active ||
                                Lifecycle == ProblemLifecycleState.Escalating ||
                                Lifecycle == ProblemLifecycleState.Stable ||
                                Lifecycle == ProblemLifecycleState.Detected ||
                                Lifecycle == ProblemLifecycleState.Evaluated;

        public ResearchProblem(
            uint problemId,
            string deduplicationKey,
            string title,
            ProblemCategory category,
            ProblemDomain domains,
            ProblemContext context,
            ProblemEvidence evidence,
            ProblemOwnership ownership,
            HistoricalDate detectedDate,
            uint parentRecordId = 0)
        {
            ProblemId = problemId;
            DeduplicationKey = deduplicationKey ?? throw new ArgumentNullException(nameof(deduplicationKey));
            Title = title ?? string.Empty;
            Category = category;
            Domains = domains;
            Context = context ?? new ProblemContext();
            Evidence = evidence ?? new ProblemEvidence();
            Ownership = ownership ?? new ProblemOwnership();
            DetectedDate = detectedDate;
            LastUpdatedDate = detectedDate;
            ParentRecordId = parentRecordId;
            ChronicleRecordId = 0;
            Lifecycle = ProblemLifecycleState.Active;
            Resolution = new ProblemResolutionState();

            RecalculateScores();
        }

        /// <summary>
        /// Recalculates quantitative severity, urgency, tier, and final priority score.
        /// Deterministic and allocation-free.
        /// </summary>
        public void RecalculateScores(float availableResearchCapacityWeight = 0.0f)
        {
            SeverityScore = Evidence.CalculateSeverityScore();
            Urgency = Evidence.CalculateUrgency();

            // Derive discrete tier
            if (SeverityScore >= 2.50f || Urgency >= 0.85f)
                SeverityTier = ProblemSeverityTier.Existential;
            else if (SeverityScore >= 1.50f || Urgency >= 0.60f)
                SeverityTier = ProblemSeverityTier.Acute;
            else if (SeverityScore >= 0.70f || Urgency >= 0.35f)
                SeverityTier = ProblemSeverityTier.Moderate;
            else
                SeverityTier = ProblemSeverityTier.Latent;

            // Priority considers severity, urgency, economic loss, population, and strategic risk
            float basePriority = (SeverityScore * 0.35f) + (Urgency * 0.35f) + (Evidence.StrategicRisk * 0.20f) + (availableResearchCapacityWeight * 0.10f);
            PriorityScore = MathF.Max(0.01f, basePriority);
        }

        /// <summary>
        /// Updates the problem with newly observed evidence, accumulating duration and updating scores.
        /// </summary>
        public void UpdateEvidence(ProblemEvidence newEvidence, HistoricalDate currentDate, uint parentRecordId = 0)
        {
            if (newEvidence == null) return;

            if (Lifecycle == ProblemLifecycleState.Resolved || Lifecycle == ProblemLifecycleState.Archived)
            {
                Lifecycle = ProblemLifecycleState.Active;
                Resolution.Reset();
            }
            else if (Lifecycle == ProblemLifecycleState.Detected)
            {
                Lifecycle = ProblemLifecycleState.Active;
            }

            int elapsedDays = Math.Max(1, currentDate.Day - LastUpdatedDate.Day);
            Evidence.Merge(newEvidence, elapsedDays);
            LastUpdatedDate = currentDate;

            if (parentRecordId > 0)
            {
                ParentRecordId = parentRecordId;
            }

            RecalculateScores();

            if (Lifecycle == ProblemLifecycleState.Active && SeverityTier >= ProblemSeverityTier.Acute)
            {
                Lifecycle = ProblemLifecycleState.Escalating;
            }
            else if (Lifecycle == ProblemLifecycleState.Escalating && SeverityTier < ProblemSeverityTier.Acute)
            {
                Lifecycle = ProblemLifecycleState.Stable;
            }
        }

        public void UpdateMarketMetrics(
            float currentStock,
            float dailyDemand,
            float lastSpotPrice,
            float priceMultiplier,
            HistoricalDate currentDate,
            uint parentRecordId = 0)
        {
            if (Lifecycle == ProblemLifecycleState.Resolved || Lifecycle == ProblemLifecycleState.Archived)
            {
                Lifecycle = ProblemLifecycleState.Active;
                Resolution.Reset();
            }
            else if (Lifecycle == ProblemLifecycleState.Detected)
            {
                Lifecycle = ProblemLifecycleState.Active;
            }

            int elapsedDays = Math.Max(1, currentDate.Day - LastUpdatedDate.Day);
            Evidence.ObservedStock = currentStock;
            Evidence.ObservedDemand = dailyDemand;
            Evidence.ObservedPrice = lastSpotPrice;
            Evidence.ObservedShortfall = MathF.Max(0f, dailyDemand - currentStock);
            Evidence.DurationDays += elapsedDays;
            Evidence.CustomMetric = priceMultiplier;
            LastUpdatedDate = currentDate;

            if (parentRecordId > 0)
            {
                ParentRecordId = parentRecordId;
            }

            RecalculateScores();

            if (Lifecycle == ProblemLifecycleState.Active && SeverityTier >= ProblemSeverityTier.Acute)
            {
                Lifecycle = ProblemLifecycleState.Escalating;
            }
            else if (Lifecycle == ProblemLifecycleState.Escalating && SeverityTier < ProblemSeverityTier.Acute)
            {
                Lifecycle = ProblemLifecycleState.Stable;
            }
        }

        public void UpdateCraftMetrics(
            float capacityUnits,
            float demandUnits,
            float defectRate,
            float toolWearRate,
            HistoricalDate currentDate,
            uint parentRecordId = 0)
        {
            if (Lifecycle == ProblemLifecycleState.Resolved || Lifecycle == ProblemLifecycleState.Archived)
            {
                Lifecycle = ProblemLifecycleState.Active;
                Resolution.Reset();
            }
            else if (Lifecycle == ProblemLifecycleState.Detected)
            {
                Lifecycle = ProblemLifecycleState.Active;
            }

            int elapsedDays = Math.Max(1, currentDate.Day - LastUpdatedDate.Day);
            Evidence.ObservedCapacity = capacityUnits;
            Evidence.ObservedDemand = demandUnits;
            Evidence.ObservedFailureRate = defectRate;
            Evidence.ObservedShortfall = MathF.Max(0f, demandUnits - capacityUnits);
            Evidence.DurationDays += elapsedDays;
            Evidence.CustomMetric = toolWearRate;
            LastUpdatedDate = currentDate;

            if (parentRecordId > 0)
            {
                ParentRecordId = parentRecordId;
            }

            RecalculateScores();

            if (Lifecycle == ProblemLifecycleState.Active && SeverityTier >= ProblemSeverityTier.Acute)
            {
                Lifecycle = ProblemLifecycleState.Escalating;
            }
            else if (Lifecycle == ProblemLifecycleState.Escalating && SeverityTier < ProblemSeverityTier.Acute)
            {
                Lifecycle = ProblemLifecycleState.Stable;
            }
        }

        /// <summary>
        /// Manually escalates the problem, increasing urgency and elevating lifecycle state.
        /// </summary>
        public void Escalate(HistoricalDate currentDate, float urgencyBoost = 0.15f)
        {
            Urgency = Math.Clamp(Urgency + urgencyBoost, 0f, 1f);
            Lifecycle = ProblemLifecycleState.Escalating;
            LastUpdatedDate = currentDate;
            RecalculateScores();
        }

        /// <summary>
        /// De-escalates the problem as simulation pressure softens.
        /// </summary>
        public void Deescalate(HistoricalDate currentDate, float urgencyDecay = 0.10f)
        {
            Urgency = Math.Clamp(Urgency - urgencyDecay, 0.05f, 1f);
            if (Lifecycle == ProblemLifecycleState.Escalating)
            {
                Lifecycle = ProblemLifecycleState.Stable;
            }
            LastUpdatedDate = currentDate;
            RecalculateScores();
        }

        /// <summary>
        /// Resolves the problem following an intervention (technology discovery, trade treaty, policy).
        /// </summary>
        public void Resolve(ProblemResolutionType resolutionType, uint resolvingEntityId, HistoricalDate currentDate, string summary)
        {
            Lifecycle = ProblemLifecycleState.Resolved;
            LastUpdatedDate = currentDate;
            Resolution.MarkResolved(resolutionType, resolvingEntityId, currentDate, summary);
        }

        /// <summary>
        /// Reactivates an existing historical problem when simulation conditions worsen again.
        /// Preserves the stable entity ID and causal continuity.
        /// </summary>
        public void Reactivate(ProblemEvidence recurrenceEvidence, HistoricalDate currentDate, uint parentRecordId = 0)
        {
            Lifecycle = ProblemLifecycleState.Active;
            Resolution.Reset();
            UpdateEvidence(recurrenceEvidence, currentDate, parentRecordId);
        }

        /// <summary>
        /// Archives an old resolved or chronic problem into historical records.
        /// </summary>
        public void Archive(HistoricalDate currentDate)
        {
            Lifecycle = ProblemLifecycleState.Archived;
            LastUpdatedDate = currentDate;
        }

        /// <summary>
        /// Generates a deterministic deduplication key based on essential problem dimensions.
        /// Prevents duplicate entity generation across consecutive simulation ticks.
        /// </summary>
        public static string BuildDeduplicationKey(
            ProblemCategory category,
            ProblemDomain domains,
            uint settlementId,
            uint targetCommodityId,
            uint targetEntityId)
        {
            return $"Cat_{(byte)category}_Dom_{(uint)domains}_Sett_{settlementId}_Comm_{targetCommodityId}_Ent_{targetEntityId}";
        }
    }
}
