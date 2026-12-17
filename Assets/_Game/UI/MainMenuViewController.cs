using System;
using Game.Gameplay.Campaign;
using Game.Gameplay.Saves;
using Game.Presentation.World;
using Game.Runtime;
using UnityEngine;

namespace Game.UI
{
    public enum MainMenuState : byte
    {
        Main = 0,
        ScenarioSelect = 1,
        CampaignSetup = 2,
        LoadGame = 3,
        Settings = 4,
        Credits = 5,
        Playing = 6
    }

    /// <summary>
    /// Production Main Menu controller.
    /// Orchestrates full campaign launch lifecycle:
    /// Boot -> Main Menu -> Continue / New Campaign / Scenarios / Load Game / Settings / Credits.
    /// Verifies actual save existence before enabling Continue.
    /// </summary>
    public sealed class MainMenuViewController : MonoBehaviour
    {
        private CivilizationPresentationRoot _presentation;
        private RuntimeSaveLoadManager _runtimeSaveManager;

        public MainMenuState CurrentState { get; private set; } = MainMenuState.Main;
        public bool IsVisible => CurrentState != MainMenuState.Playing;

        public bool CanContinue
        {
            get
            {
                if (_runtimeSaveManager != null)
                {
                    return _runtimeSaveManager.HasSaveSlot(SaveSlotType.Slot1);
                }
                var enhanced = _presentation?.Campaign?.SaveManager;
                if (enhanced != null)
                {
                    return enhanced.HasSlot(SaveSlotType.Autosave) ||
                           enhanced.HasSlot(SaveSlotType.Slot1);
                }
                return false;
            }
        }

        public event Action<MainMenuState> OnMenuStateChanged;
        public event Action OnCampaignStarted;
        public event Action OnGameExited;

        public void Initialize(CivilizationPresentationRoot presentation, RuntimeSaveLoadManager saveManager = null)
        {
            _presentation = presentation;
            _runtimeSaveManager = saveManager;
        }

        public void ResumeGame()
        {
            CurrentState = MainMenuState.Playing;
            OnMenuStateChanged?.Invoke(CurrentState);
        }

        public void ToggleMainMenu()
        {
            if (IsVisible) ResumeGame();
            else OpenMainMenu();
        }

        public void OpenMainMenu()
        {
            CurrentState = MainMenuState.Main;
            OnMenuStateChanged?.Invoke(CurrentState);
        }

        public void OpenScenarios()
        {
            CurrentState = MainMenuState.ScenarioSelect;
            OnMenuStateChanged?.Invoke(CurrentState);
        }

        public void OpenCampaignSetup()
        {
            CurrentState = MainMenuState.CampaignSetup;
            OnMenuStateChanged?.Invoke(CurrentState);
        }

        public void OpenLoadGame()
        {
            CurrentState = MainMenuState.LoadGame;
            OnMenuStateChanged?.Invoke(CurrentState);
        }

        public void OpenSettings()
        {
            CurrentState = MainMenuState.Settings;
            OnMenuStateChanged?.Invoke(CurrentState);
        }

        public void OpenCredits()
        {
            CurrentState = MainMenuState.Credits;
            OnMenuStateChanged?.Invoke(CurrentState);
        }

        public bool ContinueGame()
        {
            if (!CanContinue) return false;

            if (_runtimeSaveManager != null && _runtimeSaveManager.HasSaveSlot(SaveSlotType.Slot1))
            {
                bool loaded = _runtimeSaveManager.LoadGame(GameBootstrap.Instance, SaveSlotType.Slot1);
                if (loaded)
                {
                    CurrentState = MainMenuState.Playing;
                    OnMenuStateChanged?.Invoke(CurrentState);
                    OnCampaignStarted?.Invoke();
                    return true;
                }
            }

            var enhanced = _presentation?.Campaign?.SaveManager;
            if (enhanced != null)
            {
                SaveSlotType slot = enhanced.HasSlot(SaveSlotType.Autosave)
                    ? SaveSlotType.Autosave
                    : SaveSlotType.Slot1;

                bool loaded = enhanced.LoadCampaign(
                    slot,
                    out var restoredWorld,
                    out _);

                if (loaded && restoredWorld != null)
                {
                    _presentation.RestoreLoadedWorld(restoredWorld);
                    CurrentState = MainMenuState.Playing;
                    OnMenuStateChanged?.Invoke(CurrentState);
                    OnCampaignStarted?.Invoke();
                    return true;
                }
            }

            return false;
        }

        public void StartNewCampaign(string scenarioId = "BronzeAgeNile", CampaignDifficulty difficulty = CampaignDifficulty.HistoricalRealistic)
        {
            if (_presentation?.Campaign != null)
            {
                _presentation.Campaign.StartNewCampaign(
                    scenarioId,
                    difficulty,
                    _presentation.AuthoritativeWorld,
                    _presentation);
            }

            CurrentState = MainMenuState.Playing;
            OnMenuStateChanged?.Invoke(CurrentState);
            OnCampaignStarted?.Invoke();
        }

        public void ExitGame()
        {
            OnGameExited?.Invoke();
        }
    }
}
