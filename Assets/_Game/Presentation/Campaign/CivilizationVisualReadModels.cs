#nullable enable
using System;

namespace Game.Presentation.Campaign
{
    /// <summary>
    /// Visual readiness model representing spatial territory control and border rendering.
    /// </summary>
    public readonly struct TerritoryVisualState
    {
        public readonly uint TerritoryId;
        public readonly uint ControllingPolityId;
        public readonly float BorderStability;
        public readonly float FortificationLevel;

        public TerritoryVisualState(uint territoryId, uint controllingPolityId, float borderStability, float fortificationLevel)
        {
            TerritoryId = territoryId;
            ControllingPolityId = controllingPolityId;
            BorderStability = borderStability;
            FortificationLevel = fortificationLevel;
        }
    }

    /// <summary>
    /// Visual readiness model representing settlement status, size, and health.
    /// </summary>
    public readonly struct SettlementVisualState
    {
        public readonly uint SettlementId;
        public readonly uint KingdomId;
        public readonly string Name;
        public readonly uint Population;
        public readonly float ProsperityIndex;
        public readonly bool HasActiveDisaster;

        public SettlementVisualState(uint settlementId, uint kingdomId, string name, uint population, float prosperityIndex, bool hasActiveDisaster)
        {
            SettlementId = settlementId;
            KingdomId = kingdomId;
            Name = name;
            Population = population;
            ProsperityIndex = prosperityIndex;
            HasActiveDisaster = hasActiveDisaster;
        }
    }

    /// <summary>
    /// Visual readiness model representing active trade route traffic on the world map.
    /// </summary>
    public readonly struct TradeRouteVisualState
    {
        public readonly uint RouteId;
        public readonly uint OriginSettlementId;
        public readonly uint DestinationSettlementId;
        public readonly float TrafficVolume;
        public readonly bool IsMaritime;

        public TradeRouteVisualState(uint routeId, uint originSettlementId, uint destinationSettlementId, float trafficVolume, bool isMaritime)
        {
            RouteId = routeId;
            OriginSettlementId = originSettlementId;
            DestinationSettlementId = destinationSettlementId;
            TrafficVolume = trafficVolume;
            IsMaritime = isMaritime;
        }
    }

    /// <summary>
    /// Visual readiness alert model for active crises.
    /// </summary>
    public readonly struct CrisisAlertVisualState
    {
        public readonly uint CrisisId;
        public readonly string Title;
        public readonly byte Domain;
        public readonly float Severity;

        public CrisisAlertVisualState(uint crisisId, string title, byte domain, float severity)
        {
            CrisisId = crisisId;
            Title = title;
            Domain = domain;
            Severity = severity;
        }
    }
}
