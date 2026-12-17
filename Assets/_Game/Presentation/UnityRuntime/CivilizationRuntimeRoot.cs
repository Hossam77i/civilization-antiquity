using Game.Content;
using Game.Presentation.Audio;
using Game.Presentation.Commands;
using Game.Presentation.World;
using Game.Runtime;
using Game.Simulation.Campaign;
using Game.Simulation.Progression;
using Game.Simulation.World;
using Game.UI;
using UnityEngine;

namespace Game.Presentation.UnityRuntime
{
    /// <summary>
    /// Master MonoBehaviour entry point for the Unity civilization scene.
    /// Bootstraps SimulationWorld, CivilizationPresentationRoot, LivingWorldRuntimeBridge, and AudioRuntimeBridge.
    /// Strictly guarantees unidirectional flow: Simulation -> Presentation Read Models -> Unity Bridge.
    /// </summary>
    public sealed class CivilizationRuntimeRoot : MonoBehaviour
    {
        [SerializeField] private uint _playerKingdomId = 1;
        [SerializeField] private bool _autoInitialize = true;

        public SimulationWorld AuthoritativeWorld { get; private set; }
        public CivilizationPresentationRoot PresentationRoot { get; private set; }
        public LivingWorldRuntimeBridge LivingWorldBridge { get; private set; }
        public AudioRuntimeBridge AudioBridge { get; private set; }
        public RuntimeTimeController TimeController { get; private set; }
        public CivilizationUIManager UIManager { get; private set; }
        public WorldInteractionController InteractionController { get; private set; }
        public bool IsRunning => PresentationRoot != null && PresentationRoot.IsInitialized;

        private Transform _cameraRigTransform;
        private UnityEngine.Camera _cameraComponent;
        private bool _resetCameraOnNextWorldChange;

        public void Awake()
        {
            if (_autoInitialize)
            {
                InitializeNewGame();
            }
        }

