using System;
using System.Collections.Generic;
using Game.Time;
using Game.Simulation.World;

namespace Game.Simulation.Governance
{
    /// <summary>
    /// Master simulation governance engine for player statecraft and civilization interaction.
    /// Manages the sovereign ruler profile, royal advisor roster, delegated portfolios,
    /// active executing edicts, and emergent situations discovered from simulation state.
    /// Strictly maintains pure C# simulation decoupling with 0 UnityEngine dependencies.
    /// </summary>
    public sealed class PlayerGovernanceSystem
    {
        public uint PlayerKingdomId { get; set; } = 1;
        public RulerGovernanceProfile Ruler { get; } = new();

        private readonly List<GovernanceOfficial> _officials = new(16);
        private readonly List<ActiveEdict> _activeEdicts = new(32);
        private readonly List<EmergentSituation> _activeSituations = new(16);
        private uint _nextOfficialId = 1;
        private uint _nextEdictId = 1;
        private uint _nextSituationId = 1;

        public IReadOnlyList<GovernanceOfficial> Officials => _officials;
        public IReadOnlyList<ActiveEdict> ActiveEdicts => _activeEdicts;
        public IReadOnlyList<EmergentSituation> ActiveSituations => _activeSituations;

        public event Action<ActiveEdict> OnEdictCompleted;
        public event Action<EmergentSituation> OnSituationSurfaced;

        public PlayerGovernanceSystem(uint playerKingdomId = 1)
        {
            PlayerKingdomId = playerKingdomId;
            Ruler.KingdomId = playerKingdomId;
            InitializeDefaultHistoricalCourt();
        }

        private void InitializeDefaultHistoricalCourt()
        {
            // Historical Egyptian Court of the New Kingdom / 18th Dynasty
            _officials.Add(new GovernanceOfficial(
                _nextOfficialId++,
                "Ramose",
                "Grand Vizier of Upper Egypt",
                GovernancePortfolioType.None,
                competence: 0.85f,
                loyalty: 0.90f,
                integrity: 0.88f,
                AdvisorPersonalityTrait.HonestAdministrator,
                factionId: 1,
                experienceYears: 22
            ));

            _officials.Add(new GovernanceOfficial(
                _nextOfficialId++,
                "Maya",
                "Overseer of the Royal Treasury",
                GovernancePortfolioType.TreasuryAndTaxation,
                competence: 0.82f,
                loyalty: 0.85f,
                integrity: 0.80f,
                AdvisorPersonalityTrait.PragmaticTechnocrat,
                factionId: 1,
                experienceYears: 18
            ));

            _officials.Add(new GovernanceOfficial(
                _nextOfficialId++,
                "Meryre",
                "High Priest of Amun-Ra",
                GovernancePortfolioType.ReligiousSanctuariesAndTemples,
                competence: 0.78f,
                loyalty: 0.70f,
                integrity: 0.65f,
                AdvisorPersonalityTrait.ConservativeTraditionalist,
                factionId: 2,
                experienceYears: 25
            ));

            _officials.Add(new GovernanceOfficial(
                _nextOfficialId++,
                "Horemheb",
                "Generalissimo of the Chariotry & Infantry",
                GovernancePortfolioType.MilitaryAndDefense,
                competence: 0.92f,
                loyalty: 0.88f,
                integrity: 0.85f,
                AdvisorPersonalityTrait.MilitantHawk,
                factionId: 3,
                experienceYears: 16
            ));

            _officials.Add(new GovernanceOfficial(
                _nextOfficialId++,
                "Amenhotep, son of Hapu",
                "Chief Royal Architect & Overseer of Works",
                GovernancePortfolioType.MonumentalArchitecture,
                competence: 0.95f,
                loyalty: 0.95f,
                integrity: 0.92f,
                AdvisorPersonalityTrait.PragmaticTechnocrat,
                factionId: 1,
                experienceYears: 30
            ));

            _officials.Add(new GovernanceOfficial(
                _nextOfficialId++,
                "Pentu",
                "Chief Physician of the Royal Court",
                GovernancePortfolioType.PublicHealthAndSanitation,
                competence: 0.80f,
                loyalty: 0.82f,
                integrity: 0.90f,
                AdvisorPersonalityTrait.HonestAdministrator,
                factionId: 1,
                experienceYears: 14
            ));
        }

