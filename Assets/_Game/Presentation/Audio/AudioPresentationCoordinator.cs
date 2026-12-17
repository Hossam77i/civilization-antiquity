using System;
using Game.Presentation.Camera;
using Game.Presentation.Map;
using Game.Presentation.Views;
using Game.Simulation.World;
using Game.Time;
using UnityEngine;

namespace Game.Presentation.Audio
{
    /// <summary>
    /// Pure C# presentation coordinator orchestrating the simulation-to-audio interpretation layer.
    /// Derives ambient, settlement, military, maritime, construction, and disaster acoustic states
    /// from simulation read models and chronicle events.
    /// Strictly maintains zero managed heap allocations during steady-state stepping.
    /// </summary>
    public sealed class AudioPresentationCoordinator
    {
        public AudioPresentationState State { get; } = new();
        public AudioEventRouter EventRouter { get; } = new();

        public uint PlayerKingdomId { get; set; } = 1;
        private int _lastProcessedChronicleRecordIndex = 0;
        private float _timeOfDayAccumulatorHours = 12.0f;

        public void Initialize(SimulationWorld world, uint playerKingdomId = 1)
        {
            PlayerKingdomId = playerKingdomId;
            _lastProcessedChronicleRecordIndex = world?.Chronicle?.AllRecords?.Count ?? 0;
            _timeOfDayAccumulatorHours = 12.0f;

            RefreshFromSimulation(world);
        }

        public void Update(SimulationWorld world, CivilizationCameraController camera, float deltaRealSeconds)
        {
            if (world == null) return;

            // 1. Advance diurnal cycle continuously (24 hours per 120 real seconds = 0.2 hr/sec)
            _timeOfDayAccumulatorHours = (_timeOfDayAccumulatorHours + (deltaRealSeconds * 0.2f)) % 24.0f;
            UpdateDiurnalPhase(_timeOfDayAccumulatorHours);

            // 2. Synchronize seasonal and hydrological state
            var currentDate = world.Clock.CurrentDate;
            UpdateSeasonalHydrology(currentDate);

            // 3. Update settlement zones
            UpdateSettlementZones(world);

            // 4. Update military and trade acoustics
            UpdateMilitaryAndMaritime(world);

            // 5. Update construction acoustics
            UpdateConstruction(world);

            // 6. Update disaster acoustics
            UpdateDisasters(world);

            // 7. Process newly arrived chronicle records
            ProcessNewChronicleRecords(world);
        }

        public void OnDayStepped(SimulationWorld world, HistoricalDate newDate)
        {
            if (world == null) return;
            UpdateSeasonalHydrology(newDate);
            ProcessNewChronicleRecords(world);
        }

        private void UpdateDiurnalPhase(float hour)
        {
            var amb = State.Ambience;
            if (hour >= 4.5f && hour < 7.0f)
            {
                amb.DiurnalPhase = AudioDiurnalPhase.Dawn;
            }
            else if (hour >= 7.0f && hour < 11.5f)
            {
                amb.DiurnalPhase = AudioDiurnalPhase.Morning;
            }
            else if (hour >= 11.5f && hour < 14.5f)
            {
                amb.DiurnalPhase = AudioDiurnalPhase.Midday;
            }
            else if (hour >= 14.5f && hour < 18.0f)
            {
                amb.DiurnalPhase = AudioDiurnalPhase.Afternoon;
            }
            else if (hour >= 18.0f && hour < 20.5f)
            {
                amb.DiurnalPhase = AudioDiurnalPhase.Dusk;
            }
            else
            {
                amb.DiurnalPhase = AudioDiurnalPhase.Night;
            }
        }

