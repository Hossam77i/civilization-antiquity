using System;
using System.Collections.Generic;
using Game.Gameplay.Campaign;
using Game.Gameplay.Decisions;
using Game.Gameplay.Objectives;
using Game.Gameplay.Saves;
using Game.Gameplay.Scenarios;
using Game.Gameplay.Tutorial;
using Game.Presentation.World;
using Game.Runtime;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Interactive controller for the player's active campaign objective tracker.
    /// Exposes primary and secondary goals and current causal progress.
    /// </summary>
    public sealed class ObjectiveTrackerViewController : MonoBehaviour
    {
        private CivilizationPresentationRoot _presentation;
        public bool IsVisible { get; set; } = true;

        public IReadOnlyList<CampaignObjective> Objectives => 
            _presentation?.Campaign?.CampaignState?.Objectives ?? (IReadOnlyList<CampaignObjective>)Array.Empty<CampaignObjective>();

        public event Action OnObjectivesChanged;

        public void Initialize(CivilizationPresentationRoot presentation)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            _presentation.Campaign.OnObjectiveCompleted += _ => Refresh();
        }

        public void Refresh()
        {
            OnObjectivesChanged?.Invoke();
        }
    }

    /// <summary>
    /// Interactive controller for pending ruler decisions and crisis choices.
    /// Dispatches chosen decisions through validated simulation commands.
    /// </summary>
    public sealed class DecisionQueueViewController : MonoBehaviour
    {
        private CivilizationPresentationRoot _presentation;
        public bool IsVisible { get; set; } = false;
        public string LastDecisionResult { get; private set; } = "";

        public PendingDecision CurrentDecision
        {
            get
            {
                var q = _presentation?.Campaign?.Decisions?.PendingDecisions;
                if (q == null) return null;
                for (int i = 0; i < q.Count; i++)
                {
                    if (!q[i].IsResolved) return q[i];
                }
                return null;
            }
        }

        public event Action<PendingDecision> OnDecisionOpened;
        public event Action<PendingDecision, int> OnDecisionSubmitted;
        public event Action OnPanelUpdated;

        public void Initialize(CivilizationPresentationRoot presentation)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            _presentation.Campaign.Decisions.OnDecisionEnqueued += dec =>
            {
                IsVisible = true;
                OnDecisionOpened?.Invoke(dec);
                OnPanelUpdated?.Invoke();
            };
        }

        public bool SelectChoice(int choiceIndex)
        {
            var dec = CurrentDecision;
            if (dec == null || _presentation == null)
            {
                LastDecisionResult = "No active decision.";
                OnPanelUpdated?.Invoke();
                return false;
            }

            bool success = _presentation.Campaign.Decisions.ResolveDecision(
                dec.DecisionId,
                choiceIndex,
                _presentation.AuthoritativeWorld,
                _presentation.Commands,
                out var cmdResult);

            if (success)
            {
                LastDecisionResult = cmdResult != null && !string.IsNullOrWhiteSpace(cmdResult.Message)
                    ? cmdResult.Message
                    : $"Decision '{dec.Title}' resolved.";
                OnDecisionSubmitted?.Invoke(dec, choiceIndex);
                if (CurrentDecision == null)
                {
                    IsVisible = false;
                }
            }
            else
            {
                LastDecisionResult = cmdResult != null && !string.IsNullOrWhiteSpace(cmdResult.Message)
                    ? cmdResult.Message
                    : "Decision could not be resolved.";
            }

            OnPanelUpdated?.Invoke();
            return success;
        }
    }

    /// <summary>
    /// Interactive presentation controller for the Campaign Conclusion (Victory / Defeat) screen.
    /// Renders causal post-mortems and civilizational summary dimensions.
    /// </summary>
    public sealed class CampaignEndViewController : MonoBehaviour
    {
        private CivilizationPresentationRoot _presentation;
        public bool IsVisible { get; private set; } = false;

        public CampaignLifecycleStatus OutcomeStatus => _presentation?.Campaign?.CampaignState?.Status ?? CampaignLifecycleStatus.Active;
        public string OutcomeTitle => OutcomeStatus == CampaignLifecycleStatus.Victory ? "TRIUMPH OF THE CIVILIZATION" : "FALL OF THE REALM";
        public string CausalExplanation => _presentation?.Campaign?.CampaignState?.CausalOutcomeExplanation ?? string.Empty;
        public IReadOnlyDictionary<CampaignScoreDimension, float> Scores => 
            _presentation?.Campaign?.CampaignState?.MultidimensionalScore ?? new Dictionary<CampaignScoreDimension, float>();

        public event Action<PlayerCampaignState> OnCampaignConcludedShown;

        public void Initialize(CivilizationPresentationRoot presentation)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            _presentation.Campaign.OnCampaignConcluded += state =>
            {
                IsVisible = true;
                OnCampaignConcludedShown?.Invoke(state);
            };
        }

        public void Close()
        {
            IsVisible = false;
        }
    }

    /// <summary>
    /// Interactive controller for the Scenario Selection and Historical Briefing screen.
    /// Lets the player select scenarios, review starting pressures/objectives, and launch campaign.
    /// </summary>
    public sealed class ScenarioSelectionViewController : MonoBehaviour
    {
        private CivilizationPresentationRoot _presentation;
        public bool IsVisible { get; set; } = false;

        public ScenarioRegistry Scenarios => _presentation?.Campaign?.Scenarios ?? ScenarioRegistry.Instance;
        public ScenarioDefinition SelectedScenario { get; private set; }
        public CampaignDifficulty SelectedDifficulty { get; set; } = CampaignDifficulty.HistoricalRealistic;

        public event Action<ScenarioDefinition> OnScenarioSelected;
        public event Action<PlayerCampaignState> OnCampaignLaunched;

        public void Initialize(CivilizationPresentationRoot presentation)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            SelectScenario("BronzeAgeNile");
        }

        public void SelectScenario(string scenarioId)
        {
            SelectedScenario = Scenarios.GetScenario(scenarioId);
            LastScenarioResult = SelectedScenario != null
                ? $"Selected scenario: {SelectedScenario.Title}."
                : $"Scenario not found: {scenarioId}.";
            OnPanelUpdated?.Invoke();
            OnScenarioSelected?.Invoke(SelectedScenario);
        }

        public string LastScenarioResult { get; private set; } = "";

        public event Action OnPanelUpdated;

        public bool StartCampaign()
        {
            if (SelectedScenario == null || _presentation == null)
            {
                LastScenarioResult = "Scenario or presentation not ready.";
                OnPanelUpdated?.Invoke();
                return false;
            }

            _presentation.Campaign.StartNewCampaign(
                SelectedScenario.ScenarioId,
                SelectedDifficulty,
                _presentation.AuthoritativeWorld,
                _presentation);

            _presentation.Campaign.TriggerInaugurationDecision(
                _presentation.AuthoritativeWorld,
                _presentation.Campaign.CampaignState.PlayerKingdomId);

            LastScenarioResult = $"Campaign launched: {SelectedScenario.Title}.";
            IsVisible = false;
            OnPanelUpdated?.Invoke();
            OnCampaignLaunched?.Invoke(_presentation.Campaign.CampaignState);
            return true;
        }

        public void Show() => IsVisible = true;
        public void Hide() => IsVisible = false;
    }

    /// <summary>
    /// Interactive controller for the 20-step contextual tutorial and player onboarding.
    /// Renders non-intrusive HUD notifications without pausing the simulation.
    /// </summary>
    public sealed class TutorialViewController : MonoBehaviour
    {
        private CivilizationPresentationRoot _presentation;
        public bool IsVisible { get; set; } = true;
        public string LastTutorialResult { get; private set; } = "";

        public TutorialProgressionSystem Tutorial => _presentation?.Campaign?.Tutorial;
        public TutorialStep CurrentStep => Tutorial?.CurrentStep;
        public bool IsTutorialActive => Tutorial != null && Tutorial.IsTutorialActive && !Tutorial.IsCompleted;
        public int CompletedStepsCount => Tutorial?.CompletedStepsCount ?? 0;
        public int TotalStepsCount => Tutorial?.TotalStepsCount ?? 20;

        public event Action<TutorialStep> OnStepUpdated;
        public event Action OnPanelUpdated;

        public void Initialize(CivilizationPresentationRoot presentation)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            if (Tutorial != null)
            {
                Tutorial.OnStepCompleted += _ => Refresh();
            }
        }

        public void Refresh()
        {
            LastTutorialResult = IsTutorialActive
                ? $"Step {CompletedStepsCount + 1}/{TotalStepsCount}: {CurrentStep?.Title ?? "In progress"}"
                : "Tutorial inactive.";
            OnStepUpdated?.Invoke(CurrentStep);
            OnPanelUpdated?.Invoke();
        }

        public void ToggleTutorial(bool active)
        {
            if (Tutorial != null)
            {
                Tutorial.IsTutorialActive = active;
                LastTutorialResult = active ? "Tutorial enabled." : "Tutorial disabled.";
                Refresh();
            }
        }

        public void CompleteCurrentStep()
        {
            if (Tutorial == null)
            {
                LastTutorialResult = "Tutorial not initialized.";
                OnPanelUpdated?.Invoke();
                return;
            }

            Tutorial.CompleteCurrentStep();
            LastTutorialResult = "Tutorial step completed.";
            Refresh();
        }
    }

    /// <summary>
    /// Interactive controller for Multi-Slot Save and Load operations.
    /// Exposes save metadata, slot integrity, and user actions.
    /// </summary>
    public sealed class SaveLoadViewController : MonoBehaviour
    {
        private CivilizationPresentationRoot _presentation;
        public bool IsVisible { get; set; } = false;
        public string LastSaveLoadResult { get; private set; } = "";

        public EnhancedSaveLoadManager SaveManager => _presentation?.Campaign?.SaveManager;

        public event Action<SaveSlotType, bool> OnSaveFinished;
        public event Action<SaveSlotType, bool> OnLoadFinished;
        public event Action OnPanelUpdated;

        public void Initialize(CivilizationPresentationRoot presentation)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
        }

        public EnhancedSaveMetadata GetSlotMetadata(SaveSlotType slot)
        {
            return SaveManager?.GetMetadata(slot);
        }

        public bool SaveToSlot(SaveSlotType slot)
        {
            if (_presentation == null || SaveManager == null)
            {
                LastSaveLoadResult = "Save failed: presentation not initialized.";
                OnPanelUpdated?.Invoke();
                return false;
            }

            bool success = SaveManager.SaveCampaign(
                _presentation.AuthoritativeWorld,
                _presentation,
                _presentation.Campaign.CampaignState,
                slot);

            LastSaveLoadResult = success ? $"Saved to {slot}." : $"Save to {slot} failed.";
            OnSaveFinished?.Invoke(slot, success);
            OnPanelUpdated?.Invoke();
            return success;
        }

        public bool LoadFromSlot(SaveSlotType slot)
        {
            if (_presentation == null || SaveManager == null)
            {
                LastSaveLoadResult = "Load failed: presentation not initialized.";
                OnPanelUpdated?.Invoke();
                return false;
            }

            bool success = SaveManager.LoadCampaign(slot, out var restoredWorld, out var meta);
            if (success && restoredWorld != null)
            {
                // Link restored world to presentation
                _presentation.RestoreLoadedWorld(restoredWorld);
                LastSaveLoadResult = $"Loaded from {slot}.";
                OnLoadFinished?.Invoke(slot, true);
                OnPanelUpdated?.Invoke();
                IsVisible = false;
                return true;
            }

            LastSaveLoadResult = $"Load from {slot} failed.";
            OnLoadFinished?.Invoke(slot, false);
            OnPanelUpdated?.Invoke();
            return false;
        }

        public void Show() => IsVisible = true;
        public void Hide() => IsVisible = false;
    }
}