        public void InitializeNewGame(SimulationWorld world = null, uint playerKingdomId = 1)
        {
            _playerKingdomId = playerKingdomId;

            // 1. Create or use simulation world
            world ??= BronzeAgeNileScenario.CreateDefault();
            AuthoritativeWorld = world;

            // Populate declarative historical content
            BronzeAgeNileContent.LoadIntoWorld(world);

            if (world.Campaign != null && !world.Campaign.HasActiveCampaign)
            {
                world.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            }

            // 2. Initialize Pure C# Presentation Root (pause inner presentation clock; RuntimeTimeController drives ticks)
            if (PresentationRoot != null)
            {
                PresentationRoot.OnWorldInitialized -= HandlePresentationWorldChanged;
            }
            PresentationRoot = new CivilizationPresentationRoot();
            PresentationRoot.Initialize(world, _playerKingdomId);
            PresentationRoot.Time.Pause();
            PresentationRoot.OnWorldInitialized += HandlePresentationWorldChanged;

            // 3. Initialize Unity Living World Runtime Bridge
            var bridgeGo = gameObject.transform.Find("LivingWorldBridge");
            GameObject bGo;
            if (bridgeGo == null)
            {
                bGo = new GameObject("LivingWorldBridge");
                bGo.transform.SetParent(transform, false);
            }
            else
            {
                bGo = bridgeGo.gameObject;
            }

            LivingWorldBridge = bGo.GetComponent<LivingWorldRuntimeBridge>() ?? bGo.AddComponent<LivingWorldRuntimeBridge>();
            LivingWorldBridge.Initialize(transform);

            // 4. Initialize Unity Audio Runtime Bridge
            var audioGo = gameObject.transform.Find("AudioBridge");
            GameObject aGo;
            if (audioGo == null)
            {
                aGo = new GameObject("AudioBridge");
                aGo.transform.SetParent(transform, false);
            }
            else
            {
                aGo = audioGo.gameObject;
            }

            AudioBridge = aGo.GetComponent<AudioRuntimeBridge>() ?? aGo.AddComponent<AudioRuntimeBridge>();
            AudioBridge.Initialize(transform);

            // 5. Initialize Runtime Time Controller
            TimeController = GetComponent<RuntimeTimeController>() ?? gameObject.AddComponent<RuntimeTimeController>();
            TimeController.Initialize(world, PresentationRoot);

            // 6. Initialize UI Manager
            UIManager = GetComponent<CivilizationUIManager>() ?? gameObject.AddComponent<CivilizationUIManager>();
            UIManager.Initialize(PresentationRoot, TimeController);
            UIManager.AudioBridge = AudioBridge;
            UIManager.MainMenu?.ResumeGame();

            // 7. Initialize World Interaction Controller
            InteractionController = GetComponent<WorldInteractionController>() ?? gameObject.AddComponent<WorldInteractionController>();
            InteractionController.Initialize(PresentationRoot);

            // 8. Locate Scene Camera and Perform Camera Forensics
            var camGo = gameObject.transform.Find("CameraRig")?.gameObject;
            if (camGo != null)
            {
                _cameraRigTransform = camGo.transform;
                _cameraComponent = camGo.GetComponent<UnityEngine.Camera>();
                if (_cameraComponent != null) camGo.tag = "MainCamera";
            }

            // Enable key gameplay layers on start (Agriculture & Environment)
            PresentationRoot.MapLayers.EnableLayer(Game.Presentation.Map.MapLayerType.Agriculture);
            PresentationRoot.MapLayers.EnableLayer(Game.Presentation.Map.MapLayerType.Environment);

            // Frame Nile theater: Focus between Thebes waterfront and Nile Valley at scenic 96m zoom
            PresentationRoot.Camera.FocusOnCapital(world, _playerKingdomId, 96f);
            PresentationRoot.Camera.Teleport(new Game.Presentation.Map.MapPoint2D(-12f, 2f), 96f);
            SyncCameraTransform();

            if (_cameraComponent != null)
            {
                _cameraComponent.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
                _cameraComponent.backgroundColor = new Color(0.66f, 0.82f, 0.94f, 1f);
                UnityEngine.Debug.Log($"[CameraForensics] Camera: {_cameraComponent.name} | Position: {_cameraRigTransform.position} | Rotation: {_cameraRigTransform.rotation.eulerAngles} | Projection: {(_cameraComponent.orthographic ? "Orthographic" : "Perspective")} | FOV: {_cameraComponent.fieldOfView} | NearClip: {_cameraComponent.nearClipPlane} | FarClip: {_cameraComponent.farClipPlane} | TargetFocus: ({PresentationRoot.Camera.Position.X}, 0, {PresentationRoot.Camera.Position.Y}) | ZoomDist: {PresentationRoot.Camera.ZoomDistance}m | WorldBounds: Min=(-400, 0, -300), Max=(800, 10, 1200), Center=(200, 5, 450)");
            }

            // 9. Initial synchronization
            LivingWorldBridge.Synchronize(PresentationRoot.LivingWorld, PresentationRoot.Camera, PresentationRoot.MapLayers, PresentationRoot.AuthoritativeWorld);
            AudioBridge.Synchronize(PresentationRoot.Audio, PresentationRoot.Camera);

            UnityEngine.Debug.Log($"[CivilizationRuntimeRoot] Initialized successfully. World Date: {world.Clock.CurrentDate.ToEraString()} | Polities: {world.Polities.Count} | Settlements: {world.Settlements.Count}");
        }

        public void Update()
        {
            if (!IsRunning) return;

            float dt = UnityEngine.Time.deltaTime;

            // Step deterministic simulation ticks via TimeController (wait while Language Gate is displayed)
            if (UIManager?.MobileUI == null || !UIManager.MobileUI.IsLanguageSelectionVisible)
            {
                TimeController?.UpdateFrame(dt);
            }

            // Step pure C# presentation root
            PresentationRoot.Update(dt);

            // Synchronize Unity Camera transform with pure C# camera controller
            SyncCameraTransform();

            // Synchronize Unity runtime presentation with descriptors
            LivingWorldBridge.Synchronize(PresentationRoot.LivingWorld, PresentationRoot.Camera, PresentationRoot.MapLayers, PresentationRoot.AuthoritativeWorld);

            // Synchronize Unity audio runtime bridge
            AudioBridge?.Synchronize(PresentationRoot.Audio, PresentationRoot.Camera);
        }

