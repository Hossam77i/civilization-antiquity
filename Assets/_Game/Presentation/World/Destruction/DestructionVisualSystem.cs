using System;
using System.Collections.Generic;
using Game.Presentation.Map;
using Game.Simulation.Hazards;
using Game.Simulation.Health;
using Game.Simulation.World;

namespace Game.Presentation.World.Destruction
{
    /// <summary>
    /// Pure C# presentation system translating natural hazards, epidemics, earthquakes,
    /// structural devastation, and reconstruction recovery stages into visual damage models.
    /// </summary>
    public sealed class DestructionVisualSystem
    {
        private readonly Dictionary<uint, DisasterImpactVisualData> _disasters = new(16);

        public Dictionary<uint, DisasterImpactVisualData> Disasters => _disasters;

        public bool TryGetDisaster(uint disasterId, out DisasterImpactVisualData data)
        {
            return _disasters.TryGetValue(disasterId, out data);
        }

        public void UpdateFromSimulation(SimulationWorld world)
        {
            if (world == null) return;

            // 1. Natural Hazards from HazardEngine
            if (world.Hazards != null)
            {
                var activeEvents = world.Hazards.ActiveDisasters;
                for (int i = 0; i < activeEvents.Count; i++)
                {
                    var h = activeEvents[i];
                    uint settlementId = h.SettlementId > 0 ? h.SettlementId : (uint)h.TerritoryId;
                    if (!_disasters.TryGetValue(h.DisasterId, out var vDis))
                    {
                        var pos = MapCoordinateConverter.GetHistoricalSettlementPosition(settlementId);
                        var disType = h.Type switch
                        {
                            HazardType.RiverineFlood or HazardType.FlashFloodTorrents => DisasterVisualType.CatastrophicFloodBreach,
                            HazardType.ExtremeDrought or HazardType.ExtremeHeatwave => DisasterVisualType.SevereDroughtAridity,
                            HazardType.WildfireInferno => DisasterVisualType.WarfarePlunderAndBurn,
                            HazardType.SeismicEarthquake or HazardType.LandslideRockfall => DisasterVisualType.EarthquakeStructuralRubble,
                            _ => DisasterVisualType.CatastrophicFloodBreach
                        };

                        vDis = new DisasterImpactVisualData
                        {
                            DisasterId = h.DisasterId,
                            SettlementId = settlementId,
                            DisasterType = disType,
                            CenterPosition = pos,
                            ImpactRadiusMeters = 80f,
                            SeverityTier = (byte)h.Magnitude
                        };
                        _disasters[h.DisasterId] = vDis;
                    }

                    bool isActive = h.CurrentPhase <= DisasterResponsePhase.SanitationAndTriage;
                    vDis.IsActiveCrisis = isActive;
                    vDis.DamagedStructuresCount = isActive ? (int)((byte)h.Magnitude * 8) : 0;
                    vDis.RubbleCoveragePercentage = isActive ? (float)(byte)h.Magnitude * 15f : 2f;
                    vDis.RecoveryStage = h.CurrentPhase switch
                    {
                        DisasterResponsePhase.AcuteImpactAndRescue or DisasterResponsePhase.EmergencyReliefDistribution => DisasterRecoveryStage.ActiveCrisisDevastation,
                        DisasterResponsePhase.SanitationAndTriage => DisasterRecoveryStage.EmergencyDebrisClearing,
                        DisasterResponsePhase.ReconstructionAndRepair => DisasterRecoveryStage.CivicReconstructionInProgress,
                        _ => DisasterRecoveryStage.RestoredWithResilienceScars
                    };
                }
            }

            // 2. Health Epidemics from HealthEngine
            if (world.Health != null)
            {
                foreach (var sh in world.Health.SettlementHealth.Values)
                {
                    for (int o = 0; o < sh.Outbreaks.Count; o++)
                    {
                        var ob = sh.Outbreaks[o];
                        if (!_disasters.TryGetValue(ob.OutbreakId + 10000, out var vEp))
                        {
                            var pos = MapCoordinateConverter.GetHistoricalSettlementPosition(sh.SettlementId);
                            vEp = new DisasterImpactVisualData
                            {
                                DisasterId = ob.OutbreakId + 10000,
                                SettlementId = sh.SettlementId,
                                DisasterType = DisasterVisualType.VirulentContagionOutbreak,
                                CenterPosition = pos,
                                ImpactRadiusMeters = 50f,
                                SeverityTier = 3
                            };
                            _disasters[vEp.DisasterId] = vEp;
                        }

                        vEp.IsActiveCrisis = ob.IsActive;
                        vEp.RecoveryStage = ob.IsActive
                            ? DisasterRecoveryStage.ActiveCrisisDevastation
                            : DisasterRecoveryStage.RestoredWithResilienceScars;
                    }
                }
            }
        }
    }
}
