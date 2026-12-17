using System;
using System.Collections.Generic;

namespace Game.Science.Problems
{
    /// <summary>
    /// Deterministic, priority-ordered problem queue for a kingdom or settlement.
    /// Orders problems strictly by PriorityScore -> Urgency -> SeverityScore -> DetectedDate -> ProblemId.
    /// Pre-allocates buffers to guarantee zero heap allocations in steady-state operations.
    /// </summary>
    public sealed class ProblemQueue
    {
        private readonly List<ResearchProblem> _problems;
        private readonly Dictionary<uint, ResearchProblem> _problemsById;
        private readonly Dictionary<string, ResearchProblem> _problemsByKey;
        private readonly Dictionary<ProblemDeduplicationKey, ResearchProblem> _problemsByStructKey;
        private readonly ProblemPriorityComparer _comparer;

        public int Count => _problems.Count;

        public ProblemQueue(int initialCapacity = 32)
        {
            _problems = new List<ResearchProblem>(initialCapacity);
            _problemsById = new Dictionary<uint, ResearchProblem>(initialCapacity);
            _problemsByKey = new Dictionary<string, ResearchProblem>(initialCapacity, StringComparer.Ordinal);
            _problemsByStructKey = new Dictionary<ProblemDeduplicationKey, ResearchProblem>(initialCapacity);
            _comparer = new ProblemPriorityComparer();
        }

        /// <summary>
        /// Adds a new problem or updates an existing one if the deduplication key is already present.
        /// Re-sorts the queue deterministically in-place.
        /// </summary>
        public bool EnqueueOrUpdate(ResearchProblem problem)
        {
            if (problem == null) return false;

            if (_problemsByStructKey.TryGetValue(problem.KeyStruct, out var existing))
            {
                existing.UpdateEvidence(problem.Evidence, problem.LastUpdatedDate, problem.ParentRecordId);
                Sort();
                return false; // Updated existing
            }

            _problems.Add(problem);
            _problemsById[problem.ProblemId] = problem;
            _problemsByKey[problem.DeduplicationKey] = problem;
            _problemsByStructKey[problem.KeyStruct] = problem;
            Sort();
            return true; // Added new
        }

        public bool TryGet(uint problemId, out ResearchProblem problem)
        {
            return _problemsById.TryGetValue(problemId, out problem);
        }

        public bool TryGetByDeduplicationKey(in ProblemDeduplicationKey key, out ResearchProblem problem)
        {
            return _problemsByStructKey.TryGetValue(key, out problem);
        }

        public bool TryGetByDeduplicationKey(string key, out ResearchProblem problem)
        {
            if (string.IsNullOrEmpty(key))
            {
                problem = null;
                return false;
            }
            return _problemsByKey.TryGetValue(key, out problem);
        }

        public bool Remove(uint problemId)
        {
            if (!_problemsById.TryGetValue(problemId, out var problem))
                return false;

            _problemsById.Remove(problemId);
            _problemsByKey.Remove(problem.DeduplicationKey);
            _problemsByStructKey.Remove(problem.KeyStruct);
            _problems.Remove(problem);
            return true;
        }

        public void Sort()
        {
            _problems.Sort(_comparer);
        }

        /// <summary>
        /// Populates an external sink list with all active, unresolved problems in deterministic priority order.
        /// Zero allocations when the sink list has sufficient capacity.
        /// </summary>
        public void PopulateActiveProblems(List<ResearchProblem> sink)
        {
            if (sink == null) return;
            sink.Clear();

            for (int i = 0; i < _problems.Count; i++)
            {
                var prob = _problems[i];
                if (prob.IsActive)
                {
                    sink.Add(prob);
                }
            }
        }

        public IReadOnlyList<ResearchProblem> AllProblems => _problems;

        public void Clear()
        {
            _problems.Clear();
            _problemsById.Clear();
            _problemsByKey.Clear();
            _problemsByStructKey.Clear();
        }

        /// <summary>
        /// Deterministic comparer establishing total ordering across research problems.
        /// Breaks all ties unambiguously using stable ProblemId.
        /// </summary>
        private sealed class ProblemPriorityComparer : IComparer<ResearchProblem>
        {
            public int Compare(ResearchProblem x, ResearchProblem y)
            {
                if (ReferenceEquals(x, y)) return 0;
                if (x == null) return 1;
                if (y == null) return -1;

                // 1. Highest PriorityScore first (descending)
                int priorityComparison = y.PriorityScore.CompareTo(x.PriorityScore);
                if (priorityComparison != 0) return priorityComparison;

                // 2. Highest Urgency first (descending)
                int urgencyComparison = y.Urgency.CompareTo(x.Urgency);
                if (urgencyComparison != 0) return urgencyComparison;

                // 3. Highest SeverityScore first (descending)
                int severityComparison = y.SeverityScore.CompareTo(x.SeverityScore);
                if (severityComparison != 0) return severityComparison;

                // 4. Oldest DetectedDate first (ascending)
                int dateComparison = x.DetectedDate.CompareTo(y.DetectedDate);
                if (dateComparison != 0) return dateComparison;

                // 5. Deterministic tie-breaker: Lowest ProblemId first (ascending)
                return x.ProblemId.CompareTo(y.ProblemId);
            }
        }
    }
}
