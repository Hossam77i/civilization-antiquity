using System;
using System.Collections.Generic;
using Game.Gameplay.Campaign;
using Game.Gameplay.Scenarios;
using Game.Presentation.World;
using UnityEngine;

namespace Game.UI
{
    public enum CampaignPlayMode : byte
    {
        Historical = 0,
        Sandbox = 1
    }

    /// <summary>
    /// Interactive controller for Campaign Setup.
    /// Lets the player select playable civilization, ruler profile, play mode,
    /// difficulty multiplier, and manage the authoritative PRNG world seed.
    /// </summary>
    public sealed class CampaignSetupViewController : MonoBehaviour
    {
        private CivilizationPresentationRoot _presentation;

        public bool IsVisible { get; set; } = false;

        public string SelectedScenarioId { get; private set; } = "BronzeAgeNile";
        public uint SelectedKingdomId { get; set; } = 1;
        public string RulerName { get; set; } = "Ramesses II";
        public CampaignPlayMode PlayMode { get; set; } = CampaignPlayMode.Historical;
        public CampaignDifficulty Difficulty { get; set; } = CampaignDifficulty.HistoricalRealistic;
        public ulong WorldSeed { get; set; } = 4242UL;

        public IReadOnlyList<uint> AvailableKingdomIds => new uint[] { 1, 2, 3 };

        public event Action OnSetupCompleted;

        public void Initialize(CivilizationPresentationRoot presentation)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
        }

        public void ConfigureScenario(string scenarioId)
        {
            SelectedScenarioId = scenarioId;
            var scenario = ScenarioRegistry.Instance.GetScenario(scenarioId);
            if (scenario != null)
            {
                SelectedKingdomId = scenario.PlayerKingdomId;
            }
        }

        public void RandomizeSeed()
        {
            WorldSeed = (ulong)System.Security.Cryptography.RandomNumberGenerator.GetInt32(1, int.MaxValue);
        }

        public bool LaunchCampaign()
        {
            if (_presentation == null) return false;

            _presentation.SetPlayerKingdomId(SelectedKingdomId);

            _presentation.Campaign.StartNewCampaign(
                SelectedScenarioId,
                Difficulty,
                _presentation.AuthoritativeWorld,
                _presentation);

            IsVisible = false;
            OnSetupCompleted?.Invoke();
            return true;
        }

        public void Show() => IsVisible = true;
        public void Hide() => IsVisible = false;
    }
}
