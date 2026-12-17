using System;
using Game.Presentation.Camera;
using Game.Presentation.Commands;
using Game.Presentation.Knowledge;
using Game.Presentation.Map;
using Game.Presentation.Notifications;
using Game.Presentation.Performance;
using Game.Presentation.Selection;
using Game.Presentation.Time;
using Game.Presentation.UI;
using Game.Simulation.World;

namespace Game.Presentation.World
{
    /// <summary>
    /// Master root coordinator for the World Presentation, Player Agency & Interactive Civilization Layer.
    /// Binds presentation models, camera, map layers, UI presenters, commands, and time controls.
    /// Strictly maintains the non-negotiable architectural invariant:
    /// SIMULATION -> Read Models -> PRESENTATION -> Commands -> SIMULATION.
    /// </summary>
    public sealed class CivilizationPresentationRoot
    {
        private SimulationWorld _world;
        public SimulationWorld AuthoritativeWorld => _world;

        public uint PlayerKingdomId { get; private set; } = 1;
        public bool IsInitialized => _world != null;

        // Subsystems
        public TimeController Time { get; } = new();
        public MapLayerManager MapLayers { get; } = new();
        public CivilizationCameraController Camera { get; } = new();
        public SelectionManager Selection { get; } = new();
        public CommandProcessor Commands { get; } = new();
        public NotificationManager Notifications { get; } = new();
        public FogOfKnowledgeManager Knowledge { get; } = new();
        public QualityTierManager Quality { get; } = new();
        public PresentationPerformanceMonitor Performance { get; } = new();
        public LivingWorldCoordinator LivingWorld { get; } = new();
        public Game.Presentation.Audio.AudioPresentationCoordinator Audio { get; } = new();
        public Game.Gameplay.Campaign.CampaignLifecycleCoordinator Campaign { get; } = new();
        public VisualQualityManager Visuals { get; } = new();
        public Game.Presentation.Audio.AdaptiveMusicController Music { get; } = new();

        // UI Presenters
        public PlayerKingdomDashboardPresenter Dashboard { get; } = new();
        public SettlementInspectorPresenter SettlementInspector { get; } = new();
        public CausalExplanationPresenter CausalExplainer { get; } = new();
        public ChronicleBrowserPresenter ChronicleBrowser { get; } = new();
        public PlayerGovernancePresenter Governance { get; } = new();
        public SituationCenterPresenter Situations { get; } = new();
        public DecisionPreviewPresenter DecisionPreview { get; } = new();
        public StrategicCouncilPresenter Council { get; } = new();
        public WorldAffairsPresenter WorldAffairs { get; } = new();
        public EconomicDashboardPresenter EconomyDashboard { get; } = new();
        public SocietyDashboardPresenter SocietyDashboard { get; } = new();
        public Game.Presentation.Institutions.InstitutionDashboardPresenter InstitutionDashboard { get; } = new();
        public Game.Presentation.Institutions.JusticeDashboardPresenter JusticeDashboard { get; } = new();

        public event Action OnWorldInitialized;

        public void SetPlayerKingdomId(uint id)
        {
            PlayerKingdomId = id;
            Knowledge.PlayerKingdomId = id;
            Dashboard.PlayerKingdomId = id;
            Governance.PlayerKingdomId = id;
            Situations.PlayerKingdomId = id;
            Council.PlayerKingdomId = id;
            EconomyDashboard.PlayerKingdomId = id;
        }

        public void Initialize(SimulationWorld world, uint playerKingdomId = 1)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            PlayerKingdomId = playerKingdomId;
            Knowledge.PlayerKingdomId = playerKingdomId;
            Dashboard.PlayerKingdomId = playerKingdomId;
            Governance.PlayerKingdomId = playerKingdomId;
            Situations.PlayerKingdomId = playerKingdomId;
            Council.PlayerKingdomId = playerKingdomId;
            EconomyDashboard.PlayerKingdomId = playerKingdomId;

            // Wire selection events
            Selection.OnSelectionChanged += HandleSelectionChanged;

            // Wire time events
            Time.OnDayStepped += HandleDayStepped;

            // Initialize camera to capital
            var polity = world.GetPolity(playerKingdomId);
            if (polity != null)
            {
                Camera.FocusOnSettlement(polity.CapitalSettlementId, desiredZoom: 200f);
            }

            // Initialize living visual world
            LivingWorld.Initialize(_world, Camera);

            // Initialize audio presentation coordinator
            Audio.Initialize(_world, playerKingdomId);

