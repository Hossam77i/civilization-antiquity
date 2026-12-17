using System;

namespace Game.Science.Candidates
{
    /// <summary>
    /// Configurable computational search budget enforcing strict bounds on candidate generation.
    /// Mathematically guarantees termination and eliminates combinatorial explosion on mobile hardware.
    /// Calibration data, not an immutable engine law.
    /// </summary>
    public sealed class CandidateSearchBudget
    {
        public int MaxCandidatesPerProblem { get; set; } = 4;
        public int MaxCandidatesPerRule { get; set; } = 2;
        public int MaxMaterialNeighbors { get; set; } = 8;
        public int MaxProcessNeighbors { get; set; } = 4;
        public int MaxEvaluationOperations { get; set; } = 256;

        public int OperationsExecuted { get; private set; }
        public bool BudgetExhausted => OperationsExecuted >= MaxEvaluationOperations;

        public CandidateSearchBudget(
            int maxCandidatesPerProblem = 4,
            int maxCandidatesPerRule = 2,
            int maxMaterialNeighbors = 8,
            int maxProcessNeighbors = 4,
            int maxEvaluationOperations = 256)
        {
            MaxCandidatesPerProblem = Math.Max(1, maxCandidatesPerProblem);
            MaxCandidatesPerRule = Math.Max(1, maxCandidatesPerRule);
            MaxMaterialNeighbors = Math.Max(1, maxMaterialNeighbors);
            MaxProcessNeighbors = Math.Max(1, maxProcessNeighbors);
            MaxEvaluationOperations = Math.Max(1, maxEvaluationOperations);
            OperationsExecuted = 0;
        }

        public void RecordOperation(int count = 1)
        {
            OperationsExecuted += count;
        }

        public void Reset()
        {
            OperationsExecuted = 0;
        }
    }
}
