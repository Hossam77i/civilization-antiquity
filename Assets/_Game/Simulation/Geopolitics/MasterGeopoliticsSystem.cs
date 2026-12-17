using System;
using System.Collections.Generic;
using Game.Time;
using Game.Simulation.World;

namespace Game.Simulation.Geopolitics
{
    /// <summary>
    /// Master Geopolitics System: the central simulation coordinator for civilization competition,
    /// strategic statecraft, border friction, coalitions, wars, and emergent world order.
    /// Operates under strict simulation purity: 0 Unity dependencies, 0 heap allocations during steady-state stepping.
    /// </summary>
    public sealed class MasterGeopoliticsSystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, GeopoliticalActor> _actors = new();
        private readonly List<GeopoliticalActor> _actorList = new();
        private uint _nextActorId = 1;

        public BorderAndFrontierSystem Borders { get; }
        public AllianceAndTreatySystem Treaties { get; }
        public CoalitionSystem Coalitions { get; }
        public StrategicWarSystem Wars { get; }
        public EconomicGeopoliticsEngine Economics { get; }
        public RegionalSystemManager Regions { get; }
        public WorldOrderEngine WorldOrder { get; }

        public IReadOnlyList<GeopoliticalActor> AllActors => _actorList;

        public MasterGeopoliticsSystem(SimulationWorld world)
        {
            _world = world;
            Borders = new BorderAndFrontierSystem();
            Treaties = new AllianceAndTreatySystem();
            Coalitions = new CoalitionSystem();
            Wars = new StrategicWarSystem();
            Economics = new EconomicGeopoliticsEngine();
            Regions = new RegionalSystemManager();
            WorldOrder = new WorldOrderEngine();

            InitializeDefaultNearEastActors();
        }

        public void ClearAll()
        {
            _actors.Clear();
            _actorList.Clear();
            _nextActorId = 1;

            Borders.Clear();
            Treaties.Clear();
            Coalitions.Clear();
            Wars.Clear();
            Economics.Clear();
            Regions.Clear();
            WorldOrder.Clear();
        }

        public GeopoliticalActor RegisterActor(
            uint kingdomId,
            string name,
            CivilizationActorType type,
            RegionalSystemId primaryRegion,
            uint capitalSettlementId)
        {
            var actor = new GeopoliticalActor(_nextActorId++, kingdomId, name, type, primaryRegion, capitalSettlementId);
            _actors[actor.ActorId] = actor;
            _actorList.Add(actor);
            return actor;
        }

        public GeopoliticalActor GetActor(uint actorId)
        {
            if (_actors.TryGetValue(actorId, out var actor))
            {
                return actor;
            }
            return null;
        }

        public GeopoliticalActor GetActorForKingdom(uint kingdomId)
        {
            for (int i = 0; i < _actorList.Count; i++)
            {
                if (_actorList[i].KingdomId == kingdomId)
                {
                    return _actorList[i];
                }
            }
            return null;
        }

        public void InitializeDefaultNearEastActors()
        {
            ClearAll();

            // 1. New Kingdom Egypt
            var egypt = RegisterActor(1, "New Kingdom of Egypt", CivilizationActorType.Empire, RegionalSystemId.NileValley, 1);
            egypt.AddSettlement(1); // Thebes
            egypt.AddSettlement(2); // Memphis

            // 2. Hittite Empire
            var hatti = RegisterActor(2, "Hittite Empire", CivilizationActorType.Empire, RegionalSystemId.Anatolia, 10);
            hatti.AddSettlement(10); // Hattusa

            // 3. Mitanni Kingdom
            var mitanni = RegisterActor(3, "Kingdom of Mitanni", CivilizationActorType.Kingdom, RegionalSystemId.Mesopotamia, 20);
            mitanni.AddSettlement(20); // Washukanni

            // 4. Canaanite City-States (Byblos & Ugarit)
            var canaan = RegisterActor(4, "Levantine City-States League", CivilizationActorType.MerchantLeague, RegionalSystemId.Levant, 30);
            canaan.AddSettlement(30); // Byblos

            // 5. Mycenaean Achaeans
            var mykenai = RegisterActor(5, "Mycenaean Wanaxdom", CivilizationActorType.Kingdom, RegionalSystemId.Aegean, 40);
            mykenai.AddSettlement(40); // Mycenae

            // 6. Kingdom of Kush
            var kush = RegisterActor(6, "Kingdom of Kerma & Kush", CivilizationActorType.Kingdom, RegionalSystemId.Nubia, 50);
            kush.AddSettlement(50); // Kerma

            // 7. Shardana Sea Raiders
            var shardana = RegisterActor(7, "Shardana Mercenary Host", CivilizationActorType.MercenaryHost, RegionalSystemId.Aegean, 0);

            // Initial Borders
            Borders.RegisterBorder(egypt.ActorId, canaan.ActorId, RegionalSystemId.Levant, BorderStatus.StableDemarcated, "Sinai / Ways of Horus");
            Borders.RegisterBorder(hatti.ActorId, mitanni.ActorId, RegionalSystemId.Levant, BorderStatus.ContestedTension, "Upper Euphrates Frontier");
            Borders.RegisterBorder(canaan.ActorId, hatti.ActorId, RegionalSystemId.Levant, BorderStatus.PorousFrontier, "Orontes River Valley");
            Borders.RegisterBorder(egypt.ActorId, kush.ActorId, RegionalSystemId.Nubia, BorderStatus.MilitarizedGarrison, "First Cataract at Buhen");

            // Initial Treaties (e.g. Levantine Trade Concessions)
            Treaties.SignTreaty("Nile-Levant Cedar Trade Accord", egypt.ActorId, canaan.ActorId, false, true, true, true);
            Treaties.SignTreaty("Mycenaean-Levantine Maritime Pact", mykenai.ActorId, canaan.ActorId, false, true, true, true);

            // Initial Postures
            egypt.SetPostureTowards(canaan.ActorId, GeopoliticalPosture.ImperialVassalage);
            canaan.SetPostureTowards(egypt.ActorId, GeopoliticalPosture.TributaryClient);

            hatti.SetPostureTowards(mitanni.ActorId, GeopoliticalPosture.AggressiveExpansion);
            mitanni.SetPostureTowards(hatti.ActorId, GeopoliticalPosture.DefensiveBalancing);

            egypt.SetPostureTowards(kush.ActorId, GeopoliticalPosture.ArmedCoexistence);
            kush.SetPostureTowards(egypt.ActorId, GeopoliticalPosture.CautiousSuspicion);

            // Compute initial power profiles
            RecomputeAllPowerProfiles();
        }

