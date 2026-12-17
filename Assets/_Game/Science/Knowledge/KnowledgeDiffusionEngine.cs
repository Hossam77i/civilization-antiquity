using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Master coordinator for knowledge diffusion, secrecy, trust, apprenticeships,
    /// scholar missions, and local assimilation.
    /// Stage 2.1-C-G-I: Full Knowledge Diffusion Integration.
    /// Pure domain engine; strictly deterministic and zero-allocation in steady-state.
    /// </summary>
    public sealed class KnowledgeDiffusionEngine
    {
        private readonly List<SecrecyRegime> _secrecyRegimes = new(16);
        private readonly Dictionary<uint, SecrecyRegime> _secrecyById = new(16);

        private readonly List<InstitutionalTrustRelation> _trustRelations = new(32);
        private readonly Dictionary<uint, InstitutionalTrustRelation> _trustById = new(32);

        private readonly List<ApprenticeshipContract> _apprenticeships = new(32);
        private readonly Dictionary<uint, ApprenticeshipContract> _apprenticeshipsById = new(32);

        private readonly List<ScholarMission> _scholarMissions = new(16);
        private readonly Dictionary<uint, ScholarMission> _missionsById = new(16);

        private readonly List<LocalAssimilationProject> _assimilationProjects = new(16);
        private readonly Dictionary<uint, LocalAssimilationProject> _assimilationsById = new(16);

        public IReadOnlyList<SecrecyRegime> SecrecyRegimes => _secrecyRegimes;
        public IReadOnlyList<InstitutionalTrustRelation> TrustRelations => _trustRelations;
        public IReadOnlyList<ApprenticeshipContract> Apprenticeships => _apprenticeships;
        public IReadOnlyList<ScholarMission> ScholarMissions => _scholarMissions;
        public IReadOnlyList<LocalAssimilationProject> AssimilationProjects => _assimilationProjects;

        public uint NextRegimeId { get; private set; } = 1;
        public uint NextTrustId { get; private set; } = 1;
        public uint NextContractId { get; private set; } = 1;
        public uint NextMissionId { get; private set; } = 1;
        public uint NextAssimilationId { get; private set; } = 1;

        public void SetNextIds(uint regimeId, uint trustId, uint contractId, uint missionId, uint assimilationId)
        {
            NextRegimeId = Math.Max(NextRegimeId, regimeId);
            NextTrustId = Math.Max(NextTrustId, trustId);
            NextContractId = Math.Max(NextContractId, contractId);
            NextMissionId = Math.Max(NextMissionId, missionId);
            NextAssimilationId = Math.Max(NextAssimilationId, assimilationId);
        }

        public SecrecyRegime CreateSecrecyRegime(
            uint knowledgeId,
            KnowledgeHolderRef authority,
            KnowledgeAccessPolicy policy,
            SecurityClearanceLevel clearance = SecurityClearanceLevel.Unclassified,
            float enforcement = 0.85f,
            float leakProb = 0.05f,
            HistoricalDate date = default,
            SimulationChronicle chronicle = null)
        {
            uint id = NextRegimeId++;
            var regime = new SecrecyRegime(id, knowledgeId, authority, policy, clearance, enforcement, leakProb, true, date);
            _secrecyRegimes.Add(regime);
            _secrecyById[id] = regime;

            chronicle?.RecordEvent(
                id,
                InternationalEventType.SecrecyRegimeEstablished,
                authority.KingdomId,
                authority.SettlementId,
                1,
                date,
                1,
                $"Secrecy regime #{id} established for Knowledge #{knowledgeId} ({policy}, Clearance: {clearance}).");

            return regime;
        }

        public InstitutionalTrustRelation EstablishTrust(
            KnowledgeHolderRef holderA,
            KnowledgeHolderRef holderB,
            float initialTrust = 0.50f,
            HistoricalDate date = default,
            SimulationChronicle chronicle = null)
        {
            // Check existing
            for (int i = 0; i < _trustRelations.Count; i++)
            {
                if (_trustRelations[i].Involves(holderA, holderB))
                    return _trustRelations[i];
            }

            uint id = NextTrustId++;
            var rel = new InstitutionalTrustRelation(id, holderA, holderB, initialTrust, lastInteractionDate: date);
            _trustRelations.Add(rel);
            _trustById[id] = rel;

            chronicle?.RecordEvent(
                id,
                InternationalEventType.TrustEstablished,
                holderA.KingdomId,
                holderA.SettlementId,
                1,
                date,
                1,
                $"Trust relationship established between {holderA.HolderType} #{holderA.HolderId} and {holderB.HolderType} #{holderB.HolderId} (Trust: {initialTrust:F2}).");

            return rel;
        }

        public ApprenticeshipContract CreateApprenticeship(
            uint knowledgeId,
            KnowledgeHolderRef master,
            KnowledgeHolderRef apprentice,
            HistoricalDate date,
            int requiredTrials = 12,
            SimulationChronicle chronicle = null)
        {
            uint id = NextContractId++;
            var contract = new ApprenticeshipContract(id, knowledgeId, master, apprentice, date, requiredTrials);
            _apprenticeships.Add(contract);
            _apprenticeshipsById[id] = contract;

            chronicle?.RecordEvent(
                id,
                InternationalEventType.ApprenticeshipContractCreated,
                master.KingdomId,
                master.SettlementId,
                1,
                date,
                1,
                $"Apprenticeship contract #{id} started for Knowledge #{knowledgeId}. Master: #{master.HolderId}, Apprentice: #{apprentice.HolderId}.");

            return contract;
        }

        public ScholarMission DispatchScholarMission(
            uint originNodeId,
            uint destinationNodeId,
            uint scholarAgentId,
            uint targetKnowledgeId,
            uint targetArtifactId,
            float distanceKm,
            int travelDays,
            int studyDays,
            float languageComp,
            HistoricalDate date,
            SimulationChronicle chronicle = null)
        {
            uint id = NextMissionId++;
            var mission = new ScholarMission(id, originNodeId, destinationNodeId, scholarAgentId, targetKnowledgeId, targetArtifactId, distanceKm, travelDays, studyDays, languageComp, date);
            _scholarMissions.Add(mission);
            _missionsById[id] = mission;

            chronicle?.RecordEvent(
                id,
                InternationalEventType.ScholarMissionDispatched,
                1,
                1,
                1,
                date,
                1,
                $"Scholar Mission #{id} dispatched from Node #{originNodeId} to Node #{destinationNodeId} for Knowledge #{targetKnowledgeId}.");

            return mission;
        }

        public LocalAssimilationProject StartLocalAssimilation(
            uint knowledgeId,
            uint workshopId,
            uint settlementId,
            float materialSuitability,
            float climateComp,
            float instReadiness,
            int requiredTrials,
            HistoricalDate date,
            SimulationChronicle chronicle = null)
        {
            uint id = NextAssimilationId++;
            var proj = new LocalAssimilationProject(id, knowledgeId, workshopId, settlementId, materialSuitability, climateComp, instReadiness, requiredTrials, date);
            _assimilationProjects.Add(proj);
            _assimilationsById[id] = proj;

            chronicle?.RecordEvent(
                id,
                InternationalEventType.LocalAssimilationStarted,
                1,
                settlementId,
                1,
                date,
                1,
                $"Local assimilation project #{id} commenced at Workshop #{workshopId} for Knowledge #{knowledgeId}.");

            return proj;
        }

        /// <summary>
        /// Weekly simulation step advancing all active diffusion vectors.
        /// </summary>
        public void StepWeeklyDiffusion(
            KnowledgeRepository repo,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            if (repo == null) return;

            // 1. Advance Apprenticeships
            for (int i = 0; i < _apprenticeships.Count; i++)
            {
                var app = _apprenticeships[i];
                if (app.IsCompleted || app.IsTerminated) continue;

                // Lookup master holding and apprentice holding
                if (repo.TryGetHolding(app.Master, app.KnowledgeId, out var masterHolding) &&
                    repo.TryGetHolding(app.Apprentice, app.KnowledgeId, out var apprenticeHolding))
                {
                    bool finished = app.StepTrial(masterHolding, apprenticeHolding);
                    if (app.IsCompleted && chronicle != null)
                    {
                        chronicle.RecordEvent(
                            app.ContractId,
                            InternationalEventType.ApprenticeshipContractCompleted,
                            app.Master.KingdomId,
                            app.Master.SettlementId,
                            1,
                            currentDate,
                            1,
                            $"Apprenticeship contract #{app.ContractId} completed. Apprentice #{app.Apprentice.HolderId} acquired practical mastery in Knowledge #{app.KnowledgeId}.");
                    }
                }
            }

            // 2. Advance Scholar Missions
            for (int i = 0; i < _scholarMissions.Count; i++)
            {
                var mission = _scholarMissions[i];
                if (mission.Status == ScholarMissionStatus.Completed || mission.Status == ScholarMissionStatus.Failed) continue;

                bool justCompleted = mission.StepDays(7, currentDate);
                if (justCompleted)
                {
                    // Create or update holding at origin node
                    if (repo.Network.TryGetNode(mission.OriginNodeId, out var originNode))
                    {
                        if (!repo.TryGetHolding(originNode.Holder, mission.TargetKnowledgeId, out var originHolding))
                        {
                            originHolding = new KnowledgeHolding(
                                holdingId: repo.NextHoldingId,
                                knowledgeId: mission.TargetKnowledgeId,
                                holder: originNode.Holder,
                                acquisitionDate: currentDate,
                                accessLevel: KnowledgeAccessLevel.Understood,
                                confidence: 0.75f,
                                practicalMastery: 0.20f,
                                theoreticalUnderstanding: Math.Max(0.50f, mission.FidelityAchieved),
                                codificationLevel: 0.60f,
                                tacitDepth: 0.15f,
                                explicitDepth: Math.Max(0.60f, mission.FidelityAchieved));

                            repo.RegisterHolding(originHolding, chronicle);
                        }
                        else
                        {
                            originHolding.AdvanceTheoreticalStudy(0.30f);
                        }
                    }

                    chronicle?.RecordEvent(
                        mission.MissionId,
                        InternationalEventType.ScholarMissionCompleted,
                        1,
                        1,
                        1,
                        currentDate,
                        1,
                        $"Scholar Mission #{mission.MissionId} returned safely. Knowledge #{mission.TargetKnowledgeId} transmitted with fidelity {mission.FidelityAchieved:F2}.");
                }
            }

            // 3. Advance Local Assimilation Projects
            for (int i = 0; i < _assimilationProjects.Count; i++)
            {
                var assim = _assimilationProjects[i];
                if (assim.Status == AssimilationStatus.FullyAssimilated || assim.Status == AssimilationStatus.Failed) continue;

                var workshopRef = KnowledgeHolderRef.Workshop(assim.WorkshopId, 1, assim.SettlementId);
                repo.TryGetHolding(workshopRef, assim.KnowledgeId, out var localHolding);

                bool completed = assim.StepTrial(localHolding, currentDate);
                if (completed && chronicle != null)
                {
                    chronicle.RecordEvent(
                        assim.AssimilationId,
                        InternationalEventType.LocalAssimilationCompleted,
                        1,
                        assim.SettlementId,
                        1,
                        currentDate,
                        1,
                        $"Local assimilation project #{assim.AssimilationId} completed at Workshop #{assim.WorkshopId}. Foreign knowledge #{assim.KnowledgeId} adapted to local resources.");
                }
            }
        }

        public void RegisterRestoredEntity(SecrecyRegime regime)
        {
            if (regime == null) return;
            _secrecyRegimes.Add(regime);
            _secrecyById[regime.RegimeId] = regime;
            NextRegimeId = Math.Max(NextRegimeId, regime.RegimeId + 1);
        }

        public void RegisterRestoredEntity(InstitutionalTrustRelation trust)
        {
            if (trust == null) return;
            _trustRelations.Add(trust);
            _trustById[trust.TrustId] = trust;
            NextTrustId = Math.Max(NextTrustId, trust.TrustId + 1);
        }

        public void RegisterRestoredEntity(ApprenticeshipContract contract)
        {
            if (contract == null) return;
            _apprenticeships.Add(contract);
            _apprenticeshipsById[contract.ContractId] = contract;
            NextContractId = Math.Max(NextContractId, contract.ContractId + 1);
        }

        public void RegisterRestoredEntity(ScholarMission mission)
        {
            if (mission == null) return;
            _scholarMissions.Add(mission);
            _missionsById[mission.MissionId] = mission;
            NextMissionId = Math.Max(NextMissionId, mission.MissionId + 1);
        }

        public void RegisterRestoredEntity(LocalAssimilationProject assim)
        {
            if (assim == null) return;
            _assimilationProjects.Add(assim);
            _assimilationsById[assim.AssimilationId] = assim;
            NextAssimilationId = Math.Max(NextAssimilationId, assim.AssimilationId + 1);
        }
    }
}
