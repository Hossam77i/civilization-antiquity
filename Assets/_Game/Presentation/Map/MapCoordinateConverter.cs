using System;
using System.Collections.Generic;

namespace Game.Presentation.Map
{
    public readonly struct MapPoint2D : IEquatable<MapPoint2D>
    {
        public readonly float X;
        public readonly float Y;

        public MapPoint2D(float x, float y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(MapPoint2D other) => Math.Abs(X - other.X) < 0.001f && Math.Abs(Y - other.Y) < 0.001f;
        public override bool Equals(object obj) => obj is MapPoint2D other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"({X:F1}, {Y:F1})";
    }

    /// <summary>
    /// Translates historical simulation coordinates (km offsets in Nile/Levant theater)
    /// to presentation map plane coordinates and UI coordinates.
    /// </summary>
    public static class MapCoordinateConverter
    {
        // Reference geographic landmarks (km coordinates from Thebes origin)
        // Thebes = (0, 0), Per-Ramses = (0, 650), Gubla/Byblos = (350, 1000), Timna = (250, 500)
        public const float TheaterMinX = -200f;
        public const float TheaterMaxX = 500f;
        public const float TheaterMinY = -100f;
        public const float TheaterMaxY = 1100f;

        public static MapPoint2D GetHistoricalSettlementPosition(uint settlementId)
        {
            return settlementId switch
            {
                1 => new MapPoint2D(0f, 0f),        // Thebes (Waset) - Upper Egypt
                2 => new MapPoint2D(0f, 650f),      // Per-Ramses - Nile Delta
                3 => new MapPoint2D(350f, 1000f),   // Gubla (Byblos) - Phoenician Coast
                4 => new MapPoint2D(250f, 500f),    // Timna Encampment - Sinai Desert
                _ => new MapPoint2D(settlementId * 50f, settlementId * 75f)
            };
        }

        public static MapPoint2D ToNormalizedMapCoords(float kmX, float kmY)
        {
            float normX = (kmX - TheaterMinX) / (TheaterMaxX - TheaterMinX);
            float normY = (kmY - TheaterMinY) / (TheaterMaxY - TheaterMinY);
            return new MapPoint2D(Math.Clamp(normX, 0f, 1f), Math.Clamp(normY, 0f, 1f));
        }

        public static float CalculateDistanceKm(MapPoint2D p1, MapPoint2D p2)
        {
            float dx = p2.X - p1.X;
            float dy = p2.Y - p1.Y;
            return (float)Math.Sqrt((dx * dx) + (dy * dy));
        }
    }

    /// <summary>
    /// Lightweight aggregated visual data structure for a map settlement marker.
    /// </summary>
    public sealed class MapSettlementMarker
    {
        public uint SettlementId { get; init; }
        public uint KingdomId { get; init; }
        public string Name { get; init; }
        public MapPoint2D Position { get; init; }
        public uint Population { get; init; }
        public float HealthScore { get; init; }
        public bool HasActiveOutbreak { get; init; }
        public bool HasActiveProject { get; init; }
        public bool HasGarrison { get; init; }
        public string PrimaryTradeGood { get; init; }
    }

    /// <summary>
    /// Visual vector representing a trade route between two trade nodes.
    /// </summary>
    public sealed class MapTradeRouteVector
    {
        public uint RouteId { get; init; }
        public MapPoint2D Origin { get; init; }
        public MapPoint2D Destination { get; init; }
        public float DistanceKm { get; init; }
        public string ModeName { get; init; }
        public float SecurityRisk { get; init; }
        public bool IsMaritime { get; init; }
    }

    /// <summary>
    /// Visual marker for a historical chronicle event or battle site on the map.
    /// </summary>
    public sealed class MapHistoricalEventMarker
    {
        public uint EventId { get; init; }
        public MapPoint2D Position { get; init; }
        public string EventTypeName { get; init; }
        public string Summary { get; init; }
        public byte SeverityTier { get; init; }
        public int Year { get; init; }
    }

    /// <summary>
    /// Composite snapshot of all visual elements to display based on active map layer mask.
    /// </summary>
    public sealed class MapCompositeVisualData
    {
        public MapLayerType ActiveLayers { get; init; }
        public IReadOnlyList<MapSettlementMarker> Settlements { get; init; }
        public IReadOnlyList<MapTradeRouteVector> TradeRoutes { get; init; }
        public IReadOnlyList<MapHistoricalEventMarker> HistoricalSites { get; init; }
        public int TotalVisibleElements => Settlements.Count + TradeRoutes.Count + HistoricalSites.Count;
    }
}
