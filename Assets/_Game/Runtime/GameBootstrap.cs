using System;
using Game.Presentation.World;
using Game.Simulation.Campaign;
using Game.Simulation.World;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Master Runtime Bootstrap and lifecycle coordinator for the Civilization Simulation.
    /// Orchestrates the authoritative initialization sequence:
    /// GameBootstrap -> SimulationWorld -> Campaign -> Scenario -> Runtime Bridge -> Presentation -> Input.
    /// Invariant: Exactly ONE active simulation instance exists at any time.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private static GameBootstrap _instance;
        public static GameBootstrap Instance => _instance;

        [SerializeField] private uint _playerKingdomId = 1;
        [SerializeField] private bool _autoInitializeOnAwake = true;
        [SerializeField] private bool _enableDevelopmentDiagnostics = true;

        // Authoritative Simulation & Presentation instances
        public SimulationWorld ActiveWorld { get; private set; }
        public CivilizationPresentationRoot PresentationRoot { get; private set; }
        public RuntimeTimeController TimeController { get; private set; }
        public RuntimeDiagnosticsController Diagnostics { get; private set; }

        public bool IsInitialized { get; private set; }
        public event Action OnBootstrapComplete;

        public void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            if (_autoInitializeOnAwake)
            {
                InitializeGame();
            }
        }

        /// <summary>
        /// Executes the master lifecycle bootstrap sequence.
        /// </summary>
        public void InitializeGame(SimulationWorld existingWorld = null, uint playerKingdomId = 1)
        {
            if (IsInitialized)
            {
                CleanupCurrentGame();
            }

            _playerKingdomId = playerKingdomId;

            // 1. SimulationWorld creation (Bronze Age Nile scenario by default)
            ActiveWorld = existingWorld ?? BronzeAgeNileScenario.CreateDefault();

            // Populate declarative historical content (15 technologies, 5 workshops, deposits)
            Game.Content.BronzeAgeNileContent.LoadIntoWorld(ActiveWorld);

            // 2. Campaign & Scenario initialization
            if (ActiveWorld.Campaign != null && !ActiveWorld.Campaign.HasActiveCampaign)
            {
                ActiveWorld.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            }

            // 3. Runtime Bridge & Presentation Root
            PresentationRoot = new CivilizationPresentationRoot();
            PresentationRoot.Initialize(ActiveWorld, _playerKingdomId);
            PresentationRoot.Time.Pause();

            // 4. Runtime Time Controller
            TimeController = GetComponent<RuntimeTimeController>() ?? gameObject.AddComponent<RuntimeTimeController>();
            TimeController.Initialize(ActiveWorld, PresentationRoot);

            // 5. Diagnostics
            if (_enableDevelopmentDiagnostics)
            {
                Diagnostics = GetComponent<RuntimeDiagnosticsController>() ?? gameObject.AddComponent<RuntimeDiagnosticsController>();
                Diagnostics.Initialize(this);
            }

            IsInitialized = true;
            OnBootstrapComplete?.Invoke();
        }

        public void StepFrame(float deltaRealSeconds)
        {
            if (!IsInitialized) return;

            // TimeController steps simulation ticks and synchronizes presentation
            TimeController.UpdateFrame(deltaRealSeconds);

            // Presentation root updates camera, continuous animations, read models
            PresentationRoot.Update(deltaRealSeconds);

            // Record diagnostics
            Diagnostics?.RecordFrame(deltaRealSeconds);
        }

        public void Update()
        {
            StepFrame(UnityEngine.Time.deltaTime);
        }

        public void CleanupCurrentGame()
        {
            TimeController?.Pause();
            IsInitialized = false;
            PresentationRoot = null;
            ActiveWorld = null;
        }

        public void OnDestroy()
        {
            if (_instance == this)
            {
                CleanupCurrentGame();
                _instance = null;
            }
        }
    }
}