        public void RecomputeAllPowerProfiles()
        {
            for (int i = 0; i < _actorList.Count; i++)
            {
                var actor = _actorList[i];
                if (actor.KingdomId == 1)
                {
                    actor.PowerProfile = MultidimensionalPowerProfile.EvaluateKingdom(_world, actor.KingdomId);
                }
                else
                {
                    // Generate historically grounded baseline profiles for external polities
                    GenerateSimulatedProfileForActor(actor);
                }

                var borders = Borders.GetBordersForActor(actor.ActorId);
                actor.Position.Recompute(_world, actor.PowerProfile, actor.ControlledSettlementIds, borders);
                actor.UpdateOverextension(_world);
            }
        }

        private void GenerateSimulatedProfileForActor(GeopoliticalActor actor)
        {
            var p = actor.PowerProfile;
            switch (actor.ActorType)
            {
                case CivilizationActorType.Empire:
                    p.DemographicPower = 0.80f;
                    p.EconomicPower = 0.75f;
                    p.MilitaryPower = 0.85f;
                    p.TotalStandingSoldiers = 1800;
                    p.ControlledTerritoriesCount = 4;
                    p.HarborBerthsCount = 2;
                    p.InstitutionalPower = 0.80f;
                    p.TechnologicalPower = 0.75f;
                    p.DiplomaticPower = 0.70f;
                    p.IntelligencePower = 0.65f;
                    p.ResiliencePower = 0.75f;
                    break;
                case CivilizationActorType.Kingdom:
                    p.DemographicPower = 0.55f;
                    p.EconomicPower = 0.50f;
                    p.MilitaryPower = 0.60f;
                    p.TotalStandingSoldiers = 900;
                    p.ControlledTerritoriesCount = 2;
                    p.HarborBerthsCount = 2;
                    p.InstitutionalPower = 0.60f;
                    p.TechnologicalPower = 0.60f;
                    p.DiplomaticPower = 0.55f;
                    p.IntelligencePower = 0.50f;
                    p.ResiliencePower = 0.60f;
                    break;
                case CivilizationActorType.MerchantLeague:
                    p.DemographicPower = 0.40f;
                    p.EconomicPower = 0.85f;
                    p.MilitaryPower = 0.35f;
                    p.TotalStandingSoldiers = 400;
                    p.ControlledTerritoriesCount = 2;
                    p.HarborBerthsCount = 8;
                    p.InstitutionalPower = 0.65f;
                    p.TechnologicalPower = 0.65f;
                    p.DiplomaticPower = 0.80f;
                    p.IntelligencePower = 0.75f;
                    p.ResiliencePower = 0.50f;
                    break;
                case CivilizationActorType.MercenaryHost:
                    p.DemographicPower = 0.20f;
                    p.EconomicPower = 0.30f;
                    p.MilitaryPower = 0.70f;
                    p.TotalStandingSoldiers = 600;
                    p.ControlledTerritoriesCount = 0;
                    p.HarborBerthsCount = 0;
                    p.InstitutionalPower = 0.30f;
                    p.TechnologicalPower = 0.50f;
                    p.DiplomaticPower = 0.30f;
                    p.IntelligencePower = 0.40f;
                    p.ResiliencePower = 0.40f;
                    break;
                default:
                    p.DemographicPower = 0.45f;
                    p.EconomicPower = 0.45f;
                    p.MilitaryPower = 0.45f;
                    p.TotalStandingSoldiers = 500;
                    p.ControlledTerritoriesCount = 1;
                    p.HarborBerthsCount = 1;
                    p.InstitutionalPower = 0.50f;
                    p.TechnologicalPower = 0.50f;
                    p.DiplomaticPower = 0.50f;
                    p.IntelligencePower = 0.50f;
                    p.ResiliencePower = 0.50f;
                    break;
            }
        }

        // --- SimLOD Execution Hooks ---

        public void StepDay()
        {
            // Daily fast updates: light war checks
        }

        public void StepWeekly()
        {
            Borders.StepWeekly(_world, this);
            Wars.StepWeekly(_world, this);
        }

        public void StepMonthly()
        {
            RecomputeAllPowerProfiles();
            Treaties.StepMonthly(_world);
            Coalitions.StepMonthly(_world, this);
            Economics.StepMonthly(_world, this);
            Regions.StepMonthly(_world, this);
        }

        public void StepSeasonal()
        {
            WorldOrder.EvaluateWorldOrder(_world, this);
        }
    }
}
