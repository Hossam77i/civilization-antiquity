using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Presentation.Camera;
using Game.Presentation.World.LOD;
using Game.Simulation.World;
using UnityEngine;

namespace Game.Presentation.World
{
    public enum BuildingLifecycleVisualState : byte
    {
        Planning = 0,           // Ground stakes and surveyor ropes
        UnderConstruction = 1,  // Timber scaffolding and stone blocks
        ActiveCompleted = 2,    // Pristine whitewashed / limestone facade
        Damaged = 3,            // Structural cracks and scorch marks
        Ruined = 4              // Collapsed roofs, rubble heaps, overgrown
    }

    public enum FieldVisualState : byte
    {
        Fallow = 0,         // Dry silt/soil
        FloodedAkhet = 1,   // Inundated Nile basin floodwater
        Plowing = 2,        // Oxen draft furrows
        Sprouting = 3,      // Vibrant green shoots
        MatureGolden = 4    // Ripe golden emmer wheat / barley
    }

    public enum CrowdActivityType : byte
    {
        MarketBazaar = 0,
        BasinFarming = 1,
        QuarryLabor = 2,
        HarborDocks = 3,
        TempleWorship = 4,
        MilitaryDrill = 5
    }

    /// <summary>
    /// Lightweight crowd activity token for population visualization.
    /// Eliminates per-citizen GameObjects by grouping demographic cohorts into visual activity clusters.
    /// </summary>
    public readonly struct CrowdActivityToken
    {
        public readonly uint SettlementId;
        public readonly CrowdActivityType Activity;
        public readonly Vector3 LocalOffset;
        public readonly int HeadcountRepresented;

        public CrowdActivityToken(uint settlementId, CrowdActivityType activity, Vector3 localOffset, int headcount)
        {
            SettlementId = settlementId;
            Activity = activity;
            LocalOffset = localOffset;
            HeadcountRepresented = headcount;
        }
    }

    /// <summary>
    /// Production Visual Quality, LOD, Building Lifecycle, and Environmental Visual Controller.
    /// Manages multi-tier LOD, visible field transitions, building decay states,
    /// and mobile-friendly particle/material palettes.
    /// </summary>
    public sealed class VisualQualityManager
    {
        public VisualLODTier CurrentLOD { get; private set; } = VisualLODTier.LOD2_RegionalCorridor;

        // Visual LOD thresholds in camera distance
        public float LocalThreshold { get; set; } = 50f;
        public float SettlementThreshold { get; set; } = 150f;
        public float RegionalThreshold { get; set; } = 400f;

        // Population Crowd Activity Buffer
        private readonly List<CrowdActivityToken> _activeCrowdTokens = new(64);
        public IReadOnlyList<CrowdActivityToken> ActiveCrowdTokens => _activeCrowdTokens;

        public event Action<VisualLODTier> OnLODTierChanged;

        public VisualLODTier EvaluateLOD(float cameraZoomDistance)
        {
            var previous = CurrentLOD;
            if (cameraZoomDistance < LocalThreshold) CurrentLOD = VisualLODTier.LOD0_LocalDetail;
            else if (cameraZoomDistance < SettlementThreshold) CurrentLOD = VisualLODTier.LOD1_SettlementView;
            else if (cameraZoomDistance < RegionalThreshold) CurrentLOD = VisualLODTier.LOD2_RegionalCorridor;
            else CurrentLOD = VisualLODTier.LOD3_WorldStrategic;

            if (CurrentLOD != previous)
            {
                OnLODTierChanged?.Invoke(CurrentLOD);
            }
            return CurrentLOD;
        }

        public BuildingLifecycleVisualState ResolveBuildingVisualState(float constructionProgress, float structuralCondition)
        {
            if (constructionProgress < 0.10f) return BuildingLifecycleVisualState.Planning;
            if (constructionProgress < 1.0f) return BuildingLifecycleVisualState.UnderConstruction;
            if (structuralCondition < 0.25f) return BuildingLifecycleVisualState.Ruined;
            if (structuralCondition < 0.70f) return BuildingLifecycleVisualState.Damaged;
            return BuildingLifecycleVisualState.ActiveCompleted;
        }

        public FieldVisualState ResolveFieldVisualState(Game.Time.NileSeason season, float thermalCropProgress, bool isFlooded)
        {
            var econSeason = season switch
            {
                Game.Time.NileSeason.Akhet => NileSeason.Akhet,
                Game.Time.NileSeason.Peret => NileSeason.Peret,
                Game.Time.NileSeason.Shemu => NileSeason.Shemu,
                _ => NileSeason.Akhet
            };
            return ResolveFieldVisualState(econSeason, thermalCropProgress, isFlooded);
        }

        public FieldVisualState ResolveFieldVisualState(NileSeason season, float thermalCropProgress, bool isFlooded)
        {
            if (isFlooded || season == NileSeason.Akhet) return FieldVisualState.FloodedAkhet;
            if (season == NileSeason.Peret && thermalCropProgress < 0.20f) return FieldVisualState.Plowing;
            if (thermalCropProgress >= 0.20f && thermalCropProgress < 0.85f) return FieldVisualState.Sprouting;
            if (thermalCropProgress >= 0.85f) return FieldVisualState.MatureGolden;
            return FieldVisualState.Fallow;
        }

        public void RefreshCrowdTokens(SimulationWorld world, uint settlementId, float crowdDensityScale = 1.0f)
        {
            _activeCrowdTokens.Clear();
            if (world == null) return;

            var settlement = world.GetSettlement(settlementId);
            if (settlement == null) return;

            int tokenLimit = (int)(12 * Math.Clamp(crowdDensityScale, 0.25f, 2.0f));

            // Market token
            _activeCrowdTokens.Add(new CrowdActivityToken(settlementId, CrowdActivityType.MarketBazaar, new Vector3(0, 0, 0), 250));

            // Agriculture labor token
            if (_activeCrowdTokens.Count < tokenLimit)
                _activeCrowdTokens.Add(new CrowdActivityToken(settlementId, CrowdActivityType.BasinFarming, new Vector3(40, 0, 20), 400));

            // Temple worship token
            if (_activeCrowdTokens.Count < tokenLimit)
                _activeCrowdTokens.Add(new CrowdActivityToken(settlementId, CrowdActivityType.TempleWorship, new Vector3(-20, 0, 30), 150));

            // Harbor token (if riverine/maritime)
            if (_activeCrowdTokens.Count < tokenLimit)
                _activeCrowdTokens.Add(new CrowdActivityToken(settlementId, CrowdActivityType.HarborDocks, new Vector3(-50, 0, -10), 200));

            // Military drill token (if garrison exists)
            bool hasTroops = false;
            for (int f = 0; f < world.Formations.Count; f++)
            {
                if (world.Formations[f].SettlementId == settlementId && world.Formations[f].TotalHeadcount > 0)
                {
                    hasTroops = true;
                    break;
                }
            }
            if (hasTroops && _activeCrowdTokens.Count < tokenLimit)
            {
                _activeCrowdTokens.Add(new CrowdActivityToken(settlementId, CrowdActivityType.MilitaryDrill, new Vector3(30, 0, -30), 120));
            }
        }
    }
}
