using System;
using Game.International.Chronicle;
using Game.Presentation.Map;
using Game.Presentation.Notifications;
using UnityEngine;

namespace Game.Presentation.Audio
{
    /// <summary>
    /// Translates high-level historical chronicle records and player notifications
    /// into prioritized AudioEventCue requests.
    /// Strictly guarantees unidirectional data flow with zero steady-state heap allocations.
    /// </summary>
    public sealed class AudioEventRouter
    {
        public bool RouteChronicleRecord(
            in InternationalChronicleRecord record,
            AudioPresentationState targetState,
            uint playerKingdomId = 1)
        {
            if (targetState == null) return false;

            bool isPlayerInvolved = (record.InitiatorKingdomId == playerKingdomId || record.TargetKingdomId == playerKingdomId);

            AudioPriority priority = record.SeverityTier switch
            {
                4 => AudioPriority.Critical,
                3 => AudioPriority.High,
                2 => isPlayerInvolved ? AudioPriority.Normal : AudioPriority.Low,
                _ => AudioPriority.Ambient
            };

            var pt = MapCoordinateConverter.GetHistoricalSettlementPosition(record.InitiatorKingdomId);
            Vector3 worldPos = new Vector3(pt.X, 0f, pt.Y);

            AudioEventCue cue = default;
            cue.EventId = record.RecordId;
            cue.Priority = priority;
            cue.Position = worldPos;
            cue.Volume = isPlayerInvolved ? 1.0f : 0.7f;
            cue.Pitch = 1.0f;
            cue.SpatialMode = AudioSpatialMode.Spatial3D;
            cue.MinDistance = 10f;
            cue.MaxDistance = 300f;
            cue.IsValid = true;

            switch (record.EventType)
            {
                case InternationalEventType.WarDeclared:
                    cue.AssetId = "Military/VictoryHorns";
                    cue.Category = AudioCategory.Military;
                    cue.Priority = AudioPriority.High;
                    targetState.Music.TargetCue = AudioMusicCue.MilitaryMobilization;
                    break;

                case InternationalEventType.PeaceSigned:
                    cue.AssetId = "Ceremonial/ArchedHarpStrum";
                    cue.Category = AudioCategory.Ceremonial;
                    cue.Priority = AudioPriority.High;
                    targetState.Music.TargetCue = AudioMusicCue.NormalCivilization;
                    break;

                case InternationalEventType.ProjectCompleted:
                case InternationalEventType.EmergentWonderRecognized:
                    cue.AssetId = "Construction/MonumentComplete";
                    cue.Category = AudioCategory.Construction;
                    cue.Priority = AudioPriority.High;
                    targetState.Music.TargetCue = AudioMusicCue.GreatWonderBuilding;
                    break;

                case InternationalEventType.FamineErupted:
                    cue.AssetId = "Ceremonial/ArchedHarpStrum";
                    cue.Category = AudioCategory.Ceremonial;
                    cue.Priority = AudioPriority.High;
                    targetState.Music.TargetCue = AudioMusicCue.CrisisFamine;
                    break;

                case InternationalEventType.SeasonalHydrologyTransition:
                    cue.AssetId = "Water/FloodSurge";
                    cue.Category = AudioCategory.Water;
                    cue.Priority = AudioPriority.Normal;
                    break;

                case InternationalEventType.TradeCaravanDispatched:
                case InternationalEventType.TradeRouteEstablished:
                    cue.AssetId = "Maritime/QuayCargoUnload";
                    cue.Category = AudioCategory.Maritime;
                    cue.Priority = AudioPriority.Normal;
                    break;

                case InternationalEventType.AnnualAstronomicalMilestone:
                    cue.AssetId = "Ceremonial/SistrumRattle";
                    cue.Category = AudioCategory.Ceremonial;
                    cue.Priority = AudioPriority.Normal;
                    targetState.Music.TargetCue = AudioMusicCue.ReligiousCeremony;
                    break;

                case InternationalEventType.ProjectConstructionBegan:
                    cue.AssetId = "Construction/HaulingChant";
                    cue.Category = AudioCategory.Construction;
                    cue.Priority = AudioPriority.Normal;
                    break;

                default:
                    // Generic production or trade clatter
                    cue.AssetId = "Settlement/WorkshopCopperChisel";
                    cue.Category = AudioCategory.Industry;
                    cue.Priority = AudioPriority.Low;
                    break;
            }

            // Apply deterministic micro-variation
            cue.Pitch = AudioVariationSelector.CalculatePitch(cue.EventId, 1, 1.0f, 0.04f);
            cue.Volume = AudioVariationSelector.CalculateVolume(cue.EventId, 2, cue.Volume, 0.03f);

            return targetState.EnqueueEvent(cue);
        }

        public bool RouteNotification(
            GameNotification notification,
            AudioPresentationState targetState)
        {
            if (notification == null || targetState == null) return false;

            AudioEventCue cue = new AudioEventCue
            {
                EventId = notification.NotificationId,
                AssetId = "UI/NotificationAlert",
                Category = AudioCategory.UI,
                Priority = notification.Severity == NotificationSeverity.Critical ? AudioPriority.Critical : AudioPriority.High,
                Position = Vector3.zero,
                Volume = 0.8f,
                Pitch = 1.0f,
                SpatialMode = AudioSpatialMode.Global2D,
                IsValid = true
            };

            return targetState.EnqueueEvent(cue);
        }
    }
}