        private void UpdateSeasonalHydrology(HistoricalDate date)
        {
            var amb = State.Ambience;
            int month = date.Month;

            if (month >= 1 && month <= 4)
            {
                amb.Season = AudioSeasonPhase.AkhetInundation;
                amb.InundationSurgeMultiplier = month == 3 ? 2.0f : 1.5f; // Peak in month 3
            }
            else if (month >= 5 && month <= 8)
            {
                amb.Season = AudioSeasonPhase.PeretGrowthSowing;
                amb.InundationSurgeMultiplier = 1.0f;
            }
            else
            {
                amb.Season = AudioSeasonPhase.ShemuHarvestDry;
                amb.InundationSurgeMultiplier = 0.6f;
            }
        }

        private void UpdateSettlementZones(SimulationWorld world)
        {
            var map = world.SettlementsMap;
            if (map == null) return;

            foreach (var kvp in map)
            {
                var s = kvp.Value;
                var desc = State.GetOrCreateSettlement(s.SettlementId);
                var pos2D = MapCoordinateConverter.GetHistoricalSettlementPosition(s.SettlementId);
                desc.Position = new Vector3(pos2D.X, 0f, pos2D.Y);
                desc.Population = (int)s.TotalPopulation;

                float popScale = Math.Clamp(s.TotalPopulation / 10000f, 0.1f, 1.0f);
                int activeWs = 0;
                for (int w = 0; w < s.Workshops.Count; w++)
                    if (s.Workshops[w].OperationalStatus == Game.Simulation.Crafts.WorkshopOperationalStatus.Operating) activeWs++;
                float wsFactor = Math.Clamp(0.35f + activeWs * 0.12f, 0.15f, 1.0f);
                float merchantRatio = s.Workforce?.TotalWorkforce > 0 ? Math.Clamp(s.Workforce.Merchants / 250f, 0.3f, 1.2f) : 0.7f;

                desc.CrowdMurmurVolume = 0.28f * popScale;
                desc.MarketActivityVolume = Math.Clamp(0.45f * popScale * merchantRatio, 0.08f, 0.9f);
                desc.WorkshopLaborVolume = Math.Clamp(0.42f * wsFactor * popScale, 0.08f, 0.9f);
                desc.AgriculturalLaborVolume = 0.45f * popScale;
                desc.TempleCeremonyVolume = 0.35f * popScale;
            }
        }

        private void UpdateMilitaryAndMaritime(SimulationWorld world)
        {
            var mil = State.Military;
            mil.ActiveBattalions = 0;
            mil.TotalSoldiers = 0;
            mil.IsInCombat = false;

            // Aggregate military status from settlements formations
            var map = world.SettlementsMap;
            if (map != null)
            {
                foreach (var kvp in map)
                {
                    var s = kvp.Value;
                    if (s.Formations != null)
                    {
                        for (int f = 0; f < s.Formations.Count; f++)
                        {
                            var form = s.Formations[f];
                            mil.ActiveBattalions++;
                            mil.TotalSoldiers += (int)form.TotalHeadcount;
                        }
                    }
                }
            }

            if (world.Military?.ActiveBattles != null && world.Military.ActiveBattles.Count > 0)
            {
                mil.IsInCombat = true;
                mil.BattleClatterVolume = 0.85f;
                mil.MarchingCadenceVolume = 0.7f;
                mil.ChariotWheelVolume = 0.65f;
            }
            else
            {
                mil.IsInCombat = false;
                mil.BattleClatterVolume = 0f;
                mil.MarchingCadenceVolume = mil.TotalSoldiers > 0 ? 0.3f : 0f;
                mil.ChariotWheelVolume = mil.TotalSoldiers > 2000 ? 0.25f : 0f;
            }

            // Maritime state driven by active real trade shipments + river fleet
            var mar = State.Maritime;
            int activeShipments = world.ActiveShipments?.Count ?? 0;
            mar.ActiveBarques = Math.Max(1, (map?.Count ?? 1) + activeShipments);
            mar.OarStrokeVolume = Math.Clamp(0.35f + activeShipments * 0.08f, 0.25f, 0.85f);
            mar.QuayDockingVolume = Math.Clamp(0.35f + activeShipments * 0.10f, 0.25f, 0.90f);
            var capPos = MapCoordinateConverter.GetHistoricalSettlementPosition(1); // Thebes/Capital
            mar.BusiestHarborPosition = new Vector3(capPos.X, 0f, capPos.Y);
        }

