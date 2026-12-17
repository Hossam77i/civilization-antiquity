using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Strategy
{
    /// <summary>
    /// Master simulation statecraft engine coordinating long-horizon national planning,
    /// strategic intents, national priority profiles, institutional memory, ruler legacies,
    /// and AI strategic actors.
    /// Pure C# simulation engine with zero UnityEngine references.
    /// </summary>
    public sealed class StrategicStatecraftSystem
    {
        private readonly SimulationWorld _world;

        public uint PlayerKingdomId { get; set; } = 1;
        public NationalPriorityProfile Priorities { get; private set; } = new();
        public List<StrategicIntent> ActiveIntents { get; } = new();
        public List<StrategicPlan> ActivePlans { get; } = new();
        public InstitutionalMemorySystem InstitutionalMemory { get; } = new();
        public RulerStrategicMemory RulerMemory { get; } = new();
        public AiStrategicEngine AiEngine { get; } = new();

        public uint NextIntentId { get; set; } = 1;
        public uint NextPlanId { get; set; } = 1;
        public uint NextStepId { get; set; } = 1;

        public StrategicStatecraftSystem(SimulationWorld world)
        {
            _world = world;
        }

        public void SetPriorities(NationalPriorityProfile profile)
        {
            if (profile != null)
            {
                Priorities = profile;
            }
        }

        public StrategicIntent FormulateIntent(
            string title,
            StrategicHorizon horizon,
            StrategicDomain domain,
            StrategicPriorityLevel priority,
            IndicatorMetricType targetMetric,
            float targetValue,
            float baselineValue,
            int targetYear,
            float confidence = 0.85f)
        {
            var date = _world?.Clock?.CurrentDate ?? new Game.Time.HistoricalDate(-1250, 1, 1);
            uint rulerId = _world?.Politics?.GetPolityPolitics(PlayerKingdomId)?.Ruler?.AgentId ?? 1;
            var intent = new StrategicIntent(
                NextIntentId++,
                PlayerKingdomId,
                rulerId,
                date,
                horizon,
                domain,
                title,
                priority,
                targetMetric.ToString(),
                targetValue,
                baselineValue)
            {
                Confidence = confidence
            };

            ActiveIntents.Add(intent);
            return intent;
        }

        public StrategicPlan AdoptPlan(
            string title,
            StrategicDomain primaryDomain,
            StrategicHorizon horizon,
            int plannedEndYear,
            List<PlanStep> steps = null,
            uint? linkedIntentId = null)
        {
            var date = _world?.Clock?.CurrentDate ?? new Game.Time.HistoricalDate(-1250, 1, 1);
            int durationYears = Math.Max(1, plannedEndYear - date.Year);
            var plan = new StrategicPlan(
                NextPlanId++,
                linkedIntentId ?? 0,
                PlayerKingdomId,
                title,
                $"Strategic program for {primaryDomain} across {horizon} horizon.",
                horizon,
                date,
                durationYears);

            if (steps != null)
            {
                for (int i = 0; i < steps.Count; i++)
                {
                    plan.AddStep(steps[i]);
                }
            }

            ActivePlans.Add(plan);
            return plan;
        }

        public bool AdaptPlan(uint planId, string note)
        {
            for (int i = 0; i < ActivePlans.Count; i++)
            {
                if (ActivePlans[i].PlanId == planId)
                {
                    ActivePlans[i].AdaptPlan(note);
                    return true;
                }
            }
            return false;
        }

        public bool SuspendPlan(uint planId, string reason)
        {
            for (int i = 0; i < ActivePlans.Count; i++)
            {
                if (ActivePlans[i].PlanId == planId)
                {
                    ActivePlans[i].Suspend(reason);
                    return true;
                }
            }
            return false;
        }

        public bool ResumePlan(uint planId)
        {
            for (int i = 0; i < ActivePlans.Count; i++)
            {
                if (ActivePlans[i].PlanId == planId)
                {
                    ActivePlans[i].Resume();
                    return true;
                }
            }
            return false;
        }

        public bool AbandonPlan(uint planId, string reason)
        {
            for (int i = 0; i < ActivePlans.Count; i++)
            {
                if (ActivePlans[i].PlanId == planId)
                {
                    ActivePlans[i].Abandon(reason);
                    return true;
                }
            }
            return false;
        }

        public StrategicIndicatorProfile EvaluateIndicators(uint kingdomId)
        {
            if (_world == null) return new StrategicIndicatorProfile();
            return StrategicIndicatorEngine.EvaluateKingdom(_world, kingdomId);
        }

        public StrategicResilienceEvaluator.ResilienceReport EvaluateResilience(uint kingdomId)
        {
            if (_world == null) return new StrategicResilienceEvaluator.ResilienceReport();
            return StrategicResilienceEvaluator.EvaluateResilience(_world, kingdomId);
        }

        public void StepDay()
        {
            // Reserved for high-cadence daily statecraft updates if needed
        }

        public void ExecuteMonthlyStep()
        {
            if (_world == null) return;

            var playerIndicators = EvaluateIndicators(PlayerKingdomId);

            // 1. Update player strategic intents
            for (int i = 0; i < ActiveIntents.Count; i++)
            {
                var intent = ActiveIntents[i];
                if (intent.Status != IntentStatus.Active) continue;

                if (Enum.TryParse<IndicatorMetricType>(intent.TargetMetricKey, out var metricType))
                {
                    float currentValue = playerIndicators.GetMetric(metricType);
                    intent.UpdateProgress(currentValue);
                }
            }

            // 2. Advance player strategic plans
            for (int p = 0; p < ActivePlans.Count; p++)
            {
                var plan = ActivePlans[p];
                if (plan.IsSuspended || plan.IsAbandoned || plan.IsCompleted) continue;

                // Updates step readiness and gets ready steps
                plan.GetNextReadySteps();
            }

            // 3. Step AI strategic actors
            AiEngine.StepMonthly(_world);
        }

        public void ClearAll()
        {
            ActiveIntents.Clear();
            ActivePlans.Clear();
            InstitutionalMemory.Clear();
            RulerMemory.Clear();
            AiEngine.Clear();
            Priorities = new NationalPriorityProfile();
            NextIntentId = 1;
            NextPlanId = 1;
            NextStepId = 1;
        }
    }
}
