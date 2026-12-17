using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Simulation.Crafts;
using Game.Simulation.Government;
using Game.Simulation.Military;
using Game.Simulation.Politics;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Diplomacy
{
    /// <summary>
    /// Master coordinator for historical international relations, intelligence, treaties,
    /// covert subversion, and autonomous non-state actors.
    /// Operates without monolithic opinion scores, enforcing causal multi-axial diplomacy,
    /// material logistics for aid/missions, and distinct belief-vs-reality intelligence states.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class DiplomacyEngine
    {
        // Core Storage Lists
        private readonly List<DiplomaticRelationship> _relationshipList = new(32);
        private readonly Dictionary<ulong, DiplomaticRelationship> _relationshipDict = new(32);

        private readonly List<Treaty> _treaties = new(32);
        private readonly List<DiplomaticMission> _missions = new(16);
        private readonly List<IntelligenceReport> _intelReports = new(64);
        private readonly List<CovertOperation> _covertOps = new(16);
        private readonly List<NonStateActor> _nonStateActors = new(16);
        private readonly List<ForeignInterference> _foreignInterferences = new(16);
        private readonly List<RefugeeFlow> _refugeeFlows = new(16);

        // ID Generators
        private uint _nextMemoryId = 1;
        private uint _nextTreatyId = 1;
        private uint _nextMissionId = 1;
        private uint _nextIntelReportId = 1;
        private uint _nextCovertOpId = 1;
        private uint _nextNonStateActorId = 1;
        private uint _nextInterferenceId = 1;
        private uint _nextRefugeeFlowId = 1;

        #region Public Accessors

        public IReadOnlyList<DiplomaticRelationship> Relationships => _relationshipList;
        public IReadOnlyList<Treaty> Treaties => _treaties;

        public float GetActiveTradeTariffDiscount(uint kingdomA, uint kingdomB)
        {
            if (kingdomA == 0 || kingdomB == 0 || kingdomA == kingdomB) return 0f;
            float best = 0f;
            for (int i = 0; i < _treaties.Count; i++)
            {
                var tr = _treaties[i];
                if (tr == null || !tr.IsActive) continue;
                bool match = (tr.SignatoryA == kingdomA && tr.SignatoryB == kingdomB) ||
                             (tr.SignatoryA == kingdomB && tr.SignatoryB == kingdomA);
                if (!match) continue;
                if (tr.TradeTariffExemption > best) best = tr.TradeTariffExemption;
                else if (tr.Type == TreatyType.BilateralTradeAgreement && best < 0.15f) best = 0.15f;
            }
            return Math.Clamp(best, 0f, 0.50f);
        }
        public IReadOnlyList<DiplomaticMission> Missions => _missions;
        public IReadOnlyList<IntelligenceReport> IntelligenceReports => _intelReports;
        public IReadOnlyList<CovertOperation> CovertOperations => _covertOps;
        public IReadOnlyList<NonStateActor> NonStateActors => _nonStateActors;
        public IReadOnlyList<ForeignInterference> ForeignInterferences => _foreignInterferences;
        public IReadOnlyList<RefugeeFlow> RefugeeFlows => _refugeeFlows;

        public uint NextMemoryId { get => _nextMemoryId; set => _nextMemoryId = value; }
        public uint NextTreatyId { get => _nextTreatyId; set => _nextTreatyId = value; }
        public uint NextMissionId { get => _nextMissionId; set => _nextMissionId = value; }
        public uint NextIntelReportId { get => _nextIntelReportId; set => _nextIntelReportId = value; }
        public uint NextCovertOpId { get => _nextCovertOpId; set => _nextCovertOpId = value; }
        public uint NextNonStateActorId { get => _nextNonStateActorId; set => _nextNonStateActorId = value; }
        public uint NextInterferenceId { get => _nextInterferenceId; set => _nextInterferenceId = value; }
        public uint NextRefugeeFlowId { get => _nextRefugeeFlowId; set => _nextRefugeeFlowId = value; }

        #endregion

        #region Relationship Management

        public DiplomaticRelationship GetOrCreateRelationship(uint actorA, uint actorB)
        {
            if (actorA == actorB) return null;
            ulong key = DiplomaticRelationship.GetPairKey(actorA, actorB);
            if (_relationshipDict.TryGetValue(key, out var rel))
            {
                return rel;
            }

            rel = new DiplomaticRelationship(actorA, actorB);
            _relationshipDict[key] = rel;
            _relationshipList.Add(rel);
            return rel;
        }

        public DiplomaticRelationship FindRelationship(uint actorA, uint actorB)
        {
            if (actorA == actorB) return null;
            ulong key = DiplomaticRelationship.GetPairKey(actorA, actorB);
            _relationshipDict.TryGetValue(key, out var rel);
            return rel;
        }

        public void AddMemory(uint actorA, uint actorB, DiplomaticMemoryType type, HistoricalDate date, float impact, string desc)
        {
            var rel = GetOrCreateRelationship(actorA, actorB);
            if (rel == null) return;

            var memory = new DiplomaticMemory(_nextMemoryId++, type, date, impact, 0.05f, desc);
            rel.AddMemory(memory);
        }

        #endregion

        #region Treaties & Accords

        public Treaty ProposeTreaty(
            TreatyType type,
            uint signatoryA,
            uint signatoryB,
            HistoricalDate signDate,
            int durationDays = 0,
            bool mutualDefense = false,
            float tariffDiscount = 0f,
            float annualTribute = 0f,
            float grainGuarantee = 0f)
        {
            var treaty = new Treaty(_nextTreatyId++, type, signatoryA, signatoryB, signDate, durationDays)
            {
                MutualDefense = mutualDefense,
                TradeTariffExemption = tariffDiscount,
                AnnualTributeDeben = annualTribute,
                GrainSupplyGuaranteeTons = grainGuarantee
            };

            _treaties.Add(treaty);

            // Boost trust between signatories
            var rel = GetOrCreateRelationship(signatoryA, signatoryB);
            if (rel != null)
            {
                rel.Trust = Math.Min(1.0f, rel.Trust + 0.15f);
                rel.Hostility = Math.Max(0.0f, rel.Hostility - 0.10f);
                if (mutualDefense) rel.MilitaryCooperation = Math.Min(1.0f, rel.MilitaryCooperation + 0.25f);
                if (tariffDiscount > 0f) rel.EconomicInterdependence = Math.Min(1.0f, rel.EconomicInterdependence + 0.20f);
                if (type == TreatyType.VassalageTributePact)
                {
                    rel.Dependency = Math.Min(1.0f, rel.Dependency + 0.40f);
                    rel.TributeObligationDeben = annualTribute;
                }

                AddMemory(signatoryA, signatoryB, DiplomaticMemoryType.TreatySigned, signDate, 0.30f, $"Concluded {type}");
            }

            return treaty;
        }

        public void ViolateTreaty(uint treatyId, uint violatorId, HistoricalDate date, string reason, SimulationChronicle chronicle = null)
        {
            Treaty treaty = null;
            for (int i = 0; i < _treaties.Count; i++)
            {
                if (_treaties[i].TreatyId == treatyId)
                {
                    treaty = _treaties[i];
                    break;
                }
            }

            if (treaty == null || !treaty.IsActive) return;

            treaty.RecordViolation(violatorId, date, reason);

            uint victimId = treaty.GetOtherParty(violatorId);
            var rel = GetOrCreateRelationship(violatorId, victimId);
            if (rel != null)
            {
                rel.Trust = Math.Max(0.0f, rel.Trust - 0.50f);
                rel.Hostility = Math.Min(1.0f, rel.Hostility + 0.40f);
                rel.GrievanceDebt += 200f;
                AddMemory(violatorId, victimId, DiplomaticMemoryType.TreatyViolated, date, -0.60f, $"Violated {treaty.Type}: {reason}");
            }

            chronicle?.RecordEvent(
                0,
                InternationalEventType.TreatyViolated,
                violatorId,
                victimId,
                0,
                date,
                3,
                $"Treaty #{treatyId} ({treaty.Type}) violated by Kingdom #{violatorId}: {reason}");
        }

        #endregion

        #region Diplomatic Missions & Travel

        public DiplomaticMission DispatchMission(
            uint originId,
            uint destinationId,
            DiplomaticMissionType type,
            string envoyName,
            float skill,
            int transitDays,
            float silver = 0f,
            float grain = 0f,
            Treaty proposedTreaty = null,
            SimulationChronicle chronicle = null,
            HistoricalDate date = default)
        {
            var mission = new DiplomaticMission(_nextMissionId++, originId, destinationId, type, envoyName, skill, transitDays, silver, grain, proposedTreaty);
            _missions.Add(mission);

            chronicle?.RecordEvent(
                0,
                InternationalEventType.DiplomaticMissionDispatched,
                originId,
                destinationId,
                0,
                date,
                1,
                $"Dispatched {envoyName} on mission {type} from Kingdom #{originId} to #{destinationId}");

            return mission;
        }

        #endregion

        #region Intelligence & Belief System

        public IntelligenceReport RecordIntelligence(
            uint observerId,
            uint subjectId,
            IntelligenceTopic topic,
            float estimatedVal,
            float actualVal,
            float confidence,
            HistoricalDate date,
            InformationReliabilityTier reliability,
            bool isDeception = false)
        {
            // Check if existing report exists
            IntelligenceReport report = null;
            for (int i = 0; i < _intelReports.Count; i++)
            {
                var r = _intelReports[i];
                if (r.ObserverActorId == observerId && r.SubjectActorId == subjectId && r.Topic == topic)
                {
                    report = r;
                    break;
                }
            }

            if (report != null)
            {
                report.UpdateEstimate(estimatedVal, actualVal, confidence, date, isDeception);
                return report;
            }

            report = new IntelligenceReport(_nextIntelReportId++, observerId, subjectId, topic, estimatedVal, actualVal, confidence, date, reliability, isDeception);
            _intelReports.Add(report);
            return report;
        }

        public IntelligenceReport GetIntelligence(uint observerId, uint subjectId, IntelligenceTopic topic)
        {
            for (int i = 0; i < _intelReports.Count; i++)
            {
                var r = _intelReports[i];
                if (r.ObserverActorId == observerId && r.SubjectActorId == subjectId && r.Topic == topic)
                {
                    return r;
                }
            }
            return null;
        }

        public CovertOperation LaunchCovertOperation(
            uint initiatorId,
            uint targetId,
            EspionageMissionType opType,
            HistoricalDate startDate,
            float monthlyFunding = 50f,
            float initialInfiltration = 0.20f,
            float discoveryRisk = 0.04f,
            uint targetFactionId = 0,
            uint targetClaimantId = 0,
            float deceptionValue = 0f)
        {
            var op = new CovertOperation(_nextCovertOpId++, initiatorId, targetId, opType, startDate, monthlyFunding, initialInfiltration, discoveryRisk, targetFactionId, targetClaimantId, deceptionValue);
            _covertOps.Add(op);
            return op;
        }

        #endregion

        #region Non-State Actors

        public NonStateActor RegisterNonStateActor(
            string name,
            NonStateActorType type,
            ushort territoryId,
            uint baseSettlementId,
            int manpower,
            float wealthDeben,
            float combatPower,
            float aggression = 0.50f)
        {
            var actor = new NonStateActor(_nextNonStateActorId++, name, type, territoryId, baseSettlementId, manpower, wealthDeben, combatPower, aggression);
            _nonStateActors.Add(actor);
            return actor;
        }

        public NonStateActor FindNonStateActor(uint actorId)
        {
            for (int i = 0; i < _nonStateActors.Count; i++)
            {
                if (_nonStateActors[i].ActorId == actorId)
                    return _nonStateActors[i];
            }
            return null;
        }

        public void HireMercenaryCompany(uint actorId, uint clientKingdomId, float retainerDeben, int durationDays, HistoricalDate date, SimulationChronicle chronicle = null)
        {
            var actor = FindNonStateActor(actorId);
            if (actor == null || actor.Type != NonStateActorType.MercenaryCompany) return;

            actor.HireMercenary(clientKingdomId, retainerDeben, durationDays);

            chronicle?.RecordEvent(
                0,
                InternationalEventType.MercenaryContractSigned,
                clientKingdomId,
                actorId,
                actor.HomeTerritoryId,
                date,
                2,
                $"Kingdom #{clientKingdomId} contracted {actor.Name} for {retainerDeben:F0} deben/month");
        }

        public void PaySubsidy(uint actorId, uint patronKingdomId, float monthlyDeben)
        {
            var actor = FindNonStateActor(actorId);
            if (actor != null)
            {
                actor.SetSubsidy(patronKingdomId, monthlyDeben);
            }
        }

        #endregion

        #region Foreign Interference & Proxies

        public ForeignInterference AddForeignInterference(
            uint sponsorKingdomId,
            uint targetKingdomId,
            uint targetFactionId = 0,
            uint targetClaimantId = 0,
            float monthlyFunding = 50f,
            HistoricalDate date = default,
            SimulationChronicle chronicle = null)
        {
            var interference = new ForeignInterference(_nextInterferenceId++, sponsorKingdomId, targetKingdomId, targetFactionId, targetClaimantId, monthlyFunding);
            _foreignInterferences.Add(interference);

            if (chronicle != null)
            {
                var eventType = targetClaimantId > 0 ? InternationalEventType.ForeignClaimantSupported : InternationalEventType.ForeignFactionFunded;
                chronicle.RecordEvent(
                    0,
                    eventType,
                    sponsorKingdomId,
                    targetKingdomId,
                    0,
                    date,
                    2,
                    $"Kingdom #{sponsorKingdomId} initiated covert funding in Kingdom #{targetKingdomId}");
            }

            return interference;
        }

        #endregion

        #region Refugee Flows

        public RefugeeFlow DispatchRefugeeFlow(
            ushort originTerritoryId,
            uint destinationSettlementId,
            int headcount,
            float skillLevel,
            byte craftSpec,
            string culturalTradition,
            int transitDays,
            bool carriesEpidemic = false,
            HistoricalDate date = default,
            SimulationChronicle chronicle = null)
        {
            var flow = new RefugeeFlow(_nextRefugeeFlowId++, originTerritoryId, destinationSettlementId, headcount, skillLevel, craftSpec, culturalTradition, transitDays, carriesEpidemic);
            _refugeeFlows.Add(flow);

            chronicle?.RecordEvent(
                0,
                InternationalEventType.RefugeeWaveArrived,
                0,
                destinationSettlementId,
                originTerritoryId,
                date,
                2,
                $"Refugee wave of {headcount} departed territory #{originTerritoryId} toward Settlement #{destinationSettlementId}");

            return flow;
        }

        #endregion

        #region Warfare & Peace

        public void DeclareWar(uint aggressorId, uint defenderId, HistoricalDate date, string casusBelli, SimulationChronicle chronicle = null)
        {
            var rel = GetOrCreateRelationship(aggressorId, defenderId);
            if (rel == null) return;

            rel.AtWar = true;
            rel.WarStartDate = date;
            rel.WarAggressorId = aggressorId;
            rel.Hostility = 1.0f;
            rel.Trust = 0.0f;
            rel.GrievanceDebt += 500f;

            AddMemory(aggressorId, defenderId, DiplomaticMemoryType.UnprovokedInvasion, date, -0.90f, $"War declared: {casusBelli}");

            // Cancel any active treaties between them
            for (int i = 0; i < _treaties.Count; i++)
            {
                var t = _treaties[i];
                if (t.IsActive && t.IsParty(aggressorId) && t.IsParty(defenderId))
                {
                    ViolateTreaty(t.TreatyId, aggressorId, date, $"Outbreak of war ({casusBelli})", chronicle);
                }
            }

            // Honor defensive alliances
            for (int i = 0; i < _treaties.Count; i++)
            {
                var t = _treaties[i];
                if (t.IsActive && t.MutualDefense && t.IsParty(defenderId) && !t.IsParty(aggressorId))
                {
                    uint allyId = t.GetOtherParty(defenderId);
                    var allyRel = GetOrCreateRelationship(allyId, aggressorId);
                    if (allyRel != null && !allyRel.AtWar)
                    {
                        allyRel.AtWar = true;
                        allyRel.Hostility = Math.Min(1.0f, allyRel.Hostility + 0.50f);
                        allyRel.Trust = Math.Max(0.0f, allyRel.Trust - 0.40f);
                        AddMemory(allyId, aggressorId, DiplomaticMemoryType.AllianceHonored, date, -0.60f, $"Honored mutual defense pact with #{defenderId}");
                    }
                }
            }

            chronicle?.RecordEvent(
                0,
                InternationalEventType.WarDeclared,
                aggressorId,
                defenderId,
                0,
                date,
                4,
                $"Kingdom #{aggressorId} declared war upon Kingdom #{defenderId}: {casusBelli}");
        }

        public void SignPeace(uint actorA, uint actorB, HistoricalDate date, SimulationChronicle chronicle = null)
        {
            var rel = FindRelationship(actorA, actorB);
            if (rel == null || !rel.AtWar) return;

            rel.AtWar = false;
            rel.Hostility = Math.Max(0.20f, rel.Hostility - 0.40f);
            rel.Trust = Math.Min(0.30f, rel.Trust + 0.15f);

            ProposeTreaty(TreatyType.ComprehensivePeaceTreaty, actorA, actorB, date, 3600); // 10-year peace

            chronicle?.RecordEvent(
                0,
                InternationalEventType.PeaceSigned,
                actorA,
                actorB,
                0,
                date,
                3,
                $"Kingdoms #{actorA} and #{actorB} concluded Comprehensive Peace Treaty");
        }

        #endregion

        #region Simulation Loop Steps

        /// <summary>
        /// Daily step: advances travel for active envoys and refugee waves.
        /// Zero allocations.
        /// </summary>
        public void StepDaily(
            HistoricalDate currentDate,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, PolityState> polities,
            SimulationChronicle chronicle,
            IRandomStream random)
        {
            // 1. Step Diplomatic Missions
            for (int i = 0; i < _missions.Count; i++)
            {
                var mission = _missions[i];
                if (mission.Status == DiplomaticMissionStatus.InTransit)
                {
                    if (mission.StepDaily())
                    {
                        // Arrived at destination! Resolve negotiation
                        ResolveMissionArrival(mission, polities, chronicle, currentDate);
                    }
                }
            }

            // 2. Step Refugee Flows
            for (int i = 0; i < _refugeeFlows.Count; i++)
            {
                var flow = _refugeeFlows[i];
                if (!flow.HasArrived)
                {
                    if (flow.StepDaily())
                    {
                        // Arrived at destination settlement
                        if (settlements != null && settlements.TryGetValue(flow.DestinationSettlementId, out var settlement))
                        {
                            if (settlement.Cohorts.Count > 0)
                            {
                                settlement.Cohorts[0].Headcount += (uint)flow.DisplacedHeadcount;
                            }
                            chronicle?.RecordEvent(
                                0,
                                InternationalEventType.RefugeeWaveArrived,
                                0,
                                settlement.SettlementId,
                                flow.OriginTerritoryId,
                                currentDate,
                                2,
                                $"{flow.DisplacedHeadcount} refugees integrated into {settlement.Name} bringing {flow.CulturalTradition}");
                        }
                    }
                }
            }
        }

        private void ResolveMissionArrival(
            DiplomaticMission mission,
            Dictionary<uint, PolityState> polities,
            SimulationChronicle chronicle,
            HistoricalDate date)
        {
            var rel = GetOrCreateRelationship(mission.OriginKingdomId, mission.DestinationKingdomId);

            switch (mission.MissionType)
            {
                case DiplomaticMissionType.ForeignAidDelivery:
                    if (rel != null)
                    {
                        rel.Trust = Math.Min(1.0f, rel.Trust + 0.25f);
                        rel.Hostility = Math.Max(0.0f, rel.Hostility - 0.20f);
                        if (mission.CarriedGrainTons > 0f) rel.Dependency = Math.Min(1.0f, rel.Dependency + 0.15f);
                        AddMemory(mission.OriginKingdomId, mission.DestinationKingdomId, DiplomaticMemoryType.GenerousAidSent, date, 0.40f, "Delivered relief aid & gifts");
                    }
                    if (polities != null && polities.TryGetValue(mission.DestinationKingdomId, out var destPolity))
                    {
                        destPolity.TreasurySilverDeben += mission.CarriedSilverDeben;
                        destPolity.GranaryGrainTons += mission.CarriedGrainTons;
                    }
                    mission.Conclude(DiplomaticMissionStatus.Completed, "Relief aid delivered successfully.");
                    break;

                case DiplomaticMissionType.TradeNegotiation:
                case DiplomaticMissionType.MilitaryAllianceOffer:
                case DiplomaticMissionType.EnvoysOfPeace:
                    if (mission.ProposedTreaty != null)
                    {
                        _treaties.Add(mission.ProposedTreaty);
                        if (rel != null)
                        {
                            rel.Trust = Math.Min(1.0f, rel.Trust + 0.20f);
                            rel.Hostility = Math.Max(0.0f, rel.Hostility - 0.15f);
                            if (mission.ProposedTreaty.MutualDefense) rel.MilitaryCooperation = Math.Min(1.0f, rel.MilitaryCooperation + 0.30f);
                            AddMemory(mission.OriginKingdomId, mission.DestinationKingdomId, DiplomaticMemoryType.TreatySigned, date, 0.35f, $"Signed {mission.ProposedTreaty.Type}");
                        }
                        mission.Conclude(DiplomaticMissionStatus.Completed, $"Treaty {mission.ProposedTreaty.Type} ratified.");
                    }
                    else
                    {
                        mission.Conclude(DiplomaticMissionStatus.Completed, "Diplomatic overtures received favorably.");
                    }
                    break;

                default:
                    mission.Conclude(DiplomaticMissionStatus.Completed, "Mission protocol concluded.");
                    break;
            }

            chronicle?.RecordEvent(
                0,
                InternationalEventType.DiplomaticMissionConcluded,
                mission.OriginKingdomId,
                mission.DestinationKingdomId,
                0,
                date,
                1,
                $"Mission #{mission.MissionId} ({mission.MissionType}) concluded: {mission.OutcomeSummary}");
        }

        /// <summary>
        /// Weekly step: decays intelligence freshness, progresses covert ops, processes
        /// non-state actor raids and mercenary contracts, and executes foreign political funding.
        /// Zero allocations.
        /// </summary>
        public void StepWeekly(
            HistoricalDate currentDate,
            Dictionary<uint, PolityState> polities,
            Dictionary<uint, SettlementState> settlements,
            PoliticsEngine politics,
            SimulationChronicle chronicle,
            IRandomStream random)
        {
            // 1. Intelligence Reports Freshness Decay
            for (int i = 0; i < _intelReports.Count; i++)
            {
                _intelReports[i].StepWeekly(7);
            }

            // 2. Covert Operations Progress & Discovery
            for (int i = 0; i < _covertOps.Count; i++)
            {
                var op = _covertOps[i];
                if (op.Status == EspionageStatus.Active)
                {
                    // Check funding from initiator
                    if (polities != null && polities.TryGetValue(op.InitiatorId, out var initPolity))
                    {
                        float weeklyCost = op.MonthlyFundingSilverDeben * 0.25f;
                        if (initPolity.TreasurySilverDeben >= weeklyCost)
                        {
                            initPolity.TreasurySilverDeben -= weeklyCost;
                        }
                    }

                    // Progress operation
                    op.StepWeekly(0.08f);

                    // Discovery check
                    float roll = random.NextFloat();
                    if (roll < op.DiscoveryRisk * (1.0f - op.InfiltrationLevel))
                    {
                        op.Discover(currentDate, "Espionage agent apprehended by palace guard.");
                        var rel = GetOrCreateRelationship(op.InitiatorId, op.TargetId);
                        if (rel != null)
                        {
                            rel.Trust = Math.Max(0.0f, rel.Trust - 0.25f);
                            rel.Hostility = Math.Min(1.0f, rel.Hostility + 0.20f);
                            AddMemory(op.InitiatorId, op.TargetId, DiplomaticMemoryType.ProxySubversion, currentDate, -0.35f, "Discovered covert espionage cell");
                        }
                        chronicle?.RecordEvent(
                            0,
                            InternationalEventType.SpyCaptured,
                            op.InitiatorId,
                            op.TargetId,
                            0,
                            currentDate,
                            2,
                            $"Kingdom #{op.TargetId} apprehended spy from Kingdom #{op.InitiatorId} ({op.OpType})");
                    }
                    else if (op.Status == EspionageStatus.Completed)
                    {
                        // Mission successfully executed!
                        ResolveCovertOpSuccess(op, polities, politics, chronicle, currentDate);
                    }
                }
            }

            // 3. Foreign Political Interference
            for (int i = 0; i < _foreignInterferences.Count; i++)
            {
                var interf = _foreignInterferences[i];
                if (interf.IsActive && politics != null)
                {
                    float weeklyPayment = interf.MonthlyFundingSilverDeben * 0.25f;
                    if (polities != null && polities.TryGetValue(interf.SponsorKingdomId, out var sponsorPolity))
                    {
                        if (sponsorPolity.TreasurySilverDeben >= weeklyPayment)
                        {
                            sponsorPolity.TreasurySilverDeben -= weeklyPayment;
                        }
                        else
                        {
                            continue; // Out of funds
                        }
                    }

                    var targetPolState = politics.GetPolityPolitics(interf.TargetKingdomId);
                    if (targetPolState != null)
                    {
                        // Boost target faction wealth & influence
                        if (interf.TargetFactionId > 0)
                        {
                            var faction = targetPolState.FindFaction(interf.TargetFactionId);
                            if (faction != null)
                            {
                                faction.WealthScore = Math.Min(1.0f, faction.WealthScore + 0.02f);
                            }
                        }

                        // Boost target claimant external backing
                        if (interf.TargetClaimantId > 0)
                        {
                            var candidate = targetPolState.Succession.FindCandidate(interf.TargetClaimantId);
                            if (candidate != null)
                            {
                                candidate.ClaimStrength = Math.Min(1.0f, candidate.ClaimStrength + 0.015f);
                            }
                        }
                    }
                }
            }

            // 4. Non-State Actors Autonomous Behavior
            for (int i = 0; i < _nonStateActors.Count; i++)
            {
                var nsa = _nonStateActors[i];

                // Mercenary Contract Duration Check
                if (nsa.IsUnderContract)
                {
                    nsa.ContractDurationDays -= 7;
                    if (nsa.ContractDurationDays <= 0)
                    {
                        nsa.TerminateMercenaryContract();
                        chronicle?.RecordEvent(
                            0,
                            InternationalEventType.MercenaryContractTerminated,
                            nsa.MercenaryHiredByKingdomId,
                            nsa.ActorId,
                            nsa.HomeTerritoryId,
                            currentDate,
                            1,
                            $"Mercenary contract with {nsa.Name} expired naturally");
                    }
                }

                // Raiding Behavior: Nomads, Bandits, Pirates
                if (!nsa.IsUnderContract && nsa.MonthlySubsidyDeben <= 0f)
                {
                    float raidChance = nsa.Aggression * 0.05f; // ~5% weekly chance if aggressive and unsubsidized
                    if (random.NextFloat() < raidChance && settlements != null && settlements.Count > 0)
                    {
                        // Select target settlement
                        SettlementState targetSettlement = null;
                        foreach (var kvp in settlements)
                        {
                            if (kvp.Value.SettlementId == nsa.BaseSettlementId || kvp.Value.TerritoryId == nsa.HomeTerritoryId)
                            {
                                targetSettlement = kvp.Value;
                                break;
                            }
                        }

                        if (targetSettlement != null && polities != null && polities.TryGetValue(targetSettlement.KingdomId, out var targetPolity))
                        {
                            float loot = Math.Min(50f, targetPolity.GranaryGrainTons * 0.10f * 10f);
                            targetPolity.GranaryGrainTons = Math.Max(0f, targetPolity.GranaryGrainTons - (loot / 10f));
                            nsa.ExecuteRaid(targetSettlement.KingdomId, currentDate, loot);

                            var rel = GetOrCreateRelationship(nsa.ActorId, targetSettlement.KingdomId);
                            if (rel != null)
                            {
                                rel.Hostility = Math.Min(1.0f, rel.Hostility + 0.15f);
                                rel.GrievanceDebt += loot;
                            }

                            var eventType = nsa.Type == NonStateActorType.PirateFlotilla
                                ? InternationalEventType.PiracyRaidExecuted
                                : InternationalEventType.TribalRaidExecuted;

                            chronicle?.RecordEvent(
                                0,
                                eventType,
                                nsa.ActorId,
                                targetSettlement.KingdomId,
                                targetSettlement.TerritoryId,
                                currentDate,
                                2,
                                $"{nsa.Name} executed raid on {targetSettlement.Name}, plundering {loot:F0} deben");
                        }
                    }
                }
            }
        }

        private void ResolveCovertOpSuccess(
            CovertOperation op,
            Dictionary<uint, PolityState> polities,
            PoliticsEngine politics,
            SimulationChronicle chronicle,
            HistoricalDate date)
        {
            switch (op.OpType)
            {
                case EspionageMissionType.MilitaryReconnaissance:
                    // Create accurate intel report for initiator
                    RecordIntelligence(op.InitiatorId, op.TargetId, IntelligenceTopic.MilitaryStrength, 1200f, 1200f, 0.95f, date, InformationReliabilityTier.VerifiedEspionage);
                    op.Complete(date, "Acquired precise military force dispositions.");
                    break;

                case EspionageMissionType.PlantDeception:
                    // Plant falsified intel in target's assessment of initiator
                    RecordIntelligence(op.TargetId, op.InitiatorId, IntelligenceTopic.MilitaryStrength, op.PlantedDeceptionValue, 1200f, 0.85f, date, InformationReliabilityTier.SecondHandReport, isDeception: true);
                    op.Complete(date, $"Successfully planted deceptive troop estimation ({op.PlantedDeceptionValue:F0}).");
                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.DeceptionDisseminated,
                        op.InitiatorId,
                        op.TargetId,
                        0,
                        date,
                        2,
                        $"Deceptive intelligence successfully planted in Kingdom #{op.TargetId}");
                    break;

                case EspionageMissionType.InfiltrateFaction:
                    if (politics != null)
                    {
                        var polState = politics.GetPolityPolitics(op.TargetId);
                        var faction = polState?.FindFaction(op.TargetFactionId);
                        if (faction != null)
                        {
                            faction.LoyaltyToRuler = Math.Max(0.0f, faction.LoyaltyToRuler - 0.25f);
                            op.Complete(date, $"Infiltrated faction {faction.Name}, degrading loyalty.");
                        }
                    }
                    break;

                default:
                    op.Complete(date, "Covert objective attained.");
                    break;
            }
        }

        /// <summary>
        /// Monthly step: processes treaty obligations (tribute payments), updates relationship
        /// decay and memory weights, evaluates defensive balance of power, and handles non-state actor subsidies.
        /// Zero allocations.
        /// </summary>
        public void StepMonthly(
            HistoricalDate currentDate,
            Dictionary<uint, PolityState> polities,
            SimulationChronicle chronicle)
        {
            // 1. Process Active Treaties & Tribute Obligations (reverse loop allows O(1) prune of stale expired treaties)
            for (int i = _treaties.Count - 1; i >= 0; i--)
            {
                var treaty = _treaties[i];
                if (!treaty.IsActive)
                {
                    if (!treaty.IsBroken && _treaties.Count > 48)
                    {
                        _treaties.RemoveAt(i);
                    }
                    continue;
                }

                if (treaty.HasExpired(currentDate))
                {
                    treaty.IsActive = false;
                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.TreatyExpired,
                        treaty.SignatoryA,
                        treaty.SignatoryB,
                        0,
                        currentDate,
                        1,
                        $"Treaty #{treaty.TreatyId} ({treaty.Type}) expired");
                    if (_treaties.Count > 48)
                    {
                        _treaties.RemoveAt(i);
                    }
                    continue;
                }

                // Process Tribute Transfers
                if (treaty.AnnualTributeDeben != 0f && polities != null)
                {
                    float monthlyTribute = MathF.Abs(treaty.AnnualTributeDeben) / 12f;
                    uint debtor = treaty.AnnualTributeDeben > 0 ? treaty.SignatoryA : treaty.SignatoryB;
                    uint creditor = treaty.AnnualTributeDeben > 0 ? treaty.SignatoryB : treaty.SignatoryA;

                    if (polities.TryGetValue(debtor, out var debtorPolity) && polities.TryGetValue(creditor, out var creditorPolity))
                    {
                        if (debtorPolity.TreasurySilverDeben >= monthlyTribute)
                        {
                            debtorPolity.TreasurySilverDeben -= monthlyTribute;
                            creditorPolity.TreasurySilverDeben += monthlyTribute;
                        }
                        else
                        {
                            // Defaulted on tribute! Violation!
                            ViolateTreaty(treaty.TreatyId, debtor, currentDate, "Defaulted on required tribute payment", chronicle);
                        }
                    }
                }
            }

            // 2. Process Non-State Actor Monthly Subsidies & Mercenary Retainers
            for (int i = 0; i < _nonStateActors.Count; i++)
            {
                var nsa = _nonStateActors[i];

                // Client Subsidy
                if (nsa.SubsidizedByKingdomId > 0 && nsa.MonthlySubsidyDeben > 0f && polities != null)
                {
                    if (polities.TryGetValue(nsa.SubsidizedByKingdomId, out var patron))
                    {
                        if (patron.TreasurySilverDeben >= nsa.MonthlySubsidyDeben)
                        {
                            patron.TreasurySilverDeben -= nsa.MonthlySubsidyDeben;
                            nsa.WealthDeben += nsa.MonthlySubsidyDeben;
                        }
                        else
                        {
                            // Patron failed to pay subsidy! Subsidy severed
                            nsa.SubsidizedByKingdomId = 0;
                            nsa.MonthlySubsidyDeben = 0f;
                            nsa.Aggression = Math.Min(1.0f, nsa.Aggression + 0.20f);
                        }
                    }
                }

                // Mercenary Retainer
                if (nsa.IsUnderContract && nsa.MercenaryHiredByKingdomId > 0 && polities != null)
                {
                    if (polities.TryGetValue(nsa.MercenaryHiredByKingdomId, out var client))
                    {
                        if (client.TreasurySilverDeben >= nsa.MonthlyRetainerDeben)
                        {
                            client.TreasurySilverDeben -= nsa.MonthlyRetainerDeben;
                            nsa.WealthDeben += nsa.MonthlyRetainerDeben;
                        }
                        else
                        {
                            // Client defaulted on mercenary pay! Turn rogue!
                            uint betrayedClient = nsa.MercenaryHiredByKingdomId;
                            nsa.TerminateMercenaryContract();
                            nsa.Aggression = 1.0f;
                            nsa.WealthDeben = Math.Max(0f, nsa.WealthDeben);

                            var rel = GetOrCreateRelationship(nsa.ActorId, betrayedClient);
                            if (rel != null)
                            {
                                rel.Hostility = 1.0f;
                                rel.Trust = 0.0f;
                                rel.GrievanceDebt += 300f;
                                AddMemory(nsa.ActorId, betrayedClient, DiplomaticMemoryType.MercenaryDefault, currentDate, -0.80f, "Client defaulted on contracted pay");
                            }

                            chronicle?.RecordEvent(
                                0,
                                InternationalEventType.MercenaryContractTerminated,
                                betrayedClient,
                                nsa.ActorId,
                                nsa.HomeTerritoryId,
                                currentDate,
                                3,
                                $"{nsa.Name} revolted after Kingdom #{betrayedClient} defaulted on pay!");
                        }
                    }
                }
            }

            // 3. Step Bilateral Relationships & Memory Attenuation
            for (int i = 0; i < _relationshipList.Count; i++)
            {
                _relationshipList[i].StepMonthly(currentDate);
            }

            // 4. Alliance Counter-Balancing (Dynamic Power Balance)
            CheckBalanceOfPower(polities, currentDate, chronicle);
        }

        private void CheckBalanceOfPower(
            Dictionary<uint, PolityState> polities,
            HistoricalDate date,
            SimulationChronicle chronicle)
        {
            if (polities == null || polities.Count < 3) return;

            // Compute total regional treasury & grain wealth
            float totalWealth = 0f;
            uint dominantId = 0;
            float maxWealth = 0f;

            foreach (var kvp in polities)
            {
                float w = kvp.Value.TreasurySilverDeben + (kvp.Value.GranaryGrainTons * 2f);
                totalWealth += w;
                if (w > maxWealth)
                {
                    maxWealth = w;
                    dominantId = kvp.Key;
                }
            }

            if (totalWealth <= 0f) return;

            // If a single hegemon holds > 55% of total regional wealth, other states seek defensive alliance
            if ((maxWealth / totalWealth) > 0.55f)
            {
                // Find two non-dominant states
                uint allyA = 0;
                uint allyB = 0;
                foreach (var kvp in polities)
                {
                    if (kvp.Key != dominantId)
                    {
                        if (allyA == 0) allyA = kvp.Key;
                        else if (allyB == 0) { allyB = kvp.Key; break; }
                    }
                }

                if (allyA != 0 && allyB != 0)
                {
                    var rel = GetOrCreateRelationship(allyA, allyB);
                    if (rel != null && !rel.AtWar && rel.Trust >= 0.35f)
                    {
                        // Check if defensive alliance already exists
                        bool hasAlliance = false;
                        for (int i = 0; i < _treaties.Count; i++)
                        {
                            var t = _treaties[i];
                            if (t.IsActive && t.MutualDefense && t.IsParty(allyA) && t.IsParty(allyB))
                            {
                                hasAlliance = true;
                                break;
                            }
                        }

                        if (!hasAlliance)
                        {
                            ProposeTreaty(TreatyType.DefensiveAlliance, allyA, allyB, date, 3600, mutualDefense: true);
                            chronicle?.RecordEvent(
                                0,
                                InternationalEventType.AllianceFormed,
                                allyA,
                                allyB,
                                0,
                                date,
                                3,
                                $"Defensive counter-balancing coalition formed between #{allyA} and #{allyB} against hegemon #{dominantId}");
                        }
                    }
                }
            }
        }

        #endregion

        #region Restore Helpers

        public void RestoreTreaty(Treaty treaty)
        {
            if (treaty != null) _treaties.Add(treaty);
        }

        public void RestoreMission(DiplomaticMission mission)
        {
            if (mission != null) _missions.Add(mission);
        }

        public void RestoreIntelligenceReport(IntelligenceReport report)
        {
            if (report != null) _intelReports.Add(report);
        }

        public void RestoreCovertOperation(CovertOperation op)
        {
            if (op != null) _covertOps.Add(op);
        }

        public void RestoreNonStateActor(NonStateActor actor)
        {
            if (actor != null) _nonStateActors.Add(actor);
        }

        public void RestoreForeignInterference(ForeignInterference interference)
        {
            if (interference != null) _foreignInterferences.Add(interference);
        }

        public void RestoreRefugeeFlow(RefugeeFlow flow)
        {
            if (flow != null) _refugeeFlows.Add(flow);
        }

        #endregion

        #region Reset

        public void ClearAll()
        {
            _relationshipList.Clear();
            _relationshipDict.Clear();
            _treaties.Clear();
            _missions.Clear();
            _intelReports.Clear();
            _covertOps.Clear();
            _nonStateActors.Clear();
            _foreignInterferences.Clear();
            _refugeeFlows.Clear();

            _nextMemoryId = 1;
            _nextTreatyId = 1;
            _nextMissionId = 1;
            _nextIntelReportId = 1;
            _nextCovertOpId = 1;
            _nextNonStateActorId = 1;
            _nextInterferenceId = 1;
            _nextRefugeeFlowId = 1;
        }

        #endregion
    }
}