            // Initialize campaign lifecycle & objectives
            Campaign.StartNewCampaign("BronzeAgeNile", Game.Gameplay.Campaign.CampaignDifficulty.HistoricalRealistic, _world, this);

            Campaign.OnObjectiveCompleted += obj =>
            {
                Notifications.PushNotification(
                    Game.Presentation.Notifications.NotificationSeverity.Important,
                    $"Objective Completed: {obj.Title}",
                    obj.Description,
                    _world?.Clock?.CurrentDate ?? new Game.Time.HistoricalDate(-1250, 1, 1),
                    0);
            };

            Campaign.OnCampaignConcluded += state =>
            {
                var severity = state.Status == Game.Gameplay.Campaign.CampaignLifecycleStatus.Victory 
                    ? Game.Presentation.Notifications.NotificationSeverity.Critical 
                    : Game.Presentation.Notifications.NotificationSeverity.Important;

                Notifications.PushNotification(
                    severity,
                    state.Status == Game.Gameplay.Campaign.CampaignLifecycleStatus.Victory ? "Campaign Victory!" : "Campaign Defeat",
                    state.CausalOutcomeExplanation,
                    _world?.Clock?.CurrentDate ?? new Game.Time.HistoricalDate(-1250, 1, 1),
                    0);
            };

            // Initial refresh of presenters
            RefreshAllViews();

            OnWorldInitialized?.Invoke();
        }

        /// <summary>
        /// Restores a loaded world state into the active presentation runtime.
        /// Re-initializes living world actors, campaign state, and audio soundscape cleanly.
        /// </summary>
        public void RestoreLoadedWorld(SimulationWorld newWorld)
        {
            Game.Gameplay.Saves.EnhancedSaveLoadManager.TryGetLoadedMetadata(newWorld, out var loadedMetadata);
            RestoreLoadedWorld(newWorld, loadedMetadata);
        }

        public void RestoreLoadedWorld(SimulationWorld newWorld, Game.Gameplay.Saves.EnhancedSaveMetadata loadedMetadata)
        {
            _world = newWorld ?? throw new ArgumentNullException(nameof(newWorld));

            uint resolvedKingdomId = ResolvePlayerKingdomId(_world, loadedMetadata);
            SetPlayerKingdomId(resolvedKingdomId);

            if (Campaign?.CampaignState != null)
            {
                RestoreCampaignState(Campaign.CampaignState, _world, loadedMetadata, resolvedKingdomId);
            }

            LivingWorld.Initialize(_world, Camera);
            Audio.Initialize(_world, PlayerKingdomId);
            RefreshAllViews();
            OnWorldInitialized?.Invoke();
        }

        private uint ResolvePlayerKingdomId(SimulationWorld world, Game.Gameplay.Saves.EnhancedSaveMetadata loadedMetadata)
        {
            if (loadedMetadata != null && loadedMetadata.PlayerKingdomId > 0)
                return loadedMetadata.PlayerKingdomId;
            if (world.Progression != null && world.Progression.PlayerKingdomId > 0 && world.GetPolity(world.Progression.PlayerKingdomId) != null)
                return world.Progression.PlayerKingdomId;
            if (world.Strategy != null && world.Strategy.PlayerKingdomId > 0 && world.GetPolity(world.Strategy.PlayerKingdomId) != null)
                return world.Strategy.PlayerKingdomId;
            if (world.Polities != null && world.Polities.Count > 0 && world.Polities[0].KingdomId > 0)
                return world.Polities[0].KingdomId;
            return PlayerKingdomId > 0 ? PlayerKingdomId : 1u;
        }