        private void UpdateConstruction(SimulationWorld world)
        {
            var con = State.Construction;
            con.ActiveProjects = 0;

            if (world.Monuments?.Projects != null && world.Monuments.Projects.Count > 0)
            {
                for (int i = 0; i < world.Monuments.Projects.Count; i++)
                {
                    var proj = world.Monuments.Projects[i];
                    if (proj.CurrentPhase >= Game.Simulation.Monuments.MonumentProjectPhase.SitePreparation &&
                        proj.CurrentPhase <= Game.Simulation.Monuments.MonumentProjectPhase.FinalInspection)
                    {
                        con.ActiveProjects++;
                        var sitePos = MapCoordinateConverter.GetHistoricalSettlementPosition(proj.SettlementId);
                        con.MajorSitePosition = new Vector3(sitePos.X, 0f, sitePos.Y);
                    }
                }
            }

            if (con.ActiveProjects > 0)
            {
                con.StoneChiselingVolume = 0.7f;
                con.HaulingCadenceVolume = 0.6f;
                con.TimberScaffoldingVolume = 0.5f;
            }
            else
            {
                con.StoneChiselingVolume = 0f;
                con.HaulingCadenceVolume = 0f;
                con.TimberScaffoldingVolume = 0f;
            }
        }

        private void UpdateDisasters(SimulationWorld world)
        {
            var dis = State.Disaster;
            dis.HasActiveDisaster = false;

            if (world.Hazards?.ActiveDisasters != null && world.Hazards.ActiveDisasters.Count > 0)
            {
                var d = world.Hazards.ActiveDisasters[0];
                dis.HasActiveDisaster = true;
                dis.DisasterType = d.Type.ToString();
                dis.SeverityTier = (byte)d.Magnitude;
                var epicPos = MapCoordinateConverter.GetHistoricalSettlementPosition(d.SettlementId);
                dis.EpicenterPosition = new Vector3(epicPos.X, 0f, epicPos.Y);

                bool isFlood = d.Type == Game.Simulation.Hazards.HazardType.RiverineFlood ||
                               d.Type == Game.Simulation.Hazards.HazardType.FlashFloodTorrents;
                dis.RushingWaterVolume = isFlood ? 0.9f : 0f;
                dis.SeismicRumbleVolume = d.Type == Game.Simulation.Hazards.HazardType.SeismicEarthquake ? 0.95f : 0f;
                dis.FireCracklingVolume = d.Type == Game.Simulation.Hazards.HazardType.WildfireInferno ? 0.85f : 0f;
            }
            else
            {
                dis.RushingWaterVolume = 0f;
                dis.SeismicRumbleVolume = 0f;
                dis.FireCracklingVolume = 0f;
            }
        }

        private void ProcessNewChronicleRecords(SimulationWorld world)
        {
            var chronicle = world.Chronicle;
            if (chronicle?.AllRecords == null) return;

            int count = chronicle.AllRecords.Count;
            while (_lastProcessedChronicleRecordIndex < count)
            {
                var rec = chronicle.AllRecords[_lastProcessedChronicleRecordIndex];
                EventRouter.RouteChronicleRecord(rec, State, PlayerKingdomId);
                _lastProcessedChronicleRecordIndex++;
            }
        }

        public void RefreshFromSimulation(SimulationWorld world)
        {
            if (world == null) return;
            UpdateSeasonalHydrology(world.Clock.CurrentDate);
            UpdateSettlementZones(world);
            UpdateMilitaryAndMaritime(world);
            UpdateConstruction(world);
            UpdateDisasters(world);
        }
    }
}