        public GovernanceOfficial GetOfficialByPortfolio(GovernancePortfolioType portfolio)
        {
            for (int i = 0; i < _officials.Count; i++)
            {
                if (_officials[i].AssignedPortfolio == portfolio) return _officials[i];
            }
            return null;
        }

        public void AssignPortfolio(uint officialId, GovernancePortfolioType portfolio)
        {
            // Clear existing holder of this portfolio if any
            if (portfolio != GovernancePortfolioType.None)
            {
                for (int i = 0; i < _officials.Count; i++)
                {
                    if (_officials[i].AssignedPortfolio == portfolio)
                        _officials[i].AssignedPortfolio = GovernancePortfolioType.None;
                }
            }

            for (int i = 0; i < _officials.Count; i++)
            {
                if (_officials[i].OfficialId == officialId)
                {
                    _officials[i].AssignedPortfolio = portfolio;
                    break;
                }
            }
        }

        public void AppointOfficial(GovernanceOfficial official)
        {
            if (official == null) return;
            _officials.Add(official);
        }

        public bool DismissOfficial(uint officialId)
        {
            for (int i = 0; i < _officials.Count; i++)
            {
                if (_officials[i].OfficialId == officialId)
                {
                    _officials[i].AssignedPortfolio = GovernancePortfolioType.None;
                    _officials.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public ActiveEdict RegisterEdict(
            uint commandId,
            string actionName,
            uint targetEntityId,
            float parameterValue,
            HistoricalDate issuedDate,
            int requiredDays,
            float implementationQuality = 1.0f)
        {
            var edict = new ActiveEdict(
                _nextEdictId++,
                commandId,
                actionName,
                targetEntityId,
                parameterValue,
                issuedDate,
                requiredDays,
                implementationQuality
            );

            _activeEdicts.Add(edict);
            return edict;
        }

        public void StepDaily(SimulationWorld world, HistoricalDate date)
        {
            // Step executing edicts
            for (int i = _activeEdicts.Count - 1; i >= 0; i--)
            {
                var edict = _activeEdicts[i];
                edict.StepDaily();

                if (edict.IsFinished)
                {
                    OnEdictCompleted?.Invoke(edict);
                    // Keep finished edicts in history buffer or remove after logging
                    if (edict.ElapsedDays > edict.RequiredDays + 14)
                    {
                        _activeEdicts.RemoveAt(i);
                    }
                }
            }
        }

        public void StepMonthly(SimulationWorld world, HistoricalDate date)
        {
            int prevCount = _activeSituations.Count;
            SituationScanner.ScanWorld(world, PlayerKingdomId, _activeSituations, ref _nextSituationId);

            if (_activeSituations.Count > prevCount)
            {
                for (int i = prevCount; i < _activeSituations.Count; i++)
                {
                    OnSituationSurfaced?.Invoke(_activeSituations[i]);
                }
            }
        }

        public bool ResolveSituation(uint situationId)
        {
            for (int i = 0; i < _activeSituations.Count; i++)
            {
                if (_activeSituations[i].SituationId == situationId)
                {
                    _activeSituations[i].IsResolved = true;
                    return true;
                }
            }
            return false;
        }

        #region Save / Load Restoration

        public uint NextOfficialId { get => _nextOfficialId; set => _nextOfficialId = value; }
        public uint NextEdictId { get => _nextEdictId; set => _nextEdictId = value; }
        public uint NextSituationId { get => _nextSituationId; set => _nextSituationId = value; }

        public void ClearAll()
        {
            _officials.Clear();
            _activeEdicts.Clear();
            _activeSituations.Clear();
        }

        public void AddOfficial(GovernanceOfficial official)
        {
            if (official != null) _officials.Add(official);
        }

        public void AddEdict(ActiveEdict edict)
        {
            if (edict != null) _activeEdicts.Add(edict);
        }

        public void AddSituation(EmergentSituation situation)
        {
            if (situation != null) _activeSituations.Add(situation);
        }

        #endregion
    }
}