        private void RestoreCampaignState(
            Game.Gameplay.Campaign.PlayerCampaignState camp,
            SimulationWorld world,
            Game.Gameplay.Saves.EnhancedSaveMetadata loadedMetadata,
            uint resolvedKingdomId)
        {
            if (loadedMetadata != null)
            {
                if (!string.IsNullOrEmpty(loadedMetadata.ScenarioId) &&
                    !string.Equals(camp.ScenarioId, loadedMetadata.ScenarioId, StringComparison.OrdinalIgnoreCase) &&
                    Campaign.Scenarios.TryGetScenario(loadedMetadata.ScenarioId, out var scenario))
                {
                    camp.InitializeFromScenario(scenario, loadedMetadata.Difficulty);
                }

                if (!string.IsNullOrEmpty(loadedMetadata.CampaignId))
                    camp.CampaignId = loadedMetadata.CampaignId;
                if (!string.IsNullOrEmpty(loadedMetadata.ScenarioId))
                    camp.ScenarioId = loadedMetadata.ScenarioId;
                if (!string.IsNullOrEmpty(loadedMetadata.ScenarioName))
                    camp.ScenarioTitle = loadedMetadata.ScenarioName;
                if (!string.IsNullOrEmpty(loadedMetadata.PlayerPolity))
                    camp.PlayerPolityName = loadedMetadata.PlayerPolity;

                camp.PlayerKingdomId = resolvedKingdomId;
                camp.Status = loadedMetadata.CampaignStatus;
                camp.Victory = loadedMetadata.VictoryStatus;
                camp.Defeat = loadedMetadata.DefeatStatus;
                camp.Difficulty = loadedMetadata.Difficulty;
                camp.ElapsedDays = loadedMetadata.ElapsedDays > 0 || loadedMetadata.PlayTimeSeconds <= 0.0
                    ? loadedMetadata.ElapsedDays
                    : (int)Math.Round(loadedMetadata.PlayTimeSeconds / 0.5);
                camp.CurrentDate = world.Clock?.CurrentDate ?? loadedMetadata.InGameDate;
            }
            else
            {
                camp.PlayerKingdomId = resolvedKingdomId;
                if (world.Clock != null)
                    camp.CurrentDate = world.Clock.CurrentDate;
            }
        }

        public void Update(float deltaRealSeconds)
        {
            if (!IsInitialized) return;

            // 1. Monitor performance
            Performance.RecordFrame(deltaRealSeconds);

            // 2. Step camera dampening
            Camera.Update(deltaRealSeconds);

            // 3. Step real-time simulation accumulation
            Time.Update(_world, deltaRealSeconds);

            // 4. Update living visual world continuous animations
            LivingWorld.UpdateContinuous(Camera, deltaRealSeconds);

            // 5. Update audio presentation state
            Audio.Update(_world, Camera, deltaRealSeconds);
        }

        public CommandResult IssuePlayerCommand(ISimulationCommand command)
        {
            if (!IsInitialized)
            {
                return CommandResult.Failed(command?.CommandId ?? 0, CommandStatus.InvalidTarget, "World not initialized.");
            }

            var result = Commands.ExecuteCommand(_world, command);
            if (result.IsSuccess)
            {
                // Refresh affected views
                RefreshAllViews();
            }

            return result;
        }

        public void RefreshAllViews()
        {
            if (!IsInitialized) return;

            Dashboard.Refresh(_world);
            Governance.Refresh(_world);
            Situations.Refresh(_world);
            Council.Refresh(_world);
            WorldAffairs.Refresh(_world);
            EconomyDashboard.Refresh(_world);
            SocietyDashboard.Refresh(_world, PlayerKingdomId);
            InstitutionDashboard.Refresh(_world, PlayerKingdomId);
            JusticeDashboard.Refresh(_world, PlayerKingdomId);
            if (Selection.HasSelection && Selection.SelectedType == SelectionEntityType.Settlement)
            {
                SettlementInspector.Refresh(_world);
            }
            ChronicleBrowser.Refresh(_world);
            LivingWorld.RefreshAll(_world, Camera, 0f);
            Audio.RefreshFromSimulation(_world);
        }

        private void HandleSelectionChanged(SelectionEntityType type, uint id)
        {
            if (type == SelectionEntityType.Settlement)
            {
                SettlementInspector.Inspect(_world, id);
                EconomyDashboard.SelectSettlement(_world, id);
                Camera.FocusOnSettlement(id, desiredZoom: 40f);
            }
            else
            {
                SettlementInspector.Close();
            }
        }

        private void HandleDayStepped(Game.Time.HistoricalDate newDate)
        {
            // Daily presentation sync
            Dashboard.Refresh(_world);
            Governance.Refresh(_world);
            Situations.Refresh(_world);
            Council.Refresh(_world);
            WorldAffairs.Refresh(_world);
            EconomyDashboard.Refresh(_world);
            SocietyDashboard.Refresh(_world, PlayerKingdomId);
            InstitutionDashboard.Refresh(_world, PlayerKingdomId);
            JusticeDashboard.Refresh(_world, PlayerKingdomId);
            if (SettlementInspector.SelectedSettlementId > 0)
            {
                SettlementInspector.Refresh(_world);
            }
            LivingWorld.RefreshAll(_world, Camera, 0f);
            Audio.OnDayStepped(_world, newDate);
            Campaign.OnDayStepped(_world, this, newDate);
        }
    }
}
