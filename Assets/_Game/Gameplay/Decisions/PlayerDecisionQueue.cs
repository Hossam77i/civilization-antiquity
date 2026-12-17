using System;
using System.Collections.Generic;
using Game.Presentation.Commands;
using Game.Presentation.Notifications;
using Game.Simulation.World;
using Game.Time;

namespace Game.Gameplay.Decisions
{
    public enum DecisionCategory : byte
    {
        DomesticAffairs = 0,
        ForeignDiplomacy = 1,
        MilitaryMobilization = 2,
        ReligiousObservance = 3,
        EconomicPolicy = 4
    }

    public enum DecisionUrgency : byte
    {
        Low = 0,
        Normal = 1,
        High = 2,
        Critical = 3
    }

    public sealed class DecisionChoice
    {
        public int ChoiceIndex { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string KnownEffects { get; init; } = string.Empty;
        public string EstimatedRisks { get; init; } = string.Empty;
        public float SilverCostDeben { get; init; } = 0f;
        public float GrainCostTons { get; init; } = 0f;
        public ISimulationCommand CommandToExecute { get; init; }
        public Dictionary<string, float> Effects { get; init; }

        public DecisionChoice() { }

        public DecisionChoice(int index, string title, string description, Dictionary<string, float> effects = null)
        {
            ChoiceIndex = index;
            Title = title;
            Description = description;
            Effects = effects ?? new Dictionary<string, float>();
        }
    }

    public sealed class PendingDecision
    {
        public uint DecisionId { get; init; }
        public uint PolityId { get; init; }
        public string Title { get; init; } = string.Empty;
        public string ContextNarrative { get; init; } = string.Empty;
        public DecisionCategory Category { get; init; }
        public DecisionUrgency Urgency { get; init; }
        public HistoricalDate Date { get; init; }
        public NotificationSeverity Severity { get; init; } = NotificationSeverity.Important;
        public List<DecisionChoice> Choices { get; } = new(4);
        public int SelectedChoiceIndex { get; set; } = -1;
        public bool IsResolved => SelectedChoiceIndex >= 0;

        public PendingDecision() { }

        public PendingDecision(
            uint decisionId,
            uint polityId,
            string title,
            string narrative,
            DecisionCategory category,
            DecisionUrgency urgency,
            HistoricalDate date,
            List<DecisionChoice> choices)
        {
            DecisionId = decisionId;
            PolityId = polityId;
            Title = title;
            ContextNarrative = narrative;
            Category = category;
            Urgency = urgency;
            Date = date;
            Severity = urgency == DecisionUrgency.Critical ? NotificationSeverity.Critical : NotificationSeverity.Important;
            if (choices != null) Choices.AddRange(choices);
        }
    }

    /// <summary>
    /// Event-driven decision queue formalizing the:
    /// Simulation Event -> Notification -> Decision Context -> Available Choices -> Preview -> Command -> Simulation loop.
    /// Strictly maintains unidirectional command execution without direct UI mutation.
    /// </summary>
    public sealed class PlayerDecisionQueue
    {
        private readonly List<PendingDecision> _pending = new(16);
        private uint _nextDecisionId = 1;

        public bool PauseOnCriticalDecisions { get; set; } = false;
        public IReadOnlyList<PendingDecision> PendingDecisions => _pending;
        public int UnresolvedCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < _pending.Count; i++)
                {
                    if (!_pending[i].IsResolved) c++;
                }
                return c;
            }
        }

        public event Action<PendingDecision> OnDecisionEnqueued;
        public event Action<PendingDecision, DecisionChoice> OnDecisionResolved;

        public void EnqueueDecision(PendingDecision decision)
        {
            if (decision == null) return;
            _pending.Add(decision);
            OnDecisionEnqueued?.Invoke(decision);
        }

        public PendingDecision EnqueueDecision(
            string title,
            string narrative,
            NotificationSeverity severity,
            IEnumerable<DecisionChoice> choices)
        {
            var dec = new PendingDecision
            {
                DecisionId = _nextDecisionId++,
                Title = title,
                ContextNarrative = narrative,
                Severity = severity
            };

            if (choices != null)
            {
                dec.Choices.AddRange(choices);
            }

            _pending.Add(dec);
            OnDecisionEnqueued?.Invoke(dec);
            return dec;
        }

        public bool ResolveDecision(
            uint decisionId,
            int choiceIndex,
            SimulationWorld world,
            CommandProcessor commandProcessor,
            out CommandResult commandResult)
        {
            commandResult = null;
            PendingDecision target = null;

            for (int i = 0; i < _pending.Count; i++)
            {
                if (_pending[i].DecisionId == decisionId && !_pending[i].IsResolved)
                {
                    target = _pending[i];
                    break;
                }
            }

            if (target == null || choiceIndex < 0 || choiceIndex >= target.Choices.Count)
            {
                return false;
            }

            var choice = target.Choices[choiceIndex];
            target.SelectedChoiceIndex = choiceIndex;

            // Execute command through authoritative command pipeline
            if (choice.CommandToExecute != null && commandProcessor != null && world != null)
            {
                commandResult = commandProcessor.ExecuteCommand(world, choice.CommandToExecute);
            }

            OnDecisionResolved?.Invoke(target, choice);
            return true;
        }

        public void Clear()
        {
            _pending.Clear();
        }
    }
}