        private void SyncCameraTransform()
        {
            if (_cameraRigTransform == null || PresentationRoot?.Camera == null) return;
            var cam = PresentationRoot.Camera;
            Vector3 focalPoint = new Vector3(cam.Position.X, 0f, cam.Position.Y);
            Quaternion rot = Quaternion.Euler(cam.PitchDegrees, cam.YawDegrees, 0f);
            Vector3 camPos = focalPoint + rot * new Vector3(0f, 0f, -cam.ZoomDistance);
            _cameraRigTransform.position = camPos;
            _cameraRigTransform.rotation = rot;
        }

        public CommandResult IssuePlayerCommand(ISimulationCommand command)
        {
            return PresentationRoot?.IssuePlayerCommand(command) ?? 
                   CommandResult.Failed(command?.CommandId ?? 0, CommandStatus.InvalidTarget, "Runtime not initialized.");
        }

        public void StartCampaignMode(GamePlayMode mode, GameDifficultyMode difficulty, ulong seed = BronzeAgeNileScenario.DefaultSeed)
        {
            SimulationWorld newWorld = mode == GamePlayMode.GuidedChronicle
                ? BronzeAgeNileScenario.CreateGuidedChronicle(seed, difficulty)
                : BronzeAgeNileScenario.CreateDefault(seed);

            BronzeAgeNileContent.LoadIntoWorld(newWorld);
            if (newWorld.Progression != null)
            {
                if (mode == GamePlayMode.Sandbox)
                {
                    newWorld.Progression.Configure(GamePlayMode.Sandbox, difficulty, _playerKingdomId);
                }
                else if (_playerKingdomId > 0)
                {
                    newWorld.Progression.PlayerKingdomId = _playerKingdomId;
                }
            }
            if (newWorld.Campaign != null && !newWorld.Campaign.HasActiveCampaign)
            {
                newWorld.Campaign.StartCampaign(CampaignScenarioType.ScenarioA_BronzeAgeCollapse);
            }

            if (PresentationRoot == null)
            {
                InitializeNewGame(newWorld, _playerKingdomId);
                return;
            }

            PresentationRoot.SetPlayerKingdomId(_playerKingdomId);
            // Position camera and synchronize exactly once inside HandlePresentationWorldChanged (avoids double LivingWorld/Audio sync)
            _resetCameraOnNextWorldChange = true;
            PresentationRoot.RestoreLoadedWorld(newWorld);
            _resetCameraOnNextWorldChange = false;
        }

        public void OnDestroy()
        {
            if (PresentationRoot != null)
            {
                PresentationRoot.OnWorldInitialized -= HandlePresentationWorldChanged;
            }
            LivingWorldBridge?.Cleanup();
            AudioBridge?.Cleanup();
        }

        private void HandlePresentationWorldChanged()
        {
            if (PresentationRoot == null || PresentationRoot.AuthoritativeWorld == null) return;
            if (ReferenceEquals(AuthoritativeWorld, PresentationRoot.AuthoritativeWorld)) return;

            AuthoritativeWorld = PresentationRoot.AuthoritativeWorld;
            PresentationRoot.Time.Pause();
            TimeController?.RebindWorld(AuthoritativeWorld, PresentationRoot);

            if (_resetCameraOnNextWorldChange)
            {
                PresentationRoot.Camera.FocusOnCapital(AuthoritativeWorld, _playerKingdomId, 96f);
                PresentationRoot.Camera.Teleport(new Game.Presentation.Map.MapPoint2D(-12f, 2f), 96f);
                SyncCameraTransform();
            }

            LivingWorldBridge?.Cleanup();
            LivingWorldBridge?.Initialize(transform);
            LivingWorldBridge?.Synchronize(PresentationRoot.LivingWorld, PresentationRoot.Camera, PresentationRoot.MapLayers, AuthoritativeWorld);
            AudioBridge?.Synchronize(PresentationRoot.Audio, PresentationRoot.Camera);

            UIManager?.CloseAllFloatingModals();
            UIManager?.MobileUI?.HandleWorldRestored();
            UnityEngine.Debug.Log($"[CivilizationRuntimeRoot] Restored loaded world state at {AuthoritativeWorld.Clock.CurrentDate.ToEraString()}.");
        }
    }
}
